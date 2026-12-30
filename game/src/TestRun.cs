using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Calls;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;

namespace Sonntag;

/// <summary>
/// Automatischer Lauf für CI und Bildprüfung. Bedient das Spiel mit echten Maus-, Tasten- und Gamepad-Ereignissen und lässt den echten Spielstand in Ruhe.
/// Nach <c>--</c>: --klick-test spielt Akt 1 bis 3 über die Oberfläche (Rückgabe 1 bei einem Fehler), mit --bilder=ordner entstehen dabei Bilder, mit --nur=schicht,spanisch nur die mit diesen Namen.
/// --fundstuecke --bilder=ordner zeigt nur alle Fundstücke auf einem Bild. --erfolgsbilder --bilder=ordner malt die Bilder der Erfolge für Steam. --schrift=2 spielt mit sehr großer Schrift. --tempo misst die Bildrate mit vollem Tisch.
/// </summary>
public partial class TestRun : Node
{
    private Office _office = null!;
    private string? _pictures;
    private int _picture;
    private readonly HashSet<string> _heard = [];

    public static TestRun? FromCommandLine()
    {
        var args = OS.GetCmdlineUserArgs();
        return args.Contains("--klick-test") || args.Contains("--fundstuecke") || args.Contains("--erfolgsbilder") || args.Contains("--titelbild") || args.Contains("--film") || args.Contains("--tempo")
            ? new TestRun { _pictures = args.FirstOrDefault(a => a.StartsWith("--bilder="))?["--bilder=".Length..] }
            : null;
    }

    public async void Start(Office office)
    {
        _office = office;
        try
        {
            Settings.Language = "de";
            if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--schrift=")) is { } size)
            {
                Settings.TextSize = int.Parse(size["--schrift=".Length..]);
                _office.ApplyTextSize();
            }

            _office.Redraw();
            _office.Page?.Refresh();     // auf einem englischen Rechner steht die erste Seite schon auf Englisch da
            await Frames(3);
            if (OS.GetCmdlineUserArgs().Contains("--fundstuecke"))
            {
                await ShowItems();
                return;
            }

            if (OS.GetCmdlineUserArgs().Contains("--erfolgsbilder"))
            {
                await DrawAwards();
                return;
            }

            if (OS.GetCmdlineUserArgs().Contains("--film"))
            {
                await Film();
                return;
            }

            if (OS.GetCmdlineUserArgs().Contains("--titelbild"))
            {
                await StoreArt.Draw(this, _pictures!);
                _office.Leave();
                return;
            }

            if (OS.GetCmdlineUserArgs().Contains("--tempo"))
            {
                await Measure();
                return;
            }

            // Gezeichnet wird nur für die Bilder. Ohne Grafikkarte dauert jedes gezeichnete Bild fast eine Sekunde. Mit GPU-Partikeln ginge das nicht.
            RenderingServer.RenderLoopEnabled = _pictures is null;
            Godot.Engine.MaxFps = _pictures is null ? 0 : 60;
            await Play();
            GD.Print($"Klick-Test bestanden: {_office.Engine.State.Number} Sonntage, alle Ketten bestätigt");
            _office.Leave();
        }
        catch (Exception e)
        {
            await Photo("fehler");
            GD.Print($"Klick-Test FEHLER: {e.Message}\n{e.StackTrace}");
            _office.Leave(1);
        }
    }

    private async Task ShowItems()
    {
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        layer.AddChild(new ColorRect { Color = new Color(0.10f, 0.11f, 0.10f), Size = new Vector2(1280, 720) });
        var i = 0;
        foreach (var kind in Models.Kinds)
        {
            var view = InspectPage.CloseUp(kind, out _);
            layer.AddChild(view);
            view.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            (view.Position, view.Size) = (new Vector2(i % 8 * 160, i / 8 * 144), new Vector2(160, 144));
            i++;
        }

        await Frames(20);
        await Photo("fundstuecke");
        _office.Leave();
    }

    /// <summary>Welches Fundstück für welchen Erfolg steht.</summary>
    private static readonly Dictionary<string, string> AwardItems = new()
    {
        ["erster_satz"] = "abholschein", ["trocken"] = "uhr", ["morgen"] = "werkzeugrolle", ["mittag"] = "taktstock", ["fundbuero"] = "regenschirm", ["nochmal"] = "thermosbecher",
        ["gut_gemeint"] = "wimpelkette", ["niemand_drauf"] = "muetze", ["bruecke_haelt"] = "bild", ["fest"] = "mundharmonika", ["fuenf_anrufe"] = "holzpferd", ["abfahrt"] = "fahrkarte", ["ueberstunden"] = "teedose",
    };

