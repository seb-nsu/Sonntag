using System;
using System.Linq;
using Bausteine.Testing;
using Godot;
using Sonntag.Core;

namespace Sonntag;

/// <summary>
/// Feste Szenen für Leistungsmessung und Bilder. Aufruf nach <c>--</c>:
/// <c>--spieltest=leistung --fall=tisch-voll --effekte=alle</c> misst, am besten über <c>tools/pruefen/leistung.py</c>;
/// <c>--spieltest=bild --fall=tisch-voll --bild=datei.png</c> fotografiert.
/// <c>--spieltest=texte</c> sucht auf allen Seiten, in jeder Sprache, nach abgeschnittenem Text und fehlenden Zeichen.
/// Dazu passt <c>--sparsam=an</c> für die sparsame Grafik, sonst ist sie hier aus, <c>--plakat=aus</c> zeigt das Büro ohne Druck-Shader, <c>--sprache=es</c> eine andere Sprache.
/// </summary>
public static partial class SceneRuns
{
    /// <summary>Die Fälle. „tisch-voll“ ist der schlimmste: Akt 3 kurz vor dem Bruch der Brücke.</summary>
    private static readonly string[] Cases = ["tisch", "tisch-voll", "lupe", "notizbuch"];
    private static readonly string[] _languages = ["de", "en", "es"];

    public static bool Wanted => Spieltest.Arg("spieltest") is not null || OS.GetCmdlineUserArgs().Contains("--spieltest-liste");

    public static void Start(Office office)
    {
        Spieltest.Register("leistung", () => new Leistungsmessung { Prepare = name => Set(office, name), Eigene = [Print(office), Sparse(office)] });
        Spieltest.Register("bild", () => new SceneShot { Office = office });
        Spieltest.Register("texte", () => new TextCheck { Office = office });
        Spieltest.Start(office);
    }

    /// <summary>Raster und Umrisse über dem Büro.</summary>
    private static Leistungsmessung.Effekt Print(Office office) => new("druck", () => Settings.Poster, () => Poster(office, false), () => Poster(office, true));

    /// <summary>Umgekehrt: ein Durchgang mit der sparsamen Grafik, wenn sie sonst aus ist.</summary>
    private static Leistungsmessung.Effekt Sparse(Office office) => new("sparsam", () => !Settings.Sparse, () => Thrifty(office, true), () => Thrifty(office, false), Dazu: true);

    private static void Set(Office office, string name)
    {
        if (!Cases.Contains(name))
        {
            throw new ArgumentException($"--fall={name} gibt es nicht, nur {string.Join(", ", Cases)}");
        }

        Settings.Language = Spieltest.Arg("sprache") ?? "de";
        Settings.Poster = Spieltest.Arg("plakat") != "aus";
        Settings.Sparse = Spieltest.Arg("sparsam") == "an";
        office.ClosePage();
        office.Freeze(name == "tisch-voll" ? 3 : 1, Clock.Parse(name == "tisch-voll" ? "15:59" : "12:00"));
        if (name == "lupe")
        {
            office.Show(new InspectPage(office.OnTable.First(i => i.Kind == "thermosbecher").Loss.Item.Id));
        }
        else if (name == "notizbuch")
        {
            office.Show(new NotebookPage());
        }
    }

    private static void Poster(Office office, bool on)
    {
        Settings.Poster = on;
        office.Redraw();
    }

    private static void Thrifty(Office office, bool on)
    {
        Settings.Sparse = on;
        office.Redraw();
    }

    private sealed partial class SceneShot : BildTest
    {
        public required Office Office { get; init; }

        public override void _Ready() => SceneRuns.Set(Office, Arg("fall") ?? "tisch");
    }

    private sealed partial class TextCheck : Spieltest
    {
        private static readonly (string Name, Func<Office, Page> Open)[] Pages =
        [
            ("Anfang", _ => new MessagePage("titel", "anfang")), ("Menü", _ => new MenuPage()), ("Einstellungen", _ => new SettingsPage()),
            ("Belegung", _ => new KeysPage()), ("Speicherplätze", _ => new SavesPage()), ("Erfolge", _ => new AwardsPage()), ("Lizenzen", _ => new LicencePage()), ("Kartei", _ => new IndexPage()),
            ("Telefon", _ => new PhonePage()), ("Notizbuch", _ => new NotebookPage()), ("Zeitleiste", _ => new TimelinePage()), ("Abspann", _ => new CreditsPage()),
            ("Abend", _ => new EveningPage()), ("Sonderschichten", _ => new ShiftsPage()),
        ];

        private readonly System.Collections.Generic.List<string> _found = [];
        private int _step = -1, _wait;

        public required Office Office { get; init; }

        protected override double TimeoutSeconds => 150;

        public override void _Ready() => SceneRuns.Set(Office, "tisch-voll");

        protected override void Tick(double delta)
        {
            // Ein paar Bilder warten, bis die Seite ausgelegt ist.
            if (_wait-- > 0)
            {
                return;
            }

            var finds = Office.OnTable.Select(i => i.Loss.Item.Id).ToList();
            var perLanguage = 1 + Pages.Length + finds.Count;
            if (_step >= 0)
            {
                var n = _step % perLanguage;
                var where = n == 0 ? "Tisch" : n <= Pages.Length ? Pages[n - 1].Name : $"Lupe {n - Pages.Length}";
                _found.AddRange(TextFit.Check(Office, GetViewport().GetVisibleRect()).Select(f => $"{Settings.Language} {where}: {f}"));
            }

            if (++_step == _languages.Length * perLanguage)
            {
                var lines = _found.Distinct().ToList();
                Finish(lines.Count == 0, $"{TextFit.Checked} Texte geprüft{string.Concat(lines.Select(l => "\n  " + l))}");
                return;
            }

            var step = _step % perLanguage;
            Settings.Language = _languages[_step / perLanguage];
            Office.ClosePage();
            Office.Redraw();
            if (step > 0)
            {
                Office.Show(step <= Pages.Length ? Pages[step - 1].Open(Office) : new InspectPage(finds[step - 1 - Pages.Length]));
            }

            _wait = 4;
        }
    }
}
