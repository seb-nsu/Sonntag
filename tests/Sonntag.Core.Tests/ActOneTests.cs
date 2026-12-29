using Sonntag.Core.Calls;
using Sonntag.Core.Checks;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Alle Ketten des ersten Akts zusammen in einer Stadt.</summary>
public class ActOneTests
{
    private const int Fink = 4;
    private const int Wolf = 9;

    private static readonly TownState Morning = Full.ForAct(1);
    private static readonly ChainChecker Checker = new(Full, 1);

    private static string[] Table(params Call[] calls) =>
        [.. Core.Simulation.Table.At(DaySimulator.SimulateDay(Morning, 1, calls), Full.Day.End).Items
            .Select(i => $"{i.Kind} {Clock.Format(i.Loss.Minute)}")];

    [Fact]
    public void WithoutCalls_SevenThingsArrive() => Assert.Equal(
        ["uhr 08:14", "thermosbecher 08:20", "fahrschein 08:22", "terminkarte 09:32", "krone 10:15", "werkzeugrolle 10:52", "abholschein 11:10"], Table());

    [Fact]
    public void DelayingTheDriver_BrandtCatchesTheBus()
    {
        var table = Table(Call("07:00", Moser, CallIntent.Delay, "zeit:08:20"));
        Assert.Contains("uhr 08:14", table);
        Assert.DoesNotContain(table, t => t.StartsWith("terminkarte") || t.StartsWith("thermosbecher") || t.StartsWith("fahrschein"));
    }

    [Fact]
    public void RemindingRosa_NothingIsLostAtTheBakery() =>
        Assert.DoesNotContain(Table(Call("07:00", Fink, CallIntent.Remind, "gegenstand:fahrrad")),
            t => t.StartsWith("werkzeugrolle") || t.StartsWith("abholschein") || t.StartsWith("bestellzettel"));

    [Fact]
    public void WarningGreta_RosaRepairsAloneAndLosesTheOrderSlip()
    {
        var table = Table(Call("10:39", Wolf, CallIntent.Warn, "ort:baeckerei"));
        Assert.Contains("bestellzettel 11:05", table);
        Assert.DoesNotContain("abholschein 11:10", table);
    }

    [Fact]
    public void BrandtHasHisWatch_TheHandcartHolds()
    {
        Assert.DoesNotContain(Table(Call("07:59", 1, CallIntent.Warn, "ort:stadtpark")), t => t.StartsWith("krone"));
        Assert.DoesNotContain(Table(Call("09:54", 2, CallIntent.Remind, "gegenstand:handwagen")), t => t.StartsWith("krone"));
        Assert.Contains("krone 10:15", Table(Call("09:54", 2, CallIntent.Remind, "gegenstand:krone")));
    }

    [Fact]
    public void EveryChain_KeepsTheFairnessRules()
    {
        var broken = Morning.Chains.SelectMany(c => Checker.Check(c).Where(f => !f.Ok).Select(f => $"{c.Key} {f.Rule}: {f.Text}"));
        Assert.Empty(broken);
        Assert.All(Checker.ItemsPerHour(), h => Assert.InRange(h.Count, 0, 4));
    }

    [Fact]
    public void Bot_RarelySolvesTheMorningEarly()
    {
        var early = Enumerable.Range(1, 40).AsParallel().Count(i => FairnessBot.FirstSolvedLoop(Full, (ulong)i, 3) > 0);
        Assert.InRange(early, 0, 2);
    }

    /// <summary>Die Demo kennt nur Akt 1 und bleibt dabei. Im ganzen Spiel geht derselbe Stand mit Akt 2 weiter.</summary>
    [Fact]
    public void DemoSave_ContinuesInTheFullGame()
    {
        var demo = new LoopEngine(Full.ForAct(1), 1);
        demo = new LoopEngine(demo.WholeTown, demo.State with { Confirmed = [.. demo.Town.Chains.Select(c => c.Key)] });
        Assert.True(demo.ActComplete);
        var full = SaveGame.Read(Full, SaveGame.Write(demo))!;
        demo.NextLoop();
        Assert.Equal(1, demo.State.Act);
        full.NextLoop();
        Assert.Equal(2, full.State.Act);
    }

    [Fact]
    public void Save_RoundTripKeepsEverything()
    {
        var g = new LoopEngine(Full, 1);
        g.AdvanceTo(Full.Day.End);
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }

