#!/usr/bin/env python3
"""Hat eine Änderung das Bild verändert? Fotografiert feste Szenen und vergleicht sie mit einem früheren Stand.

    py -3 tools/pruefen/bildvergleich.py --aktualisieren     # vor der Änderung: Referenzen aufnehmen
    py -3 tools/pruefen/bildvergleich.py                     # danach: vergleichen, Rückgabe 1 bei einer Abweichung
    py -3 tools/pruefen/bildvergleich.py --nur lupe,tisch

Braucht Pillow und numpy. Vorher das Spiel bauen (dotnet build game/Sonntag.sln).
Referenzen und Ergebnisse liegen in build/bildvergleich und nicht im Repo: Grafiktreiber runden verschieden, darum gelten
Referenzen nur auf dem Rechner, auf dem sie entstanden sind. Bei einer Abweichung liegt dort „abweichung_<name>.png“ mit
früher, jetzt und Unterschied nebeneinander, dazu immer „uebersicht.png“. Ob eine Änderung gewollt ist, sagt das Werkzeug nicht.

Gedanke aus bildschirm_vergleich.gd der Spiele-Basis. Neu geschrieben, weil Sonntag nur eine Szene hat und die Fälle
im Code herstellt (game/src/SceneRuns.cs).
"""
from __future__ import annotations

import argparse
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

from spieltests import godot_finden, starten, urteil

WURZEL = Path(__file__).resolve().parents[2]
# Name: Schalter für SceneRuns
BILDER = {
    "tisch": ["--fall=tisch"],
    "tisch-voll": ["--fall=tisch-voll"],
    "tisch-ohne-plakat": ["--fall=tisch", "--plakat=aus"],
    "tisch-sparsam": ["--fall=tisch", "--sparsam=an"],
    "lupe": ["--fall=lupe"],
    "notizbuch": ["--fall=notizbuch"],
}


FELD = 40  # Kantenlänge der Felder in Pixeln


def unterschied(alt: Image.Image, neu: Image.Image, kanal: int) -> tuple[float, float, Image.Image]:
    """Anteil der Pixel, die in einem Farbkanal um mehr als kanal abweichen: im ganzen Bild und im schlimmsten Feld, dazu ein Bild davon.
    Das Feld findet kleine Änderungen, etwa eine andere Uhrzeit auf einem Schild. Im ganzen Bild gehen sie unter."""
    a, n = np.asarray(alt, dtype=np.int16), np.asarray(neu, dtype=np.int16)
    anders = (np.abs(a - n) > kanal).any(axis=2)
    bild = (a * 0.4).astype(np.uint8)
    bild[anders] = (255, 0, 255)
    felder = [anders[y:y + FELD, x:x + FELD].mean() for y in range(0, anders.shape[0], FELD) for x in range(0, anders.shape[1], FELD)]
    return float(anders.mean()), float(max(felder)), Image.fromarray(bild)


def nebeneinander(bilder: list[Image.Image], spalten: int) -> Image.Image:
    b, h = bilder[0].size
    aus = Image.new("RGB", (b * spalten, h * -(-len(bilder) // spalten)))
    for i, x in enumerate(bilder):
        aus.paste(x, (i % spalten * b, i // spalten * h))
    return aus


def main() -> int:
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--aktualisieren", action="store_true", help="Referenzen neu aufnehmen")
    ap.add_argument("--nur", help="Namen mit Komma: " + ", ".join(BILDER))
    ap.add_argument("--ordner", type=Path, default=WURZEL / "build" / "bildvergleich")
    ap.add_argument("--kanal", type=int, default=24, help="erlaubter Unterschied je Farbkanal, 0 bis 255")
    ap.add_argument("--anteil", type=float, default=0.1, help="so viel Prozent aller Pixel dürfen darüber liegen")
    ap.add_argument("--feld", type=float, default=2, help=f"so viel Prozent in einem Feld von {FELD}x{FELD} Pixeln")
    ap.add_argument("--parallel", type=int, default=1)
    ap.add_argument("--zeit", type=float, default=300, help="Sekunden je Bild")
    ap.add_argument("--godot")
    a = ap.parse_args()
    namen = a.nur.split(",") if a.nur else list(BILDER)
    if fremd := [n for n in namen if n not in BILDER]:
        sys.exit(f"Unbekannt: {', '.join(fremd)}. Es gibt {', '.join(BILDER)}")
    referenz, jetzt = a.ordner / "referenz", a.ordner / "jetzt"
    ziel = referenz if a.aktualisieren else jetzt
    ziel.mkdir(parents=True, exist_ok=True)
    projekt = WURZEL / "game"
    godot = godot_finden(a.godot, projekt)

    def foto(name: str) -> str:
        datei = ziel / f"{name}.png"
        datei.unlink(missing_ok=True)       # sonst gälte nach einem Absturz das alte Bild
        code, aus = starten(godot, projekt, ["--spieltest=bild", *BILDER[name], f"--bild={datei.resolve().as_posix()}"], True, a.zeit,
                            ("--rendering-driver", "vulkan", "--windowed", "--resolution", "1280x720"))
        return urteil("bild", code, aus) or ("" if datei.is_file() else "kein Bild entstanden")

    fehler, fotos = 0, []
    with ThreadPoolExecutor(max(1, a.parallel)) as pool:
        for name, grund in zip(namen, pool.map(foto, namen)):
            text = grund
            if not grund:
                neu = Image.open(ziel / f"{name}.png").convert("RGB")
                fotos.append(neu)
                if a.aktualisieren:
                    text = "Referenz aufgenommen"
                elif not (referenz / f"{name}.png").is_file():
                    text = grund = "Referenz fehlt, mit --aktualisieren am früheren Stand anlegen"
                elif (alt := Image.open(referenz / f"{name}.png").convert("RGB")).size != neu.size:
                    text = grund = f"Größe {neu.size} statt {alt.size}"
                else:
                    (a.ordner / f"abweichung_{name}.png").unlink(missing_ok=True)
                    anteil, feld, bild = unterschied(alt, neu, a.kanal)
                    text = f"{anteil * 100:.2f} % der Pixel anders, im schlimmsten Feld {feld * 100:.1f} %"
                    if anteil * 100 > a.anteil or feld * 100 > a.feld:
                        grund = text
                        nebeneinander([alt, neu, bild], 3).save(a.ordner / f"abweichung_{name}.png")
            print(f"{'FEHLER' if grund else 'ok    '} {name:20} {text}", flush=True)
            fehler += bool(grund)
    if fotos:
        klein = [f.resize((640, round(640 * f.height / f.width)), Image.LANCZOS) for f in fotos]
        nebeneinander(klein, min(3, len(klein))).save(a.ordner / "uebersicht.png")
    print(f"{len(namen)} Bilder, {fehler} Abweichungen oder Fehler, Ordner {a.ordner}")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
