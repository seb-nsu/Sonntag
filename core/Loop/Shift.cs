namespace Sonntag.Core.Loop;

using System.Text.Json.Serialization;
using Sonntag.Core.Calls;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;

/// <summary>
/// Eine Sonderschicht: derselbe Sonntag mit einer Aufgabe und eigenen Regeln für das Telefon. Es gibt sie erst nach dem wahren Ende.
/// Name und Aufgabe stehen unter „schicht.key“ und „schicht.key.text“.
/// </summary>
public sealed record Shift
{
    public required string Key { get; init; }

    /// <summary>So viele Anrufe sind in dieser Schicht erlaubt.</summary>
    public required int Calls { get; init; }

    /// <summary>Vorher bleibt die Leitung stumm.</summary>
    [JsonConverter(typeof(ClockConverter))]
    public int Earliest { get; init; }

    /// <summary>Nur dieses Anliegen ist erlaubt.</summary>
    public CallIntent? Only { get; init; }

    /// <summary>So gut muss der Tag mindestens ausgehen. Ohne Ziel ist es ein freier Sonntag, den man nicht bestehen kann.</summary>
    public Outcome? Goal { get; init; }

    /// <summary>So viele Dinge dürfen die Leute höchstens verlieren. Der eigene Zettel und die Fahrkarte zählen nicht.</summary>
    public int? MostLost { get; init; }

    /// <summary>Nur für Tests: ein Weg, der die Aufgabe löst. Das Spiel liest das nie.</summary>
    public IReadOnlyList<SolutionStep> Solution { get; init; } = [];

    public bool Allows(int minute, CallIntent intent) => minute >= Earliest && (Only is null || Only == intent);

    public bool Solved(DayResult day) => Goal is { } goal && Outcomes.Of(day) >= goal && (MostLost is null || LostBy(day) <= MostLost);

    /// <summary>Wie viele Dinge die Leute an diesem Tag verlieren.</summary>
    public static int LostBy(DayResult day) => day.Losses.Count(l => l.OwnerId != 0);
}
