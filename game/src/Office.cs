using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Godot;
using Sonntag.Core;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Text;
using Sonntag.Core.Town;

namespace Sonntag;

/// <summary>Hauptszene: führt die Uhr, zeigt den Tisch und öffnet die Ansichten. Regeln stehen im Kern.</summary>
public partial class Office : Node3D
{
    private const double SecondsPerMinute = 1.5;    // Startwert aus dem Konzept
    private const double FastForward = 40;

    private readonly Dictionary<int, Button> _labels = [];
    private readonly Dictionary<string, Button> _bar = [];
    private Desk _desk = null!;
    private Control _ui = null!;
    private Control _tableLabels = null!;
    private Label _top = null!;
    private Label _news = null!;
    private Label _time = null!;
    private PanelContainer _newsPaper = null!;
    private Label _help = null!;
    private PanelContainer _helpPaper = null!;
    private Page? _page;
    private double _passed;
    private double _newsLeft;
    private bool _paused;
    private bool _fast;
    private ColorRect _raster = null!;
    private StillRoom _still = null!;
    private Label _heard = null!;
    private PanelContainer _heardPaper = null!;
    private double _heardLeft;

    /// <summary>Alle Speicherplätze. Der gerade gespielte steht in <see cref="Settings.Slot"/>.</summary>
    public SaveSlots Slots { get; private set; } = null!;

    private string SavePath => Slots.PathOf(Settings.Slot);

    /// <summary>Erfolge gelten für alle Plätze zusammen.</summary>
    private string AwardsPath => Slots.PathOf(1) + ".erfolge";

    /// <summary>Die Demo enthält nur Akt 1. Der Export „Windows Demo“ setzt das Merkmal, zum Ausprobieren reicht <c>-- --demo</c>.</summary>
    public static bool Demo { get; } = OS.HasFeature("demo") || OS.GetCmdlineUserArgs().Contains("--demo");

    private static readonly string DemoPath = ProjectSettings.GlobalizePath("user://sonntag-demo.json");

    public LoopEngine Engine { get; private set; } = null!;
    public Wording Words { get; private set; } = null!;
    public Sounds Audio { get; private set; } = null!;
    public Achievements Achievements { get; private set; } = null!;

    /// <summary>Ansicht über dem Tisch, falls eine offen ist.</summary>
    public Page? Page => _page;

    /// <summary>Hinter der Ansicht liegt ein stehendes Bild des Zimmers.</summary>
    public bool RoomStands => _still.Holds;

    public Hands Hands { get; private set; } = null!;

    /// <summary>Beschleunigt Prüfläufe.</summary>
    public double Speed { get; set; } = 1;

    public override void _Ready()
    {
        var test = TestRun.FromCommandLine();
        var measured = SceneRuns.Wanted;
        Settings.Locked = test is not null || measured;
        Slots = new SaveSlots(ProjectSettings.GlobalizePath("user://sonntag.json"));
        if (Settings.Locked)
        {
            // Jeder Prüflauf hat seinen eigenen Stand, so stören sich gleichzeitige Läufe nicht.
            Slots = new SaveSlots(ProjectSettings.GlobalizePath($"user://prueflauf-{OS.GetProcessId()}.json"));
            GetTree().Root.TreeExiting += () =>
            {
                Enumerable.Range(1, SaveSlots.Count).ToList().ForEach(Slots.Delete);
                File.Delete(AwardsPath);
            };
        }
        else if (Demo)
        {
            Slots = new SaveSlots(DemoPath);
        }
        else if (!File.Exists(Slots.PathOf(1)) && File.Exists(DemoPath))
        {
            // Wer die Demo gespielt hat, macht dort weiter.
            File.Copy(DemoPath, Slots.PathOf(1));
        }

        Achievements = new Achievements(AwardsPath);
        Settings.Load();
        var all = LoadTown();
        var town = Demo ? all.ForAct(1) : all;
        Words = new Wording(town, key => TranslationServer.Translate(key).ToString() is var t && t == key ? null : t);
        Engine = Load(town) ?? new LoopEngine(town, 1);
        GetTree().AutoAcceptQuit = false;

        // Leertaste hält die Uhr an und darf deshalb keine Knöpfe drücken.
        foreach (var key in InputMap.ActionGetEvents("ui_accept").OfType<InputEventKey>().Where(k => (k.Keycode | k.PhysicalKeycode) == Key.Space).ToList())
        {
            InputMap.ActionEraseEvent("ui_accept", key);
        }

        // Godot belegt Bestätigen und Zurück ab Werk nicht mit dem Gamepad.
        InputMap.ActionAddEvent("ui_accept", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 });
        InputMap.ActionAddEvent("ui_cancel", new InputEventJoypadButton { ButtonIndex = JoyButton.B, Device = -1 });

