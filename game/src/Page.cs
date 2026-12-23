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

    protected abstract string Title { get; }

    protected abstract void Build(VBoxContainer body);

    /// <summary>Ein Schritt zurück innerhalb der Ansicht. False, wenn es keinen gibt.</summary>
    public virtual bool Back() => false;

    protected string Ui(string key, params string[] args) => Words.Text("ui." + key, args);

    public void Open(Office office)
    {
        Office = office;
        SetAnchorsPreset(LayoutPreset.FullRect);
        (OffsetLeft, OffsetTop, OffsetRight, OffsetBottom) = (70, 62, -70, -84);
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

        var body = new VBoxContainer();
        AddChild(body);
        var head = new HBoxContainer();
        head.AddChild(Style.Text(Title, size: 27));
        if (CanClose)
        {
            head.AddChild(Style.Button(Ui("schliessen"), Office.ClosePage));
        }

        body.AddChild(head);
        body.AddChild(new HSeparator());
        Build(body);
        var now = Buttons();
        if (now.Length > 0)
        {
            var target = index >= 0 ? Math.Min(index, now.Length - 1) : Math.Min(CanClose ? 1 : 0, now.Length - 1);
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
