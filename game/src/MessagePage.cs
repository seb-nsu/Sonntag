using Godot;
using Sonntag.Core;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;

namespace Sonntag;

/// <summary>Kurzer Text mit einem Knopf zum Weitermachen.</summary>
public partial class MessagePage(string title, string text) : Page
{
    protected override string Title => Ui(title);

    protected override bool CanClose => false;

    public override bool Closes => true;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui(text), size: 22));
        body.AddChild(Style.Button(Ui("weiter"), Office.ClosePage));
    }
}

/// <summary>Ein Ende. Danach darf weitergespielt werden, bis zum besten.</summary>
public partial class EndingPage : Page
{
    protected override string Title => Ui($"ende_{Engine.Outcome}_titel");

    protected override bool CanClose => false;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui($"ende_{Engine.Outcome}_text"), size: 22));
        if (Engine.Outcome != Outcome.Festival)
        {
            body.AddChild(Style.Text(Ui("ende_weiter"), Style.Faded));
        }

        body.AddChild(Style.Button(Ui("weiter"), () => Office.Show(new EveningPage())));
    }
}

/// <summary>Abend: was anders war als sonst, dann beginnt der Sonntag von vorn.</summary>
public partial class EveningPage : Page
{
    protected override string Title => Ui("abend");

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui("abend_text"), size: 22));
        if (Engine.Outcome == Outcome.Catastrophe)
        {
            body.AddChild(Style.Text(Ui($"ende_{Outcome.Catastrophe}_text"), Style.Stamp));
        }

        var list = Style.Column(body);
        if (Engine.LastFullLoop is { } last)
        {
            list.AddChild(Style.Text(Ui("abend_vergleich", last.Number.ToString()), size: 23));
            var (gone, added) = Timeline.Compare(last, Engine.Current);
            foreach (var s in gone)
            {
                list.AddChild(Style.Text(Ui("fehlt", Clock.Format(s.Minute), Words.Item(s.Kind)), Style.Stamp));
            }

            foreach (var s in added)
            {
                list.AddChild(Style.Text(Ui("neu", Clock.Format(s.Minute), Words.Item(s.Kind))));
            }

            if (gone.Count + added.Count == 0)
            {
                list.AddChild(Style.Text(Ui("gleich"), Style.Faded));
            }
        }

        foreach (var r in Engine.State.Refuted)
        {
            if (r.Loop == Engine.State.Number)
            {
                list.AddChild(Style.Text($"{Ui("ohne_wirkung")}: {Words.Call(r.Call)}", Style.Faded));
            }
        }

        body.AddChild(Style.Button(Ui("neuer_sonntag"), Office.NextLoop));
    }
}

/// <summary>Menü mit Lautstärke, Sprache, Neubeginn und Beenden.</summary>
public partial class MenuPage : Page
{
    private bool _sure;

    protected override string Title => Ui("menue");

    protected override void Build(VBoxContainer body)
    {
        var volume = new HBoxContainer();
        volume.AddChild(Style.Text(Ui("lautstaerke")));
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = Settings.Volume, CustomMinimumSize = new Vector2(320, 34) };
        slider.ValueChanged += v => Settings.Volume = (float)v;
        volume.AddChild(slider);
        body.AddChild(volume);
        body.AddChild(Style.Button(Ui("sprache"), () =>
        {
            Settings.Language = Settings.Language == "de" ? "en" : "de";
            Office.Redraw();
            Refresh();
        }));
        body.AddChild(Style.Button(Ui("neuer_sonntag"), Office.NextLoop));
        body.AddChild(Style.Button(Ui(_sure ? "sicher" : "von_vorn"), () =>
        {
            if (_sure)
            {
                Office.StartOver();
                return;
            }

            _sure = true;
            Refresh();
        }));
        body.AddChild(Style.Button(Ui("beenden"), Office.Quit));
    }
}
