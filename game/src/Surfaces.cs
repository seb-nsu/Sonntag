using System;
using System.Collections.Generic;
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
