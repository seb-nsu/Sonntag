"""Berechnet alle Geräusche des Spiels nach game/sounds. Eigener Code: keine Aufnahmen, keine KI, keine Lizenzen.

Aufruf: py -3 tools/ton/geraeusche.py [name ...]   (braucht numpy und ffmpeg)
Schwingende Dinge (Glocken, Klingel, Metall, Holz) bestehen aus vielen gedämpften Teiltönen, Reibung aus gefiltertem Rauschen,
der Raum ist ein ausklingendes Rauschen, mit dem alles gefaltet wird.
"""
import subprocess
import sys
import zlib
from pathlib import Path

import numpy as np

RATE = 32000
ZIEL = Path(__file__).resolve().parents[2] / "game" / "sounds"
rng = np.random.default_rng(1)


def zeit(s):
    return np.arange(int(s * RATE)) / RATE


def rauschen(s):
    return rng.standard_normal(int(s * RATE))


def band(x, von, bis, weich=0.25):
    """Bandpass im Frequenzraum mit weichen Flanken (Oktaven)."""
    n = len(x) + RATE // 4
    f = np.maximum(np.fft.rfftfreq(n, 1 / RATE), 1)
    g = 1 / (1 + (von / f) ** (2 / weich)) / (1 + (f / bis) ** (2 / weich)) if von else 1 / (1 + (f / bis) ** (2 / weich))
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[: len(x)]


def falten(x, h):
    n = len(x) + len(h)
    return np.fft.irfft(np.fft.rfft(x, n) * np.fft.rfft(h, n), n)


def raum(x, dauer=0.35, anteil=0.2, dumpf=3500):
    t = zeit(dauer * 1.5)
    h = band(rng.standard_normal(len(t)) * np.exp(-6.9 * t / dauer), 120, dumpf)
    h /= np.sqrt((h ** 2).sum())
    hall = falten(x, h)
    return np.pad(x, (0, len(hall) - len(x))) * (1 - anteil * 0.4) + hall * anteil


def toene(s, teile):
    """teile: (Hertz, Stärke, Abklingzeit in s bis -60 dB)."""
    t = zeit(s)
    return sum(a * np.exp(-6.9 * t / d) * np.sin(2 * np.pi * f * t + rng.uniform(0, 0.6)) for f, a, d in teile)


def mische(s, *lagen):
    """Lagen als (Beginn in s, Signal, Stärke)."""
    aus = np.zeros(int(s * RATE))
    for ab, x, g in lagen:
        i = int(ab * RATE)
        x = x[: max(0, len(aus) - i)]
        aus[i : i + len(x)] += x * g
    return aus


def weich(x, an=0.002, ab=0.03):
    a, b = max(1, int(an * RATE)), max(1, int(ab * RATE))
    x = x.copy()
    x[:a] *= np.linspace(0, 1, a)
    x[-b:] *= np.linspace(1, 0, b)
    return x


def schlag(s, dauer, von, bis):
    t = zeit(s)
    return band(rng.standard_normal(len(t)) * np.exp(-6.9 * t / dauer), von, bis)


def kurve(s, *punkte):
    t = zeit(s)
    return np.interp(t, [p[0] for p in punkte], [p[1] for p in punkte])


# ---------------------------------------------------------------- Uhr und Klingel

def tick(hoch):
    holz = toene(0.16, [(410 * hoch, 0.5, 0.06), (930 * hoch, 0.35, 0.04), (1720 * hoch, 0.25, 0.03)])
    metall = toene(0.16, [(3150 * hoch, 0.35, 0.03), (4870 * hoch, 0.2, 0.02), (7300 * hoch, 0.12, 0.012)])
    return raum(mische(0.16, (0, holz, 0.8), (0, schlag(0.05, 0.012, 1500, 9000), 0.35), (0.004, metall, 0.8), (0.021, metall, 0.25)), 0.25, 0.25)