        AddChild(Audio = new Sounds());
        Audio.Heard += (what, from) =>
        {
            if (Settings.Captions)
            {
                (_heard.Text, _heardPaper.Visible, _heardLeft) = (Words.Text(what, Words.Text(from)), true, 5);
                _heardPaper.Size = Vector2.Zero;
            }
        };
        AddChild(_desk = new Desk(all));
        var print = new CanvasLayer { Layer = 0 };
        AddChild(print);
        print.AddChild(_still = new StillRoom());
        _raster = new ColorRect { Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://src/druck.gdshader") }, MouseFilter = Control.MouseFilterEnum.Ignore };
        _raster.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        print.AddChild(_raster);
        var layer = new CanvasLayer();
        AddChild(layer);
        _ui = new Control { Theme = Style.Theme, MouseFilter = Control.MouseFilterEnum.Ignore };
        _ui.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(_ui);
        layer.AddChild(Hands = new Hands());
        BuildFrame();
        Redraw();
        Arrive();

        if (test is not null)
        {
            AddChild(test);
            test.Start(this);
        }
        else if (measured)
        {
            SceneRuns.Start(this);
        }
    }

    /// <summary>Was nach dem Laden zuerst zu sehen ist.</summary>
    private void Arrive()
    {
        if (Engine.DayOver)
        {
            ShowEvening();
        }
        else if (Engine.State is { Number: 1, Calls.IsEmpty: true } && Engine.State.Minute == Engine.Town.Day.Start)
        {
            Show(new MessagePage("titel", "anfang"));
        }
        else
        {
            // Erst einmal ankommen.
            SetPaused(true);
            FocusTable();
        }
    }

    /// <summary>Sichert die laufende Partie und macht auf einem anderen Platz weiter. Ist er leer, beginnt dort ein neues Spiel.</summary>
    public void SwitchTo(int slot)
    {
        Save();
        Settings.Slot = slot;
        var town = Engine.WholeTown;
        Engine = Load(town) ?? new LoopEngine(town, 1);
        Begin();
        Arrive();
    }

    /// <summary>Stellt für Messungen und Bilder einen festen Zustand her: Akt, Uhrzeit, und die Uhr steht.</summary>
    public void Freeze(int act, int minute)
    {
        Engine = new LoopEngine(Engine.WholeTown, 1, act);
        Begin();
        Speed = 0;
        Advance(minute);
        ClearNews();
        Redraw();
    }

    private static TownState LoadTown()
    {
        static string Read(string file) => Godot.FileAccess.GetFileAsString("res://data/" + file);
        return new TownState(Read, DirAccess.GetFilesAt("res://data/chains").Where(f => f.EndsWith(".json")).Select(f => f[..^5]));
    }

