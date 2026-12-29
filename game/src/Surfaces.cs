using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>Woraus ein Teil besteht. Die Farbe kommt dazu, die Maserung ist grau und wird damit eingefärbt.</summary>
public enum Surface
{
    Plain,
    Wood,
    Felt,
    Paper,
    Plaster,
    Leather,
    Metal,
}

/// <summary>Errechnete Oberflächen für Raum, Fundstücke und Papier. Es gibt keine Bilddateien dazu.</summary>
public static class Surfaces
{
    private const int Size = 256;
    private static readonly Dictionary<Surface, ImageTexture> Textures = [];
    private static readonly Dictionary<(Color, Surface), StandardMaterial3D> Materials = [];

    /// <summary>
    /// Stoffe von Büro und Fundstücken nach den Materialnamen aus <c>tools/buero</c>:
    /// Bild, Einfärbung, Rauheit, Metall. Die Abwicklung ist in Metern, ein Bild deckt 1 / Maßstab Meter.
    /// </summary>
    private static readonly Dictionary<string, (string? Image, Color Tint, float Rough, float Metal, float Scale)> Named = new()
    {
        ["eiche"] = ("eiche", new(1, 1, 1), 0.42f, 0, 1.1f),
        ["nussbaum"] = ("nussbaum", new(1.15f, 1.1f, 1.05f), 0.45f, 0, 1.2f),
        ["filz"] = ("filz", new(1, 1, 1), 1, 0, 3),
        ["filz_grau"] = ("stoff", new(0.30f, 0.29f, 0.28f), 1, 0, 6),
        ["putz"] = ("putz", new(1, 1, 1), 0.95f, 0, 1),
        ["lack"] = ("lack", new(1, 1, 1), 0.38f, 0, 1.4f),
        ["lack_hell"] = ("lack", new(5.0f, 3.05f, 2.75f), 0.40f, 0, 1.4f),
        ["leder_dunkel"] = ("leder", new(0.13f, 0.085f, 0.065f), 0.50f, 0, 5),
        ["leder_braun"] = ("leder", new(0.40f, 0.22f, 0.12f), 0.48f, 0, 5),
        ["leder_rot"] = ("leder", new(0.40f, 0.075f, 0.065f), 0.50f, 0, 5),
        ["schiefer"] = ("lack", new(0.55f, 0.60f, 0.60f), 0.85f, 0, 3),
        ["papier"] = ("papier", new(1, 1, 1), 0.95f, 0, 3),
        ["papier_gelb"] = ("papier", new(0.98f, 0.86f, 0.62f), 0.95f, 0, 3),
        ["papier_blau"] = ("papier", new(0.74f, 0.84f, 0.90f), 0.95f, 0, 3),
        ["karton"] = ("papier", new(0.66f, 0.50f, 0.34f), 0.95f, 0, 3),
        ["kork"] = ("kork", new(1, 1, 1), 1, 0, 2.5f),
        ["stoff_ocker"] = ("stoff", new(0.62f, 0.44f, 0.22f), 1, 0, 3),
        ["stoff_blau"] = ("stoff", new(0.13f, 0.17f, 0.24f), 1, 0, 4),
        ["stoff_gruen"] = ("stoff", new(0.18f, 0.28f, 0.20f), 1, 0, 4),
        ["pluesch"] = ("filz", new(3.1f, 1.25f, 0.85f), 1, 0, 8),
        ["stempelrot_stoff"] = ("stoff", new(0.55f, 0.08f, 0.07f), 1, 0, 8),
        ["stempelrot"] = (null, new(0.60f, 0.09f, 0.08f), 0.5f, 0, 1),
        ["messing"] = (null, new(0.82f, 0.62f, 0.31f), 0.26f, 0.9f, 1),
        ["messing_matt"] = (null, new(0.66f, 0.50f, 0.27f), 0.5f, 0.7f, 1),
        ["chrom"] = (null, new(0.80f, 0.80f, 0.80f), 0.2f, 0.95f, 1),
        ["blech_dunkel"] = (null, new(0.10f, 0.11f, 0.12f), 0.4f, 0.3f, 1),
        ["bakelit"] = (null, new(0.022f, 0.021f, 0.023f), 0.20f, 0, 1),
        ["tinte"] = (null, new(0.04f, 0.04f, 0.06f), 0.45f, 0, 1),
        ["tinte_blass"] = (null, new(0.36f, 0.35f, 0.38f), 0.9f, 0, 1),
        ["porzellan"] = (null, new(0.88f, 0.85f, 0.78f), 0.16f, 0, 1),
        ["zifferblatt"] = (null, new(0.90f, 0.86f, 0.75f), 0.5f, 0, 1),
        ["kaffee"] = (null, new(0.07f, 0.035f, 0.02f), 0.1f, 0, 1),
        ["zitronengelb"] = (null, new(0.93f, 0.66f, 0.06f), 0.32f, 0, 1),
        ["schnabel"] = (null, new(0.86f, 0.27f, 0.04f), 0.35f, 0, 1),
        ["elfenbein"] = (null, new(0.90f, 0.80f, 0.60f), 0.35f, 0, 1),
        ["glas"] = (null, new(0.80f, 0.90f, 0.90f), 0.15f, 0, 1),
        ["terrakotta"] = (null, new(0.58f, 0.28f, 0.17f), 0.85f, 0, 1),
        ["blatt"] = (null, new(0.13f, 0.27f, 0.10f), 0.5f, 0, 1),
        ["wolle_rot"] = ("stoff", new(0.78f, 0.12f, 0.10f), 1, 0, 14),
        ["wolle_dunkelrot"] = ("stoff", new(0.60f, 0.08f, 0.08f), 1, 0, 14),
        ["wolle_hell"] = (null, new(0.93f, 0.88f, 0.78f), 1, 0, 1),
        ["email_blau"] = (null, new(0.10f, 0.25f, 0.36f), 0.28f, 0, 1),
        ["leder_blau"] = ("leder", new(0.10f, 0.14f, 0.24f), 0.50f, 0, 5),
        ["haut"] = (null, new(0.86f, 0.54f, 0.38f), 0.75f, 0, 1),
        ["uniform"] = ("stoff", new(0.12f, 0.17f, 0.27f), 1, 0, 5),
        ["schnur"] = (null, new(0.62f, 0.50f, 0.33f), 1, 0, 1),
    };