def tresenklingel(grund, zweiter=False):
    """Die Klingel auf dem Schreibtisch: kleine Messingschale, deren Teiltöne leicht schweben."""
    def eine(f):
        return toene(1.7, [(f, 0.8, 1.6), (f * 1.004, 0.5, 1.5), (f * 2.71, 0.45, 0.8), (f * 2.722, 0.25, 0.7), (f * 5.15, 0.25, 0.35), (f * 8.2, 0.12, 0.15)]) + np.pad(schlag(0.03, 0.008, 2500, 11000) * 0.5, (0, int(1.7 * RATE) - int(0.03 * RATE)))
    lagen = [(0, eine(grund), 1)]
    if zweiter:
        lagen += [(0.17, eine(grund), 0.9), (0.33, eine(grund * 1.26), 0.7)]
    return raum(mische(2.0, *lagen), 0.4, 0.15)


def kirchglocke():
    f = 233
    teile = [(f * v, a, d) for v, a, d in ((0.5, 0.55, 7), (1, 0.9, 5), (1.19, 0.6, 4), (1.5, 0.35, 3), (2, 0.75, 3), (2.52, 0.2, 1.6), (2.67, 0.2, 1.5), (3.01, 0.25, 1.2), (4.1, 0.15, 0.8), (5.4, 0.08, 0.5))]
    teile += [(h * 1.0025, a * 0.5, d) for h, a, d in teile]
    x = toene(5.5, teile)
    return raum(band(mische(5.5, (0, x, 1), (0, schlag(0.1, 0.05, 600, 3000), 0.4)), 0, 1500), 2.2, 0.55, 1400)


# ---------------------------------------------------------------- Papier und Stempel

def papier(art):
    s = (0.42, 0.34, 0.5)[art]
    huelle = kurve(s, *((0, 0), (0.03, 1), (0.12, 0.35), (0.22, 0.8), (s, 0)) if art != 1 else ((0, 0), (0.09, 0.5), (0.2, 1), (s, 0)))
    rieseln = rauschen(s) * huelle
    knistern = np.zeros(len(rieseln))
    for _ in range(26 + art * 12):
        i = int(rng.uniform(0, 0.85) * len(knistern))
        k = schlag(0.012, 0.005, 1800, 12000) * rng.uniform(0.3, 1.6)
        n = min(len(k), len(knistern) - i)
        knistern[i : i + n] += k[:n]
    return raum(weich(band(rieseln, 1400, 9000) * 0.5 + knistern * huelle), 0.2, 0.12)


def stempel():
    tisch = toene(0.5, [(74, 1.0, 0.28), (118, 0.8, 0.2), (187, 0.5, 0.14), (322, 0.3, 0.09), (560, 0.16, 0.05)])
    return raum(mische(0.6, (0, schlag(0.05, 0.02, 900, 4000), 0.25), (0.045, tisch, 1), (0.045, schlag(0.08, 0.03, 200, 2600), 0.7), (0.20, schlag(0.05, 0.02, 500, 3000), 0.14)), 0.35, 0.25)


# ---------------------------------------------------------------- Telefon

def waehlen():
    """Zwei Ziffern auf der Wählscheibe, dann das Freizeichen und das Abheben."""
    lagen, at = [], 0.05
    klick = lambda: toene(0.03, [(1900, 0.5, 0.012), (3300, 0.4, 0.008), (5200, 0.2, 0.006)]) + schlag(0.03, 0.006, 1200, 9000) * 0.5
    for ziffer in (6, 3):
        aufziehen = 0.10 + ziffer * 0.035
        lagen.append((at, band(rauschen(aufziehen), 700, 4200) * kurve(aufziehen, (0, 0), (0.03, 1), (aufziehen, 0.6)), 0.16))
        at += aufziehen
        lagen.append((at, klick(), 0.9))
        at += 0.05
        for i in range(ziffer):
            lagen += [(at, klick(), 0.65), (at + 0.03, klick(), 0.25)]
            at += 0.092
        lagen.append((at, klick(), 1.0))
        at += 0.16
    for i in range(2):
        t = zeit(0.62)
        lagen.append((at + 0.12 + i * 0.95, weich(np.sin(2 * np.pi * 425 * t) + 0.12 * np.sin(2 * np.pi * 850 * t), 0.012, 0.02), 0.22))
    ab = at + 0.12 + 1.75
    lagen += [(ab, klick(), 0.9), (ab + 0.07, schlag(0.09, 0.05, 300, 2500), 0.3)]
    print(f"    Stimme setzt nach {ab + 0.2:.2f} s ein")
    return mische(ab + 0.2, *lagen)


