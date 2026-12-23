using Sonntag.Core.Calls;
using Sonntag.Core.Random;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class SimulationTests
{
    /// <summary>Jeder Anruf, den es mit den Karten des Referenzfalls überhaupt geben kann, zu vielen Uhrzeiten.</summary>
    public static IEnumerable<Call> AllCalls()
    {
        (CallIntent Intent, string Card)[] kinds =
        [
            .. City.Places.Select(p => (CallIntent.Warn, "ort:" + p.Key)),
            .. City.ItemKinds.Select(i => (CallIntent.Remind, "gegenstand:" + i.Key)),
            .. new[] { "08:00", "08:10", "08:14", "08:20" }.Select(t => (CallIntent.Delay, "zeit:" + t)),
        ];
        return from who in City.Residents
               from kind in kinds
               from minute in Enumerable.Range(City.Day.Start, 100)
               select new Call(minute, who.Id, kind.Intent, kind.Card);
    }

    [Fact]
    public void Call_AtMinuteM_LeavesEverythingUpToMUnchanged()
    {
        var before = Day().Log.Events.Select(e => (e.Minute, e.Content)).ToList();
        foreach (var call in AllCalls())
        {
            var after = Day(call).Log.Events.Where(e => e.RuleId != Rules.CallApplies).Select(e => (e.Minute, e.Content));
            Assert.Equal(before.Where(e => e.Minute <= call.Minute), after.Where(e => e.Minute <= call.Minute));
        }
    }

    [Fact]
    public void Log_ForEveryCall_HasCausesAndTruthfulClues()
    {
        foreach (var call in AllCalls())
        {
            var day = Day(call);
            foreach (var e in day.Log.Events)
            {
                Assert.True(e.CauseIds.Length > 0 || e.RuleId is Rules.DayStart or Rules.CallApplies, e.Content);
                Assert.All(e.CauseIds, c => Assert.True(c < e.Id));
                Assert.Contains(e.RuleId, Rules.All);
            }

            foreach (var item in Table.At(day, City.Day.End).Items)
            {
                Assert.Contains(day.Log.Ancestry(item.Loss.EventId), e => e.RuleId == Rules.DayStart);
                Assert.All(item.Clues, c => Assert.InRange(c.EventId, 0, item.Loss.EventId));
            }
        }
    }

    [Fact]
    public void SimulateDay_SameCalls_GivesSameLog()
    {
        var call = Call("07:30", Brandt, CallIntent.Delay, "zeit:08:14");
        Assert.Equal(Day(call).Log.Events.Select(e => e.Content), Day(call).Log.Events.Select(e => e.Content));
    }

    [Fact]
    public void SimulateDay_CallWithWrongCardKind_Throws()
    {
        Assert.Throws<ArgumentException>(() => Day(Call("07:30", Brandt, CallIntent.Warn, "zeit:08:14")));
        Assert.Throws<NotSupportedException>(() => Day(Call("07:30", Brandt, CallIntent.Connect, "person:yilmaz")));
    }

    [Fact]
    public void Bridge_CollapsesAtFour()
    {
        var bridge = Assert.Single(Day().Log.Events, e => e.RuleId == Rules.BridgeCollapse);
        Assert.Equal("16:00", Clock.Format(bridge.Minute));
    }

    [Fact]
    public void Compare_ShowsAppearedVanishedAndChanged()
    {
        var before = Table.At(Day(), City.Day.End);
        var after = Table.At(Day(Call("07:30", Brandt, CallIntent.Delay, "zeit:08:14")), City.Day.End);
        var diff = Table.Compare(before, after);
        Assert.Equal("halsband", Assert.Single(diff.Appeared).Kind);
        Assert.Equal("uhr", Assert.Single(diff.Vanished).Kind);
        Assert.Equal("fahrschein", Assert.Single(diff.Changed).After.Kind);
        Assert.True(Table.Compare(before, before).IsEmpty);
    }

    [Fact]
    public void StableHash_KeepsItsValues()
    {
        // Feste Werte. Ändern sie sich, laufen alle Tage anders ab.
        Assert.Equal(HashA, StableHash.Hash(1, 1, "V1", 1001));
        Assert.Equal(HashB, StableHash.Hash(42, 2, "pet.loose", 101));
        Assert.True(StableHash.Roll(1000, 1, 1, "V1", 1001));
        Assert.False(StableHash.Roll(0, 1, 1, "V1", 1001));
        var hits = Enumerable.Range(0, 10_000).Count(i => StableHash.Roll(300, 7, 1, "V4", i));
        Assert.InRange(hits, 2_850, 3_150);
    }

    private const ulong HashA = 2704779982820098267UL;
    private const ulong HashB = 16157916642632567531UL;

    [Fact]
    public void Route_AvoidsWarnedPlace_UnlessThereIsNoOtherWay()
    {
        int Id(string key) => City.Place(key).Id;
        string[] Keys(Route r) => [.. r.Places.Select(p => City.Place(p).Key)];
        Assert.Equal(["wohnviertel", "stadtpark", "parktor"], Keys(RouteFinder.Find(City, Id("wohnviertel"), Id("parktor"), [])));
        Assert.Equal(["wohnviertel", "hauptstrasse", "parktor"], Keys(RouteFinder.Find(City, Id("wohnviertel"), Id("parktor"), [Id("stadtpark")])));
        Assert.Equal(["wohnviertel", "stadtpark", "parktor"],
            Keys(RouteFinder.Find(City, Id("wohnviertel"), Id("parktor"), [Id("stadtpark"), Id("hauptstrasse")])));
    }
}
