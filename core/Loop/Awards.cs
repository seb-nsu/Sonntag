namespace Sonntag.Core.Loop;

using Sonntag.Core.Simulation;

/// <summary>
/// Erfolge. Sie ergeben sich allein aus der Partie, das Spiel merkt sie sich nur und meldet sie weiter.
/// Zu jedem gibt es „erfolg.key“ und „erfolg.key.text“. Bei Steam heißen sie genauso, in Großbuchstaben.
/// </summary>
public static class Awards
{
    /// <summary>So viele harmlose Fundstücke müssen unter der Lupe gelegen haben. Nicht alle gibt es in jedem Akt.</summary>
    public const int StraysNeeded = 5;

    private static readonly (string Key, Func<LoopEngine, bool> Earned)[] List =
    [
        ("erster_satz", g => !g.State.Confirmed.IsEmpty),
        ("trocken", g => g.DayOver && !Lost(g, "uhr")),
        ("morgen", g => Understood(g, 1)),
        ("mittag", g => Understood(g, 2)),
        ("fundbuero", g => g.State.Strays.Count >= StraysNeeded),
        ("nochmal", g => g.State.Calls.GroupBy(c => c.ResidentId).Any(c => c.Count() > 1)),
        ("gut_gemeint", g => g.Outcome == Outcome.Accident),
        ("niemand_drauf", g => g.Outcome == Outcome.Saved),
        ("bruecke_haelt", g => g.Outcome is Outcome.Held or Outcome.Festival or Outcome.Complete),
        ("fest", g => g.Outcome is Outcome.Festival or Outcome.Complete),
        ("fuenf_anrufe", g => g.State.Act == 3 && g.Outcome is (Outcome.Festival or Outcome.Complete) && !Lost(g, "strauss") && !Lost(g, "holzpferd")),
        ("abfahrt", g => g.State.Left),
        ("ueberstunden", g => g.WholeTown.Shifts.Where(s => s.Goal is not null).All(s => g.State.ShiftsDone.Contains(s.Key))),
    ];

    public static IReadOnlyList<string> All { get; } = [.. List.Select(a => a.Key)];

    /// <summary>In der Demo gibt es nur, was der erste Akt hergibt.</summary>
    public static IReadOnlyList<string> Demo { get; } = ["erster_satz", "trocken", "morgen", "nochmal"];

    /// <summary>Würde das Ende verraten. Steht verborgen in der Liste, bis man es hat.</summary>
    public static IReadOnlyList<string> Hidden { get; } = ["gut_gemeint", "niemand_drauf", "bruecke_haelt", "fest", "fuenf_anrufe", "abfahrt", "ueberstunden"];

    /// <summary>Was die Partie in diesem Augenblick erfüllt.</summary>
    public static IEnumerable<string> Earned(LoopEngine game) => List.Where(a => a.Earned(game)).Select(a => a.Key);

    private static bool Understood(LoopEngine g, int act) => g.WholeTown.Chains.Where(c => c.Act == act).All(c => g.State.Confirmed.Contains(c.Key)) && g.WholeTown.Chains.Any(c => c.Act == act);

    private static bool Lost(LoopEngine g, string item) => g.Day.Losses.Any(l => l.Item.Item == item);
}
