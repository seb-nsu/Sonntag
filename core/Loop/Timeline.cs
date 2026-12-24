namespace Sonntag.Core.Loop;

using System.Collections.Immutable;
using Sonntag.Core.Calls;

/// <summary>Ein Fundstück, das der Spieler in einer Schleife hat ankommen sehen.</summary>
public readonly record struct Sighting(int Minute, int ItemId, string Kind);

/// <summary>Was in einer Schleife bis zu ihrer letzten Minute zu sehen war. Verrät nie mehr als das.</summary>
public sealed record LoopRecord(int Number, int LastMinute, ImmutableArray<Call> Calls, ImmutableArray<Sighting> Seen);

/// <summary>Anrufe mit Uhrzeiten, die der Spieler unter einem Namen wiederholen kann.</summary>
public sealed record SavedCallChain(string Name, ImmutableArray<Call> Calls, ImmutableArray<Sighting> Seen);

public static class Timeline
{
    /// <summary>Ab dieser Schleife ist die Zeitleiste offen.</summary>
    public const int FirstLoop = 3;

    /// <summary>Uhrzeiten, zu denen in früheren Schleifen etwas ankam.</summary>
    public static IReadOnlyList<int> Jumps(IEnumerable<LoopRecord> history) =>
        [.. history.SelectMany(h => h.Seen).Select(s => s.Minute).Distinct().Order()];

    /// <summary>Unterschiede zweier Schleifen, nur bis zu der Minute, die der Spieler in beiden erlebt hat.</summary>
    public static (IReadOnlyList<Sighting> OnlyFirst, IReadOnlyList<Sighting> OnlySecond) Compare(LoopRecord a, LoopRecord b)
    {
        var until = Math.Min(a.LastMinute, b.LastMinute);
        return ([.. a.Seen.Except(b.Seen).Where(s => s.Minute <= until)], [.. b.Seen.Except(a.Seen).Where(s => s.Minute <= until)]);
    }
}
