using System;
using Godot;

namespace Sonntag;

/// <summary>Gemeinsames Aussehen der Oberfläche: Amtspapier, dunkles Holz, Stempelrot.</summary>
public static class Style
{
    public static readonly Color Ink = new(0.16f, 0.13f, 0.11f);
    public static readonly Color Faded = new(0.42f, 0.36f, 0.30f);
    public static readonly Color Stamp = new(0.66f, 0.13f, 0.11f);
    public static readonly Color Light = new(0.96f, 0.92f, 0.82f);
    private static readonly Color Paper = new(0.91f, 0.86f, 0.74f);
    private static readonly Color Card = new(0.97f, 0.94f, 0.85f);

    public static readonly Color Brass = new(0.80f, 0.64f, 0.36f);

    // Arten von Knöpfen, gezeichnet von PaperButton. Ohne Angabe ist es ein Kästchen zum Ankreuzen.
    public const string Primary = "Stempel";
    public const string Strip = "Streifen";
    public const string Gap = "Luecke";
    public const string Tag = "Anhaenger";
    public const string Tab = "Reiter";
    public const string Ribbon = "Baendchen";
    public const string Bar = "Leiste";

    /// <summary>Ab dieser Größe ist ein Text gedruckt (Serifen), darunter getippt.</summary>
    public const int Heading = 21;

    public static Font Typed { get; } = GD.Load<Font>("res://fonts/IBMPlexMono-Regular.woff2");
    public static Font TypedBold { get; } = GD.Load<Font>("res://fonts/IBMPlexMono-Bold.woff2");
    public static Font Serif { get; } = GD.Load<Font>("res://fonts/DejaVuSerif.ttf");
    public static Font SerifBold { get; } = GD.Load<Font>("res://fonts/DejaVuSerif-Bold.ttf");
    public static Theme Theme { get; private set; } = Build();

    /// <summary>Normal, groß, sehr groß.</summary>
    public static float[] Scales => [1, 1.15f, 1.3f];

    /// <summary>Schriftgröße in der gewählten Stufe. Alle Größen im Code sind die der normalen Stufe.</summary>
    public static int Px(int size) => Mathf.RoundToInt(size * Scales[Settings.TextSize]);

    /// <summary>Nach einer neuen Stufe. Bestehende Ansichten müssen danach neu gebaut werden.</summary>
    public static void Rescale() => Theme = Build();

