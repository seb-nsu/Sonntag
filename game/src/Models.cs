using System;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>Graubox-Modelle aus Grundkörpern, etwa 20 cm groß. Blockbench-Modelle ersetzen sie später eins zu eins.</summary>
public static class Models
{
    public static readonly Color Leather = new(0.42f, 0.25f, 0.13f);
    public static readonly Color PaperWhite = new(0.93f, 0.90f, 0.81f);
    public static readonly Color Metal = new(0.72f, 0.70f, 0.64f);

    public static Node3D Item(string kind)
    {
        var root = new Node3D();
        switch (kind)
        {
            case "uhr":
                Box(root, new(0.045f, 0.008f, 0.24f), Leather, new(0, 0, 0));
                Tube(root, 0.045f, 0.02f, Metal, new(0, 0.008f, 0));
                Tube(root, 0.038f, 0.004f, PaperWhite, new(0, 0.019f, 0));
                Hand(root, 0.030f, 247);
                Hand(root, 0.021f, 84);
                break;
            case "fahrschein":
                Sheet(root, 0.10f, 0.17f, new(0.90f, 0.78f, 0.50f), 5);
                break;
            case "terminkarte":
                Sheet(root, 0.17f, 0.11f, PaperWhite, 3);
                break;
            case "bestellzettel":
                Sheet(root, 0.13f, 0.19f, new(0.95f, 0.93f, 0.88f), 8);
                break;
            case "abholschein":
                Sheet(root, 0.18f, 0.12f, new(0.72f, 0.82f, 0.74f), 4);
                break;
            case "halsband":
                Ring(root, 0.065f, 0.085f, new(0.62f, 0.16f, 0.13f), new(0, 0.01f, 0));
                Tube(root, 0.02f, 0.005f, new(0.85f, 0.68f, 0.28f), new(0, 0.006f, 0.10f));
                Box(root, new(0.035f, 0.02f, 0.022f), new(0.18f, 0.18f, 0.20f), new(0.074f, 0.012f, 0));
                Box(root, new(0.012f, 0.008f, 0.06f), Leather, new(-0.03f, 0.006f, 0.10f));
                break;
            case "thermosbecher":
                Tube(root, 0.042f, 0.17f, new(0.18f, 0.32f, 0.42f), new(0, 0.085f, 0));
                Tube(root, 0.045f, 0.03f, Metal, new(0, 0.18f, 0));
                Box(root, new(0.045f, 0.06f, 0.004f), PaperWhite, new(0, 0.09f, 0.042f));
                break;
            case "werkzeugrolle":
                Tube(root, 0.045f, 0.22f, Leather, new(0, 0.045f, 0), lying: true);
                Box(root, new(0.02f, 0.094f, 0.094f), new(0.25f, 0.14f, 0.08f), new(0.05f, 0.045f, 0));
                Box(root, new(0.02f, 0.094f, 0.094f), new(0.25f, 0.14f, 0.08f), new(-0.05f, 0.045f, 0));
                Tube(root, 0.008f, 0.30f, Metal, new(0.02f, 0.045f, 0.012f), lying: true);
                Tube(root, 0.006f, 0.27f, Metal, new(0.02f, 0.06f, -0.012f), lying: true);
                break;
            case "notenmappe":
                Box(root, new(0.19f, 0.018f, 0.25f), new(0.16f, 0.20f, 0.30f), new(0, 0.009f, 0));
                Box(root, new(0.17f, 0.006f, 0.24f), PaperWhite, new(0.012f, 0.010f, 0.008f));
                Box(root, new(0.11f, 0.002f, 0.05f), PaperWhite, new(0, 0.019f, -0.05f));
                Ring(root, 0.024f, 0.029f, Leather, new(0.045f, 0.017f, 0.07f));
                break;
            case "besucherzettel":
                Sheet(root, 0.12f, 0.15f, new(0.86f, 0.88f, 0.93f), 5);
                Tube(root, 0.022f, 0.002f, Style.Stamp, new(0.03f, 0.005f, 0.045f));
                break;
            case "lieferliste":
                Box(root, new(0.16f, 0.010f, 0.23f), new(0.45f, 0.33f, 0.20f), new(0, 0.005f, 0));
                var list = new Node3D { Position = new Vector3(0, 0.010f, 0.008f) };
                root.AddChild(list);
                Sheet(list, 0.14f, 0.20f, PaperWhite, 9);
                Box(root, new(0.06f, 0.014f, 0.022f), Metal, new(0, 0.014f, -0.102f));
                Tube(root, 0.022f, 0.002f, new(0.13f, 0.10f, 0.07f), new(0.035f, 0.016f, 0.06f));
                Tube(root, 0.010f, 0.002f, new(0.13f, 0.10f, 0.07f), new(0.005f, 0.016f, 0.085f));
                break;
            case "muetze":
                // Strickmütze: Kuppel, umgeschlagener Bund mit Rippen, Bommel
                Add(root, new SphereMesh { Radius = 0.070f, Height = 0.075f, IsHemisphere = true, RadialSegments = 32, Rings = 12 }, new(0.66f, 0.10f, 0.09f), new(0, 0.026f, 0), Surface.Felt);
                Tube(root, 0.076f, 0.032f, new(0.50f, 0.07f, 0.07f), new(0, 0.016f, 0), surface: Surface.Felt);
                for (var i = 0; i < 28; i++)
                {
                    Tube(root, 0.0045f, 0.032f, new(0.62f, 0.09f, 0.08f), new Vector3(0.076f, 0.016f, 0).Rotated(Vector3.Up, Mathf.Tau * i / 28), surface: Surface.Felt);
                }

                Add(root, new SphereMesh { Radius = 0.021f, Height = 0.042f }, PaperWhite, new(0, 0.112f, 0), Surface.Felt);
                break;
            case "bild":
                Box(root, new(0.24f, 0.003f, 0.17f), PaperWhite, new(0, 0.002f, 0));
                Box(root, new(0.20f, 0.001f, 0.012f), new(0.25f, 0.45f, 0.75f), new(0, 0.004f, 0.055f));
                Box(root, new(0.15f, 0.001f, 0.010f), Leather, new(0, 0.0045f, 0.025f));
                for (var i = 0; i < 4; i++)
                {
                    Box(root, new(0.014f, 0.001f, 0.032f), i == 1 ? new(0.76f, 0.13f, 0.12f) : new(0.25f + i * 0.15f, 0.5f, 0.35f), new(-0.05f + i * 0.034f, 0.005f, 0.003f));
                }

                Tube(root, 0.018f, 0.001f, new(0.95f, 0.78f, 0.25f), new(0.085f, 0.004f, -0.055f));
                break;
            case "taktstock":
                Tube(root, 0.004f, 0.27f, PaperWhite, new(0.01f, 0.012f, 0), lying: true);
                Tube(root, 0.013f, 0.055f, Leather, new(-0.13f, 0.012f, 0), lying: true);
                Sheet(root, 0.06f, 0.08f, PaperWhite, 3);
                break;
            case "absagebrief":
                Box(root, new(0.22f, 0.006f, 0.14f), PaperWhite, new(0, 0.003f, 0));
                Box(root, new(0.09f, 0.001f, 0.006f), Style.Faded, new(0.03f, 0.0068f, 0.015f));
                Box(root, new(0.07f, 0.001f, 0.006f), Style.Faded, new(0.02f, 0.0068f, 0.032f));
                Box(root, new(0.03f, 0.001f, 0.036f), new(0.35f, 0.45f, 0.62f), new(0.085f, 0.0068f, -0.042f));
                break;
            case "wimpelkette":
                Box(root, new(0.05f, 0.018f, 0.20f), new(0.62f, 0.46f, 0.28f), new(-0.08f, 0.009f, 0));
                for (var i = 0; i < 4; i++)
                {
                    var flag = Box(root, new(0.040f, 0.002f, 0.040f), i % 2 == 0 ? new(0.76f, 0.13f, 0.12f) : new(0.92f, 0.76f, 0.30f), new(-0.02f + i * 0.042f, 0.004f, -0.05f + i * 0.030f));
                    flag.RotationDegrees = new Vector3(0, 45, 0);
                }

                break;
            case "fundzettel":
                Sheet(root, 0.15f, 0.20f, new(0.97f, 0.95f, 0.88f), 5);
                Box(root, new(0.05f, 0.001f, 0.022f), Style.Stamp, new(0.035f, 0.0045f, 0.075f));
                break;
            case "fahrkarte":
                Sheet(root, 0.17f, 0.085f, new(0.82f, 0.66f, 0.42f), 3);
                Box(root, new(0.012f, 0.001f, 0.085f), Style.Stamp, new(0.070f, 0.0045f, 0));
                break;
            case "dienstschild":
                Box(root, new(0.17f, 0.010f, 0.07f), new(0.80f, 0.64f, 0.28f), new(0, 0.005f, 0));
                Box(root, new(0.15f, 0.002f, 0.05f), new(0.14f, 0.18f, 0.28f), new(0, 0.0105f, 0));
                Box(root, new(0.10f, 0.001f, 0.012f), new(0.85f, 0.72f, 0.40f), new(0, 0.012f, 0));
                break;
            default:
                Box(root, new(0.14f, 0.08f, 0.10f), new(0.5f, 0.45f, 0.38f), new(0, 0.04f, 0));
                break;
        }

        return root;

        static void Hand(Node3D root, float length, float degrees)
        {
            var hand = Box(root, new(0.003f, 0.002f, length), Style.Ink, Vector3.Zero);
            hand.Position = new Vector3(0, 0.022f, 0) + new Vector3(0, 0, -length / 2).Rotated(Vector3.Up, -Mathf.DegToRad(degrees));
            hand.RotationDegrees = new Vector3(0, -degrees, 0);
        }
    }

