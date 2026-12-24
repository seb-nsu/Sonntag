"""Schneidet die Geräusche aus Stable Audio 3 (werkzeuge/skripte/stable_audio_sfx.py) nach game/sounds zu.

Aufruf: py -3 tools/ton/geraeusche_schneiden.py <ordner mit den Rohfassungen>   (braucht numpy und ffmpeg)
Beschreibungen stehen im Rohordner in auftraege.json. Erzeugt wurden sie mit --format wav --schnitt aus --seed 1600.
"""
import subprocess
import sys
from pathlib import Path

import numpy as np

RATE = 32000
ZIEL = Path(__file__).resolve().parents[2] / "game" / "sounds"

# Name -> (Lautheit in dB: lauteste 100 ms, bei Schleifen das Mittel; Ausschnitte: Rohfassung, von, bis in Sekunden, Pause danach)
TOENE = {
    "krachen": (-7, [("krachen_2", 3.65, 6.6, 0)]),
    "jubel": (-14, [("jubel_3", 0, 6.0, 0)]),
    "lachen": (-14, [("lachen_4", 0, 5.8, 0)]),
    "glocke": (-12, [("glocke_4", 0, 5.0, 0)]),
    "klingel": (-14, [("klingel_2", 0, 1.6, 0)]),
    "klingel_neu": (-14, [("klingel_neu_2", 0, 1.5, 0)]),
    "papier_1": (-17, [("papier_1_2", 0.25, 1.0, 0)]),
    "papier_2": (-17, [("papier_2_2", 0.45, 1.15, 0)]),
    "papier_3": (-17, [("papier_3_3", 0.1, 1.1, 0)]),
    "stempel": (-13, [("stempel_1", 0.27, 0.75, 0)]),
    "tick": (-19, [("uhr_2", 0.13, 0.4, 0)]),
    "tack": (-19, [("uhr_2", 1.13, 1.4, 0)]),
    "waehlen": (-18, [("waehlen_3", 1.9, 4.4, 0.35), ("freizeichen_1", 0, 1.03, 0.35)]),
    "bus": (-12, [("bus_2", 0, 8.8, 0)]),
    "zug": (-13, [("zug_3", 0, 12.6, 0)]),
    "raumton": (-24, [("raumton_4", 0, None, 0)]),
    "kapelle": (-18, [("kapelle_2", 2.2, 21.5, 0)]),
    "kapelle_schief": (-18, [("kapelle_2", 2.2, 21.5, 0)]),
}
SCHLEIFEN = {"kapelle", "kapelle_schief", "raumton"}


def lade(datei):
    roh = subprocess.run(["ffmpeg", "-loglevel", "error", "-i", str(datei), "-af", "highpass=f=50", "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"], capture_output=True, check=True)
    return np.frombuffer(roh.stdout, np.float32).astype(float)


def laut(x):
    n = RATE // 10
    x = np.pad(x, (0, n))
    summe = np.cumsum(np.r_[0, x ** 2])
    return 10 * np.log10(((summe[n:] - summe[:-n]) / n).max())


def takt_schleife(x):
    """Sucht zwei Stellen, die in Rhythmus und Tonhöhen gleich klingen, und nimmt das Stück dazwischen. Kurze Überblendung."""
    schritt, fenster = 320, 2048
    n = (len(x) - fenster) // schritt
    spektrum = np.array([np.abs(np.fft.rfft(x[i * schritt:i * schritt + fenster] * np.hanning(fenster))) for i in range(n)])
    f = np.fft.rfftfreq(fenster, 1 / RATE)
    grenzen = np.geomspace(60, 6000, 49)
    baender = np.log1p(np.array([spektrum[:, (f >= u) & (f < max(o, u + 16))].sum(1) for u, o in zip(grenzen, grenzen[1:])]).T)
    anschlag = np.maximum(np.diff(baender, axis=0, prepend=baender[:1]), 0)
    merkmale = np.hstack([baender - baender.mean(0), anschlag * 2])
    laenge = 200                                        # zwei Sekunden müssen übereinstimmen
    bester = (-1, 0, 0)
    for von in range(0, n - laenge - 1000, 5):
        muster = merkmale[von:von + laenge].ravel()
        for bis in range(von + 1000, n - laenge):
            kandidat = merkmale[bis:bis + laenge].ravel()
            bester = max(bester, (muster @ kandidat / np.sqrt((muster @ muster) * (kandidat @ kandidat)), von, bis))
    gleich, von, bis = bester
    print(f"  Schleife von {von / 100:.2f} bis {bis / 100:.2f} s, Gleichlauf {gleich:.2f}")
    blende, von, bis = RATE // 12, von * schritt, bis * schritt
    aus = x[von:bis].copy()
    r = np.linspace(0, 1, blende)
    aus[:blende] = aus[:blende] * r + x[bis:bis + blende] * (1 - r)
    return aus


def schief(x):
    """Die Kapelle ohne Probe: Das Tempo eiert, und ein Teil spielt verstimmt und zu spät hinterher. Bleibt eine Schleife."""
    n = len(x)
    t = np.arange(n) / n * 2 * np.pi
    def leiern(tiefe, *wellen):
        return np.interp((np.arange(n) + tiefe * RATE * sum(np.sin(k * t + p) / k for k, p in wellen)) % n, np.arange(n + 1), np.r_[x, x[0]])
    return 0.75 * leiern(0.09, (3, 0.4), (7, 2.0)) + 0.6 * np.roll(leiern(0.16, (5, 1.1), (11, 0.2)), int(0.11 * RATE))


def main():
    quelle = Path(sys.argv[1])
    for name, (ziel, teile) in TOENE.items():
        stuecke = []
        for roh, von, bis, pause in teile:
            x = lade(quelle / f"{roh}.wav")[int(von * RATE): int(bis * RATE) if bis else None].copy()
            if name not in SCHLEIFEN:
                x[: RATE // 200] *= np.linspace(0, 1, RATE // 200)
                ab = min(len(x) // 4, RATE // 2)
                x[-ab:] *= np.linspace(1, 0, ab) ** 1.5
                if len(teile) > 1:
                    x *= 10 ** ((ziel - (8 if roh.startswith("freizeichen") else 0) - laut(x)) / 20)
            stuecke += [x, np.zeros(int(pause * RATE))]
        x = np.concatenate(stuecke)
        if name.startswith("kapelle"):
            x = takt_schleife(x)
        if name == "kapelle_schief":
            x = schief(x)
        ist = 10 * np.log10((x ** 2).mean()) if name in SCHLEIFEN else laut(x)
        x *= 10 ** ((ziel - ist) / 20)
        grenze = 0.93                                   # einzelne Spitzen rund abfangen statt alles leiser zu machen
        x = np.where(np.abs(x) > 0.7, np.sign(x) * (0.7 + (grenze - 0.7) * np.tanh((np.abs(x) - 0.7) / (grenze - 0.7))), x)
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                        "-c:a", "libvorbis", "-q:a", "4", str(ZIEL / f"{name}.ogg")], input=x.astype(np.float32).tobytes(), check=True)
        print(f"{name}: {len(x) / RATE:.2f} s, Spitze {np.abs(x).max():.2f}, lauteste 100 ms {laut(x):.0f} dB, Mittel {10 * np.log10((x ** 2).mean()):.0f} dB")


main()
