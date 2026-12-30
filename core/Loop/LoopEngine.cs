namespace Sonntag.Core.Loop;

using System.Collections.Immutable;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Items;
using Sonntag.Core.Notebook;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

public enum NoteResult
{
    /// <summary>Eingetragen. Es fehlen noch Lücken, oder mehr als eine ist falsch: beides verrät das Notizbuch nicht.</summary>
    Noted,
    OneWrong,
    Confirmed,
    AlreadyConfirmed,
    UnknownBlank,

    /// <summary>Der Begriff stammt aus keiner gesehenen Spur.</summary>
    UnknownTerm,
}

/// <summary>Führt eine Partie: Uhr, Tisch, Lupe, Telefon, Notizbuch und Neubeginn. Textspiel und Godot nutzen dieselbe Klasse.</summary>
public sealed class LoopEngine
{
    public LoopEngine(TownState town, ulong seed, int act = 1)
        : this(town, new LoopState { Seed = seed, Act = act, Minute = town.Day.Start })
    {
        See();
    }

    /// <summary>Setzt eine gespeicherte Partie fort.</summary>
    public LoopEngine(TownState town, LoopState state)
    {
        WholeTown = town;
        Town = town.ForAct(state.Act);
        State = state.Progress > 0 ? state : state with { Progress = state.Number };
        State = State with { Finished = State.Finished || State.Left };
        Day = DaySimulator.SimulateDay(Town, state.Seed, state.Calls);
    }

    /// <summary>Die Stadt mit allen Akten.</summary>
    public TownState WholeTown { get; }

    /// <summary>Die Stadt, wie der Spieler sie in diesem Akt kennt.</summary>
    public TownState Town { get; private set; }
    public LoopState State { get; private set; }

    /// <summary>Der ganze Tag, auch was noch kommt. Oberflächen zeigen davon nur den Tisch.</summary>
    public DayResult Day { get; private set; }

    public bool DayOver => State.Left || State.Minute >= Town.Day.End;
    public int CallsLeft => CallValidator.Limit(Town, State) - State.Calls.Length;

    /// <summary>Die laufende Sonderschicht, sonst null.</summary>
    public Shift? Shift => CallValidator.ShiftOf(Town, State);

    /// <summary>Die Aufgabe der Sonderschicht ist am Abend erfüllt.</summary>
    public bool ShiftSolved => DayOver && Shift?.Solved(Day) == true;
    public bool TimelineOpen => State.Number >= Timeline.FirstLoop;

    /// <summary>Alle Ketten des Akts sind im Notizbuch bestätigt.</summary>
    public bool ActComplete => Town.Chains.Where(c => c.Act == State.Act).All(c => State.Confirmed.Contains(c.Key));

    /// <summary>Wie der Tag ausging. Erst am Abend, und nur wenn die Brücke schon zur Geschichte gehört.</summary>
    public Outcome? Outcome => DayOver && Town.Chains.Any(c => c.Parade is not null)
        ? State.Left ? Simulation.Outcome.Complete : Outcomes.Of(Day)
        : null;

    /// <summary>Textschlüssel der Geschichte zum Ausgang.</summary>
    public string Story => State.Left ? "ui.ende_Complete_text" : Outcomes.Story(Day);

    /// <summary>Minute, in der der Fundbeamte geht. Nie in einer Sonderschicht, und nur wenn alles verstanden ist, das Fest stattfindet und jemand das Abfahrtssignal gibt.</summary>
    private int? LeavesAt =>
        State.Shift is null && Town.Chains.Select(c => c.Own).OfType<Own>().FirstOrDefault() is { } own
        && Town.Chains.All(c => State.Confirmed.Contains(c.Key)) && Outcomes.Of(Day) == Simulation.Outcome.Festival && !Outcomes.TrainWaits(Day) ? own.TrainAt : null;

    /// <summary>Die laufende Schleife, wie sie später in der Zeitleiste steht.</summary>
    public LoopRecord Current => new(State.Number, State.Minute, State.Calls,
        [.. Day.Losses.Where(l => l.Minute <= State.Minute).Select(l => new Sighting(l.Minute, l.Item.Id, l.Item.Item))]);

    /// <summary>Die letzte Schleife, die der Spieler bis zum Abend erlebt hat.</summary>
    public LoopRecord? LastFullLoop => State.History.LastOrDefault(h => h.LastMinute >= Town.Day.End);

    public TableState TableNow => Table.At(Day, State.Minute);

    /// <summary>Harmlose Fundstücke, die gerade auf dem Tisch liegen. Sie stehen nicht in TableNow, weil sie mit keinem Fall zu tun haben.</summary>
    public IReadOnlyList<Stray> StraysNow => [.. Town.Strays.Where(s => s.Minute <= State.Minute && State.Minute < s.Collected)];

    /// <summary>Lupe für ein harmloses Fundstück. Es bringt keine Karten und keine Begriffe.</summary>
    public FoundItem? InspectStray(int id)
    {
        if (StraysNow.FirstOrDefault(s => s.Id == id) is not { } stray)
        {
            return null;
        }

        State = State with { Strays = State.Strays.Add(id) };
        return Found(stray);
    }

