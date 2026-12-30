#!/usr/bin/env python3
"""Leistungsmessung über mehrere Fälle (Level, Biome, Gegnerzahlen) mit einer Vergleichstabelle.

    py -3 tools/pruefen/leistung.py --projekt game --faelle strand,hafen,vulkan [--sekunden 20] [--csv leistung.csv]
    py -3 tools/pruefen/leistung.py --projekt game --faelle strand --vergleich alt.csv
    py -3 tools/pruefen/leistung.py --projekt game --faelle strand --effekte alle        # oder ssao,glow,schatten
    py -3 tools/pruefen/leistung.py --projekt game --faelle strand --gpu-index 1 --aufloesung 1280x720   # andere Grafikkarte
    py -3 tools/pruefen/leistung.py --projekt game --faelle strand --schalter="--spieler=8 --seed=2"     # Schalter des Spiels

Startet je Fall das Spiel mit Fenster und „-- --spieltest=leistung --fall=… --csv=… --sekunden=…“ (Baustein
Testing/Leistungsmessung.cs). Das Spiel stellt den Fall selbst her. Headless wird nichts gezeichnet, darum immer mit
Fenster und ohne VSync. Es zählt die Messung auf dem Zielrechner; Software-Grafik (Cloud, CI) taugt nur für Zahlen
wie Zeichenaufrufe und für Vergleiche auf derselben Maschine.

gpu_ms ist die Zeit der Grafikkarte für ein Bild, zeichnen_cpu_ms die Vorbereitung auf der CPU. Liegt gpu_ms nahe an
bild_ms, bremst die Grafikkarte, sonst Spiellogik oder Zeichenaufrufe.

--gpu-index wählt die Grafikkarte, wenn der Rechner mehrere hat; welche es war, steht über jedem Ergebnis. Der schwache
Grafikchip im Prozessor steht für schwache Rechner und zeigt auch kleine Effekte deutlicher als eine schnelle Karte.
--schalter immer mit Gleichheitszeichen schreiben. --disable-vsync wird mitgegeben, wirkt aber nicht, wenn das Spiel
VSync selbst einstellt: Dann muss das Spiel es im Messlauf auslassen. Laufen noch andere Godot-Programme (Editor,
zweiter Test), kommt eine Warnung: Sie teilen sich die Karte und können die Werte verdoppeln.

--effekte misst jeden Fall danach je Effekt noch einmal ohne ihn und zeigt, wie viel Zeit der Grafikkarte er kostet.
Die Namen stehen in Leistungsmessung.EffektNamen, dazu kommen eigene des Spiels, auch solche, die etwas zuschalten
(„mit-…“). Nach jedem Effekt läuft der Fall noch einmal mit allem. Verglichen wird mit dem Mittel der beiden Durchgänge
um den Effekt, ihr Abstand ist die Schwankung, kleinere Ersparnisse sagen nichts. Einzelne Kosten lassen sich nicht
einfach zusammenzählen (ein Projektor etwa braucht den Schatten seines Lichts).

--vergleich hält eine frühere Tabelle daneben und meldet jeden Wert, der um mehr als --grenze Prozent gestiegen ist
(bei Spalten mit „fps“ im Namen: gefallen ist). Dann ist der Exit-Code 1.
"""
from __future__ import annotations

import argparse
import csv
import os
import re
import shlex
import subprocess
import sys
from datetime import datetime
from pathlib import Path

from spieltests import godot_finden, starten, urteil


def lesen(pfad: Path) -> tuple[list[str], list[dict[str, str]]]:
    with pfad.open(encoding="utf-8-sig", newline="") as f:
        kopf = f.readline()
        f.seek(0)
        leser = csv.DictReader(f, delimiter=";" if ";" in kopf else ",")
        zeilen = list(leser)
        return list(leser.fieldnames or []), zeilen


def zahl(text: str | None) -> float | None:
    try:
        return float((text or "").replace(",", "."))
    except ValueError:
        return None


