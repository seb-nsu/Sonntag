using System.Text;
using Sonntag.Core.Loop;
using Sonntag.Core.Text;
using Sonntag.Core.Town;
using Sonntag.Simulation;

// Aufruf: dotnet run --project tools/Simulation -- [--act 1] [--seed 1] [--entwickler]
Console.OutputEncoding = Encoding.UTF8;
string? Option(string name) => Array.IndexOf(args, name) is >= 0 and var i && i + 1 < args.Length ? args[i + 1] : null;

if (Option("--act") is { } act && act != "1")
{
    Console.Error.WriteLine("Bisher gibt es nur Akt 1.");
    return 1;
}

if (!ulong.TryParse(Option("--seed") ?? "1", out var seed))
{
    Console.Error.WriteLine("--seed braucht eine ganze Zahl.");
    return 1;
}

var town = TownState.FromDirectory(Path.Combine(AppContext.BaseDirectory, "data"));
var texts = new TextTable(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "locale", "texts.csv")), "de");
new TextGame(new LoopEngine(town, seed), texts, Console.Out, args.Contains("--entwickler")).Run(Console.In);
return 0;
