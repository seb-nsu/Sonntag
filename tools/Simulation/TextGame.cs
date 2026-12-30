using System.Text.RegularExpressions;
using Sonntag.Core;
using Sonntag.Core.Calls;
using Sonntag.Core.Clues;
using Sonntag.Core.Loop;
using Sonntag.Core.Simulation;
using Sonntag.Core.Text;

namespace Sonntag.Simulation;

/// <summary>Das Fundbüro als Textspiel. Regeln stehen im Kern, hier wird nur gelesen und ausgegeben.</summary>
/// <param name="save">Wird nach jedem Befehl aufgerufen.</param>
/// <param name="developer">Zeigt das Protokoll auch ohne bestätigte Kette.</param>
public sealed partial class TextGame(LoopEngine engine, TextTable texts, TextWriter output, bool developer = false, Action? save = null)
{
    private const string Help = """
        weiter                             Uhr laufen lassen, bis etwas auf den Tisch kommt
        uhr <hh:mm>                        Uhr bis zu dieser Zeit laufen lassen
        tisch                              was heute verloren ging
        lupe <nr>                          ein Fundstück untersuchen (die Uhr steht)
        kartei [name|fahrplan|stadtplan]   nachschlagen
        karten                             deine Hinweiskarten
        anruf <name> <anliegen> <karte>    anrufen, z. B. anruf moser warnen ort:bahnhof
                                           warnen (Ort), erinnern (Gegenstand), aufhalten (Zeit),
                                           ab Akt 2 verbinden (Person)
        notiz                              Notizbuch lesen
        notiz <kette> <lücke> <begriff>    Lücke füllen
        protokoll                          was wirklich geschah (nach bestätigter Kette)
        zeitleiste                         frühere Sonntage (ab dem dritten)
        vergleich <nr> <nr>                zwei Sonntage vergleichen
        merke <name>                       heutige Anrufe merken
        wiederhole <name>                  gemerkte Anrufe noch einmal führen
        schleife                           neu beginnen, es ist wieder 7:00 Uhr
        ende                               aufhören
        """;

    private readonly Dictionary<string, CallIntent> _intents = new()
    {
        ["warnen"] = CallIntent.Warn,
        ["erinnern"] = CallIntent.Remind,
        ["aufhalten"] = CallIntent.Delay,
        ["verbinden"] = CallIntent.Connect,
    };

    private readonly Wording _words = new(engine.WholeTown, key => texts.Has(key) ? texts[key] : null);

    public void Run(TextReader input)
    {
        output.WriteLine("""
            SONNTAG

            Du arbeitest im Fundbüro am Bahnhof. Auf deinem Tisch liegt, was die Stadt heute verliert.
            Dein Telefon erreicht nur Menschen, von denen schon einmal etwas hier lag.
            Um 16 Uhr geschieht etwas an der Brücke. Und morgen ist wieder heute.

            „hilfe“ zeigt alle Befehle. „weiter“ lässt die Uhr laufen.
            """);
        if (engine.State is { Number: 1, Calls.IsEmpty: true } && engine.State.Minute == engine.Town.Day.Start)
        {
            StartLoop();
        }
        else
        {
            output.WriteLine($"\n— Du machst weiter. {engine.State.Number}. Sonntag, {Clock.Format(engine.State.Minute)} Uhr. —");
        }

        while (true)
        {
            output.Write($"\n[{Clock.Format(engine.State.Minute)}] > ");
            if (input.ReadLine() is not { } line || !Execute(line))
            {
                return;
            }

            save?.Invoke();
        }
    }

