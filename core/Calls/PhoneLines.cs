namespace Sonntag.Core.Calls;

using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;

/// <summary>
/// Welchen Satz jemand am Telefon sagt. Er hängt nur an Dingen, die der Spieler schon gesehen hat:
/// Die Antwort verrät nie, ob ein Anruf etwas ändert, das zeigt erst der Abend.
/// </summary>
public static class PhoneLines
{
    public const string First = "hallo";
    public const string Again = "hallo_wieder";
    public const string Missing = "hallo_vermisst";
    public const string Bridge = "bruecke";

    public static IReadOnlyList<string> All { get; } =
        [First, Again, Missing, Bridge, .. Enum.GetNames<CallIntent>().SelectMany(i => new[] { i, i + "2" })];

    /// <summary>
    /// Die Sätze zum letzten Anruf dieser Schleife. Ist die Brücke mit Menschen darauf gebrochen, legt die Person nach einem Satz auf, und Answer ist null.
    /// </summary>
    public static (string Hello, string? Answer) For(LoopEngine engine)
    {
        var state = engine.State;
        var call = state.Calls[^1];
        if (state.Minute >= engine.Town.Day.Bridge.Minute && engine.Town.Chains.Any(c => c.Parade is not null) && Outcomes.Of(engine.Day) == Outcome.Catastrophe)
        {
            return (Bridge, null);
        }

        var hello = state.Calls.SkipLast(1).Any(c => c.ResidentId == call.ResidentId) ? Again
            : engine.TableNow.Items.Any(i => i.Loss.OwnerId == call.ResidentId) ? Missing : First;

        // Jeden zweiten Sonntag die andere Fassung, und innerhalb eines Tages im Wechsel.
        return (hello, call.Intent + ((state.Number + state.Calls.Length) % 2 == 0 ? "" : "2"));
    }
}