    // ---- Rahmen ----
    private void BuildFrame()
    {
        _tableLabels = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        _tableLabels.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _ui.AddChild(_tableLabels);

        // Oben links die Uhrzeit, oben rechts, was gerade geschah
        var head = PaperNote.Create(3, side: 18, height: 7);
        head.Position = new Vector2(18, 12);
        _ui.AddChild(head);
        var row = new HBoxContainer();
        head.AddChild(row);
        row.AddChild(_time = Printed(new Label()));
        _time.AddThemeFontOverride("font", Style.TypedBold);
        row.AddChild(_top = Printed(new Label { VerticalAlignment = VerticalAlignment.Center }));

        _newsPaper = PaperNote.Create(12, new Color(0.95f, 0.87f, 0.62f), 20, 14);
        (_newsPaper.Visible, _newsPaper.GrowHorizontal) = (false, Control.GrowDirection.Begin);
        _newsPaper.SetAnchorsPreset(Control.LayoutPreset.TopRight);
        (_newsPaper.OffsetLeft, _newsPaper.OffsetTop, _newsPaper.OffsetRight, _newsPaper.OffsetBottom) = (-460, 14, -20, 14);
        _ui.AddChild(_newsPaper);
        _newsPaper.AddChild(_news = Style.Text(""));

        // Was zu hören ist, unten über der Leiste
        _heardPaper = PaperNote.Create(27, side: 18, height: 7);
        (_heardPaper.Visible, _heardPaper.GrowHorizontal, _heardPaper.GrowVertical, _heardPaper.ZIndex) = (false, Control.GrowDirection.Both, Control.GrowDirection.Begin, 1);
        _heardPaper.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        (_heardPaper.OffsetTop, _heardPaper.OffsetBottom) = (-52, -52);
        _ui.AddChild(_heardPaper);
        _heardPaper.AddChild(_heard = Printed(new Label()));

        // Merkzettel der ersten Sonntage. Er hängt unter der Uhrzeit und verschwindet mit dem Tisch, wenn eine Ansicht offen ist.
        _helpPaper = PaperNote.Create(21, side: 18, height: 14);
        _tableLabels.AddChild(_helpPaper);
        _helpPaper.AddChild(_help = Style.Text(""));

        var plate = new PanelContainer { GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Begin };
        plate.SetAnchorsPreset(Control.LayoutPreset.CenterBottom);
        plate.ZIndex = 1;     // bleibt hell, wenn eine Ansicht das Büro abdunkelt
        _ui.AddChild(plate);
        var bar = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        bar.AddThemeConstantOverride("separation", -5);
        plate.AddChild(bar);
        void Add(string key, Action pressed) => bar.AddChild(_bar[key] = Style.Button("", pressed, kind: Style.Bar));
        Add("pause", () => SetPaused(!_paused));
        Add("vorspulen", StartFastForward);
        Add("telefon", () => Toggle<PhonePage>());
        Add("kartei", () => Toggle<IndexPage>());
        Add("notizbuch", () => Toggle<NotebookPage>());
        Add("zeitleiste", () => Toggle<TimelinePage>());
        Add("menue", () => Toggle<MenuPage>());

        ApplyTextSize();

        static Label Printed(Label label)
        {
            label.AddThemeColorOverride("font_color", Style.Ink);
            return label;
        }
    }

    /// <summary>Die gewählte Schriftgröße für alles, was nicht mit jeder Ansicht neu entsteht.</summary>
    public void ApplyTextSize()
    {
        Style.Rescale();
        _ui.Theme = Style.Theme;
        _time.AddThemeFontSizeOverride("font_size", Style.Px(30));
        _top.AddThemeFontSizeOverride("font_size", Style.Px(14));
        _help.AddThemeFontSizeOverride("font_size", Style.Px(15));
        _heard.AddThemeFontSizeOverride("font_size", Style.Px(15));
        _help.CustomMinimumSize = new Vector2(Style.Px(294), 0);     // ohne feste Breite bricht Godot beim ersten Zeigen jeden Buchstaben um
        _helpPaper.Position = new Vector2(18, 24 + Style.Px(54));
        foreach (var label in _labels.Values)
        {
            label.Size = Vector2.Zero;
        }
    }

    /// <summary>Tisch, Beschriftung und Knöpfe an den Stand anpassen.</summary>
    public void Redraw()
    {
        _raster.Visible = Settings.Poster;
        _desk.Sparse = Settings.Sparse;
        _still.Refresh();
        var items = OnTable;
        _desk.Show(items, Engine.StraysNow, Engine.Day.Losses);
        foreach (var (id, old) in _labels.Where(l => items.All(i => i.Loss.Item.Id != l.Key)).ToList())
        {
            old.QueueFree();
            _labels.Remove(id);
        }

        foreach (var item in items)
        {
            var id = item.Loss.Item.Id;
            if (!_labels.TryGetValue(id, out var label))
            {
                label = Style.Button("", () => Show(new InspectPage(id)));
                label.ThemeTypeVariation = Style.Tag;
                _labels.Add(id, label);
                _tableLabels.AddChild(label);
            }

            // Lange Namen brechen um, sonst decken sich die Anhänger auf vollem Tisch zu.
            var name = Words.Item(item.Kind);
            label.Text = $"{(name.Length > 10 ? name.Replace(' ', '\n') : name)}\n{Clock.Format(item.Loss.Minute)}";
            ((PaperButton)label).Ticked = Engine.Examined(item);
        }

        foreach (var (key, button) in _bar)
        {
            button.Text = Words.Text("ui." + (key == "pause" && _paused ? "laufen" : key));
        }

        // In einer Sonderschicht hängt dort die Aufgabe, auch ohne Hilfen.
        var help = Engine.Shift is { } shift ? $"schicht.{shift.Key}.text" : HelpKey() is { } key1 ? "ui." + key1 : null;
        _helpPaper.Visible = help is not null;
        _help.Text = help is null ? "" : Words.Text(help);
        _helpPaper.Size = Vector2.Zero;
        ShowTop();
    }

