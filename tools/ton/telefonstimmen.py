"""Stimmen für die Telefonate mit Fish Audio, Ergebnis in game/voice/<sprache>. Kostet Guthaben, nur mit Freigabe von Sebastian.

  py -3 tools/ton/telefonstimmen.py <arbeitsordner> --trocken          nur Bytes und Kosten zeigen
  py -3 tools/ton/telefonstimmen.py <arbeitsordner> --grenze 0.5       fehlende Zeilen erzeugen, dann Telefonklang darüber
  py -3 tools/ton/telefonstimmen.py <arbeitsordner> --nur moser        nur eine Person, für eine Probe

Die Sätze stehen in game/locale/texts.csv (telefon.<person>.<zeile>), Stimme und Sprechanweisung in tools/ton/telefon.csv.
Der Schlüssel kommt aus FISH_API_KEY. Vorhandene Aufnahmen werden übersprungen; für einen neuen Versuch die WAV löschen.
"""
import argparse
import csv
import subprocess
import sys
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[2]
SPRECHEN = WURZEL.parents[1] / "werkzeuge" / "skripte" / "fish_tts.py"
ZEILEN = ["hallo", "hallo_wieder", "hallo_vermisst", "bruecke", *(z + n for n in ("", "2") for z in ("Warn", "Remind", "Delay", "Connect"))]
NACH_DEM_BRUCH = "shaken, serious, quiet"
# Schmaler Hörer, leicht übersteuert, etwas Leitungsrauschen
KLANG = ("[0:a]aresample=24000,silenceremove=start_periods=1:start_threshold=-45dB,highpass=f=320,highpass=f=320,lowpass=f=3300,lowpass=f=3300,"
         "acompressor=threshold=-20dB:ratio=4:attack=5:release=90:makeup=4,asoftclip=type=atan:param=1.2,loudnorm=I=-19:TP=-3:LRA=7,aresample=24000[v];"
         "anoisesrc=color=pink:amplitude=0.006:sample_rate=24000,highpass=f=400,lowpass=f=3000[r];[v][r]amix=inputs=2:duration=first:normalize=0[o]")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("ordner", type=Path)
    ap.add_argument("--trocken", action="store_true")
    ap.add_argument("--grenze", type=float, default=0.5, help="Dollar je Sprache")
    ap.add_argument("--nur", help="nur diese Person")
    ap.add_argument("--zeilen", nargs="+", default=ZEILEN, help="nur diese Sätze, zum Beispiel hallo Warn2")
    ap.add_argument("--modell", default="drama-3")
    ap.add_argument("--sprachen", nargs="+", default=["de", "en"])
    wahl = ap.parse_args()
    with open(WURZEL / "game/locale/texts.csv", encoding="utf-8", newline="") as f:
        texte = {z[0]: {"en": z[1], "de": z[2]} for z in csv.reader(f) if len(z) > 2}
    with open(Path(__file__).with_name("telefon.csv"), encoding="utf-8", newline="") as f:
        personen = [p for p in csv.DictReader(f, delimiter=";") if wahl.nur in (None, p["person"])]
    for sprache in wahl.sprachen:
        roh = wahl.ordner / sprache
        roh.mkdir(parents=True, exist_ok=True)
        liste = wahl.ordner / f"zeilen_{sprache}.csv"
        zeilen = [(f"{p['person']}_{z.lower()}", texte[f"telefon.{p['person']}.{z}"][sprache], NACH_DEM_BRUCH if z == "bruecke" else p["anweisung"], p["stimme"])
                  for p in personen for z in wahl.zeilen]
        with open(liste, "w", encoding="utf-8", newline="") as f:
            schreiber = csv.writer(f, delimiter=";")
            schreiber.writerow(["id", "text", "anweisung", "stimme"])
            schreiber.writerows(zeilen)
        subprocess.run([sys.executable, str(SPRECHEN), "--zeilen", str(liste), "--ordner", str(roh), "--sprache", sprache, "--modell", wahl.modell,
                        "--parallel", "4", "--grenze", str(wahl.grenze), *(["--trocken"] if wahl.trocken else [])], check=True)
        if wahl.trocken:
            continue
        ziel = WURZEL / "game/voice" / sprache
        ziel.mkdir(parents=True, exist_ok=True)
        for name, *_ in zeilen:
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", str(roh / f"{name}.wav"), "-filter_complex", KLANG, "-map", "[o]", "-map_metadata", "-1",
                            "-ac", "1", "-c:a", "libvorbis", "-q:a", "3", str(ziel / f"{name}.ogg")], check=True)
        print(f"{sprache}: {len(zeilen)} Zeilen in {ziel}")


main()
