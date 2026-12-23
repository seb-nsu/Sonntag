namespace Sonntag.Core.Simulation;

using System.Collections.Immutable;

public sealed record SimEvent(
    int Id,
    int Minute,
    string RuleId,
    int ActorId,
    int PlaceId,
    int? SpotId,
    int? ItemId,
    ImmutableArray<int> OtherActorIds,
    string? State,
    ImmutableArray<int> CauseIds)
{
    /// <summary>Inhalt ohne Kennungen. Zwei Tagesverläufe werden darüber verglichen.</summary>
    public string Content =>
        $"{Clock.Format(Minute)}|{RuleId}|{ActorId}|{PlaceId}|{SpotId}|{ItemId}|{string.Join('+', OtherActorIds)}|{State}";
}

/// <summary>Protokoll eines Tages. Die Kennung eines Ereignisses ist seine Stelle in der Liste.</summary>
public sealed class EventLog(IReadOnlyList<SimEvent> events)
{
    public IReadOnlyList<SimEvent> Events { get; } = events;

    public SimEvent this[int id] => Events[id];

    /// <summary>Das Ereignis und alles, was dazu geführt hat, das Jüngste zuerst.</summary>
    public IReadOnlyList<SimEvent> Ancestry(int id)
    {
        var seen = new SortedSet<int>();
        var open = new Stack<int>([id]);
        while (open.TryPop(out var next))
        {
            if (seen.Add(next))
            {
                foreach (var cause in Events[next].CauseIds)
                {
                    open.Push(cause);
                }
            }
        }

        return [.. seen.Reverse().Select(i => Events[i])];
    }
}