def stimme(nummer):
    """Murmeln ohne Worte durch die Telefonleitung: Stimmbandpuls, zwei Formanten, Silben mit Satzmelodie."""
    vokale = [(730, 1090), (530, 1840), (390, 1990), (570, 840), (440, 1020), (300, 870), (500, 1500)]
    stuecke = []
    silben = (9, 7, 11)[nummer]
    for i in range(silben):
        s = rng.uniform(0.11, 0.21) * (1.5 if i == silben - 1 else 1)
        t = zeit(s)
        fall = 1.16 - 0.30 * i / silben + (0.10 if i % 3 == 1 else 0) + (0.22 * t / s if nummer == 1 and i == silben - 1 else 0)
        phase = 2 * np.pi * np.cumsum(128 * fall * (1 + 0.012 * np.sin(2 * np.pi * 5.2 * t)) * np.ones(len(t))) / RATE
        puls = sum(np.sin(k * phase) / k ** 1.1 for k in range(1, 26))
        a, b = vokale[rng.integers(len(vokale))]
        n = len(puls)
        f = np.fft.rfftfreq(n, 1 / RATE)
        g = 1 / (1 + ((f - a) / 90) ** 2) + 0.6 / (1 + ((f - b) / 130) ** 2) + 0.18 / (1 + ((f - 2600) / 220) ** 2)
        x = np.fft.irfft(np.fft.rfft(puls) * g, n) * np.sin(np.pi * np.clip(t / s, 0, 1)) ** 0.6
        if rng.random() < 0.6:
            stuecke.append(schlag(0.045, 0.03, 1700, 3400) * 0.20)
        stuecke += [x / (np.abs(x).max() + 1e-9) * rng.uniform(0.6, 1), np.zeros(int(rng.uniform(0.005, 0.03) * RATE))]
        if i % 4 == 3:
            stuecke.append(np.zeros(int(0.16 * RATE)))
    x = band(np.concatenate(stuecke), 330, 3100, 0.12)
    return weich(np.tanh(x * 2.2) * 0.5 + band(rauschen(len(x) / RATE)[: len(x)], 400, 3000) * 0.006, 0.01, 0.05)


# ---------------------------------------------------------------- Stadt

def bus():
    s = 6.5
    t = zeit(s)
    dreh = kurve(s, (0, 27), (0.8, 25), (1.6, 38), (2.6, 58), (2.8, 40), (4.4, 62), (s, 66))
    phase = 2 * np.pi * np.cumsum(dreh) / RATE
    motor = sum(np.sin(k * phase + k) / k ** 0.8 for k in (1, 2, 3, 4, 6, 8, 9, 12, 15, 18)) * (1 + 0.3 * np.sin(phase / 2))
    luft = band(rauschen(s), 2500, 9000) * kurve(s, (0, 0), (0.05, 1), (0.30, 0.5), (0.65, 0), (s, 0))
    rollen = band(rauschen(s), 90, 700) * kurve(s, (0, 0), (1.5, 0.1), (3, 1), (s, 0.4))
    x = (band(motor, 40, 420) * 0.3 + rollen * 0.35) * kurve(s, (0, 0), (0.6, 0.8), (3, 1), (s, 0)) + luft * 0.10
    return raum(band(x, 0, 1700), 0.9, 0.35, 1200)


