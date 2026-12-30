#!/usr/bin/env python3
"""Baut die exportierte Fassung und spielt sie mit dem Klick-Test durch, das ganze Spiel und die Demo gleichzeitig.

    py -3 tools/pruefen/export.py [--godot <pfad>] [--nur-pruefen]

Ein Fehler, der nur im Export steckt (vergessene Datei, falscher Filter), fällt im Projektordner nicht auf. Darum läuft
der Test hier in der fertigen Fassung, unter Windows in der für Windows, sonst in der für Linux. Er zeichnet nichts:
Bildrate, Ton und Gamepad prüft das nicht. Nötig sind die Export-Vorlagen (WITH_TEMPLATES=1 bash tools/setup-cloud.sh).
"""
from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[2]
NAME, DATEI = ("Windows", "Sonntag.exe") if sys.platform == "win32" else ("Linux", "Sonntag.x86_64")
ZIEL = WURZEL / "build" / NAME.lower() / DATEI


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--godot", default=os.environ.get("GODOT_MONO_BIN") or os.environ.get("GODOT") or "godot")
    parser.add_argument("--nur-pruefen", action="store_true", help="die vorhandene Fassung nehmen, nicht neu bauen")
    args = parser.parse_args()

    if not args.nur_pruefen:
        ZIEL.parent.mkdir(parents=True, exist_ok=True)
        ZIEL.unlink(missing_ok=True)
        bau = subprocess.run([args.godot, "--headless", "--path", str(WURZEL / "game"), "--export-release", NAME, str(ZIEL)],
                             capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=600)
        if bau.returncode != 0 or not ZIEL.exists():
            print((bau.stdout + bau.stderr)[-3000:])
            print("Export fehlgeschlagen")
            return 1

    laeufe = {name: subprocess.Popen([str(ZIEL), "--headless", "--", "--klick-test", *mehr], stdout=subprocess.PIPE,
                                     stderr=subprocess.STDOUT, text=True, encoding="utf-8", errors="replace")
              for name, mehr in {"ganzes Spiel": [], "Demo": ["--demo"]}.items()}
    gut = True
    for name, lauf in laeufe.items():
        try:
            text = lauf.communicate(timeout=600)[0]
        except subprocess.TimeoutExpired:
            lauf.kill()
            text = lauf.communicate()[0] + "\nnach 10 Minuten abgebrochen"
        ergebnis = re.search(r"Klick-Test bestanden.*", text)
        ok = ergebnis is not None and not re.search(r"SCRIPT ERROR|ERROR:", text)
        gut &= ok
        print(f"{name}: {ergebnis[0] if ok else 'FEHLER' + chr(10) + text[-3000:]}")

    return 0 if gut else 1


if __name__ == "__main__":
    sys.exit(main())
