"""Setzt den Schriftzug auf die Motive aus dem Spiel und schreibt alle Grafiken für Steam in ihren Maßen.

Aufruf:  py -3 tools/steam/kapseln.py <ordner mit motiv_*.png> <zielordner>
Die Buchstaben sind hier gezeichnet, es steckt keine fremde Schrift darin. „Sonntag“ ist noch der Arbeitstitel (E-01).
"""
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

HOCH, STRICH = 1000, 235
CREME, TINTE, ROT = (250, 233, 192), (24, 13, 20), (172, 30, 24)


def weg(d, punkte, dick=STRICH):
    """Breiter Strich mit geraden Enden, links und rechts vom Weg."""
    links, rechts = [], []
    for i, (x, y) in enumerate(punkte):
        ax, ay = punkte[max(0, i - 1)]
        bx, by = punkte[min(len(punkte) - 1, i + 1)]
        n = math.hypot(bx - ax, by - ay)
        qx, qy = -(by - ay) / n * dick / 2, (bx - ax) / n * dick / 2
        links.append((x + qx, y + qy))
        rechts.append((x - qx, y - qy))
    d.polygon(links + rechts[::-1], fill=255)


def bogen(mx, my, rx, ry, von, bis, n=60):
    return [(mx + rx * math.cos(math.radians(von + (bis - von) * i / n)), my + ry * math.sin(math.radians(von + (bis - von) * i / n))) for i in range(n + 1)]


def buchstabe(z):
    h, t = HOCH, STRICH
    m = t / 2
    b = {"S": 640, "O": 1000, "N": 740, "T": 660, "A": 800, "G": 760}[z]
    bild = Image.new("L", (b, h), 0)
    d = ImageDraw.Draw(bild)
    if z == "S":
        r = (h - t) / 4
        oben = bogen(b / 2, m + r, b / 2 - m, r, -12, -270)
        unten = bogen(b / 2, h - m - r, b / 2 - m, r, -90, 168)
        weg(d, oben)
        weg(d, unten)
    elif z == "O":
        # Der Buchstabe ist eine Uhr, und sie steht auf vier
        d.ellipse((0, 0, h - 1, h - 1), fill=255)
        d.ellipse((130, 130, h - 131, h - 131), fill=0)
        for i in range(12):
            w = math.radians(i * 30)
            a, e = (300, 345) if i % 3 else (270, 345)
            d.line([(500 + a * math.sin(w), 500 - a * math.cos(w)), (500 + e * math.sin(w), 500 - e * math.cos(w))], fill=255, width=36 if i % 3 else 52)
        for grad, lang, dick in ((0, 300, 66), (120, 215, 88)):
            w = math.radians(grad)
            s, c = math.sin(w), math.cos(w)
            d.line([(500 - 60 * s, 500 + 60 * c), (500 + lang * s, 500 - lang * c)], fill=255, width=dick)
        d.ellipse((440, 440, 560, 560), fill=255)
    elif z == "N":
        d.rectangle((0, 0, t, h), fill=255)
        d.rectangle((b - t, 0, b, h), fill=255)
        d.polygon([(0, 0), (t + 20, 0), (b, h), (b - t - 20, h)], fill=255)
    elif z == "T":
        d.rectangle((0, 0, b, t - 25), fill=255)
        d.rectangle((b / 2 - m, 0, b / 2 + m, h), fill=255)
    elif z == "A":
        d.polygon([(0, h), (b / 2 - 130, 0), (b / 2 + 130, 0), (b, h), (b - t - 5, h), (b / 2, 210), (t + 5, h)], fill=255)
        d.rectangle((210, 610, b - 210, 790), fill=255)
    elif z == "G":
        weg(d, bogen(b / 2, h / 2, b / 2 - m, h / 2 - m, -38, -360))
        d.rectangle((b / 2 + 10, h / 2 - 20, b, h / 2 + 165), fill=255)
        d.rectangle((b - t, h / 2 - 20, b, h * .80), fill=255)
    return bild


