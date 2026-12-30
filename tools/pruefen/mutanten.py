#!/usr/bin/env python3
"""Taugen die Tests etwas? Baut absichtlich Fehler in die Regeln eines Spiels ein und sieht nach, ob ein Test sie bemerkt.

    py -3 tools/pruefen/mutanten.py                  # alle Fehler aus tools/mutanten.json
    py -3 tools/pruefen/mutanten.py --nur bonus      # nur Fehler, deren Name so beginnt
    py -3 tools/pruefen/mutanten.py --alle-tests     # je Fehler alle Tests: Welche schlagen sonst noch an? Dauert lange
    py -3 tools/pruefen/mutanten.py --tabelle X.json

Kopie aus der Spiele-Basis, Stand 29.12.2026. Hier geändert: Ein Test darf HAENGT Sekunden dauern statt 60. Mehrere Tests
von Sonntag brauchen etwa eine Minute, und ein abgebrochener Lauf zählt sonst fälschlich als „bemerkt“.

Jeder Fehler ist eine Ersetzung im Quelltext und entsteht in einer Kopie im Temp-Ordner, das Projekt bleibt unberührt.
Zuerst müssen die Tests ohne Fehler grün sein. Danach zählt ein Fehler nur als bemerkt, wenn sein Test rot wird oder der
Testlauf abbricht. Baut die Kopie nicht oder steht die Stelle nicht genau einmal im Text, stimmt die Tabelle nicht.
Exit-Code 0 nur, wenn jeder Fehler bemerkt wurde. Wird einer übersehen, fehlt ein Test für diese Regel.

Tabelle (Pfade ab dem Projektordner):
    {
      "kopieren": ["core", "tests", "Directory.Build.props"],      was die Tests brauchen, Ordner und Dateien
      "dotnet": ["tests/Spiel.Core.Tests"],                        Testprojekte mit xUnit, NUnit oder MSTest
      "mutanten": [{"name": "bonus-doppelt", "regel": "Abrechnung", "datei": "core/Bonus.cs",
                    "suche": "+= bonus;", "fehler": "+= 2 * bonus;", "test": "Bonus_ZaehltEinmal"}]
    }
Statt „dotnet“ geht ein eigener Befehl, etwa für GDScript: "befehl": ["python", "tools/godot_tests.py", "--nur", "{test}"].
Er läuft im Ordner der Kopie, Exit-Code 0 heißt grün. „kopieren“ braucht dann das Godot-Projekt samt „.godot“.

Gute Fehler treffen Regeln, die im Spiel wehtun würden: Grenzen, Punkte, Reihenfolge, verdeckte Informationen, Speichern.
Gedanke nach tools/mutants aus https://github.com/cranebeaker/coop-anything (MIT, Commit 0d47b39), neu geschrieben.
"""
from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

GRUEN, ROT, ABBRUCH, KAPUTT = "grün", "rot", "Testlauf abgebrochen", "kaputt"
HAENGT = 600  # Sekunden je Test, danach gilt der Lauf als abgebrochen
ZEIT = 1200  # Sekunden je Befehl, ein Fehler kann eine Endlosschleife sein


def kopie(projekt: Path, ziel: Path, was: list[str]) -> None:
    for name in was:
        quelle = projekt / name
        (ziel / name).parent.mkdir(parents=True, exist_ok=True)
        if quelle.is_dir():
            shutil.copytree(quelle, ziel / name, ignore=shutil.ignore_patterns("bin", "obj", "TestResults", ".git"))
        else:
            shutil.copy(quelle, ziel / name)


def lauf(befehl: list[str], ordner: Path) -> tuple[int, str]:
    try:
        p = subprocess.run(befehl, cwd=ordner, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=ZEIT)
        return p.returncode, p.stdout + p.stderr
    except subprocess.TimeoutExpired:
        return 1, f"Zeitlimit {ZEIT} s"


