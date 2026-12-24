using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Godot;
using Sonntag.Core;

namespace Sonntag;

/// <summary>
/// Spielt das kurze Video für die Steam-Seite vor. Aufnehmen mit <c>tools/steam/film.sh</c>, Godot schreibt dann Bild für Bild mit Ton.
/// Alles darin geschieht wirklich im Spiel, nur zwischen den Tafeln wird gesprungen.
/// </summary>
public partial class TestRun
{
    private const int FilmFrames = 30;
    private ColorRect _card = null!;
    private Label _cardText = null!;

    private string T(string key) => _office.Words.Text(key);

    private async Task Film()
    {
        var english = OS.GetCmdlineUserArgs().Contains("--englisch");
        Settings.Language = english ? "en" : "de";
        Settings.Help = false;
        var layer = new CanvasLayer { Layer = 10 };
        AddChild(layer);
        layer.AddChild(_card = new ColorRect { Color = new Color(0.055f, 0.035f, 0.045f), MouseFilter = Control.MouseFilterEnum.Ignore });
        _card.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _card.AddChild(_cardText = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
        _cardText.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _cardText.AddThemeFontOverride("font", Style.SerifBold);
        _cardText.AddThemeFontSizeOverride("font_size", 44);
        _cardText.AddThemeColorOverride("font_color", new Color(0.97f, 0.90f, 0.74f));
        _office.Redraw();
        _office.ClosePage();

        // Erster Sonntag: Der Tisch füllt sich, die Armbanduhr kommt unter die Lupe
        await Card(english ? "Whatever the town loses today\nlands on your table." : "Auf deinem Tisch landet,\nwas die Stadt heute verliert.", 2.4);
        await Run("07:00", "09:20", 4.2);
        await Seconds(0.5);
        await Press(_office.Words.Item("uhr"));
        await Seconds(0.8);
        for (var i = 0; i < 75; i++)
        {
            (_office.Page as InspectPage)?.Turn(new Vector2(i is < 19 or > 56 ? 0.011f : -0.011f, i < 38 ? -0.005f : 0.005f));
            await Frames(1);
        }

        await Photo("film-lupe");
        await Seconds(0.6);

        // Den Rest des Tages lernt der Beamte hinter der Tafel
        await Card(english ? "Your phone reaches the people\nwhose things have been here." : "Dein Telefon erreicht die Menschen,\nderen Dinge schon hier lagen.", 2.4, () =>
        {
            _office.ClosePage();
            _office.JumpTo(Clock.Parse("16:20"));
            LookAtAll();
            _office.NextLoop();
        });
        await Press(T("ui.telefon"));
        await Seconds(0.5);
        await Press("Heinrich Brandt");
        await Seconds(0.35);
        await Press(T("anliegen.Warn"));
        await Seconds(0.35);
        await Press(_office.Words.Card("ort:stadtpark"));
        await Seconds(0.45);
        await Press(T("ui.waehlen"));
        await Seconds(0.9);

        // Das Klingeln wird gekürzt, film.sh schneidet das Stück heraus
        var cut = Godot.Engine.GetProcessFrames();
        await Seconds(2.6);
        GD.Print($"SCHNITT {cut / (double)FilmFrames:0.000} {Godot.Engine.GetProcessFrames() / (double)FilmFrames:0.000}".Replace(',', '.'));
        await Seconds(6.1);
        await Photo("film-telefon");

        await Card(english ? "One call, and the day\ntakes a different turn." : "Ein Anruf, und der Tag\nnimmt einen anderen Lauf.", 2.4, () =>
        {
            _office.ClosePage();
            _office.JumpTo(Clock.Parse("08:20"));
            LookAtAll();
        });
        await Press(T("ui.notizbuch"));
        var entry = _office.Engine.Entry("nasse-uhr")!;
        await Seconds(0.4);
        foreach (var term in Regex.Matches(T(entry.Sentence), @"\[(\w+)\]").Select(m => _office.Words.Term(entry.Blanks[m.Groups[1].Value])).ToList())
        {
            await Press(term, last: true);
            await Seconds(0.36);
        }

        await Seconds(0.26);
        await Photo("film-stempel");
        await Seconds(1.74);

        await Card(english ? "At four o’clock\nthe bridge breaks." : "Um vier Uhr\nbricht die Brücke.", 2.2, () =>
        {
            _office.ClosePage();
            _office.JumpTo(Clock.Parse("15:54"));
        });
        await Run("15:54", "16:00", 2.0);
        await Seconds(2.8);

        await Card(english ? "And then it is\nthe same Sunday again." : "Und dann beginnt\nderselbe Sonntag von vorn.", 2.6, () =>
        {
            _office.JumpTo(Clock.Parse("16:20"));
            _office.NextLoop();
        });
        await Run("07:00", "07:20", 1.6);

        if (_pictures is not null)
        {
            // Nur Fotos, kein Video
            _office.Leave();
            return;
        }

        // Schlussbild mit Schriftzug
        var picture = OS.GetCmdlineUserArgs().First(a => a.StartsWith("--schlussbild="))["--schlussbild=".Length..];
        var end = new TextureRect { Texture = ImageTexture.CreateFromImage(Image.LoadFromFile(picture)), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        end.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(end);
        end.Modulate = Colors.Transparent;
        CreateTween().TweenProperty(end, "modulate", Colors.White, 0.4);
        _office.Audio.Stamp();
        await Seconds(4.2);
        _office.Leave();

        void LookAtAll()
        {
            for (var i = 1; i <= _office.Engine.TableNow.Items.Count; i++)
            {
                _office.Engine.Inspect(i, out _);
            }

            foreach (var stray in _office.Engine.StraysNow)
            {
                _office.Engine.InspectStray(stray.Id);
            }
        }
    }

    /// <summary>Tafel mit Text. Was dahinter geschehen soll, passiert, solange sie alles verdeckt.</summary>
    private async Task Card(string text, double seconds, Action? behind = null)
    {
        _cardText.Text = text;
        var fade = CreateTween();
        fade.TweenProperty(_card, "modulate:a", 1.0, _card.Modulate.A < 1 ? 0.25 : 0.01);
        await Seconds(0.3);
        behind?.Invoke();
        await Seconds(seconds - 0.6);
        CreateTween().TweenProperty(_card, "modulate:a", 0.0, 0.3);
        await Seconds(0.3);
    }

    /// <summary>Lässt die Uhr in dieser Zeit von einer Uhrzeit zur anderen laufen.</summary>
    private async Task Run(string from, string to, double seconds)
    {
        var (a, b) = (Clock.Parse(from), Clock.Parse(to));
        var frames = (int)(seconds * FilmFrames);
        for (var i = 1; i <= frames; i++)
        {
            var minute = a + (b - a) * i / frames;
            if (minute > _office.Engine.State.Minute)
            {
                _office.JumpTo(minute);
            }

            await Frames(1);
        }
    }
}