    /// <summary>Führt einen Befehl aus. False beendet das Spiel.</summary>
    public bool Execute(string line)
    {
        var words = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        switch (words.FirstOrDefault()?.ToLowerInvariant())
        {
            case null:
                break;
            case "hilfe" or "?":
                output.WriteLine(Help);
                break;
            case "weiter":
                RunClock(null);
                break;
            case "uhr" when words.Length > 1 && Clock.TryParse(words[1], out var minute):
                if (minute <= engine.State.Minute)
                {
                    output.WriteLine("Zurück geht die Uhr nicht. Erst morgen, wenn wieder heute ist („schleife“).");
                }
                else
                {
                    RunClock(minute);
                }

                break;
            case "uhr":
                output.WriteLine($"Es ist {Clock.Format(engine.State.Minute)} Uhr. Vorstellen mit „uhr 08:30“.");
                break;
            case "tisch":
                ShowTable();
                break;
            case "lupe":
                Inspect(words.Length > 1 && int.TryParse(words[1], out var number) ? number : 0);
                break;
            case "kartei":
                ShowFile(words.Length > 1 ? words[1] : null);
                break;
            case "karten":
                ShowCards();
                break;
            case "anruf":
                PlaceCall(words);
                break;
            case "notiz":
                Notebook(words);
                break;
            case "protokoll":
                ShowLog();
                break;
            case "zeitleiste" or "merke" or "wiederhole" or "vergleich":
                UseTimeline(words[0].ToLowerInvariant(), words);
                break;
            case "schleife":
                var act = engine.State.Act;
                engine.NextLoop();
                StartLoop();
                if (engine.State.Act > act)
                {
                    output.WriteLine($"{texts[$"ui.neuer_akt_{engine.State.Act}_titel"]}. {texts[$"ui.neuer_akt_{engine.State.Act}_text"]}");
                }

                break;
            case "schicht" when words.Length > 1 && engine.StartShift(words[1] == "keine" ? null : words[1]):
                StartLoop();
                if (engine.Shift is { } shift)
                {
                    output.WriteLine(texts[$"schicht.{shift.Key}.text"]);
                }

                break;
            case "schicht":
                output.WriteLine(!engine.State.Finished ? "Sonderschichten gibt es erst, wenn du den Zug genommen hast." : "„schicht <name>“ beginnt eine, „schicht keine“ einen gewöhnlichen Sonntag:\n"
                    + string.Join("\n", engine.Town.Shifts.Select(s => $"  {s.Key}{(engine.State.ShiftsDone.Contains(s.Key) ? " (geschafft)" : "")}: {texts[$"schicht.{s.Key}.text"]}")));
                break;
            case "ende":
                output.WriteLine("Du schließt das Fundbüro ab.");
                return false;
            default:
                output.WriteLine("Das kenne ich nicht. „hilfe“ zeigt alle Befehle.");
                break;
        }

        return true;
    }

    private void StartLoop()
    {
        output.WriteLine($"\n— Sonntag, zum {engine.State.Number}. Mal. 7:00 Uhr. Der Tisch ist leer. {engine.CallsLeft} Anrufe. —");
    }

    // ---- Uhr und Tisch ----
    private void RunClock(int? target)
    {
        if (engine.DayOver)
        {
            output.WriteLine("Der Tag ist vorbei. „notiz“ öffnet das Notizbuch, „schleife“ beginnt von vorn.");
            return;
        }

        var bridge = engine.Town.Day.Bridge.Minute;
        while (!engine.DayOver && (target is null || engine.State.Minute < target))
        {
            var before = engine.State.Minute;
            var found = engine.AdvanceTo(before + 1);
            foreach (var item in found)
            {
                output.WriteLine($"{Clock.Format(item.Loss.Minute)}  *kling*  Auf dem Tisch liegt: {Name(item)}.");
            }

            if (engine.State.Minute == bridge)
            {
                output.WriteLine($"{Clock.Format(bridge)}  {texts[Outcomes.AtTheBridge(engine.Day)]}");
            }

            if (target is null && (found.Count > 0 || engine.State.Minute == bridge))
            {
                break;
            }
        }

        if (engine.DayOver)
        {
            EndDay();
        }
        else if (target is not null)
        {
            output.WriteLine($"Es ist {Clock.Format(engine.State.Minute)} Uhr.");
        }
    }

    private void EndDay()
    {
        output.WriteLine($"{Clock.Format(engine.State.Minute)}  Der Tag endet.");
        if (engine.Outcome is { } outcome)
        {
            output.WriteLine($"{texts[$"ui.ende_{outcome}_titel"]}. {texts[engine.Story]}");
        }

        if (engine.Shift is { Goal: not null })
        {
            output.WriteLine(engine.ShiftSolved ? "Die Aufgabe der Sonderschicht ist erfüllt." : "Die Aufgabe der Sonderschicht ist nicht erfüllt.");
        }

        if (engine.State.Left)
        {
            output.WriteLine(string.Join("\n", Epilogue.Lines(engine.Day).Select(k => texts[k])));
            return;
        }

        if (engine.LastFullLoop is { } last)
        {
            output.WriteLine($"Im Vergleich zum {last.Number}. Sonntag:");
            ShowDifference(last, engine.Current);
        }

        foreach (var r in engine.State.Refuted.Where(r => r.Loop == engine.State.Number))
        {
            output.WriteLine($"Das Notizbuch vermerkt: ohne Wirkung – {Describe(r.Call)}");
        }

        output.WriteLine("„notiz“ öffnet das Notizbuch, „schleife“ beginnt von vorn.");
    }

