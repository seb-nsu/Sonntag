using System.Linq;
using System.Text.RegularExpressions;
using Godot;
using Sonntag.Core.Loop;
using Sonntag.Core.Notebook;

namespace Sonntag;

/// <summary>Notizbuch: Lückensätze, Begriffe, bestätigte Ketten und Anrufe ohne Wirkung.</summary>
public partial class NotebookPage : Page
{
    private (string Chain, string Blank)? _picking;
    private string? _causes;
    private string? _answer;

    protected override string Title => Ui("notizbuch");

    public override bool Back()
    {
        if (_picking is null && _causes is null)
        {
            return false;
        }

        (_picking, _causes) = (null, null);
        Refresh();
        return true;
    }

    protected override void Build(VBoxContainer body)
    {
        if (_answer is not null)
        {
            body.AddChild(Style.Text(_answer, Style.Stamp));
        }

        var page = Style.Column(body);
        if (_picking is { } gap)
        {
            page.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back())));
            page.AddChild(Style.Text(Ui("begriff_waehlen"), Style.Faded));
            var terms = new HFlowContainer();
            foreach (var term in Engine.KnownTerms.OrderBy(Words.Term, System.StringComparer.CurrentCulture))
            {
                terms.AddChild(Style.Button(Words.Term(term), () => Fill(gap.Chain, gap.Blank, term)));
            }

            page.AddChild(terms);
            return;
        }

        if (_causes is { } chain)
        {
            page.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back())));
            page.AddChild(Style.Text(Words.Text("kette." + chain), size: 21));
            foreach (var e in Engine.CausesOf(chain))
            {
                page.AddChild(Style.Text(Words.Event(e)));
            }

            return;
        }

        // Offene Sätze zuerst, sonst wandern neue Fälle immer weiter nach unten.
        foreach (var entry in Engine.Town.Notebook.OrderBy(e => Engine.State.Confirmed.Contains(e.Chain)))
        {
            ShowEntry(page, entry);
        }

        if (!Engine.State.Refuted.IsEmpty)
        {
            page.AddChild(Style.Text(Ui("ohne_wirkung"), size: 21));
            foreach (var r in Engine.State.Refuted)
            {
                page.AddChild(Style.Text($"{Ui("sonntag", r.Loop.ToString())}, {Words.Call(r.Call)}", Style.Faded));
            }
        }
    }

    private void ShowEntry(VBoxContainer page, ChainEntry entry)
    {
        var done = Engine.State.Confirmed.Contains(entry.Chain);
        var filled = Engine.Filled(entry.Chain);
        var head = new HBoxContainer();
        head.AddChild(Style.Text(Words.Text("kette." + entry.Chain), size: 21));
        if (done)
        {
            head.AddChild(Style.StampMark(Ui("bestaetigt")));
        }

        page.AddChild(head);
        var sentence = new HFlowContainer();
        HBoxContainer? gapBox = null;
        foreach (var part in Regex.Split(Words.Text(entry.Sentence), @"(\[\w+\])").Where(p => p.Length > 0))
        {
            if (part[0] != '[')
            {
                // Wort für Wort, damit der Satz zwischen den Lücken umbrechen kann.
                foreach (var word in part.Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                {
                    // Satzzeichen bleiben an ihrer Lücke hängen.
                    var label = new Label { Text = word, SizeFlagsVertical = SizeFlags.ShrinkCenter };
                    (gapBox is not null && word.All(char.IsPunctuation) ? gapBox : (Container)sentence).AddChild(label);
                    gapBox = null;
                }

                continue;
            }

            var blank = part[1..^1];
            var text = filled.TryGetValue(blank, out var term) ? Words.Term(term) : "_________";
            gapBox = new HBoxContainer();
            gapBox.AddThemeConstantOverride("separation", 2);
            sentence.AddChild(gapBox);
            gapBox.AddChild(Style.Button(text, () =>
            {
                (_picking, _answer) = ((entry.Chain, blank), null);
                Refresh();
            }, enabled: !done, kind: Style.Gap));
        }

        page.AddChild(sentence);
        if (done)
        {
            page.AddChild(Style.Narrow(Style.Button(Ui("ursachen"), () =>
            {
                (_causes, _answer) = (entry.Chain, null);
                Refresh();
            })));
        }

        page.AddChild(new HSeparator());
    }

    private void Fill(string chain, string blank, string term)
    {
        var result = Engine.Fill(chain, blank, term);
        (_picking, _answer) = (null, Ui("notiz." + result));
        Office.Save();
        if (result == NoteResult.Confirmed)
        {
            Office.Audio.Stamp();
            if (Engine.ActComplete)
            {
                Office.Show(new MessagePage($"akt_{Engine.State.Act}_titel", $"akt_{Engine.State.Act}_text"));
                return;
            }
        }
        else
        {
            Office.Audio.Paper();
        }

        Refresh();
    }
}
