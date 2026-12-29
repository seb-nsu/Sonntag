using System.Collections.Generic;
using Godot;

namespace Sonntag;

/// <summary>
/// „Sparsame Grafik“ für schwache Rechner: vorgerechnete Verdeckung (tools/buero/ao_backen.py) statt SSAO, Kantenglättung 2× statt 4×
/// und das Zimmer mit 75 % der Auflösung. Schrift, Papier und Raster bleiben scharf. Was das spart, steht in docs/grafik/leistung.md.
/// </summary>
public sealed class SparseGraphics(Node office, Environment air)
{
    private readonly List<(MeshInstance3D Part, Mesh Plain, Mesh Baked)> _parts = [];
    private bool _on;

    /// <summary>Netz und Stoffe des Zimmers werden nur beim Umschalten getauscht.</summary>
    public void Set(bool on)
    {
        if (_on == on)
        {
            return;
        }

        _on = on;
        air.SsaoEnabled = !on;
        var view = office.GetViewport();
        view.Msaa3D = on ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Msaa4X;
        view.Scaling3DScale = on ? 0.75f : 1;
        if (_parts.Count == 0)
        {
            var baked = GD.Load<PackedScene>("res://models/buero_ao.glb").Instantiate();
            foreach (var name in new[] { "Tisch", "Raum" })
            {
                var part = office.GetNode<MeshInstance3D>(name);
                _parts.Add((part, part.Mesh, baked.GetNode<MeshInstance3D>(name).Mesh));
            }

            baked.Free();
        }

        foreach (var (part, plain, baked) in _parts)
        {
            part.Mesh = on ? baked : plain;
            var shade = on ? GD.Load<Texture2D>($"res://textures/ao_{part.Name.ToString().ToLowerInvariant()}.png") : null;
            for (var i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            {
                var material = Surfaces.Of(part.Mesh.SurfaceGetMaterial(i).ResourceName);
                if (on && material.ShadingMode != BaseMaterial3D.ShadingModeEnum.Unshaded)
                {
                    // Eigene Fassung, denn dieselben Stoffe liegen auch auf den Fundstücken.
                    material = (StandardMaterial3D)material.Duplicate();
                    (material.AOEnabled, material.AOTexture, material.AOOnUV2) = (true, shade, true);
                }

                part.SetSurfaceOverrideMaterial(i, material);
            }
        }
    }
}
