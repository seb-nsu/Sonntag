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
    private System.Func<string>? _answer;
    private string? _fresh;
    private Control? _mark;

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

    protected override Sheet Sheet => Sheet.Book;

    protected override bool Headed => false;

    protected override Vector4 Margins => new(26, 24, 22, 22);

    /// <summary>Die Lücke, in die das nächste Wort kommt: die gewählte, sonst die erste leere.</summary>
    private (string Chain, string Blank)? Target => _picking ?? Engine.Town.Notebook
        .Where(e => !Engine.State.Confirmed.Contains(e.Chain))
        .SelectMany(e => Blanks(e).Where(b => !Engine.Filled(e.Chain).ContainsKey(b)).Select(b => ((string, string)?)(e.Chain, b)))
        .FirstOrDefault();

    private System.Collections.Generic.IEnumerable<string> Blanks(ChainEntry entry) =>
        Regex.Matches(Words.Text(entry.Sentence), @"\[(\w+)\]").Select(m => m.Groups[1].Value);

    protected override void Build(VBoxContainer body)
    {
        var pages = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        pages.AddThemeConstantOverride("separation", 52);
        body.AddChild(pages);
        var left = Style.Column(pages);
        left.AddThemeConstantOverride("separation", 10);

        var hint = Settings.Help ? Hints.For(Engine) : null;

        // Offene Sätze zuerst, sonst wandern neue Fälle immer weiter nach unten.
        foreach (var entry in Engine.Town.Notebook.OrderBy(e => Engine.State.Confirmed.Contains(e.Chain)))
        {
            ShowEntry(left, entry);
            if (hint?.Chain == entry.Chain)
            {
                left.AddChild(Margin(Words.Hint(hint)));
            }
        }

        if (!Engine.State.Refuted.IsEmpty)
        {
            left.AddChild(Style.Text(Ui("ohne_wirkung"), size: 21));
            foreach (var r in Engine.State.Refuted)
            {
                left.AddChild(Style.Text($"{Ui("sonntag", r.Loop.ToString())}, {Words.Call(r.Call)}", Style.Faded, 14));
            }
        }

        var side = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pages.AddChild(side);
        if (_causes is { } chain)
        {
            side.AddChild(Style.Text(Words.Text("kette." + chain), size: 21));
            var events = Style.Column(side);
            foreach (var e in Engine.CausesOf(chain))
            {
                events.AddChild(Style.Text(Words.Event(e), size: 15));
            }

            side.AddChild(Style.Narrow(Style.Button(Ui("zurueck"), () => Back(), kind: Style.Strip)));
            return;
        }

        var top = new HBoxContainer();
        top.AddChild(Style.Text(_answer?.Invoke() ?? Ui("begriff_waehlen"), _answer is null ? Style.Faded : Style.Stamp, 15));
        top.AddChild(new Control { CustomMinimumSize = new Vector2(Style.Px(100), 0) });     // hier hängt das Lesebändchen
        side.AddChild(top);
        var target = Target;
        var words = Style.Column(side);
        var strips = new HFlowContainer();
        strips.AddThemeConstantOverride("h_separation", 11);
        strips.AddThemeConstantOverride("v_separation", 12);
        words.AddChild(strips);
        foreach (var term in Engine.KnownTerms.OrderBy(Words.Term, System.StringComparer.CurrentCulture))
        {
            strips.AddChild(Style.Button(Words.Term(term), () => Fill(target!.Value.Chain, target.Value.Blank, term), target is not null, Style.Strip));
        }
    }

    /// <summary>Randnotiz auf einem eingeklebten Zettel.</summary>
    private static PaperNote Margin(string text)
    {
        var note = PaperNote.Create(17, new Color(0.95f, 0.87f, 0.62f), 16, 9);
        note.AddChild(Style.Text(text, Style.Stamp, 15));
        return note;
    }

    private void ShowEntry(VBoxContainer page, ChainEntry entry)
    {
        var done = Engine.State.Confirmed.Contains(entry.Chain);
        var filled = Engine.Filled(entry.Chain);
        var head = new HBoxContainer();
        head.AddChild(Style.Text(Words.Text("kette." + entry.Chain), size: 21));
        if (done)
        {
            var mark = Style.StampMark(Ui("bestaetigt"));
            head.AddChild(mark);
            if (_fresh == entry.Chain)
            {
                (_fresh, _mark, mark.Modulate) = (null, mark, Colors.Transparent);
            }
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
                    label.AddThemeFontOverride("font", Style.Serif);
                    label.AddThemeFontSizeOverride("font_size", Style.Px(18));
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
            var gap = Style.Button(text, () =>
            {
                (_picking, _answer) = ((entry.Chain, blank), null);
                Refresh();
            }, enabled: !done, kind: Style.Gap);
            gap.ToggleMode = true;
            gap.SetPressedNoSignal(Target == (entry.Chain, blank));
            gapBox.AddChild(gap);
        }

        page.AddChild(sentence);
        if (done)
        {
            page.AddChild(Style.Narrow(Style.Button(Ui("ursachen"), () =>
            {
                (_causes, _answer) = (entry.Chain, null);
                Refresh();
            }, kind: Style.Strip)));
        }

        page.AddChild(new Control { CustomMinimumSize = new Vector2(0, 14) });
    }

    /// <summary>Blättert zum bestätigten Fall, dann setzt der Beamte seinen Stempel darunter.</summary>
    private async void SetStamp()
    {
        for (var i = 0; i < 2; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        if (!IsInstanceValid(this) || !IsInsideTree() || _mark is not { } mark || !IsInstanceValid(mark) || !mark.IsInsideTree())
        {
            return;
        }

        // Erst bis zum Knopf unter dem Satz, dann zurück zum Stempel: So ist der ganze Fall zu sehen.
        var head = mark.GetParent<Control>();
        var last = head.GetParent().GetChild<Control>(head.GetIndex() + 2);
        for (var up = head.GetParent(); up is not null; up = up.GetParent())
        {
            (up as ScrollContainer)?.EnsureControlVisible(last);
            (up as ScrollContainer)?.EnsureControlVisible(mark);
        }

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (!IsInstanceValid(mark) || !mark.IsInsideTree())
        {
            return;
        }

        var audio = Office.Audio;
        Office.Hands.Stamp(mark.GetGlobalRect().GetCenter(), () =>
        {
            audio.Stamp();
            if (IsInstanceValid(mark))
            {
                mark.Modulate = Colors.White;
            }
        });
    }

    private void Fill(string chain, string blank, string term)
    {
        var result = Engine.Fill(chain, blank, term);
        (_picking, _answer) = (null, () => Ui("notiz." + result));
        Office.Save();
        Diary.Write(Engine, "Notizbuch", $"{chain}: {blank} = {term}, {result}");
        if (result == NoteResult.Confirmed)
        {
            if (Engine.ActComplete)
            {
                Office.Audio.Stamp();
                Office.Show(Office.Demo ? new DemoEndPage() : new MessagePage($"akt_{Engine.State.Act}_titel", $"akt_{Engine.State.Act}_text"));
                return;
            }

            _fresh = chain;
            Refresh();
            SetStamp();
            return;
        }

        Office.Audio.Paper();

        Refresh();
    }
}
