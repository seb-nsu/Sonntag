"""Errechnet die Oberflächen des Büros (Farbe und Normale) nach game/textures. Eigener Code, keine Fotos, keine KI.

Aufruf: py -3 tools/buero/texturen.py   (braucht numpy und Pillow)
Alle Bilder kacheln nahtlos: Das Rauschen entsteht im Frequenzraum und ist damit von selbst periodisch.
"""
from pathlib import Path

import numpy as np
from PIL import Image

N = 1024
ZIEL = Path(__file__).resolve().parents[2] / "game" / "textures"
rng = np.random.default_rng(20260412)
FY, FX = np.meshgrid(np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N, indexing="ij")
Y, X = np.mgrid[0:N, 0:N] / N


def rauschen(sx: float, sy: float, exponent: float = 2.0) -> np.ndarray:
    """Periodisches Rauschen, Mittel 0, Streuung 1. sx, sy: typische Zahl der Flecken je Kachel."""
    f = np.sqrt((FX / sx) ** 2 + (FY / sy) ** 2)
    n = np.real(np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) / (1 + f) ** exponent * (f > 0)))
    return n / n.std()


def verlauf(t: np.ndarray, *farben) -> np.ndarray:
    t = np.clip(t, 0, 1) * (len(farben) - 1)
    f = np.array(farben, float)
    i = np.minimum(t.astype(int), len(farben) - 2)
    r = (t - i)[..., None]
    return f[i] * (1 - r) + f[i + 1] * r


def bild(pfad: Path, werte: np.ndarray, kante: int) -> None:
    b = Image.fromarray((np.clip(werte, 0, 1) * 255).astype(np.uint8))
    b.resize((kante, kante), Image.Resampling.BOX).save(pfad, optimize=True)


def sichern(name: str, farbe: np.ndarray, hoehe: np.ndarray, staerke: float, kante: int = 512) -> None:
    bild(ZIEL / f"{name}.png", farbe, kante)
    dx = (np.roll(hoehe, -1, 1) - np.roll(hoehe, 1, 1)) * staerke
    dy = (np.roll(hoehe, -1, 0) - np.roll(hoehe, 1, 0)) * staerke
    n = np.dstack([-dx, dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    bild(ZIEL / f"{name}_normal.png", n * 0.5 + 0.5, kante)


def holz(name: str, dunkel, mittel, hell, ringe: int) -> None:
    """Maserung läuft entlang X."""
    biegung = 0.10 * rauschen(1.6, 2.2, 3) + 0.012 * rauschen(5, 14)
    jahr = 0.5 + 0.5 * np.sin(2 * np.pi * (Y * ringe + biegung * ringe * 0.55))
    jahr = jahr ** 1.7
    faser = rauschen(3, 190, 1.5)
    fein = rauschen(14, 420, 1.2)
    fleck = rauschen(2, 5, 2.5)
    poren = np.clip(rauschen(26, 380, 1.1) - 1.5, 0, 1.2)
    t = 0.52 + 0.20 * (0.5 - jahr) + 0.075 * faser + 0.045 * fein + 0.07 * fleck
    farbe = verlauf(t, dunkel, mittel, hell) * (1 - 0.30 * poren[..., None])
    sichern(name, farbe, 0.05 * faser + 0.04 * fein - 0.35 * poren, 0.8, 1024)


def stoff(name: str, farbe, faeden: int, koernung: float) -> None:
    a, b = np.sin(2 * np.pi * X * faeden), np.sin(2 * np.pi * Y * faeden)
    webe = np.where(np.sin(np.pi * X * faeden) * np.sin(np.pi * Y * faeden) > 0, np.abs(a), np.abs(b))
    n = rauschen(200, 200, 1)
    ton = 0.93 + 0.10 * (webe - 0.5) + koernung * n + 0.035 * rauschen(4, 4)
    sichern(name, np.array(farbe) * ton[..., None], webe + 0.3 * n, 0.5)


def main() -> None:
    ZIEL.mkdir(exist_ok=True)
    holz("eiche", (0.20, 0.115, 0.06), (0.40, 0.255, 0.150), (0.56, 0.390, 0.245), 9)
    holz("nussbaum", (0.085, 0.048, 0.032), (0.185, 0.112, 0.074), (0.29, 0.185, 0.125), 11)
    n, m = rauschen(200, 200, 1), rauschen(3, 3, 2.2)
    filz = 0.93 + 0.055 * n + 0.035 * m
    sichern("filz", np.array((0.125, 0.225, 0.185)) * filz[..., None], n, 0.35)
    putz = rauschen(28, 28, 1.6)
    sichern("putz", np.array((0.80, 0.735, 0.60)) * (0.96 + 0.018 * putz + 0.035 * m)[..., None], putz, 0.22)
    strich = rauschen(4, 150, 1.6)
    sichern("lack", np.array((0.150, 0.245, 0.250)) * (0.96 + 0.025 * strich + 0.04 * m)[..., None], strich, 0.10)
    narbe = np.abs(rauschen(60, 60, 2.2))
    sichern("leder", np.ones(3) * (0.80 + 0.10 * np.clip(narbe, 0, 1.6) + 0.05 * m)[..., None], np.clip(narbe, 0, 1.2), 0.9)
    faser = rauschen(120, 120, 1.2)
    sichern("papier", np.array((0.93, 0.895, 0.80)) * (0.97 + 0.012 * faser + 0.02 * m)[..., None], faser, 0.05)
    kork = rauschen(90, 90, 1.4)
    sichern("kork", verlauf(0.55 + 0.17 * kork, (0.27, 0.15, 0.08), (0.60, 0.42, 0.26), (0.74, 0.57, 0.38)), kork, 0.25)
    stoff("stoff", (0.95, 0.95, 0.95), 128, 0.03)
    # Rauheit für Messing und Lack (Versuch „rauheit“): blank gegriffene Stellen, matte Flecken und feine Wischspuren
    griff, wisch = rauschen(5, 5, 2.0), rauschen(6, 170, 1.4)
    bild(ZIEL / "rauheit.png", 0.62 + 0.17 * griff + 0.06 * wisch + 0.03 * rauschen(90, 90, 1.2), 512)


if __name__ == "__main__":
    main()
