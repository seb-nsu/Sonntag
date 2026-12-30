using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Loop;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

public class LoopTests
{
    private static LoopEngine NewGame() => new(City, 1);

    private static void InspectAll(LoopEngine g)
    {
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            Assert.NotNull(g.Inspect(i, out _));
        }
    }

    [Fact]
    public void Examined_LastsUntilACallChangesTheClues()
    {
        var g = NewGame();
        g.AdvanceTo(City.Day.End);
        Assert.All(g.TableNow.Items, i => Assert.False(g.Examined(i)));
        InspectAll(g);
        Assert.All(g.TableNow.Items, i => Assert.True(g.Examined(i)));

        // Am nächsten Sonntag gilt das Wissen weiter, ein neues Fundstück ist aber neu.
        g.NextLoop();
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        g.AdvanceTo(City.Day.End);
        Assert.Contains(g.TableNow.Items, i => !g.Examined(i));
    }

    [Fact]
    public void Examined_CountsHarmlessThings()
    {
        var g = NewGame();
        g.AdvanceTo(g.Town.Strays[0].Minute);
        var stray = LoopEngine.Found(g.StraysNow[0]);
        Assert.False(g.Examined(stray));
        g.InspectStray(stray.Loss.Item.Id);
        Assert.True(g.Examined(stray));
    }

    [Fact]
    public void RememberedCalls_CanBeRenamedAndForgotten()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:14"));
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        g.SaveChain("a");
        g.SaveChain("b");
        Assert.False(g.RenameChain("a", "b"));
        Assert.False(g.RenameChain("a", "  "));
        Assert.False(g.RenameChain("a", new string('x', LoopEngine.NameLength + 1)));
        Assert.False(g.RenameChain("fehlt", "c"));
        Assert.True(g.RenameChain("a", " Uhr retten "));
        Assert.Equal(["Uhr retten", "b"], g.State.Saved.Select(c => c.Name));
        g.ForgetChain("b");
        Assert.Equal("Uhr retten", Assert.Single(g.State.Saved).Name);
    }

    [Fact]
    public void Start_NobodyIsReachable()
    {
        var g = NewGame();
        Assert.Empty(CallValidator.LegalCalls(City, g.State));
        Assert.Equal(CallProblem.NotReachable, g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark"));
    }

    [Fact]
    public void Reachability_ComesFromTheTableAndSurvivesTheLoop()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:13"));
        Assert.Empty(g.State.Connections);
        Assert.Equal("uhr", Assert.Single(g.AdvanceTo(Clock.Parse("08:14"))).Kind);
        Assert.Equal([Brandt], g.State.Connections);
        g.NextLoop();
        Assert.Equal([Brandt], g.State.Connections);
        Assert.Equal(CallProblem.None, g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark"));
        g.AdvanceTo(Clock.Parse("08:20"));
        Assert.Contains(Yilmaz, g.State.Connections);
        Assert.DoesNotContain(Moser, g.State.Connections);
    }

    [Fact]
    public void PlaceCall_ChecksCardAndLimit()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:14"));
        Assert.Equal(CallProblem.UnknownCard, g.PlaceCall(Brandt, CallIntent.Remind, "gegenstand:uhr"));
        InspectAll(g);
        Assert.Equal(CallProblem.WrongCardKind, g.PlaceCall(Brandt, CallIntent.Warn, "gegenstand:uhr"));
        Assert.Equal(CallProblem.CardNotAboutPerson, g.PlaceCall(Brandt, CallIntent.Remind, "gegenstand:leine"));
        Assert.Equal(CallProblem.IntentLocked, g.PlaceCall(Brandt, CallIntent.Connect, "person:brandt"));
        Assert.Equal(CallProblem.UnknownCard, g.PlaceCall(Brandt, CallIntent.Warn, "quatsch"));
        Assert.Contains(new Call(g.State.Minute, Brandt, CallIntent.Remind, "gegenstand:uhr"), CallValidator.LegalCalls(City, g.State));
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(CallProblem.None, g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark"));
        }

        Assert.Equal(0, g.CallsLeft);
        Assert.Equal(CallProblem.NoCallsLeft, g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark"));
        g.AdvanceTo(City.Day.End);
        Assert.Equal(CallProblem.DayOver, g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark"));
    }

    [Fact]
    public void PlaceCall_AfterTheLoss_KeepsTheItemOnTheTable()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:14"));
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        Assert.Equal("uhr", Assert.Single(g.TableNow.Items).Kind);
    }

    [Fact]
    public void NextLoop_KeepsKnowledgeAndDropsCalls()
    {
        var g = NewGame();
        g.AdvanceTo(City.Day.End);
        InspectAll(g);
        g.Fill("nasse-uhr", "tier", "bello");
        var cards = g.State.Cards;
        g.NextLoop();
        Assert.Equal((2, "07:00"), (g.State.Number, Clock.Format(g.State.Minute)));
        Assert.Empty(g.State.Calls);
        Assert.Empty(g.TableNow.Items);
        Assert.Equal(cards, g.State.Cards);
        Assert.Equal("bello", g.Filled("nasse-uhr")["tier"]);
        Assert.Equal(2, g.LastFullLoop!.Seen.Length);
    }

    [Fact]
    public void EndOfDay_NotesOnlyCallsWithoutEffect()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:14"));
        g.NextLoop();
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        g.AdvanceTo(Clock.Parse("08:20"));
        g.PlaceCall(Yilmaz, CallIntent.Remind, "gegenstand:leine");
        g.AdvanceTo(City.Day.End);
        Assert.Equal((2, Yilmaz), (g.State.Refuted[0].Loop, Assert.Single(g.State.Refuted).Call.ResidentId));
    }

    [Fact]
    public void Clock_NeverRunsBackOrPastTheEnd()
    {
        var g = NewGame();
        g.AdvanceTo(Clock.Parse("08:14"));
        Assert.Empty(g.AdvanceTo(Clock.Parse("07:30")));
        Assert.Equal("08:14", Clock.Format(g.State.Minute));
        g.AdvanceTo(Clock.Parse("23:00"));
        Assert.True(g.DayOver);
        Assert.Equal(City.Day.End, g.State.Minute);
        Assert.Null(g.Inspect(9, out _));
    }

    [Fact]
    public void Notebook_TellsOnlyWhenExactlyOneIsWrong()
    {
        var g = NewGame();
        g.AdvanceTo(City.Day.End);
        InspectAll(g);
        Assert.Equal(NoteResult.UnknownTerm, g.Fill("nasse-uhr", "ursache", "leine_gerissen"));
        g.NextLoop();
        g.PlaceCall(Brandt, CallIntent.Warn, "ort:stadtpark");
        g.AdvanceTo(City.Day.End);
        InspectAll(g);

        Assert.Equal(NoteResult.UnknownBlank, g.Fill("nasse-uhr", "wetter", "bello"));
        foreach (var (blank, term) in new[] { ("tier", "bello"), ("ort", "teich"), ("ursache", "leine_gerissen"), ("retter", "yilmaz"), ("gegenstand", "uhr") })
        {
            Assert.Equal(NoteResult.Noted, g.Fill("nasse-uhr", blank, term));
        }

        Assert.Equal(NoteResult.Noted, g.Fill("nasse-uhr", "zeit", "08:14"));   // zwei falsch: kein Hinweis
        Assert.Equal(NoteResult.OneWrong, g.Fill("nasse-uhr", "retter", "brandt"));
        Assert.Equal(NoteResult.Confirmed, g.Fill("nasse-uhr", "zeit", "08:10"));
        Assert.Equal(NoteResult.AlreadyConfirmed, g.Fill("nasse-uhr", "zeit", "08:14"));
        Assert.Contains("nasse-uhr", g.State.Confirmed);
    }

    [Theory]
    [InlineData("ort:stadtpark", true)]
    [InlineData("zeit:08:14", true)]
    [InlineData("zeit:spät", false)]
    [InlineData("wetter:regen", false)]
    [InlineData("stadtpark", false)]
    public void ClueCard_ParsesOnlyKnownKinds(string id, bool ok)
    {
        Assert.Equal(ok, ClueCard.TryParse(id, out var card));
        if (ok)
        {
            Assert.Equal(id, card.Id);
        }
    }
}
