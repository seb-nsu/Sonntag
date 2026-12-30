using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class AwardTests
{
    private static string[] After(int act, params Call[] calls)
    {
        // Mit allem Wissen, das die Anrufe brauchen
        var state = new LoopEngine(Full, 1, act).State with
        {
            Connections = [.. Full.Residents.Select(r => r.Id)],
            Cards = [.. calls.Select(c => new CardSource(c.ClueCardId, c.ResidentId))],
        };
        var g = new LoopEngine(Full, state);
        foreach (var c in calls.OrderBy(c => c.Minute))
        {
            g.AdvanceTo(c.Minute);
            Assert.Equal(CallProblem.None, g.PlaceCall(c.ResidentId, c.Intent, c.ClueCardId));
        }

        g.AdvanceTo(Full.Day.End);
        return [.. Awards.Earned(g)];
    }

    private static readonly Call Warning = Call("07:00", 4, CallIntent.Warn, "ort:festplatz");
    private static readonly Call Bike = Call("10:44", 4, CallIntent.Remind, "gegenstand:fahrrad");
    private static readonly Call Bag = Call("09:39", 8, CallIntent.Remind, "gegenstand:aktentasche");
    private static readonly Call Park = Call("07:01", Brandt, CallIntent.Warn, "ort:stadtpark");

    [Fact]
    public void Nothing_IsEarnedByWaiting()
    {
        Assert.Empty(After(1));
        Assert.Empty(After(3));
        Assert.Empty(Awards.Earned(new LoopEngine(Full, 1)));
    }

    [Fact]
    public void EachOutcome_HasItsAward()
    {
        Assert.Equal(["trocken"], After(1, Park));
        Assert.Equal(["gut_gemeint"], After(3, Warning));
        Assert.Equal(["nochmal", "niemand_drauf"], After(3, Warning, Bike));
        Assert.Equal(["bruecke_haelt"], After(3, Bag, Bike));
        Assert.Equal(["bruecke_haelt", "fest"], After(3, ActThreeTests.Festival));
    }

    [Fact]
    public void FiveCalls_NeedThePerfectSunday() => Assert.Equal(["nochmal", "bruecke_haelt", "fest", "fuenf_anrufe"],
        After(3, [.. ActThreeTests.Festival, Call("10:50", 6, CallIntent.Warn, "ort:festplatz"), Call("10:51", 4, CallIntent.Connect, "person:wolf")]));

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    public void LostProperty_NeedsExactlyEnoughStrays(int more, bool earned)
    {
        var state = new LoopEngine(Full, 1).State with { Strays = [.. Full.Strays.Take(Awards.StraysNeeded + more).Select(s => s.Id)] };
        Assert.Equal(earned, Awards.Earned(new LoopEngine(Full, state)).Contains("fundbuero"));
    }

    [Fact]
    public void DemoAndHidden_AreKnownAndDoNotOverlap()
    {
        Assert.All([.. Awards.Demo, .. Awards.Hidden], a => Assert.Contains(a, Awards.All));
        Assert.Empty(Awards.Demo.Intersect(Awards.Hidden));
    }
}
