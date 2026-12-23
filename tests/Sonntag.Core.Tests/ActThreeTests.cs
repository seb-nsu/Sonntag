using Sonntag.Core.Calls;
using Sonntag.Core.Checks;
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
