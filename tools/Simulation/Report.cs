using Sonntag.Core.Checks;
using Sonntag.Core.Town;

namespace Sonntag.Simulation;

/// <summary>Fairness-Bericht als Markdown. Läuft auch in der CI.</summary>
public static class Report
{
    private const int BotGames = 200;
    private const int BotLoops = 12;

    public static bool Write(TownState town, ulong seed, TextWriter output)
    {
        output.WriteLine("# Fairness-Bericht");
        var acts = town.Chains.Select(c => c.Act).Distinct().Order().ToList();
        return acts.Select(act => WriteAct(town, seed, act, output)).ToList().All(ok => ok);
    }

    private static bool WriteAct(TownState whole, ulong seed, int act, TextWriter output)
    {
        var checker = new ChainChecker(whole, seed, act);
        var town = checker.Town;
        var ok = true;
        output.WriteLine($"\n## Akt {act}\n\n{town.Chains.Count} Ketten, {checker.AllowedCalls} erlaubte Einzelanrufe (Person, Anliegen, Karte und Minute).\n");
        output.WriteLine("| Kette | Regel | | Ergebnis |\n| --- | --- | --- | --- |");
        foreach (var chain in town.Chains)
        {
            foreach (var f in checker.Check(chain))
            {
                ok &= f.Ok;
                output.WriteLine($"| {chain.Key} | {f.Rule} | {(f.Ok ? "ok" : "**FEHLER**")} | {f.Text} |");
            }
        }

        output.WriteLine("\nEinzelanrufe, die eine Kette lösen:\n");
        foreach (var chain in town.Chains.Where(c => c.Provoked.Count == 0 && c.Own is null))
        {
            output.WriteLine($"- {chain.Key}: " + string.Join("; ", checker.Solving(chain)
                .Select(s => $"{town.Resident(s.Resident).Name} {s.Intent} {s.Card} ({s.Minutes} min)")));
        }

        var hours = checker.ItemsPerHour();
        ok &= hours.All(h => h.Count <= 4);
        output.WriteLine($"\nF9, Fundstücke je Stunde (Ziel 1 bis 4): {string.Join(", ", hours.Select(h => $"{h.Hour} Uhr: {h.Count}"))}");

        if (act > 1)
        {
            var two = checker.SolvingTwoConditions();
            ok &= two.Count == 0;
            output.WriteLine($"\nF11: {two.Count} Einzelanrufe lösen mehr als eine Bedingung der Brücke (erlaubt 0)");
        }

        if (act > 1)
        {
            var bridge = Enumerable.Range(1, BotGames).AsParallel().Select(i => FairnessBot.BridgeLoop(whole, (ulong)i, BotLoops)).Where(l => l > 0).Order().ToList();
            var early = bridge.Count(l => l < 4);
            ok &= early == 0;
            output.WriteLine($"\nF10: Von Akt 1 an gespielt hält die Brücke in {bridge.Count} von {BotGames} Partien, {early} mal vor Schleife 4 (erlaubt 0)"
                + (bridge.Count == 0 ? "" : $", frühestens in Schleife {bridge[0]}"));
        }

        var loops = Enumerable.Range(1, BotGames).AsParallel().AsOrdered()
            .Select(i => FairnessBot.FirstSolvedLoop(whole, (ulong)i, BotLoops, act)).ToList();
        var solved = loops.Where(l => l > 0).Order().ToList();
        output.WriteLine($"\nZufalls-Bot, {BotGames} Partien ab Beginn des Akts zu höchstens {BotLoops} Schleifen: {solved.Count} mal {(act == 1 ? "ein Tag ohne Verluste" : "hält die Brücke")}"
            + (solved.Count == 0 ? "." : $", frühestens in Schleife {solved[0]}, vor Schleife 4 {solved.Count(l => l < 4)} mal."));
        return ok;
    }
}
