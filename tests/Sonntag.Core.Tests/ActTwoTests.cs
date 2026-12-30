using Sonntag.Core.Calls;
using Sonntag.Core.Checks;
using Sonntag.Core.Loop;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;
using Sonntag.Core.Town;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Die Brücke: drei Bedingungen, vier Ausgänge.</summary>
public class ActTwoTests
{
    private const int Fink = 4;
    private const int Keller = 5;
    private const int Hofer = 7;
    private const int Stern = 8;
    private const int Lang = 10;

    private static readonly TownState Town = Full.ForAct(2);
    private static readonly ChainChecker Checker = new(Full, 1, 2);

    private static readonly Call Bag = Call("09:39", Stern, CallIntent.Remind, "gegenstand:aktentasche");
    private static readonly Call Van = Call("10:14", Keller, CallIntent.Remind, "gegenstand:lieferwagen");
    private static readonly Call Bike = Call("10:44", Fink, CallIntent.Remind, "gegenstand:fahrrad");

    private static DayResult Sunday(params Call[] calls) => DaySimulator.SimulateDay(Town, 1, [.. calls.OrderBy(c => c.Minute)]);

    private static string[] Table(params Call[] calls) =>
        [.. Core.Simulation.Table.At(Sunday(calls), Town.Day.End).Items.Select(i => $"{i.Kind} {Clock.Format(i.Loss.Minute)}")];

    private static bool Happens(DayResult day, string rule) => day.Log.Events.Any(e => e.RuleId == rule);

    [Fact]
    public void WithoutCalls_TheBagTheListAndTheCapArrive()
    {
        var table = Table();
        Assert.Contains("liederheft 09:11", table);
        Assert.Contains("lieferliste 10:25", table);
        Assert.Contains("notenmappe 11:20", table);
        Assert.Contains("besucherzettel 12:00", table);
        Assert.Contains("kuchentafel 12:10", table);
        Assert.Contains("taktstock 13:00", table);
        Assert.Contains("absagebrief 14:00", table);
        Assert.Contains("muetze 16:00", table);
        Assert.DoesNotContain(table, t => t.StartsWith("bild"));
    }

    [Fact]
    public void ActOne_KnowsNothingOfActTwo()
    {
        var morning = Full.ForAct(1);
        Assert.DoesNotContain(morning.Residents, r => r.Id is Keller or Hofer or Stern or Lang);
        Assert.DoesNotContain(morning.Places, p => p.Key is "cafe" or "rathaus" or "probenraum");
        Assert.Equal(4, morning.Chains.Count);
        Assert.Equal(12, Town.Chains.Count);
        Assert.DoesNotContain(morning.Residents.SelectMany(r => r.Notes), n => n.Key is "brandt_trompete" or "reiter_stelle");
    }

    /// <summary>Jede Verbindung der drei Bedingungen und das Ende, zu dem sie führt.</summary>
    [Theory]
    [InlineData(false, false, false, Outcome.Catastrophe)]
    [InlineData(false, true, false, Outcome.Catastrophe)]
    [InlineData(false, false, true, Outcome.Catastrophe)]
    [InlineData(false, true, true, Outcome.Catastrophe)]
    [InlineData(true, false, false, Outcome.Saved)]
    [InlineData(true, true, false, Outcome.Saved)]
    [InlineData(true, false, true, Outcome.Held)]
    [InlineData(true, true, true, Outcome.Festival)]
    public void Conditions_DecideTheEnding(bool report, bool street, bool bolts, Outcome expected)
    {
        Call[] calls = [.. report ? [Bag] : Array.Empty<Call>(), .. street ? [Van] : Array.Empty<Call>(), .. bolts ? [Bike] : Array.Empty<Call>()];
        var day = Sunday(calls);
        Assert.Equal(expected, Outcomes.Of(day));
        Assert.Equal((report ? 1 : 0) + (street ? 1 : 0) + (bolts ? 1 : 0), Outcomes.SolvedConditions(day).Count);
        Assert.Equal(expected >= Outcome.Held, Happens(day, Rules.BridgeHolds));
        Assert.Equal(expected < Outcome.Held, Happens(day, Rules.BridgeCollapse));

        // Mütze nach der Katastrophe, Bild nach dem abgesagten Fest, beim Fest keines von beiden.
        var table = Table(calls);
        Assert.Equal(expected == Outcome.Catastrophe, table.Contains("muetze 16:00"));
        Assert.Equal(expected is Outcome.Saved or Outcome.Held, table.Contains("bild 16:05"));
    }