        g.Fill("nasse-uhr", "tier", "bello");
        g.NextLoop();
        Assert.Equal(CallProblem.None, g.PlaceCall(Moser, CallIntent.Delay, "zeit:08:20"));
        Assert.True(g.SaveChain("Bus"));
        g.AdvanceTo(Clock.Parse("09:00"));
        var json = SaveGame.Write(g);
        var back = SaveGame.Read(Full, json);
        Assert.NotNull(back);
        Assert.Equal(json, SaveGame.Write(back));
        Assert.Equal(g.TableNow.Items.Select(i => i.Loss.Item.Id), back.TableNow.Items.Select(i => i.Loss.Item.Id));
        Assert.Equal(g.State.Cards.Count, back.State.Cards.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("kein json")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{ "Version": 99, "State": null }""")]
    [InlineData("""{ "Version": 1, "State": { "Minute": 5 } }""")]
    public void Save_BrokenFileIsRefused(string json) => Assert.Null(SaveGame.Read(Full, json));

    /// <summary>
    /// Jeder Fall ändert an einem sonst gültigen Stand genau eine Angabe. Vorher blieb unbemerkt, wenn eine dieser Prüfungen fehlt,
    /// weil die kaputten Beispiele oben schon am Aufbau scheitern.
    /// </summary>
    [Theory]
    [InlineData("\"Version\": 1,", "\"Version\": 2,")]
    [InlineData("\"Act\": 1,", "\"Act\": 0,")]
    [InlineData("\"Act\": 1,", "\"Act\": 4,")]
    [InlineData("\"Minute\": 540,", "\"Minute\": 419,")]
    [InlineData("\"Minute\": 540,", "\"Minute\": 991,")]
    [InlineData("\"ResidentId\": 6,", "\"ResidentId\": 99,")]
    public void Save_OneWrongValueInAValidFile_IsRefused(string right, string wrong)
    {
        var g = new LoopEngine(Full, new LoopEngine(Full, 1).State with { Connections = [Moser], Cards = [new CardSource("zeit:08:20", Moser)] });
        Assert.Equal(CallProblem.None, g.PlaceCall(Moser, CallIntent.Delay, "zeit:08:20"));
        g.AdvanceTo(Clock.Parse("09:00"));
        var json = SaveGame.Write(g);
        Assert.NotNull(SaveGame.Read(Full, json));
        Assert.Contains(right, json);
        Assert.Null(SaveGame.Read(Full, json.Replace(right, wrong)));
    }

    [Fact]
    public void Replay_RepeatsCallsAndStopsWhenTheDayDiffers()
    {
        var g = new LoopEngine(Full, 1);
        g.AdvanceTo(Full.Day.End);
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }

        g.NextLoop();
        g.AdvanceTo(Clock.Parse("08:30"));
        Assert.Equal(CallProblem.None, g.PlaceCall(Wolf, CallIntent.Warn, "ort:baeckerei"));
        g.SaveChain("Greta");
        g.NextLoop();
        Assert.True(g.TimelineOpen);
        Assert.Equal(1, g.Replay(g.State.Saved[0]));
        Assert.Equal("08:30", Clock.Format(g.State.Minute));

        g.NextLoop();
        g.PlaceCall(Moser, CallIntent.Delay, "zeit:08:20");
        Assert.Equal(0, g.Replay(g.State.Saved[0]));
    }

    [Fact]
    public void Timeline_ComparesOnlyWhatBothLoopsHaveSeen()
    {
        var g = new LoopEngine(Full, 1);
        g.AdvanceTo(Clock.Parse("08:21"));
        g.NextLoop();
        g.AdvanceTo(Full.Day.End);
        var (gone, added) = Timeline.Compare(g.State.History[0], g.Current);
        Assert.Empty(gone);
        Assert.Empty(added);
        Assert.Equal([494, 500], Timeline.Jumps(g.State.History));
    }

    /// <summary>Ein Sonntag ohne Anruf und einer mit gewarntem Brandt zeigen alle Begriffe, die das Notizbuch verlangt.</summary>
    [Fact]
    public void Notebook_EveryBlankCanBeFilledFromClues()
    {
        var g = new LoopEngine(Full, 1);
        for (var loop = 0; loop < 2; loop++)
        {
            g.AdvanceTo(Full.Day.End);
            for (var i = 1; i <= g.TableNow.Items.Count; i++)
            {
                g.Inspect(i, out _);
            }

            g.NextLoop();
            g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        }

        Assert.Equal(["nasse-uhr", "verpasster-bus", "wackliger-handwagen", "quietschendes-rad"], Morning.Notebook.Select(e => e.Chain));
        foreach (var entry in Morning.Notebook)
        {
            Assert.Empty(g.CausesOf(entry.Chain));
            var results = entry.Blanks.Select(b => g.Fill(entry.Chain, b.Key, b.Value)).ToList();
            Assert.Equal(NoteResult.Confirmed, results[^1]);
            Assert.NotEmpty(g.CausesOf(entry.Chain));
        }

        Assert.True(g.ActComplete);
    }
}
