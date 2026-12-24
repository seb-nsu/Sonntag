using System.Linq;
using Godot;
using Sonntag.Core;

namespace Sonntag;

/// <summary>Karteikasten: Bewohner, Fahrplan, Stadtplan. Alles hier ist von Anfang an offen.</summary>
public partial class IndexPage : Page
{
    private const string Timetable = "fahrplan";
    private const string Map = "stadtplan";
    private const int TabWidth = 238;
    private string _open = Timetable;

    protected override string Title => _open is Timetable or Map ? Ui(_open) : Engine.Town.Residents.First(r => r.Key == _open).Name;

    protected override Sheet Sheet => Sheet.Card;

    protected override Rect2 SheetArea => new(TabWidth - 5, 0, Size.X - TabWidth + 5, Size.Y);

    protected override bool Headed => false;

    protected override Vector4 Margins => new(0, 18, 26, 40);

    protected override void Build(VBoxContainer body)
    {
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddChild(row);
        row.AddThemeConstantOverride("separation", 26);
        var tabs = Style.Column(row);
        tabs.AddThemeConstantOverride("separation", 3);
        var side = (ScrollContainer)tabs.GetParent().GetParent();
        (side.SizeFlagsHorizontal, side.CustomMinimumSize) = (SizeFlags.Fill, new Vector2(TabWidth, 0));
        tabs.AddChild(Tab(Timetable, Ui(Timetable)));
        tabs.AddChild(Tab(Map, Ui(Map)));
        foreach (var r in Engine.Town.Residents)
        {
            tabs.AddChild(Tab(r.Key, r.Name + (Engine.State.Connections.Contains(r.Id) ? $"\n({Ui("erreichbar")})" : "")));
        }

        var sheet = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        sheet.AddThemeConstantOverride("separation", 32);
        row.AddChild(sheet);
        sheet.AddChild(Style.Text(Title, size: 25));
        var card = Style.Column(sheet);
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
        }, kind: Style.Tab);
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