def zug():
    s = 11
    t = zeit(s)
    x = band(rauschen(s), 40, 420) * kurve(s, (0, 0), (4, 1), (7, 1), (s, 0)) * 0.8
    # Räder über den Schienenstoß, langsamer werdend
    at, abstand = 0.6, 0.55
    lagen = [(0, x, 0.5)]
    while at < 9:
        laut = float(np.interp(at, (0, 4, 7, 10), (0.2, 1, 0.9, 0.1)))
        for d in (0, 0.11):
            lagen.append((at + d, toene(0.25, [(92, 1, 0.2), (151, 0.6, 0.14), (420, 0.25, 0.06), (980, 0.1, 0.04)]), 0.55 * laut))
        abstand *= 1.05
        at += abstand
    bremse = sum(np.sin(2 * np.pi * np.cumsum(f * (1 - 0.02 * t / s)) / RATE) for f in (np.full(len(t), 2310.0), np.full(len(t), 2333.0), np.full(len(t), 3470.0)))
    lagen.append((0, bremse * kurve(s, (0, 0), (5, 0), (7.5, 1), (9, 0.6), (9.6, 0), (s, 0)), 0.02))
    pfiff_t = zeit(1.1)
    pfiff = weich(sum(np.sin(2 * np.pi * f * pfiff_t) for f in (554, 698, 831)) + band(rauschen(1.1), 500, 2500) * 0.4, 0.08, 0.25)
    lagen.append((0.7, pfiff, 0.10))
    return raum(band(mische(s, *lagen), 0, 2600), 1.6, 0.45, 1600)


def krachen():
    """Erst knackt das Holz, dann reißt der Träger, dann fällt alles ins Wasser."""
    s = 5.5
    lagen = []
    for at, g in ((0.0, 0.5), (0.16, 0.3), (0.42, 0.7), (0.50, 0.4), (0.78, 1.0), (0.86, 0.6), (0.95, 0.8), (1.02, 0.5)):
        f = rng.uniform(180, 340)
        lagen += [(at, toene(0.3, [(f, 1, 0.12), (f * 2.3, 0.7, 0.08), (f * 4.1, 0.4, 0.05)]), 0.5 * g), (at, schlag(0.12, 0.05, 500, 5000), 0.8 * g)]
    knarren = band(rauschen(0.8), 200, 900) * (np.sin(2 * np.pi * np.cumsum(kurve(0.8, (0, 34), (0.8, 90))) / RATE) > 0.75) * kurve(0.8, (0, 0.2), (0.7, 1), (0.8, 0))
    lagen.append((0, knarren, 0.8))
    metall = toene(3, [(f, a, d) for f, a, d in ((97, 1, 2.2), (143, 0.8, 2), (231, 0.6, 1.8), (367, 0.5, 1.5), (521, 0.35, 1.2), (803, 0.25, 0.9), (1260, 0.15, 0.6))])
    lagen += [(1.06, metall, 0.28), (1.06, schlag(1.2, 0.7, 30, 260), 2.2)]
    for i in range(38):
        at = 1.1 + rng.exponential(0.5)
        f = rng.uniform(140, 900)
        lagen.append((at, toene(0.2, [(f, 1, 0.09), (f * 2.6, 0.5, 0.05)]), rng.uniform(0.05, 0.25)))
    wasser = band(rauschen(3.6), 250, 5200) * kurve(3.6, (0, 0), (0.12, 1), (0.5, 0.5), (1.4, 0.18), (3.6, 0)) * (1 + 0.5 * band(rauschen(3.6), 0, 14) * 30)
    lagen.append((1.75, wasser, 0.42))
    return raum(band(mische(s, *lagen), 0, 5200), 1.8, 0.4, 1800)


