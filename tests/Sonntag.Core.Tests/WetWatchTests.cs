using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Simulation;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Referenzfall „Die nasse Uhr“: jede Variante liefert genau die festgelegten Fundstücke.</summary>
public class WetWatchTests
{
    private const string Watch = "uhr 08:14 [spur.gravur H. B.; spur.stehen.uhr 08:14; spur.algen; spur.haare rotbraun]";
    private const string WetTicket = "fahrschein 08:22 [spur.tarif senior; spur.abfahrt 2 08:20; spur.gruene_farbe; spur.nass; spur.nicht_entwertet]";
    private const string DryTicket = "fahrschein 08:45 [spur.tarif senior; spur.abfahrt 2 08:20; spur.gruene_farbe; spur.nicht_entwertet]";
    private const string Collar = "halsband 08:20 [spur.marke Bello; spur.stehen.halsband 08:10; spur.algen; spur.rest.leine]";

    [Fact]
    public void SimulateDay_WithoutCalls_LosesWatchAndWetTicket() => Assert.Equal([Watch, WetTicket], Evening());

    [Fact]
    public void SimulateDay_WithoutCalls_FollowsTheConceptTimeline()
    {
        var log = Day().Log.Events;
        string At(string rule, int actor) => Clock.Format(log.First(e => e.RuleId == rule && e.ActorId == actor).Minute);
        Assert.Equal("07:50", At(Rules.ItemFails, Yilmaz));
        Assert.Equal("08:10", At(Rules.PetWater, 101));
        Assert.Equal("08:14", At(Rules.HelpEnd, Brandt));
        Assert.Equal("08:20", At(Rules.Missed, Brandt));
    }

    [Fact]
    public void Remind_YilmazLeashBeforeWalk_LeavesTableEmpty() =>
        Assert.Empty(Evening(Call("07:49", Yilmaz, CallIntent.Remind, "gegenstand:leine")));

    [Fact]
    public void Warn_BrandtParkBeforeWalk_BringsCollarInstead() =>
        Assert.Equal([Collar], Evening(Call("07:59", Brandt, CallIntent.Warn, "ort:stadtpark")));

    [Theory]
    [InlineData("zeit:08:00")]
    [InlineData("zeit:08:14")]
    [InlineData("zeit:08:20")]
    public void Delay_Brandt_LosesCollarAndDryTicket(string card) =>
        Assert.Equal([Collar, DryTicket], Evening(Call("07:30", Brandt, CallIntent.Delay, card)));

    [Fact]
    public void Remind_BrandtWatch_KeepsWatchButLosesTicket() =>
        Assert.Equal([WetTicket], Evening(Call("07:30", Brandt, CallIntent.Remind, "gegenstand:uhr")));

    [Fact]
    public void Warn_YilmazPark_ChangesNothing() =>
        Assert.Equal([Watch, WetTicket], Evening(Call("07:30", Yilmaz, CallIntent.Warn, "ort:stadtpark")));

    [Theory]
    [InlineData("07:50", Yilmaz, CallIntent.Remind, "gegenstand:leine")]
    [InlineData("08:00", Brandt, CallIntent.Warn, "ort:stadtpark")]
    [InlineData("08:00", Brandt, CallIntent.Delay, "zeit:08:14")]
    [InlineData("08:14", Brandt, CallIntent.Remind, "gegenstand:uhr")]
    public void Call_InTheMinuteItHappens_ComesTooLate(string time, int who, CallIntent intent, string card) =>
        Assert.Equal([Watch, WetTicket], Evening(Call(time, who, intent, card)));

    [Fact]
    public void Solutions_FromChainFile_PreventTheWatch()
    {
        foreach (var solution in City.Chains.SelectMany(c => c.Solutions))
        {
            var calls = solution.Select(s => new Call(s.Latest, s.Resident, s.Intent, s.Card)).ToArray();
            Assert.DoesNotContain(Table.At(Day(calls), City.Day.End).Items, i => i.Kind == "uhr");
        }
    }

    [Fact]
    public void Clues_UniqueTraces_GiveCards_AmbiguousOnesOnlyNotes()
    {
        var items = Table.At(Day(), City.Day.End).Items;
        Assert.Equal(["person:brandt", "zeit:08:14", "ort:stadtpark", "person:bello"], items[0].Clues.Select(c => c.Card?.Id));
        Assert.Equal(["person:brandt", "zeit:08:20", "ort:parktor", null, null], items[1].Clues.Select(c => c.Card?.Id));
        Assert.All(items, i => Assert.InRange(i.Clues.Count, 3, City.Balance.MaxClues));
        Assert.Equal([ClueKind.Owner, ClueKind.Time, ClueKind.Place, ClueKind.Cause], items[0].Clues.Select(c => c.Kind));
    }
}