    [Theory]
    [InlineData("11:21", true)]
    [InlineData("11:45", true)]
    [InlineData("12:01", false)]
    public void ConnectingJakobWithLena_BringsTheReportBackInTime(string time, bool saved)
    {
        var day = Sunday(Call(time, Stern, CallIntent.Connect, "person:hofer"));
        Assert.Equal(saved, Happens(day, Rules.ReportHanded));
        Assert.Equal(saved ? Outcome.Saved : Outcome.Catastrophe, Outcomes.Of(day));
        Assert.Contains(day.Log.Events, e => e.RuleId == Rules.BagReturned);
    }

    /// <summary>„Bis zwölf Uhr“ heißt einschließlich: Punkt zwölf ist das Gutachten noch rechtzeitig, eine Minute später nicht mehr.</summary>
    [Fact]
    public void Report_CountsInTheLastMinute()
    {
        var deadline = Town.Chains.Select(c => c.Report).OfType<Report>().Single().Deadline;
        int? Handed(string time) => Sunday(Call(time, Stern, CallIntent.Connect, "person:hofer")).Log.Events.FirstOrDefault(e => e.RuleId == Rules.ReportHanded)?.Minute;
        Assert.Equal(deadline, Handed(Clock.Format(deadline - Town.Balance.ConnectMinutes)));
        Assert.Null(Handed(Clock.Format(deadline - Town.Balance.ConnectMinutes + 1)));
    }

    [Fact]
    public void Connect_WorksFromBothSides() =>
        Assert.Equal(Outcome.Saved, Outcomes.Of(Sunday(Call("11:21", Hofer, CallIntent.Connect, "person:stern"))));

    /// <summary>Mit seiner Uhr, oder wenn Jakob später anfängt, ist Herr Brandt rechtzeitig bei der Probe.</summary>
    [Fact]
    public void Rehearsal_NeedsBrandtsWatchOrMoreTime()
    {
        Assert.True(Happens(Sunday(Call("07:30", Brandt, CallIntent.Warn, "ort:stadtpark")), Rules.RehearsalWorks));
        Assert.True(Happens(Sunday(Call("11:30", Stern, CallIntent.Delay, "zeit:13:00")), Rules.RehearsalWorks));
        Assert.False(Happens(Sunday(), Rules.RehearsalWorks));
    }

    /// <summary>Lena kommt mit dem Modell zu spät, solange sie die Tasche sucht. Weiß Aylin davon, wartet die Klasse.</summary>
    [Theory]
    [InlineData("07:00", "yilmaz", true)]
    [InlineData("11:50", "yilmaz", true)]
    [InlineData("11:51", "yilmaz", false)]
    [InlineData("11:50", "stern", true)]
    [InlineData("11:51", "stern", false)]
    public void Model_ArrivesInTime_OrTheClassWaits(string time, string who, bool shown)
    {
        Assert.Contains(Sunday().Losses, l => l.Item.Item == "modell" && l.Minute == Clock.Parse("13:30"));
        var day = Sunday(Call(time, Town.Residents.First(r => r.Key == who).Id, CallIntent.Connect, "person:hofer"));
        Assert.Equal(shown, day.Losses.All(l => l.Item.Item != "modell"));
        Assert.Equal(shown && who == "yilmaz", Happens(day, Rules.WillWait));
        Assert.Equal(!Happens(day, Rules.ReportHanded), Happens(day, Rules.ReportSearch));
    }

    /// <summary>Ein ganzer Wagen bringt das Mehl. Ein kaputter nicht, dann hilft nur ein rechtzeitiges Gespräch, solange er liegenbleibt.</summary>
    [Theory]
    [InlineData("10:00", false)]
    [InlineData("10:30", true)]
    [InlineData("11:20", true)]
    [InlineData("11:45", false)]
    public void ConnectingRosaWithTom_GetsTheFlourInTime(string time, bool cake)
    {
        Assert.True(Happens(Sunday(Van), Rules.SupplyArrives));
        foreach (var call in new[] { Call(time, Fink, CallIntent.Connect, "person:keller"), Call(time, Keller, CallIntent.Connect, "person:fink") })
        {
            var day = Sunday(call);
            Assert.Equal(cake, Happens(day, Rules.SupplyArrives));
            Assert.Equal(!cake, Happens(day, Rules.SupplyMissing));
            Assert.Equal(Outcome.Catastrophe, Outcomes.Of(day));
        }
    }

    [Fact]
    public void ConnectingJakobWithSomeoneElse_DoesNotHelpTheBag() =>
        Assert.False(Happens(Sunday(Call("08:30", Stern, CallIntent.Connect, "person:brandt")), Rules.ReportHanded));

    [Fact]
    public void SavingTheLetter_CostsOttoHisJob()
    {
        var table = Table(Call("13:39", Lang, CallIntent.Remind, "gegenstand:fahrrad"));
        Assert.DoesNotContain(table, t => t.StartsWith("absagebrief"));
        Assert.Contains(table, t => t.StartsWith("dienstschild"));
        Assert.DoesNotContain(Table(), t => t.StartsWith("dienstschild"));
    }

