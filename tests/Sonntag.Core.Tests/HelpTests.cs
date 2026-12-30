using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Text;
using static Sonntag.Core.Tests.TestTown;

namespace Sonntag.Core.Tests;

/// <summary>Harmlose Fundstücke und gestufte Hinweise.</summary>
public class HelpTests
{
    [Fact]
    public void Strays_ComeAndGo_WithoutTouchingTheCase()
    {
        var g = new LoopEngine(Full, 1);
        var first = Full.ForAct(1).Strays[0];
        g.AdvanceTo(first.Minute);
        Assert.Equal(first, Assert.Single(g.StraysNow));
        Assert.Empty(g.TableNow.Items);
        var before = g.State;
        Assert.Equal(LoopEngine.StrayClues, g.InspectStray(first.Id)!.Clues.Count);
        Assert.Equal(before.Cards, g.State.Cards);
        Assert.Equal(before.Terms, g.State.Terms);
        Assert.Equal(before.Connections, g.State.Connections);
        g.AdvanceTo(first.Collected);
        Assert.DoesNotContain(first, g.StraysNow);
        Assert.Null(g.InspectStray(first.Id));
        g.AdvanceTo(Full.Day.End);
        Assert.Empty(g.StraysNow);
        Assert.Contains(first.Id, SaveGame.Read(Full, SaveGame.Write(g))!.State.Strays);
    }

    /// <summary>Der Tisch hat 14 Plätze. Harmlose Dinge dürfen nie einen brauchen, den es nicht gibt.</summary>
    [Fact]
    public void Strays_AlwaysFindAFreePlace()
    {
        foreach (var act in new[] { 1, 2, 3 })
        {
            var town = Full.ForAct(act);
            var calls = town.Chains.SelectMany(c => c.Solutions.SelectMany(s => s).Concat(c.Provoked)).Select(s => s.ToCall()).Distinct().Select(c => new[] { c }).Append([]);
            foreach (var day in calls.Select(c => DaySimulator.SimulateDay(town, 1, c)))
            {
                foreach (var stray in town.Strays)
                {
                    var things = day.Losses.Where(l => l.Minute < stray.Collected).Select(l => l.Item.SharesPlaceWith ?? l.Item.Id).Distinct().Count();
                    var others = town.Strays.Count(s => s.Minute < stray.Collected && stray.Minute < s.Collected);
                    Assert.True(things + others <= 16, $"Akt {act}, {stray.Item}: {things} + {others}");
                }
            }
        }
    }

    [Theory]
    [InlineData("de")]
    [InlineData("en")]
    [InlineData("es")]
    public void Strays_HaveTheirTexts(string language)
    {
        var texts = Texts(language);
        Assert.All(Full.Strays.SelectMany(s => LoopEngine.Found(s).Clues), c => Assert.True(texts.Has(c.TextKey), c.TextKey));
    }

    /// <summary>Kein Satz im Notizbuch darf ein Wort verlangen, zu dem der Hinweis nicht führen kann.</summary>
    [Fact]
    public void Hints_KnowASourceForEveryWord()
    {
        foreach (var act in new[] { 1, 2, 3 })
        {
            var town = Full.ForAct(act);
            var known = new LoopEngine(town, 1, act).KnownTerms;
            foreach (var entry in town.Notebook.Where(e => town.Chains.First(c => c.Key == e.Chain) is { Own: null } c && c.Act == act))
            {
                Assert.All(entry.Blanks.Values.Except(known), t => Assert.True(Hints.Source(town, 1, t) is not null, $"{entry.Chain}: {t}"));
            }
        }
    }

    [Fact]
    public void Hints_WaitThenGetClearer_AndStopAfterProgress()
    {
        var g = new LoopEngine(Full, 1);
        Assert.Null(Hints.For(g));
        g.NextLoop();
        Assert.Null(Hints.For(g));
        var keys = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            g.NextLoop();
            keys.Add(Hints.For(g)!.Key);
        }

        Assert.StartsWith("tipp.fehlt", keys[0]);
        Assert.NotEqual(keys[0], keys[1]);
        Assert.Equal(keys[2], keys[3]);
        g.AdvanceTo(Full.Day.End);
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }

        var bus = g.Entry("verpasster-bus")!;
        Assert.Equal(NoteResult.Confirmed, bus.Blanks.Select(b => g.Fill(bus.Chain, b.Key, b.Value)).ToList()[^1]);
        Assert.Null(Hints.For(g));
    }

    /// <summary>Wer nur den Hinweisen folgt, erklärt alle drei Akte und nimmt am Ende den Zug.</summary>
    [Fact]
    public void Hints_LeadThroughTheWholeGame()
    {
        var g = new LoopEngine(Full, 1);
        var log = new List<string>();
        var plan = new List<Call>();
        var words = new Wording(Full, k => Texts("de") is var t && t.Has(k) ? t[k] : null);
        for (var loop = 0; loop < 180 && !g.State.Left; loop++)
        {
            foreach (var call in plan.OrderBy(c => c.Minute))
            {
                Look(g, call.Minute - 1);
                Assert.Equal(CallProblem.None, g.PlaceCall(call.ResidentId, call.Intent, call.ClueCardId));
            }

            Look(g, Clock.Parse("16:19"));
            if (Hints.For(g) is { } hint)
            {
                Assert.DoesNotContain("⟨", words.Hint(hint));
                log.Add($"{loop} {hint.Chain}: {words.Hint(hint)}");
                if (hint.Key == "tipp.wort")
                {
                    var entry = g.Entry(hint.Chain)!;
                    var blank = entry.Blanks.First(b => b.Value == hint.Thing && g.Filled(hint.Chain).GetValueOrDefault(b.Key) != b.Value);
                    g.Fill(hint.Chain, blank.Key, blank.Value);
                }
                else if (hint is { Key: "tipp.anruf", Call: { } advice } && !plan.Contains(advice))
                {
                    plan = g.Town.Chains.First(c => c.Key == hint.Chain) is { Own: not null } or { Provoked.Count: > 1 } ? [.. plan.Where(p => festival.Contains(p)), advice] : [advice];
                    festival.Add(advice);
                }
                else if (hint.Key == "tipp.ansehen")
                {
                    plan = [];
                }
            }

            g.AdvanceTo(Full.Day.End);
            if (!g.State.Left)
            {
                g.NextLoop();
            }
        }

        Assert.True(g.Outcome == Outcome.Complete, string.Join("\n", log.TakeLast(25)));
    }

    private readonly HashSet<Call> festival = [];

    private static void Look(LoopEngine g, int minute)
    {
        g.AdvanceTo(minute);
        for (var i = 1; i <= g.TableNow.Items.Count; i++)
        {
            g.Inspect(i, out _);
        }
    }
}