    private static Theme Build()
    {
        var theme = new Theme { DefaultFont = Typed, DefaultFontSize = Px(16) };
        theme.SetStylebox("panel", "PanelContainer", new StyleBoxEmpty());
        Kind("Button", Typed, 16, 32, 8, 5);
        Kind(Strip, TypedBold, 14, 10, 10, 5);
        Kind(Gap, TypedBold, 14, 9, 9, 4);
        Kind(Primary, SerifBold, 17, 26, 26, 12);
        Kind(Ribbon, TypedBold, 13, 12, 12, 13);
        Kind(Tab, Typed, 14, 15, 12, 8);
        Kind(Tag, TypedBold, 12, 9, 9, 6);
        Kind(Bar, TypedBold, 13, 20, 20, 11);

        theme.SetColor("font_color", "Label", Ink);
        theme.SetConstant("line_spacing", "Label", 3);
        theme.SetConstant("separation", "VBoxContainer", 8);
        theme.SetConstant("separation", "HBoxContainer", 14);
        theme.SetConstant("h_separation", "HFlowContainer", 8);
        theme.SetConstant("v_separation", "HFlowContainer", 9);
        theme.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(0.22f, 0.27f, 0.25f, 0.6f), Thickness = 1 });
        theme.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = new Color(0.22f, 0.27f, 0.25f, 0.6f), Thickness = 1, Vertical = true });
        theme.SetStylebox("scroll", "VScrollBar", Thin(new Color(0, 0, 0, 0.06f)));
        foreach (var state in new[] { "grabber", "grabber_highlight", "grabber_pressed" })
        {
            theme.SetStylebox(state, "VScrollBar", Thin(new Color(0.30f, 0.22f, 0.15f, 0.55f)));
        }

        // Lautstärke: eine Linie mit rotem Schieber
        theme.SetStylebox("slider", "HSlider", new StyleBoxLine { Color = Ink, Thickness = 2 });
        theme.SetStylebox("grabber_area", "HSlider", new StyleBoxEmpty());
        theme.SetStylebox("grabber_area_highlight", "HSlider", new StyleBoxEmpty());
        var knob = Image.CreateEmpty(11, 24, false, Image.Format.Rgba8);
        knob.Fill(Stamp);
        foreach (var state in new[] { "grabber", "grabber_highlight", "grabber_disabled" })
        {
            theme.SetIcon(state, "HSlider", ImageTexture.CreateFromImage(knob));
        }

        // Auswahllisten sind Felder auf einem Vordruck: nur eine Linie darunter.
        var field = new StyleBoxFlat { BgColor = new Color(0, 0, 0, 0.05f), BorderColor = Ink, BorderWidthBottom = 1 };
        field.SetContentMarginAll(7);
        foreach (var state in new[] { "normal", "hover", "pressed" })
        {
            theme.SetStylebox(state, "OptionButton", field);
        }

        var chosen = (StyleBoxFlat)field.Duplicate();
        (chosen.BorderColor, chosen.BorderWidthBottom, chosen.DrawCenter) = (Stamp, 3, false);
        theme.SetStylebox("normal", "LineEdit", field);
        theme.SetStylebox("focus", "LineEdit", chosen);
        theme.SetColor("font_color", "LineEdit", Ink);
        theme.SetColor("font_selected_color", "LineEdit", Light);
        theme.SetColor("selection_color", "LineEdit", Faded);
        theme.SetColor("caret_color", "LineEdit", Stamp);
        theme.SetStylebox("focus", "OptionButton", chosen);
        foreach (var state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color" })
        {
            theme.SetColor(state, "OptionButton", Ink);
        }

        return theme;

        // PaperButton zeichnet selbst, das Thema liefert nur Schrift und Ränder. Godots eigener Text bleibt durchsichtig.
        void Kind(string name, Font font, int size, int left, int right, int height)
        {
            if (name != "Button")
            {
                theme.SetTypeVariation(name, "Button");
            }

            var margins = new StyleBoxEmpty { ContentMarginLeft = left, ContentMarginRight = right, ContentMarginTop = height, ContentMarginBottom = height };
            foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" })
            {
                theme.SetStylebox(state, name, margins);
            }

            foreach (var state in new[] { "font_color", "font_focus_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_disabled_color" })
            {
                theme.SetColor(state, name, Colors.Transparent);
            }

            theme.SetFont("font", name, font);
            // Die Anhänger auf dem Tisch wachsen nur wenig mit, sonst überdecken sie sich.
            theme.SetFontSize("font_size", name, name == Tag ? Math.Min(Px(size), size + 1) : Px(size));
        }
    }

    private static StyleBoxFlat Thin(Color fill)
    {
        var box = new StyleBoxFlat { BgColor = fill };
        (box.ContentMarginLeft, box.ContentMarginRight) = (3, 3);
        return box;
    }

    // ---- Bausteine ----
    public static Label Text(string text, Color? color = null, int size = 0)
    {
        var label = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        if (color is { } c)
        {
            label.AddThemeColorOverride("font_color", c);
        }

        if (size > 0)
        {
            label.AddThemeFontSizeOverride("font_size", Px(size));
        }

        if (size >= Heading)
        {
            label.AddThemeFontOverride("font", SerifBold);
        }

        return label;
    }

    public static Button Button(string text, Action pressed, bool enabled = true, string? kind = null)
    {
        // Was nicht geht, nimmt auch keinen Fokus an, sonst bleibt man mit dem Gamepad daran hängen.
        var button = new PaperButton { Text = text, Disabled = !enabled, FocusMode = enabled ? Control.FocusModeEnum.All : Control.FocusModeEnum.None };
        if (kind is not null)
        {
            button.ThemeTypeVariation = kind;
            if (kind == Primary)
            {
                button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;     // ein Stempel ist so groß wie sein Text
                button.CustomMinimumSize = new Vector2(SerifBold.GetStringSize(text.ToUpperInvariant(), fontSize: Px(17)).X + 52, 0);
            }
        }

        button.Pressed += pressed;
        return button;
    }

    /// <summary>Knopf, der nur so breit ist wie sein Text.</summary>
    public static Button Narrow(Button button)
    {
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        return button;
    }

    /// <summary>Schräg gesetzter Stempelabdruck. Container drehen ihre Kinder gerade, deshalb steckt er in einem eigenen Feld.</summary>
    public static Control StampMark(string text)
    {
        var label = new Label { Text = text.ToUpperInvariant() };
        label.AddThemeFontOverride("font", SerifBold);
        label.AddThemeFontSizeOverride("font_size", Px(15));
        label.AddThemeColorOverride("font_color", Stamp);
        var frame = new StyleBoxFlat { DrawCenter = false, BorderColor = Stamp };
        frame.SetBorderWidthAll(2);
        frame.SetContentMarginAll(5);
        (frame.ContentMarginLeft, frame.ContentMarginRight) = (12, 12);
        label.AddThemeStyleboxOverride("normal", frame);
        label.Size = SerifBold.GetStringSize(label.Text, fontSize: Px(15)) + new Vector2(24, 10);
        (label.RotationDegrees, label.Position, label.Modulate) = (-4, new Vector2(4, 12), new Color(1, 1, 1, 0.85f));
        var field = new Control { CustomMinimumSize = label.Size + new Vector2(26, 16), MouseFilter = Control.MouseFilterEnum.Ignore };
        field.AddChild(label);
        return field;
    }

    /// <summary>Spalte, die bei zu viel Inhalt rollt und dem Fokus folgt.</summary>
    public static VBoxContainer Column(Container parent, float share = 1)
    {
        var scroll = new ScrollContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = share, FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        var margin = new MarginContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride("margin_" + side, 5);
        }

        var column = new VBoxContainer();
        margin.AddChild(column);
        scroll.AddChild(margin);
        parent.AddChild(scroll);
        return column;
    }
}