def testen(ziel: Path, tabelle: dict, tests: list[str]) -> tuple[str, set[str], str]:
    """(Stand, Namen der roten Tests, Ausgabe). Ohne Tests laufen alle."""
    if befehl := tabelle.get("befehl"):
        rot, text = set(), ""
        for test in tests:
            code, aus = lauf([teil.replace("{test}", test) for teil in befehl], ziel)
            text += aus
            if code:
                rot.add(test)
        return (ROT if rot else GRUEN), rot, text
    rot, text, gelaufen, abbruch = set(), "", 0, False
    for projekt in tabelle["dotnet"]:
        pfad = ziel / projekt
        if tests and not any(re.search(rf"\b{re.escape(t)}\s*\(", d.read_text(encoding="utf-8")) for d in pfad.rglob("*.cs") for t in tests):
            continue
        code, aus = lauf(["dotnet", "build", str(pfad), "-v", "q", "--nologo", "-nodeReuse:false"], ziel)
        if code:
            return KAPUTT, rot, aus
        befehl = ["dotnet", "test", str(pfad), "--no-build", "--nologo", "--logger", "trx;LogFileName=lauf.trx",
                  "--blame-hang-timeout", f"{HAENGT}s", "--blame-hang-dump-type", "none"]
        if tests:
            befehl += ["--filter", "|".join(f"FullyQualifiedName~.{t}" for t in tests)]
        code, aus = lauf(befehl, ziel)
        text += aus
        hier: set[str] = set()
        for bericht in pfad.rglob("lauf.trx"):
            faelle = re.findall(r'<UnitTestResult [^>]*?testName="([^"]+)"[^>]*?outcome="(\w+)"', bericht.read_text(encoding="utf-8"))
            gelaufen += len(faelle)
            hier |= {re.sub(r"\(.*", "", name).split(".")[-1] for name, ergebnis in faelle if ergebnis == "Failed"}
            bericht.unlink()
        rot |= hier
        abbruch |= bool(code) and not hier
    if rot:
        return ROT, rot, text
    if abbruch:
        return ABBRUCH, rot, text
    return (GRUEN if gelaufen else KAPUTT), rot, text if gelaufen else "kein Test gelaufen, stimmt der Name?"


def pruefen(projekt: Path, tabelle: dict, m: dict, alle: bool) -> tuple[bool, str]:
    with tempfile.TemporaryDirectory(prefix="mutant-", ignore_cleanup_errors=True) as ordner:
        ziel = Path(ordner)
        kopie(projekt, ziel, tabelle["kopieren"])
        datei = ziel / m["datei"]
        text = datei.read_text(encoding="utf-8")
        if (anzahl := text.count(m["suche"])) != 1:
            return False, f"TABELLE     Stelle {anzahl}-mal in {m['datei']}"
        datei.write_text(text.replace(m["suche"], m["fehler"]), encoding="utf-8", newline="\n")
        stand, rot, aus = testen(ziel, tabelle, [] if alle else [m["test"]])
    if stand == KAPUTT:
        return False, "TABELLE     baut oder startet nicht: " + next((z.strip() for z in aus.splitlines() if "error" in z), aus[-200:])
    if stand == ABBRUCH:
        return True, "bemerkt     Testlauf brach ab"
    if m["test"] in rot:
        return True, "bemerkt     " + (", ".join(sorted(rot)) if alle else m["test"])
    return False, f"ÜBERSEHEN   {m.get('regel', '')}" + (f", rot nur: {', '.join(sorted(rot))}" if rot else "")


def main() -> int:
    sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--projekt", type=Path, default=Path("."), help="Wurzelordner des Repos")
    ap.add_argument("--tabelle", type=Path, help="Standard: PROJEKT/tools/mutanten.json")
    ap.add_argument("--nur", default="", help="Anfang des Namens")
    ap.add_argument("--alle-tests", action="store_true")
    ap.add_argument("--parallel", type=int, default=min(4, os.cpu_count() or 1))
    a = ap.parse_args()
    projekt = a.projekt.resolve()
    tabelle = json.loads((a.tabelle or projekt / "tools" / "mutanten.json").read_text(encoding="utf-8"))
    if a.alle_tests and "befehl" in tabelle:
        sys.exit("--alle-tests geht nur mit „dotnet“")
    mutanten = [m for m in tabelle["mutanten"] if m["name"].startswith(a.nur)]
    if not mutanten:
        sys.exit("kein Fehler mit diesem Namen")

    with tempfile.TemporaryDirectory(prefix="mutant-", ignore_cleanup_errors=True) as ordner:
        kopie(projekt, Path(ordner), tabelle["kopieren"])
        stand, rot, aus = testen(Path(ordner), tabelle, [] if a.alle_tests else sorted({m["test"] for m in mutanten}))
    if stand != GRUEN:
        print(aus[-3000:])
        sys.exit(f"Schon ohne eingebaute Fehler nicht grün: {stand} {', '.join(sorted(rot))}")

    bemerkt = 0
    with ThreadPoolExecutor(a.parallel) as pool:
        for m, (ok, text) in zip(mutanten, pool.map(lambda m: pruefen(projekt, tabelle, m, a.alle_tests), mutanten)):
            print(f"{'ok    ' if ok else 'FEHLER'} {m['name']:32} {text}", flush=True)
            bemerkt += ok
    print(f"{bemerkt} von {len(mutanten)} Fehlern bemerkt")
    return 0 if bemerkt == len(mutanten) else 1


if __name__ == "__main__":
    sys.exit(main())