def fremde_godots() -> list[str]:
    """Laufende Godot-Programme als „Name (PID)“, ohne den Konsolenstarter, der nur ein zweiter Eintrag desselben ist."""
    befehl = ["tasklist", "/FO", "CSV", "/NH"] if os.name == "nt" else ["ps", "-eo", "comm=,pid="]
    try:
        aus = subprocess.run(befehl, capture_output=True, text=True, errors="replace", timeout=20).stdout
    except (OSError, subprocess.TimeoutExpired):
        return []
    zeilen = csv.reader(aus.splitlines()) if os.name == "nt" else (z.rsplit(None, 1) for z in aus.splitlines())
    return [f"{z[0]} ({z[1]})" for z in zeilen
            if len(z) > 1 and re.match(r"godot(?!-ai)", Path(z[0]).name, re.I) and "console" not in z[0].lower()]


def effekte_zeigen(zeilen: list[dict[str, str]], faelle: list[str]) -> None:
    """Je Fall, was die Grafikkarte ohne den Effekt spart, verglichen mit den Durchgängen mit allem davor und danach."""
    for fall in faelle:
        voll = re.compile(re.escape(fall) + r"(-alles-\d+|-ende)?")  # „-ende“ steht in Tabellen vor dem 29.12.2026
        effekt = re.compile(re.escape(fall) + r"-((?:ohne|mit)-.+)")
        reihe = [z for z in zeilen if voll.fullmatch(z["fall"]) or effekt.fullmatch(z["fall"])]
        ganz = [i for i, z in enumerate(reihe) if voll.fullmatch(z["fall"])]
        if not any(zahl(z.get("gpu_ms")) for z in reihe):
            print(f"{fall}: keine Zeit der Grafikkarte gemessen")
            continue
        mit_allem = [zahl(reihe[i].get("gpu_ms")) or 0 for i in ganz]
        print(f"{fall}: Grafikkarte mit allem {min(mit_allem):.3f} bis {max(mit_allem):.3f} ms")
        aufrufe = [zahl(reihe[i].get("zeichenaufrufe")) or 0 for i in ganz]
        if max(aufrufe) > min(aufrufe) * 1.05:
            print(f"  ACHTUNG: Zeichenaufrufe mit allem schwanken von {min(aufrufe):g} bis {max(aufrufe):g}. Die Szene war nicht "
                  "immer dieselbe, die Kosten stimmen dann nicht.")
        kosten = []
        for i, z in enumerate(reihe):
            davor, danach = [k for k in ganz if k < i], [k for k in ganz if k > i]
            wert = zahl(z.get("gpu_ms"))
            if i in ganz or not davor or not danach or wert is None:
                continue
            v, n = (zahl(reihe[k].get("gpu_ms")) or 0 for k in (davor[-1], danach[0]))
            kosten.append((effekt.fullmatch(z["fall"])[1], (v + n) / 2 - wert, abs(v - n), (v + n) / 2))
        for name, ms, schwankung, basis in sorted(kosten, key=lambda k: -k[1]):
            hinweis = "" if abs(ms) > schwankung else "  (innerhalb der Schwankung)"
            art = "spart" if ms >= 0 else "kostet"
            print(f"  {name:26} {art:6} {abs(ms):7.3f} ms  {abs(ms) / basis * 100:5.1f} %  ± {schwankung:.3f}{hinweis}")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--projekt", type=Path, default=Path("."))
    ap.add_argument("--godot")
    ap.add_argument("--faelle", required=True, help="Namen, mit Komma getrennt")
    ap.add_argument("--sekunden", type=float, default=20)
    ap.add_argument("--effekte", help="alle oder Namen mit Komma: je Effekt ein Durchgang ohne ihn und einer mit allem")
    ap.add_argument("--gpu-index", type=int, help="Grafikkarte, wie Godot sie zählt")
    ap.add_argument("--aufloesung", help="Fenstergröße, z. B. 1920x1080; ohne Angabe die des Spiels")
    ap.add_argument("--sparsam", action="store_true", help="mit der Einstellung „Sparsame Grafik“ messen")
    ap.add_argument("--schalter", default="", help='eigene Schalter des Spiels, z. B. --schalter="--spieler=8 --seed=2"')
    ap.add_argument("--csv", type=Path, default=Path(f"leistung-{datetime.now():%Y-%m-%d_%H%M}.csv"))
    ap.add_argument("--vergleich", type=Path)
    ap.add_argument("--grenze", type=float, default=10, help="erlaubte Verschlechterung in Prozent")
    a = ap.parse_args()
    if a.csv.exists():
        sys.exit(f"{a.csv} gibt es schon, bitte anderen Namen wählen")
    if a.aufloesung and not re.fullmatch(r"\d+x\d+", a.aufloesung):
        sys.exit("--aufloesung erwartet Breite x Höhe, etwa 1920x1080")
    godot = godot_finden(a.godot, a.projekt)
    godot_schalter = ["--disable-vsync"]
    if a.gpu_index is not None:
        godot_schalter += ["--gpu-index", str(a.gpu_index)]
    if a.aufloesung:
        godot_schalter += ["--windowed", "--resolution", a.aufloesung]
    faelle = a.faelle.split(",")
    fehler = 0
    for fall in faelle:
        if fremde := fremde_godots():
            print(f"ACHTUNG: Es laufen noch andere Godot-Programme, die Werte können zu hoch sein: {', '.join(fremde)}", flush=True)
        schalter = ["--spieltest=leistung", f"--fall={fall}", f"--csv={a.csv.resolve()}", f"--sekunden={a.sekunden:g}",
                    *(["--sparsam=an"] if a.sparsam else []), *shlex.split(a.schalter)]
        zeit = a.sekunden + 120
        if a.effekte:
            schalter.append(f"--effekte={a.effekte}")
            # je Effekt zwei Durchgänge und einer vorweg, je 2 s Anlauf; bei „alle“ 13 eingebaute und bis zu 17 eigene
            durchgaenge = (30 if "alle" in a.effekte.split(",") else len(a.effekte.split(","))) * 2 + 1
            zeit = (a.sekunden + 2) * durchgaenge + 120
        code, aus = starten(godot, a.projekt, schalter, True, zeit, tuple(godot_schalter))
        karte = next((z.split("Using Device", 1)[1].strip() for z in aus.splitlines() if "Using Device" in z), "unbekannt")
        print(f"Grafikkarte {karte}")
        grund = urteil("leistung", code, aus)
        print(f"{'FEHLER' if grund else 'ok    '} {fall}  {grund}", flush=True)
        fehler += bool(grund)
    if not a.csv.exists():
        return 1
    kopf, zeilen = lesen(a.csv)
    breite = {k: max(len(k), *(len(z[k] or "") for z in zeilen)) for k in kopf}
    for z in [dict(zip(kopf, kopf)), *zeilen]:
        print("  ".join((z[k] or "").rjust(breite[k]) for k in kopf))
    if a.aufloesung and (andere := {z.get("fenster") or "" for z in zeilen} - {a.aufloesung, ""}):
        print(f"ACHTUNG: Das Fenster war {', '.join(sorted(andere))} statt {a.aufloesung}, das Spiel stellt die Größe wohl selbst ein.")
    if a.effekte:
        effekte_zeigen(zeilen, faelle)
    print(f"Tabelle: {a.csv}")
    if a.vergleich:
        _, alt = lesen(a.vergleich)
        schluessel = next((k for k in kopf if k.lower() == "fall"), kopf[0])
        frueher = {z[schluessel]: z for z in alt}
        schlechter = 0
        for z in zeilen:
            for k in kopf:
                neu, war = zahl(z[k]), zahl(frueher.get(z[schluessel], {}).get(k))
                if k == schluessel or neu is None or not war:
                    continue
                p = (neu / war - 1) * 100 * (-1 if "fps" in k.lower() else 1)
                if p > a.grenze:
                    schlechter += 1
                    print(f"SCHLECHTER {z[schluessel]} {k}: {war:g} auf {neu:g}")
        if not schlechter:
            print(f"Kein Wert um mehr als {a.grenze:g} % schlechter als in {a.vergleich}")
        fehler += schlechter
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