    private static readonly Dictionary<string, StandardMaterial3D> Office = [];

    /// <summary>Lädt ein Modell aus Blender und gibt jedem Teil seinen Stoff.</summary>
    public static Node Load(string path) => Dress(GD.Load<PackedScene>(path).Instantiate());

    public static Node Dress(Node model)
    {
        foreach (var part in model.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            for (var i = 0; i < part.Mesh.GetSurfaceCount(); i++)
            {
                part.SetSurfaceOverrideMaterial(i, Of(part.Mesh.SurfaceGetMaterial(i).ResourceName));
            }
        }

        return model;
    }

    /// <summary>Die Rauheit eines Stoffs, wie sie in der Liste steht.</summary>
    public static float Roughness(string name) => Named[name].Rough;

    public static StandardMaterial3D Of(string name)
    {
        if (Office.TryGetValue(name, out var known))
        {
            return known;
        }

        // Stoff und Papier sind dünne Flächen und von beiden Seiten zu sehen.
        var material = new StandardMaterial3D();
        if (new[] { "stoff", "papier", "wolle", "kaffee" }.Any(n => name.StartsWith(n, StringComparison.Ordinal)))
        {
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }

        if (name.StartsWith("druckbogen", StringComparison.Ordinal))
        {
            // Alle Papiere der Fundstücke auf einem Bild, siehe tools/buero/druckbogen.py
            (material.AlbedoTexture, material.Roughness) = (GD.Load<Texture2D>("res://textures/druckbogen.png"), name.EndsWith("lack", StringComparison.Ordinal) ? 0.3f : 0.95f);
            material.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
        }
        else if (Named.TryGetValue(name, out var kind))
        {
            (material.AlbedoColor, material.Roughness, material.Metallic) = (kind.Tint, kind.Rough, kind.Metal);
            if (kind.Image is { } image)
            {
                material.AlbedoTexture = GD.Load<Texture2D>($"res://textures/{image}.png");
                material.NormalEnabled = true;
                material.NormalTexture = GD.Load<Texture2D>($"res://textures/{image}_normal.png");
                material.Uv1Scale = Vector3.One * kind.Scale;
                material.TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic;
            }
        }
        else if (name == "linse")
        {
            (material.AlbedoColor, material.Roughness, material.Transparency) = (new Color(0.75f, 0.85f, 0.85f, 0.28f), 0.05f, BaseMaterial3D.TransparencyEnum.Alpha);
        }
        else if (name == "lampenschirm")
        {
            (material.AlbedoColor, material.Roughness, material.CullMode) = (new Color(0.03f, 0.20f, 0.12f), 0.30f, BaseMaterial3D.CullModeEnum.Disabled);
            (material.EmissionEnabled, material.Emission, material.EmissionEnergyMultiplier) = (true, new Color(0.04f, 0.30f, 0.16f), 0.5f);
        }
        else if (name == "gluehlicht")
        {
            (material.EmissionEnabled, material.Emission, material.EmissionEnergyMultiplier) = (true, new Color(1, 0.80f, 0.50f), 3);
        }
        else
        {
            // Himmel und Dächer leuchten selbst, ihre Farbe setzt der Tisch nach der Uhrzeit.
            material.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
            material.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        }

        return Office[name] = material;
    }