def stimmen_menge(s, anzahl, tief, hoch):
    """Viele rufende Stimmen, jede mit eigenem Bogen und zwei Formanten."""
    aus = np.zeros(int(s * RATE))
    for _ in range(anzahl):
        d = rng.uniform(0.6, 1.5)
        t = zeit(d)
        f0 = rng.uniform(tief, hoch) * (1 + 0.18 * np.sin(np.pi * t / d) - 0.15 * t / d)
        ph = 2 * np.pi * np.cumsum(f0) / RATE
        x = sum(np.sin(k * ph) / k for k in range(1, 14)) + 0.3 * rng.standard_normal(len(t))
        f = np.fft.rfftfreq(len(x), 1 / RATE)
        a = rng.uniform(600, 850)
        x = np.fft.irfft(np.fft.rfft(x) * (1 / (1 + ((f - a) / 120) ** 2) + 0.6 / (1 + ((f - a * 1.7) / 160) ** 2)), len(x)) * np.sin(np.pi * t / d) ** 0.8
        i = int(rng.uniform(0, s - d) * RATE)
        aus[i : i + len(x)] += x / np.abs(x).max() * rng.uniform(0.3, 1)
    return aus


def jubel():
    s = 5.5
    klatschen = np.zeros(int(s * RATE))
    for _ in range(70):
        takt, at, hell = rng.uniform(0.17, 0.27), rng.uniform(0, 0.9), rng.uniform(900, 1900)
        ende = rng.uniform(3, 5.2)
        while at < ende:
            k = schlag(0.02, 0.010, hell * 0.7, hell * 1.8)
            i = int(at * RATE)
            klatschen[i : i + len(k)] += k * rng.uniform(0.2, 1)
            at += takt * rng.uniform(0.92, 1.08)
    x = stimmen_menge(s, 46, 170, 420) * kurve(s, (0, 0.2), (0.7, 1), (3, 0.7), (s, 0)) * 0.12 + klatschen * 0.5 * kurve(s, (0, 0), (1, 1), (4, 0.7), (s, 0))
    return raum(band(x, 0, 3000), 1.3, 0.5, 2000)


def lachen():
    """Vier Kinder, weit weg."""
    lagen = []
    for start, grund, zahl in ((0, 430, 7), (0.45, 520, 6), (1.3, 470, 8), (1.75, 560, 5), (2.7, 450, 6)):
        at = start
        for i in range(zahl):
            d = rng.uniform(0.09, 0.13)
            t = zeit(d)
            ph = 2 * np.pi * np.cumsum(grund * (1.35 - 0.06 * i) * (1 - 0.18 * t / d)) / RATE
            x = sum(np.sin(k * ph) / k ** 1.2 for k in range(1, 9)) + 0.25 * rng.standard_normal(len(t))
            f = np.fft.rfftfreq(len(x), 1 / RATE)
            x = np.fft.irfft(np.fft.rfft(x) * (1 / (1 + ((f - 950) / 220) ** 2) + 0.5 / (1 + ((f - 1700) / 260) ** 2)), len(x)) * np.sin(np.pi * t / d) ** 1.3
            lagen.append((at, x / np.abs(x).max(), 0.5 * (1 - 0.07 * i)))
            at += d + rng.uniform(0.035, 0.06)
    return raum(band(mische(4, *lagen), 250, 3000), 1.4, 0.55, 2200)


