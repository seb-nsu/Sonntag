namespace Sonntag.Core.Checks;

using System.Collections.Immutable;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Loop;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

/// <param name="Rule">F1 bis F9 aus dem Konzept.</param>
public sealed record Finding(string Rule, bool Ok, string Text);

/// <summary>Prüft jede Kette gegen die Fairness-Regeln. F8 prüft schon das Laden, F10 der <see cref="FairnessBot"/>, F11 steht unten für die Brücke.</summary>
public sealed class ChainChecker
{
    // Was als Glied einer Kette zählt. Losgehen und Ankommen gehören dazwischen, sind aber keine Glieder.
    private static readonly string[] Links =
        [Rules.ItemFails, Rules.PetWater, Rules.HelpEnd, Rules.Missed, Rules.TooLate, Rules.SendBack, Rules.ItemLost,
         Rules.BagSwapped, Rules.BagOpened, Rules.ReportMissing, Rules.RoadBlocked, Rules.Unloads, Rules.ParadeBridge, Rules.BridgeCollapse,
         Rules.SelfRepair, Rules.RehearsalFails, Rules.RehearsalWorks, Rules.StallBreaks, Rules.SupplyMissing, Rules.TrainWaits,
         Rules.Detour, Rules.PromiseMissed, Rules.RepairMissing];

    private readonly TownState _town;
    private readonly ulong _seed;
    private readonly DayResult _base;
    private readonly TableState _baseTable;
    private readonly List<(Call Call, int Minutes, TableState Table, int Conditions)> _single = [];

    /// <summary>Wissen, das ein Spieler mit Einzelanrufen nach und nach sammeln kann.</summary>
    public LoopState Knowledge { get; private set; }

    public ChainChecker(TownState town, ulong seed, int act = 1)
    {
        _town = town = town.ForAct(act);
        _seed = seed;
        _base = DaySimulator.SimulateDay(town, seed, []);
        _baseTable = Table.At(_base, town.Day.End);
        Knowledge = Learn(new LoopState { Seed = seed, Act = act, Minute = town.Day.Start }, _baseTable);
        Explore();
    }

    /// <summary>Der Tisch am Abend nach jedem erlaubten Einzelanruf.</summary>
    public IEnumerable<TableState> SingleTables => _single.Select(s => s.Table);

    public int AllowedCalls => _single.Sum(s => s.Minutes);

    public IReadOnlyList<Finding> Check(Chain chain)
    {
        if (chain.Own is { } own)
        {
            return CheckOwn(chain, own);
        }

        if (chain.Provoked.Count > 0)
        {
            return CheckProvoked(chain);
        }

        var limit = _town.Balance.CallsPerAct[chain.Act - 1];
        var solving = _single.Where(s => Solved(chain, s.Table)).ToList();
        var share = 100.0 * solving.Sum(s => s.Minutes) / AllowedCalls;
        var found = chain.Solutions.Select(s => s.Select(c => new Call(c.Latest, c.Resident, c.Intent, c.Card)).ToList()).ToList();
        var works = found.Where(s => s.Count <= limit && Solved(chain, Table.At(DaySimulator.SimulateDay(_town, _seed, s), _town.Day.End))).ToList();
        var legal = found.All(s => s.All(c =>
            CallValidator.Check(_town, Knowledge with { Minute = c.Minute, Act = chain.Act }, c.ResidentId, c.Intent, c.ClueCardId) == CallProblem.None));
        var owner = _base.Losses.FirstOrDefault(l => chain.Losses.Contains(l.Item.Id))?.OwnerId ?? 0;
        var ownerClues = PointsTo(owner);
        var triggerClues = PointsTo(chain.Trigger.Resident);
        var misleading = _single.Count(s => !Solved(chain, s.Table) && Touches(chain, Table.Compare(_baseTable, s.Table)));
        var length = chain.Losses.Select(id => Length(_base, chain, id)).Max();
        return
        [
            new("F1", chain.Losses.All(id => _base.Losses.Any(l => l.Item.Id == id)), "Der Verlust tritt ohne Anruf ein"),
            new("F2", works.Count == found.Count && works.Count > 0, $"{works.Count} von {found.Count} hinterlegten Lösungen wirken, höchstens {limit} Anrufe"),
            new("F3", share <= 3 && solving.Count > 0, $"{share:0.00} % der erlaubten Einzelanrufe lösen, erlaubt sind 3 %"),
            new("F4", legal, "Jede nötige Karte und Person lässt sich vorher finden"),
            new("F5", ownerClues >= 2 && triggerClues >= 2, $"{ownerClues} Spuren zum Besitzer, {triggerClues} zum Auslöser, nötig je 2"),
            new("F6", misleading > 0, $"{misleading} falsche Anrufe verändern den Tisch sichtbar"),
            new("F7", length is >= 3 and <= 5, $"{length} Glieder, erlaubt 3 bis 5"),
        ];
    }

