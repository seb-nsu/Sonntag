using System;
using System.Linq;
using Godot;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;

namespace Sonntag;

/// <summary>Telefon: Person, Anliegen, Hinweiskarte, dann Wählen. Die Uhr läuft dabei weiter.</summary>
public partial class PhonePage : Page
{
    private int _person;
    private CallIntent? _intent;
    private string? _card;
    private string? _answer;

    public override bool StopsClock => false;

    protected override string Title => $"{Ui("telefon")}   ({Ui("anrufe", Engine.CallsLeft.ToString())})";

    protected override void Build(VBoxContainer body)
    {
        var reachable = Engine.Town.Residents.Where(r => Engine.State.Connections.Contains(r.Id)).ToList();
        var row = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        body.AddChild(row);

        var who = Style.Column(row);
        who.AddChild(Style.Text($"1.  {Ui("person")}", size: 21));
        foreach (var r in reachable)
        {
            who.AddChild(Choice(r.Name, _person == r.Id, () => (_person, _card) = (r.Id, null)));
        }

        if (reachable.Count == 0)
        {
            who.AddChild(Style.Text(Ui("niemand")));
        }

        row.AddChild(new VSeparator());
        var why = Style.Column(row, 0.7f);
        why.AddChild(Style.Text($"2.  {Ui("anliegen")}", size: 21));
        foreach (var intent in Enum.GetValues<CallIntent>().Where(i => i != CallIntent.Connect || Engine.State.Act > 1))
        {
            why.AddChild(Choice(Words.Text("anliegen." + intent), _intent == intent, () => (_intent, _card) = (intent, null)));
        }

        row.AddChild(new VSeparator());
        var what = Style.Column(row);
        what.AddChild(Style.Text($"3.  {Ui("karte")}", size: 21));
        if (_person != 0 && _intent is { } chosen)
        {
            var cards = CallValidator.CardsFor(Engine.Town, Engine.State, _person)
                .Where(c => ClueCard.Parse(c).Kind == ClueCard.NeededFor(chosen))
                .Where(c => chosen != CallIntent.Connect || Engine.Town.Residents.Any(r => r.Id != _person && r.Key == ClueCard.Parse(c).Value)).ToList();
            foreach (var c in cards)
            {
                what.AddChild(Choice(Words.Card(c), _card == c, () => _card = c));
            }

            if (cards.Count == 0)
            {
                what.AddChild(Style.Text(Ui("keine_karte")));
            }
        }

        body.AddChild(new HSeparator());
        var foot = new HBoxContainer();
        body.AddChild(foot);
        foot.AddChild(Style.Text(_answer ?? Ui("telefon_uhr"), _answer is null ? Style.Faded : Style.Stamp));
        foot.AddChild(Style.Button(Ui("waehlen"), Dial, _card is not null, Style.Primary));
    }

    private Button Choice(string text, bool chosen, Action choose)
    {
        var button = Style.Button(text, () =>
        {
            choose();
            _answer = null;
            Refresh();
        });
        button.ToggleMode = true;
        button.SetPressedNoSignal(chosen);
        return button;
    }

    private void Dial()
    {
        var problem = Engine.PlaceCall(_person, _intent!.Value, _card!);
        _answer = problem is CallProblem.None or CallProblem.DayOver or CallProblem.NoCallsLeft
            ? Ui("anruf." + problem, Engine.Town.Resident(_person).Name)
            : Ui("keine_karte");
        if (problem == CallProblem.None)
        {
            Office.Audio.Call(_person);
            (_person, _intent, _card) = (0, null, null);
            Office.Save();
        }

        Refresh();
    }
}