    /// <summary>Je Erfolg ein Bild mit 256 Punkten Kantenlänge und eine graue Fassung für „noch nicht erreicht“.</summary>
    private async Task DrawAwards()
    {
        const int Edge = 256;
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        layer.AddChild(new ColorRect { Color = Style.Stamp, Size = new Vector2(Edge, Edge) });
        layer.AddChild(new ColorRect { Color = new Color(0.90f, 0.87f, 0.73f), Position = new Vector2(10, 10), Size = new Vector2(Edge - 20, Edge - 20) });
        foreach (var key in Awards.All)
        {
            var view = InspectPage.CloseUp(AwardItems[key], out _);
            layer.AddChild(view);
            view.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            (view.Position, view.Size) = (new Vector2(12, 12), new Vector2(Edge - 24, Edge - 24));
            await Frames(12);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            var image = GetViewport().GetTexture().GetImage().GetRegion(new Rect2I(0, 0, Edge, Edge));
            image.SavePng(System.IO.Path.Combine(_pictures!, $"{key.ToUpperInvariant()}_ACHIEVED.png"));
            image.Convert(Image.Format.L8);
            image.Convert(Image.Format.Rgb8);
            image.AdjustBcs(0.75f, 0.7f, 1);
            image.SavePng(System.IO.Path.Combine(_pictures!, $"{key.ToUpperInvariant()}_UNACHIEVED.png"));
            view.QueueFree();
        }

        _office.Leave();
    }

    /// <summary>Bilder je Sekunde ohne Bremse durch den Bildschirm, dazu der langsamste Wert aus 100 Bildern.</summary>
    private async Task Measure()
    {
        await Press("Weiter");
        while (_office.Engine.State.Minute < Clock.Parse("12:00"))
        {
            await Forward();
        }

        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
        GD.Print($"Tempo auf {RenderingServer.GetVideoAdapterName()}, {GetWindow().Size.X} x {GetWindow().Size.Y}");
        foreach (var poster in new[] { true, false })
        {
            Settings.Poster = poster;
            _office.Redraw();
            await Time($"Tisch, Plakat-Look {(poster ? "an" : "aus")}");
            await Press("Thermosbecher");
            await Time($"Lupe, Plakat-Look {(poster ? "an" : "aus")}");
            await Press("Schließen");
            await Press("Notizbuch");
            await Time($"Notizbuch, Plakat-Look {(poster ? "an" : "aus")}");
            await Press("Schließen");
        }

        _office.Leave();

        async Task Time(string what)
        {
            await Frames(30);
            var times = new List<double>();
            var from = Godot.Time.GetTicksUsec();
            while (times.Sum() < 3_000_000)
            {
                await Frames(1);
                var now = Godot.Time.GetTicksUsec();
                times.Add(now - from);
                from = now;
            }

            GD.Print($"  {what}: {1e6 / times.Average():0} Bilder je Sekunde, langsamstes Hundertstel {1e6 / times.Order().ElementAt(times.Count * 99 / 100):0}");
        }
    }

    private async Task Play()
    {
        Check(Enumerable.Range(1, 5).All(n => "ab".All(v => ResourceLoader.Exists($"res://music/besetzung_{n}_{v}.ogg"))), "Für jede Besetzung gibt es zwei Stücke");
        var lines = _office.Engine.WholeTown.Residents.SelectMany(r => PhoneLines.All.Select(l => $"{r.Key}_{l.ToLowerInvariant()}")).ToList();
        var missing = new[] { "de", "en" }.SelectMany(l => lines.Select(n => $"res://voice/{l}/{n}.ogg")).Where(f => !ResourceLoader.Exists(f)).ToList();
        Check(missing.Count == 0, $"Jede Person hat alle Telefonsätze, es fehlt: {string.Join(", ", missing)}");
        await Photo("anfang");
        await Press("Weiter");
        Check(Visible("Noch liegt hier nichts"), "Der Merkzettel erklärt den Anfang");
        Check(_office.FindChildren("*", "Label", true, false).OfType<Label>().First(l => l.Text.StartsWith("Noch liegt")).Size.Y < 200, "Der Merkzettel ist ein kleiner Zettel");
        await Photo("merkzettel");

        // Erster Sonntag: nur zusehen und alles untersuchen.
        foreach (var name in new[] { "Armbanduhr", "Thermosbecher", "Fahrschein", "Terminkarte", "Papierkrone", "Werkzeugrolle", "Abholschein" })
        {
            await Forward();
            await Press(name);
            await Photo("lupe-" + name.ToLowerInvariant());
            var minute = _office.Engine.State.Minute;
            await Frames(20);
            Check(_office.Engine.State.Minute == minute, "Beim Untersuchen steht die Uhr");
            await Press("Schließen");
        }

        Check(Buttons().OfType<PaperButton>().Count(b => b.Ticked) == _office.OnTable.Count, "Alles Untersuchte trägt einen Haken");
        await Photo("tisch");

        // Das Telefon auf dem Schreibtisch geht auch direkt
        foreach (var down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton { Position = new Vector2(127, 367), GlobalPosition = new Vector2(127, 367), ButtonIndex = MouseButton.Left, Pressed = down }, true);
        }