    /// <summary>Alles auf dem Tisch in der Reihenfolge, in der es kam, auch die harmlosen Dinge.</summary>
    public IReadOnlyList<FoundItem> OnTable =>
        [.. Engine.TableNow.Items.Concat(Engine.StraysNow.Select(LoopEngine.Found)).OrderBy(i => i.Loss.Minute)];

    /// <summary>Ob gerade vorgespult wird.</summary>
    public bool Fast => _fast;

    /// <summary>Was der Merkzettel gerade sagt. Er folgt dem, was schon geschehen ist, und braucht keinen eigenen Stand.</summary>
    private string? HelpKey()
    {
        var state = Engine.State;
        if (!Settings.Help || state.Number > 2 || Engine.DayOver)
        {
            return null;
        }

        return state.Cards.IsEmpty
                ? OnTable.Any(i => !state.Strays.Contains(i.Loss.Item.Id)) ? "zettel_lupe" : state.Strays.IsEmpty ? "zettel_warten" : "zettel_harmlos"
            : state.Calls.IsEmpty && state.History.All(h => h.Calls.IsEmpty) ? state.Number == 1 ? "zettel_hinweis" : "zettel_anruf"
            : state.Blanks.IsEmpty ? "zettel_notizbuch"
            : null;
    }

    private void ShowTop()
    {
        _time.Text = Clock.Format(Engine.State.Minute);
        _top.Text = Words.Text("ui.sonntag", Engine.State.Number.ToString()) + (ClockStands && !Engine.DayOver ? $"  ·  {Words.Text("ui.uhr_steht")}" : "")
            + "\n" + Words.Text("ui.anrufe", Engine.CallsLeft.ToString());
    }

    private void Tell(string text)
    {
        (_news.Text, _newsPaper.Visible) = (text, true);
        _newsLeft = 6;
    }

    // ---- Uhr ----
    private bool ClockStands => _paused || Engine.DayOver || _page is { StopsClock: true };

    public override void _Process(double delta)
    {
        if (!ClockStands)
        {
            _passed += delta * Speed * (_fast ? FastForward : 1) / SecondsPerMinute;
            while (_passed >= 1 && !ClockStands)
            {
                _passed--;
                Advance(Engine.State.Minute + 1);
            }
        }

        Audio.Music(Engine.State.Number, Engine.State.Left || Engine.State.Minute >= Clock.Parse("15:30"), delta);
        Audio.Parade(Engine.Day, Engine.State.Minute, ClockStands);
        _desk.SetTime(Engine.State.Minute + (Engine.DayOver ? 0 : Math.Min(_passed, 1)), delta);
        _still.Hold(_page is { StopsClock: true } && !_desk.Shaking);
        foreach (var (id, label) in _labels)
        {
            var item = _desk.OnScreen(id);
            label.Position = item + new Vector2(-label.Size.X / 2, 46);
            ((PaperButton)label).Thread = item - label.Position + new Vector2(0, 8);
        }

        ShowTop();
        if (_newsLeft > 0 && (_newsLeft -= delta) <= 0)
        {
            _newsPaper.Visible = false;
        }

        if (_heardLeft > 0 && (_heardLeft -= delta) <= 0)
        {
            _heardPaper.Visible = false;
        }
    }

    /// <summary>Eine oder mehrere Minuten vergehen. Alles, was dabei geschieht, wird gezeigt.</summary>
    private void Advance(int minute)
    {
        var before = Engine.State.Minute;
        Engine.AdvanceTo(minute);
        if (minute == before + 1 && !_fast)
        {
            Audio.Tick();
        }

        AfterJump(before);
    }

    /// <summary>Nimmt den Zettel oben rechts weg.</summary>
    public void ClearNews() => (_newsLeft, _newsPaper.Visible) = (0, false);

    public void JumpTo(int minute) => Advance(minute);

