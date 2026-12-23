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
        ["baeckerei"] = new(0.24f, 0.70f), ["werkstatt"] = new(0.40f, 0.92f), ["bahnhof"] = new(0.82f, 0.58f), ["festplatz"] = new(0.88f, 0.90f),
        ["rathaus"] = new(0.72f, 0.27f), ["probenraum"] = new(0.91f, 0.12f), ["cafe"] = new(0.90f, 0.39f),
        ["marktplatz"] = new(0.62f, 0.80f),
    };

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.90f, 0.87f, 0.73f));
        DrawTextureRect(Surfaces.Texture(Surface.Paper), new Rect2(Vector2.Zero, Size), true, new Color(0.60f, 0.52f, 0.30f, 0.14f));

        // Der Fluss läuft unter dem Festplatz durch, dort steht die Brücke. Grün ist nur der Park.
        var river = new[] { new Vector2(0.97f, -0.02f), new(0.985f, 0.30f), new(0.96f, 0.62f), new(0.975f, 0.80f), new(0.80f, 1.02f) }.Select(p => p * Size).ToArray();
        DrawPolyline(river, new Color(0.60f, 0.73f, 0.76f), 22, true);
        DrawPolyline(river, new Color(0.69f, 0.80f, 0.81f), 14, true);
        DrawColoredPolygon([.. new[] { new Vector2(0.22f, 0.02f), new(0.45f, 0.03f), new(0.48f, 0.17f), new(0.37f, 0.25f), new(0.23f, 0.20f) }.Select(p => p * Size)], new Color(0.70f, 0.78f, 0.57f));

        foreach (var (width, color) in new[] { (11f, new Color(0.62f, 0.52f, 0.38f)), (7f, new Color(0.98f, 0.95f, 0.86f)) })
        {
            foreach (var path in town.Paths)
            {
                DrawLine(At(path.A), At(path.B), color, width, true);
            }
        }

        foreach (var path in town.Paths)
        {
            Write(font, At(path.A).Lerp(At(path.B), path.Minutes > 11 ? 0.32f : 0.5f), $"{path.Minutes}′", 13, Style.Stamp, new Color(0.98f, 0.95f, 0.86f), Colors.Transparent);
        }

        foreach (var place in town.Places)
        {
            Write(Style.Serif, At(place.Key), words.Text("ort." + place.Key), 14, Style.Light, new Color(0.24f, 0.33f, 0.30f), Style.Brass);
        }

        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.45f, 0.33f, 0.22f), false, 2);
    }

    private Vector2 At(string place) => Spots.GetValueOrDefault(place, new Vector2(0.5f, 0.5f)) * Size;

    private void Write(Font font, Vector2 center, string text, int size, Color color, Color fill, Color border)
    {
        var box = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        var plate = new Rect2(center - box / 2 - new Vector2(7, 2), box + new Vector2(14, 5));
        DrawRect(plate, fill);
        DrawRect(plate, border, false, 1);
        DrawString(font, center + new Vector2(-box.X / 2, box.Y / 2 - font.GetDescent(size) + 1), text, HorizontalAlignment.Left, -1, size, color);
    }
}
