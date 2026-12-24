using System;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>Gezeichnete Unterlagen der Ansichten: Vordruck, Karteikarte, Heft und Zettel.</summary>
public enum Sheet
{
    /// <summary>Amtlicher Vordruck mit gedrucktem Rahmen.</summary>
    Form,

    /// <summary>Kariertes Heft, aufgeschlagen.</summary>
    Book,

    /// <summary>Karteikarte mit roter Kopflinie.</summary>
    Card,

    /// <summary>Abgerissener Zettel mit Perforation.</summary>
    Slip,

    /// <summary>Nur Dunkel, der Gegenstand steht frei.</summary>
    Dark,
}

public static class PaperArt
{
    public static readonly Color Cream = new(0.905f, 0.862f, 0.752f);
    private static readonly Color Print = new(0.22f, 0.27f, 0.25f);

    public static void Draw(Control on, Sheet kind, Vector2 size)
    {
        switch (kind)
        {
            case Sheet.Book:
                Book(on, size);
                break;
            case Sheet.Card:
                Piece(on, new Rect2(new(9, -7), size), new Color(0.80f, 0.74f, 0.61f), 13);
                Piece(on, new Rect2(new(4, -3), size), new Color(0.87f, 0.82f, 0.70f), 17);
                Piece(on, new Rect2(Vector2.Zero, size), new Color(0.93f, 0.89f, 0.78f), 3);
                on.DrawLine(new(10, 72), new(size.X - 10, 72), new Color(Style.Stamp, 0.75f), 1.5f);
                on.DrawLine(new(10, 75), new(size.X - 10, 75), new Color(Style.Stamp, 0.45f), 1);
                on.DrawCircle(new(size.X / 2, size.Y - 20), 9, new Color(0.10f, 0.07f, 0.05f));
                break;
            case Sheet.Form:
                Piece(on, new Rect2(new(7, 6), size), new Color(0.80f, 0.75f, 0.63f), 11);
                Piece(on, new Rect2(Vector2.Zero, size), Cream, 5);
                on.DrawRect(new Rect2(18, 18, size.X - 36, size.Y - 36), Print, false, 2);
                on.DrawRect(new Rect2(23, 23, size.X - 46, size.Y - 46), Print, false, 1);
                Ring(on, new(size.X - 120, size.Y - 90), 46);
                break;
            case Sheet.Slip:
                Slip(on, size);
                break;
        }
    }

    /// <summary>Blatt mit leicht unruhigem Rand, Faser und Schatten.</summary>
    public static void Piece(Control on, Rect2 area, Color color, int seed, float rough = 1.3f)
    {
        if (area.Size.X < 12 || area.Size.Y < 12)
        {
            return;     // noch nicht ausgelegt
        }

        on.TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled;
        var random = new RandomNumberGenerator { Seed = (ulong)seed };
        var edge = new System.Collections.Generic.List<Vector2>();
        Side(area.Position, new(area.End.X, area.Position.Y));
        Side(new(area.End.X, area.Position.Y), area.End);
        Side(area.End, new(area.Position.X, area.End.Y));
        Side(new(area.Position.X, area.End.Y), area.Position);
        Vector2[] shape = [.. edge];
        for (var i = 5; i > 0; i--)
        {
            on.DrawColoredPolygon([.. shape.Select(p => (p - area.GetCenter()) * (1 + i * 0.0035f) + area.GetCenter() + new Vector2(3, 5 + i))], new Color(0, 0, 0, 0.10f));
        }

        Vector2[] grain = [.. shape.Select(p => p / 380)];
        on.DrawColoredPolygon(shape, color, grain, Grain);
        var dirt = new Color(0.36f, 0.24f, 0.12f, 0.05f);
        for (var i = 0; i < 4; i++)
        {
            on.DrawPolyline([.. shape, shape[0]], dirt, 4 + i * 7);
        }

        void Side(Vector2 a, Vector2 b)
        {
            var steps = Math.Max(2, (int)(a.DistanceTo(b) / 46));
            for (var i = 0; i < steps; i++)
            {
                edge.Add(a.Lerp(b, i / (float)steps) + new Vector2(random.RandfRange(-rough, rough), random.RandfRange(-rough, rough)));
            }
        }
    }

