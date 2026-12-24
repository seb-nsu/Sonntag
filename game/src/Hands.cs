using System;
using System.Linq;
using Godot;

namespace Sonntag;

/// <summary>
/// Die Hand des Fundbeamten über den Ansichten: mit Hörer, Lupe oder Stempel. Mehr ist von ihm nie zu sehen.
/// Jede Haltung ist ein stehendes Bild aus <c>tools/buero/haende.py</c>, das sich als Ganzes bewegt. Klicks gehen hindurch.
/// </summary>
public partial class Hands : Control
{
    // Ausschnitt in Metern und der Punkt darin, an dem das Ding gehalten wird
    private static readonly Vector2 Area = new(0.72f, 1.20f);
    private static readonly Vector2 Pivot = new(0.16f, 0.28f);

    private SubViewport _view = null!;
    private Control _hand = null!;
    private Node _models = null!;
    private Tween? _move;
    private string? _pose;
    private Vector2 _rest;

    /// <summary>Keine Hand im Bild.</summary>
    public bool Empty => !_hand.Visible;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
        _models = Surfaces.Load("res://models/haende.glb");
        _view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        AddChild(_view);
        _view.AddChild(_models);
        _view.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.ClearColor, TonemapMode = Godot.Environment.ToneMapper.Filmic,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.72f, 0.68f), AmbientLightEnergy = 0.45f,
            },
        });
        _view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-48, -38, 0), LightColor = new Color(1, 0.92f, 0.80f), LightEnergy = 0.95f });
        _view.AddChild(new Camera3D
        {
            Projection = Camera3D.ProjectionType.Orthogonal, KeepAspect = Camera3D.KeepAspectEnum.Height, Size = Area.Y, Near = 0.01f, Far = 4,
            Position = new Vector3(Area.X / 2 - Pivot.X, Pivot.Y - Area.Y / 2, 2), Current = true,
        });

        _hand = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        AddChild(_hand);
        for (var i = 0; i < 2; i++)
        {
            // Zuerst der Schatten auf dem Papier, dann die Hand
            _hand.AddChild(new TextureRect
            {
                Texture = _view.GetTexture(), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, MouseFilter = MouseFilterEnum.Ignore,
                SelfModulate = i == 0 ? new Color(0.05f, 0.02f, 0.02f, 0.38f) : Colors.White,
            });
        }
    }

    /// <summary>Die Hand kommt von unten rechts herein und bleibt.</summary>
    /// <param name="at">Wohin der Griff soll, in der Größe des Spiels.</param>
    public void Hold(string pose, Vector2 at, float pixelsPerMetre)
    {
        if (_pose == pose)
        {
            return;
        }

        Take(pose, pixelsPerMetre);
        _hand.Position = at + new Vector2(160, 620);
        _move = CreateTween();
        _move.TweenMethod(Callable.From<Vector2>(To), at + new Vector2(160, 620), at, 0.45).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    public void Release()
    {
        if (_pose is null)
        {
            return;
        }

        _pose = null;
        Leave();
    }

    /// <summary>Setzt einen Stempel. <paramref name="hit"/> läuft in dem Augenblick, in dem er aufs Papier trifft.</summary>
    public void Stamp(Vector2 at, Action hit)
    {
        Take("stempel", 1450);
        _pose = null;
        var above = at + new Vector2(34, -46);
        _move = CreateTween();
        _move.TweenMethod(Callable.From<Vector2>(To), at + new Vector2(200, 640), above, 0.34).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        _move.TweenInterval(0.07);
        _move.TweenMethod(Callable.From<Vector2>(To), above, at, 0.08).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _move.TweenCallback(Callable.From(hit));
        _move.TweenInterval(0.20);
        _move.TweenCallback(Callable.From(Leave));
    }

    private void Take(string pose, float pixelsPerMetre)
    {
        _pose = pose;
        _move?.Kill();
        foreach (var model in _models.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            model.Visible = model.Name == pose;
        }

        // So fein wie das Fenster, und nur ein einziges Bild
        var size = Area * pixelsPerMetre;
        _view.Size = (Vector2I)(size * GetViewport().GetScreenTransform().Scale.Y).Clamp(new Vector2(64, 64), new Vector2(4096, 4096));
        _view.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
        var print = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/druck_fundstueck.gdshader") };
        print.SetShaderParameter("levels", 9);
        print.SetShaderParameter("cell", 2.4f);
        print.SetShaderParameter("line", 0.55f);
        foreach (var (picture, i) in _hand.GetChildren().OfType<TextureRect>().Select((p, i) => (p, i)))
        {
            (picture.Size, picture.Position) = (size, -Pivot * pixelsPerMetre + (i == 0 ? new Vector2(12, 14) : Vector2.Zero));
            picture.Material = i == 1 && Settings.Poster ? print : null;
        }

        _hand.Visible = true;
    }

    private void Leave()
    {
        _move?.Kill();
        _move = CreateTween();
        _move.TweenMethod(Callable.From<Vector2>(To), _rest, _rest + new Vector2(180, 760), 0.32).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _move.TweenCallback(Callable.From(() => _hand.Visible = false));
    }

    private void To(Vector2 at) => _hand.Position = _rest = at;
}
