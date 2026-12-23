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
            card.AddThemeStyleboxOverride("panel", Style.Box(new Color(0.97f, 0.94f, 0.85f), Style.Faded, 10));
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
                BackgroundMode = Environment.BGMode.Color, BackgroundColor = new Color(0.20f, 0.15f, 0.12f),
                AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.72f, 0.68f), AmbientLightEnergy = 0.7f,
            },
        });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 35, 0), LightEnergy = 1.1f });
        view.AddChild(new Camera3D { Position = new Vector3(0, 0, 0.62f), Fov = 40, Current = true });
        _model = Models.Centered(kind);
        _model.RotationDegrees = new Vector3(55, 25, 0);
        view.AddChild(_model);
        var hint = Style.Text(Ui("drehen"), Style.Light, 15);
        hint.MouseFilter = MouseFilterEnum.Ignore;
        hint.SetAnchorsPreset(LayoutPreset.TopWide);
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