    /// <summary>Meldet, was seit dieser Minute dazugekommen ist, und beendet notfalls den Tag.</summary>
    public void AfterJump(int before)
    {
        var now = Engine.State.Minute;
        var found = Engine.TableNow.Items.Where(i => i.Loss.Minute > before).ToList();
        if (found.Count > 0)
        {
            var known = Engine.State.History.SelectMany(h => h.Seen).Select(s => s.ItemId).ToHashSet();
            Audio.Chime(neverSeen: found.Any(i => !known.Contains(i.Loss.Item.Id)));
            _desk.Shake();
            Tell(Words.Text("ui.kommt", string.Join(", ", found.Select(i => Words.Item(i.Kind)))));
            Stop();
        }

        // Harmlose Dinge halten die Uhr nur an, solange sie noch niemand angesehen hat.
        var strays = Engine.StraysNow.Where(s => s.Minute > before).ToList();
        if (strays.Count > 0)
        {
            Audio.Chime(neverSeen: false);
            if (found.Count == 0)
            {
                Tell(Words.Text("ui.kommt", string.Join(", ", strays.Select(s => Words.Item(s.Item)))));
            }

            if (strays.Any(s => !Engine.State.Strays.Contains(s.Id)))
            {
                Stop();
            }
        }
        else if (found.Count == 0 && Engine.Town.Strays.Where(s => s.Collected > before && s.Collected <= now).ToList() is { Count: > 0 } collected)
        {
            Tell(Words.Text("ui.abgeholt", string.Join(", ", collected.Select(s => Words.Item(s.Item)))));
        }

        if (Engine.Day.Log.Events.Any(e => e.RuleId == Rules.StallBreaks && e.Minute > before && e.Minute <= now))
        {
            Audio.Crash("marktplatz");
            Tell(Words.Text("ui.stand_bricht"));
        }

        var bridge = Engine.Town.Day.Bridge.Minute;
        if (before < bridge && now >= bridge)
        {
            if (Engine.Day.Log.Events.Any(e => e.RuleId == Rules.BridgeCollapse))
            {
                Audio.Crash(Engine.Town.Day.Bridge.Place);
                _desk.Shake();
            }
            else if (Outcomes.Of(Engine.Day) == Outcome.Festival)
            {
                Audio.Cheer(Engine.Town.Day.Bridge.Place);
            }

            Tell(Words.Text(Outcomes.AtTheBridge(Engine.Day)));
            Stop();
        }
        else if (now / 60 > before / 60)
        {
            Audio.Bell(now / 60, once: _fast || now > before + 1);
        }

        if (!_fast && now == before + 1 && Engine.Day.Log.Events.FirstOrDefault(e => e.RuleId == Rules.BusDeparts && e.Minute == now) is { } bus)
        {
            Audio.Bus(Engine.Town.Place(bus.PlaceId).Key);
        }

        if (Engine.Town.Chains.Select(c => c.Own?.TrainAt).FirstOrDefault(t => t is not null) is { } train && before < train && now >= train)
        {
            if (Outcomes.TrainWaits(Engine.Day))
            {
                Tell(Words.Text("ui.zug_steht"));
            }
            else
            {
                Audio.Train();
            }
        }

        if (Engine.DayOver && before < now)
        {
            Stop();
            Save();
            Show(Engine.Outcome >= Outcome.Saved && Engine.Shift is null ? new EndingPage() : new EveningPage());
        }

        Redraw();

        void Stop()
        {
            (_fast, _passed) = (false, 0);
            Save();
        }
    }

    /// <summary>Nach dem wahren Ende gibt es keinen neuen Sonntag, nur noch den Abspann.</summary>
    private void ShowEvening() => Show(Engine.State.Left ? new EndingPage() : new EveningPage());

    private void SetPaused(bool paused)
    {
        (_paused, _fast) = (paused, false);
        Redraw();
    }

    private void StartFastForward()
    {
        if (Engine.DayOver)
        {
            ShowEvening();
            return;
        }

        ClosePage();
        SetPaused(false);
        _fast = true;
    }

    // ---- Ansichten ----
    public void Show(Page page)
    {
        RemovePage();
        _fast = false;
        _page = page;
        _tableLabels.Visible = false;
        _ui.AddChild(page);
        page.Open(this);
        Audio.Paper();
        Redraw();
    }

    public void ClosePage()
    {
        if (_page is null)
        {
            return;
        }

        RemovePage();
        Save();
        Redraw();
        FocusTable();
    }

    private void RemovePage()
    {
        if (_page is { } old)
        {
            Hands.Release();
            _page = null;
            _ui.RemoveChild(old);
            old.QueueFree();
        }

        _tableLabels.Visible = true;
    }