    public static StandardMaterial3D Material(Color color, Surface surface)
    {
        if (Materials.TryGetValue((color, surface), out var known))
        {
            return known;
        }

        var material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.85f };
        if (surface == Surface.Metal)
        {
            (material.Metallic, material.Roughness) = (0.75f, 0.34f);
        }
        else if (surface != Surface.Plain)
        {
            material.AlbedoTexture = Texture(surface);
            material.Uv1Triplanar = true;
            material.Uv1Scale = Vector3.One * surface switch { Surface.Wood => 0.9f, Surface.Plaster => 0.7f, Surface.Paper => 3f, _ => 4f };
            if (surface is Surface.Leather or Surface.Paper or Surface.Felt)
            {
                var image = surface switch { Surface.Leather => "leder", Surface.Paper => "papier", _ => "filz" };
                (material.NormalEnabled, material.NormalTexture) = (true, GD.Load<Texture2D>($"res://textures/{image}_normal.png"));
            }

            material.Roughness = surface switch { Surface.Wood => 0.48f, Surface.Leather => 0.55f, _ => 0.95f };
        }

        return Materials[(color, surface)] = material;
    }

    public static ImageTexture Texture(Surface surface)
    {
        if (Textures.TryGetValue(surface, out var known))
        {
            return known;
        }

        var noise = new FastNoiseLite { Seed = 7, Frequency = 0.02f, FractalOctaves = 4 };
        var image = Image.CreateEmpty(Size, Size, true, Image.Format.Rgb8);
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var tone = Mathf.Clamp(Tone(surface, noise, x, y), 0, 1);
                image.SetPixel(x, y, new Color(tone, tone, tone));
            }
        }

        image.GenerateMipmaps();
        return Textures[surface] = ImageTexture.CreateFromImage(image);
    }

    private static float Tone(Surface surface, FastNoiseLite noise, int x, int y)
    {
        // Links und rechts, oben und unten ineinander blenden, damit die Kacheln keine Naht zeigen.
        float Smooth(float sx, float sy)
        {
            float At(float px, float py) => noise.GetNoise2D(px * sx, py * sy);
            var (u, v) = (x / (float)Size, y / (float)Size);
            return Mathf.Lerp(Mathf.Lerp(At(x, y), At(x - Size, y), u), Mathf.Lerp(At(x, y - Size), At(x - Size, y - Size), u), v);
        }

        var grain = MathF.Abs(MathF.Sin((x * 12.9898f + y * 78.233f) * 43.7585f) * 43758.547f) % 1;
        switch (surface)
        {
            case Surface.Wood:
                const int Plank = 64;
                var board = y / Plank;
                var seam = y % Plank is 0 or 1 ? 0.45f : 1;
                var fibre = 0.84f + 0.30f * Smooth(0.45f, 7f) + 0.10f * MathF.Sin((y + 26 * Smooth(0.5f, 0.7f)) * 0.55f) + 0.05f * grain;
                return seam * (fibre - 0.05f * (board * 7 % 3));
            case Surface.Felt:
                return 0.80f + 0.20f * grain + 0.10f * Smooth(1, 1);
            case Surface.Leather:
                return 0.88f + 0.18f * Smooth(3, 3) + 0.04f * grain;
            case Surface.Paper:
                return 0.94f + 0.12f * Smooth(2, 2) + 0.04f * grain;
            default:
                return 0.93f + 0.16f * Smooth(1.5f, 1.5f) + 0.03f * grain;
        }
    }
}
