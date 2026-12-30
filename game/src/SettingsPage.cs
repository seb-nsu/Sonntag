using System;
using Godot;

namespace Sonntag;

/// <summary>Einstellungen: Ton, Bild, Schrift, Hilfen, Sprache und der Weg zur Tastenbelegung.</summary>
public partial class SettingsPage : Page
{
    protected override string Title => Ui("einstellungen");

    protected override bool Small => true;

    public override bool Back()
    {
        Office.Show(new MenuPage());
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        body.AddChild(Volume(Ui("lautstaerke"), Settings.Volume, v => Settings.Volume = v));
        body.AddChild(Volume(Ui("musik"), Settings.Music, v => Settings.Music = v));
        body.AddChild(Volume(Ui("stimmen"), Settings.Voices, v => Settings.Voices = v));
        Switch(Ui(Settings.Captions ? "geraeusche_aus" : "geraeusche_an"), () => Settings.Captions = !Settings.Captions);
        Switch(Ui("schrift", Ui($"schrift_{Settings.TextSize}")), () =>
        {
            Settings.TextSize = (Settings.TextSize + 1) % Style.Scales.Length;
            Office.ApplyTextSize();
        });
        Switch(Ui("sprache"), () => Settings.Language = Settings.Language switch { "de" => "en", "en" => "es", _ => "de" });
        Switch(Ui(Settings.Fullscreen ? "vollbild_aus" : "vollbild_an"), () => Settings.Fullscreen = !Settings.Fullscreen);
        Switch(Ui(Settings.Poster ? "plakat_aus" : "plakat_an"), () => Settings.Poster = !Settings.Poster);
        Switch(Ui(Settings.Sparse ? "sparsam_aus" : "sparsam_an"), () => Settings.Sparse = !Settings.Sparse);
        Switch(Ui(Settings.Help ? "hilfe_aus" : "hilfe_an"), () => Settings.Help = !Settings.Help);
        body.AddChild(Style.Button(Ui("belegung"), () => Office.Show(new KeysPage())));
        body.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));

        void Switch(string text, Action change) => body.AddChild(Style.Button(text, () =>
        {
            change();
            Office.Redraw();
            Refresh();
        }));
    }

    private static HBoxContainer Volume(string name, float value, Action<float> set)
    {
        var row = new HBoxContainer();
        var text = Style.Text(name);
        text.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(text);
        var slider = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, CustomMinimumSize = new Vector2(320, 34) };
        slider.ValueChanged += v => set((float)v);
        row.AddChild(slider);
        return row;
    }
}

/// <summary>Tastenbelegung: Streifen wählen, dann die neue Taste oder den neuen Knopf drücken.</summary>
public partial class KeysPage : Page
{
    private (string Action, bool Pad)? _waiting;
    private string? _answer;

    protected override string Title => Ui("belegung");

    protected override bool Small => true;

    public override bool Back()
    {
        Office.Show(new SettingsPage());
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        var table = new GridContainer { Columns = 3 };
        table.AddThemeConstantOverride("h_separation", 24);
        table.AddThemeConstantOverride("v_separation", 8);
        body.AddChild(table);
        foreach (var head in new[] { "", Ui("tastatur"), Ui("gamepad") })
        {
            table.AddChild(Style.Text(head, Style.Faded));
        }

        foreach (var action in Bindings.Actions)
        {
            table.AddChild(Style.Text(Ui(action)));
            table.AddChild(Choice(action, false, KeyName(action)));
            table.AddChild(Choice(action, true, Bindings.Name(Bindings.PadOf(action))));
        }

        body.AddChild(Style.Text(_answer ?? Ui("belegung_fest"), _answer is null ? Style.Faded : Style.Stamp, 15));
        body.AddChild(Style.Button(Ui("belegung_standard"), () =>
        {
            Bindings.Reset();
            (_waiting, _answer) = (null, null);
            Refresh();
        }));
        body.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));
    }

    private string KeyName(string action) => Bindings.Name(Bindings.KeyOf(action)) ?? Ui("leertaste");

    private Button Choice(string action, bool pad, string name)
    {
        var chosen = _waiting == (action, pad);
        var button = Style.Button(name, () =>
        {
            (_waiting, _answer) = ((action, pad), Ui(pad ? "knopf_druecken" : "taste_druecken", Ui(action)));
            Refresh();
        }, kind: Style.Strip);
        button.ToggleMode = true;
        button.SetPressedNoSignal(chosen);
        return Style.Narrow(button);
    }

    /// <summary>Solange auf eine Taste gewartet wird, bekommt niemand sonst sie zu sehen.</summary>
    public override void _Input(InputEvent @event)
    {
        if (_waiting is not { } waiting || @event is not (InputEventKey or InputEventJoypadButton))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (!@event.IsPressed() || @event.IsEcho())
        {
            return;
        }

        if (@event.IsAction("ui_cancel"))
        {
            (_waiting, _answer) = (null, null);
        }
        else if (@event is InputEventJoypadButton != waiting.Pad)
        {
            return;     // Tastatur gedrückt, während auf das Gamepad gewartet wird, oder umgekehrt
        }
        else if (Bindings.Assign(waiting.Action, @event, out var swapped))
        {
            _answer = swapped is null ? Ui("belegt") : Ui("getauscht", Ui(swapped), waiting.Pad ? Bindings.Name(Bindings.PadOf(swapped)) : KeyName(swapped));
            _waiting = null;
        }
        else
        {
            _answer = Ui("fest_vergeben");
        }

        Refresh();
    }
}
