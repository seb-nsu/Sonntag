# Hinweise für Claude

Sonntag (Arbeitstitel) ist ein Deduktionsspiel in einer Zeitschleife (Godot 4.7.2 .NET, C#, .NET 10).
Antworten auf Deutsch, schlicht und praxisnah.

Allgemeine Regeln für alle Spiele (Kosten, Freigaben, Ablage auf dem Spiele-PC, Umgang mit `werkzeuge`) stehen in
`E:\Claude\Spiele-Basis\CLAUDE.md`. Liegt das Repo unter `Spiele-Basis\projekte`, lädt Claude Code sie automatisch;
sonst zu Beginn lesen. In Cloud-Sitzungen gibt es sie nicht, dort gilt mindestens: KI-Kosten vorher schätzen und
eine Grenze nennen; Push, Löschen und Bezahlen nur nach wörtlicher Freigabe.

## Vor jeder Arbeit lesen

- `docs/konzept.md`: Regeln, Startwerte, Phasen. Die Code-Regeln stehen in Abschnitt 6 („Verbindliche Regeln für den Code“).
- `docs/entscheidungen.md`: was seitdem entschieden oder ergänzt wurde. Weicht es vom Konzept ab, gilt es.
- `docs/berichte/`: Bericht je Phase.

## Aufbau

- `core/`: alle Regeln, ohne Godot. `Simulation/DaySimulator` rechnet den Tag, `Clues/ClueBuilder` leitet Spuren aus dem
  Protokoll ab, `Loop/LoopEngine` führt eine Partie (Uhr, Tisch, Lupe, Telefon, Notizbuch).
- `game/`: Godot-Projekt (`project.godot` liegt hier, nicht in der Wurzel). Eine Szene (`Office`), alles andere baut `game/src` aus Code: `Desk` den Raum, je Ansicht eine `Page`. `game/data/` enthält Stadt,
  Ketten und Startwerte, `game/locale/texts.csv` alle Texte (Englisch und Deutsch).
- `tools/Simulation`: das Textspiel. Es zeigt nur an, Regeln gehören in den Kern. Übrige Werkzeuge: `tools/README.md`.
- `tests/`: xUnit, laufen ohne Godot mit den echten Spieldaten.

## Arbeitsweise im Repo

- Vor jedem Commit: `python tools/alles_pruefen.py` (unter Windows `py -3`),
  `dotnet build game/Sonntag.sln -warnaserror`, `dotnet test tests/Sonntag.Core.Tests`,
  `dotnet run --project tools/Simulation -- --pruefen` und nach Änderungen an `game/` den Klick-Test (`tools/README.md`).
- Neue Kette: `game/data/chains/<key>.json` und `game/data/notebook/<key>.json`, Texte in beiden Sprachen. Tippfehler in
  Verweisen meldet das Laden. `solutions` ist nur für Tests, die Simulation liest es nie.
- Neue Simulationsregel: Kennung in `Simulation/Rules.cs`, Text `ereignis.<kennung>`, jedes Ereignis mit Ursache.
- `StableHash` nicht ändern. Zufall nur darüber, nie über `System.Random`.
- Erzeugte Dateien (z. B. `game/data/lizenzen.json`) neu erzeugen statt von Hand zu bearbeiten.
- Vor dem Push pullen. PRs mit großen Binärdateien (Ton, Bögen) per Squash mergen.
- Lizenzen: Jede Schrift und jedes Addon, das im Export steckt, mit Lizenztext nach `licenses/` und in
  `licenses/liste.csv`.
