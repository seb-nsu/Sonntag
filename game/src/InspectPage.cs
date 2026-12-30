using System.Collections.Generic;
using System.Linq;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Clues;

namespace Sonntag;

/// <summary>Lupe: ein Fundstück in Nahaufnahme, daneben seine Spuren.</summary>
public partial class InspectPage(int itemId) : Page
{
    private readonly List<PaperNote> _notes = [];
    private Node3D? _model;
    private System.Func<string>? _news;
    private Control? _threads;

    protected override string Title => Words.Item(Office.OnTable.First(i => i.Loss.Item.Id == itemId).Kind);

    protected override Sheet Sheet => Sheet.Dark;

    protected override bool Headed => false;

    protected override Vector4 Margins => Vector4.Zero;

    protected override void Build(VBoxContainer body)
    {
        IReadOnlyList<ClueCard> cards = [];
        var stray = Engine.InspectStray(itemId);
        var item = stray ?? Engine.Inspect(Engine.TableNow.Items.ToList().FindIndex(i => i.Loss.Item.Id == itemId) + 1, out cards)!;
        Diary.Write(Engine, "Lupe", item.Kind);
        if (cards.Count > 0)
        {
            _news = () => Ui("neue_karten", string.Join(", ", cards.Select(c => Words.Card(c.Id))));
            Office.Save();
        }
        else if (stray is not null)
        {
            _news = () => Ui("harmlos");
            Office.Save();
        }

        var stage = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        body.AddChild(stage);
        var view = CloseUp(item.Kind, out _model);
        Stains.Apply(_model, item);
        Office.Hands.Hold("lupe", new Vector2(985, 700), 1050);
        view.GuiInput += e =>
        {
            if (e is InputEventMouseMotion { ButtonMask: MouseButtonMask.Left } drag)
            {
                Turn(drag.Relative * 0.01f);
            }
        };
        stage.AddChild(view);
        _threads = new Control { MouseFilter = MouseFilterEnum.Ignore };
        _threads.SetAnchorsPreset(LayoutPreset.FullRect);
        _threads.Draw += DrawThreads;
        stage.AddChild(_threads);

        // Die Notizen stehen links und rechts vom Fundstück, jede hängt an einem Faden.
        _notes.Clear();
        var left = Side(0, 0.29f);
        var right = Side(0.71f, 1);
        var label = PaperNote.Create(5, new Color(0.86f, 0.76f, 0.56f), 20, 12);
        var name = new VBoxContainer();
        name.AddChild(Style.Text(Title, size: 23));
        name.AddChild(Style.Text(Ui("gefunden", Clock.Format(item.Loss.Minute)), Style.Faded, 14));
        label.AddChild(name);
        left.AddChild(label);
        for (var i = 0; i < item.Clues.Count; i++)
        {
            var clue = item.Clues[i];
            var note = PaperNote.Create(31 + i * 7 + item.Kind.Length);
            var lines = new VBoxContainer();
            lines.AddChild(Style.Text(Words.Clue(clue), size: 15));
            if (clue.Card is not null)
            {
                lines.AddChild(Style.Text(Ui("hinweis", Words.Card(clue.Card.Id)), Style.Stamp, 14));
            }

            note.AddChild(lines);
            (i % 2 == 0 ? right : left).AddChild(Shifted(note, i));
            _notes.Add(note);
        }

        var foot = Style.Text(_news?.Invoke() ?? Ui("drehen"), _news is null ? new Color(Style.Light, 0.55f) : Style.Light, 14);
        foot.HorizontalAlignment = HorizontalAlignment.Center;
        if (_news is null)
        {
            body.AddChild(foot);
        }
        else
        {
            foot.AddThemeColorOverride("font_color", Style.Ink);
            foot.CustomMinimumSize = new Vector2(Mathf.Min(foot.GetThemeFont("font").GetStringSize(foot.Text, fontSize: Style.Px(14)).X + 8, 900), 0);
            var strip = PaperNote.Create(9, new Color(0.95f, 0.87f, 0.62f), 20, 9);
            strip.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            strip.AddChild(foot);
            body.AddChild(strip);
        }

        VBoxContainer Side(float from, float to)
        {
            var column = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            column.AddThemeConstantOverride("separation", 24);
            stage.AddChild(column);
            (column.AnchorLeft, column.AnchorRight, column.AnchorBottom) = (from, to, 1);
            return column;
        }

        static MarginContainer Shifted(Control note, int i)
        {
            var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
            margin.AddThemeConstantOverride("margin_left", i / 2 % 2 == 0 ? 0 : 30);
            margin.AddThemeConstantOverride("margin_right", i / 2 % 2 == 0 ? 30 : 0);
            margin.AddChild(note);
            return margin;
        }
    }

