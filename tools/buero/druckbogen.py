"""Zeichnet alle Papiere der Fundstücke auf einen Bogen: game/textures/druckbogen.png. Eigener Code, keine KI.

Aufruf: py -3 tools/buero/druckbogen.py   (braucht numpy und Pillow)
Namen, Uhrzeiten und Hinweise stehen nie auf dem Papier, denn die sagt das Spiel und sie ändern sich mit dem Tag.
Handschrift ist deshalb nur angedeutet.
"""
import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

from bogen import SEITE, lage

SPIEL = Path(__file__).resolve().parents[2] / "game"
r = random.Random(16)
SCHWARZ, BLAU, ROT, BLEI = (38, 32, 34), (38, 52, 104), (160, 34, 28), (92, 86, 84)
bogen = Image.new("RGB", (SEITE, SEITE), (228, 218, 194))


def schrift(groesse, fett=True):
    return ImageFont.truetype(str(SPIEL / "fonts" / ("DejaVuSerif-Bold.ttf" if fett else "DejaVuSerif.ttf")), groesse)


def papier(b, h, farbe):
    """Blatt mit Faser, dunklerem Rand und zwei Knicken."""
    n = np.random.default_rng(b * 7 + h)
    fein = n.normal(0, 3.0, (h, b))
    grob = np.asarray(Image.fromarray(n.normal(128, 60, (h // 24 + 2, b // 24 + 2)).clip(0, 255).astype(np.uint8)).resize((b, h), Image.Resampling.BICUBIC), float) / 255 - 0.5
    y, x = np.mgrid[0:h, 0:b]
    rand = np.minimum(np.minimum(x, b - 1 - x), np.minimum(y, h - 1 - y))
    w = fein + grob * 16 - 26 * np.exp(-rand / 9.0)
    return Image.fromarray((np.array(farbe, float) + w[..., None]).clip(0, 255).astype(np.uint8))


def text(d, ort, t, groesse, farbe=SCHWARZ, fett=True, anker="la"):
    d.text(ort, t, font=schrift(groesse, fett), fill=farbe, anchor=anker)


def kritzel(d, x, y, breite, hoch=13, farbe=BLAU, dick=3):
    """Handschrift, die man nicht lesen kann: Wörter aus Schlaufen."""
    ende = x + breite
    while x < ende - 14:
        wort = min(ende - x, r.randint(34, 92))
        punkte, phase = [], r.random() * 6
        for i in range(int(wort / 1.5)):
            t = i * 1.5
            auf = math.sin(t * 0.55 + phase) * (0.42 + 0.30 * math.sin(t * 0.17 + phase * 3))
            if r.random() < 0.035:
                auf -= 0.8
            punkte.append((x + t + math.cos(t * 0.55 + phase) * hoch * 0.22, y - auf * hoch * 0.62))
        d.line(punkte, fill=farbe, width=dick, joint="curve")
        x += wort + r.randint(10, 17)


def grau(d, x, y, breite, zeilen, abstand=13, farbe=BLEI):
    """Kleingedrucktes: Wörter als kurze Balken."""
    for z in range(zeilen):
        w = x
        while w < x + breite * (1 if z < zeilen - 1 else 0.6):
            l = min(r.randint(9, 34), x + breite - w)
            d.rectangle((w, y + z * abstand, w + l, y + z * abstand + 4), fill=farbe)
            w += l + 6


def feld(d, x, y, breite, name, farbe=BLAU):
    text(d, (x, y), name, 15, BLEI, False)
    d.line((x, y + 47, x + breite, y + 47), fill=SCHWARZ, width=2)
    kritzel(d, x + 8, y + 36, breite * r.uniform(0.55, 0.85), farbe=farbe)


def stempel(blatt, mitte, zeilen, farbe=ROT, rund=True, dreh=-12, gross=150):
    """Abdruck mit fleckiger Farbe."""
    maske = Image.new("L", (gross * 2, gross * 2), 0)
    d = ImageDraw.Draw(maske)
    m = gross
    if rund:
        d.ellipse((m - gross * .48, m - gross * .48, m + gross * .48, m + gross * .48), outline=255, width=5)
        d.ellipse((m - gross * .38, m - gross * .38, m + gross * .38, m + gross * .38), outline=255, width=2)
    else:
        d.rounded_rectangle((m - gross * .72, m - gross * .30, m + gross * .72, m + gross * .30), 6, outline=255, width=5)
    for i, z in enumerate(zeilen):
        s = schrift(round(gross * (0.115 if rund else 0.18)))
        d.text((m, m + (i - (len(zeilen) - 1) / 2) * gross * 0.19), z, font=s, fill=255, anchor="mm")
    maske = maske.rotate(dreh, Image.Resampling.BICUBIC)
    n = np.random.default_rng(gross + len(zeilen)).normal(200, 120, (maske.height // 3 + 1, maske.width // 3 + 1)).clip(30, 255).astype(np.uint8)
    maske = ImageChops.multiply(maske, Image.fromarray(n).resize(maske.size, Image.Resampling.BICUBIC))
    blatt.paste(Image.new("RGB", maske.size, farbe), (round(mitte[0] - gross), round(mitte[1] - gross)), maske)


def strichcode(d, x, y, breite, hoch):
    while breite > 0:
        w = r.choice((2, 2, 3, 5))
        d.rectangle((x, y, x + w - 1, y + hoch), fill=SCHWARZ)
        s = w + r.choice((2, 3, 5))
        x, breite = x + s, breite - s


def fahrschein(b, h):
    p = papier(b, h, (232, 200, 128)); d = ImageDraw.Draw(p)
    d.rectangle((0, 0, b, 74), fill=(150, 52, 36))
    text(d, (b / 2, 37), "STADTBUS", 38, (244, 226, 184), anker="mm")
    text(d, (b / 2, 122), "FAHRSCHEIN", 32, anker="mm")
    d.line((24, 150, b - 24, 150), fill=SCHWARZ, width=3)
    for i, n in enumerate(("Linie", "Abfahrt", "Tarif")):
        feld(d, 26, 168 + i * 66, b - 52, n, SCHWARZ)
    strichcode(d, 28, 392, b - 60, 58)
    grau(d, 28, 474, b - 56, 4)
    return p


def terminkarte(b, h):
    p = papier(b, h, (240, 236, 222)); d = ImageDraw.Draw(p)
    d.rectangle((26, 26, 74, 74), outline=(36, 104, 92), width=4)
    d.rectangle((45, 34, 55, 66), fill=(36, 104, 92)); d.rectangle((34, 45, 66, 55), fill=(36, 104, 92))
    text(d, (92, 26), "PRAXIS AM BAHNHOF", 32, (36, 104, 92))
    grau(d, 94, 66, 300, 1)
    d.line((26, 92, b - 26, 92), fill=(36, 104, 92), width=3)
    feld(d, 28, 108, 300, "Patient"); feld(d, 28, 176, 300, "Ihr Termin")
    kritzel(d, 40, 286, 330, 16, ROT, 4)
    grau(d, 28, 314, 300, 2, 12)
    stempel(p, (440, 220), ("PRAXIS", "BAHNHOF"), (36, 70, 128), gross=150)
    return p


def bestellzettel(b, h):
    p = papier(b, h, (242, 236, 220)); d = ImageDraw.Draw(p)
    text(d, (b / 2, 52), "BÄCKEREI", 40, (120, 62, 28), anker="mm")
    for s in (-1, 1):
        for i in range(5):
            x = b / 2 + s * (142 + i * 9)
            d.ellipse((x - 5, 48 - i * 5, x + 5, 60 - i * 5), fill=(190, 134, 60))
    grau(d, 118, 88, 180, 1)
    for i in range(8):
        y = 132 + i * 50
        d.rectangle((28, y + 4, 48, y + 24), outline=SCHWARZ, width=2)
        d.line((62, y + 30, b - 28, y + 30), fill=(160, 140, 116), width=1)
        kritzel(d, 66, y + 18, r.randint(150, 270))
        if i < 5:
            d.line((28, y + 12, 36, y + 24, 54, y - 4), fill=BLAU, width=4)
    grau(d, 28, 548, b - 60, 3)
    return p


def abholschein(b, h):
    p = papier(b, h, (190, 212, 188)); d = ImageDraw.Draw(p)
    d.rectangle((14, 14, b - 14, h - 14), outline=(40, 82, 60), width=3)
    text(d, (32, 26), "ABHOLSCHEIN", 38, (40, 82, 60))
    text(d, (b - 32, 34), "Paketschalter", 20, (40, 82, 60), False, "ra")
    d.line((14, 78, b - 14, 78), fill=(40, 82, 60), width=3)
    feld(d, 34, 94, 290, "Empfänger", SCHWARZ); feld(d, 34, 160, 290, "Sendung", SCHWARZ)
    strichcode(d, 356, 98, 186, 62)
    kritzel(d, 40, 262, 260, 16, ROT, 4)
    grau(d, 34, 300, 270, 4, 14, (90, 116, 96))
    stempel(p, (440, 262), ("NICHT", "ABGEHOLT"), rund=False, dreh=9, gross=150)
    return p


def besucherzettel(b, h):
    p = papier(b, h, (210, 218, 232)); d = ImageDraw.Draw(p)
    d.rectangle((0, 0, b, 66), fill=(44, 62, 104))
    text(d, (b / 2, 33), "RATHAUS", 36, (226, 228, 236), anker="mm")
    text(d, (b / 2, 96), "Besucherschein", 26, (44, 62, 104), anker="mm")
    for i, n in enumerate(("Name", "Zimmer", "Kommt", "Geht")):
        feld(d, 28 + (i % 2) * (b / 2 - 14), 124 + (i // 2) * 72, b / 2 - 44, n)
    kritzel(d, 34, 296, b - 90, 14); kritzel(d, 34, 332, b - 160, 14)
    grau(d, 28, 420, 160, 3)
    stempel(p, (280, 400), ("RATHAUS", "PFORTE"), gross=140)
    return p


def lieferliste(b, h):
    p = papier(b, h, (238, 232, 214)); d = ImageDraw.Draw(p)
    text(d, (30, 58), "LIEFERUNGEN", 34)
    grau(d, 30, 102, 230, 2)
    for x in (30, 88, 300, 418):
        d.line((x, 146, x, h - 40), fill=SCHWARZ, width=2)
    for i in range(10):
        y = 146 + i * 45
        d.line((30, y, 418, y), fill=SCHWARZ, width=2 if i else 4)
        if 0 < i < 7:
            text(d, (59, y + 22), str(i), 20, anker="mm")
            kritzel(d, 98, y + 26, r.randint(110, 190))
            kritzel(d, 312, y + 26, 84, 12)
    for _ in range(9):
        x, y, s = r.gauss(330, 60), r.gauss(520, 50), r.uniform(4, 20)
        d.ellipse((x - s, y - s * .8, x + s, y + s * .8), fill=(42, 32, 26))
    return p


def fundzettel(b, h):
    p = papier(b, h, (246, 240, 222)); d = ImageDraw.Draw(p)
    d.rectangle((18, 18, b - 18, h - 18), outline=SCHWARZ, width=4); d.rectangle((26, 26, b - 26, h - 26), outline=SCHWARZ, width=1)
    text(d, (b / 2, 70), "FUNDBÜRO", 46, anker="mm")
    text(d, (b / 2, 112), "Verlustanzeige", 24, SCHWARZ, False, "mm")
    d.line((40, 138, b - 40, 138), fill=SCHWARZ, width=2)
    for i, n in enumerate(("Gegenstand", "Verloren am", "Ort", "Eigentümer")):
        feld(d, 46, 156 + i * 72, b - 92, n)
    grau(d, 46, 462, b - 92, 3)
    stempel(p, (340, 545), ("FUNDBÜRO",), rund=False, dreh=7, gross=130)
    kritzel(d, 50, 566, 170, 18)
    return p


def fahrkarte(b, h):
    p = papier(b, h, (208, 164, 104)); d = ImageDraw.Draw(p)
    d.rectangle((b - 110, 0, b - 66, h), fill=(166, 44, 34))
    text(d, (24, 20), "EINFACHE FAHRT", 32)
    text(d, (24, 66), "2. Klasse", 26, SCHWARZ, False)
    d.line((24, 112, b - 130, 112), fill=SCHWARZ, width=3)
    text(d, (24, 128), "Fundbüro am Bahnhof", 19, SCHWARZ, False)
    kritzel(d, 28, 184, 260, 15, SCHWARZ)
    grau(d, 24, 218, 330, 2, 13, (120, 88, 52))
    stempel(p, (330, 170), ("SCHALTER",), (56, 44, 96), rund=False, dreh=-8, gross=110)
    d.ellipse((b - 46, h / 2 - 16, b - 14, h / 2 + 16), fill=(52, 38, 26))
    return p


def absagebrief(b, h):
    p = papier(b, h, (238, 232, 216)); d = ImageDraw.Draw(p)
    d.line((0, 0, b * .5, h * .54, b, 0), fill=(206, 196, 172), width=4)
    text(d, (30, 24), "RATHAUS", 24, (44, 62, 104)); grau(d, 30, 58, 150, 3)
    d.rectangle((b - 138, 24, b - 30, 150), fill=(74, 108, 140), outline=(244, 240, 228), width=7)
    d.polygon([(b - 118, 126), (b - 84, 62), (b - 50, 126)], fill=(222, 214, 190)); d.ellipse((b - 72, 42, b - 52, 62), fill=(232, 186, 88))
    for i in range(5):
        d.arc((b - 330, 26 + i * 18, b - 230, 62 + i * 18), 200, 340, fill=SCHWARZ, width=3); d.arc((b - 232, 26 + i * 18, b - 132, 62 + i * 18), 20, 160, fill=SCHWARZ, width=3)
    for i in range(3):
        kritzel(d, 280, 236 + i * 52, 300 - i * 50, 19, BLAU, 4)
    kritzel(d, 40, 404, 180, 14, BLEI, 3)
    return p


def bild(b, h):
    """Kinderzeichnung mit Wachsmalstiften: Umzug auf der Brücke."""
    p = papier(b, h, (244, 240, 226))
    ebene = Image.new("RGB", (b, h), (255, 255, 255)); d = ImageDraw.Draw(ebene)

    def strich(punkte, farbe, dick=9):
        for _ in range(2):
            d.line([(x + r.uniform(-2.5, 2.5), y + r.uniform(-2.5, 2.5)) for x, y in punkte], fill=farbe, width=dick, joint="curve")

    def schraffur(x0, y0, x1, y1, farbe, schritt=13, dick=8):
        x = x0
        while x < x1:
            d.line((x + r.uniform(-4, 4), y1 + r.uniform(-7, 7), x + 24 + r.uniform(-4, 4), y0 + r.uniform(-7, 7)), fill=farbe, width=dick)
            x += schritt

    sonne = (232, 172, 32)
    d.ellipse((646, 34, 726, 114), fill=sonne)
    for i in range(11):
        w = math.tau * i / 11
        strich([(686 + 54 * math.cos(w), 74 + 54 * math.sin(w)), (686 + 82 * math.cos(w), 74 + 82 * math.sin(w))], sonne, 7)
    schraffur(10, 446, b - 30, 530, (64, 122, 190)); strich([(x, 440 + 9 * math.sin(x / 26)) for x in range(8, b - 8, 12)], (36, 84, 160), 8)
    holz = (128, 78, 40)
    bogen_ = lambda x, tief: 372 - 62 * math.sin(math.pi * (x - 40) / (b - 80)) + tief
    strich([(x, bogen_(x, 0)) for x in range(40, b - 39, 16)], holz, 13)
    strich([(x, bogen_(x, -56)) for x in range(40, b - 39, 16)], holz, 7)
    for x in range(56, b - 40, 44):
        strich([(x, bogen_(x, -56)), (x, bogen_(x, 0))], holz, 6)
    strich([(150, bogen_(150, 0)), (138, 500)], holz, 12); strich([(b - 150, bogen_(b - 150, 0)), (b - 138, 500)], holz, 12)
    farben = [(196, 44, 40), (52, 116, 70), (206, 124, 32), (96, 60, 140), (40, 84, 150), (184, 60, 110)]
    for i in range(7):
        x = 122 + i * 82
        klein = i == 3
        fuss = bogen_(x, -8); kopf = fuss - (92 if klein else 132)
        f = farben[i % 6]
        d.polygon([(x - 20, fuss - 26), (x + 20, fuss - 26), (x + 8, kopf + 34), (x - 8, kopf + 34)], fill=f)
        strich([(x - 9, fuss - 26), (x - 11, fuss)], SCHWARZ, 6); strich([(x + 9, fuss - 26), (x + 12, fuss)], SCHWARZ, 6)
        d.ellipse((x - 17, kopf, x + 17, kopf + 34), fill=(236, 190, 150), outline=SCHWARZ, width=4)
        d.arc((x - 9, kopf + 8, x + 9, kopf + 26), 20, 160, fill=SCHWARZ, width=3)
        strich([(x - 10, kopf + 50), (x - 32, kopf + 66)], SCHWARZ, 5); strich([(x + 10, kopf + 50), (x + 34, kopf + 40)], SCHWARZ, 5)
        if klein:
            d.pieslice((x - 22, kopf - 16, x + 22, kopf + 26), 180, 360, fill=(204, 28, 28)); d.ellipse((x - 8, kopf - 26, x + 8, kopf - 10), fill=(204, 28, 28))
        elif i % 2 == 0:
            d.polygon([(x + 34, kopf + 34), (x + 62, kopf + 18), (x + 62, kopf + 52)], fill=sonne)
    for i in range(9):
        x = 50 + i * 62
        strich([(x, 38 + 14 * math.sin(i)), (x + 62, 38 + 14 * math.sin(i + 1))], SCHWARZ, 4)
        d.polygon([(x + 8, 44 + 14 * math.sin(i)), (x + 46, 44 + 14 * math.sin(i)), (x + 27, 88 + 14 * math.sin(i))], fill=farben[i % 6])
    # Wachs deckt nur auf den Spitzen des Papiers
    korn = np.random.default_rng(5).normal(0.72, 0.42, (h // 2, b // 2)).clip(0, 1)
    korn = Image.fromarray((korn * 255).astype(np.uint8)).resize((b, h), Image.Resampling.BICUBIC)
    maske = ImageChops.multiply(korn, ebene.convert("L").point(lambda v: 0 if v > 250 else 255))
    p.paste(ebene, (0, 0), maske)
    return p


def notenschild(b, h):
    p = papier(b, h, (236, 224, 196)); d = ImageDraw.Draw(p)
    d.rectangle((10, 10, b - 10, h - 10), outline=ROT, width=4); d.rectangle((17, 17, b - 17, h - 17), outline=ROT, width=1)
    text(d, (b / 2, 38), "NOTEN", 28, anker="mm")
    for i in range(5):
        d.line((44, 82 + i * 9, b - 44, 82 + i * 9), fill=SCHWARZ, width=1)
    for i, t in enumerate((3, 1, 2, 0, 3, 2)):
        x, y = 74 + i * 42, 82 + t * 9
        d.ellipse((x - 7, y - 5, x + 7, y + 5), fill=SCHWARZ); d.line((x + 6, y, x + 6, y - 30), fill=SCHWARZ, width=2)
    kritzel(d, 60, 160, 220, 13)
    return p


def stockzettel(b, h):
    p = papier(b, h, (244, 238, 218)); d = ImageDraw.Draw(p)
    d.ellipse((b / 2 - 8, 12, b / 2 + 8, 28), fill=(60, 46, 36))
    for i in range(5):
        kritzel(d, 18, 66 + i * 38, b - 40 - (i == 4) * 60, 14)
    return p


def becherzettel(b, h):
    p = papier(b, h, (240, 234, 214)); d = ImageDraw.Draw(p)
    text(d, (b / 2, 24), "DIENST", 26, anker="mm"); d.line((14, 42, b - 14, 42), fill=SCHWARZ, width=2)
    kritzel(d, 20, 72, b - 44)
    for g in range(3):
        x = 24 + g * 54
        for i in range(4):
            d.line((x + i * 9, 104 + r.randint(-3, 3), x + i * 9 + 2, 146 + r.randint(-3, 3)), fill=BLAU, width=3)
        if g < 2:
            d.line((x - 6, 140, x + 34, 108), fill=BLAU, width=3)
    grau(d, 18, 178, b - 40, 2)
    return p


def dienstschild(b, h):
    p = Image.new("RGB", (b, h), (30, 44, 80)); d = ImageDraw.Draw(p)
    gold = (226, 190, 104)
    d.rectangle((8, 8, b - 8, h - 8), outline=gold, width=4)
    text(d, (b / 2, 56), "BAHNHOFSDIENST", 37, gold, anker="mm")
    text(d, (b / 2, 112), "O. REITER", 34, gold, anker="mm")
    return p


def kuchentafel(b, h):
    p = papier(b, h, (52, 56, 54)); d = ImageDraw.Draw(p)
    kreide = (226, 222, 208)
    # Halb weggewischt: darunter schimmert noch, was es geben sollte
    for i in range(3):
        kritzel(d, 40, 176 + i * 42, 200 - i * 24, 14, (104, 108, 104), 4)
        kritzel(d, 330, 176 + i * 42, 70, 12, (104, 108, 104), 4)
    for i in range(26):
        y = 160 + r.randint(0, 110)
        d.line((r.randint(20, 120), y, r.randint(300, b - 20), y - r.randint(6, 26)), fill=(66, 70, 68), width=r.randint(3, 9))
    text(d, (b / 2, 72), "KUCHEN", 64, kreide, anker="mm")
    d.line((84, 88, b - 78, 58), fill=kreide, width=7)
    text(d, (b / 2, 214), "heute keiner", 44, kreide, False, "mm")
    kritzel(d, b - 170, h - 26, 130, 12, kreide, 3)
    return p


def liederheft(b, h):
    p = papier(b, h, (232, 214, 150)); d = ImageDraw.Draw(p)
    d.rectangle((16, 16, b - 16, h - 16), outline=(70, 92, 60), width=4)
    text(d, (b / 2, 66), "UNSERE LIEDER", 38, (70, 92, 60), anker="mm")
    for z in range(2):
        y = 118 + z * 74
        for i in range(5):
            d.line((44, y + i * 9, b - 44, y + i * 9), fill=SCHWARZ, width=1)
        for i in range(8):
            x, n = 66 + i * 38, y + 36 - r.randint(0, 6) * 5
            d.ellipse((x - 7, n - 5, x + 7, n + 5), fill=SCHWARZ); d.line((x + 6, n, x + 6, n - 28), fill=SCHWARZ, width=2)
    kritzel(d, 60, 282, 250, 14)
    # Der Hund, mit Buntstift und viel Schwung
    rot = (188, 74, 40)
    for i in range(34):
        x = 130 + i * 4
        d.line((x + r.randint(-4, 4), 362 + r.randint(-5, 5), x + r.randint(-4, 8), 424 + r.randint(-6, 6)), fill=rot, width=4)
    d.ellipse((246, 318, 318, 380), outline=rot, width=7)
    for i in range(12):
        d.line((254 + i * 5, 330 + r.randint(-4, 4), 256 + i * 5, 370 + r.randint(-4, 4)), fill=rot, width=4)
    d.line((252, 326, 238, 372), fill=(120, 44, 24), width=9)
    for x in (142, 164, 232, 256):
        d.line((x, 420, x + r.randint(-6, 6), 468), fill=rot, width=8)
    d.line((132, 372, 92, 334), fill=rot, width=8)
    d.ellipse((284, 336, 294, 346), fill=SCHWARZ); d.ellipse((310, 346, 324, 358), fill=SCHWARZ)
    d.line((60, 472, b - 60, 468), fill=(84, 130, 60), width=6)
    return p


def zifferblatt(b, h):
    p = papier(b, h, (240, 232, 208)); d = ImageDraw.Draw(p)
    m = b / 2
    for i in range(60):
        w = math.tau * i / 60
        innen = 0.40 if i % 5 == 0 else 0.445
        d.line((m + math.sin(w) * b * innen, m - math.cos(w) * b * innen, m + math.sin(w) * b * .47, m - math.cos(w) * b * .47), fill=SCHWARZ, width=5 if i % 5 == 0 else 2)
    for i in range(1, 13):
        w = math.tau * i / 12
        text(d, (m + math.sin(w) * b * .325, m - math.cos(w) * b * .325), str(i), 24, anker="mm")
    text(d, (m, m - 34), "17 STEINE", 10, BLEI, False, "mm")
    return p


for name, (x, y, b, h) in lage().items():
    blatt = globals()[name](b, h).filter(ImageFilter.GaussianBlur(0.5))
    # Rand verlängern, damit verkleinerte Bildstufen nicht die Farbe des Nachbarn ziehen
    bogen.paste(blatt.resize((b + 6, h + 6)), (x - 3, y - 3))
    bogen.paste(blatt, (x, y))
bogen.save(SPIEL / "textures" / "druckbogen.png", optimize=True)
print("druckbogen.png geschrieben")
