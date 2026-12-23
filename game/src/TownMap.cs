using System.Collections.Generic;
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
        foreach (var path in town.Paths)
        {
            var (a, b) = (At(path.A), At(path.B));
            DrawLine(a, b, Style.Faded, 3);
            Write(font, a.Lerp(b, path.Minutes > 11 ? 0.32f : 0.5f), $"{path.Minutes}′", 15, Style.Stamp);
        }

        foreach (var place in town.Places)
        {
            Write(font, At(place.Key), words.Text("ort." + place.Key), 17, Style.Ink);
        }
    }

    private Vector2 At(string place) => Spots.GetValueOrDefault(place, new Vector2(0.5f, 0.5f)) * Size;

    private void Write(Font font, Vector2 center, string text, int size, Color color)
    {
        var box = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        DrawRect(new Rect2(center - box / 2 - new Vector2(6, 2), box + new Vector2(12, 4)), new Color(0.97f, 0.94f, 0.85f));
        DrawString(font, center + new Vector2(-box.X / 2, box.Y / 2 - font.GetDescent(size)), text, HorizontalAlignment.Left, -1, size, color);
    }
}
