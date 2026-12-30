namespace Sonntag.Core.Loop;

using Sonntag.Core.Calls;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

/// <summary>Randnotiz im Notizbuch. Den Satz dazu baut Wording.</summary>
/// <param name="Chain">Satz, neben dem sie steht.</param>
/// <param name="Key">Textschlüssel. {0} Gegenstand oder Begriff, {1} Uhrzeit, bei Anrufen {0} Person, {1} Uhrzeit, {2} Anliegen, {3} Karte.</param>
public sealed record Hint(string Chain, string Key, string? Thing = null, int? Minute = null, Call? Call = null);

/// <summary>
/// Hilft, wer mehrere Sonntage lang keinen Satz bestätigt hat, in drei Stufen: was fehlt, wo es zu finden ist, wie es geht.
/// Ein Hinweis sagt nur, was der Tag wirklich hergibt.
/// </summary>
public static class Hints
{
    /// <summary>So viele Sonntage ohne Fortschritt vergehen vor dem ersten Hinweis. Jeder weitere bringt die nächste Stufe.</summary>
    public const int Patience = 2;

    public static int Level(LoopState state) => Math.Clamp(state.Number - state.Progress - Patience + 1, 0, 3);

    public static Hint? For(LoopEngine engine)
    {
        var level = Level(engine.State);
        if (level == 0 || engine.State.Left || engine.Shift is not null)
        {
            return null;
        }

        var town = engine.Town;
        if (town.Notebook.FirstOrDefault(e => !engine.State.Confirmed.Contains(e.Chain)) is not { } entry)
        {
            return town.Chains.FirstOrDefault(c => c.Own is not null) is { } own ? Festival(engine, own.Key, level) : null;
        }

        var filled = engine.Filled(entry.Chain);
        var known = engine.KnownTerms;
        var open = entry.Blanks.Where(b => filled.GetValueOrDefault(b.Key) != b.Value).Select(b => b.Value).ToList();
        if (open.FirstOrDefault(t => !known.Contains(t)) is not { } missing)
        {
            var place = open.Select(t => Source(town, engine.State.Seed, t)).FirstOrDefault(s => s is { Call: null });
            return level switch
            {
                1 => new(entry.Chain, "tipp.woerter"),
                2 when place is not null => new(entry.Chain, "tipp.ding", place.Kind, place.Minute),
                2 => new(entry.Chain, "tipp.woerter"),
                _ => new(entry.Chain, "tipp.wort", open[0]),
            };
        }

        if (town.Chains.First(c => c.Key == entry.Chain).Own is not null)
        {
            return Festival(engine, entry.Chain, level);
        }

        return Source(town, engine.State.Seed, missing) switch
        {
            null => null,
            { Several: true } s => Several(engine, town.Chains.First(c => c.Provoked.Count > 1 && c.Key == s.Chain), s, entry.Chain, level),
            { Call: { } call } => Calling(entry.Chain, call, level, "tipp.fehlt_anruf"),
            _ when level == 1 => new(entry.Chain, "tipp.fehlt"),
            var s => new(entry.Chain, "tipp.ansehen", s.Kind, s.Minute),
        };
    }

    /// <param name="Chain">Kette, deren auslösende Anrufe es erst zusammen auf den Tisch bringen.</param>
    public sealed record Origin(string Kind, int Minute, Call? Call, string? Chain = null)
    {
        public bool Several => Chain is not null;
    }


    /// <summary>Fundstück, von dem ein Begriff zu lernen ist: am besten ohne Anruf, sonst nach einem einzelnen aus den Kettendaten, zuletzt nach mehreren.</summary>
    public static Origin? Source(TownState town, ulong seed, string term)
    {
        var single = town.Chains.SelectMany(c => c.Provoked.Concat(c.Solutions.Where(s => s.Count == 1).SelectMany(s => s))).Select(s => s.ToCall()).Distinct().Select(c => (Calls: new[] { c }, Chain: (string?)null));
        var several = town.Chains.Where(c => c.Provoked.Count > 1).Select(c => (c.Provoked.Select(s => s.ToCall()).ToArray(), (string?)c.Key));
        foreach (var (calls, chain) in single.Prepend(([], null)).Concat(several))
        {
            var day = DaySimulator.SimulateDay(town, seed, calls);
            if (Table.At(day, town.Day.End).Items.FirstOrDefault(i => i.Kind == term || i.Clues.Any(x => x.Terms.Contains(term))) is { } item)
            {
                return new(item.Kind, item.Loss.Minute, calls.Length > 0 ? calls[0] : null, chain);
            }
        }

        return null;
    }

    /// <summary>Ein Wort, das mehrere Anrufe am selben Sonntag braucht: Welcher fehlte zuletzt?</summary>
    private static Hint Several(LoopEngine engine, Chain provoked, Origin source, string chain, int level)
    {
        if (level == 1)
        {
            return new(chain, "tipp.fehlt_anrufe");
        }

        var made = engine.LastFullLoop?.Calls ?? [];
        return provoked.Provoked.Select(s => s.ToCall())
            .FirstOrDefault(c => !made.Any(m => m.ResidentId == c.ResidentId && m.Intent == c.Intent && m.ClueCardId == c.ClueCardId && m.Minute <= c.Minute)) is { } call
            ? Calling(chain, call, level, "tipp.wen")
            : new(chain, "tipp.ansehen_anrufe", source.Kind, source.Minute);
    }

    /// <summary>Alles ist verstanden, aber der Tag geht noch nicht gut aus: Was fehlte am letzten vollen Sonntag?</summary>
    private static Hint Festival(LoopEngine engine, string chain, int level)
    {
        var town = engine.Town;
        var day = DaySimulator.SimulateDay(town, engine.State.Seed, engine.LastFullLoop?.Calls ?? []);
        var solved = Outcomes.SolvedConditions(day);
        foreach (var (condition, open) in new (string, Func<Chain, bool>)[] { ("gutachten", c => c.Report is not null), ("strasse", c => c.Items.Any(i => town.Kind(i.Item).TiedTo is { } t && town.Kind(t).BlocksRoad)), ("bolzen", c => c.Deliveries.Count > 0) })
        {
            if (!solved.Contains(condition))
            {
                return Calling(chain, town.Chains.First(open).Solutions.First(s => s.Count == 1)[0].ToCall(), level, "tipp.fest_" + condition);
            }
        }

        return new(chain, Outcomes.TrainWaits(day) ? "tipp.signal" : "tipp.fest");
    }

    private static Hint Calling(string chain, Call call, int level, string first) =>
        new(chain, level switch { 1 => first, 2 => "tipp.wen", _ => "tipp.anruf" }, Minute: call.Minute, Call: call);
}