    private void ShowDifference(LoopRecord before, LoopRecord after)
    {
        var (gone, added) = Timeline.Compare(before, after);
        foreach (var s in gone)
        {
            output.WriteLine($"  fehlt:  {Clock.Format(s.Minute)} {texts["gegenstand." + s.Kind]}");
        }

        foreach (var s in added)
        {
            output.WriteLine($"  neu:    {Clock.Format(s.Minute)} {texts["gegenstand." + s.Kind]}");
        }

        if (gone.Count + added.Count == 0)
        {
            output.WriteLine("  Alles wie gehabt.");
        }
    }

    // ---- Zeitleiste ----
    private void UseTimeline(string command, string[] words)
    {
        if (!engine.TimelineOpen)
        {
            output.WriteLine($"Dafür musst du den Tag besser kennen. Ab dem {Timeline.FirstLoop}. Sonntag.");
            return;
        }

        var name = string.Join(' ', words.Skip(1));
        switch (command)
        {
            case "merke" when name.Length > 0:
                output.WriteLine(engine.SaveChain(name) ? $"Gemerkt: {name}." : "Heute hast du noch niemanden angerufen.");
                break;
            case "wiederhole" when engine.State.Saved.FirstOrDefault(c => c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } chain:
                var done = engine.Replay(chain);
                output.WriteLine($"Es ist {Clock.Format(engine.State.Minute)} Uhr. {done} von {chain.Calls.Length} Anrufen wiederholt."
                    + (done < chain.Calls.Length ? " Ab hier verläuft der Tag anders als damals." : ""));
                break;
            case "vergleich" when words.Length == 3 && Loop(words[1]) is { } a && Loop(words[2]) is { } b:
                ShowDifference(a, b);
                break;
            case "zeitleiste":
                foreach (var h in engine.State.History.Append(engine.Current))
                {
                    output.WriteLine($"{h.Number}. Sonntag bis {Clock.Format(h.LastMinute)}: "
                        + (h.Seen.IsEmpty ? "nichts" : string.Join(", ", h.Seen.Select(s => $"{Clock.Format(s.Minute)} {texts["gegenstand." + s.Kind]}"))));
                    foreach (var c in h.Calls)
                    {
                        output.WriteLine($"     Anruf {Describe(c)}");
                    }
                }

                output.WriteLine($"Gemerkte Anrufe: {(engine.State.Saved.IsEmpty ? "keine" : string.Join(", ", engine.State.Saved.Select(c => c.Name)))}");
                break;
            default:
                output.WriteLine("merke <name>, wiederhole <name>, vergleich <sonntag> <sonntag>. „zeitleiste“ zeigt alles.");
                break;
        }

        LoopRecord? Loop(string number) =>
            engine.State.History.Append(engine.Current).FirstOrDefault(h => h.Number.ToString() == number);
    }

    private void ShowTable()
    {
        var items = engine.TableNow.Items;
        if (items.Count == 0)
        {
            output.WriteLine("Der Tisch ist leer.");
        }

        for (var i = 0; i < items.Count; i++)
        {
            output.WriteLine($"{i + 1}. {Name(items[i])}, seit {Clock.Format(items[i].Loss.Minute)} Uhr");
        }
    }

    private void Inspect(int number)
    {
        if (engine.Inspect(number, out var cards) is not { } item)
        {
            output.WriteLine("Dieses Fundstück gibt es nicht. „tisch“ zeigt die Nummern, dann z. B. „lupe 1“.");
            return;
        }

        output.WriteLine($"{Name(item)}:");
        foreach (var clue in item.Clues)
        {
            output.WriteLine($"  · {texts.Format(clue.TextKey, clue.Args)}" + (clue.Card is null ? "" : $"  [{clue.Card.Id}]"));
        }

        if (cards.Count > 0)
        {
            output.WriteLine($"Neue Karten: {string.Join(", ", cards.Select(c => c.Id))}");
        }
    }

