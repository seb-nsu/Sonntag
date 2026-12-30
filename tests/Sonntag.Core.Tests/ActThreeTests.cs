using Sonntag.Core.Calls;
using Sonntag.Core.Checks;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Der direkte Weg: Wer vor der Brücke warnt, verschiebt das Unglück nur.</summary>
public class ActThreeTests
{
    private const int Fink = 4;
    private const int Stern = 8;

    private static readonly TownState Town = Full.ForAct(3);
    private static readonly ChainChecker Checker = new(Full, 1, 3);

    private static readonly Call Warning = Call("07:00", Fink, CallIntent.Warn, "ort:festplatz");
    private static readonly Call Bike = Call("10:44", Fink, CallIntent.Remind, "gegenstand:fahrrad");
    private static readonly Call Bag = Call("09:39", Stern, CallIntent.Remind, "gegenstand:aktentasche");

    internal static readonly Call[] Festival =
        [Call("09:39", Stern, CallIntent.Remind, "gegenstand:aktentasche"), Call("10:14", 5, CallIntent.Remind, "gegenstand:lieferwagen"), Call("10:44", Fink, CallIntent.Remind, "gegenstand:fahrrad")];

    private static DayResult Sunday(params Call[] calls) => DaySimulator.SimulateDay(Town, 1, [.. calls.OrderBy(c => c.Minute)]);

    private static bool Lost(DayResult day, string item) => day.Losses.Any(l => l.Item.Item == item);

    [Fact]
    public void Warning_MovesTheFestivalAndTheStallBreaks()
    {
        var day = Sunday(Warning);
        Assert.Equal(Outcome.Accident, Outcomes.Of(day));
        Assert.Equal("ui.bruch_leer", Outcomes.AtTheBridge(day));
        Assert.True(Lost(day, "wimpelkette"));
        Assert.False(Lost(day, "muetze"));
        Assert.False(Lost(day, "bild"));
    }

    [Fact]
    public void WarningWithTools_SavesThePeopleButNotTheBridge()
    {
        var day = Sunday(Warning, Bike);
        Assert.Equal(Outcome.Saved, Outcomes.Of(day));
        Assert.Equal("ui.ende_Saved_markt", Outcomes.Story(day));
        Assert.False(Lost(day, "wimpelkette"));
    }

    /// <summary>Klappt die Probe, kommt Brandt zu spät zum Skat. Spricht er vorher mit Otto, wartet der.</summary>
    [Theory]
    [InlineData("13:45", false)]
    [InlineData("13:51", true)]
    public void Cards_AreLeftBehind_WhenTheRehearsalWorks(string time, bool lost)
    {
        Assert.False(Lost(Sunday(), "skatblatt"));
        var warn = Call("07:30", 1, CallIntent.Warn, "ort:stadtpark");
        var day = Sunday(warn);
        Assert.True(Lost(day, "skatblatt"));
        Assert.False(Lost(day, "taktstock"));
        Assert.Equal(lost, Lost(Sunday(warn, Call(time, 1, CallIntent.Connect, "person:reiter")), "skatblatt"));
        Assert.True(Lost(Sunday(Call("11:30", 8, CallIntent.Delay, "zeit:13:00")), "skatblatt"));
    }

    [Fact]
    public void WarningOnTopOfTheReport_StillBreaksTheStall() => Assert.Equal(Outcome.Accident, Outcomes.Of(Sunday(Warning, Bag)));

    [Theory]
    [InlineData("14:00", Outcome.Accident)]
    [InlineData("14:01", Outcome.Catastrophe)]
    public void Warning_NeedsTimeToSpread(string time, Outcome expected) =>
        Assert.Equal(expected, Outcomes.Of(Sunday(Call(time, Fink, CallIntent.Warn, "ort:festplatz"))));

    [Fact]
    public void InActTwo_TheWarningChangesNothing() =>
        Assert.Equal(Outcome.Catastrophe, Outcomes.Of(DaySimulator.SimulateDay(Full.ForAct(2), 1, [Warning])));

