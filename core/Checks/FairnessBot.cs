namespace Sonntag.Core.Checks;

using Sonntag.Core.Loop;
using Sonntag.Core.Random;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;

/// <summary>
/// Spielt ohne Verstand: untersucht alles, ruft zu zufälligen Minuten zufällig an und merkt sich nichts als Karten.
/// Je länger er bis zur Lösung braucht, desto weniger trägt blindes Probieren.
/// </summary>
public static class FairnessBot
{
    /// <summary>Schleife, in der zum ersten Mal ein Tag ohne einen Verlust der Ketten endet, oder 0.</summary>
    public static int FirstSolvedLoop(TownState town, ulong seed, int maxLoops)
    {
        var engine = new LoopEngine(town, 1);
        for (var loop = 1; loop <= maxLoops; loop++)
        {
            var slots = Enumerable.Range(0, engine.CallsLeft)
                .Select(i => town.Day.Start + (int)(StableHash.Hash(seed, loop, "bot.minute", i) % 300)).Order().ToList();
            for (var i = 0; i < slots.Count; i++)
            {
                Look(engine, slots[i]);
                var calls = Calls.CallValidator.LegalCalls(town, engine.State);
                if (calls.Count > 0)
                {
                    var pick = calls[(int)(StableHash.Hash(seed, loop, "bot.call", i) % (ulong)calls.Count)];
                    engine.PlaceCall(pick.ResidentId, pick.Intent, pick.ClueCardId);
                }
            }

            Look(engine, town.Day.End);
            if (town.Chains.All(c => ChainChecker.Solved(c, engine.TableNow)))
            {
                return loop;
            }

            engine.NextLoop();
        }

        return 0;
    }

    private static void Look(LoopEngine engine, int minute)
    {
        engine.AdvanceTo(minute);
        for (var i = 1; i <= engine.TableNow.Items.Count; i++)
        {
            engine.Inspect(i, out _);
        }
    }
}
