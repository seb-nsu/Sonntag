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
        var checker = new ChainChecker(town, seed);
        var ok = true;
        output.WriteLine($"# Fairness-Bericht\n\n{town.Chains.Count} Ketten, {checker.AllowedCalls} erlaubte Einzelanrufe (Person, Anliegen, Karte und Minute).\n");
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
        foreach (var chain in town.Chains)
        {
            output.WriteLine($"- {chain.Key}: " + string.Join("; ", checker.Solving(chain)
                .Select(s => $"{town.Resident(s.Resident).Name} {s.Intent} {s.Card} ({s.Minutes} min)")));
        }

        var hours = checker.ItemsPerHour();
        ok &= hours.All(h => h.Count <= 4);
        output.WriteLine($"\nF9, Fundstücke je Stunde (Ziel 1 bis 4): {string.Join(", ", hours.Select(h => $"{h.Hour} Uhr: {h.Count}"))}");

        var loops = Enumerable.Range(1, BotGames).AsParallel().AsOrdered()
            .Select(i => FairnessBot.FirstSolvedLoop(town, (ulong)i, BotLoops)).ToList();
        var solved = loops.Where(l => l > 0).Order().ToList();
        output.WriteLine($"\nZufalls-Bot, {BotGames} Partien zu höchstens {BotLoops} Schleifen: {solved.Count} mal ein Tag ohne Verluste"
            + (solved.Count == 0 ? "." : $", frühestens in Schleife {solved[0]}, vor Schleife 4 {solved.Count(l => l < 4)} mal."));
        return ok;
    }
}
