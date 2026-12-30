namespace Sonntag.Core.Loop;

using System.Text.Json;
using System.Text.Json.Serialization;
using Sonntag.Core.Town;

/// <summary>Spielstand als JSON. Gespeichert wird nur LoopState, den Tag rechnet das Laden neu.</summary>
public static class SaveGame
{
    public const int Version = 1;

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    private sealed record File(int Version, LoopState State);

    public static string Write(LoopEngine engine) => JsonSerializer.Serialize(new File(Version, engine.State), Json);

    /// <summary>Gibt null zurück, wenn der Stand unlesbar ist, aus einer anderen Fassung stammt oder nicht zur Stadt passt.</summary>
    public static LoopEngine? Read(TownState town, string json)
    {
        try
        {
            return JsonSerializer.Deserialize<File>(json, Json) is { Version: Version, State: { } state }
                && state.Act >= 1 && state.Act <= town.Balance.CallsPerAct.Count
                && state.Minute >= town.Day.Start && state.Minute <= town.Day.End
                && state.Calls.All(c => town.Residents.Any(r => r.Id == c.ResidentId))
                && (state.Shift is null || town.Shifts.Any(s => s.Key == state.Shift))
                ? new LoopEngine(town, state)
                : null;
        }
        catch (Exception e) when (e is JsonException or FormatException or ArgumentException or KeyNotFoundException or NotSupportedException)
        {
            return null;
        }
    }
}
