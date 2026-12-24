using System.Text;
using Sonntag.Core.Loop;
using Sonntag.Core.Text;
using Sonntag.Core.Town;
using Sonntag.Simulation;

// Aufruf: dotnet run --project tools/Simulation -- [--neu] [--stand datei] [--seed 1] [--entwickler] | --pruefen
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
if (args.Contains("--pruefen"))
{
    return Report.Write(town, seed, Console.Out) ? 0 : 1;
}

// Der Stand liegt je Benutzer, damit ein neuer Build ihn nicht löscht. „--neu“ beginnt von vorn.
var texts = new TextTable(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "locale", "texts.csv")), "de");
var path = Option("--stand") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".sonntag", "textspiel.json");
LoopEngine? engine = null;
if (File.Exists(path) && !args.Contains("--neu"))
{
    engine = SaveGame.Read(town, File.ReadAllText(path));
    if (engine is null)
    {
        File.Copy(path, path + ".unlesbar", overwrite: true);
        Console.WriteLine($"Der alte Stand passt nicht mehr und liegt jetzt unter {path}.unlesbar.");
    }
}

engine ??= new LoopEngine(town, seed);
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
new TextGame(engine, texts, Console.Out, args.Contains("--entwickler"), () =>
{
    // Erst daneben schreiben, dann ersetzen: Ein Absturz kostet nicht den alten Stand.
    File.WriteAllText(path + ".neu", SaveGame.Write(engine));
    File.Move(path + ".neu", path, overwrite: true);
}).Run(Console.In);
return 0;
