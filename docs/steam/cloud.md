# Spielstände in der Steam-Cloud

Stand 30.12.2026. Vorbereitet, aber noch nicht eingerichtet: Dafür braucht es die App-Nummer.

Das Spiel braucht dafür keinen Code. Steam kann Dateien selbst abgleichen („Auto-Cloud“), eingestellt wird das in Steamworks
unter „Steam Cloud“ ([Anleitung](https://partner.steamgames.com/doc/features/cloud)).

| Root | Subdirectory | Pattern | OS |
| --- | --- | --- | --- |
| `WinAppDataRoaming` | `Godot/app_userdata/Sonntag` | `sonntag.json` | All OSes |
| `WinAppDataRoaming` | `Godot/app_userdata/Sonntag` | `sonntag-2.json` | All OSes |
| `WinAppDataRoaming` | `Godot/app_userdata/Sonntag` | `sonntag-3.json` | All OSes |
| `WinAppDataRoaming` | `Godot/app_userdata/Sonntag` | `sonntag.json.erfolge` | All OSes |

Dazu ein „Root Override“, damit Linux und Steam Deck dieselben Stände sehen:

| Original Root | OS | New Root | Add/Replace Path | Replace Path |
| --- | --- | --- | --- | --- |
| `WinAppDataRoaming` | Linux | `LinuxXdgDataHome` | `godot/app_userdata/Sonntag` | an |

Unter Linux heißt der Ordner `godot`, klein geschrieben. Deshalb ersetzt der Eintrag den ganzen Pfad.

- Die Plätze 2 und 3 gibt es erst mit den drei Speicherplätzen. Ein Eintrag ohne Datei schadet nicht.
- `einstellungen.cfg` bleibt absichtlich draußen. Lautstärke, Schriftgröße und „Sparsame Grafik“ gehören zum Gerät.
- Die Demo bekommt eine eigene App-Nummer und dort nur `sonntag-demo.json`.
- Grenzen: 1 MB und 10 Dateien je Person genügen. Ein Spielstand hat wenige Kilobyte.
- Vor dem Einrichten entscheiden, ob das Spiel noch umbenannt wird. „Sonntag“ ist ein Arbeitstitel, und der Ordner heißt wie
  das Projekt. Ein neuer Name in `project.godot` ändert den Pfad, und alte Stände wären nicht mehr da.

## Prüfen, sobald es die App-Nummer gibt

1. Auf Rechner A spielen, beenden, warten, bis Steam „Aktuell“ zeigt.
2. Auf dem Steam Deck starten: Der Spielstand und die Erfolge sind da, die Einstellungen sind die des Decks.
