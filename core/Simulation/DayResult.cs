namespace Sonntag.Core.Simulation;

using Sonntag.Core.Clues;
using Sonntag.Core.Items;
using Sonntag.Core.Town;

public sealed record DayResult(TownState Town, EventLog Log, IReadOnlyList<Loss> Losses);

/// <summary>Ein Fundstück auf dem Tisch mit seinen Spuren.</summary>
public sealed record FoundItem(Loss Loss, IReadOnlyList<Clue> Clues)
{
    public string Kind => Loss.Item.Item;
}

public sealed record TableState(int Minute, IReadOnlyList<FoundItem> Items);

public sealed record TableDiff(
    IReadOnlyList<FoundItem> Appeared,
    IReadOnlyList<FoundItem> Vanished,
    IReadOnlyList<(FoundItem Before, FoundItem After)> Changed)
{
    public bool IsEmpty => Appeared.Count + Vanished.Count + Changed.Count == 0;
}

public static class Table
{
    public static TableState At(DayResult day, int minute) =>
        new(minute, [.. day.Losses.Where(l => l.Minute <= minute).Select(l => new FoundItem(l, ClueBuilder.Build(day, l)))]);

    public static TableDiff Compare(TableState before, TableState after)
    {
        FoundItem? Same(TableState table, FoundItem item) => table.Items.FirstOrDefault(i => i.Loss.Item.Id == item.Loss.Item.Id);
        return new TableDiff(
            [.. after.Items.Where(i => Same(before, i) is null)],
            [.. before.Items.Where(i => Same(after, i) is null)],
            [.. before.Items.Select(b => (Before: b, After: Same(after, b)))
                .Where(p => p.After is not null && Signature(p.Before) != Signature(p.After))
                .Select(p => (p.Before, p.After!))]);
    }

    private static string Signature(FoundItem item) =>
        item.Loss.Minute + ";" + string.Join(";", item.Clues.Select(c => c.TextKey + "=" + string.Join(",", c.Args)));
}