    private void Toggle<T>() where T : Page, new()
    {
        if (_page is T)
        {
            ClosePage();
        }
        else
        {
            Show(new T());
        }
    }

    private void FocusTable() => (_labels.Count > 0 ? _labels[OnTable[^1].Loss.Item.Id] : _bar["vorspulen"]).GrabFocus();

    // ---- Eingaben ----
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsPressed() || @event.IsEcho())
        {
            return;
        }

        if (@event.IsAction("ui_cancel"))
        {
            GoBack();
        }
        else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } click)
        {
            Shortcut(_page is null ? _desk.ThingAt(click.Position) : null);
        }
        else
        {
            Shortcut(Bindings.ActionFor(@event));
        }
    }

    /// <summary>Tab wandert sonst durch die Knöpfe. Hier öffnet es das Notizbuch, wie im Konzept.</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Keycode: Key.Tab, Pressed: true, Echo: false })
        {
            Shortcut("notizbuch");
        }
        else if (@event is InputEventKey { Keycode: Key.F11, Pressed: true, Echo: false })
        {
            Settings.Fullscreen = !Settings.Fullscreen;
            (_page as SettingsPage)?.Refresh();
        }
    }

    private void Shortcut(string? key)
    {
        if (key is not null)
        {
            _bar[key].EmitSignal(BaseButton.SignalName.Pressed);
            GetViewport().SetInputAsHandled();
        }
    }

    private void GoBack()
    {
        if (_page is null)
        {
            Show(new MenuPage());
        }
        else if (!_page.Back() && _page.Closes)
        {
            ClosePage();
        }
    }

    // ---- Schleife und Spielstand ----
    public void NextLoop()
    {
        if (Engine.State.Left)
        {
            ShowEvening();
            return;
        }

        var act = Engine.State.Act;
        Diary.Write(Engine, "Sonntag zu Ende", $"{Engine.Outcome}");
        Engine.NextLoop();
        Begin();
        if (Engine.State.Act > act)
        {
            Show(new MessagePage($"neuer_akt_{Engine.State.Act}_titel", $"neuer_akt_{Engine.State.Act}_text"));
        }
    }

    /// <summary>Ein neuer Sonntag mit einer Aufgabe, ohne Schlüssel ein gewöhnlicher.</summary>
    public void StartShift(string? key)
    {
        Diary.Write(Engine, "Sonntag zu Ende", $"{Engine.Outcome}");
        if (Engine.StartShift(key))
        {
            Diary.Write(Engine, "Sonderschicht", key ?? "keine");
            Begin();
        }
    }

    public void StartOver()
    {
        Engine = new LoopEngine(Engine.WholeTown, 1);
        Begin();
        Show(new MessagePage("titel", "anfang"));
    }

    private void Begin()
    {
        (_passed, _paused, _newsPaper.Visible) = (0, false, false);
        ClosePage();
        Save();
        Redraw();
    }

    public void Save()
    {
        // Erst daneben schreiben, dann ersetzen: Ein Absturz kostet nicht den alten Stand.
        File.WriteAllText(SavePath + ".neu", SaveGame.Write(Engine));
        File.Move(SavePath + ".neu", SavePath, overwrite: true);
        if (Achievements.Check(Engine) is { Count: > 0 } fresh)
        {
            Tell(Words.Text("ui.erfolg", string.Join(", ", fresh.Select(k => Words.Text("erfolg." + k)))));
        }
    }

    public LoopEngine? Load(TownState town)
    {
        if (!File.Exists(SavePath))
        {
            return null;
        }

        var engine = SaveGame.Read(town, File.ReadAllText(SavePath));
        if (engine is null)
        {
            File.Copy(SavePath, SavePath + ".unlesbar", overwrite: true);
        }

        return engine;
    }

    public override void _ExitTree()
    {
        Models.Free();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Quit();
        }
    }

    public void Quit()
    {
        Diary.Write(Engine, "Beendet");
        Save();
        Leave();
    }

    /// <summary>Beendet das Programm. Vorher verstummen alle Töne, sonst meldet Godot sie beim Schließen als nicht freigegeben.</summary>
    public async void Leave(int code = 0)
    {
        SetProcess(false);
        Audio.QueueFree();
        await ToSignal(GetTree().CreateTimer(0.2), SceneTreeTimer.SignalName.Timeout);
        GetTree().Quit(code);
    }
}