    /// <summary>
    /// Eine Kette, die erst ein Anruf auslöst. F3 und F6 fragen nach blindem Probieren an einem Verlust, den es hier ohne Anruf
    /// nicht gibt. Alles andere gilt für den Tag mit diesen Anrufen.
    /// </summary>
    private IReadOnlyList<Finding> CheckProvoked(Chain chain)
    {
        var limit = _town.Balance.CallsPerAct[chain.Act - 1];
        DayResult Play(IEnumerable<SolutionStep> steps) => DaySimulator.SimulateDay(_town, _seed, [.. steps.Select(s => s.ToCall()).OrderBy(c => c.Minute)]);
        var day = Play(chain.Provoked);
        var works = chain.Solutions.Count(s => s.Count + chain.Provoked.Count <= limit
            && Solved(chain, Table.At(Play([.. chain.Provoked, .. s]), _town.Day.End)));
        var legal = chain.Provoked.Concat(chain.Solutions.SelectMany(s => s)).Select(s => s.ToCall()).All(c =>
            CallValidator.Check(_town, Knowledge with { Minute = c.Minute, Act = chain.Act }, c.ResidentId, c.Intent, c.ClueCardId) == CallProblem.None);
        var owner = PointsTo(day.Losses.FirstOrDefault(l => chain.Losses.Contains(l.Item.Id))?.OwnerId ?? 0);
        var trigger = PointsTo(chain.Trigger.Resident);
        var length = chain.Losses.Select(id => Length(day, chain, id)).Max();

        // Wer den Brief rettet, hält den Zug auf. Dagegen hilft kein weiterer Anruf, nur der eine weniger.
        var solutions = chain.Signal is null
            ? new Finding("F2", works == chain.Solutions.Count && works > 0, $"{works} von {chain.Solutions.Count} hinterlegten Lösungen wirken, höchstens {limit} Anrufe")
            : new Finding("F2", BestDays().All(d => Solved(chain, d)), "Ohne den auslösenden Anruf fährt der Zug am Tag des Festes ab");
        return
        [
            new("F1", Solved(chain, _baseTable) && chain.Losses.All(id => day.Losses.Any(l => l.Item.Id == id)), "Der Verlust tritt nur nach dem auslösenden Anruf ein"),
            solutions,
            new("F4", legal, "Jede nötige Karte und Person lässt sich vorher finden"),
            new("F5", owner >= 2 && trigger >= 2, $"{owner} Spuren zum Besitzer, {trigger} zum Auslöser, nötig je 2"),
            new("F7", length is >= 3 and <= 5, $"{length} Glieder, erlaubt 3 bis 5"),
        ];
    }

    /// <summary>Der eigene Zettel lässt sich nicht verhindern, nur verstehen. F2, F3 und F5 bis F7 fragen nach einer Lösung durch Anrufe.</summary>
    private IReadOnlyList<Finding> CheckOwn(Chain chain, Own own)
    {
        bool Lies(TableState table, int id) => table.Items.Any(i => i.Loss.Item.Id == id);
        var best = BestDays();
        var terms = best.SelectMany(t => t.Items).SelectMany(i => i.Clues.SelectMany(c => c.Terms).Append(i.Kind)).ToHashSet();
        var blanks = _town.Notebook.First(n => n.Chain == chain.Key).Blanks.Values;
        return
        [
            new("F1", SingleTables.Append(_baseTable).Concat(best).All(t => Lies(t, own.Slip.Id)), "Der Zettel liegt jeden Sonntag da, gleich wer angerufen wird"),
            new("F4", best.Count > 0 && best.All(t => Lies(t, own.Ticket.Id)) && blanks.All(terms.Contains), "Am Tag des Festes liegt jeder nötige Begriff auf dem Tisch"),
        ];
    }

    /// <summary>Der Tisch am Abend nach jeder hinterlegten Lösung der Brücke.</summary>
    private List<TableState> BestDays() =>
        [.. _town.Chains.Where(c => c.Parade is not null).SelectMany(c => c.Solutions)
            .Select(s => Table.At(DaySimulator.SimulateDay(_town, _seed, [.. s.Select(x => x.ToCall())]), _town.Day.End))];

    /// <summary>Welche Einzelanrufe die Kette lösen, zusammengefasst ohne Uhrzeit, mit der Zahl der Minuten.</summary>
    public IReadOnlyList<(int Resident, CallIntent Intent, string Card, int Minutes)> Solving(Chain chain) =>
        [.. _single.Where(s => Solved(chain, s.Table))
            .GroupBy(s => (s.Call.ResidentId, s.Call.Intent, s.Call.ClueCardId))
            .Select(g => (g.Key.ResidentId, g.Key.Intent, g.Key.ClueCardId, g.Sum(s => s.Minutes)))
            .OrderByDescending(x => x.Item4).ThenBy(x => x.ClueCardId, StringComparer.Ordinal)];

