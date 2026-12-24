using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Text;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Gezeichneter Stadtplan mit Fußwegen in Minuten. Zeigt nie, wo gerade jemand ist.</summary>
public partial class TownMap(TownState town, Wording words) : Control
{
    // Lage auf dem Papier, Anteil von Breite und Höhe. Entfernungen stehen an den Wegen.
    private static readonly Dictionary<string, Vector2> Spots = new()
    {
        ["wohnviertel"] = new(0.14f, 0.34f), ["stadtpark"] = new(0.34f, 0.12f), ["parktor"] = new(0.62f, 0.12f), ["hauptstrasse"] = new(0.50f, 0.42f),
        ["baeckerei"] = new(0.24f, 0.70f), ["werkstatt"] = new(0.40f, 0.87f), ["bahnhof"] = new(0.82f, 0.58f), ["festplatz"] = new(0.78f, 0.76f),
        ["rathaus"] = new(0.72f, 0.27f), ["probenraum"] = new(0.91f, 0.12f), ["cafe"] = new(0.90f, 0.39f),
        ["marktplatz"] = new(0.62f, 0.70f), ["uferheim"] = new(0.92f, 0.90f),
    };

    public override void _Ready() => ClipContents = true;

    public override void _Draw()
    {
        var font = Style.TypedBold;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.90f, 0.87f, 0.73f));
        DrawTextureRect(Surfaces.Texture(Surface.Paper), new Rect2(Vector2.Zero, Size), true, new Color(0.60f, 0.52f, 0.30f, 0.14f));

        // Der Fluss läuft hinter dem Festplatz vorbei, dort steht die Brücke. Grün ist nur der Park.
        var river = new[] { new Vector2(0.97f, -0.02f), new(0.985f, 0.30f), new(0.96f, 0.60f), new(0.93f, 0.74f), new(0.79f, 1.02f) }.Select(p => p * Size).ToArray();
        DrawPolyline(river, new Color(0.60f, 0.73f, 0.76f), 22, true);
        DrawPolyline(river, new Color(0.69f, 0.80f, 0.81f), 14, true);
        DrawColoredPolygon([.. new[] { new Vector2(0.22f, 0.02f), new(0.45f, 0.03f), new(0.48f, 0.17f), new(0.37f, 0.25f), new(0.23f, 0.20f) }.Select(p => p * Size)], new Color(0.70f, 0.78f, 0.57f));

        // Wege als doppelte Linie, wie auf alten Stadtplänen
        foreach (var (width, color) in new[] { (8f, Style.Ink), (5f, new Color(0.96f, 0.92f, 0.80f)) })
        {
            foreach (var path in town.Paths)
            {
                DrawLine(At(path.A), At(path.B), color, width, true);
            }
        }

        foreach (var path in town.Paths)
        {
            Write(font, At(path.A).Lerp(At(path.B), path.Minutes > 11 ? 0.32f : 0.5f), $"{path.Minutes}′", 13, Style.Stamp);
        }

        foreach (var place in town.Places)
        {
            DrawCircle(At(place.Key), 7, Style.Ink);
            DrawCircle(At(place.Key), 4, new Color(0.96f, 0.92f, 0.80f));
            Write(Style.SerifBold, At(place.Key) + new Vector2(0, 19), words.Text("ort." + place.Key), 14, Style.Ink);
        }

        DrawRect(new Rect2(Vector2.One, Size - Vector2.One * 2), Style.Ink, false, 2);
        DrawRect(new Rect2(5, 5, Size.X - 10, Size.Y - 10), Style.Ink, false, 1);
    }

    /// <summary>Lage auf dem Plan, je Achse von 0 bis 1.</summary>
    public static Vector2 Where(string? place) => Spots.GetValueOrDefault(place ?? "", new Vector2(0.5f, 0.5f));

    private Vector2 At(string place) => Spots.GetValueOrDefault(place, new Vector2(0.5f, 0.5f)) * Size;

    /// <summary>Beschriftung mit papierfarbenem Hof, damit die Wege sie nicht durchstreichen.</summary>
    private void Write(Font font, Vector2 center, string text, int size, Color color)
    {
        size = Style.Px(size);
        var box = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        var x = Mathf.Clamp(center.X - box.X / 2, 10, Size.X - box.X - 10);
        var at = new Vector2(x, center.Y + box.Y / 2 - font.GetDescent(size) + 1).Round();
        DrawStringOutline(font, at, text, HorizontalAlignment.Left, -1, size, 7, new Color(0.90f, 0.87f, 0.73f));
        DrawString(font, at, text, HorizontalAlignment.Left, -1, size, color);
    }
}