        await Frames(3);
        Check(Buttons().Any(b => b.Text == "Schließen"), "Ein Klick auf das Telefon öffnet es");
        await Press("Schließen");
        await Press("Kartei");
        await Press("Stadtplan");
        await Photo("stadtplan");
        await Press("Rosa Fink");
        await Photo("kartei");
        await Press("Zeitleiste");
        Check(!_office.Engine.TimelineOpen, "Zeitleiste ist am ersten Sonntag zu");
        await Key(Godot.Key.Escape);
        Check(_office.Page is null, "Escape schließt");
        await Forward();
        await Photo("bruch");
        await Forward();
        await Photo("abend");
        await Press("Den Sonntag neu beginnen");

        // Zweiter Sonntag: ein Anruf, mit dem Bello sein Halsband verliert.
        await Pad(JoyButton.X);
        Check(_office.Page is PhonePage, "X öffnet das Telefon");
        await Press("Heinrich Brandt");
        await Press("Warnen");
        await Press("Stadtpark");
        await Photo("telefon");
        await Press("Wählen");
        Check(_office.Engine.State.Calls.Length == 1, "Der Anruf ist geführt");
        for (var end = Time.GetTicksMsec() + 20000; Time.GetTicksMsec() < end && _office.FindChildren("*", "Label", true, false).OfType<Label>().All(l => l.Text.Split('„').Length < 3);)
        {
            await Frames(1);
        }