    private void DrawThreads()
    {
        var center = _threads!.Size / 2;
        foreach (var note in _notes)
        {
            var area = new Rect2(note.GlobalPosition - _threads.GlobalPosition, note.Size);
            var from = new Vector2(area.GetCenter().X < center.X ? area.End.X - 5 : area.Position.X + 5, area.GetCenter().Y);
            var to = center + (from - center) * new Vector2(0.30f, 0.42f);
            var sag = from.Lerp(to, 0.5f) + new Vector2(0, 16);
            var line = Enumerable.Range(0, 17).Select(i => from.Lerp(sag, i / 16f).Lerp(sag.Lerp(to, i / 16f), i / 16f)).ToArray();
            _threads.DrawPolyline(line, new Color(0.78f, 0.24f, 0.18f, 0.9f), 1.6f, true);
            _threads.DrawCircle(from, 4, Style.Stamp);
            _threads.DrawArc(to, 5, 0, Mathf.Tau, 20, new Color(0.95f, 0.90f, 0.78f, 0.9f), 1.6f, true);
        }
    }

    /// <summary>Ein Fundstück freigestellt und beleuchtet.</summary>
    public static SubViewportContainer CloseUp(string kind, out Node3D model)
    {
        // Feineres Raster als im Büro, damit der Aufdruck der Papiere lesbar bleibt
        var print = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/druck_fundstueck.gdshader") };
        print.SetShaderParameter("levels", 9);
        print.SetShaderParameter("cell", 2.4f);
        print.SetShaderParameter("line", 0.55f);
        var frame = new SubViewportContainer { Stretch = true, Material = Settings.Poster ? print : null };
        frame.SetAnchorsPreset(LayoutPreset.FullRect);
        var view = new SubViewport { OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa4X, TransparentBg = true };
        frame.AddChild(view);
        view.AddChild(new WorldEnvironment
        {
            Environment = new Environment
            {
                BackgroundMode = Environment.BGMode.ClearColor, TonemapMode = Environment.ToneMapper.Filmic,
                AmbientLightSource = Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.72f, 0.68f), AmbientLightEnergy = 0.34f,
            },
        });
        view.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-50, 35, 0), LightEnergy = 0.6f });
        view.AddChild(new SpotLight3D { Position = new Vector3(-0.35f, 0.45f, 0.5f), RotationDegrees = new Vector3(-36, -35, 0), LightColor = new Color(1, 0.82f, 0.58f), LightEnergy = 0.8f, SpotRange = 2, SpotAngle = 40 });
        model = Models.Centered(kind);
        model.RotationDegrees = new Vector3(55, 25, 0);
        view.AddChild(model);

        // Kleine Dinge rücken näher heran, große bleiben auch beim Drehen im Bild.
        var part = (MeshInstance3D)model.GetChild(0).GetChild(0);
        var reach = Mathf.Max(part.GetAabb().Size.Length() / 2, 0.09f);
        view.AddChild(new Camera3D { Position = new Vector3(0, 0, reach / Mathf.Sin(Mathf.DegToRad(17))), Fov = 40, Current = true });
        return frame;
    }

    public override void _Process(double delta)
    {
        _threads?.QueueRedraw();
        var stick = new Vector2(Input.GetJoyAxis(0, JoyAxis.RightX), Input.GetJoyAxis(0, JoyAxis.RightY));
        if (stick.Length() > 0.2f)
        {
            Turn(stick * (float)delta * 3);
        }
    }

    public void Turn(Vector2 by)
    {
        _model!.GlobalRotate(Vector3.Up, by.X);
        _model.GlobalRotate(Vector3.Right, by.Y);
    }
}
