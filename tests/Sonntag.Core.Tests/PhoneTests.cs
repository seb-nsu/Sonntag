using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class PhoneTests
{
    private const int Moser = 6;

    /// <summary>Erster Anruf, zweiter Anruf, vermisster Gegenstand, Unglück: jedes Mal ein anderer Satz.</summary>
    [Fact]
    public void Lines_FollowWhatThePlayerHasSeen()
    {
        var engine = new LoopEngine(Full, 1, act: 2);
        engine.AdvanceTo(Clock.Parse("09:00"));
        Assert.Equal(PhoneLines.Missing, Ring(engine).Hello);
        Assert.Equal(PhoneLines.Again, Ring(engine).Hello);
        engine.AdvanceTo(Clock.Parse("16:05"));
        Assert.Equal((PhoneLines.Bridge, null), Ring(engine));

        engine.NextLoop();
        var first = Ring(engine);
        Assert.Equal(PhoneLines.First, first.Hello);
        engine.NextLoop();
        Assert.NotEqual(first.Answer, Ring(engine).Answer);
    }

    /// <summary>Im ersten Akt weiß noch niemand etwas von der Brücke.</summary>
    [Fact]
    public void Lines_KeepTheBridgeForActTwo()
    {
        var engine = new LoopEngine(Full, 1);
        engine.AdvanceTo(Clock.Parse("16:05"));
        Assert.NotEqual(PhoneLines.Bridge, Ring(engine).Hello);
    }

    private static (string Hello, string? Answer) Ring(LoopEngine engine)
    {
        Assert.Equal(CallProblem.None, engine.PlaceCall(Moser, CallIntent.Delay, "zeit:08:20"));
        return PhoneLines.For(engine);
    }
}
