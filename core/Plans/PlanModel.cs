namespace Sonntag.Core.Plans;

using System.Text.Json.Serialization;
using Sonntag.Core.Calls;
using Sonntag.Core.Items;

public sealed record Ride
{
    public required int Line { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Departure { get; init; }
}

/// <summary>Ein Termin: wann die Person losgeht, wohin und was sie dabei hat.</summary>
public sealed record PlanEntry
{
    public required int Id { get; init; }
    public required int Actor { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int Depart { get; init; }
    public required string Place { get; init; }
    public int Duration { get; init; }

    /// <summary>Kür: Wer vor dem Ort gewarnt ist, geht stattdessen zu Alternative oder gar nicht.</summary>
    public bool Optional { get; init; }
    public string? Alternative { get; init; }
    public Ride? Ride { get; init; }

    /// <summary>Tier, das an der Leine mitgeht.</summary>
    public int? Walks { get; init; }
    public IReadOnlyList<ItemInstance> Carry { get; init; } = [];
}

/// <summary>Zustand, der schon am Morgen gilt. Note verweist auf den Kartei-Vermerk, der ihn verrät (F8).</summary>
public sealed record Precondition(int Item, string State, string Note);

public sealed record SolutionStep
{
    [JsonConverter(typeof(ClockConverter))]
    public required int Latest { get; init; }
    public required int Resident { get; init; }
    public required CallIntent Intent { get; init; }
    public required string Card { get; init; }
}

/// <summary>Eine Kausalkette. Sie schafft nur Voraussetzungen, den Verlauf rechnet die Simulation.</summary>
public sealed record Chain
{
    public required string Key { get; init; }
    public required int Act { get; init; }
    public required string Weight { get; init; }
    public required IReadOnlyList<PlanEntry> Plans { get; init; }
    public IReadOnlyList<Precondition> Preconditions { get; init; } = [];

    /// <summary>Nur für Prüfung und Tests. Die Simulation liest das nie.</summary>
    public IReadOnlyList<IReadOnlyList<SolutionStep>> Solutions { get; init; } = [];
}
