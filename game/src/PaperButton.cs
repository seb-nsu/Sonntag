using System;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>
/// Knopf, der aussieht wie ein Ding vom Schreibtisch: Wortstreifen, Kästchen auf einem Vordruck, Reiter, Stempel, Lesezeichen.
/// Er zeichnet Form und Text selbst. Kleine Unregelmäßigkeiten hängen am Text und bleiben deshalb immer gleich.
/// </summary>
public partial class PaperButton : Button
{
    /// <summary>Punkt über dem Knopf, an dem der Faden des Anhängers endet.</summary>
    public Vector2? Thread
    {
        get => _thread;
        set
        {
            if (_thread is { } old && value is { } now && old.DistanceSquaredTo(now) < 0.3f)
            {
                return;
            }

            _thread = value;
            QueueRedraw();
        }
    }

    private Vector2? _thread;

    /// <summary>Haken am Anhänger: Hier gibt es nichts Neues mehr zu sehen.</summary>
    public bool Ticked
    {
        get => _ticked;
        set
        {
            if (_ticked != value)
            {
                _ticked = value;
                QueueRedraw();
            }
        }
    }

    private bool _ticked;

    private bool _hover;

    public override void _Ready()
    {
        MouseEntered += () => Hover(true);
        MouseExited += () => Hover(false);
        FocusEntered += QueueRedraw;
        FocusExited += QueueRedraw;
        Toggled += _ => QueueRedraw();

        void Hover(bool on)
        {
            _hover = on;
            QueueRedraw();
        }
    }

    private float Odd(int salt) => (Mathf.PosMod(Text.Aggregate(17 + salt * 131, (h, c) => unchecked(h * 31 + c)), 1000) / 500f) - 1;

    public override void _Draw()
    {
        if (Size.X < 12 || Size.Y < 12)
        {
            return;     // noch nicht ausgelegt
        }

        var ink = Disabled ? new Color(Style.Ink, 0.38f) : Style.Ink;
        var area = new Rect2(Vector2.Zero, Size);
        switch (ThemeTypeVariation.ToString())
        {
            case Style.Strip:
                Tilt(0.9f);
                Paper(area.Grow(-1), _hover || ButtonPressed ? new Color(1, 0.97f, 0.80f) : new Color(0.96f, 0.93f, 0.84f), 1.6f);
                Write(ink);
                break;
            case Style.Gap when Text.StartsWith('_'):
                DrawRect(new Rect2(2, 2, Size.X - 4, Size.Y - 6), ButtonPressed ? new Color(Style.Stamp, 0.16f) : new Color(0, 0, 0, _hover ? 0.10f : 0.045f));
                for (var x = 3f; x < Size.X - 4; x += 5)
                {
                    DrawRect(new Rect2(x, Size.Y - 5, 2, 2), ButtonPressed ? Style.Stamp : Style.Ink);
                }

                break;
            case Style.Gap:
                Tilt(0.8f);
                Paper(area.Grow(-1), Disabled ? new Color(0.96f, 0.93f, 0.84f) : new Color(1, 0.96f, 0.76f), 1.6f);
                Write(Style.Ink);
                break;
            case Style.Primary:
                Tilt(1.6f, -1.2f);
                var red = Disabled ? new Color(Style.Stamp, 0.30f) : _hover ? Style.Stamp.Darkened(0.25f) : Style.Stamp;
                DrawRect(area.Grow(-3), red, false, 3);
                DrawRect(area.Grow(-8), red, false, 1);
                Write(red, Text.ToUpperInvariant());
                Worn(area);
                break;
            case Style.Ribbon:
                var cloth = _hover ? Style.Stamp.Lightened(0.10f) : Style.Stamp;
                Vector2[] band = [new(0, 0), new(Size.X, 0), new(Size.X, Size.Y), new(Size.X / 2, Size.Y - 9), new(0, Size.Y)];
                DrawColoredPolygon([.. band.Select(p => p + new Vector2(2, 3))], new Color(0, 0, 0, 0.3f));
                DrawColoredPolygon(band, cloth);
                DrawDashedLine(new(4, 0), new(4, Size.Y - 5), new Color(1, 1, 1, 0.25f), 1, 4);
                DrawDashedLine(new(Size.X - 4, 0), new(Size.X - 4, Size.Y - 5), new Color(1, 1, 1, 0.25f), 1, 4);
                Write(Style.Light, shift: -4);
                break;
            case Style.Tab:
                var board = ButtonPressed ? new Color(0.93f, 0.89f, 0.78f) : _hover ? new Color(0.84f, 0.76f, 0.60f) : new Color(0.76f, 0.67f, 0.50f);
                var right = ButtonPressed ? Size.X + 6 : Size.X;
                DrawColoredPolygon([new(9, 0), new(right, 0), new(right, Size.Y - 1), new(9, Size.Y - 1), new(0, Size.Y - 9), new(0, 9)], board);
                DrawPolyline([new(right, 1), new(9, 1), new(1, 9), new(1, Size.Y - 9), new(9, Size.Y - 2), new(right, Size.Y - 2)], new Color(0.30f, 0.21f, 0.13f, 0.7f), 1, true);
                Write(ink, left: 14);
                break;
            case Style.Bar:
                var up = _hover || HasFocus() ? 0 : 6;
                var top = _hover || HasFocus() ? new Color(0.95f, 0.90f, 0.77f) : new Color(0.83f, 0.75f, 0.59f);
                DrawColoredPolygon([new(3, Size.Y), new(8, up + 3), new(12, up), new(Size.X - 12, up), new(Size.X - 8, up + 3), new(Size.X - 3, Size.Y)], top);
                DrawPolyline([new(3, Size.Y), new(8, up + 3), new(12, up), new(Size.X - 12, up), new(Size.X - 8, up + 3), new(Size.X - 3, Size.Y)], new Color(0.22f, 0.15f, 0.09f), 1.5f, true);
                Write(Style.Ink, shift: up / 2f + 1);
                break;
            case Style.Tag:
                Tag(area);
                break;
            default:
                Box(ink);
                Write(ink, left: 32);
                break;
        }

        DrawSetTransform(Vector2.Zero);
        if (HasFocus() && ThemeTypeVariation != Style.Bar)
        {
            Pencil();
        }
    }

