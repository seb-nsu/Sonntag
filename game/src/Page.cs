using System;
using System.Linq;
using Godot;
using Sonntag.Core.Loop;
using Sonntag.Core.Text;

namespace Sonntag;

/// <summary>Eine Ansicht über dem Tisch: Überschrift, Inhalt, Schließen. Baut ihren Inhalt nach jeder Änderung neu.</summary>
public abstract partial class Page : PanelContainer
{
    protected Office Office { get; private set; } = null!;
    protected LoopEngine Engine => Office.Engine;
    protected Wording Words => Office.Words;

    /// <summary>Beim Untersuchen und Nachlesen steht die Uhr, beim Telefonieren nicht.</summary>
    public virtual bool StopsClock => true;

    /// <summary>Lässt sich mit „Schließen“ verlassen.</summary>
    protected virtual bool CanClose => true;

    public virtual bool Closes => CanClose;

    /// <summary>Kurze Nachricht: ein Blatt in der Mitte statt einer ganzen Seite.</summary>
    protected virtual bool Small => false;

    protected abstract string Title { get; }

    protected abstract void Build(VBoxContainer body);

    /// <summary>Ein Schritt zurück innerhalb der Ansicht. False, wenn es keinen gibt.</summary>
    public virtual bool Back() => false;

    protected string Ui(string key, params string[] args) => Words.Text("ui." + key, args);

    /// <summary>Worauf die Ansicht steht.</summary>
    protected virtual Sheet Sheet => Small ? Sheet.Slip : Sheet.Form;

    /// <summary>Teil der Ansicht, den das Blatt einnimmt.</summary>
    protected virtual Rect2 SheetArea => new(Vector2.Zero, Size);

    /// <summary>Überschrift mit Linie. Heft, Karteikarte und Lupe setzen ihre eigene.</summary>
    protected virtual bool Headed => true;

    /// <summary>Abstand des Inhalts zum Rand: links, oben, rechts, unten.</summary>
    protected virtual Vector4 Margins => Small ? new(40, 36, 40, 38) : new(46, 38, 46, 38);

    /// <summary>Das Büro dahinter wird dunkel, dann liegt das Blatt oben auf dem Tisch.</summary>
    public override void _Draw()
    {
        DrawRect(new Rect2(-GlobalPosition, GetViewportRect().Size), new Color(0.05f, 0.03f, 0.03f, Sheet == Sheet.Dark ? 0.82f : 0.5f));
        DrawSetTransform(SheetArea.Position);
        PaperArt.Draw(this, Sheet, SheetArea.Size);
        DrawSetTransform(Vector2.Zero);
    }

    public void Open(Office office)
    {
        Office = office;
        if (Small)
        {
            SetAnchorsPreset(LayoutPreset.Center);
            (OffsetLeft, OffsetTop, OffsetRight, OffsetBottom) = (0, 0, 0, 0);
            (GrowHorizontal, GrowVertical, CustomMinimumSize) = (GrowDirection.Both, GrowDirection.Both, new Vector2(720, 0));
        }
        else
        {
            SetAnchorsPreset(LayoutPreset.FullRect);
            (OffsetLeft, OffsetTop, OffsetRight, OffsetBottom) = (70, 60, -70, -76);
        }

        Refresh();
    }

    public void Refresh()
    {
        // Der Fokus bleibt an derselben Stelle, auch wenn die Knöpfe neu entstehen.
        var before = Buttons();
        var index = Array.FindIndex(before, b => b.HasFocus());
        var scrolled = Scrolls().Select(s => s.ScrollVertical).ToArray();
        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }

        var margin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_left", (int)Margins.X);
        margin.AddThemeConstantOverride("margin_top", (int)Margins.Y);
        margin.AddThemeConstantOverride("margin_right", (int)Margins.Z);
        margin.AddThemeConstantOverride("margin_bottom", (int)Margins.W);
        AddChild(margin);
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        margin.AddChild(body);
        if (Headed)
        {
            body.AddChild(Style.Text(Title, size: 25));
            body.AddChild(new HSeparator());
        }

        Build(body);

        if (CanClose)
        {
            // Rotes Lesebändchen, das oben aus dem Blatt hängt. Es kommt zuletzt, damit der Inhalt ihm keine Klicks wegnimmt.
            var edge = new Control { MouseFilter = MouseFilterEnum.Ignore };
            AddChild(edge);
            var ribbon = Style.Button(Ui("schliessen"), Office.ClosePage, kind: Style.Ribbon);
            edge.AddChild(ribbon);
            ribbon.ZIndex = 1;
            ribbon.SetAnchorsPreset(LayoutPreset.TopRight);
            ribbon.GrowHorizontal = GrowDirection.Begin;
            (ribbon.OffsetRight, ribbon.OffsetLeft, ribbon.OffsetTop, ribbon.OffsetBottom) = (-34, -34, -16, -16);
        }

        var now = Buttons();
        if (now.Length > 0)
        {
            var target = index >= 0 ? Math.Min(index, now.Length - 1) : 0;
            now[target].GrabFocus();
            KeepInView(now[target], index >= 0 ? scrolled : []);
        }
    }

    /// <summary>Stellt die Rollposition wieder her. Das geht erst, wenn der neue Inhalt seine Größe kennt.</summary>
    private async void KeepInView(Button focus, int[] scrolled)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(this) || !IsInstanceValid(focus) || focus.IsQueuedForDeletion())
        {
            return;
        }

        foreach (var (scroll, value) in Scrolls().Zip(scrolled))
        {
            scroll.ScrollVertical = value;
        }

        Scrolls().FirstOrDefault(s => s.IsAncestorOf(focus))?.EnsureControlVisible(focus);
    }

    private ScrollContainer[] Scrolls() => [.. FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>()];

    private Button[] Buttons() =>
        [.. FindChildren("*", "Button", true, false).OfType<Button>().Where(b => !b.Disabled && b.IsVisibleInTree())];
}