    [Fact]
    public void Ticket_IsFoundOnlyWhenTheFestivalHappens()
    {
        foreach (var day in new[] { Sunday(), Sunday(Warning), Sunday(Warning, Bike), Sunday(Bag), Sunday(Festival[0], Festival[2]) })
        {
            Assert.True(Lost(day, "fundzettel"));
            Assert.False(Lost(day, "fahrkarte"));
        }

        Assert.True(Lost(Sunday(Festival), "fahrkarte"));
        Assert.False(Lost(DaySimulator.SimulateDay(Full.ForAct(2), 1, Festival), "fundzettel"));
    }

    [Theory]
    [InlineData("16:12", true, Outcome.Complete)]
    [InlineData("16:21", true, Outcome.Festival)]
    [InlineData("16:12", false, Outcome.Festival)]
    public void Clerk_LeavesOnlyIfEverythingIsUnderstoodInTime(string confirmedAt, bool market, Outcome expected)
    {
        var g = FestivalGame(market);
        g.AdvanceTo(Clock.Parse(confirmedAt));
        Look(g);
        Fill(g, "eigener-fundzettel");
        Assert.Contains("eigener-fundzettel", g.State.Confirmed);
        g.AdvanceTo(Town.Day.End);
        Assert.Equal(expected, g.Outcome);
        Assert.Equal(expected == Outcome.Complete ? "16:20" : "16:30", Clock.Format(g.State.Minute));
        Assert.Equal(expected == Outcome.Complete, SaveGame.Read(Full, SaveGame.Write(g))!.State.Left);
        Assert.True(g.DayOver);
        Assert.Empty(g.AdvanceTo(Town.Day.End));
        Assert.DoesNotContain(0, g.State.Connections);
    }

    [Fact]
    public void SavingTheLetter_LeavesTheTrainWithoutASignal()
    {
        var letter = Call("07:00", 10, CallIntent.Remind, "gegenstand:fahrrad");
        var day = Sunday([.. Festival, letter]);
        Assert.Equal(Outcome.Festival, Outcomes.Of(day));
        Assert.Equal("16:20", Clock.Format(day.Losses.Single(l => l.Item.Item == "signalkelle").Minute));
        Assert.False(Lost(Sunday(Festival), "signalkelle"));
        Assert.False(Lost(DaySimulator.SimulateDay(Full.ForAct(2), 1, [letter]), "signalkelle"));

        var g = FestivalGame(market: true, letter);
        g.AdvanceTo(Clock.Parse("16:12"));
        Look(g);
        Fill(g, "eigener-fundzettel");
        Assert.True(g.ActComplete);
        g.AdvanceTo(Town.Day.End);
        Assert.Equal(Outcome.Festival, g.Outcome);
        Assert.False(g.State.Left);
    }

    [Fact]
    public void ClosedBridge_MakesKarlComeTooLate()
    {
        Assert.False(Lost(Sunday(), "strauss"));
        Assert.Equal("14:19", Clock.Format(Sunday(Bag).Losses.Single(l => l.Item.Item == "strauss").Minute));
        Assert.True(Lost(Sunday(Festival), "strauss"));
        Assert.False(Lost(DaySimulator.SimulateDay(Full.ForAct(2), 1, [Bag]), "strauss"));

        // Hält man ihn nur auf, war die Brücke nicht schuld, und er nimmt die Blumen wieder mit.
        Assert.False(Lost(Sunday(Call("13:00", 6, CallIntent.Delay, "zeit:14:00")), "strauss"));
    }

    [Theory]
    [InlineData("13:20", CallIntent.Warn, "ort:festplatz", false)]
    [InlineData("13:21", CallIntent.Warn, "ort:festplatz", true)]
    [InlineData("08:00", CallIntent.Warn, "ort:festplatz", false)]
    [InlineData("13:10", CallIntent.Connect, "person:hofer", false)]
    [InlineData("13:11", CallIntent.Connect, "person:hofer", true)]
    [InlineData("13:00", CallIntent.Delay, "zeit:14:00", true)]
    [InlineData("13:00", CallIntent.Remind, "gegenstand:strauss", true)]
    public void Karl_ComesInTime_IfHeKnowsAboutTheBridge(string time, CallIntent intent, string card, bool late) =>
        Assert.Equal(late, Lost(Sunday(Bag, Call(time, 6, intent, card)), "strauss"));

