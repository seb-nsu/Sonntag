using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace Sonntag;

/// <summary>
/// Malt das Titelbild für die Steam-Seite in allen Formaten: <c>--titelbild --bilder=ordner</c>.
/// Kulisse und Wecker liegen in <c>tools/steam/titelbild.glb</c>. Den Schriftzug setzt danach <c>tools/steam/kapseln.py</c> darauf.
/// </summary>
public static class StoreArt
{
    /// <param name="Clock">Wo der Wecker steht, von links nach rechts.</param>
    /// <param name="Hat">Wo die Mütze liegt: rechts, vorn.</param>
    /// <param name="Eye">Auge der Kamera, sie blickt waagerecht nach hinten.</param>
    private sealed record Format(string Name, int Width, int Height, float Clock, Vector2 Hat, Vector3 Eye, float Fov, float Tilt = -4);

    private static readonly Format[] Formats =
    [
        new("header", 1840, 860, 0.34f, new(0.62f, 0.12f), new(0.10f, 0.30f, 1.46f), 27, 1),
        new("small", 1848, 696, 9, new(9, 0.10f), new(0, 0.26f, 1.40f), 20, 1),
        new("main", 1848, 1059, -0.20f, new(0.20f, 0.13f), new(0.02f, 0.34f, 1.62f), 33, 2),
        new("vertical", 1122, 1344, -0.150f, new(0.155f, 0.15f), new(0, 0.33f, 1.62f), 30, 2),
        new("library", 1200, 1800, -0.140f, new(0.145f, 0.15f), new(0, 0.34f, 1.70f), 37, 2.5f),
        new("hero", 3840, 1240, -0.20f, new(0.20f, 0.13f), new(0, 0.29f, 1.75f), 25, 0),
    ];

    public static async Task Draw(Node parent, string folder)
    {
        var file = new GltfDocument();
        var state = new GltfState();
        file.AppendFromFile(ProjectSettings.GlobalizePath("res://../tools/steam/titelbild.glb"), state);
        var model = Surfaces.Dress(file.GenerateScene(state));
        foreach (var (name, color) in new (string, Color)[]
        {
            ("t_himmel", new(0.86f, 0.45f, 0.19f)), ("t_sonne", new(1.00f, 0.82f, 0.42f)), ("t_stadt_fern", new(0.60f, 0.21f, 0.12f)), ("t_stadt_nah", new(0.33f, 0.11f, 0.11f)),
            ("t_bruecke", new(0.055f, 0.035f, 0.055f)), ("t_wimpel_a", new(0.72f, 0.09f, 0.07f)), ("t_wimpel_b", new(0.95f, 0.88f, 0.70f)), ("t_fluss", new(0.12f, 0.20f, 0.24f)), ("t_glanz", new(0.98f, 0.62f, 0.26f)),
        })
        {
            Surfaces.Of(name).AlbedoColor = color;
        }

        var view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa8X, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        parent.AddChild(view);
        view.AddChild(model);
        view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0.93f, 0.44f, 0.14f), TonemapMode = Godot.Environment.ToneMapper.Linear,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.70f, 0.62f, 0.66f), AmbientLightEnergy = 0.55f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
                Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new(0.75f, 0.45f, 0.25f), SkyHorizonColor = new(1, 0.8f, 0.5f), GroundBottomColor = new(0.1f, 0.05f, 0.05f), GroundHorizonColor = new(0.4f, 0.2f, 0.12f), SunAngleMax = 0 } },
            },
        });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-38, -32, 0), LightColor = new Color(1, 0.90f, 0.74f), LightEnergy = 1.0f, ShadowEnabled = true, DirectionalShadowMaxDistance = 5, ShadowBlur = 1.5f });
        view.AddChild(new OmniLight3D { Position = new Vector3(0.2f, 0.8f, -0.9f), LightColor = new Color(1, 0.6f, 0.25f), LightEnergy = 1.6f, OmniRange = 3 });
        for (var i = 0; i < 3; i++)
        {
            Models.Box(view, new(9, 0.05f, 0.24f), new(0.42f, 0.20f, 0.10f), new(0, -0.025f, -0.22f + i * 0.245f), Surface.Wood);
        }

        Models.Box(view, new(9, 3, 0.02f), new(0.20f, 0.085f, 0.055f), new(0, -1.555f, 0.37f), Surface.Wood);

        var clock = model.GetNode<Node3D>("wecker");
        clock.RotationDegrees = new Vector3(0, 9, 0);
        var hat = Models.Item("muetze");
        hat.Scale = Vector3.One * 1.25f;
        hat.RotationDegrees = new Vector3(0, -28, 0);
        view.AddChild(hat);
        var camera = new Camera3D { Current = true, Near = 0.05f, Far = 20 };
        view.AddChild(camera);

        // Dasselbe Raster wie im Spiel, danach auf die Größe von Steam verkleinert
        var print = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/druck_fundstueck.gdshader") };
        print.SetShaderParameter("levels", 6);
        print.SetShaderParameter("cell", 2.6f);
        print.SetShaderParameter("line", 0.8f);
        var paper = new SubViewport { RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        parent.AddChild(paper);
        var picture = new TextureRect { Texture = view.GetTexture(), Material = print, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
        paper.AddChild(picture);
        foreach (var f in Formats)
        {
            var size = new Vector2I(f.Width, f.Height);
            (view.Size, paper.Size, picture.Size) = (size, size, size);
            clock.Position = new Vector3(f.Clock, 0, 0);
            hat.Position = new Vector3(f.Hat.X, 0, f.Hat.Y);
            (camera.Position, camera.RotationDegrees, camera.Fov) = (f.Eye, new Vector3(f.Tilt, 0, 0), f.Fov);
            for (var i = 0; i < 8; i++)
            {
                await parent.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }

            paper.GetTexture().GetImage().SavePng(Path.Combine(folder, $"motiv_{f.Name}.png"));
        }
    }
}