    public TownState Town => _town;

    /// <summary>F11: Einzelanrufe, die mehr als eine Bedingung der Brücke auf einmal lösen.</summary>
    public IReadOnlyList<Call> SolvingTwoConditions()
    {
        var before = Outcomes.SolvedConditions(_base).Count;
        return [.. _single.Where(s => s.Conditions > before + 1).Select(s => s.Call)];
    }

    /// <summary>F9 gilt für den ganzen Tag: Fundstücke je angefangener Stunde.</summary>
    public IReadOnlyList<(int Hour, int Count)> ItemsPerHour() =>
        [.. Enumerable.Range(_town.Day.Start / 60, (_town.Day.End - _town.Day.Start) / 60 + 1)
            .Select(h => (h, _baseTable.Items.Count(i => i.Loss.Minute / 60 == h)))];

    public static bool Solved(Chain chain, TableState evening) => !evening.Items.Any(i => chain.Losses.Contains(i.Loss.Item.Id));

    /// <summary>
    /// Alle Einzelanrufe mit allem Wissen, das sie selbst nach und nach freilegen. Ein Anruf wirkt zwischen zwei Ereignissen
    /// immer gleich, deshalb genügt eine Rechnung je Abschnitt.
    /// </summary>
    private void Explore()
    {
        var marks = _base.Log.Events.Select(e => e.Minute).Append(_town.Day.Start).Distinct().Order().ToList();
        var done = new Dictionary<Call, (TableState Table, int Conditions)>();
        for (var before = -1; before != done.Count;)
        {
            before = done.Count;
            var open = marks.SelectMany(m => CallValidator.LegalCalls(_town, Knowledge with { Minute = m })).Where(c => !done.ContainsKey(c)).ToList();
            foreach (var (call, day) in open.AsParallel().AsOrdered().Select(c => (c, DaySimulator.SimulateDay(_town, _seed, [c])))
                .Select(d => (d.c, (Table.At(d.Item2, _town.Day.End), Outcomes.SolvedConditions(d.Item2).Count))))
            {
                done[call] = day;
            }

            Knowledge = done.Values.Select(d => d.Table).Aggregate(Knowledge, Learn);
        }

        _single.AddRange(done.Select(d =>
        {
            var next = marks.IndexOf(d.Key.Minute) + 1;
            return (d.Key, (next < marks.Count ? marks[next] : _town.Day.End) - d.Key.Minute, d.Value.Table, d.Value.Conditions);
        }));
    }

    private static LoopState Learn(LoopState state, TableState table) => state with
    {
        Connections = state.Connections.Union(table.Items.Select(i => i.Loss.OwnerId).Where(id => id != 0)),
        Cards = state.Cards.Union(table.Items.SelectMany(i => i.Clues.Select(c => c.Card?.Id).OfType<string>()
            .Append($"gegenstand:{i.Kind}").Select(c => new CardSource(c, i.Loss.OwnerId)))),
    };

    /// <summary>Verschiedene Spuren, die auf die Person, ihr Tier oder einen Vermerk in ihrer Kartei führen.</summary>
    private int PointsTo(int residentId)
    {
        if (residentId == 0)
        {
            return 0;
        }

        var person = _town.Resident(residentId);
        var cards = person.Notes.SelectMany(n => n.Cards)
            .Append($"person:{person.Key}")
            .Concat(_town.Animals.Where(a => a.Owner == residentId).Select(a => $"person:{a.Key}")).ToHashSet();
        return _single.Select(s => s.Table).Append(_baseTable).SelectMany(t => t.Items)
            .SelectMany(i => i.Clues.Where(c => c.Card is not null && cards.Contains(c.Card.Id)).Select(c => (i.Kind, c.TextKey)))
            .Distinct().Count();
    }

    private static bool Touches(Chain chain, TableDiff diff) =>
        diff.Appeared.Count > 0
        || diff.Vanished.Any(i => chain.Losses.Contains(i.Loss.Item.Id))
        || diff.Changed.Any(c => chain.Losses.Contains(c.After.Loss.Item.Id));

    private static int Length(DayResult day, Chain chain, int item)
    {
        if (day.Losses.FirstOrDefault(l => l.Item.Id == item) is not { } loss)
        {
            return 0;
        }

        // Ein Verlust kann mehrere Ursachen haben. Gezählt wird der längste Weg, der beim Auslöser beginnt.
        var longest = new Dictionary<int, int>();
        foreach (var e in day.Log.Ancestry(loss.EventId).OrderBy(e => e.Id))
        {
            var before = e.CauseIds.Select(c => longest.GetValueOrDefault(c)).DefaultIfEmpty(0).Max();
            longest[e.Id] = before == 0 ? (e.RuleId == chain.Trigger.Rule ? 1 : 0) : before + (Links.Contains(e.RuleId) ? 1 : 0);
        }

        return longest[loss.EventId];
    }
}
