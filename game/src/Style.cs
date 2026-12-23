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

    public static Theme Theme { get; } = Build();

    private static Theme Build()
    {
        var theme = new Theme { DefaultFontSize = 19 };
        theme.SetStylebox("panel", "PanelContainer", Box(Paper, new Color(0.36f, 0.25f, 0.16f), 22));
        theme.SetStylebox("normal", "Button", Box(Card, new Color(0.68f, 0.58f, 0.43f), 8));
        theme.SetStylebox("hover", "Button", Box(Colors.White, Stamp, 8));
        theme.SetStylebox("pressed", "Button", Box(new Color(0.94f, 0.79f, 0.60f), Stamp, 8));
        theme.SetStylebox("hover_pressed", "Button", Box(new Color(0.97f, 0.84f, 0.67f), Stamp, 8));
        theme.SetStylebox("disabled", "Button", Box(new Color(0.83f, 0.78f, 0.67f), new Color(0.74f, 0.68f, 0.57f), 8));
        var focus = Box(Colors.Transparent, Stamp, 8);
        focus.DrawCenter = false;
        focus.SetBorderWidthAll(3);
        theme.SetStylebox("focus", "Button", focus);
        foreach (var state in new[] { "font_color", "font_focus_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color" })
        {
            theme.SetColor(state, "Button", Ink);
        }

        theme.SetColor("font_disabled_color", "Button", new Color(0.50f, 0.45f, 0.38f));
        theme.SetColor("font_color", "Label", Ink);
        theme.SetConstant("separation", "VBoxContainer", 8);
        theme.SetConstant("separation", "HBoxContainer", 10);
        return theme;
    }

    public static StyleBoxFlat Box(Color fill, Color border, int margin)
    {
        var box = new StyleBoxFlat { BgColor = fill, BorderColor = border };
        box.SetBorderWidthAll(2);
        box.SetCornerRadiusAll(3);
        box.SetContentMarginAll(margin);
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

        return label;
    }

    public static Button Button(string text, Action pressed, bool enabled = true)
    {
        // Was nicht geht, nimmt auch keinen Fokus an, sonst bleibt man mit dem Gamepad daran hängen.
        var button = new Button { Text = text, Disabled = !enabled, FocusMode = enabled ? Control.FocusModeEnum.All : Control.FocusModeEnum.None };
        button.Pressed += pressed;
        return button;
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
