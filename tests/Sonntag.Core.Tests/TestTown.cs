using Sonntag.Core.Calls;
using Sonntag.Core.Simulation;
using Sonntag.Core.Text;
using Sonntag.Core.Town;

namespace Sonntag.Core.Tests;

internal static class TestTown
{
    public const int Brandt = 1;
    public const int Yilmaz = 2;
    public const int Moser = 6;

    public static string DataDir { get; } = Path.Combine(AppContext.BaseDirectory, "data");
    /// <summary>Nur der Referenzfall. Er bleibt ein fester Test, auch wenn neue Ketten dazukommen.</summary>
    public static TownState City { get; } = new TownState(f => File.ReadAllText(Path.Combine(DataDir, f)), ["nasse-uhr"]).ForAct(1);

    /// <summary>Die Stadt mit allen Akten, wie im Spiel.</summary>
    public static TownState Full { get; } = TownState.FromDirectory(DataDir);

    public static TextTable Texts(string language) =>
        new(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "locale", "texts.csv")), language);

    public static Call Call(string time, int who, CallIntent intent, string card) => new(Clock.Parse(time), who, intent, card);

    public static DayResult Day(params Call[] calls) => DaySimulator.SimulateDay(City, 1, calls);

    /// <summary>Tisch am Abend als Text: „uhr 08:14 [spur.gravur H. B.; …]“.</summary>
    public static string[] Evening(params Call[] calls) =>
        [.. Table.At(Day(calls), City.Day.End).Items.Select(i =>
            $"{i.Kind} {Clock.Format(i.Loss.Minute)} [{string.Join("; ", i.Clues.Select(c => string.Join(' ', c.Args.Prepend(c.TextKey))))}]")];
}
