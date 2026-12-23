using System.Linq;
using Godot;
using Sonntag.Core;

namespace Sonntag;

/// <summary>Karteikasten: Bewohner, Fahrplan, Stadtplan. Alles hier ist von Anfang an offen.</summary>
public partial class IndexPage : Page
{
    private const string Timetable = "fahrplan";
    private const string Map = "stadtplan";
    private string _open = Timetable;

    protected override string Title => Ui("kartei");

    protected override void Build(VBoxContainer body)
    {
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddChild(row);
        var tabs = Style.Column(row, 0.4f);
        tabs.AddChild(Tab(Timetable, Ui(Timetable)));
        tabs.AddChild(Tab(Map, Ui(Map)));
        foreach (var r in Engine.Town.Residents)
        {
            tabs.AddChild(Tab(r.Key, r.Name + (Engine.State.Connections.Contains(r.Id) ? $"\n({Ui("erreichbar")})" : "")));
        }

        var card = Style.Column(row);
        switch (_open)
        {
            case Timetable:
                ShowTimetable(card);
                break;
            case Map:
                ShowMap(card);
                break;
            default:
                ShowPerson(card);
                break;
        }
    }

    private Button Tab(string key, string text)
    {
        var tab = Style.Button(text, () =>
        {
            _open = key;
            Office.Audio.Paper();
            Refresh();
        });
        tab.ToggleMode = true;
        tab.SetPressedNoSignal(_open == key);
        return tab;
    }

    private void ShowTimetable(VBoxContainer card)
    {
        foreach (var line in Engine.Town.Lines)
        {
            card.AddChild(Style.Text(Ui("linie", line.Number, string.Join(" – ", line.Stops.Select(s => Words.Text("ort." + s)))), size: 21));
            card.AddChild(Style.Text(Ui("abfahrten", string.Join("  ", line.Departures.Select(Clock.Format)))));
        }

        foreach (var chain in Engine.Town.Chains.Where(c => c.Own is not null))
        {
            card.AddChild(Style.Text(Ui("zug", Clock.Format(chain.Own!.TrainAt)), size: 21));
        }
    }

    private void ShowMap(VBoxContainer card)
    {
        card.AddChild(new TownMap(Engine.Town, Words) { CustomMinimumSize = new Vector2(0, 330) });
        foreach (var p in Engine.Town.Places)
        {
            foreach (var s in p.Spots)
            {
                var residue = s.Residue is null ? "" : ", " + Words.Text("plan." + s.Residue);
                card.AddChild(Style.Text($"{Words.Text("ort." + p.Key)}: {Words.Text("stelle." + s.Key)}{residue}"));
            }
        }
    }

    private void ShowPerson(VBoxContainer card)
    {
        var person = Engine.Town.Residents.First(r => r.Key == _open);
        var reachable = Engine.State.Connections.Contains(person.Id);
        card.AddChild(Style.Text(person.Name, size: 21));
        card.AddChild(Style.Text(Ui(reachable ? "erreichbar" : "unerreichbar"), Style.Faded, 16));
        foreach (var n in person.Notes)
        {
            card.AddChild(Style.Text(Words.Text("kartei." + n.Key)));
            if (n.Cards.Count > 0)
            {
                card.AddChild(Style.Text(Ui("hinweis", string.Join(", ", n.Cards.Select(Words.Card))), Style.Stamp, 15));
            }
        }
    }
}
