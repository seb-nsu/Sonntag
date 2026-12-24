using System.Linq;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Loop;

namespace Sonntag;

/// <summary>Zeitleiste: springen, gemerkte Anrufe wiederholen, zwei Sonntage vergleichen. Zeigt nur, was schon zu sehen war.</summary>
public partial class TimelinePage : Page
{
    private string? _answer;
    private int _first;
    private int _second;

    protected override string Title => Ui("zeitleiste");

    protected override void Build(VBoxContainer body)
    {
        if (!Engine.TimelineOpen)
        {
            body.AddChild(Style.Text(Ui("zeitleiste_zu")));
            return;
        }

        if (_answer is not null)
        {
            body.AddChild(Style.Text(_answer, Style.Stamp));
        }

        var page = Style.Column(body);
        page.AddChild(Style.Text(Ui("springen"), size: 21));
        var times = new HFlowContainer();
        foreach (var minute in Timeline.Jumps(Engine.State.History))
        {
            times.AddChild(Style.Button(Clock.Format(minute), () =>
            {
                Office.ClosePage();
                Office.JumpTo(minute);
            }, enabled: minute > Engine.State.Minute, kind: Style.Strip));
        }

        page.AddChild(times);
        page.AddChild(Style.Text(Ui("gemerkte"), size: 21));
        page.AddChild(Style.Button(Ui("merken"), () =>
        {
            Engine.SaveChain(Ui("gemerkt_name", Engine.State.Number.ToString()));
            Office.Save();
            Refresh();
        }, enabled: !Engine.State.Calls.IsEmpty));
        foreach (var chain in Engine.State.Saved)
        {
            page.AddChild(Style.Button(chain.Name, () => Replay(chain), enabled: Engine.State.Calls.IsEmpty && !Engine.DayOver));
            page.AddChild(Style.Text(string.Join("\n", chain.Calls.Select(Words.Call)), Style.Faded, 16));
        }

        ShowComparison(page);
    }

    private void Replay(SavedCallChain chain)
    {
        var before = Engine.State.Minute;
        var done = Engine.Replay(chain);
        _answer = Ui("wiederholt", done.ToString(), chain.Calls.Length.ToString()) + (done < chain.Calls.Length ? " " + Ui("anders") : "");
        Office.AfterJump(before);
        Refresh();
    }

    private void ShowComparison(VBoxContainer page)
    {
        page.AddChild(Style.Text(Ui("vergleichen"), size: 21));
        var loops = Engine.State.History.Add(Engine.Current);
        if (_second == 0)
        {
            (_first, _second) = (loops.Length - 3, loops.Length - 2);
        }

        var row = new HBoxContainer();
        page.AddChild(row);
        row.AddChild(Choose(_first, i => _first = i));
        row.AddChild(Choose(_second, i => _second = i));
        var (gone, added) = Timeline.Compare(loops[_first], loops[_second]);
        foreach (var s in gone)
        {
            page.AddChild(Style.Text(Ui("fehlt", Clock.Format(s.Minute), Words.Item(s.Kind)), Style.Stamp));
        }

        foreach (var s in added)
        {
            page.AddChild(Style.Text(Ui("neu", Clock.Format(s.Minute), Words.Item(s.Kind))));
        }

        if (gone.Count + added.Count == 0)
        {
            page.AddChild(Style.Text(Ui("gleich"), Style.Faded));
        }

        OptionButton Choose(int chosen, System.Action<int> pick)
        {
            var list = new OptionButton();
            foreach (var l in loops)
            {
                list.AddItem(Ui("sonntag", l.Number.ToString()));
            }

            list.Selected = chosen;
            list.ItemSelected += i =>
            {
                pick((int)i);
                Refresh();
            };
            return list;
        }
    }
}