    private void Tilt(float most, float always = 0) =>
        DrawSetTransformMatrix(Transform2D.Identity.Translated(-Size / 2).Rotated(Mathf.DegToRad(always + Odd(1) * most)).Translated(Size / 2));

    /// <summary>Von Hand geschnittenes Stück Papier mit Schatten.</summary>
    private void Paper(Rect2 area, Color color, float rough)
    {
        Vector2 P(float x, float y, int salt) => new(x + Odd(salt) * rough, y + Odd(salt + 40) * rough);
        Vector2[] shape = [P(area.Position.X, area.Position.Y, 2), P(area.GetCenter().X, area.Position.Y, 3), P(area.End.X, area.Position.Y, 4), P(area.End.X, area.End.Y, 5), P(area.GetCenter().X, area.End.Y, 6), P(area.Position.X, area.End.Y, 7)];
        DrawColoredPolygon([.. shape.Select(p => p + new Vector2(1.5f, 2.5f))], new Color(0, 0, 0, 0.28f));
        DrawColoredPolygon(shape, Disabled ? color.Darkened(0.08f) : color);
    }

    /// <summary>Kästchen zum Ankreuzen, das Kreuz ist mit Rotstift gemacht.</summary>
    private void Box(Color ink)
    {
        var box = new Rect2(7, Size.Y / 2 - 7, 14, 14);
        DrawRect(box, ink, false, 1.4f);
        if (_hover && !Disabled)
        {
            DrawDashedLine(new(32, Size.Y - 5), new(Size.X - 8, Size.Y - 5), ink, 1, 3);
        }

        if (ButtonPressed && ToggleMode)
        {
            DrawPolyline([box.Position + new Vector2(-3, -2), box.GetCenter() + new Vector2(1, 0), box.End + new Vector2(4, 3)], Style.Stamp, 3, true);
            DrawPolyline([box.Position + new Vector2(17, -4), box.GetCenter() + new Vector2(0, 1), box.Position + new Vector2(-2, 17)], Style.Stamp, 2.4f, true);
        }
    }

