using System;
using System.Collections.Generic;
using System.Linq;
using Bausteine.Testing;
using Godot;

namespace Sonntag;

/// <summary>
/// Grafikversuche. Alle sind aus, bis Sebastian entschieden hat: <c>-- --versuch=ao,rauheit</c> schaltet einzelne ein.
/// Was sie kosten und wie sie aussehen, steht in docs/leistung.md. Ein angenommener Versuch wandert in Desk oder Surfaces,
/// ein abgelehnter wird hier samt seinen Dateien gelöscht.
/// </summary>
public static class Trials
{
    /// <summary>Was ein Versuch verändern darf.</summary>
    public sealed record Parts(Desk Desk, Godot.Environment Air, Node Office, DirectionalLight3D Sun, SpotLight3D Beam, SpotLight3D Lamp);

    private static readonly Dictionary<string, Action<Parts, bool>> All = new()
    {
        ["ao"] = BakedShade,
        ["ohne-ssao"] = (p, on) => p.Air.SsaoEnabled = !on,
        ["rauheit"] = (_, on) => Wear(on),
        ["ohne-schatten-sonne"] = (p, on) => p.Sun.ShadowEnabled = !on,
        ["ohne-schatten-fenster"] = (p, on) => p.Beam.ShadowEnabled = !on,
        ["ohne-schatten-lampe"] = (p, on) => p.Lamp.ShadowEnabled = !on,
        // Godot teilt den Schatten der Sonne ab Werk in vier Entfernungen auf und zeichnet dafür alles viermal. Für ein Zimmer reicht eine.
        ["sonne-einfach"] = (p, on) => p.Sun.DirectionalShadowMode = on ? DirectionalLight3D.ShadowMode.Orthogonal : DirectionalLight3D.ShadowMode.Parallel4Splits,
        ["msaa2"] = (p, on) => p.Desk.GetViewport().Msaa3D = on ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Msaa4X,
        // Nur das Zimmer wird kleiner gerechnet, Schrift, Papier und Raster bleiben scharf.
        ["aufloesung-75"] = (p, on) => p.Desk.GetViewport().Scaling3DScale = on ? 0.75f : 1,
        ["durchlicht"] = (_, on) => Translucent(on),
        ["spiegelung"] = Mirror,
    };

    private static readonly HashSet<string> On = [];
    private static readonly Dictionary<MeshInstance3D, Mesh> Plain = [];
    private static ReflectionProbe? _probe;
    private static Parts? _parts;

    /// <summary>Alle noch ausgeschalteten Versuche für die Leistungsmessung: je ein Durchgang mit dem Versuch.</summary>
    public static IEnumerable<Leistungsmessung.Effekt> Effects =>
        All.Keys.Select(name => new Leistungsmessung.Effekt(name, () => !On.Contains(name), () => Switch(name, true), () => Switch(name, false), Dazu: true));

    public static void Start(Parts parts)
    {
        _parts = parts;
        foreach (var name in Spieltest.Arg("versuch")?.Split(',') ?? [])
        {
            if (!All.ContainsKey(name))
            {
                GD.PrintErr($"--versuch={name} gibt es nicht, nur {string.Join(", ", All.Keys)}");
                continue;
            }

            Switch(name, true);
        }
    }

    /// <summary>Beim Beenden aufrufen, sonst meldet Godot die gemerkten Netze als nicht freigegeben.</summary>
    public static void Free()
    {
        foreach (var part in Plain.Keys.Where(GodotObject.IsInstanceValid))
        {
            part.RemoveMeta("ao");
        }

        Plain.Clear();
        (_probe, _parts) = (null, null);
    }

    private static void Switch(string name, bool on)
    {
        All[name](_parts!, on);
        _ = on ? On.Add(name) : On.Remove(name);
    }

    /// <summary>Vorgerechnete Verdeckung (tools/buero/ao_backen.py) statt SSAO. Fundstücke haben dann nur noch ihren Schatten.</summary>
    private static void BakedShade(Parts parts, bool on)
    {
        parts.Air.SsaoEnabled = !on;
        if (Plain.Count == 0)
        {
            var baked = GD.Load<PackedScene>("res://models/buero_ao.glb").Instantiate();
            foreach (var name in new[] { "Tisch", "Raum" })
            {
                var part = parts.Office.GetNode<MeshInstance3D>(name);
                Plain[part] = part.Mesh;
                part.SetMeta("ao", baked.GetNode<MeshInstance3D>(name).Mesh);
            }

            baked.Free();
        }

        foreach (var (part, plain) in Plain)
        {
            part.Mesh = on ? part.GetMeta("ao").As<Mesh>() : plain;
            var shade = GD.Load<Texture2D>($"res://textures/ao_{part.Name.ToString().ToLowerInvariant()}.png");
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

    /// <summary>Blanke und matte Stellen auf Messing und Lack.</summary>
    private static void Wear(bool on)
    {
        foreach (var name in new[] { "messing", "messing_matt", "lack", "lack_hell" })
        {
            var material = Surfaces.Of(name);
            var rough = Surfaces.Roughness(name);
            // Das Bild ist im Mittel 0,62 hell, die Rauheit bleibt im Mittel gleich.
            (material.RoughnessTexture, material.Roughness) = on ? (GD.Load<Texture2D>("res://textures/rauheit.png"), Mathf.Min(1, rough / 0.62f)) : (null, rough);
            if (name.StartsWith("messing"))
            {
                material.Uv1Scale = Vector3.One * (on ? 6 : 1);
            }
        }
    }

    /// <summary>Blätter, Papier und Vorhang lassen Licht von hinten durch.</summary>
    private static void Translucent(bool on)
    {
        foreach (var (name, light) in new[] { ("blatt", new Color(0.16f, 0.30f, 0.06f)), ("papier", new Color(0.25f, 0.22f, 0.16f)), ("stoff_ocker", new Color(0.34f, 0.20f, 0.07f)) })
        {
            var material = Surfaces.Of(name);
            (material.BacklightEnabled, material.Backlight) = (on, light);
        }
    }

    /// <summary>Messing, Lack und Bakelit spiegeln das echte Zimmer statt eines Farbverlaufs. Einmal aufgenommen, nicht je Bild.</summary>
    private static void Mirror(Parts parts, bool on)
    {
        if (_probe is null)
        {
            _probe = new ReflectionProbe
            {
                Position = new Vector3(0, 0.55f, 0.2f), Size = new Vector3(5, 3.6f, 4.4f), OriginOffset = new Vector3(0, 0, 0.1f),
                UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Disabled, MaxDistance = 8,
            };
            parts.Desk.AddChild(_probe);
        }

        _probe.Visible = on;
    }
}
