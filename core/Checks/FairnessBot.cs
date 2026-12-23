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
    /// <summary>
    /// Schleife, in der das Ziel des Akts zum ersten Mal erreicht ist, oder 0. In Akt 1 ist das ein Tag ohne Verluste,
    /// danach ein Tag, an dem niemand auf der Brücke zu Schaden kommt und sie hält.
    /// </summary>
    public static int FirstSolvedLoop(TownState town, ulong seed, int maxLoops, int act = 1, bool wholeGame = false)
    {
        var engine = new LoopEngine(town, 1, act);
        for (var loop = 1; loop <= maxLoops; loop++)
        {
            town = engine.Town;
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
            if (engine.Outcome is { } o ? o >= Outcome.Held : !wholeGame && town.Chains.All(c => ChainChecker.Solved(c, engine.TableNow)))
            {
                return loop;
            }

            if (wholeGame)
            {
                FillNotebook(engine);
            }

            engine.NextLoop();
        }

        return 0;
    }

    /// <summary>
    /// Schleife ab Spielbeginn, in der die Brücke zum ersten Mal hält, oder 0 (F10). Der Bot fängt in Akt 1 an und kommt
    /// weiter, sobald er alle Begriffe des Notizbuchs gesehen hat. Schneller kann kein Mensch sein.
    /// </summary>
    public static int BridgeLoop(TownState town, ulong seed, int maxLoops) => FirstSolvedLoop(town, seed, maxLoops, act: 1, wholeGame: true);

    private static void FillNotebook(LoopEngine engine)
    {
        foreach (var entry in engine.Town.Notebook.Where(e => e.Blanks.Values.All(engine.KnownTerms.Contains)))
        {
            foreach (var (blank, term) in entry.Blanks)
            {
                engine.Fill(entry.Chain, blank, term);
            }
        }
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