def schriftzug(wort="SONNTAG", hoch=1000):
    """Freigestellt: cremefarbene Lettern, dunkler Rand und ein roter, verrutschter Unterdruck."""
    luft, rand = 70, 170
    teile = [buchstabe(z) for z in wort]
    eng = {("T", "A"): -150, ("A", "G"): -20}
    lage, x = [], rand
    for i, t in enumerate(teile):
        lage.append(x)
        x += t.width + luft + eng.get(tuple(wort[i:i + 2]), 0)
    form = Image.new("L", (x - luft + rand, HOCH + 2 * rand), 0)
    for t, px in zip(teile, lage):
        form.paste(255, (px, rand), t)

    # Kanten wie von einer Holzletter: leicht rund, leicht ausgefranst
    zufall = random.Random(4)
    korn = Image.new("L", (form.width // 9, form.height // 9))
    korn.putdata([zufall.randrange(256) for _ in range(korn.width * korn.height)])
    korn = korn.resize(form.size, Image.BICUBIC)
    weich = form.filter(ImageFilter.GaussianBlur(11))
    form = Image.blend(weich, korn, .12).point(lambda v: 255 if v > 122 else 0).filter(ImageFilter.GaussianBlur(1.5))
    kante = form.filter(ImageFilter.GaussianBlur(24)).point(lambda v: min(255, max(0, (v - 12) * 10)))
    schatten = ImageChops.offset(kante, 34, 40)

    bild = Image.new("RGBA", form.size, (*TINTE, 0))
    bild.paste((*TINTE, 255), (0, 0), ImageChops.lighter(kante, schatten))
    bild.paste((*ROT, 255), (0, 0), ImageChops.offset(form, 26, 30))
    bild.paste((*TINTE, 255), (0, 0), form.filter(ImageFilter.GaussianBlur(7)).point(lambda v: min(255, v * 3)))
    # Kleine Fehlstellen in der Farbe
    fehl = korn.point(lambda v: 255 if v > 222 else 0).filter(ImageFilter.GaussianBlur(2)).point(lambda v: v // 4)
    bild.paste((*CREME, 255), (0, 0), ImageChops.subtract(form, fehl))
    bild = bild.crop(bild.getbbox())
    return bild.resize((round(bild.width * hoch / bild.height), hoch), Image.LANCZOS)


# Name bei Steam: Motiv, Maße, Schriftzug (Breite, Mitte x, Mitte y) als Anteil am Bild
FORMATE = {
    "header_capsule": ("header", (920, 430), (.60, .335, .27)),
    "small_capsule": ("small", (462, 174), (.95, .505, .50)),
    "main_capsule": ("main", (1232, 706), (.66, .50, .185)),
    "vertical_capsule": ("vertical", (748, 896), (.92, .50, .150)),
    "library_capsule": ("library", (600, 900), (.92, .50, .150)),
    "library_header": ("header", (920, 430), (.60, .335, .27)),
    "library_hero": ("hero", (3840, 1240), None),
}


def main():
    quelle, ziel = Path(sys.argv[1]), Path(sys.argv[2])
    ziel.mkdir(parents=True, exist_ok=True)
    logo = schriftzug()
    for name, (motiv, mass, lage) in FORMATE.items():
        bild = Image.open(quelle / f"motiv_{motiv}.png").convert("RGB")
        if lage:
            breite, x, y = lage
            gross = logo.resize((round(bild.width * breite), round(bild.width * breite * logo.height / logo.width)), Image.LANCZOS)
            bild.paste(gross, (round(bild.width * x - gross.width / 2), round(bild.height * y - gross.height / 2)), gross)
        bild.resize(mass, Image.LANCZOS).save(ziel / f"{name}.png", optimize=True)
    # Schlussbild des Videos, 16:9
    gross = Image.open(quelle / "motiv_main.png").convert("RGB")
    breite, x, y = FORMATE["main_capsule"][2]
    schrift = logo.resize((round(gross.width * breite), round(gross.width * breite * logo.height / logo.width)), Image.LANCZOS)
    gross.paste(schrift, (round(gross.width * x - schrift.width / 2), round(gross.height * y - schrift.height / 2)), schrift)
    hoch = round(gross.width * 9 / 16)
    gross.crop((0, (gross.height - hoch) // 2, gross.width, (gross.height + hoch) // 2)).resize((1920, 1080), Image.LANCZOS).save(quelle / "schlussbild.png")
    logo.resize((1280, round(1280 * logo.height / logo.width)), Image.LANCZOS).save(ziel / "library_logo.png", optimize=True)


if __name__ == "__main__":
    main()
