namespace Sonntag.Core.Plans;

/// <summary>Die Teile aller Ketten, einmal eingesammelt. Die Simulation fragt sie in jeder Minute des Tages.</summary>
public sealed class ChainParts(IReadOnlyList<Chain> chains)
{
    public IReadOnlyList<PlanEntry> Plans { get; } = [.. chains.SelectMany(c => c.Plans)];
    public IReadOnlyList<Crew> Crews { get; } = [.. chains.SelectMany(c => c.Crews)];
    public IReadOnlyList<Delivery> Deliveries { get; } = [.. chains.SelectMany(c => c.Deliveries).OrderBy(d => d.Id)];
    public IReadOnlyList<Report> Report { get; } = [.. chains.Select(c => c.Report).OfType<Report>()];
    public IReadOnlyList<Parade> Parade { get; } = [.. chains.Select(c => c.Parade).OfType<Parade>()];
    public IReadOnlyList<Rehearsal> Rehearsal { get; } = [.. chains.Select(c => c.Rehearsal).OfType<Rehearsal>()];
    public IReadOnlyList<Letter> Letter { get; } = [.. chains.Select(c => c.Letter).OfType<Letter>()];
    public IReadOnlyList<Market> Market { get; } = [.. chains.Select(c => c.Market).OfType<Market>()];
    public IReadOnlyList<Supply> Supply { get; } = [.. chains.Select(c => c.Supply).OfType<Supply>()];
    public IReadOnlyList<Signal> Signal { get; } = [.. chains.Select(c => c.Signal).OfType<Signal>()];
    public IReadOnlyList<Promise> Promise { get; } = [.. chains.Select(c => c.Promise).OfType<Promise>()];
    public IReadOnlyList<Repair> Repair { get; } = [.. chains.Select(c => c.Repair).OfType<Repair>()];
    public IReadOnlyList<Own> Own { get; } = [.. chains.Select(c => c.Own).OfType<Own>()];
}