    [Fact]
    public void Greta_IsAtTheBridge_OnlyWithReportAndBolts()
    {
        Assert.False(Lost(Sunday(), "holzpferd"));
        Assert.False(Lost(Sunday(Bag), "holzpferd"));
        Assert.False(Lost(Sunday(Bike), "holzpferd"));
        Assert.Equal("14:30", Clock.Format(Sunday(Festival).Losses.Single(l => l.Item.Item == "holzpferd").Minute));
    }

    [Theory]
    [InlineData("14:20", CallIntent.Connect, "person:wolf", false)]
    [InlineData("14:21", CallIntent.Connect, "person:wolf", true)]
    [InlineData("13:00", CallIntent.Remind, "gegenstand:holzpferd", true)]
    public void Rosa_BringsTheHorseToTheBridge_AfterTalkingToGreta(string time, CallIntent intent, string card, bool lost) =>
        Assert.Equal(lost, Lost(Sunday([.. Festival, Call(time, Fink, intent, card)]), "holzpferd"));

    /// <summary>Der beste Sonntag braucht alle fünf Anrufe: das Fest, Karls Besuch und Lottes Holzpferd.</summary>
    [Fact]
    public void FiveCalls_SaveTheFestivalAndBothSideCases()
    {
        Call[] best = [.. Festival, Call("10:50", 6, CallIntent.Warn, "ort:festplatz"), Call("10:51", Fink, CallIntent.Connect, "person:wolf")];
        Assert.Equal(Town.Balance.CallsPerAct[2], best.Length);
        var day = Sunday(best);
        Assert.Equal(Outcome.Festival, Outcomes.Of(day));
        Assert.False(Lost(day, "strauss") || Lost(day, "holzpferd") || Lost(day, "signalkelle"));
    }

    [Fact]
    public void Clerk_StaysWithoutTheFestival()
    {
        var g = FestivalGame(market: true);
        g.AdvanceTo(Clock.Parse("16:21"));
        Look(g);
        Fill(g, "eigener-fundzettel");
        g.NextLoop();
        g.AdvanceTo(Town.Day.End);
        Assert.Equal(Outcome.Catastrophe, g.Outcome);
    }

    private static LoopEngine FestivalGame(bool market, params Call[] more)
    {
        var known = Town.Chains.Where(c => c.Own is null && (market || c.Market is null)).Select(c => c.Key);
        var start = new LoopEngine(Full, Checker.Knowledge with { Confirmed = [.. known] });
        foreach (var c in more.Concat(Festival))
        {
            start.AdvanceTo(c.Minute);
            Assert.Equal(CallProblem.None, start.PlaceCall(c.ResidentId, c.Intent, c.ClueCardId));
        }

        return start;
    }

    private static void Look(LoopEngine g)
    {
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }
    }

    private static void Fill(LoopEngine g, string chain)
    {
        foreach (var (blank, term) in g.Entry(chain)!.Blanks)
        {
            g.Fill(chain, blank, term);
        }
    }

    [Fact]
    public void EveryChain_KeepsTheFairnessRules()
    {
        Assert.Empty(Town.Chains.SelectMany(c => Checker.Check(c).Where(f => !f.Ok).Select(f => $"{c.Key} {f.Rule}: {f.Text}")));
        Assert.All(Checker.ItemsPerHour(), h => Assert.InRange(h.Count, 0, 4));
        Assert.Empty(Checker.SolvingTwoConditions());
        var pairs = Town.AllItems.Where(i => i.SharesPlaceWith is not null).GroupBy(i => i.SharesPlaceWith!.Value).ToList();
        Assert.All(Checker.SingleTables, t => Assert.All(pairs,
            p => Assert.True(t.Items.Count(i => i.Loss.Item.Id == p.Key || i.Loss.Item.SharesPlaceWith == p.Key) <= 1)));
    }
}