    // ---- Kartei ----
    private void ShowFile(string? what)
    {
        var town = engine.Town;
        switch (what?.ToLowerInvariant())
        {
            case null:
                foreach (var r in town.Residents)
                {
                    output.WriteLine($"{r.Name}{(engine.State.Connections.Contains(r.Id) ? "  (erreichbar)" : "")}");
                }

                output.WriteLine("Mehr mit „kartei <name>“, „kartei fahrplan“, „kartei stadtplan“.");
                break;
            case "fahrplan":
                foreach (var line in town.Lines)
                {
                    output.WriteLine($"Linie {line.Number}: {string.Join(" – ", line.Stops.Select(s => texts["ort." + s]))}. "
                        + $"Ab {texts["ort." + line.Stops[0]]}: {string.Join(", ", line.Departures.Select(Clock.Format))} Uhr");
                }

                break;
            case "stadtplan":
                foreach (var p in town.Paths)
                {
                    output.WriteLine($"{texts["ort." + p.A]} – {texts["ort." + p.B]}: {p.Minutes} Minuten zu Fuß");
                }

                foreach (var p in town.Places)
                {
                    foreach (var s in p.Spots)
                    {
                        output.WriteLine($"{texts["ort." + p.Key]}: {texts["stelle." + s.Key]}{(s.Residue is null ? "" : ", " + texts["plan." + s.Residue])}");
                    }
                }

                break;
            default:
                if (FindResident(what) is not { } id)
                {
                    output.WriteLine("Unter diesem Namen steht nichts in der Kartei.");
                    break;
                }

                var person = town.Resident(id);
                output.WriteLine($"{person.Name}: {(engine.State.Connections.Contains(id) ? "erreichbar" : "nicht erreichbar, es lag noch nichts von dieser Person hier")}");
                foreach (var n in person.Notes)
                {
                    output.WriteLine($"  · {texts["kartei." + n.Key]}{(n.Cards.Count == 0 ? "" : $"  [{string.Join("] [", n.Cards)}]")}");
                }

                break;
        }
    }

    private void ShowCards()
    {
        foreach (var r in engine.Town.Residents)
        {
            var cards = CallValidator.CardsFor(engine.Town, engine.State, r.Id);
            if (cards.Count > 0)
            {
                output.WriteLine($"{r.Name}: {string.Join(", ", cards)}");
            }
        }
    }

    // ---- Telefon ----
    private void PlaceCall(string[] words)
    {
        if (words.Length != 4 || !_intents.TryGetValue(words[2].ToLowerInvariant(), out var intent))
        {
            output.WriteLine("So geht ein Anruf: anruf <name> <warnen|erinnern|aufhalten|verbinden> <karte>. „karten“ zeigt deine Karten.");
            return;
        }

        if (FindResident(words[1]) is not { } id)
        {
            output.WriteLine("Unter diesem Namen steht nichts in der Kartei.");
            return;
        }

        var problem = engine.PlaceCall(id, intent, words[3].ToLowerInvariant());
        output.WriteLine(problem switch
        {
            CallProblem.None => $"Du wählst. Es wird abgenommen, du sagst, was du weißt. {(engine.CallsLeft == 1 ? "Noch ein Anruf" : engine.CallsLeft == 0 ? "Kein Anruf mehr" : $"Noch {engine.CallsLeft} Anrufe")} heute.",
            CallProblem.DayOver => "Der Tag ist vorbei.",
            CallProblem.NoCallsLeft => "Die Leitung bleibt still. Mehr Anrufe gibt es heute nicht.",
            CallProblem.ShiftForbids => "Die Sonderschicht erlaubt diesen Anruf nicht.",
            CallProblem.NotReachable => "Kein Freizeichen. Von dieser Person lag noch nichts auf deinem Tisch.",
            CallProblem.IntentLocked => "Dafür kennst du die Stadt noch nicht gut genug.",
            CallProblem.UnknownCard => "Diese Karte hast du nicht. „karten“ zeigt deine Karten.",
            CallProblem.WrongCardKind => "Die Karte passt nicht zum Anliegen: warnen braucht einen Ort, erinnern einen Gegenstand, aufhalten eine Zeit, verbinden eine andere Person.",
            _ => "Diese Karte hat mit der Person nichts zu tun.",
        });
    }

