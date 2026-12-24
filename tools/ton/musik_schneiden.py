"""Schneidet die Musik aus den Rohlingen zu: Stille weg, weiches Ende, gleiche Lautheit. Ergebnis in game/music.

Aufruf: py -3 tools/ton/musik_schneiden.py <Ordner mit sonntag_<Besetzung>_<Fassung>.flac>
Die Rohlinge sind mit ACE-Step auf dem Spiele-PC erzeugt, Prompt und Seed stehen als JSON daneben und im KI-Protokoll.
Sie laufen nicht als Schleife: Jedes Stück spielt einmal, danach ist eine halbe Minute Ruhe.
"""
import json
import re
import subprocess
import sys
from pathlib import Path

ZIEL = Path(__file__).resolve().parents[2] / "game" / "music"
LAUTHEIT = -27      # leise genug, um unter Uhr und Stadt zu liegen


def ffmpeg(*teile):
    return subprocess.run(["ffmpeg", "-hide_banner", "-y", *teile], capture_output=True, text=True, encoding="utf-8", check=True).stderr


def main():
    ZIEL.mkdir(exist_ok=True)
    for roh in sorted(Path(sys.argv[1]).glob("sonntag_*_*.flac")):
        nummer, fassung = map(int, re.match(r"sonntag_(\d)_(\d)", roh.name).groups())
        aus = ZIEL / f"besetzung_{6 - nummer}_{'ab'[fassung - 1]}.ogg"
        # Rückwärts blenden, dann muss niemand die genaue Länge kennen.
        kette = "silenceremove=start_periods=1:start_threshold=-50dB,areverse,silenceremove=start_periods=1:start_threshold=-50dB,afade=t=in:d=7,areverse,afade=t=in:d=0.4"
        werte = json.loads(re.search(r'\{\s*"input_i"[^{}]*\}', ffmpeg("-i", str(roh), "-af", kette + f",loudnorm=I={LAUTHEIT}:TP=-3:LRA=20:print_format=json", "-f", "null", "-")).group())
        laut = LAUTHEIT - float(werte["input_i"])
        ffmpeg("-i", str(roh), "-af", kette + f",volume={laut:.2f}dB", "-ar", "44100", "-map_metadata", "-1", "-c:a", "libvorbis", "-q:a", "3", str(aus))
        print(f"{aus.name}: aus {roh.name}, vorher {werte['input_i']} LUFS, Schwankung {werte['input_lra']} LU, Spitze danach {float(werte['input_tp']) + laut:.1f} dB")


main()
