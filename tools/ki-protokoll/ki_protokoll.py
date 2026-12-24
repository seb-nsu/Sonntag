#!/usr/bin/env python3
"""KI-Protokoll mit Status, Kosten und Freigabe, für jedes Spiel (übernommen aus Couch Quest, 04.12.2026).

Jede KI-Erzeugung kommt ins Protokoll, auch Chat-Bilder, Meshy-Aufgaben und leere Antworten. Daraus ergeben
sich die KI-Angaben für Steam (welche Inhalte mit KI erzeugt sind, siehe README.md) und der Verbrauch je
Kostenfreigabe. Das Werkzeug liegt zentral, die Dateien liegen im Projekt, aus dessen Wurzel man es aufruft:

  Protokoll  --protokoll DATEI, sonst Umgebung KI_PROTOKOLL, sonst docs/ki-protokoll.csv
  Freigaben  --freigaben DATEI, sonst Umgebung KI_FREIGABEN, sonst docs/ki-freigaben.csv
             (Spalten Freigabe;Grenze;Einheit;Wortlaut; fehlt die Datei, gibt es keine Grenzen)

Spalten: Datum;Werkzeug und Modell;Prompt;Referenzen;Datei;Status;Kosten;Freigabe;Nacharbeit;Ähnlichkeitsprüfung
- Status: ok, leer (keine oder unbrauchbare Antwort), verworfen (Bild da, nicht genommen)
- Kosten: Zahl in der Einheit der Freigabe ($ oder Credits), auch für leere und verworfene Läufe
- Freigabe: Kennung aus der Freigaben-Datei, leer für Kostenloses (z. B. Bilder aus dem eigenen Gemini-Chat)
- Nacharbeit: was von Hand nachgearbeitet wurde; Ähnlichkeitsprüfung: „ok“, wenn geprüft ist, dass das Ergebnis
  keinem fremden Werk zu nahe kommt (Pflicht bei Parodien und bekannten Vorbildern)
Ältere Zeilen mit fünf Spalten bleiben gültig (Status, Kosten, Freigabe leer).

Aufrufe:
  python E:/Claude/Spiele-Basis/werkzeuge/ki-protokoll/ki_protokoll.py [--protokoll D] [--freigaben D] eintragen \\
          --werkzeug "Meshy Rig" --prompt "Gepard" --kosten 20 --freigabe meshy-dezember \\
          [--status ok] [--datei pfad] [--referenzen a.png,b.png]
  python …/ki_protokoll.py summe          # Verbrauch je Freigabe, Meldung ab 70 %
  python …/ki_protokoll.py --pruefen      # Freigaben-Datei und Selbsttest (etwa in der CI)
"""
import argparse
import csv
import os
import sys
import tempfile
from datetime import datetime
from pathlib import Path

PROTOKOLL = Path(os.environ.get("KI_PROTOKOLL", "docs/ki-protokoll.csv"))
FREIGABEN = Path(os.environ.get("KI_FREIGABEN", "docs/ki-freigaben.csv"))
KOPF = ["Datum", "Werkzeug und Modell", "Prompt", "Referenzen", "Datei", "Status", "Kosten", "Freigabe",
        "Nacharbeit", "Ähnlichkeitsprüfung"]
STATUS = ("ok", "leer", "verworfen")
MELDEGRENZE = 0.7


def _sauber(text) -> str:
    return str(text).replace(";", ",").replace("\n", " ").strip()


def freigaben(pfad: Path = None) -> dict:
    pfad = pfad or FREIGABEN
    if not pfad.exists():
        return {}
    with pfad.open(encoding="utf-8", newline="") as f:
        return {z["Freigabe"]: z for z in csv.DictReader(f, delimiter=";")}


