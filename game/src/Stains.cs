using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core.Simulation;

namespace Sonntag;

/// <summary>Macht aus den Spuren eines Fundstücks sichtbare Flecken. Was die Lupe beschreibt, ist auch zu sehen, und umgekehrt.</summary>
public static class Stains
{
    private static readonly Dictionary<string, string> Looks = new()
    {
        ["spur.nass"] = "wet", ["spur.algen"] = "algae", ["spur.gruene_farbe"] = "paint", ["spur.mehl"] = "flour", ["spur.kolophonium"] = "dust",
        ["spur.strassenteer"] = "grease", ["spur.rest.fahrrad"] = "grease", ["spur.rest.lieferwagen"] = "grease", ["spur.kaffee"] = "ring",
        ["spur.konfetti"] = "confetti", ["spur.saegespaene"] = "shavings", ["spur.haare"] = "hairs",
    };

    public static IEnumerable<string> Of(FoundItem item) =>
        item.Clues.Select(c => c.TextKey.StartsWith("spur.stehen.") ? "wet" : Looks.GetValueOrDefault(c.TextKey)).OfType<string>().Distinct();

    public static void Apply(Node3D model, FoundItem item)
    {
        var part = model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First();
        var looks = Of(item).ToList();
        if (looks.Count == 0)
        {
            part.MaterialOverlay = null;
            return;
        }

        var box = part.GetAabb();
        var stains = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/spuren.gdshader") };
        stains.SetShaderParameter("seed", item.Loss.Item.Id % 97);
        stains.SetShaderParameter("middle", box.GetCenter());
        stains.SetShaderParameter("reach", Mathf.Min(box.Size.X, box.Size.Z) / 2);
        foreach (var look in looks)
        {
            stains.SetShaderParameter(look, 1);
        }

        part.MaterialOverlay = stains;
    }
}
