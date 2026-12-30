# Werkzeuge

Am 23.12.2026 aus der Spiele-Basis kopiert. Im Kopf mancher Skripte stehen noch die Pfade der Spiele-Basis, die Aufrufe
hier gelten für dieses Repo. Allgemeine Verbesserungen gehören zusätzlich in die Spiele-Basis (mit Freigabe).

| Werkzeug | Wofür | Aufruf |
| --- | --- | --- |
| `Simulation/`, `textspiel.ps1` | das Textspiel (eigen) | `powershell -ExecutionPolicy Bypass -File tools/textspiel.ps1` |
| `spielen.ps1` | baut und startet das Godot-Spiel (eigen) | `powershell -ExecutionPolicy Bypass -File tools/spielen.ps1` |
| `Simulation/` mit `--pruefen` | Fairness-Bericht aller Ketten (eigen) | `dotnet run --project tools/Simulation -- --pruefen` |
| `spielen.ps1 -- --klick-test` | spielt Akt 1 bis 3 über die Oberfläche, mit `--bilder=<ordner>` samt Bildern, mit `--nur=schicht,spanisch` nur die mit diesen Namen | siehe `game/src/TestRun.cs` |
| `buero/texturen.py` | errechnet die Oberflächen des Büros nach `game/textures` (eigen, braucht numpy und Pillow) | `py -3 tools/buero/texturen.py` |
| `buero/buero_bauen.py` | baut das Büro in Blender nach `game/models/buero.glb` (eigen) | `blender -b --factory-startup -P tools/buero/buero_bauen.py` |
| `buero/druckbogen.py` | zeichnet alle Papiere der Fundstücke nach `game/textures/druckbogen.png` (eigen, braucht numpy und Pillow) | `py -3 tools/buero/druckbogen.py` |
| `buero/fundstuecke.py` | baut die Fundstücke in Blender nach `game/models/fundstuecke.glb` (eigen) | `blender -b --factory-startup -P tools/buero/fundstuecke.py`, oder mit dem Paket `bpy` ohne Blender: `py -3 tools/buero/fundstuecke.py` |
| `ton/geraeusche_schneiden.py` | schneidet Geräusche aus Stable Audio 3 nach `game/sounds` zu (eigen, braucht numpy und ffmpeg) | `py -3 tools/ton/geraeusche_schneiden.py <ordner mit rohfassungen>` |
| `spielen.ps1 -- --fundstuecke` | legt mit `--bilder=<ordner>` alle Fundstücke auf ein Bild | siehe `game/src/TestRun.cs` |
| `spielen.ps1 -- --tempo` | misst die Bildrate von Tisch, Lupe und Notizbuch; mit `--gpu-index 1` vor dem `--` auf dem zweiten Grafikchip | `powershell -ExecutionPolicy Bypass -File tools\spielen.ps1 -- --tempo` |
| `pruefen/leistung.py` | misst die Zeit der Grafikkarte je Szene, und je Effekt, mit `--sparsam` für die sparsame Grafik, Ergebnisse in `docs/grafik/leistung.md` | `py -3 tools/pruefen/leistung.py --projekt game --faelle tisch-voll --sekunden 2 --effekte alle --gpu-index 1` |
| `pruefen/spieltests.py` | sucht auf allen Seiten nach abgeschnittenem Text | `py -3 tools/pruefen/spieltests.py --projekt game --fenster texte` |
| `pruefen/mutanten.py` | baut absichtlich Fehler in Kopien des Kerns ein und meldet, welche kein Test bemerkt; Tabelle in `mutanten.json`. Nach Änderungen an Regeln oder Tests, dauert rund zwei Minuten | `py -3 tools/pruefen/mutanten.py` |
| `pruefen/bildvergleich.py` | zeigt, ob eine Änderung das Bild von Tisch, Lupe oder Notizbuch verändert hat (braucht numpy und Pillow). Vor der Änderung mit `--aktualisieren` aufrufen (eigen) | `py -3 tools/pruefen/bildvergleich.py` |
| `pruefen/pruefpaket.py` | packt Konzept, Texte, Fälle und Bilder, damit fremde KI-Modelle das Spiel bewerten; Ablauf in `docs/pruefpaket/prompts/LIESMICH.md` (braucht Pillow und PyYAML) | `py -3 tools/pruefen/pruefpaket.py docs/pruefpaket/paket.yaml build/pruefpaket` |
| `pruefen/export.py` | baut die exportierte Fassung und spielt sie mit dem Klick-Test durch (eigen) | `py -3 tools/pruefen/export.py` |
| `buero/ao_backen.py` | rechnet die Verdeckung des Büros vor, für die sparsame Grafik; nach jeder Änderung an `buero.glb` (eigen) | `blender -b --factory-startup -P tools/buero/ao_backen.py` |
| `ton/musik_schneiden.py` | schneidet die ACE-Step-Rohlinge nach `game/music` zu (eigen) | `py -3 tools/ton/musik_schneiden.py <ordner>` |
| `ton/telefonstimmen.py` | erzeugt die Telefonstimmen mit Fish Audio, **kostet Guthaben** (eigen) | `py -3 tools/ton/telefonstimmen.py <arbeitsordner> --trocken` |
| `spielen.ps1 -- --demo` | die Demo: nur Akt 1, eigener Spielstand; Export über „Windows Demo“ | `powershell -ExecutionPolicy Bypass -File tools\spielen.ps1 -- --demo` |
| `spielen.ps1 -- --mitschrift` | schreibt mit, was gespielt wird, für Tests mit Fremden | siehe `docs/test-mit-fremden.md` |
| `alles_pruefen.py` | alle Prüfungen vor dem Commit | `py -3 tools/alles_pruefen.py` |
| `lizenzen_beilegen.py` | Lizenzen neben den Build und nach `game/data/lizenzen.json` | über `alles_pruefen.py --erzeugen` |
| `godot-finden.ps1`, `.sh` | findet Godot laut `.godot-version` | wird eingebunden |
| `setup-cloud.sh` | Godot und .NET 10 für Claude in der Cloud | `bash tools/setup-cloud.sh` |
| `ci/geheimnisse.sh` | sucht in der ganzen Historie nach Schlüsseln (Gitleaks) | siehe `.github/workflows/ci.yml` |
| `ci/coverage.py` | Testabdeckung für die CI | siehe `.github/workflows/ci.yml` |
| `ton/stable_audio_sfx.py` | Geräusche, lokal über ComfyUI | `py -3 tools/ton/stable_audio_sfx.py --text "…" --sekunden 1 --aus …` |
| `ton/ace_step.py` | Musik, lokal über ComfyUI | `py -3 tools/ton/ace_step.py --tags "…" --aus …` |
| `ton/loop.py` | Musik auf ganze Takte schneiden (braucht numpy) | `py -3 tools/ton/loop.py roh.flac aus.ogg --bpm 90 --takte 32` |
| `ki-protokoll/ki_protokoll.py` | jede KI-Erzeugung mit Kosten festhalten, Grundlage für die Angaben bei Steam | `py -3 tools/ki-protokoll/ki_protokoll.py eintragen …` |
| `steam/` | Maße der Steam-Bilder prüfen | `powershell -File tools/steam/steam-bilder.ps1 <ordner>` |

Unter `game/addons/` liegen Aseprite Wizard, GdUnit4 und godot-ai aus der Vorlage. Der Ablauf für den Test mit Fremden
steht in `docs/test-mit-fremden.md`.

Nicht kopiert, weil das Konzept sie nicht oder erst später braucht: Stimmen (`fish_tts.py`, `mund_kurve.py`, E-05 empfiehlt
Laute statt Sprache), die Pixel- und Lauf-Werkzeuge (keine Figuren), Dialogue Manager, LimboAI, Phantom Camera, Terrain3D.
Blender, Blockbench und Aseprite sind auf dem Spiele-PC installiert.
