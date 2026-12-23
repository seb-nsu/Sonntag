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
    private static readonly Color Walnut = new(0.17f, 0.11f, 0.08f, 0.94f);
    private static readonly Color Edge = new(0.70f, 0.60f, 0.45f);

    // Arten von Knöpfen neben dem gewöhnlichen
    public const string Primary = "Hauptknopf";
    public const string Gap = "Luecke";
    public const string Tag = "Anhaenger";
    public const string Bar = "Leiste";

    /// <summary>Ab dieser Größe ist ein Text eine Überschrift und bekommt die Serifenschrift.</summary>
    public const int Heading = 21;

    public static Font Serif { get; } = GD.Load<Font>("res://fonts/DejaVuSerif.ttf");
    public static Font SerifBold { get; } = GD.Load<Font>("res://fonts/DejaVuSerif-Bold.ttf");
    public static Theme Theme { get; } = Build();

    private static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 18 };
        var page = Box(Paper, new Color(0.45f, 0.33f, 0.22f), 26);
        page.SetBorderWidthAll(1);
        (page.ShadowColor, page.ShadowSize, page.ShadowOffset) = (new Color(0, 0, 0, 0.45f), 22, new Vector2(0, 8));
        theme.SetStylebox("panel", "PanelContainer", page);

        foreach (var type in new[] { "Button", "OptionButton" })
        {
            Buttons(theme, type, Ink, Box(Card, Edge, 9), Box(Colors.White, Stamp, 9), Box(new Color(0.95f, 0.83f, 0.66f), Stamp, 9));
            theme.SetStylebox("disabled", type, Box(new Color(0.87f, 0.82f, 0.71f), new Color(0.80f, 0.74f, 0.62f), 9));
            theme.SetColor("font_disabled_color", type, new Color(0.55f, 0.49f, 0.41f));
        }

        Variation(Primary);
        Buttons(theme, Primary, Light, Box(Stamp, Stamp.Darkened(0.35f), 11), Box(Stamp.Lightened(0.12f), Stamp.Darkened(0.35f), 11), Box(Stamp.Darkened(0.2f), Stamp.Darkened(0.4f), 11));
        theme.SetStylebox("focus", Primary, Focus(Ink));
        theme.SetFont("font", Primary, SerifBold);

        Variation(Gap);
        Buttons(theme, Gap, Stamp, Line(new Color(1, 1, 1, 0.30f), Colors.Transparent), Line(new Color(1, 1, 1, 0.75f), Stamp), Line(new Color(1, 1, 1, 0.75f), Stamp));
        theme.SetStylebox("disabled", Gap, Line(Colors.Transparent, Colors.Transparent));
        theme.SetColor("font_disabled_color", Gap, Ink);
        theme.SetFont("font", Gap, SerifBold);
        theme.SetFontSize("font_size", Gap, 16);

        Variation(Tag);
        var kraft = new Color(0.90f, 0.80f, 0.61f);
        Buttons(theme, Tag, Ink, Hanging(kraft, new Color(0.55f, 0.42f, 0.27f)), Hanging(kraft.Lightened(0.35f), Stamp), Hanging(kraft, Stamp));
        theme.SetStylebox("focus", Tag, Focus(Stamp, 2));
        theme.SetFont("font", Tag, Serif);
        theme.SetFontSize("font_size", Tag, 12);

        Variation(Bar);
        Buttons(theme, Bar, Light, Plate(Colors.Transparent), Plate(new Color(1, 0.9f, 0.7f, 0.14f)), Plate(new Color(1, 0.9f, 0.7f, 0.24f)));
        theme.SetStylebox("focus", Bar, Focus(Brass, 2));
        theme.SetFontSize("font_size", Bar, 14);

        theme.SetColor("font_color", "Label", Ink);
        theme.SetConstant("line_spacing", "Label", 4);
        theme.SetConstant("separation", "VBoxContainer", 9);
        theme.SetConstant("separation", "HBoxContainer", 14);
        theme.SetConstant("h_separation", "HFlowContainer", 7);
        theme.SetConstant("v_separation", "HFlowContainer", 7);
        theme.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(0.45f, 0.33f, 0.22f, 0.55f), Thickness = 1 });
        theme.SetStylebox("scroll", "VScrollBar", Thin(new Color(0, 0, 0, 0.07f)));
        theme.SetStylebox("grabber", "VScrollBar", Thin(Edge));
        theme.SetStylebox("grabber_highlight", "VScrollBar", Thin(Faded));
        theme.SetStylebox("grabber_pressed", "VScrollBar", Thin(Stamp));
        return theme;

        void Variation(string name) => theme.SetTypeVariation(name, "Button");
    }

    private static void Buttons(Theme theme, string type, Color text, StyleBox normal, StyleBox hover, StyleBox pressed)
    {
        theme.SetStylebox("normal", type, normal);
        theme.SetStylebox("hover", type, hover);
        theme.SetStylebox("pressed", type, pressed);
        theme.SetStylebox("hover_pressed", type, pressed);
        theme.SetStylebox("focus", type, Focus(Stamp));
        foreach (var state in new[] { "font_color", "font_focus_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            theme.SetColor(state, type, text);
        }
    }

    private static StyleBoxFlat Focus(Color color, int width = 3)
    {
        var focus = Box(Colors.Transparent, color, 8);
        focus.DrawCenter = false;
        focus.SetBorderWidthAll(width);
        return focus;
    }

    /// <summary>Lücke im Satz: nur unterstrichen.</summary>
    private static StyleBoxFlat Line(Color fill, Color line)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = line, BorderWidthBottom = 2 };
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (7, 7, 2, 2);
        return box;
    }

    /// <summary>Anhänger aus Packpapier mit leichtem Schatten.</summary>
    private static StyleBoxFlat Hanging(Color fill, Color border)
    {
        var box = Box(fill, border, 4);
        box.SetBorderWidthAll(1);
        (box.ContentMarginLeft, box.ContentMarginRight) = (7, 7);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, 0.35f), 3, new Vector2(0, 2));
        return box;
    }

    private static StyleBoxFlat Plate(Color fill)
    {
        var box = new StyleBoxFlat { BgColor = fill };
        box.SetCornerRadiusAll(5);
        (box.ContentMarginLeft, box.ContentMarginRight, box.ContentMarginTop, box.ContentMarginBottom) = (10, 10, 34, 5);
        return box;
    }

    private static StyleBoxFlat Thin(Color fill)
    {
        var box = new StyleBoxFlat { BgColor = fill };
        box.SetCornerRadiusAll(4);
        (box.ContentMarginLeft, box.ContentMarginRight) = (4, 4);
        return box;
    }

    /// <summary>Dunkle Fläche für Kopfzeile und Knopfleiste.</summary>
    public static StyleBoxFlat Dark(int margin)
    {
        var box = Box(Walnut, new Color(0.45f, 0.33f, 0.20f), margin);
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        (box.ShadowColor, box.ShadowSize) = (new Color(0, 0, 0, 0.35f), 8);
        return box;
    }

    public static StyleBoxFlat Box(Color fill, Color border, int margin)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.SetContentMarginAll(margin);
        return box;
    }

    /// <summary>Karteikarte mit farbigem Rand links.</summary>
    public static StyleBoxFlat IndexCard(Color edge)
    {
        var box = Box(Card, edge, 11);
        (box.BorderWidthLeft, box.ContentMarginLeft) = (5, 16);
        (box.BorderWidthTop, box.BorderWidthRight, box.BorderWidthBottom) = (0, 0, 0);
        (box.ShadowColor, box.ShadowSize, box.ShadowOffset) = (new Color(0, 0, 0, 0.16f), 3, new Vector2(0, 1));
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
            label.AddThemeFontSizeOverride("font_size", size);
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
        var button = new Button { Text = text, Disabled = !enabled, FocusMode = enabled ? Control.FocusModeEnum.All : Control.FocusModeEnum.None };
        if (kind is not null)
        {
            button.ThemeTypeVariation = kind;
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
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeColorOverride("font_color", Stamp);
        var frame = Box(Colors.Transparent, Stamp, 5);
        frame.SetBorderWidthAll(2);
        (frame.ContentMarginLeft, frame.ContentMarginRight) = (12, 12);
        label.AddThemeStyleboxOverride("normal", frame);
        label.Size = SerifBold.GetStringSize(label.Text, fontSize: 15) + new Vector2(24, 10);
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