def eintragen(werkzeug: str, prompt: str, *, datei="", referenzen=(), status="ok", kosten=0.0,
              freigabe="", nacharbeit="", aehnlich="", protokoll: Path = None) -> list[str]:
    """Schreibt eine Zeile und gibt Meldungen zurück (unbekannte Freigabe, 70 % erreicht, Grenze überschritten)."""
    if status not in STATUS:
        raise ValueError(f"Status {status!r}, erlaubt: {', '.join(STATUS)}")
    protokoll = protokoll or PROTOKOLL
    meldungen = []
    bekannt = freigaben()
    if freigabe and freigabe not in bekannt:
        meldungen.append(f"Freigabe {freigabe!r} steht nicht in {FREIGABEN}: vor dem nächsten Lauf klären")
    vorher = verbrauch(protokoll).get(freigabe, 0.0)
    protokoll.parent.mkdir(parents=True, exist_ok=True)
    neu = not protokoll.exists()
    with protokoll.open("a", encoding="utf-8", newline="\n") as f:
        if neu:
            f.write(";".join(KOPF) + "\n")
        f.write(";".join([f"{datetime.now():%Y-%m-%d %H:%M}", _sauber(werkzeug), _sauber(prompt),
                          _sauber(", ".join(referenzen)), _sauber(datei), status,
                          f"{float(kosten):g}", _sauber(freigabe), _sauber(nacharbeit), _sauber(aehnlich)]) + "\n")
    if freigabe in bekannt:
        grenze = float(bekannt[freigabe]["Grenze"])
        nachher = vorher + float(kosten)
        einheit = bekannt[freigabe]["Einheit"]
        if nachher > grenze:
            meldungen.append(f"{freigabe}: {nachher:g} von {grenze:g} {einheit}, Grenze überschritten. Stopp und melden")
        elif vorher < MELDEGRENZE * grenze <= nachher:
            meldungen.append(f"{freigabe}: {nachher:g} von {grenze:g} {einheit} ({nachher / grenze:.0%}), "
                             "70 % erreicht. Melden")
    return meldungen


def verbrauch(protokoll: Path = None) -> dict:
    protokoll = protokoll or PROTOKOLL
    summe: dict = {}
    if not protokoll.exists():
        return summe
    with protokoll.open(encoding="utf-8", newline="") as f:
        for z in csv.reader(f, delimiter=";"):
            if not z or z[0] == "Datum" or len(z) < 8:
                continue
            try:
                summe[z[7]] = summe.get(z[7], 0.0) + float(z[6] or 0)
            except ValueError:
                continue
    return summe


def summe_zeigen(protokoll: Path = None) -> int:
    protokoll = protokoll or PROTOKOLL
    bekannt = freigaben()
    v = verbrauch(protokoll)
    print(f"Protokoll: {protokoll}{'' if protokoll.exists() else ' (noch keins)'}")
    for name, f in bekannt.items():
        grenze = float(f["Grenze"])
        anteil = v.get(name, 0.0) / grenze if grenze else 0
        marke = "  ÜBER DER GRENZE" if anteil > 1 else ("  ab 70 %: melden" if anteil >= MELDEGRENZE else "")
        print(f"  {name:22} {v.get(name, 0.0):8g} von {grenze:g} {f['Einheit']:8} {anteil:5.0%}{marke}")
    for name in sorted(set(v) - set(bekannt) - {""}):
        print(f"  {name:22} {v[name]:8g}  ohne Eintrag in {FREIGABEN}")
    return 0