def kapelle():
    """Eigener kleiner Marsch in F für Trompeten, Posaune, Tuba und Trommeln, 16 Takte zu 2/4, nahtlos als Schleife."""
    viertel = 60 / 112
    takte = 16
    s = takte * 2 * viertel
    noten = {"C": -9, "D": -7, "E": -5, "F": -4, "G": -2, "A": 0, "B": 1}  # B ist das deutsche B
    hertz = lambda n: 440 * 2 ** ((noten[n[0]] + 12 * (int(n[1]) - 4)) / 12)
    aus = np.zeros(int((s + 2) * RATE))

    def dazu(at, x, g):
        i = max(0, int(at * RATE))
        aus[i : i + len(x)] += x * g

    def blech(f, dauer, hell, zahl):
        d = dauer * 0.92
        t = zeit(d)
        huelle = np.minimum(1, t / 0.035) * (0.75 + 0.25 * np.exp(-t * 7)) * np.minimum(1, (d - t) / 0.05)
        x = np.zeros(len(t))
        for _ in range(zahl):
            ph = 2 * np.pi * np.cumsum(f * (1 + rng.uniform(-0.005, 0.005) + 0.004 * np.sin(2 * np.pi * 5.4 * t + rng.uniform(0, 6)) * np.minimum(1, t * 3))) / RATE
            x += sum(np.sin(k * ph) * np.exp(-(k - 1) / (hell * (0.45 + 0.75 * huelle))) for k in range(1, 15))
        return x * huelle / zahl

    melodie = ("F4 2|A4 2|C5 3|A4 1|B4 1|A4 1|G4 1|B4 1|A4 4|D5 2|D5 2|C5 3|A4 1|G4 1|A4 1|B4 1|G4 1|F4 4|"
               "A4 1|B4 1|C5 2|D5 3|C5 1|B4 2|G4 2|C5 4|D5 1|C5 1|B4 1|A4 1|G4 3|C5 1|A4 2|G4 2|F4 4")
    at = 0.0
    for teil in melodie.split("|"):
        n, l = teil.split()
        d = int(l) * viertel / 2
        dazu(at + rng.uniform(-0.008, 0.012), blech(hertz(n), d, 3.4, 3), 0.42)
        dazu(at + rng.uniform(-0.004, 0.016), blech(hertz(n) * 2 ** (-(4 if n[0] in "AD" else 3) / 12), d, 2.6, 2), 0.20)
        at += d
    assert abs(at - s) < 1e-6, "Die Melodie füllt die Takte nicht"
    akkorde = ["F3 A3 C4", "F3 A3 C4", "E3 G3 C4", "F3 A3 C4", "F3 B3 D4", "F3 A3 C4", "E3 G3 C4", "F3 A3 C4",
               "F3 A3 C4", "F3 B3 D4", "G3 B3 D4", "E3 G3 C4", "F3 B3 D4", "E3 G3 C4", "E3 G3 C4", "F3 A3 C4"]
    basse = "F2 F2 C2 F2 B1 F2 C2 F2 F2 B1 G2 C2 B1 C2 C2 F2".split()
    for i, (akkord, b) in enumerate(zip(akkorde, basse)):
        for schlagzahl in range(2):
            t0 = (i * 2 + schlagzahl) * viertel
            tief = hertz(b) * (1 if schlagzahl == 0 or b[0] == "C" else 0.75)
            dazu(t0, blech(tief, viertel * 0.6, 2.2, 2), 0.55)
            for n in akkord.split():
                dazu(t0 + viertel / 2, blech(hertz(n), viertel * 0.35, 2.0, 1), 0.16)
            dazu(t0, toene(0.4, [(58, 1, 0.35), (91, 0.5, 0.2)]), 0.75)
            if schlagzahl == 0:
                dazu(t0, band(rauschen(0.5), 3000, 9000) * np.exp(-9 * zeit(0.5)), 0.10)
            for k, g in ((1, 0.8), (1.5, 0.35), (1.75, 0.35)) if i % 4 != 3 else ((0.5, 0.4), (1, 0.8), (1.25, 0.4), (1.5, 0.5), (1.75, 0.6)):
                dazu(t0 + (k % 1) * viertel * (1 if schlagzahl else 0) + (0 if schlagzahl else viertel / 2), schlag(0.12, 0.09, 900, 7000), 0.22 * g)
    x = raum(band(aus, 70, 2300), 1.2, 0.5, 1500)
    n = int(s * RATE)
    schleife = x[:n].copy()
    rest = x[n : 2 * n]
    schleife[: len(rest)] += rest      # Nachhall des Endes klingt am Anfang weiter
    return schleife


