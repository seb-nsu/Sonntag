using System.Text.RegularExpressions;
using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class DataTests
{
    [Theory]
    [InlineData("chains/nasse-uhr.json", "\"place\": \"parktor\"", "\"place\": \"parktür\"")]
    [InlineData("chains/nasse-uhr.json", "\"departure\": \"08:20\"", "\"departure\": \"08:21\"")]
    [InlineData("chains/nasse-uhr.json", "leine_geflickt", "leine_neu")]
    [InlineData("chains/nasse-uhr.json", "\"id\": 1002", "\"id\": 1001")]
    [InlineData("residents.json", "ort:stadtpark", "ort:stadtwald")]
    [InlineData("day.json", "bruecke", "tunnel")]
    public void Load_WithMistakeInData_NamesIt(string file, string right, string wrong)
    {
        string Read(string f)
        {
            var text = File.ReadAllText(Path.Combine(DataDir, f));
            return f == file ? text.Replace(right, wrong) : text;
        }

        Assert.StartsWith("Fehler in den Spieldaten", Assert.Throws<InvalidDataException>(() => new TownState(Read, ["nasse-uhr"])).Message);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("es")]
    public void Texts_CoverEverythingThePlayerCanSee(string language)
    {
        var texts = Texts(language);
        var needed = Full.Residents.SelectMany(r => r.Notes).Select(n => "kartei." + n.Key)
            .Concat(Full.Residents.SelectMany(r => PhoneLines.All.Select(l => $"telefon.{r.Key}.{l}")))
            .Concat(Full.Places.Select(p => "ort." + p.Key))
            .Concat(Full.Places.SelectMany(p => p.Spots).Select(s => "stelle." + s.Key))
            .Concat(Full.Places.SelectMany(p => p.Spots).Where(s => s.Residue is not null).Select(s => "plan." + s.Residue))
            .Concat(Full.ItemKinds.Select(i => "gegenstand." + i.Key))
            .Concat(Full.Notebook.SelectMany(n => new[] { n.Sentence, "kette." + n.Chain }))
            .Concat(Rules.All.Select(r => "ereignis." + r)).Append("ereignis.item.lose.eigen")
            .Concat(Table.At(DaySimulator.SimulateDay(Full, 1, ActThreeTests.Festival), Full.Day.End).Items.SelectMany(i => i.Clues).Select(c => c.TextKey))
            .Concat(SimulationTests.AllCalls().Where(c => c.Minute % 30 == 0).Append(Call("07:00", Brandt, CallIntent.Warn, "ort:stadtpark")).Append(Call("07:00", 9, CallIntent.Warn, "ort:baeckerei"))
                .SelectMany(c => Table.At(DaySimulator.SimulateDay(Full, 1, [c]), Full.Day.End).Items).SelectMany(i => i.Clues).Select(c => c.TextKey));
        Assert.DoesNotContain(needed, k => !texts.Has(k) || texts[k].Length == 0);
        Assert.All(Full.Notebook, n => Assert.Equal(
            n.Blanks.Keys.Order(), Regex.Matches(texts[n.Sentence], @"\[(\w+)\]").Select(m => m.Groups[1].Value).Order()));
    }

    /// <summary>Jeder Schlüssel, den die Godot-Oberfläche nennt, steht in der Texttabelle.</summary>
    [Fact]
    public void Texts_CoverTheInterface()
    {
        var source = string.Concat(Directory.GetFiles(Path.Combine(RepoRoot(), "game", "src"), "*.cs").Select(File.ReadAllText));
        var texts = Texts("de");
        var used = Regex.Matches(source, @"(?:\bUi\(""|""ui\.|Add\("")([a-z_]+)""").Select(m => "ui." + m.Groups[1].Value).Distinct().ToList();
        used.AddRange(Enum.GetNames<Outcome>().SelectMany(o => new[] { $"ui.ende_{o}_titel", $"ui.ende_{o}_text" }));
        used.AddRange(Full.Chains.Select(c => c.Act).Distinct().SelectMany(a => new[] { $"ui.akt_{a}_titel", $"ui.akt_{a}_text" }));
        used.AddRange(Full.Chains.Select(c => c.Act).Where(a => a > 1).Distinct().SelectMany(a => new[] { $"ui.neuer_akt_{a}_titel", $"ui.neuer_akt_{a}_text" }));
        used.AddRange(Full.Chains.Where(c => c.Epilogue is not null).SelectMany(c => new[] { "da", "weg" }.Select(x => $"abspann.{c.Items.First(i => i.Id == c.Epilogue).Item}.{x}")));
        used.AddRange(Awards.All.SelectMany(a => new[] { $"erfolg.{a}", $"erfolg.{a}.text" }));
        used.AddRange(["ui.ende_Saved_markt", "ui.ende_Festival_markt", "ui.schrift_0", "ui.schrift_1", "ui.schrift_2"]);
        Assert.True(used.Count > 30);
        Assert.DoesNotContain(used, k => !texts.Has(k));
    }

    private static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", ".."));

    [Fact]
    public void Texts_UnknownLanguageOrKey_IsVisible()
    {
        Assert.Throws<ArgumentException>(() => Texts("fr"));
        Assert.Equal("⟨gibt.es.nicht⟩", Texts("de")["gibt.es.nicht"]);
    }

    [Theory]
    [InlineData("8:14", true)]
    [InlineData("24:00", false)]
    [InlineData("08:60", false)]
    [InlineData("-1:10", false)]
    [InlineData("acht", false)]
    public void Clock_ParsesOnlyTimes(string text, bool ok)
    {
        Assert.Equal(ok, Clock.TryParse(text, out _));
        if (!ok)
        {
            Assert.Throws<FormatException>(() => Clock.Parse(text));
        }
    }
}