def pruefen() -> int:
    fehler = []
    try:
        bekannt = freigaben()
    except (OSError, KeyError) as e:
        print(f"FEHLER {FREIGABEN} nicht lesbar: {e}")
        return 1
    for name, f in bekannt.items():
        try:
            float(f["Grenze"])
        except (TypeError, ValueError):
            fehler.append(f"{name}: Grenze {f['Grenze']!r} ist keine Zahl")
        if f["Einheit"] not in ("$", "Credits"):
            fehler.append(f"{name}: Einheit {f['Einheit']!r}, erlaubt sind $ und Credits")
        if not (f.get("Wortlaut") or "").strip():
            fehler.append(f"{name}: wörtliche Freigabe fehlt")
    # Selbsttest auf einer Probedatei: 70-%-Meldung genau einmal, Überschreitung, alte Zeilen mit 5 Spalten
    name, grenze = "selbsttest", 100.0
    with tempfile.TemporaryDirectory() as tmp:
        fp = Path(tmp) / "freigaben.csv"
        fp.write_text("Freigabe;Grenze;Einheit;Wortlaut\nselbsttest;100;Credits;Test\n", encoding="utf-8")
        fehler += _selbsttest(fp, name, grenze)
    for z in fehler:
        print("FEHLER", z)
    print(f"{len(bekannt)} Freigaben, Selbsttest {'ok' if not fehler else 'fehlgeschlagen'}")
    return 1 if fehler else 0


def _selbsttest(fp, name, grenze):
    global FREIGABEN
    alt, FREIGABEN, fehler = FREIGABEN, fp, []
    with tempfile.TemporaryDirectory() as tmp:
        p = Path(tmp) / "ki_protokoll.csv"
        p.write_text("Datum;Werkzeug und Modell;Prompt;Referenzen;Datei\n2026-11-20 10:00;Gemini;alt;;x.png\n",
                     encoding="utf-8")
        m1 = eintragen("Test", "a", kosten=grenze * 0.5, freigabe=name, protokoll=p)
        m2 = eintragen("Test", "b", kosten=grenze * 0.25, freigabe=name, protokoll=p, status="leer")
        m3 = eintragen("Test", "c", kosten=grenze * 0.1, freigabe=name, protokoll=p)
        m4 = eintragen("Test", "d", kosten=grenze * 0.2, freigabe=name, protokoll=p, status="verworfen")
        if m1 or len(m2) != 1 or "70 %" not in m2[0] or m3 or len(m4) != 1 or "überschritten" not in m4[0]:
            fehler.append(f"Selbsttest Meldungen falsch: {m1} {m2} {m3} {m4}")
        if abs(verbrauch(p).get(name, 0) - grenze * 1.05) > 1e-6:
            fehler.append(f"Selbsttest Summe falsch: {verbrauch(p)}")
    FREIGABEN = alt
    return fehler


def main() -> int:
    global PROTOKOLL, FREIGABEN
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--protokoll", type=Path, help="Protokolldatei (CSV)")
    ap.add_argument("--freigaben", type=Path, help="Freigaben-Datei (CSV)")
    ap.add_argument("--pruefen", action="store_true", help="Freigaben-Datei prüfen und Selbsttest")
    unter = ap.add_subparsers(dest="befehl")
    e = unter.add_parser("eintragen")
    e.add_argument("--werkzeug", required=True)
    e.add_argument("--prompt", required=True)
    e.add_argument("--kosten", type=float, default=0.0)
    e.add_argument("--freigabe", default="")
    e.add_argument("--status", default="ok", choices=STATUS)
    e.add_argument("--datei", default="")
    e.add_argument("--referenzen", default="")
    e.add_argument("--nacharbeit", default="")
    e.add_argument("--aehnlich", default="", help="Ähnlichkeitsprüfung, z. B. ok")
    unter.add_parser("summe")
    a = ap.parse_args()
    PROTOKOLL = a.protokoll or PROTOKOLL
    FREIGABEN = a.freigaben or FREIGABEN
    if a.pruefen:
        return pruefen()
    if a.befehl == "eintragen":
        refs = [r for r in a.referenzen.split(",") if r]
        for m in eintragen(a.werkzeug, a.prompt, datei=a.datei, referenzen=refs, status=a.status,
                           kosten=a.kosten, freigabe=a.freigabe,
                           nacharbeit=a.nacharbeit, aehnlich=a.aehnlich):
            print("MELDUNG", m)
        return 0
    return summe_zeigen()


if __name__ == "__main__":
    sys.exit(main())
