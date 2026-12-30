namespace Sonntag.Core.Town;

using System.Text.Json.Serialization;
using Sonntag.Core.Items;

/// <summary>Vermerk in der Kartei. Der Text steht unter „kartei.key“, die Karten sind immer offen.</summary>
public sealed record FileNote
{
    public required string Key { get; init; }
    public IReadOnlyList<string> Cards { get; init; } = [];

    /// <summary>Ab diesem Akt steht der Vermerk in der Kartei.</summary>
    public int Act { get; init; } = 1;
}

public sealed record Resident
{
    public required int Id { get; init; }
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required string Home { get; init; }

    /// <summary>Ab diesem Akt kennt der Spieler die Person.</summary>
    public int Act { get; init; } = 1;

    /// <summary>Merkmale „art:wert“, an denen Spuren die Person erkennen lassen.</summary>
    public IReadOnlyList<string> Marks { get; init; } = [];

    /// <summary>Regelschalter. „hilft_immer“ hilft auch in Eile.</summary>
    public IReadOnlyList<string> Traits { get; init; } = [];
    public IReadOnlyList<FileNote> Notes { get; init; } = [];
}

/// <summary>Tiere handeln in der Simulation, haben aber keinen Plan und kein Telefon.</summary>
public sealed record Animal
{
    public required int Id { get; init; }
    public required string Key { get; init; }
    public required string Name { get; init; }
    public required int Owner { get; init; }
    public required string FavoritePlace { get; init; }
    public required string FavoriteSpot { get; init; }
    public required int RoamMinutes { get; init; }
    public IReadOnlyList<string> Marks { get; init; } = [];
    public IReadOnlyList<ItemInstance> Wears { get; init; } = [];
}

public sealed record Spot
{
    public required int Id { get; init; }
    public required string Key { get; init; }

    /// <summary>Was an Dingen haften bleibt, die hier verloren gehen.</summary>
    public string? Residue { get; init; }
    public bool Water { get; init; }
}

public sealed record Place
{
    public required int Id { get; init; }
    public required string Key { get; init; }
    public int CrossMinutes { get; init; }

    /// <summary>Ab diesem Akt steht der Ort auf dem Stadtplan.</summary>
    public int Act { get; init; } = 1;
    public IReadOnlyList<Spot> Spots { get; init; } = [];
}

public sealed record PathEdge(string A, string B, int Minutes);

public sealed record BusLine
{
    public required int Id { get; init; }
    public required string Key { get; init; }
    public required string Number { get; init; }
    public required int Driver { get; init; }

    /// <summary>Fahrzeit von der ersten bis zur letzten Haltestelle.</summary>
    public required int TravelMinutes { get; init; }

    /// <summary>Die Abfahrten gelten für die erste Haltestelle.</summary>
    public required IReadOnlyList<string> Stops { get; init; }

    [JsonPropertyName("departures")]
    public required IReadOnlyList<string> DepartureTexts
    {
        get;
        init
        {
            field = value;
            Departures = [.. value.Select(Clock.Parse)];
        }
    }

    [JsonIgnore]
    public IReadOnlyList<int> Departures { get; private init; } = [];
}

public sealed record Balance
{
    public required double SecondsPerMinute { get; init; }
    public required IReadOnlyList<int> CallsPerAct { get; init; }
    public required int DelayMinutes { get; init; }
    public required int RescueMinutes { get; init; }
    public required int RecoverMinutes { get; init; }
    public required int SelfRescueMinutes { get; init; }
    public required int SearchMinutes { get; init; }
    public required int RepairMinutes { get; init; }
    public required int SelfRepairMinutes { get; init; }

    /// <summary>So lange brauchen zwei Verbundene, bis sie sich verständigt haben.</summary>
    public required int ConnectMinutes { get; init; }

    /// <summary>So lange lädt jemand nach einer Panne auf der Straße um.</summary>
    public required int UnloadMinutes { get; init; }

    /// <summary>So viel später geht los, wer seine Uhr verloren hat.</summary>
    public required int WithoutWatchMinutes { get; init; }
    public required int HurryBufferMinutes { get; init; }
    public required int MaxClues { get; init; }

    /// <summary>Wahrscheinlichkeit je Verlustregel in Promille.</summary>
    public required IReadOnlyDictionary<string, int> LossPermille { get; init; }
}

public sealed record BridgeRule
{
    [JsonConverter(typeof(ClockConverter))]
    public required int Minute { get; init; }
    public required string Place { get; init; }
    public required string Spot { get; init; }
}

public sealed record DayFrame
{
    [JsonConverter(typeof(ClockConverter))]
    public required int Start { get; init; }

    [JsonConverter(typeof(ClockConverter))]
    public required int End { get; init; }
    public required BridgeRule Bridge { get; init; }
}