        Check(_office.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.Text.Split('„').Length == 3), "Der Untertitel zeigt Begrüßung und Antwort");
        await Photo("telefonat");
        await Pad(JoyButton.B);
        Check(_office.Page is null, "B schließt");
        await Press("Kartei");
        await Pad(JoyButton.DpadDown);
        await Pad(JoyButton.A);
        Check(GetViewport().GuiGetFocusOwner() is Button { Text: "Stadtplan", ButtonPressed: true }, "Steuerkreuz und A wählen aus");
        await Pad(JoyButton.B);
        await Forward();
        await Press("Hundehalsband");
        await Seconds(0.6);
        await Photo("lupe-halsband");
        await Press("Schließen");
        await Key(Godot.Key.Space);
        var stopped = _office.Engine.State.Minute;
        await Frames(30);
        Check(_office.Engine.State.Minute == stopped, "Leertaste hält die Uhr an");

        await Key(Godot.Key.Tab);
        Check(_office.Page is NotebookPage, "Tab öffnet das Notizbuch");
        await Press("_________");
        await Photo("begriffe");
        await Key(Godot.Key.Escape);
        await Solve("Bello", "08:10", "Teich", "die Leine riss", "Heinrich Brandt", "Armbanduhr");
        Check(_office.Engine.State.Confirmed.Contains("nasse-uhr"), "Die nasse Uhr ist bestätigt");
        await Seconds(0.42);
        await Photo("stempel-davor");
        await Seconds(0.2);
        await Photo("stempel");
        await Seconds(0.8);
        await Photo("stempel-danach");
        Check(_office.Hands.Empty, "Nach dem Stempeln geht die Hand weg");
        await Photo("notizbuch");
        Check(_office.RoomStands, "Hinter dem Notizbuch steht das Zimmer still");
        await Press("Ablauf ansehen");
        await Photo("ursachen");
        await Press("Zurück");
        await Press("Menü");
        await Photo("menue");
        await Press("Erfolge");
        await Photo("erfolge");
        await Press("Zurück");
        await Press("Einstellungen");
        await Photo("einstellungen");
        foreach (var full in new[] { true, false })
        {
            await Press(full ? "Vollbild einschalten" : "Vollbild ausschalten");
            await Frames(20);
            Check(DisplayServer.GetName() == "headless" || DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen == full, "Vollbild lässt sich umschalten");
        }

        await Rebind();
        var sparse = Settings.Sparse;
        foreach (var on in new[] { !sparse, sparse })
        {
            await Press(on ? "Sparsame Grafik einschalten" : "Sparsame Grafik ausschalten");
            Check(Settings.Sparse == on && GetViewport().Scaling3DScale < 1 == on, "Die sparsame Grafik lässt sich umschalten");
        }

        await Press("Plakat-Look ausschalten");
        await Press("Schließen");
        Check(!_office.RoomStands, "Am Tisch wird das Zimmer wieder laufend gezeichnet");
        await Photo("ohne-plakat");
        await Press("Menü");
        await Press("Einstellungen");
        await Press("Plakat-Look einschalten");
        await Press("Menü");
        await Press("Lizenzen");
        await Press("Godot Engine: mitgelieferte");
        await Frames(30);
        Check(_office.FindChildren("*", "RichTextLabel", true, false).OfType<RichTextLabel>().Any(t => t.GetTotalCharacterCount() > 50000), "Die Lizenztexte sind da");
        await Photo("lizenzen");
        await Press("Menü");
        await Press("Den Sonntag neu beginnen");

        // Dritter Sonntag: Zeitleiste.
        await Press("Zeitleiste");
        await Photo("zeitleiste");
        await Slots();
        await Remember();
        await Press("Menü");
        await Press("Einstellungen");
        await Press("English");
        await Press("Timeline");
        await Photo("englisch");
        await Press("Menu");
        await Press("Settings");
        await Press("Español");
        await Photo("spanisch-einstellungen");
        await Press("Cronología");
        await Photo("spanisch");
        await Press("Menú");
        await Press("Ajustes");
        await Press("Deutsch");
        await Press("Zeitleiste");
        await Press("08:20");
        Check(_office.Engine.State.Minute == Clock.Parse("08:20"), "Sprung auf 08:20");
        await Press("Notizbuch");
        await Solve("Karl Moser", "08:20", "Parktor", "Heinrich Brandt", "09:15");
        await Solve("Heinrich Brandt", "Armbanduhr", "Aylin Yilmaz", "09:55", "am Handwagen ein Rad abging", "Parktor");
        await Solve("Rosa Fink", "10:45", "die Fahrradkette riss", "Greta Wolf", "Bäckerei", "Bahnhof");
        Check(_office.Engine.ActComplete, "Akt 1 ist geschafft");
        await Photo("akt");
        Check(_office.Engine.State.Confirmed.Count == 4, "Alle vier Ketten sind bestätigt");
        Check(_office.Page is DemoEndPage == Office.Demo, "Nur die Demo hat ihren eigenen Schluss");
        await Press("Weiter");
        Check(_office.Page is null, "Nach dem Akt geht es am Tisch weiter");
        Check(GetViewport().GuiGetFocusOwner() is Button, "Am Tisch hat etwas den Fokus");
        var loaded = _office.Load(_office.Engine.WholeTown);
        Check(loaded is not null && SaveGame.Write(loaded) == SaveGame.Write(_office.Engine), "Der gespeicherte Stand ist der gespielte");
        if (Office.Demo)
        {
            await Again();
            Check(_office.Engine.State.Act == 1 && _office.Page is null, "Die Demo bleibt beim Morgen");
            await Photo("demo-weiter");
            return;
        }

        Settings.Captions = true;
        _office.Audio.Heard += (what, _) => _heard.Add(what);
        await PlayBridge();
        string[] sounds = ["ton.zug", "ton.kapelle", "ton.kapelle_schief"];
        Check(sounds.All(_heard.Contains), $"Geräusche stehen als Text da: {string.Join(", ", _heard)}");
    }

    /// <summary>Akt 2: ein Sonntag zum Zusehen, einer mit einem halben Erfolg, einer bis zum Fest.</summary>
    private async Task PlayBridge()
    {
        _office.Speed = 4;     // Akt 1 lief in echter Geschwindigkeit, das reicht
        await Again();
        Check(_office.Engine.State.Act == 2 && _office.Page is MessagePage, "Akt 2 beginnt mit einer Nachricht");
        await Photo("akt2");
        await Press("Weiter");
        await Press("Kartei");
        await Press("Stadtplan");
        await Photo("stadtplan2");
        await Press("Lena Hofer");
        await Photo("kartei2");
        await Press("Schließen");
        await LookAtEverything();
        await Photo("abend-katastrophe");
        Check(_office.Engine.Outcome == Outcome.Catastrophe, "Ohne Anruf geschieht die Katastrophe");
        await Press("Notizbuch");
        await Solve("Aylin Yilmaz", "Bello", "09:00", "Bäckerei");
        await Solve("Jakob Stern", "09:40", "Café", "Lena Hofer", "Rathaus");
        await Solve("Tom Keller", "10:15", "der Lieferwagen liegen blieb", "Hauptstraße");
        await Solve("Rosa Fink", "12:10", "Tom Keller", "Hauptstraße");
        await Solve("Heinrich Brandt", "Armbanduhr", "13:00", "Jakob Stern", "Probenraum");
        await Solve("Lena Hofer", "Jakob Stern", "13:00", "Aylin Yilmaz", "Parktor");
        await Solve("Petra Lang", "Otto Reiter", "13:40", "die Fahrradkette riss", "Rathaus");
        await Solve("16:00", "Fußgängerbrücke", "Lena Hofer", "Hauptstraße", "Greta Wolf");
        Check(_office.Engine.ActComplete && _office.Engine.State.Confirmed.Count == 12, "Akt 2 ist erklärt");
        await Photo("akt2-erklaert");
        await Press("Weiter");

        await Again();
        Check(_office.Engine.State.Act == 3 && _office.Engine.CallsLeft == 5, "Akt 3 beginnt mit fünf Anrufen");
        await Photo("akt3");
        await Press("Weiter");
        await Press("Kartei");
        await Press("Stadtplan");
        await Photo("stadtplan3");
        await Press("Schließen");
        await Call("Jakob Stern", "Verbinden", "Lena Hofer");
        await ToTheEvening("bruch-leer");
        Check(_office.Engine.Outcome == Outcome.Saved && _office.Page is EndingPage, "Verbinden rettet die Menschen");
        await Photo("ende-gerettet");
        await Press("Weiter");
        await Photo("abspann-gerettet");
        await Press("Weiter");
        await Photo("abend-gerettet");

        await Again();
        await CallForTheFestival();
        await Call("Petra Lang", "Erinnern", "Fahrrad");
        await ToTheEvening("fest");
        Check(_office.Engine.Outcome == Outcome.Festival, "Drei Anrufe führen zum Fest");
        await Photo("ende-fest");
        await Press("Weiter");
        await Press("Weiter");
        await Again();
        Check(_office.Engine.State.Act == 3 && _office.Page is null, "Nach dem Ende geht es weiter");

        // Der direkte Weg: Rosa warnen. Das Fest zieht um, und dort bricht ein Stand.
        await Call("Rosa Fink", "Warnen", "Festplatz");
        await Call("Petra Lang", "Erinnern", "Fahrrad");
        await LookAtEverything();
        await Photo("tisch-kelle");
        Check(_office.Engine.Outcome == Outcome.Accident, "Die direkte Warnung reicht nicht");
        await Photo("abend-marktplatz");

        // Drei Sonntage ohne neuen Satz: Das Notizbuch hilft, bis man es abstellt.
        await Again();
        var hint = Hints.For(_office.Engine);
        await Press("Notizbuch");
        Check(hint is not null && Visible(_office.Words.Hint(hint)), "Die Randnotiz steht im Notizbuch");
        await Photo("randnotiz");
        await Press("Menü");
        await Press("Einstellungen");
        await Press("Hilfen und Hinweise ausschalten");
        await Press("Notizbuch");
        Check(!Visible(_office.Words.Hint(hint!)), "Ohne Hilfen gibt es keine Randnotiz");
        await Press("Menü");
        await Press("Einstellungen");
        await Press("Hilfen und Hinweise einschalten");
        await Press("Schließen");

        // Das wahre Ende: Fest, Fahrkarte, alle Sätze voll, bevor der Zug fährt.
        await Again();
        await Call("Heinrich Brandt", "Warnen", "Stadtpark");
        await CallForTheFestival();
        while (_office.Engine.TableNow.Items.All(i => i.Kind != "fahrkarte"))
        {
            await Forward();
        }

        await Photo("tisch-fahrkarte");
        await Press("Fundzettel");
        await Photo("lupe-fundzettel");
        await Press("Schließen");
        await Press("Fahrkarte");
        await Photo("lupe-fahrkarte");
        await Press("Schließen");
        await Press("Blumenstrauß");
        await Photo("lupe-strauss");
        await Press("Schließen");
        await Press("Holzpferd");
        await Photo("lupe-holzpferd");
        await Press("Schließen");
        await Press("Skatblatt");
        await Photo("lupe-skatblatt");
        await Press("Schließen");
        await Press("Kartei");
        await Photo("fahrplan3");
        await Press("Notizbuch");
        await Solve("Heinrich Brandt", "Armbanduhr", "Probenraum", "Otto Reiter", "14:00");
        await Solve("Karl Moser", "Haus am Ufer", "Lena Hofer", "Fußgängerbrücke", "14:00");
        await Solve("Rosa Fink", "14:30", "Werkstatt", "Greta Wolf");
        await Solve("ich selbst", "Fahrkarte", "16:20", "Bahnhof", "meine Tochter");
        Check(!_office.Engine.ActComplete, "Der Marktplatz ist noch offen");
        await Solve("Rosa Fink", "Marktplatz", "15:45", "Greta Wolf", "Werkzeugrolle");
        await Solve("Otto Reiter", "Brief", "Petra Lang", "16:20", "Bahnhof");
        Check(_office.Engine.ActComplete, "Akt 3 ist erklärt");
        await Photo("akt3-erklaert");
        await Press("Weiter");
        await Forward();
        Check(_office.Engine.Outcome == Outcome.Complete && _office.Engine.State.Minute == Clock.Parse("16:20"), "Der Fundbeamte nimmt den Zug");
        await Photo("ende-wahr");
        await Press("Weiter");
        await Photo("abspann-wahr");
        string[] open = [.. Awards.All.Where(a => !_office.Achievements.Has(a))];
        Check(!open.Except(["fuenf_anrufe", "nochmal", "ueberstunden"]).Any(), $"Unerwartet offene Erfolge: {string.Join(", ", open)}");
        var loaded = _office.Load(_office.Engine.WholeTown);
        Check(loaded is { DayOver: true, Outcome: Outcome.Complete }, "Das Ende bleibt nach dem Laden bestehen");
        await Press("Menü");
        await Press("Erfolge");
        await Photo("erfolge-ende");
        await Press("Zurück");
        await Press("Den Sonntag neu beginnen");
        Check(_office.Page is EndingPage, "Die Schleife ist zu Ende");
        await PlayShifts();

        // Bus und Uhr hört man nur, wenn die Zeit normal läuft, und wer gleich wieder wählt, bricht die Stimme ab.
        var unused = _office.Audio.Unused.Where(n => n is not ("tick" or "tack" or "bus") && !n.StartsWith("res://voice")).ToList();
        Check(unused.Count == 0, $"Jedes Geräusch kommt vor, es fehlt: {string.Join(", ", unused)}");
    }

    /// <summary>Sonderschichten: eine Aufgabe schaffen, eine Regel verletzen, dann ein gewöhnlicher Sonntag.</summary>
    private async Task PlayShifts()
    {
        await Press("Weiter");
        await Press("Sonderschichten");
        await Photo("sonderschichten");
        await Press("Eine Leitung");
        Check(_office.Page is null && _office.Engine.CallsLeft == 1, "Die Schicht beginnt mit einem Anruf");
        Check(Visible("einen einzigen Anruf"), "Die Aufgabe hängt auf dem Merkzettel");
        await Photo("schicht");
        await Call("Jakob Stern", "Verbinden", "Lena Hofer");
        await ToTheEvening("bruch-schicht");
        Check(_office.Page is EveningPage && _office.Engine.ShiftSolved && Visible("geschafft"), "Die Schicht ist geschafft");
        await Photo("abend-schicht");

        await Press("Sonderschichten");
        await Press("Nur Warnungen");
        await Press("Telefon");
        await Press("Jakob Stern");
        await Press("Verbinden");
        await Press("Lena Hofer", last: true);
        await Press("Wählen");
        Check(_office.Engine.State.Calls.IsEmpty && Visible("Nicht in dieser Schicht"), "Ein verbotener Anruf wird abgelehnt");
        await Press("Menü");
        await Press("Sonderschichten");
        await Press("Ein gewöhnlicher Sonntag");
        Check(_office.Engine.Shift is null && _office.Engine.CallsLeft == 5, "Danach gelten wieder die gewohnten Regeln");
    }

    /// <summary>Ein zweites Spiel auf einem anderen Platz, dann zurück zum ersten.</summary>
    private async Task Slots()
    {
        var before = SaveGame.Write(_office.Engine);
        await Press("Menü");
        await Press("Spielstände");
        await Photo("spielstaende");
        await Press("Platz 2: neues Spiel");
        Check(Settings.Slot == 2 && _office.Engine.State.Number == 1 && _office.Page is MessagePage, "Auf einem leeren Platz beginnt ein neues Spiel");
        await Press("Weiter");
        await Press("Menü");
        await Press("Spielstände");
        await Press("Platz 1: Akt 1, 3. Sonntag");
        Check(Settings.Slot == 1 && SaveGame.Write(_office.Engine) == before, "Der erste Platz ist unverändert");
        await Press("Menü");
        await Press("Spielstände");
        await Press("Platz 2 löschen");
        Check(_office.Slots.Used(2), "Löschen fragt erst nach");
        await Press("Platz 2 wirklich löschen");
        Check(!_office.Slots.Used(2), "Platz 2 ist gelöscht");
        await Press("Schließen");
        await Press("Uhr laufen lassen");
    }

    /// <summary>Anrufe merken, umbenennen, vergessen. Der Anruf gilt dem Umbenennen, der Tag wird danach neu begonnen.</summary>
    private async Task Remember()
    {
        await Call("Heinrich Brandt", "Warnen", "Stadtpark");
        await Press("Zeitleiste");
        await Press("Heutige Anrufe merken");
        await Press("Umbenennen");
        var field = _office.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().First(f => !f.IsQueuedForDeletion());
        Check(field.HasFocus(), "Das Namensfeld hat den Fokus");
        field.Text = "Nur Brandt";
        await Photo("umbenennen");
        await Press("Fertig");
        Check(_office.Engine.State.Saved is [{ Name: "Nur Brandt" }], "Die gemerkten Anrufe heißen anders");
        await Press("Vergessen");
        Check(_office.Engine.State.Saved.Length == 1, "Vergessen fragt erst nach");
        await Press("Wirklich vergessen");
        Check(_office.Engine.State.Saved.IsEmpty, "Die Anrufe sind vergessen");
        await Press("Menü");
        await Press("Den Sonntag neu beginnen");
        await Press("Zeitleiste");
    }

    /// <summary>Schriftgröße und Tastenbelegung. Beginnt und endet in den Einstellungen.</summary>
    private async Task Rebind()
    {
        var size = Settings.TextSize;
        for (var i = 0; i < Style.Scales.Length; i++)
        {
            await Press("Schriftgröße");
        }

        Check(Settings.TextSize == size, "Die Schriftgröße läuft einmal im Kreis");
        await Press("Tastenbelegung");
        await Photo("belegung");
        await Press("K");
        await Key(Godot.Key.Enter);
        Check(Visible("Das lässt sich nicht umbelegen"), "Feste Tasten bleiben fest");
        await Key(Godot.Key.P);
        Check(Bindings.KeyOf("kartei") == Godot.Key.P && Bindings.KeyOf("telefon") == Godot.Key.K, "Vergebene Tasten werden getauscht");
        await Photo("belegung-getauscht");
        await Press("LB");
        await Pad(JoyButton.LeftStick);
        await Press("Schließen");
        await Key(Godot.Key.P);
        Check(_office.Page is IndexPage, "Die neue Taste öffnet die Kartei");
        await Pad(JoyButton.LeftStick);
        Check(_office.Page is null, "Der neue Knopf schließt sie wieder");
        await Pad(JoyButton.LeftShoulder);
        Check(_office.Page is null, "Der alte Knopf tut nichts mehr");
        await Press("Menü");
        await Press("Einstellungen");
        await Press("Tastenbelegung");
        await Press("Ursprüngliche Belegung");
        Check(Bindings.KeyOf("kartei") == Godot.Key.K && Bindings.PadOf("kartei") == JoyButton.LeftShoulder, "Die Belegung lässt sich zurücksetzen");
        await Key(Godot.Key.Escape);
        Check(_office.Page is SettingsPage, "Zurück führt in die Einstellungen");
    }

    private bool Visible(string text) =>
        _office.FindChildren("*", "Label", true, false).OfType<Label>().Any(l => l.IsVisibleInTree() && !l.IsQueuedForDeletion() && l.Text.Contains(text));

    private async Task CallForTheFestival()
    {
        await Call("Jakob Stern", "Erinnern", "Aktentasche");
        await Call("Tom Keller", "Erinnern", "Lieferwagen");
        await Call("Rosa Fink", "Erinnern", "Fahrrad");
    }

    private async Task Again()
    {
        if (_office.Page is null)
        {
            await Press("Menü");
        }

        await Press("Den Sonntag neu beginnen");
    }

    private async Task Call(string person, string intent, string card)
    {
        var calls = _office.Engine.State.Calls.Length;
        await Press("Telefon");
        await Press(person);
        await Press(intent);
        await Press(card, last: true);     // Bei „Verbinden“ steht derselbe Name auch links.
        await Photo("anruf-" + intent.ToLowerInvariant());
        await Press("Wählen");
        Check(_office.Engine.State.Calls.Length == calls + 1, $"Der Anruf bei {person} ist geführt");
        await Press("Schließen");
    }

    private async Task LookAtEverything()
    {
        var seen = new HashSet<int>();
        while (!_office.Engine.DayOver)
        {
            await Forward();
            foreach (var item in _office.Engine.TableNow.Items.Where(i => !_office.Engine.DayOver && seen.Add(i.Loss.Item.Id)))
            {
                await Press(_office.Words.Item(item.Kind));
                await Photo("lupe-" + item.Kind);
                await Press("Schließen");
                Check(Buttons().All(b => b.Text != "Schließen"), "Das Bändchen schließt die Lupe");
            }

            if (!_office.Engine.DayOver)
            {
                await Photo("tisch-" + _office.Engine.State.Minute);
            }
        }
    }

    private async Task ToTheEvening(string name)
    {
        while (!_office.Engine.DayOver)
        {
            await Forward();
            if (_office.Engine.State.Minute == _office.Engine.Town.Day.Bridge.Minute)
            {
                await Photo(name);
            }
        }
    }

    /// <summary>Füllt den obersten offenen Satz, Lücke für Lücke in Lesereihenfolge.</summary>
    private async Task Solve(params string[] terms)
    {
        foreach (var term in terms)
        {
            await Press("_________");
            await Press(term, last: true);     // links kann dasselbe Wort schon eingeklebt sein
        }
    }

    /// <summary>Spult vor, bis wieder etwas geschieht.</summary>
    private async Task Forward()
    {
        var items = _office.Engine.TableNow.Items.Count;
        var before = _office.Engine.State.Minute;
        await Press("Vorspulen");
        for (var i = 0; i < 3000; i++)
        {
            await Frames(1);
            if (!_office.Fast && _office.Engine.TableNow.Items.Count == items && _office.Engine.StraysNow.FirstOrDefault(s => !_office.Engine.State.Strays.Contains(s.Id)) is { } stray)
            {
                await Photo("tisch-harmlos");
                await Press(_office.Words.Item(stray.Item));
                await Photo("lupe-" + stray.Item);
                await Press("Schließen");
                Check(_office.Engine.State.Strays.Contains(stray.Id), "Ein harmloses Ding ist angesehen");
                await Press("Vorspulen");
            }

            var minute = _office.Engine.State.Minute;
            var bridge = _office.Engine.Town.Day.Bridge.Minute;
            if (_office.Engine.TableNow.Items.Count > items || _office.Engine.DayOver || before < bridge && minute >= bridge)
            {
                await Frames(3);
                return;
            }
        }

        throw new InvalidOperationException("Vorspulen findet kein Ende");
    }

    private async Task Press(string text, bool last = false)
    {
        var same = Buttons().Where(b => b.Text == text).ToList();
        var button = (last ? same.LastOrDefault() : same.FirstOrDefault()) ?? Buttons().FirstOrDefault(b => b.Text.StartsWith(text));
        var missing = _office.FindChildren("*", "", true, false).Select(n => n switch { Label l => l.Text, Button b => b.Text, _ => "" }).FirstOrDefault(t => t.Contains('⟨'));
        Check(missing is null, $"Jeder Text ist übersetzt: {missing}");
        if (button is null)
        {
            throw new InvalidOperationException($"Kein Knopf „{text}“. Sichtbar: {string.Join(" | ", Buttons().Select(b => b.Text))}");
        }

        if (_office.Page is { } page)
        {
            Check(GetViewport().GetVisibleRect().Encloses(page.GetGlobalRect()), $"{page.GetType().Name} passt auf den Bildschirm: {page.GetGlobalRect()}");
        }

        button.GrabFocus();     // rollt ihn ins Bild
        await Frames(2);
        var at = button.GetGlobalRect().GetCenter();
        GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
        foreach (var down in new[] { true, false })
        {
            GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = down }, true);
        }

        await Frames(3);
    }

    private Button[] Buttons() =>
        [.. _office.FindChildren("*", "Button", true, false).OfType<Button>().Where(b => b.IsVisibleInTree() && !b.Disabled && !b.IsQueuedForDeletion())];

    private async Task Key(Key key)
    {
        GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key });
        await Frames(3);
    }

    private async Task Pad(JoyButton button)
    {
        GetViewport().PushInput(new InputEventJoypadButton { ButtonIndex = button, Pressed = true });
        GetViewport().PushInput(new InputEventJoypadButton { ButtonIndex = button });
        await Frames(3);
    }

    private async Task Photo(string name)
    {
        if (_pictures is null || (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--nur=")) is { } only && !only["--nur=".Length..].Split(',').Any(name.Contains)))
        {
            return;
        }

        if (name.StartsWith("lupe") && OS.GetCmdlineUserArgs().Contains("--englisch"))
        {
            await Seconds(0.5);     // bis die Hand da ist
        }

        RenderingServer.RenderLoopEnabled = true;
        await Frames(2);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_pictures}/{++_picture:00}-{name}.png");
        if (!OS.GetCmdlineUserArgs().Contains("--englisch") || Settings.Language == "en")
        {
            RenderingServer.RenderLoopEnabled = false;
            return;
        }

        // Dasselbe Bild auf Englisch, für die Steam-Seite. Der Zettel oben rechts wäre noch deutsch.
        _office.ClearNews();
        Settings.Language = "en";
        _office.Redraw();
        _office.Page?.Refresh();
        await Frames(3);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng($"{_pictures}/en-{_picture:00}-{name}.png");
        RenderingServer.RenderLoopEnabled = false;
        Settings.Language = "de";
        _office.Redraw();
        _office.Page?.Refresh();
        await Frames(2);
    }

    private async Task Seconds(double time) => await ToSignal(GetTree().CreateTimer(time), SceneTreeTimer.SignalName.Timeout);

    private async Task Frames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private static void Check(bool ok, string what)
    {
        if (!ok)
        {
            throw new InvalidOperationException($"nicht erfüllt: {what}");
        }
    }
}