    /// <summary>Ein harmloses Fundstück so, wie die Oberfläche auch die anderen zeigt.</summary>
    public static FoundItem Found(Stray stray) => new(
        new Loss(new ItemInstance { Item = stray.Item, Id = stray.Id }, 0, stray.Minute, 0),
        [.. Enumerable.Range(1, StrayClues).Select(i => new Clue(ClueKind.Cause, $"spur.{stray.Item}.{i}", [], 0, null, []))]);

    public const int StrayClues = 3;

    /// <summary>Lässt die Uhr laufen und gibt zurück, was neu auf dem Tisch liegt. Zurück geht sie nie.</summary>
    public IReadOnlyList<FoundItem> AdvanceTo(int minute)
    {
        var target = Math.Min(minute, Town.Day.End);
        var train = LeavesAt is { } leaves && State.Minute < leaves ? leaves : int.MaxValue;
        target = Math.Min(target, train);
        if (DayOver || target <= State.Minute)
        {
            return [];
        }

        var before = State.Minute;
        State = State with { Minute = target, Left = target == train, Finished = State.Finished || target == train };
        See();
        if (ShiftSolved)
        {
            State = State with { ShiftsDone = State.ShiftsDone.Add(State.Shift!) };
        }

        if (DayOver)
        {
            State = State with { Refuted = State.Refuted.AddRange(State.Calls.Where(HadNoEffect).Select(c => new RefutedCall(State.Number, c))) };
        }

        return [.. TableNow.Items.Where(i => i.Loss.Minute > before)];
    }

    /// <summary>
    /// Unter der Lupe gibt es an diesem Fundstück nichts Neues mehr. Ändert ein Anruf seine Spuren, gilt es wieder als ungesehen.
    /// </summary>
    public bool Examined(FoundItem item) =>
        State.Strays.Contains(item.Loss.Item.Id)
        || CardsOf(item).All(c => State.Cards.Contains(new CardSource(c.Id, item.Loss.OwnerId))) && TermsOf(item).All(State.Terms.Contains);

    private static IEnumerable<ClueCard> CardsOf(FoundItem item) => item.Clues.Select(c => c.Card).OfType<ClueCard>().Prepend(new(CardKind.Item, item.Kind));

    private static IEnumerable<string> TermsOf(FoundItem item) => item.Clues.SelectMany(c => c.Terms).Append(item.Kind);

    /// <summary>Lupe: macht die Spuren des Fundstücks (ab 1 gezählt) zu Karten und Begriffen.</summary>
    public FoundItem? Inspect(int number, out IReadOnlyList<ClueCard> newCards)
    {
        newCards = [];
        var items = TableNow.Items;
        if (number < 1 || number > items.Count)
        {
            return null;
        }

        var item = items[number - 1];
        var known = CallValidator.KnownCards(Town, State);
        List<ClueCard> cards = [.. CardsOf(item)];
        newCards = [.. cards.Where(c => !known.Contains(c.Id)).Distinct()];
        State = State with
        {
            Cards = State.Cards.Union(cards.Select(c => new CardSource(c.Id, item.Loss.OwnerId))),
            Terms = State.Terms.Union(TermsOf(item)),
        };
        return item;
    }

    /// <summary>Ein Anruf in der laufenden Minute. Der Tag wird danach neu gerechnet, bis hierher bleibt er gleich.</summary>
    public CallProblem PlaceCall(int residentId, CallIntent intent, string cardId)
    {
        var problem = CallValidator.Check(Town, State, residentId, intent, cardId);
        if (problem == CallProblem.None)
        {
            State = State with { Calls = State.Calls.Add(new Call(State.Minute, residentId, intent, cardId)) };
            Day = DaySimulator.SimulateDay(Town, State.Seed, State.Calls);
        }

        return problem;
    }

    /// <summary>Beginnt einen neuen Sonntag mit dieser Sonderschicht, ohne Schlüssel einen gewöhnlichen. Vor dem wahren Ende geht das nicht.</summary>
    public bool StartShift(string? key)
    {
        if (!State.Finished || (key is not null && Town.Shifts.All(s => s.Key != key)))
        {
            return false;
        }

        NextLoop();
        State = State with { Shift = key };
        return true;
    }

    /// <summary>Der Sonntag beginnt von vorn. Eine Sonderschicht gilt weiter, bis man eine andere wählt.</summary>
    public void NextLoop()
    {
        State = State with { History = State.History.Add(Current) };
        if (ActComplete && WholeTown.Chains.Any(c => c.Act == State.Act + 1))
        {
            State = State with { Act = State.Act + 1, Progress = State.Number + 1 };
            Town = WholeTown.ForAct(State.Act);
        }

        State = State with { Number = State.Number + 1, Minute = Town.Day.Start, Calls = [], Left = false };
        Day = DaySimulator.SimulateDay(Town, State.Seed, []);
        See();
    }

    /// <summary>Merkt sich die Anrufe dieser Schleife unter einem Namen. Ein gleicher Name wird ersetzt.</summary>
    public bool SaveChain(string name)
    {
        if (State.Calls.IsEmpty)
        {
            return false;
        }

        State = State with { Saved = State.Saved.RemoveAll(c => c.Name == name).Add(new SavedCallChain(name, State.Calls, Current.Seen)) };
        return true;
    }

