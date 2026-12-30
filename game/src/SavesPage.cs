using System.IO;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Loop;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Drei Speicherplätze neben der ersten Datei. Der erste ist die Datei, die es schon immer gab.</summary>
public sealed class SaveSlots(string first)
{
    public const int Count = 3;

    public string PathOf(int slot) => slot == 1 ? first : $"{first[..^".json".Length]}-{slot}.json";

    public bool Used(int slot) => File.Exists(PathOf(slot));

    /// <summary>Die Partie auf einem Platz, ohne sie zu beginnen. Null, wenn er leer oder nicht lesbar ist.</summary>
    public LoopEngine? Peek(int slot, TownState town) => Used(slot) ? SaveGame.Read(town, File.ReadAllText(PathOf(slot))) : null;

    public void Delete(int slot) => File.Delete(PathOf(slot));
}

/// <summary>Speicherplätze: weiterspielen, neu beginnen, löschen. Der laufende wird von selbst gesichert.</summary>
public partial class SavesPage : Page
{
    private int _sure;

    protected override string Title => Ui("plaetze");

    protected override bool Small => true;

    public override bool Back()
    {
        Office.Show(new MenuPage());
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        for (var i = 1; i <= SaveSlots.Count; i++)
        {
            var slot = i;
            var current = slot == Settings.Slot;
            var game = current ? Engine : Office.Slots.Peek(slot, Engine.WholeTown);
            var text = game is not null ? Ui("platz_stand", $"{slot}", $"{game.State.Act}", $"{game.State.Number}", Clock.Format(game.State.Minute))
                : Ui(Office.Slots.Used(slot) ? "platz_unlesbar" : "platz_leer", $"{slot}");
            if (current)
            {
                body.AddChild(Style.Text($"{text}  ·  {Ui("platz_jetzt")}", Style.Stamp));
                continue;
            }

            body.AddChild(Style.Button(text, () => Office.SwitchTo(slot)));
            if (Office.Slots.Used(slot))
            {
                body.AddChild(Style.Narrow(Style.Button(Ui(_sure == slot ? "platz_sicher" : "platz_loeschen", $"{slot}"), () =>
                {
                    if (_sure == slot)
                    {
                        Office.Slots.Delete(slot);
                    }

                    _sure = _sure == slot ? 0 : slot;
                    Refresh();
                }, kind: Style.Strip)));
            }
        }

        body.AddChild(Style.Text(Ui("platz_hinweis"), Style.Faded, 15));
        body.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));
    }
}