def raumton():
    """Stille eines alten Büros am Sonntag: Luft vor dem Fenster, ein Summen der Lampe, ein paar Vögel. Schleife ohne Naht."""
    s = 28
    n = s * RATE
    f = np.fft.rfftfreq(n, 1 / RATE)
    spektrum = np.fft.rfft(rng.standard_normal(n))      # im Frequenzraum gefiltert ist es von selbst periodisch
    luft = np.fft.irfft(spektrum / (1 + (f / 160) ** 1.7) * (f > 35), n)
    luft /= luft.std()
    t = np.arange(n) / RATE
    x = luft * (0.8 + 0.25 * np.sin(2 * np.pi * t / s) + 0.12 * np.sin(6 * np.pi * t / s)) * 0.05
    x += 0.004 * np.sin(2 * np.pi * 100 * t) + 0.002 * np.sin(2 * np.pi * 200 * t)
    voegel = np.zeros(n)
    for start, grund in ((3.1, 3300), (4.6, 3300), (9.8, 4100), (15.2, 3300), (16.4, 3300), (22.5, 2700)):
        at = start
        for _ in range(int(rng.integers(3, 7))):
            d = rng.uniform(0.06, 0.13)
            u = zeit(d)
            ton = np.sin(2 * np.pi * np.cumsum(grund * rng.uniform(0.9, 1.1) * (1 + rng.choice((-0.25, 0.18)) * u / d)) / RATE) * np.sin(np.pi * u / d) ** 1.5
            i = int(at * RATE)
            voegel[i : i + len(ton)] += ton
            at += d + rng.uniform(0.03, 0.12)
    hall = raum(voegel, 1.0, 0.6, 5000)[:n]
    return x + hall * 0.012


# Name -> (Erzeuger, Spitzenpegel)
TOENE = {
    "tick": (lambda: tick(1.0), 0.6), "tack": (lambda: tick(0.86), 0.6),
    "klingel": (lambda: tresenklingel(1480), 0.7), "klingel_neu": (lambda: tresenklingel(1480, True), 0.7),
    "glocke": (kirchglocke, 0.7), "papier_1": (lambda: papier(0), 0.6), "papier_2": (lambda: papier(1), 0.6), "papier_3": (lambda: papier(2), 0.6),
    "stempel": (stempel, 0.9), "waehlen": (waehlen, 0.6), "stimme_1": (lambda: stimme(0), 0.6), "stimme_2": (lambda: stimme(1), 0.6), "stimme_3": (lambda: stimme(2), 0.6),
    "bus": (bus, 0.7), "zug": (zug, 0.7), "krachen": (krachen, 0.95), "jubel": (jubel, 0.8), "lachen": (lachen, 0.7), "kapelle": (kapelle, 0.75), "raumton": (raumton, 0.35),
}
SCHLEIFEN = {"kapelle", "raumton"}


def main():
    global rng
    ZIEL.mkdir(exist_ok=True)
    for name in sys.argv[1:] or TOENE:
        bauen, spitze = TOENE[name]
        rng = np.random.default_rng(zlib.crc32(name.encode()))      # jeder Ton für sich wiederholbar
        x = bauen()
        x = x - x.mean()
        if name not in SCHLEIFEN:
            laut = np.nonzero(np.abs(x) > np.abs(x).max() * 0.002)[0]
            x = weich(x[: laut[-1] + 1], 0.001, 0.02)
        x = x / np.abs(x).max() * spitze
        subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact",
                        "-c:a", "libvorbis", "-q:a", "4", str(ZIEL / f"{name}.ogg")], input=x.astype(np.float32).tobytes(), check=True)
        db = 20 * np.log10(np.sqrt((x ** 2).mean()))
        print(f"{name}: {len(x) / RATE:.2f} s, Mittel {db:.0f} dB, Schwerpunkt {np.average(np.fft.rfftfreq(len(x), 1 / RATE), weights=np.abs(np.fft.rfft(x)) ** 2):.0f} Hz")


main()
