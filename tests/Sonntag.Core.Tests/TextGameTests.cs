using Sonntag.Core.Loop;
using Sonntag.Simulation;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class TextGameTests
{
    private static string Play(params string[] commands)
    {
        var output = new StringWriter();
        new TextGame(new LoopEngine(City, 1), Texts("de"), output).Run(new StringReader(string.Join('\n', commands)));
        return output.ToString();
    }

    [Fact]
    public void Play_ThreeLoops_SolvesTheWetWatch()
    {
        var text = Play(
            "weiter", "lupe 1", "weiter", "lupe 2", "protokoll", "uhr 16:30", "schleife",
            "anruf Brandt warnen ort:stadtpark", "weiter", "lupe 1",
            "notiz nasse-uhr tier Bello", "notiz nasse-uhr zeit 08:10", "notiz nasse-uhr ort teich",
            "notiz nasse-uhr ursache die Leine riss", "notiz nasse-uhr retter Heinrich Brandt", "notiz nasse-uhr gegenstand uhr",
            "protokoll", "uhr 16:30", "schleife",
            "anruf yilmaz erinnern gegenstand:leine", "uhr 16:30", "tisch", "notiz", "kartei", "karten", "ende");
        Assert.Contains("Das weißt du noch nicht", text);
        Assert.Contains("*Stempel*", text);
        Assert.Contains("Bello sprang um 08:10 in den Teich, weil die Leine riss.", text);
        Assert.Matches(@"fehlt:  \d\d:\d\d Hundehalsband", text);
        Assert.Contains("Der Tisch ist leer.\n", text.ReplaceLineEndings("\n"));
        Assert.DoesNotContain("⟨", text);
    }

    [Fact]
    public void Play_Nonsense_NeverCrashes()
    {
        var text = Play(
            "", "tanzen", "uhr", "uhr 99:99", "uhr 06:00", "lupe", "lupe x", "lupe 7", "kartei niemand", "kartei fahrplan", "kartei stadtplan",
            "anruf", "anruf niemand warnen ort:stadtpark", "anruf brandt singen ort:stadtpark", "anruf brandt warnen ort:mond",
            "notiz x y z", "notiz nasse-uhr tier drache", "hilfe", "uhr 23:00", "weiter");
        Assert.Contains("Das kenne ich nicht", text);
        Assert.Contains("Kein Freizeichen", text);
        Assert.Contains("Der Tag ist vorbei", text);
        Assert.DoesNotContain("⟨", text);
    }

    [Fact]
    public void Play_Timeline_OpensOnTheThirdSunday()
    {
        var output = new StringWriter();
        new TextGame(new LoopEngine(Full, 1), Texts("de"), output).Run(new StringReader(string.Join('\n',
            "zeitleiste", "uhr 09:00", "lupe 1", "lupe 2", "lupe 3", "schleife", "anruf moser aufhalten zeit:08:20", "uhr 16:30", "schleife",
            "merke Bus", "anruf moser aufhalten zeit:08:20", "merke Bus", "zeitleiste", "vergleich 1 2", "vergleich 1", "schleife",
            "wiederhole Bus", "ende")));
        var text = output.ToString();
        Assert.Contains("Ab dem 3. Sonntag", text);
        Assert.Contains("Gemerkt: Bus.", text);
        Assert.Contains("1 von 1 Anrufen wiederholt", text);
        Assert.Contains("fehlt:  08:20 Thermosbecher", text);
        Assert.DoesNotContain("⟨", text);
    }
}
