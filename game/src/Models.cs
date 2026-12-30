using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>Die Fundstücke aus <c>tools/buero/fundstuecke.py</c>, dazu Quader und Zylinder für die Uhrzeiger.</summary>
public static class Models
{
    private static readonly Node Root = Surfaces.Load("res://models/fundstuecke.glb");
    private static readonly Dictionary<string, MeshInstance3D> Items = Root
        .FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().ToDictionary(m => m.Name.ToString());

    /// <summary>Beim Beenden aufrufen. Ohne das stürzt die fertige Windows-Fassung ab, nachdem sie sich geschlossen hat.</summary>
    public static void Free() => Root.Free();

    public static IEnumerable<string> Kinds => Items.Keys;

    /// <summary>Ein Fundstück mit dem Nullpunkt auf der Tischplatte. Unbekannte Arten sind ein Päckchen, damit neue Ketten auch ohne Modell laufen.</summary>
    public static Node3D Item(string kind)
    {
        var root = new Node3D();
        if (Items.TryGetValue(kind, out var model))
        {
            var item = (MeshInstance3D)model.Duplicate();
            item.Transform = Transform3D.Identity;
            root.AddChild(item);
        }
        else
        {
            Box(root, new(0.14f, 0.08f, 0.10f), new(0.5f, 0.45f, 0.38f), new(0, 0.04f, 0));
        }

        return root;
    }

    private static readonly Dictionary<Material, Material> Shaded = [];

    /// <summary>Papier auf dem Tisch ist ein Viertel dunkler als unter der Lupe, sonst machen Mittagssonne und Lampe daraus weiße Flächen.</summary>
    public static Node3D OnDesk(string kind)
    {
        var root = Item(kind);
        var part = (MeshInstance3D)root.GetChild(0);
        for (var i = 0; i < part.GetSurfaceOverrideMaterialCount(); i++)
        {
            if (part.Mesh.SurfaceGetMaterial(i)?.ResourceName is not { } name || !(name.StartsWith("papier") || name.StartsWith("druckbogen")))
            {
                continue;
            }

            var bright = (StandardMaterial3D)part.GetSurfaceOverrideMaterial(i);
            if (!Shaded.TryGetValue(bright, out var dark))
            {
                var copy = (StandardMaterial3D)bright.Duplicate();
                copy.AlbedoColor = new Color(bright.AlbedoColor.R * 0.75f, bright.AlbedoColor.G * 0.75f, bright.AlbedoColor.B * 0.75f, bright.AlbedoColor.A);
                Shaded[bright] = dark = copy;
            }

            part.SetSurfaceOverrideMaterial(i, dark);
        }

        return root;
    }

    /// <summary>Derselbe Gegenstand, aber um seine Mitte drehbar statt um die Standfläche.</summary>
    public static Node3D Centered(string kind)
    {
        var item = Item(kind);
        var part = (MeshInstance3D)item.GetChild(0);
        item.Position = -(part.Transform * part.GetAabb()).GetCenter();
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
        var part = new MeshInstance3D { Mesh = mesh, Position = at, MaterialOverride = Surfaces.Material(color, surface) };
        parent.AddChild(part);
        return part;
    }
}