    private string Describe(Call call) =>
        $"{Clock.Format(call.Minute)} {engine.Town.Resident(call.ResidentId).Name}, "
        + $"{_intents.First(i => i.Value == call.Intent).Key}, {call.ClueCardId}";

    // ---- Notizbuch ----
    private void Notebook(string[] words)
    {
        if (words.Length < 4)
        {
            ShowNotebook();
            return;
        }

        var typed = string.Join(' ', words[3..]);
        var term = engine.KnownTerms.FirstOrDefault(t =>
            t.Equals(typed, StringComparison.OrdinalIgnoreCase) || TermName(t).Equals(typed, StringComparison.OrdinalIgnoreCase));
        output.WriteLine(engine.Fill(words[1].ToLowerInvariant(), words[2].ToLowerInvariant(), term ?? "") switch
        {
            NoteResult.Noted => "Eingetragen.",
            NoteResult.OneWrong => "Eingetragen. Eines stimmt noch nicht.",
            NoteResult.Confirmed => "*Stempel* Die Kette ist bestätigt. „protokoll“ zeigt, wie alles zusammenhing.",
            NoteResult.AlreadyConfirmed => "Diese Kette ist schon bestätigt.",
            NoteResult.UnknownBlank => "Diese Kette oder Lücke gibt es nicht. „notiz“ zeigt alle.",
            _ => "Dafür hast du noch keine Spur. „notiz“ zeigt deine Begriffe.",
        });
        if (engine.ActComplete)
        {
            output.WriteLine($"{texts[$"ui.akt_{engine.State.Act}_titel"]}. {texts[$"ui.akt_{engine.State.Act}_text"]}");
        }
    }

    private void ShowNotebook()
    {
        foreach (var entry in engine.Town.Notebook)
        {
            var filled = engine.Filled(entry.Chain);
            var done = engine.State.Confirmed.Contains(entry.Chain);
            output.WriteLine($"{texts["kette." + entry.Chain]} ({entry.Chain}){(done ? "  *bestätigt*" : "")}");
            output.WriteLine("  " + BlankPattern().Replace(texts[entry.Sentence], m =>
                filled.TryGetValue(m.Groups[1].Value, out var t) ? done ? TermName(t) : $"[{m.Groups[1].Value}: {TermName(t)}]" : $"[{m.Groups[1].Value}: ?]"));
        }

        output.WriteLine($"Deine Begriffe: {string.Join(", ", engine.KnownTerms.Select(t => TermName(t) == t ? t : $"{t} ({TermName(t)})"))}");
        foreach (var r in engine.State.Refuted)
        {
            output.WriteLine($"Ohne Wirkung, {r.Loop}. Sonntag: {Describe(r.Call)}");
        }
    }

    private void ShowLog()
    {
        if (developer)
        {
            foreach (var e in engine.Day.Log.Events.Where(e => e.Minute <= engine.State.Minute))
            {
                output.WriteLine($"{e.Id,3}  {_words.Event(e)}{(e.CauseIds.IsEmpty ? "" : $"  (wegen {string.Join(", ", e.CauseIds)})")}");
            }

            return;
        }

        if (engine.State.Confirmed.IsEmpty)
        {
            output.WriteLine("Das weißt du noch nicht. Bestätige erst eine Kette im Notizbuch.");
        }

        foreach (var chain in engine.State.Confirmed.Order(StringComparer.Ordinal))
        {
            output.WriteLine($"{texts["kette." + chain]}:");
            foreach (var e in engine.CausesOf(chain))
            {
                output.WriteLine($"  {_words.Event(e)}");
            }
        }
    }

    // ---- Namen ----
    private string Name(FoundItem item) => _words.Item(item.Kind);

    private string TermName(string term) => _words.Term(term);

    private int? FindResident(string name) =>
        engine.Town.Residents.FirstOrDefault(r =>
            r.Key.Equals(name, StringComparison.OrdinalIgnoreCase)
            || r.Name.Split(' ').Any(part => part.Equals(name, StringComparison.OrdinalIgnoreCase)))?.Id;

    [GeneratedRegex(@"\[(\w+)\]")]
    private static partial Regex BlankPattern();
}
