using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Text;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Sonderschichten nach dem wahren Ende.</summary>
public class ShiftTests
{
    /// <summary>Eine Partie nach dem Ende, mit allen Karten, die der Weg braucht.</summary>
    private static LoopEngine Finished(params IEnumerable<Call> calls) => new(Full, new LoopEngine(Full, 1, 3).State with
    {
        Finished = true,
        Connections = [.. Full.Residents.Select(r => r.Id)],
        Cards = [.. calls.Select(c => new CardSource(c.ClueCardId, c.ResidentId))],
    });

    public static TheoryData<string> Tasks => [.. Full.Shifts.Where(s => s.Goal is not null).Select(s => s.Key)];

    [Theory]
    [MemberData(nameof(Tasks))]
    public void EveryTask_CanBeSolved_AndNotByWaiting(string key)
    {
        var shift = Full.Shifts.First(s => s.Key == key);
        var calls = shift.Solution.Select(s => s.ToCall()).ToList();
        var g = Finished(calls);
        Assert.True(g.StartShift(key));
        g.AdvanceTo(Full.Day.End);
        Assert.False(g.ShiftSolved);
        Assert.Empty(g.State.ShiftsDone);

        g.NextLoop();
        Assert.Equal(key, g.State.Shift);
        Assert.Equal(shift.Calls, g.CallsLeft);
        foreach (var c in calls)
        {
            g.AdvanceTo(c.Minute);
            Assert.Equal(CallProblem.None, g.PlaceCall(c.ResidentId, c.Intent, c.ClueCardId));
        }

        g.AdvanceTo(Full.Day.End);
        Assert.True(g.ShiftSolved, $"{Outcomes.Of(g.Day)}, verloren: {string.Join(", ", g.Day.Losses.Select(l => l.Item.Item))}");
        Assert.Contains(key, SaveGame.Read(Full, SaveGame.Write(g))!.State.ShiftsDone);
    }

    [Fact]
    public void Shifts_StartOnlyAfterTheTrueEnding()
    {
        var g = new LoopEngine(Full, 1, 3);
        Assert.False(g.StartShift("verschlafen"));
        Assert.Equal(1, g.State.Number);
        Assert.False(Finished().StartShift("gibt-es-nicht"));

        // Wer vor den Sonderschichten abgefahren ist, hat das Ende auch gesehen.
        Assert.True(new LoopEngine(Full, g.State with { Left = true }).State.Finished);
    }

    [Fact]
    public void Shift_HasItsOwnPhoneRules()
    {
        var bag = Call("10:59", 8, CallIntent.Connect, "person:hofer");
        var g = Finished(bag);
        g.StartShift("verschlafen");
        g.AdvanceTo(bag.Minute);
        Assert.Equal(CallProblem.ShiftForbids, g.PlaceCall(8, CallIntent.Connect, "person:hofer"));
        g.AdvanceTo(bag.Minute + 1);
        Assert.Equal(CallProblem.None, g.PlaceCall(8, CallIntent.Connect, "person:hofer"));

        g.StartShift("nur-warnen");
        Assert.Equal(CallProblem.ShiftForbids, g.PlaceCall(8, CallIntent.Connect, "person:hofer"));
        g.StartShift(null);
        Assert.Null(g.Shift);
        Assert.Equal(5, g.CallsLeft);
        Assert.Equal(CallProblem.None, g.PlaceCall(8, CallIntent.Connect, "person:hofer"));
    }

    /// <summary>In einer Sonderschicht fährt er nicht ab, sonst wäre die Schicht um 16:20 Uhr vorbei.</summary>
    [Fact]
    public void Clerk_StaysDuringAShift()
    {
        foreach (var (key, leaves) in new[] { ("freier-sonntag", false), (null, true) })
        {
            var g = Finished(ActThreeTests.Festival);
            g = new LoopEngine(Full, g.State with { Confirmed = [.. Full.Chains.Select(c => c.Key)] });
            g.StartShift(key);
            foreach (var c in ActThreeTests.Festival.OrderBy(c => c.Minute))
            {
                g.AdvanceTo(c.Minute);
                Assert.Equal(CallProblem.None, g.PlaceCall(c.ResidentId, c.Intent, c.ClueCardId));
            }

            g.AdvanceTo(Full.Day.End);
            Assert.Equal(leaves, g.State.Left);
            Assert.False(g.ShiftSolved);
        }
    }

    [Fact]
    public void Award_NeedsEveryTask()
    {
        var all = Full.Shifts.Where(s => s.Goal is not null).Select(s => s.Key).ToList();
        LoopEngine With(IEnumerable<string> done) => new(Full, Finished().State with { ShiftsDone = [.. done] });
        Assert.Contains("ueberstunden", Awards.Earned(With(all)));
        Assert.DoesNotContain("ueberstunden", Awards.Earned(With(all.Skip(1))));
    }

    [Fact]
    public void Save_WithAnUnknownShift_IsRefused()
    {
        var g = Finished();
        g.StartShift("sparsam");
        Assert.NotNull(SaveGame.Read(Full, SaveGame.Write(g)));
        Assert.Null(SaveGame.Read(Full, SaveGame.Write(g).Replace("sparsam", "gibt-es-nicht")));
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("es")]
    public void Shifts_HaveTheirTexts(string language)
    {
        var texts = Texts(language);
        Assert.All(Full.Shifts, s => Assert.True(texts.Has($"schicht.{s.Key}") && texts.Has($"schicht.{s.Key}.text")));
    }
}