    /// <summary>Zwei Dinge, die sich einen Platz auf dem Tisch teilen, dürfen nie zusammen daliegen.</summary>
    [Fact]
    public void SharedPlaces_AreNeverNeededTwice()
    {
        var pairs = Town.AllItems.Where(i => i.SharesPlaceWith is not null).ToList();
        Assert.Equal(4, pairs.Count);
        Assert.Equal(16, Town.AllItems.Count(i => i.SharesPlaceWith is null && !Town.Kind(i.Item).NeverLost));
        Assert.All(Checker.SingleTables, t => Assert.DoesNotContain(pairs,
            p => t.Items.Any(i => i.Loss.Item.Id == p.Id) && t.Items.Any(i => i.Loss.Item.Id == p.SharesPlaceWith)));
    }

    [Fact]
    public void RemindingRosaOfTheCap_SavesNoOne()
    {
        var day = Sunday(Call("07:00", Fink, CallIntent.Remind, "gegenstand:muetze"));
        Assert.Equal(Outcome.Catastrophe, Outcomes.Of(day));
        Assert.Contains(day.Losses, l => l.Item.Item == "muetze");
    }

    [Fact]
    public void Connect_IsLockedInActOneAndNeedsAnotherHuman()
    {
        var state = Checker.Knowledge with { Minute = Clock.Parse("08:00") };
        Assert.Equal(CallProblem.IntentLocked, CallValidator.Check(Town, state with { Act = 1 }, Stern, CallIntent.Connect, "person:hofer"));
        Assert.Equal(CallProblem.None, CallValidator.Check(Town, state, Stern, CallIntent.Connect, "person:hofer"));
        Assert.Equal(CallProblem.WrongCardKind, CallValidator.Check(Town, state, Stern, CallIntent.Connect, "person:stern"));
        Assert.Equal(CallProblem.WrongCardKind, CallValidator.Check(Town, state, Stern, CallIntent.Connect, "person:bello"));
    }

    [Fact]
    public void EveryChain_KeepsTheFairnessRules()
    {
        Assert.Empty(Town.Chains.SelectMany(c => Checker.Check(c).Where(f => !f.Ok).Select(f => $"{c.Key} {f.Rule}: {f.Text}")));
        Assert.All(Checker.ItemsPerHour(), h => Assert.InRange(h.Count, 0, 4));
        Assert.Empty(Checker.SolvingTwoConditions());
    }

    [Fact]
    public void Bot_DoesNotSaveTheBridgeBeforeLoopFour() =>
        Assert.Equal(0, Enumerable.Range(1, 200).AsParallel().Count(i => FairnessBot.BridgeLoop(Full, (ulong)i, 3) > 0));

    /// <summary>Eine ganze Partie: Akt 1 erklären, in Akt 2 zusehen, die drei Sätze füllen, das Fest erleben.</summary>
    [Fact]
    public void WholeGame_LeadsFromActOneToTheFestival()
    {
        var g = new LoopEngine(Full, 1);
        Watch(g);
        g.NextLoop();
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        Watch(g);
        Assert.Null(g.Outcome);
        Explain(g);
        Assert.True(g.ActComplete);
        g.NextLoop();

        Assert.Equal(2, g.State.Act);
        Assert.Equal(4, g.CallsLeft);
        Watch(g);
        Assert.Equal(Outcome.Catastrophe, g.Outcome);
        Explain(g);
        Assert.True(g.ActComplete);
        g.NextLoop();

        Assert.Equal(3, g.State.Act);
        Assert.Equal(5, g.CallsLeft);
        foreach (var call in new[] { Bag, Van, Bike })
        {
            g.AdvanceTo(call.Minute);
            Assert.Equal(CallProblem.None, g.PlaceCall(call.ResidentId, call.Intent, call.ClueCardId));
        }

        var back = SaveGame.Read(Full, SaveGame.Write(g));
        Assert.NotNull(back);
        Assert.Equal(3, back.State.Act);
        g.AdvanceTo(Full.Day.End);
        back.AdvanceTo(Full.Day.End);
        Assert.Equal(Outcome.Festival, g.Outcome);
        Assert.Equal(Outcome.Festival, back.Outcome);
    }

    private static void Watch(LoopEngine g)
    {
        g.AdvanceTo(Full.Day.End);
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }
    }

    private static void Explain(LoopEngine g)
    {
        foreach (var entry in g.Town.Notebook.Where(e => !g.State.Confirmed.Contains(e.Chain)))
        {
            var results = entry.Blanks.Select(b => (b.Key, Result: g.Fill(entry.Chain, b.Key, b.Value))).ToList();
            Assert.DoesNotContain(results, r => r.Result == NoteResult.UnknownTerm);
            Assert.Equal(NoteResult.Confirmed, results[^1].Result);
        }
    }
}