    /// <summary>Derselbe Gegenstand, aber um seine Mitte drehbar statt um die Standfläche.</summary>
    public static Node3D Centered(string kind)
    {
        var item = Item(kind);
        Aabb? bounds = null;
        foreach (var node in item.GetChildren())
        {
            if (node is MeshInstance3D part)
            {
                var box = part.Transform * part.GetAabb();
                bounds = bounds?.Merge(box) ?? box;
            }
        }

        item.Position = -(bounds ?? default).GetCenter();
        var pivot = new Node3D();
        pivot.AddChild(item);
        return pivot;
    }

    public static MeshInstance3D Box(Node parent, Vector3 size, Color color, Vector3 at, Surface surface = Surface.Plain) =>
        Add(parent, Rounded(size), color, at, surface);

    public static MeshInstance3D Tube(Node3D parent, float radius, float height, Color color, Vector3 at, bool lying = false, Surface surface = Surface.Plain)
    {
        var tube = Add(parent, new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = height, RadialSegments = 32 }, color, at, surface);
        tube.RotationDegrees = lying ? new Vector3(0, 0, 90) : Vector3.Zero;
        return tube;
    }

    private static void Ring(Node3D parent, float inner, float outer, Color color, Vector3 at) =>
        Add(parent, new TorusMesh { InnerRadius = inner, OuterRadius = outer, Rings = 40, RingSegments = 12 }, color, at);

    /// <summary>Papier mit angedeuteten Zeilen.</summary>
    private static void Sheet(Node3D parent, float width, float length, Color color, int lines)
    {
        Box(parent, new(width, 0.003f, length), color, new(0, 0.002f, 0), Surface.Paper);
        for (var i = 0; i < lines; i++)
        {
            var share = i == 0 ? 0.5f : 0.6f + 0.2f * MathF.Abs(MathF.Sin(i * 2.3f));
            Box(parent, new(width * share, 0.001f, i == 0 ? 0.008f : 0.004f), Style.Faded,
                new(-width * (0.86f - share) / 2, 0.0042f, -length * 0.38f + i * length * 0.76f / Math.Max(1, lines - 1)));
        }
    }

    /// <summary>Quader mit gebrochenen Kanten. Die Fasen übernehmen die Normalen der Seiten und wirken dadurch rund.</summary>
    private static Mesh Rounded(Vector3 size)
    {
        var edge = Mathf.Min(0.004f, Mathf.Min(size.X, Mathf.Min(size.Y, size.Z)) * 0.3f);
        if (edge < 0.0008f)
        {
            return new BoxMesh { Size = size };
        }

        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        int[] signs = [-1, 1];

        // Jede Ecke hat drei Punkte, einen je angrenzender Seite.
        (Vector3 At, Vector3 Normal) Corner(int axis, Vector3 sign)
        {
            var at = sign * (size / 2 - Vector3.One * edge);
            at[axis] = sign[axis] * size[axis] / 2;
            var normal = Vector3.Zero;
            normal[axis] = sign[axis];
            return (at, normal);
        }

        void Face(params (Vector3 At, Vector3 Normal)[] p)
        {
            var outward = p.Aggregate(Vector3.Zero, (sum, q) => sum + q.Normal);
            if ((p[1].At - p[0].At).Cross(p[2].At - p[0].At).Dot(outward) > 0)
            {
                System.Array.Reverse(p);
            }

            for (var i = 1; i + 1 < p.Length; i++)
            {
                foreach (var q in new[] { p[0], p[i], p[i + 1] })
                {
                    tool.SetNormal(q.Normal);
                    tool.AddVertex(q.At);
                }
            }
        }

        static Vector3 Sign(int a, int s, int b, int t, int c, int u)
        {
            var v = Vector3.Zero;
            (v[a], v[b], v[c]) = (s, t, u);
            return v;
        }

        for (var a = 0; a < 3; a++)
        {
            var (b, c) = ((a + 1) % 3, (a + 2) % 3);
            foreach (var s in signs)
            {
                Face(Corner(a, Sign(a, s, b, -1, c, -1)), Corner(a, Sign(a, s, b, 1, c, -1)), Corner(a, Sign(a, s, b, 1, c, 1)), Corner(a, Sign(a, s, b, -1, c, 1)));
                foreach (var t in signs)
                {
                    var (low, high) = (Sign(a, s, b, t, c, -1), Sign(a, s, b, t, c, 1));
                    Face(Corner(a, low), Corner(b, low), Corner(b, high), Corner(a, high));
                    if (a == 0)
                    {
                        Face(Corner(0, low), Corner(1, low), Corner(2, low));
                        Face(Corner(0, high), Corner(1, high), Corner(2, high));
                    }
                }
            }
        }

        return tool.Commit();
    }

    private static MeshInstance3D Add(Node parent, Mesh mesh, Color color, Vector3 at, Surface surface = Surface.Plain)
    {
        var of = surface != Surface.Plain ? surface : color == Metal ? Surface.Metal : color == Leather ? Surface.Leather : Surface.Plain;
        var part = new MeshInstance3D { Mesh = mesh, Position = at, MaterialOverride = Surfaces.Material(color, of) };
        parent.AddChild(part);
        return part;
    }
}