    /// <summary>Abdruck einer Kaffeetasse.</summary>
    private static void Ring(Control on, Vector2 at, float radius)
    {
        var brown = new Color(0.42f, 0.25f, 0.11f, 0.13f);
        on.DrawArc(at, radius, 0.4f, 5.6f, 60, brown, 5, true);
        on.DrawArc(at + new Vector2(1, 1), radius + 2, 1.2f, 4.4f, 50, brown, 2, true);
        on.DrawCircle(at + new Vector2(radius + 14, 8), 3, brown);
    }

    private static void Book(Control on, Vector2 size)
    {
        var middle = size.X / 2;
        Piece(on, new Rect2(-14, -10, size.X + 28, size.Y + 22), new Color(0.27f, 0.07f, 0.06f), 21, 0.5f);
        for (var i = 3; i > 0; i--)
        {
            on.DrawRect(new Rect2(-i * 3, i * 2, size.X + i * 6, size.Y), i % 2 == 0 ? new Color(0.72f, 0.67f, 0.55f) : new Color(0.85f, 0.80f, 0.68f));
        }

        on.DrawTextureRect(Grain, new Rect2(Vector2.Zero, size), true, new Color(0.955f, 0.925f, 0.835f));
        var grid = new Color(0.30f, 0.45f, 0.60f, 0.15f);
        for (var x = 18f; x < size.X; x += 18)
        {
            on.DrawLine(new(x, 0), new(x, size.Y), grid, 1);
        }

        for (var y = 18f; y < size.Y; y += 18)
        {
            on.DrawLine(new(0, y), new(size.X, y), grid, 1);
        }

        // Falz: zur Mitte wird es dunkler, die rechte Seite fängt gleich daneben Licht.
        for (var i = 0; i < 40; i++)
        {
            var dark = new Color(0.20f, 0.12f, 0.06f, 0.30f * MathF.Pow(1 - i / 40f, 2.2f));
            on.DrawRect(new Rect2(middle - i - 1, 0, 1, size.Y), dark);
            on.DrawRect(new Rect2(middle + i, 0, 1, size.Y), dark);
        }

        for (var i = 0; i < 4; i++)
        {
            on.DrawLine(new(middle, size.Y * (0.14f + i * 0.24f)), new(middle, size.Y * (0.20f + i * 0.24f)), new Color(0.93f, 0.90f, 0.82f), 1.6f);
        }

        Ring(on, new(size.X - 90, size.Y - 60), 40);
    }

    private static void Slip(Control on, Vector2 size)
    {
        Piece(on, new Rect2(Vector2.Zero, size), Cream, 8);
        for (var x = 8f; x < size.X; x += 13)
        {
            on.DrawCircle(new(x, 0), 3.4f, new Color(0.12f, 0.08f, 0.05f));
        }

        on.DrawDashedLine(new(14, size.Y - 13), new(size.X - 14, size.Y - 13), new Color(Print, 0.5f), 1, 5);
    }

    private static Texture2D Grain => GD.Load<Texture2D>("res://textures/papier.png");
}

/// <summary>Kleines Stück Papier mit Inhalt: Uhrzettel, Meldung, Notiz an der Lupe.</summary>
public partial class PaperNote : PanelContainer
{
    private int _seed;
    private Color _color;

    public static PaperNote Create(int seed, Color? color = null, int side = 16, int height = 10)
    {
        var note = new PaperNote { _seed = seed, _color = color ?? PaperArt.Cream, MouseFilter = MouseFilterEnum.Ignore };
        note.AddThemeStyleboxOverride("panel", new StyleBoxEmpty { ContentMarginLeft = side, ContentMarginRight = side, ContentMarginTop = height, ContentMarginBottom = height });
        return note;
    }

    public override void _Draw() => PaperArt.Piece(this, new Rect2(Vector2.Zero, Size), _color, _seed, 2);
}
