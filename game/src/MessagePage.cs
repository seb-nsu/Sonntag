using System.Linq;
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

    protected override bool Small => true;

    public override bool Closes => true;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui(text), size: 20));
        body.AddChild(Style.Button(Ui("weiter"), Office.ClosePage, kind: Style.Primary));
    }
}

/// <summary>Schluss der Demo. Wer mag, spielt den Morgen weiter.</summary>
public partial class DemoEndPage : Page
{
    protected override string Title => Ui("akt_1_titel");

    protected override bool CanClose => false;

    protected override bool Small => true;

    public override bool Closes => true;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui("demo_text"), size: 20));
        body.AddChild(Style.Text(Ui("demo_stand"), Style.Faded));
        body.AddChild(Style.Button(Ui("weiter"), Office.ClosePage, kind: Style.Primary));
        body.AddChild(Style.Button(Ui("beenden"), Office.Quit));
    }
}

/// <summary>Ein Ende. Danach darf weitergespielt werden, bis zum besten.</summary>
public partial class EndingPage : Page
{
    protected override string Title => Ui($"ende_{Engine.Outcome}_titel");

    protected override bool CanClose => false;

    protected override bool Small => true;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Words.Text(Engine.Story), size: 20));
        if (Engine.Outcome < Outcome.Festival)
        {
            body.AddChild(Style.Text(Ui("ende_weiter"), Style.Faded));
        }
        else if (Engine.Outcome == Outcome.Festival && Engine.Town.Chains.Any(c => c.Own is not null))
        {
            body.AddChild(Style.Text(Ui(!Engine.ActComplete ? "ende_offen" : Outcomes.TrainWaits(Engine.Day) ? "ende_ohne_signal" : "ende_zug"), Style.Faded));
        }

        body.AddChild(Style.Button(Ui("weiter"), () => Office.Show(new CreditsPage()), kind: Style.Primary));
    }
}

/// <summary>Abspann: was aus den Dingen wurde. Nur nach dem wahren Ende ist danach Schluss.</summary>
public partial class CreditsPage : Page
{
    private bool _sure;

    protected override string Title => Ui("abspann");

    protected override bool CanClose => false;

    protected override void Build(VBoxContainer body)
    {
        var list = Style.Column(body);
        foreach (var line in Epilogue.Lines(Engine.Day))
        {
            list.AddChild(Style.Text(Words.Text(line)));
        }

        if (!Engine.State.Left)
        {
            body.AddChild(Style.Button(Ui("weiter"), () => Office.Show(new EveningPage()), kind: Style.Primary));
            return;
        }

        list.AddChild(Style.Text(Ui("abspann_zettel"), Style.Stamp));
        list.AddChild(Style.Text(Ui("abspann_technik"), Style.Faded, 16));
        body.AddChild(Style.Button(Ui("beenden"), Office.Quit));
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
    }
}

/// <summary>Abend: was anders war als sonst, dann beginnt der Sonntag von vorn.</summary>
public partial class EveningPage : Page
{
    protected override string Title => Ui("abend");

    /// <summary>Am ersten Abend gibt es noch nichts zu vergleichen, da reicht ein Zettel.</summary>
    protected override bool Small => Engine.LastFullLoop is null && Engine.State.Refuted.All(r => r.Loop != Engine.State.Number);

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Style.Text(Ui("abend_text"), size: 20));
        if (Engine.Outcome < Outcome.Saved)
        {
            body.AddChild(Style.Text(Words.Text(Engine.Story), Style.Stamp));
        }

        var list = Style.Column(body);
        if (Engine.LastFullLoop is { } last)
        {
            list.AddChild(Style.Text(Ui("abend_vergleich", last.Number.ToString()), size: 21));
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

        body.AddChild(Style.Button(Ui("neuer_sonntag"), Office.NextLoop, kind: Style.Primary));
    }
}

/// <summary>Menü mit Lautstärke, Sprache, Neubeginn und Beenden.</summary>
public partial class MenuPage : Page
{
    private bool _sure;

    protected override string Title => Ui("menue");

    protected override bool Small => true;

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Volume(Ui("lautstaerke"), Settings.Volume, v => Settings.Volume = v));
        body.AddChild(Volume(Ui("musik"), Settings.Music, v => Settings.Music = v));
        body.AddChild(Style.Button(Ui("sprache"), () =>
        {
            Settings.Language = Settings.Language == "de" ? "en" : "de";
            Office.Redraw();
            Refresh();
        }));
        body.AddChild(Style.Button(Ui(Settings.Fullscreen ? "vollbild_aus" : "vollbild_an"), () =>
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            Refresh();
        }));
        body.AddChild(Style.Button(Ui(Settings.Poster ? "plakat_aus" : "plakat_an"), () =>
        {
            Settings.Poster = !Settings.Poster;
            Office.Redraw();
            Refresh();
        }));
        body.AddChild(Style.Button(Ui(Settings.Help ? "hilfe_aus" : "hilfe_an"), () =>
        {
            Settings.Help = !Settings.Help;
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
        body.AddChild(Style.Button(Ui("lizenzen"), () => Office.Show(new LicencePage())));
        body.AddChild(Style.Button(Ui("beenden"), Office.Quit));
    }

    private static HBoxContainer Volume(string name, float value, System.Action<float> set)
    {
        var row = new HBoxContainer();
        row.AddChild(Style.Text(name));
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, CustomMinimumSize = new Vector2(320, 34) };
        slider.ValueChanged += v => set((float)v);
        row.AddChild(slider);
        return row;
    }
}
