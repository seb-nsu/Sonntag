using System.Linq;
using Godot;
using Sonntag.Core.Loop;

namespace Sonntag;

/// <summary>Sonderschichten nach dem wahren Ende: Aufgabe wählen, dann beginnt ein neuer Sonntag.</summary>
public partial class ShiftsPage : Page
{
    protected override string Title => Ui("schichten");

    /// <summary>Nach dem Abspann gibt es nichts, wohin man schließen könnte.</summary>
    protected override bool CanClose => !Engine.DayOver;

    public override bool Back()
    {
        Office.Show(Engine.DayOver ? Engine.State.Left ? new CreditsPage() : new EveningPage() : new MenuPage());
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        var goals = Engine.Town.Shifts.Where(s => s.Goal is not null).ToList();
        body.AddChild(Style.Text(Ui("schichten_text", $"{goals.Count(s => Engine.State.ShiftsDone.Contains(s.Key))}", $"{goals.Count}"), Style.Faded));
        var list = Style.Column(body);
        foreach (var shift in Engine.Town.Shifts)
        {
            var done = Engine.State.ShiftsDone.Contains(shift.Key);
            var row = new HBoxContainer();
            row.AddThemeConstantOverride("separation", 20);
            list.AddChild(row);
            var start = Style.Button(Words.Text("schicht." + shift.Key), () => Office.StartShift(shift.Key));
            start.CustomMinimumSize = new Vector2(Style.Px(250), 0);
            start.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            row.AddChild(start);
            var text = Style.Text(Words.Text($"schicht.{shift.Key}.text") + (done ? $"  {Ui("schicht_geschafft")}" : ""), done ? Style.Stamp : Style.Ink);
            text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            row.AddChild(text);
        }

        body.AddChild(Style.Button(Ui("schicht_ohne"), () => Office.StartShift(null)));
        body.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));
    }
}
