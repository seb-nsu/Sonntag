namespace Sonntag.Core.Loop;

using System.Collections.Immutable;
using Sonntag.Core.Calls;

/// <summary>Karte und Person, aus deren Gegenstand sie stammt.</summary>
public readonly record struct CardSource(string CardId, int ResidentId);

/// <summary>Anruf, der am Ende des Tages nichts auf dem Tisch verändert hatte.</summary>
public sealed record RefutedCall(int Loop, Call Call);

/// <summary>
/// Der ganze Spielstand. Nummer, Uhrzeit und Anrufe gelten für die laufende Schleife,
/// alles unter „Wissen“ überlebt sie.
/// </summary>
public sealed record LoopState
{
    public int Number { get; init; } = 1;
    public int Act { get; init; } = 1;
    public required ulong Seed { get; init; }
    public required int Minute { get; init; }
    public ImmutableArray<Call> Calls { get; init; } = [];

    /// <summary>Der Fundbeamte hat den Zug genommen. Damit endet die Schleife.</summary>
    public bool Left { get; init; }

    /// <summary>Sonderschicht dieses Sonntags, sonst null.</summary>
    public string? Shift { get; init; }

    // Wissen
    public ImmutableHashSet<int> Connections { get; init; } = [];
    public ImmutableHashSet<CardSource> Cards { get; init; } = [];
    public ImmutableHashSet<string> Terms { get; init; } = [];
    public ImmutableDictionary<string, ImmutableDictionary<string, string>> Blanks { get; init; } =
        ImmutableDictionary<string, ImmutableDictionary<string, string>>.Empty;
    public ImmutableHashSet<string> Confirmed { get; init; } = [];
    public ImmutableArray<RefutedCall> Refuted { get; init; } = [];

    /// <summary>Harmlose Fundstücke, die schon unter der Lupe lagen. Sie halten das Vorspulen nicht mehr an.</summary>
    public ImmutableHashSet<int> Strays { get; init; } = [];

    /// <summary>Schleife, in der zuletzt ein Satz bestätigt wurde oder ein Akt begann. Danach richten sich die Hinweise. 0 heißt: Stand von früher.</summary>
    public int Progress { get; init; }

    /// <summary>Frühere Schleifen für die Zeitleiste, die älteste zuerst.</summary>
    public ImmutableArray<LoopRecord> History { get; init; } = [];
    public ImmutableArray<SavedCallChain> Saved { get; init; } = [];

    /// <summary>Der Fundbeamte ist schon einmal abgefahren. Seitdem gibt es Sonderschichten.</summary>
    public bool Finished { get; init; }
    public ImmutableHashSet<string> ShiftsDone { get; init; } = [];
}
