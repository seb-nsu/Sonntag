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
    private Func<string>? _answer;
    private Label _foot = null!;
    private readonly System.Collections.Generic.List<(double At, Func<string> Text)> _talk = [];
    private double _since;
    private double _over = double.PositiveInfinity;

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
        foot.AddChild(_foot = Style.Text(_answer?.Invoke() ?? Ui("telefon_uhr"), _answer is null ? Style.Faded : Style.Stamp));
        foot.AddChild(Style.Button(Ui("waehlen"), Dial, _card is not null, Style.Primary));
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        _since += delta;
        while (_talk.Count > 0 && _talk[0].At <= _since)
        {
            _answer = _talk[0].Text;
            _foot.Text = _answer();
            _talk.RemoveAt(0);
        }

        if (_since > _over)
        {
            // Aufgelegt
            _over = double.PositiveInfinity;
            Office.Hands.Release();
        }
    }

    private Button Choice(string text, bool chosen, Action choose)
    {
        var button = Style.Button(text, () =>
        {
            choose();
            _answer = null;
            _talk.Clear();
            Office.Hands.Release();
            Refresh();
        });
        button.ToggleMode = true;
        button.SetPressedNoSignal(chosen);
        return button;
    }

    private void Dial()
    {
        var problem = Engine.PlaceCall(_person, _intent!.Value, _card!);
        Diary.Write(Engine, "Anruf", $"{Engine.Town.ActorName(_person)}, {_intent}, {_card}, {problem}");
        _answer = () => problem is CallProblem.DayOver or CallProblem.NoCallsLeft or CallProblem.ShiftForbids ? Ui("anruf." + problem) : Ui("keine_karte");
        if (problem == CallProblem.None)
        {
            // Der Untertitel erscheint mit der Stimme, nicht davor. Er entsteht erst beim Zeigen, dann stimmt auch die Sprache.
            var who = Engine.Town.Resident(_person).Key;
            var (greeting, reply) = PhoneLines.For(Engine);
            string Hello() => Ui("zitat", Words.Text($"telefon.{who}.{greeting}"));
            string Said() => $"{Hello()} {Ui("anruf.None")}";
            var (first, second, end) = Office.Audio.Call(who, greeting, reply);
            _answer = () => Ui("anruf_klingelt");
            _talk.Clear();
            _talk.Add((first, Hello));
            if (reply is null)
            {
                _talk.Add((end, () => Ui("anruf_aufgelegt", Hello())));
            }
            else
            {
                _talk.AddRange([(second - 1.2, Said), (second, () => $"{Said()} {Ui("zitat", Words.Text($"telefon.{who}.{reply}"))}")]);
            }

            (_since, _over) = (0, end + 0.4);
            Office.Hands.Hold("hoerer", new Vector2(1045, 425), 1200);
            (_person, _intent, _card) = (0, null, null);
            Office.Save();
        }

        Refresh();
    }
}