    private void Tag(Rect2 area)
    {
        var body = _hover || HasFocus() ? new Color(0.97f, 0.90f, 0.72f) : new Color(0.86f, 0.76f, 0.56f);
        if (Thread is { } to)
        {
            var from = new Vector2(Size.X / 2, 6);
            DrawPolyline([from, from.Lerp(to, 0.5f) + new Vector2(3 + Odd(9) * 3, 0), to], new Color(0.88f, 0.82f, 0.68f, 0.85f), 1.2f, true);
        }

        Tilt(2.2f);
        Vector2[] shape = [new(9, 0), new(area.End.X - 9, 0), new(area.End.X, 8), area.End, new(0, area.End.Y), new(0, 8)];
        DrawColoredPolygon([.. shape.Select(p => p + new Vector2(1.5f, 3))], new Color(0, 0, 0, 0.35f));
        DrawColoredPolygon(shape, body);
        DrawPolyline([.. shape, shape[0]], new Color(0.34f, 0.23f, 0.13f, 0.6f), 1, true);
        DrawCircle(new(Size.X / 2, 6), 3.4f, Style.Stamp.Darkened(0.1f));
        DrawCircle(new(Size.X / 2, 6), 1.6f, new Color(0.12f, 0.10f, 0.08f));
        Write(Style.Ink, shift: 4);
        if (Ticked)
        {
            // Rotstift über der unteren Ecke, damit er auch auf schmalen Schildern den Text nicht trifft
            var at = area.End + new Vector2(-6, -9);
            DrawPolyline([at + new Vector2(-7, -1), at + new Vector2(-2, 6), at + new Vector2(9, -11)], Style.Stamp, 3, true);
        }
    }

    /// <summary>Text, je Zeile mittig oder ab links.</summary>
    private void Write(Color color, string? text = null, float left = -1, float shift = 0)
    {
        var (font, size) = (GetThemeFont("font"), GetThemeFontSize("font_size"));
        if (AutowrapMode != TextServer.AutowrapMode.Off)
        {
            DrawMultilineString(font, new Vector2(left, 5 + font.GetAscent(size)), Text, width: Size.X - left - 6, fontSize: size, modulate: color);
            return;
        }

        var lines = (text ?? Text).Split('\n');
        var height = font.GetHeight(size) * 0.98f;
        var y = Size.Y / 2 - height * lines.Length / 2 + font.GetAscent(size) + shift;
        foreach (var line in lines)
        {
            var width = font.GetStringSize(line, fontSize: size).X;
            var x = left >= 0 ? left : (Size.X - width) / 2;
            DrawString(font, new Vector2(x, y).Round(), line, fontSize: size, modulate: color);
            y += height;
        }
    }

    /// <summary>Stellen, an denen der Stempel keine Farbe abgegeben hat.</summary>
    private void Worn(Rect2 area)
    {
        for (var i = 0; i < 26; i++)
        {
            var at = new Vector2((Odd(i + 60) + 1) / 2 * area.Size.X, (Odd(i * 7 + 90) + 1) / 2 * area.Size.Y);
            DrawCircle(at, 0.7f + (Odd(i + 200) + 1) * 0.7f, new Color(0.90f, 0.86f, 0.74f, 0.75f));
        }
    }

    /// <summary>Der Fokus ist ein Kringel mit dem Rotstift.</summary>
    private void Pencil()
    {
        var points = Enumerable.Range(0, 41).Select(i =>
        {
            var t = Mathf.Tau * (i / 38f) - 2.4f;
            var grow = 1 + 0.05f * MathF.Sin(t * 2 + Odd(12) * 3) + i * 0.0016f;
            var (c, s) = (MathF.Cos(t), MathF.Sin(t));
            static float Square(float v) => MathF.CopySign(MathF.Pow(MathF.Abs(v), 0.55f), v);
            return Size / 2 + new Vector2(Square(c) * (Size.X / 2 + 3), Square(s) * (Size.Y / 2 + 2)) * grow;
        }).ToArray();
        DrawPolyline(points, new Color(Style.Stamp, 0.9f), 2.2f, true);
    }
}
