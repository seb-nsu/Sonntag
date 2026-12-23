using System.Linq;
using Godot;
using Sonntag.Core;

namespace Sonntag;

/// <summary>Lupe: ein Fundstück in Nahaufnahme, daneben seine Spuren.</summary>
public partial class InspectPage(int number) : Page
{
    private Node3D? _model;
    private string? _news;

    protected override string Title => Words.Item(Engine.TableNow.Items[number - 1].Kind);

    protected override void Build(VBoxContainer body)
    {
        var item = Engine.Inspect(number, out var cards)!;
        if (cards.Count > 0)
        {
            _news = Ui("neue_karten", string.Join(", ", cards.Select(c => Words.Card(c.Id))));
            Office.Save();
        }

        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddChild(row);
        row.AddChild(CloseUp(item.Kind));
        var list = Style.Column(row);
        list.AddChild(Style.Text(Ui("gefunden", Clock.Format(item.Loss.Minute)), Style.Faded));
        foreach (var clue in item.Clues)
        {
            var card = new PanelContainer();
            card.AddThemeStyleboxOverride("panel", Style.IndexCard(clue.Card is null ? Style.Brass : Style.Stamp));
            var lines = new VBoxContainer();
            lines.AddChild(Style.Text(Words.Clue(clue)));
            if (clue.Card is not null)
            {
                lines.AddChild(Style.Text(Ui("hinweis", Words.Card(clue.Card.Id)), Style.Stamp, 15));
            }

            card.AddChild(lines);
            list.AddChild(card);
        }

        if (_news is not null)
        {
            list.AddChild(Style.Text(_news, Style.Stamp));
        }
    }

    private SubViewportContainer CloseUp(string kind)
    {
        var frame = new SubViewportContainer
        {
            Stretch = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.1f,
        };
        var view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X };
        frame.AddChild(view);
        view.AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color(0.12f, 0.17f, 0.15f), TonemapMode = Environment.ToneMapper.Filmic,
                AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.72f, 0.68f), AmbientLightEnergy = 0.7f,
            },
        });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 35, 0), LightEnergy = 1.1f });
        view.AddChild(new Camera3D { Position = new Vector3(0, 0, 0.62f), Fov = 40, Current = true });
        view.AddChild(new SpotLight3D { Position = new Vector3(-0.35f, 0.45f, 0.5f), RotationDegrees = new Vector3(-36, -35, 0), LightColor = new Color(1, 0.82f, 0.58f), LightEnergy = 2.2f, SpotRange = 2, SpotAngle = 32 });
        var mat = Models.Box(view, new(3, 3, 0.02f), new(0.20f, 0.31f, 0.27f), new(0, 0, -0.42f), Surface.Felt);
        mat.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        _model = Models.Centered(kind);
        _model.RotationDegrees = new Vector3(55, 25, 0);
        view.AddChild(_model);
        var hint = Style.Text(Ui("drehen"), Style.Light, 15);
        hint.MouseFilter = MouseFilterEnum.Ignore;
        hint.SetAnchorsPreset(LayoutPreset.TopWide);
        (hint.OffsetLeft, hint.OffsetTop) = (14, 10);
        view.AddChild(hint);
        frame.GuiInput += e =>
        {
            if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } drag)
            {
                Turn(drag.Relative * 0.01f);
            }
        };
        return frame;
    }

    public override void _Process(double delta)
    {
        var stick = new Vector2(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY));
        if (stick.Length() > 0.2f)
        {
            Turn(stick * (float)delta * 3);
        }
    }

    private void Turn(Vector2 by)
    {
        _model!.GlobalRotate(Vector3.Up, by.X);
        _model.GlobalRotate(Vector3.Right, by.Y);
    }
}
