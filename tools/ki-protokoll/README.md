# KI-Protokoll

`ki_protokoll.py` führt Buch über jede KI-Erzeugung eines Spiels: Werkzeug und Modell, Prompt, Referenzen,
Datei, Status (ok, leer, verworfen), Kosten und unter welcher Kostenfreigabe sie lief. Es kommt aus Couch Quest
(`tools/ki_protokoll.py`, Stand 04.12.2026) und ist hier projektneutral: Pfade kommen als Parameter, ohne
Abhängigkeiten außer Python 3.10+.

## Wozu

- **Steam:** Beim Einreichen fragt Steam, ob und wie KI eingesetzt wurde. Unterschieden wird zwischen Inhalten,
  die vorab mit KI erzeugt wurden (Grafik, Ton, Text, Modelle), und KI, die erst beim Spielen Inhalte erzeugt.
  Vorab erzeugte Inhalte muss man beschreiben, und man sichert zu, dass sie keine fremden Rechte verletzen. Das
  Protokoll ist die Grundlage für diese Angaben: welche Dateien aus welchem Werkzeug stammen, was nachgearbeitet
  wurde, ob die Ähnlichkeit zu fremden Werken geprüft ist. Two behind the wheel nennt die Regeln in GDD 15.5:
  Gemini nur für Entwürfe, Meshy nur als Referenz.
- **Kosten:** `summe` zeigt den Verbrauch je Freigabe. `eintragen` meldet, sobald 70 % einer Grenze erreicht sind
  und wenn eine Grenze überschritten ist.

## Dateien im Projekt

Aufruf aus der Projekt-Wurzel. Standardpfade, jeweils über Parameter oder Umgebung änderbar:

| Datei | Parameter | Umgebung | Standard |
| --- | --- | --- | --- |
| Protokoll | `--protokoll` | `KI_PROTOKOLL` | `docs/ki-protokoll.csv` |
| Freigaben | `--freigaben` | `KI_FREIGABEN` | `docs/ki-freigaben.csv` |

Die Freigaben-Datei ist eine CSV-Datei mit Semikolon:

    Freigabe;Grenze;Einheit;Wortlaut
    meshy-dezember;300;Credits;„Für Dezember sind 300 Meshy-Credits frei.“

`Einheit` ist `$` oder `Credits`. `Wortlaut` hält die Freigabe wörtlich fest.

Das MCP gemini-bild schreibt eigene Zeilen in sein Bildverzeichnis (`eingang/gemini/ki_protokoll.csv`). Bilder,
die ins Spiel übernommen werden, gehören mit ins Protokoll des Projekts.

## Aufrufe

    python E:/Claude/Spiele-Basis/werkzeuge/ki-protokoll/ki_protokoll.py eintragen --werkzeug "Meshy Rig" --prompt "Gepard" --kosten 20 --freigabe meshy-dezember
    python E:/Claude/Spiele-Basis/werkzeuge/ki-protokoll/ki_protokoll.py summe
    python E:/Claude/Spiele-Basis/werkzeuge/ki-protokoll/ki_protokoll.py --pruefen

`--pruefen` prüft die Freigaben-Datei und führt einen Selbsttest aus. Das Ergebnis ist 1 bei Fehlern und passt so
in die CI. In der Windows-Konsole `PYTHONUTF8=1` setzen, damit Umlaute ankommen.

Getestet am 04.12.2026 in `eingang/grafik-test`: Eintrag mit 70-%-Meldung, Summe und Selbsttest.