    /// <summary>So lang darf der Name gemerkter Anrufe sein.</summary>
    public const int NameLength = 40;

    /// <summary>Gibt gemerkten Anrufen einen anderen Namen. Leer oder schon vergeben geht nicht.</summary>
    public bool RenameChain(string name, string wanted)
    {
        wanted = wanted.Trim();
        var at = State.Saved.ToList().FindIndex(c => c.Name == name);
        if (at < 0 || wanted.Length is 0 or > NameLength || (wanted != name && State.Saved.Any(c => c.Name == wanted)))
        {
            return false;
        }

        State = State with { Saved = State.Saved.SetItem(at, State.Saved[at] with { Name = wanted }) };
        return true;
    }

    public void ForgetChain(string name) => State = State with { Saved = State.Saved.RemoveAll(c => c.Name == name) };

    /// <summary>
    /// Wiederholt gespeicherte Anrufe zu ihren Uhrzeiten. Hält an, sobald der Tag anders verläuft als damals
    /// oder ein Anruf nicht mehr möglich ist. Gibt zurück, wie viele Anrufe geführt wurden.
    /// </summary>
    public int Replay(SavedCallChain chain)
    {
        var done = 0;
        foreach (var call in chain.Calls)
        {
            var due = Math.Max(call.Minute, State.Minute);
            var seenThen = chain.Seen.Where(s => s.Minute <= call.Minute);
            var seenNow = Day.Losses.Where(l => l.Minute <= due).Select(l => new Sighting(l.Minute, l.Item.Id, l.Item.Item));
            if (due != call.Minute || !seenThen.SequenceEqual(seenNow))
            {
                break;
            }

            AdvanceTo(call.Minute);
            if (PlaceCall(call.ResidentId, call.Intent, call.ClueCardId) != CallProblem.None)
            {
                break;
            }

            done++;
        }

        return done;
    }

    /// <summary>Begriffe für das Notizbuch: Namen aus der Kartei und alles aus untersuchten Spuren.</summary>
    public IReadOnlyList<string> KnownTerms =>
        [.. Town.Residents.Select(r => r.Key).Concat(Town.Animals.Select(a => a.Key)).Concat(State.Terms).Distinct().Order(StringComparer.Ordinal)];

    /// <summary>Was ohne eigenes Zutun zu den Verlusten einer Kette führt. Leer, solange die Kette nicht bestätigt ist.</summary>
    public IReadOnlyList<SimEvent> CausesOf(string chain)
    {
        if (!State.Confirmed.Contains(chain))
        {
            return [];
        }

        var data = Town.Chains.First(c => c.Key == chain);
        var losses = data.Losses;
        var day = DaySimulator.SimulateDay(Town, State.Seed, [.. data.Provoked.Select(p => p.ToCall())]);
        return [.. day.Losses.Where(l => losses.Contains(l.Item.Id)).SelectMany(l => day.Log.Ancestry(l.EventId)).DistinctBy(e => e.Id).OrderBy(e => e.Id)];
    }

    public ChainEntry? Entry(string chain) => Town.Notebook.FirstOrDefault(e => e.Chain == chain);

    public IReadOnlyDictionary<string, string> Filled(string chain) =>
        State.Blanks.GetValueOrDefault(chain, ImmutableDictionary<string, string>.Empty);

    public NoteResult Fill(string chain, string blank, string term)
    {
        if (Entry(chain) is not { } entry || !entry.Blanks.ContainsKey(blank))
        {
            return NoteResult.UnknownBlank;
        }

        if (State.Confirmed.Contains(chain))
        {
            return NoteResult.AlreadyConfirmed;
        }

        if (!KnownTerms.Contains(term))
        {
            return NoteResult.UnknownTerm;
        }

        var filled = State.Blanks.GetValueOrDefault(chain, ImmutableDictionary<string, string>.Empty).SetItem(blank, term);
        State = State with { Blanks = State.Blanks.SetItem(chain, filled) };
        if (filled.Count < entry.Blanks.Count)
        {
            return NoteResult.Noted;
        }

        if (!entry.Confirm(filled, out var wrong))
        {
            return wrong == 1 ? NoteResult.OneWrong : NoteResult.Noted;
        }

        State = State with { Confirmed = State.Confirmed.Add(chain), Progress = State.Number };
        return NoteResult.Confirmed;
    }

    /// <summary>Wessen Gegenstand auf dem Tisch liegt, der bleibt für immer erreichbar.</summary>
    private void See() =>
        State = State with { Connections = State.Connections.Union(TableNow.Items.Select(i => i.Loss.OwnerId).Where(id => id != 0)) };

    private bool HadNoEffect(Call call)
    {
        var without = DaySimulator.SimulateDay(Town, State.Seed, [.. State.Calls.Where(c => c != call)]);
        return Table.Compare(Table.At(without, Town.Day.End), Table.At(Day, Town.Day.End)).IsEmpty;
    }
}
