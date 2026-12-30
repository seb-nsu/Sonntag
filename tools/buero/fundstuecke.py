"""Baut alle Fundstücke in Blender und schreibt game/models/fundstuecke.glb, ein Knoten je Art.

Aufruf:  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P tools/buero/fundstuecke.py
Der Nullpunkt liegt unter der Mitte auf der Tischplatte. Papiere bekommen ihren Ausschnitt aus dem Druckbogen (bogen.py).
"""
import math
import sys
from pathlib import Path

import bpy     # zuerst: ohne Blender, mit dem Paket bpy von PyPI, gibt es bmesh erst danach
import bmesh
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from bogen import MASSE, SEITE, lage
from formen import an, ausgeben, drehteil, fertig, flaeche, gruppe, kiste, kugel, leeren, ring, rohr, walze, zufall

ZIEL = Path(__file__).resolve().parents[2] / "game" / "models" / "fundstuecke.glb"
LAGE = lage()


def druck(name, form, nu=10, nv=10, mat="druckbogen"):
    """Fläche form(u, v) mit dem Papier dieses Namens. u läuft nach rechts, v nach unten."""
    x, y, b, h = LAGE[name]
    bm = bmesh.new()
    schicht = bm.loops.layers.uv.verify()
    v = [[bm.verts.new(form(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    for j in range(nv):
        for i in range(nu):
            ecken = [(i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j)]
            face = bm.faces.new([v[q][p] for p, q in ecken])
            for l, (p, q) in zip(face.loops, ecken):
                l[schicht].uv = ((x + p / nu * b) / SEITE, 1 - (y + q / nv * h) / SEITE)
    fertig(bm, mat, 60, uv=True)


def blatt(name, welle=0.004, falz=0.0, dicke=0.0008, hoch=0.0015, ecke=0.0, rueck="papier"):
    """Liegendes Papier: leicht gewellt, mit Falz in der Mitte und einer aufstehenden Ecke."""
    b, h = MASSE[name]
    def form(u, v, unten=0.0):
        y = hoch + welle * (0.5 + 0.5 * math.sin(u * 4.1 + v * 2.3)) * (0.3 + abs(u - 0.5) + abs(v - 0.5))
        y += falz * (1 - abs(v - 0.5) * 2) + ecke * max(0, u + v - 1.35) ** 2 * 6
        return Vector(((u - 0.5) * b, y - unten, (v - 0.5) * h))
    druck(name, form, 14, 14)
    flaeche(lambda u, v: form(1 - u, v, dicke), 14, 14, rueck, 0, b, h)
    # Schnittkante, damit das Blatt eine Dicke hat
    rand = [(i / 14, 0) for i in range(14)] + [(1, i / 14) for i in range(14)] + [(1 - i / 14, 1) for i in range(14)] + [(0, 1 - i / 14) for i in range(15)]
    flaeche(lambda u, v: form(*rand[round(u * 56)], dicke * v), 56, 1, rueck)


def uhr():
    # Gehäuse mit Lünette, Krone und Bandanstößen
    drehteil([(.030, .003), (.037, .005), (.041, .009), (.0415, .013), (.040, .016), (.0375, .0175), (.0365, .0165), (.0365, .0145)], (0, 0, 0), "chrom", teile=56)
    druck("zifferblatt", lambda u, v: Vector(((u - .5) * 2 * .037 * math.sqrt(1 - 2 * (v - .5) ** 2), .0148, (v - .5) * 2 * .037 * math.sqrt(1 - 2 * (u - .5) ** 2))), 14, 14)
    walze(.0055, .008, (.041, .010, 0), "chrom", .001, (0, 0, -90), 16)
    for z in (-1, 1):
        for x in (-1, 1):
            kiste((.006, .008, .018), (x * .0195, .0085, z * .042), "chrom", .002, (z * 18, 0, 0))
        walze(.0016, .036, (-.018, .007, z * .047), "chrom", .0003, (0, 0, -90), 10)
    for grad, lang, breit in ((247, .021, .0036), (84, .031, .0026)):
        with an((0, .0160, 0), (0, -grad, 0)):
            kiste((breit, .0008, lang), (0, 0, -lang / 2 + .004), "tinte", .0003)
    walze(.0026, .0016, (0, .0156, 0), "messing", .0004, teile=16)
    # Lederband: zwei Hälften, die sich zum Tisch wölben
    def band(richtung, lang):
        def form(u, v):
            breite = .036 - .010 * v
            return Vector(((u - .5) * breite, .0075 * math.cos(v * 2.2) + .0025 + .0007 * math.cos((u - .5) * 6), richtung * (.046 + lang * v)))
        flaeche(form, 6, 16, "leder_braun", .0028, .036, lang)
        for s in (-1, 1):
            for i in range(int(lang / .006)):
                p = form(.5 + s * .40, (i + .5) / (lang / .006))
                kiste((.0007, .0006, .0032), (p.x, p.y + .0004, p.z), "schnur", .0002)
        return form
    kurz = band(-1, .070)
    lang = band(1, .105)
    for i in range(5):
        p = lang(.5, .45 + i * .10)
        walze(.0016, .0008, (p.x, p.y + .0001, p.z), "tinte", .0002, teile=10)
    ende = kurz(.5, 1)
    with an((0, ende.y + .001, ende.z - .004)):
        for s in (-1, 1):
            kiste((.0028, .003, .020), (s * .0155, 0, 0), "messing", .001)
            kiste((.034, .003, .0028), (0, 0, s * .0095), "messing", .001)
        kiste((.0018, .0018, .020), (0, .0014, -.001), "messing", .0006)


def halsband():
    # Lederriemen, hochkant als Ring
    def riemen(u, v):
        w = math.tau * u * .965 + .15
        r = .078 + .004 * math.sin(2 * w)
        return Vector((r * math.cos(w), .002 + .020 * v, r * .92 * math.sin(w)))
    flaeche(riemen, 72, 4, "leder_rot", .0035, .5, .02)
    for i in range(11):
        w = math.tau * i / 12 + .75
        r = .0800 + .004 * math.sin(2 * w)
        kugel(.0030, (r * math.cos(w), .012, r * .92 * math.sin(w)), "messing")
    with an((.082, .012, 0)):
        for s in (-1, 1):
            kiste((.004, .004, .024), (0, s * .013, 0), "messing", .0012)
            kiste((.004, .028, .004), (0, 0, s * .012), "messing", .0012)
        kiste((.003, .003, .026), (.002, 0, 0), "messing", .001)
    # D-Ring, Marke und das abgerissene Ende der Leine
    ring(.010, .0016, (0, .008, .0815), "chrom", (18, 0, 0))
    ring(.0055, .0010, (.002, .004, .094), "chrom")
    drehteil([(0, .0010), (.0165, .0010), (.0178, .0020), (.0165, .0030), (.0150, .0026), (0, .0026)], (.006, 0, .114), "messing", (0, 0, 0), 40)
    for i in range(3):
        kiste((.018 - i * .003, .0004, .0014), (.006, .0030, .108 + i * .005), "tinte", .0001)
    rohr([(-.004, .009, .084), (-.020, .010, .092), (-.034, .004, .108), (-.052, .003, .110), (-.066, .004, .100)], .0042, "stoff_blau", 10)
    for i in range(7):
        rohr([(-.066, .004, .100), (-.074 - .003 * (i % 3), .004 + .001 * i, .096 - .003 * i), (-.080 - .002 * (i % 4), .002 + .0015 * (i % 3), .096 - .005 * i)], .0008, "stoff_blau", 5)
    # Schrittzähler
    with an((-.081, .012, 0)):
        kiste((.012, .024, .032), (0, 0, 0), "bakelit", .003)
        kiste((.001, .013, .022), (-.0061, .002, 0), "zifferblatt", .0004)
        for i in range(4):
            kiste((.0006, .008, .0012), (-.0067, .002, -.0066 + i * .0044), "tinte", .0001)


def thermosbecher():
    drehteil([(.033, 0), (.0375, .002), (.0395, .006), (.0395, .010), (.0385, .012), (.0400, .016), (.0405, .080), (.0400, .140), (.0370, .150), (.0345, .156), (.0345, .160)], (0, 0, 0), "email_blau", teile=56)
    for y in (.012, .144):
        ring(.0392, .0014, (0, y, 0), "chrom")
    # Deckel ist zugleich der Becher: Rillen und Henkel
    profil = [(.0350, .158), (.0415, .159), (.0425, .162)]
    for i in range(5):
        profil += [(.0425, .166 + i * .005), (.0415, .1675 + i * .005), (.0425, .169 + i * .005)]
    drehteil(profil + [(.0420, .196), (.0385, .203), (.0300, .206), (0, .2065)], (0, 0, 0), "chrom", teile=56)
    rohr([(.041, .194, 0), (.058, .193, 0), (.063, .182, 0), (.058, .170, 0), (.041, .168, 0)], .0032, "chrom", 12)
    # Dienstzettel, um den Bauch geklebt
    b, h = MASSE["becherzettel"]
    druck("becherzettel", lambda u, v: Vector((.0409 * math.sin((u - .5) * b / .0409), .118 - v * h, .0409 * math.cos((u - .5) * b / .0409))), 14, 4)
    # Zwei Macken im Lack
    for w, y in ((2.2, .05), (3.6, .11), (-1.4, .03)):
        with an((.0402 * math.sin(w), y, .0402 * math.cos(w)), (0, math.degrees(w), 0)):
            kiste((.007, .004, .0008), (0, 0, 0), "chrom", .0003, (0, 0, 25))


def werkzeugrolle():
    # Leder, aufgerollt: Spirale im Querschnitt
    def rolle(u, v):
        w = u * math.tau * 2.35 + .4
        r = .017 + .0235 * u + .0008 * math.sin(v * 21)
        return Vector(((v - .5) * (.215 - .012 * (1 - u)), .0415 + r * math.sin(w), r * math.cos(w)))
    flaeche(rolle, 110, 14, "leder_braun", .0028, .5, .22)
    # Riemen mit Schnallen
    for x in (-.058, .058):
        def riemen(u, v, x=x):
            w = u * math.tau
            r = .0440 + .0012 * math.sin(3 * w)
            return Vector((x + (v - .5) * .016 + .001 * math.sin(2 * w), .0425 + r * math.sin(w), r * math.cos(w)))
        flaeche(riemen, 48, 2, "leder_dunkel", .0026, .28, .016)
        with an((x, .0425 + .0325, .0325), (45, 0, 0)):
            for s in (-1, 1):
                kiste((.0026, .003, .020), (s * .0105, .003, 0), "messing", .001)
                kiste((.0236, .003, .0026), (0, .003, s * .0095), "messing", .001)
            kiste((.0018, .0018, .020), (0, .0045, 0), "messing", .0006)
        flaeche(lambda u, v, x=x: Vector((x + (u - .5) * .015, .052 - .040 * v, .0455 + .008 * v * v)), 3, 8, "leder_dunkel", .0024, .016, .04)
    # Schraubendreher mit Holzgriff
    with an((.106, .048, .004), (0, 0, -90)):
        drehteil([(.0045, -.03), (.0045, .004), (.0090, .008), (.0115, .022), (.0095, .040), (.0118, .056), (.0100, .066), (0, .069)], (0, 0, 0), "eiche", teile=24)
        ring(.0060, .0014, (0, .006, 0), "messing")
    # Maulschlüssel
    with an((.150, .037, -.014), (90, 0, 0)):
        kiste((.110, .0095, .0045), (-.055, 0, 0), "chrom", .0016)
        for s in (-1, 1):
            kiste((.022, .0085, .0052), (.008, s * .0092, 0), "chrom", .0024, (0, 0, s * 14))
        kiste((.012, .022, .0052), (-.005, 0, 0), "chrom", .002)
    # Feile auf der anderen Seite
    with an((-.106, .040, .006), (0, 0, 90)):
        kiste((.0090, .060, .0035), (0, .016, 0), "blech_dunkel", .0008)
        for i in range(18):
            kiste((.0094, .0006, .0039), (0, -.006 + i * .0028, 0), "chrom", .0001, (0, 0, 24))
    with an((-.104, .050, -.010), (0, 0, 90)):
        walze(.0040, .030, (0, 0, 0), "chrom", .001, teile=6)


def notenmappe():
    for y, dreh in ((.0015, 0), (.0215, 1.2)):
        kiste((.195, .003, .255), (0, y, 0), "leder_blau", .0012, (0, dreh, 0))
    kiste((.010, .024, .254), (-.094, .0115, 0), "leder_blau", .004)
    for i in range(7):
        kiste((.178 + zufall.uniform(-.003, .003), .0018, .242), (.006 + zufall.uniform(-.003, .005), .0045 + i * .0022, zufall.uniform(-.003, .003)), ["papier", "papier_gelb"][i % 3 == 1], .0003, (0, zufall.uniform(-1.6, 1.6), 0), 1)
    with an((0, .0232, 0), (0, 1.2, 0)):
        for x in (-1, 1):
            for z in (-1, 1):
                kiste((.022, .0012, .022), (x * .0865, .0002, z * .1165), "messing_matt", .0004)
        b, h = MASSE["notenschild"]
        druck("notenschild", lambda u, v: Vector(((u - .5) * b, .0006, -.055 + (v - .5) * h)), 1, 1)
        # Kaffeering: zwei unterbrochene Bögen
        for r, von, bis in ((.030, .3, 4.9), (.0275, 2.0, 5.6)):
            flaeche(lambda u, v, r=r, von=von, bis=bis: Vector((.040 + (r + .0011 * (v - .5) * (1 + math.sin(u * 17))) * math.cos(von + (bis - von) * u), .0004, .064 + (r + .0014 * (v - .5)) * math.sin(von + (bis - von) * u))), 40, 1, "kaffee")
        rohr([(.094, .001, -.012), (.108, .0, -.004), (.122, -.016, .004), (.140, -.020, -.006)], .0012, "stempelrot_stoff", 6)
        rohr([(.094, .001, .012), (.112, -.004, .022), (.120, -.019, .034), (.136, -.020, .040)], .0012, "stempelrot_stoff", 6)
        kiste((.196, .0010, .009), (0, .0008, .112), "stempelrot_stoff", .0002)


def lieferliste():
    kiste((.165, .005, .235), (0, .0025, 0), "nussbaum", .0018)
    with an((0, .0048, .010)):
        blatt("lieferliste", .0025, hoch=.0012, ecke=.018)
    with an((0, .005, -.104)):
        kiste((.074, .0016, .030), (0, .0008, 0), "chrom", .0005)
        flaeche(lambda u, v: Vector(((u - .5) * (.070 - .012 * v), .010 - .0085 * v + .005 * math.sin(math.pi * v), -.006 + .028 * v)), 6, 10, "chrom", .0014)
        walze(.0042, .072, (-.036, .0075, -.008), "chrom", .001, (0, 0, -90), 20)
        for s in (-1, 1):
            ring(.0060, .0013, (s * .022, .0080, -.008), "chrom", (0, 0, 90))
        ring(.0085, .0011, (0, .0070, -.022), "chrom", (0, 0, 0))
    for x, z, r in ((.052, .085, .012), (.035, .097, .006), (.066, .068, .005), (-.060, .104, .007)):
        drehteil([(0, 0), (r, 0), (r * .94, .0010), (r * .6, .0019), (0, .0022)], (x, .0052 + .001, z), "bakelit", teile=22)


def muetze():
    rippen = 34

    def kuppe(u, v):
        w = math.tau * u
        t = v * math.pi / 2
        r = .074 * math.cos(t) ** .82
        r *= 1 + .040 * math.cos(rippen * w) * (1 - v) ** .5 + .012 * math.sin(v * 95)
        schlaff = 1 + .06 * math.sin(2 * w + .6) * v
        return Vector((r * math.cos(w) * schlaff + .016 * v * v, .024 + .070 * math.sin(t) - .010 * math.cos(w - .4) * v, r * .94 * math.sin(w)))
    flaeche(kuppe, 272, 40, "wolle_rot", 0, .9, .24)

    def bund(u, v):
        w = math.tau * u
        t = math.pi * (v * 1.25 - .12)
        dick = .0060 + .0014 * math.cos(rippen * 1.5 * w)
        r = .0765 + dick * math.sin(t)
        return Vector((r * math.cos(w), .0165 - .0165 * math.cos(t) * (1 + .05 * math.sin(3 * w)), r * .94 * math.sin(w)))
    flaeche(bund, 306, 14, "wolle_dunkelrot", 0, .9, .08)
    # Bommel aus vielen Fäden
    mitte = Vector((.017, .108, 0))
    for i in range(190):
        z = 1 - 2 * (i + .5) / 190
        w = i * 2.39996
        q = math.sqrt(1 - z * z)
        richtung = Vector((q * math.cos(w), z, q * math.sin(w)))
        ende = mitte + richtung * (.0205 + zufall.uniform(-.002, .0025)) + Vector([zufall.uniform(-.0025, .0025) for _ in range(3)])
        rohr([mitte + richtung * .010, ende], .0022, "wolle_hell", 5, False, [.0026, .0017])
    kugel(.016, mitte, "wolle_hell")


def bild():
    blatt("bild", .006, falz=.004, ecke=.03)
    # Der Buntstift ist mit in der Tüte gelandet
    with an((.020, .0095, .068), (0, 14, 90)):
        walze(.0045, .062, (0, -.031, 0), "stempelrot", .0004, teile=6)
        drehteil([(.0043, 0), (.0016, .010)], (0, .031, 0), "eiche", teile=12)
        drehteil([(.0016, 0), (0, .004)], (0, .041, 0), "stempelrot", teile=10)


def taktstock():
    with an((0, .0125, .020), (0, 10, 0)):
        drehteil([(0, 0), (.0008, .0004), (.0012, .010), (.0024, .200), (.0028, .250)], (.150, 0, 0), "porzellan", (0, 0, 90), 14)
        drehteil([(0, 0), (.0050, .001), (.0090, .008), (.0120, .020), (.0105, .036), (.0062, .050), (.0032, .060), (0, .060)], (-.155, 0, 0), "kork", (0, 0, -90), 28)
        ring(.0040, .0012, (-.097, 0, 0), "messing", (0, 0, 90))
    rohr([(-.080, .012, .034), (-.070, .004, .010), (-.040, .003, -.004), (-.030, .003, -.020)], .0008, "schnur", 6)
    ring(.0042, .0008, (-.080, .0125, .034), "schnur", (0, 0, 90))
    with an((-.028, 0, -.052), (0, -9, 0)):
        blatt("stockzettel", .003, ecke=.012)


def signalkelle():
    # Abfahrtssignal: weiße Scheibe mit grünem Rand am Holzgriff, dazu die Pfeife an der Schnur
    with an((.055, .010, -.010), (0, 24, 0)):
        drehteil([(0, -.003), (.053, -.003), (.055, -.0015), (.055, .0015), (.053, .003), (0, .003)], (0, 0, 0), "blatt", teile=64)
        drehteil([(0, .003), (.040, .003), (.0405, .0036), (0, .0036)], (0, 0, 0), "porzellan", teile=64)
        for x in (-.030, .030):
            kugel(.0022, (x, .0038, 0), "messing_matt", (1, .5, 1))
        drehteil([(0, 0), (.0060, .001), (.0062, .012), (.0050, .020), (.0072, .050), (.0084, .090), (.0070, .124), (.0040, .130), (0, .130)], (-.048, 0, 0), "nussbaum", (0, 0, 90), 28)
        ring(.0064, .0011, (-.060, 0, 0), "messing", (0, 0, 90))
    with an((-.030, .0095, .062), (0, -28, 0)):
        walze(.0095, .013, (0, -.0065, 0), "messing", .001)
        kiste((.034, .0085, .0115), (.018, .0002, -.0038), "messing", .0012)
        kiste((.0045, .0040, .0100), (.0100, .0040, -.0038), "tinte", .0004)
        ring(.0034, .0008, (-.0125, 0, 0), "chrom", (90, 0, 0))
    rohr([(-.044, .0095, .069), (-.070, .003, .072), (-.098, .003, .040), (-.092, .003, .008), (-.074, .004, -.004), (-.066, .010, .030)], .0010, "schnur", 8)


def absagebrief():
    b, h = MASSE["absagebrief"]
    bauch = lambda u, v: .0022 + .0038 * math.sin(math.pi * u) ** .5 * math.sin(math.pi * v) ** .5
    druck("absagebrief", lambda u, v: Vector(((u - .5) * b, bauch(u, v), (v - .5) * h)), 18, 14)
    flaeche(lambda u, v: Vector(((.5 - u) * b, .0004, (v - .5) * h)), 1, 1, "papier")
    rand = [(0, 0), (1, 0), (1, 1), (0, 1), (0, 0)]
    flaeche(lambda u, v: Vector(((rand[round(u * 4)][0] - .5) * b, .0004 + .0018 * v, (rand[round(u * 4)][1] - .5) * h)), 4, 1, "papier")
    # Lasche steht oben offen
    flaeche(lambda u, v: Vector(((u - .5) * b * (1 - .80 * v), .0022 + .030 * v * (1 - .35 * v), -h / 2 - .040 * v)), 12, 8, "papier_gelb", .0005, b, .05)


def wimpelkette():
    weg = [(-.13, .003, -.070), (-.085, .004, -.082), (-.040, .003, -.058), (0, .004, -.066), (.045, .003, -.040), (.085, .004, -.050), (.120, .003, -.020), (.116, .004, .020), (.080, .003, .030)]
    rohr(weg, .0016, "schnur", 8)
    farben = ["stempelrot_stoff", "stoff_ocker", "stoff_blau", "stoff_gruen", "stempelrot_stoff", "stoff_ocker", "stoff_blau"]
    for i, farbe in enumerate(farben):
        a, c = Vector(weg[i]), Vector(weg[i + 1])
        a, c = a.lerp(c, .12), a.lerp(c, .88)
        quer = (c - a).normalized().cross(Vector((0, 1, 0)))
        spitze = (a + c) / 2 - quer * (.056 if i != 3 else .026) * (1 if i < 6 else -1)
        if spitze.z < a.z:
            spitze = (a + c) / 2 + quer * .056
        def wimpel(u, v, a=a, c=c, s=spitze, i=i):
            p = a.lerp(c, u).lerp(s, v)
            riss = .010 * math.sin(u * 23) * v if i == 3 else 0
            return Vector((p.x, .0024 + .0035 * math.sin(u * 5 + i) ** 2 * v + .0006 * i, p.z + riss))
        flaeche(wimpel, 10, 10, farbe, .0007, .05, .06)
    # Stück vom Stand: gesplittertes Brett mit Schraube
    with an((-.040, .009, .056), (0, 12, 0)):
        kiste((.150, .015, .044), (0, 0, 0), "eiche", .002)
        for i in range(9):
            kiste((.020 + zufall.uniform(0, .022), .003 + zufall.uniform(0, .004), .0045), (.080 + zufall.uniform(0, .008), zufall.uniform(-.004, .004), -.019 + i * .0047), "eiche", .0008, (0, zufall.uniform(-9, 9), zufall.uniform(-7, 7)))
        walze(.0062, .004, (-.045, .0075, .004), "chrom", .001, teile=6)
        walze(.0085, .0012, (-.045, .0070, .004), "chrom", .0003)


def dienstschild():
    with an((0, .0065, 0), (4, 0, 0)):
        kiste((.176, .005, .074), (0, 0, 0), "messing", .0022)
        b, h = MASSE["dienstschild"]
        druck("dienstschild", lambda u, v: Vector(((u - .5) * b, .0028, (v - .5) * h)), 1, 1, "druckbogen_lack")
        for s in (-1, 1):
            kiste((b + .004, .0014, .0016), (0, .0030, s * (h / 2 + .0006)), "messing", .0005)
            kiste((.0016, .0014, h + .002), (s * (b / 2 + .0006), .0030, 0), "messing", .0005)
            kugel(.0036, (s * .0815, .0026, 0), "messing_matt", (1, .5, 1))
    # Anstecknadel schaut darunter hervor
    rohr([(-.070, .003, -.042), (.040, .003, -.044), (.052, .004, -.041), (.040, .004, -.037)], .0012, "chrom", 8)


def kuchentafel():
    b, h = MASSE["kuchentafel"]
    with an((0, .0070, 0), (3, 0, 0)):
        kiste((b, .006, h), (0, 0, 0), "schiefer", .0005)
        druck("kuchentafel", lambda u, v: Vector(((u - .5) * b, .0034, (v - .5) * h)), 1, 1)
        for s in (-1, 1):
            kiste((b + .030, .011, .015), (0, .0006, s * (h / 2 + .0065)), "eiche", .002)
            kiste((.015, .0105, h + .004), (s * (b / 2 + .0065), .0006, 0), "eiche", .002)
    # Kreidestück, Aufhänger und eine Prise Mehl
    walze(.0048, .034, (.070, .0050, .078), "porzellan", .0008, (0, 25, 90), 10)
    rohr([(-.030, .008, -.057), (-.020, .005, -.078), (.004, .003, -.086), (.024, .005, -.077), (.030, .008, -.057)], .0012, "schnur", 8)


def liederheft():
    # Zwei Lagen Papier unter dem Umschlag, leicht verrutscht, mit Heftklammern am Rücken
    b, h = MASSE["liederheft"]
    for i, (dx, grad) in enumerate(((.004, -1.4), (.002, .8))):
        with an((dx, .0010 + i * .0016, .001), (0, grad, 0)):
            kiste((b, .0012, h), (0, 0, 0), "papier", .0003)
    with an((0, .0030, 0)):
        blatt("liederheft", .003, ecke=.013)
    for z in (-.042, .042):
        rohr([(-b / 2 + .003, .0062, z - .006), (-b / 2 + .002, .0068, z), (-b / 2 + .003, .0062, z + .006)], .0007, "chrom", 6)


def krone():
    # Gebastelte Krone aus gelbem Karton: Zacken, aufgeklebte Punkte, hinten getackert
    def band(u, v):
        w = math.tau * u
        r = .062 + .006 * v + .0022 * math.sin(3 * w + .6)
        zacke = abs((u * 7) % 1 - .5) * 2
        return Vector((r * math.cos(w), .002 + v * (.030 + .034 * zacke), r * .86 * math.sin(w)))
    flaeche(band, 140, 8, "papier_gelb", .0010, .4, .06)
    for i in range(7):
        w = math.tau * (i + .5) / 7
        kugel(.0075, (.0655 * math.cos(w), .017, .0655 * .86 * math.sin(w)), ("stempelrot", "stoff_gruen")[i % 2],
              (.45 + .5 * abs(math.sin(w)), 1, .45 + .5 * abs(math.cos(w))))
        w = math.tau * i / 7
        kugel(.0055, (.069 * math.cos(w), .065, .069 * .86 * math.sin(w)), "porzellan")


def fahrkarte():
    b, h = MASSE["fahrkarte"]
    kiste((b, .0022, h), (0, .0016, 0), "karton", .0004)
    druck("fahrkarte", lambda u, v: Vector(((u - .5) * b, .00285, (v - .5) * h)), 1, 1)


def regenschirm():
    # Zusammengerollter Stockschirm, liegt schräg, damit er in seinen Platz passt
    with an((0, .021, 0), (0, 38, 0)):
        def stoff(u, v):
            w = math.tau * u
            r = (.0050 + .0135 * math.sin(math.pi * min(1, v * .62 + .12)) ** .8) * (1 + .16 * abs(math.sin(4 * w + v * 5)))
            return Vector((-.125 + .185 * v, r * math.cos(w), r * math.sin(w)))
        flaeche(stoff, 96, 30, "stoff_gruen", 0, .5, .19)
        rohr([(-.150, 0, 0), (-.122, 0, 0)], .0024, "chrom", 12, False)
        rohr([(.055, 0, 0), (.100, 0, 0)], .0030, "chrom", 12, False)
        ring(.0165, .0022, (.022, 0, 0), "stoff_ocker", (0, 0, 90))
        rohr([(.092, 0, 0), (.128, 0, 0), (.150, 0, -.008), (.156, 0, -.026), (.144, 0, -.040), (.128, 0, -.038)], .0062, "nussbaum", 16)
        rohr([(.100, .006, 0), (.098, .004, .020), (.090, -.012, .034)], .0007, "schnur", 6)
        kiste((.040, .0010, .026), (.082, -.0165, .048), "karton", .0003, (0, -14, 0))


def ente():
    kugel(.040, (0, .030, 0), "zitronengelb", (1.18, .74, .92))
    kugel(.016, (-.044, .044, 0), "zitronengelb", (1.2, .9, .9))
    kugel(.0265, (.026, .070, 0), "zitronengelb")
    kiste((.022, .0042, .024), (.056, .0655, 0), "schnabel", .002, (0, 0, -6))
    kiste((.018, .0036, .020), (.053, .0610, 0), "schnabel", .0017, (0, 0, 8))
    for s in (-1, 1):
        kugel(.0040, (.0445, .0770, s * .0135), "porzellan")
        kugel(.0024, (.0475, .0775, s * .0142), "tinte")
        kugel(.021, (-.008, .036, s * .031), "zitronengelb", (1.25, .72, .42))


def brille():
    for s in (-1, 1):
        ring(.0245, .0021, (s * .031, .0265, 0), "bakelit", (90, 0, 0))
        drehteil([(0, -.0006), (.0230, -.0006), (.0230, .0006), (0, .0006)], (s * .031, .0265, 0), "glas", (90, 0, 0), 40)
        kiste((.008, .008, .006), (s * .058, .036, -.001), "bakelit", .0015)
        # Bügel nach hinten, einer über den anderen gelegt
        rohr([(s * .060, .036, -.003), (s * .058, .030, -.050), (s * .050, .016, -.088), (s * .044, .004, -.108)], .0020, "bakelit", 10)
    rohr([(-.0085, .031, .001), (0, .0345, .003), (.0085, .031, .001)], .0021, "bakelit", 10)
    with an((.0585, .0315, -.040), (12, 2, 0)):
        kiste((.0068, .0074, .018), (0, 0, 0), "papier_gelb", .0014)


def mundharmonika():
    with an((0, .0135, 0), (0, 0, 0)):
        kiste((.118, .0090, .027), (0, 0, 0), "stempelrot", .0012)
        for i in range(10):
            kiste((.0074, .0060, .0040), (-.0466 + i * .01035, 0, .0128), "tinte", .0006)
        for s in (-1, 1):
            # Gewölbtes Deckblech
            flaeche(lambda u, v, s=s: Vector(((u - .5) * .108, s * (.0046 + .0066 * math.sin(math.pi * min(1, .12 + v * .88))), (.5 - v) * .025)), 20, 12, "chrom", .0007, .1, .03)
            for x in (-.0560, .0560):
                kugel(.0018, (x, s * .0046, 0), "messing", (1, .5, 1))
        for i in range(5):
            kiste((.040 - .006 * (i % 2), .0004, .0011), (0, .01175 - .0011 * abs(i - 2), .0042 - i * .0026), "tinte", .0001)


def schluesselbund():
    ring(.0175, .0013, (0, .0045, -.030), "chrom")
    def schluessel(grad, lang, mat, hoch):
        with an((0, hoch, -.030), (0, grad, 0)):
            ring(.0100, .0021, (0, 0, .026), mat)
            walze(.0026, lang, (0, 0, .036), mat, .0004, (90, 0, 0), 14)
            ring(.0036, .0010, (0, 0, .040), mat, (90, 0, 0))
            for i in range(2 + int(lang > .05)):
                kiste((.0100 - .002 * (i % 2), .0024, .0040), (.0060, 0, .031 + lang - i * .0065), mat, .0004)
    schluessel(-34, .056, "messing_matt", .0040)
    schluessel(4, .044, "chrom", .0062)
    schluessel(38, .062, "blech_dunkel", .0040)
    # Anhänger in Form eines Kegels
    with an((-.020, .0085, -.046), (0, 150, 0)):
        drehteil([(0, 0), (.0062, .001), (.0088, .014), (.0070, .026), (.0036, .034), (.0052, .041), (.0040, .047), (0, .049)], (0, 0, .012), "porzellan", (90, 0, 0), 24)
        ring(.0042, .0009, (0, 0, .0475), "stempelrot", (90, 0, 0))
        rohr([(0, 0, .010), (.004, -.002, .002), (.012, -.003, -.008)], .0009, "schnur", 6)


def schachfigur():
    drehteil([(0, 0), (.0215, 0), (.0215, .0020)], (0, 0, 0), "stoff_gruen", teile=40)
    drehteil([(.0220, .0020), (.0235, .0050), (.0220, .0100), (.0175, .0130), (.0185, .0160), (.0150, .0200), (.0108, .0300), (.0084, .0480), (.0082, .0600), (.0100, .0680),
              (.0150, .0700), (.0150, .0730), (.0112, .0750), (.0122, .0780), (.0100, .0800), (.0110, .0880), (.0148, .0990), (.0150, .1010), (.0105, .1000), (.0060, .1050), (0, .1060)],
             (0, 0, 0), "elfenbein", teile=48)
    for i in range(9):
        w = math.tau * i / 9
        if i != 2:     # hier fehlt ein Stück der Krone
            kugel(.0034, (.0138 * math.cos(w), .1020, .0138 * math.sin(w)), "elfenbein", (1, 1.2, 1))
    kugel(.0045, (0, .1085, 0), "elfenbein")


def buch():
    with an((0, 0, 0), (0, 0, 0)):
        kiste((.112, .0180, .160), (.002, .0120, 0), "papier", .0008)
        for i in range(5):
            kiste((.1125, .0003, .1605), (.002, .0050 + i * .0033, 0), "papier_gelb", 0)
        for y in (.0016, .0224):
            kiste((.120, .0030, .170), (0, y, 0), "leder_rot", .0010)
        kiste((.0040, .0235, .170), (-.0590, .0120, 0), "leder_rot", .0014)
        kiste((.060, .0006, .034), (.004, .0241, -.036), "papier_gelb", .0002)
        for i, lang in enumerate((.044, .032)):
            kiste((lang, .0003, .0030), (.004, .0245, -.041 + i * .010), "tinte", .0001)
        ring(.0130, .0006, (.006, .0240, .036), "messing_matt")
        kiste((.018, .0006, .024), (-.046, .0241, .066), "porzellan", .0002)
        # Lesezeichen aus einem Fahrschein
        kiste((.018, .0005, .050), (.030, .0180, .092), "papier_blau", .0001, (4, 6, 0))


def strauss():
    # Astern in Papier, liegend, die Blüten nach rechts
    with an((0, .021, 0), (0, 14, 0)):
        # Papiertüte, vorn offen und gewellt
        def tuete(u, v):
            w = math.tau * u
            r = .010 + .034 * v ** 1.3 + .004 * v * math.sin(7 * w)
            return Vector((-.085 + .082 * v + .008 * v * math.sin(5 * w + 1), max(-.0195, r * math.sin(w) * .50), r * math.cos(w)))
        flaeche(tuete, 70, 12, "papier_gelb", .0007, .2, .13)
        for i in range(11):
            z = -.012 + .0024 * i
            hoch = .006 * math.sin(i * 2.1)
            rohr([(-.150 + .006 * (i % 3), hoch * .6 - .006, z * .7), (-.085, hoch * .4, z * .5), (.030, hoch * 2, z * 2.2)], .0014, "blatt", 6)
        ring(.0115, .0020, (-.083, 0, 0), "schnur", (0, 0, 90))
        ring(.0118, .0018, (-.079, 0, 0), "schnur", (0, 0, 90))
        farben = ["wolle_rot", "pluesch", "email_blau", "porzellan", "wolle_dunkelrot"]
        plaetze = [(.050, .026, .001), (.034, .022, -.031), (.036, .021, .033), (.012, .024, -.012), (.016, .024, .018), (.078, .010, -.020), (.082, .010, .019), (.060, .006, -.048), (.064, .006, .047), (.030, .006, -.060), (.034, .006, .062)]
        for n, (x, y, z) in enumerate(plaetze):
            richtung = Vector((.55 + x * 4, 1.3, z * 12)).normalized()
            seite = richtung.cross(Vector((0, 0, 1))).normalized()
            hoch = richtung.cross(seite)
            mitte = Vector((x, y, z))
            rohr([mitte - richtung * .020, mitte], .0016, "blatt", 6)
            for kranz, (zahl, lang) in enumerate(((17, .0195), (13, .0130))):
                for k in range(zahl):
                    w = math.tau * (k + kranz * .5) / zahl
                    aus = seite * math.cos(w) + hoch * math.sin(w)
                    rohr([mitte + aus * .003, mitte + aus * lang * .6 + richtung * (.002 + kranz * .003), mitte + aus * lang + richtung * (.001 + kranz * .005)],
                         .0019, farben[n % 5], 5, True, [.0012, .0023, .0010])
            kugel(.0050, mitte + richtung * .003, "zitronengelb", (1, .8, 1))
    # Kärtchen am Band
    rohr([(-.080, .020, .020), (-.066, .008, .046), (-.050, .003, .058)], .0008, "schnur", 6)
    kiste((.062, .0010, .040), (-.022, .0022, .068), "porzellan", .0002, (0, -12, 0))
    for i, lang in enumerate((.034, .040, .018)):
        kiste((lang, .0003, .0012), (-.022, .0029, .059 + i * .008), "tinte", 0, (0, -12, 0))


def holzpferd():
    # Lottes Pferd auf Rollen. Ein Rad ist ab und liegt davor.
    with an((-.012, .0440, .052), (0, 8, 0)):
        # Es liegt auf der Seite, so ist es von oben zu erkennen
        with an((0, 0, 0), (-90, 0, 0)):
            kiste((.150, .0090, .058), (0, 0, 0), "stempelrot", .0025)
            for x in (-.050, .050):
                walze(.0022, .080, (x, -.0030, -.040), "messing_matt", .0003, (90, 0, 0), 10)
            # Beine, Rumpf, Hals und Kopf aus dem Vollen, mit gerundeten Kanten
            for x, schraeg in ((-.040, 6), (.036, -6)):
                for z in (-.013, .013):
                    kiste((.013, .050, .011), (x, .028, z), "eiche", .0035, (0, 0, schraeg))
            kugel(.030, (-.002, .062, 0), "eiche", (1.65, .82, .82))
            kiste((.026, .056, .020), (.045, .092, 0), "eiche", .0080, (0, 0, -24), 4)
            kiste((.044, .024, .019), (.067, .114, 0), "eiche", .0085, (0, 0, -22), 4)
            for z in (-1, 1):
                drehteil([(0, 0), (.0042, .001), (.0036, .008), (0, .014)], (.050, .124, z * .006), "eiche", (0, 0, 8), 10)
                kugel(.0026, (.066, .118, z * .0095), "tinte")
            # Mähne und Schweif aus Wolle
            for i in range(9):
                t = i / 8
                a = Vector((.050 - .024 * t, .128 - .050 * t, 0))
                rohr([a, a + Vector((-.010, .001, (-1) ** i * .006)), a + Vector((-.014, -.014, (-1) ** i * .012))], .0034, "wolle_dunkelrot", 7, True, [.0030, .0038, .0016])
            for i in range(5):
                rohr([(-.048, .072, 0), (-.066, .070, (i - 2) * .003), (-.072, .044, (i - 2) * .006)], .0028, "wolle_dunkelrot", 7, True, [.0028, .0034, .0012])
            # Sattel
            flaeche(lambda u, v: Vector((-.016 + .032 * u, .0625 + .0262 * math.cos((v - .5) * 2.5), .0265 * math.sin((v - .5) * 2.5))), 6, 14, "stoff_blau", .0016)
            for x, z in ((-.050, -.036), (-.050, .036), (.050, -.036)):
                walze(.0160, .0080, (x, -.0030, z - .004), "zitronengelb", .0015, (90, 0, 0), 28)
                walze(.0046, .0100, (x, -.0030, z - .005), "messing", .0008, (90, 0, 0), 14)
    with an((.098, .0045, .044), (0, 30, 0)):
        walze(.0160, .0080, (0, -.004, 0), "zitronengelb", .0015, teile=28)
        ring(.0040, .0010, (0, .0044, 0), "tinte")
    # Anhänger
    rohr([(-.060, .040, -.020), (-.092, .020, -.030), (-.098, .003, -.044)], .0008, "schnur", 6)
    with an((-.088, 0, -.058), (0, -16, 0)):
        kiste((.054, .0012, .030), (0, .0020, 0), "karton", .0002)
        for i, lang in enumerate((.036, .028)):
            kiste((lang, .0003, .0014), (.002, .0028, -.005 + i * .009), "tinte", 0)


def holz(a, b, kopf=True, mat="zuendholz"):
    # Ein Streichholz von a nach b, mit rotem Kopf
    a, b = Vector(a), Vector(b)
    rohr([a, b], .0011, mat, 4, False)
    if kopf:
        rohr([b - (b - a).normalized() * .0036, b + (b - a).normalized() * .0006], .0019, "stempelrot", 6, False)


def modell():
    # Lenas Fußgängerbrücke aus Streichhölzern auf einem Sockel
    kiste((.196, .010, .088), (0, .005, 0), "nussbaum", .002)
    kiste((.110, .0006, .070), (0, .0102, 0), "papier_blau", 0)
    for s in (-1, 1):
        kiste((.036, .014, .062), (s * .076, .0165, 0), "karton", .002)
    def bogen(x):
        return .0235 + .020 * math.cos(math.pi * x / .168)
    n = 14
    xs = [-.084 + .168 * i / n for i in range(n + 1)]
    for i in range(3 * n):     # Laufsteg quer
        x = -.083 + .166 * i / (3 * n - 1)
        rohr([(x, bogen(x), -.0205), (x, bogen(x), .0205)], .0012, "zuendholz", 4, False)
    for z in (-.0205, .0205):
        for i, (a, b) in enumerate(zip(xs, xs[1:])):
            holz((a, bogen(a), z), (b, bogen(b), z), False)
            holz((a, bogen(a) + .024, z), (b, bogen(b) + .024, z), i % 2 == 0)
            holz((a, bogen(a), z), (b, bogen(b) + .024, z), i % 3 == 0) if i % 2 else holz((b, bogen(b), z), (a, bogen(a) + .024, z), i % 3 == 0)
        for i, x in enumerate(xs):
            holz((x, bogen(x) - .001, z), (x, bogen(x) + .026, z))
    # Zwei Hölzer haben sich gelöst, dazu der Zettel für die Klasse
    holz((-.030, .0125, .036), (.004, .0125, .040))
    holz((.040, .0125, .034), (.062, .0125, .041))
    rohr([(.084, .040, .020), (.092, .024, .034), (.078, .012, .044)], .0006, "schnur", 6)
    with an((.066, .0115, .054), (24, -8, 0)):
        kiste((.050, .0010, .030), (0, 0, 0), "papier_gelb", .0002)
        for i, lang in enumerate((.036, .024)):
            kiste((lang, .0003, .0016), (-.003, .0007, -.005 + i * .009), "tinte", 0)


def skatblatt():
    # Offene Schachtel, daneben aufgefächerte Karten, obenauf der Kreuz-Bube
    with an((-.052, 0, -.004), (0, 12, 0)):
        kiste((.066, .020, .100), (0, .0105, 0), "leder_blau", .0012)
        kiste((.054, .0006, .086), (0, .0207, 0), "papier_gelb", .0002)
        ring(.0150, .0008, (0, .0212, -.012), "stempelrot")
        for i, lang in enumerate((.036, .026)):
            kiste((lang, .0003, .0016), (0, .0212, .018 + i * .009), "tinte", 0)
    for i in range(7):
        with an((.034 + i * .0035, .0012 + i * .0010, .034), (0, 34 - i * 13, 0)):
            kiste((.056, .0007, .088), (0, 0, -.034), "porzellan", .0003)
            if i < 6:
                for z, mat in ((-.070, ("stempelrot", "tinte")[i % 2]),):
                    kugel(.0032, (-.021, .0004, z), mat, (1, .12, 1.2))
            else:
                # Kreuz-Bube: ein Kreuz in der Ecke, in der Mitte eine Figur
                for dx, dz in ((0, -.0030), (-.0028, .0010), (.0028, .0010)):
                    kugel(.0026, (-.020 + dx, .0005, -.069 + dz), "tinte", (1, .12, 1))
                    kugel(.0060, (dx * 2.3, .0005, -.034 + dz * 2.3), "tinte", (1, .10, 1))
                kiste((.0030, .0006, .014), (0, .0005, -.025), "tinte", 0)
                for dx in (-.0215, .0215):
                    kiste((.0009, .0003, .056), (dx * .72, .0005, -.034), "email_blau", 0)
                for dz in (-.028, .028):
                    kiste((.0320, .0003, .0009), (0, .0005, -.034 + dz), "email_blau", 0)
    # Spielzettel mit leerer Spalte
    with an((-.014, .0010, .058), (0, -9, 0)):
        kiste((.060, .0008, .040), (0, 0, 0), "papier", .0002)
        for x in (-.010, .010):
            kiste((.0008, .0003, .034), (x, .0006, 0), "tinte", 0)
        kiste((.052, .0003, .0008), (0, .0006, -.010), "tinte", 0)


def kreisel():
    # Brummkreisel aus Blech, zur Seite gekippt
    with an((0, .0415, 0), (0, 25, 57)):
        with an((0, -.030, 0)):
            drehteil([(0, -.012), (.003, -.010), (.004, 0), (.012, .004)], (0, 0, 0), "chrom", teile=24)
            drehteil([(.010, .002), (.030, .012), (.045, .026)], (0, 0, 0), "email_blau", teile=48)
            drehteil([(.045, .026), (.049, .032), (.049, .037), (.045, .043)], (0, 0, 0), "zitronengelb", teile=48)
            drehteil([(.045, .043), (.030, .055), (.012, .062)], (0, 0, 0), "stempelrot", teile=48)
            ring(.0385, .0011, (0, .0490, 0), "porzellan")
            ring(.0370, .0011, (0, .0190, 0), "porzellan")
            walze(.0042, .034, (0, .061, 0), "chrom", .0006, teile=16)
            drehteil([(0, .094), (.010, .096), (.013, .102), (.010, .108), (0, .110)], (0, 0, 0), "nussbaum", teile=24)


def kompass():
    # Taschenkompass aus Messing mit aufgeklapptem Deckel
    drehteil([(.030, 0), (.036, .002), (.038, .006), (.038, .013), (.035, .016), (.0325, .016), (.0325, .012)], (0, 0, 0), "messing", teile=56)
    walze(.0325, .0030, (0, .0092, 0), "zifferblatt", .0002, teile=48)
    for i in range(24):
        w = math.tau * i / 24
        lang = .0060 if i % 6 == 0 else .0030
        kiste((.0009, .0003, lang), ((.0305 - lang / 2) * math.sin(w), .0124, (.0305 - lang / 2) * math.cos(w)), "tinte", 0, (0, math.degrees(w), 0))
    with an((0, .0142, 0), (0, 37, 0)):
        for s, mat in ((-1, "stempelrot"), (1, "tinte")):
            kiste((.0050, .0008, .0230), (0, 0, s * .0115), mat, .0003)
        walze(.0030, .0022, (0, -.0010, 0), "messing_matt", .0004, teile=16)
    walze(.0040, .0080, (0, .0060, -.0390), "messing_matt", .0006, (90, 0, 0), 14)
    ring(.0090, .0012, (0, .0100, -.0540), "messing")
    with an((.0385, .0120, 0), (0, 0, -52)):
        drehteil([(0, 0), (.036, 0), (.038, .003), (.036, .005), (0, .006)], (.0380, 0, 0), "messing", teile=56)


def jojo():
    # Ein rotes Jo-Jo, die Schnur verknotet
    with an((0, .0350, 0), (0, 20, 62)):
        for s in (-1, 1):
            with an((0, 0, 0), (0, 0, 0 if s > 0 else 180)):
                drehteil([(.008, .0030), (.024, .0040), (.030, .0080), (.031, .0130), (.026, .0175), (.012, .0195), (0, .0195)], (0, 0, 0), "stempelrot", teile=48)
                drehteil([(0, .0196), (.014, .0196), (.014, .0203), (0, .0205)], (0, 0, 0), "zitronengelb", teile=32)
        walze(.009, .0080, (0, -.0040, 0), "eiche", .0005, teile=24)
        for i in range(3):
            ring(.0110 + i * .0012, .0010, (0, -.0012 + i * .0012, 0), "schnur")
    rohr([(.006, .012, .024), (.030, .004, .046), (.062, .0018, .040), (.074, .0018, .014), (.056, .0018, .004), (.050, .0030, .024), (.070, .0040, .034),
          (.084, .0018, .052), (.066, .0018, .066), (.044, .0018, .064)], .0011, "schnur", 7)
    ring(.0090, .0011, (.0345, .0018, .0640), "schnur")


def wuerfel():
    # Lederbecher, umgekippt, davor drei Würfel
    with an((-.034, .0330, -.014), (0, 24, 96)):
        drehteil([(0, -.040), (.028, -.040), (.031, -.037), (.034, .034), (.036, .038), (.0335, .040), (.0310, .036), (.0285, -.032), (0, -.034)], (0, 0, 0), "leder_braun", teile=48)
        for y in (-.026, .026):
            ring(.0330 + (y + .026) * .012, .0011, (0, y, 0), "leder_dunkel")
    augen = {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (1, 1), (-1, 1), (1, -1)], 5: [(-1, -1), (1, 1), (-1, 1), (1, -1), (0, 0)],
             6: [(-1, -1), (-1, 0), (-1, 1), (1, -1), (1, 0), (1, 1)]}
    for ort, grad, zahl, vorn in (((.034, .0100, .012), 18, 6, 2), ((.062, .0100, -.016), -31, 6, 3), ((.054, .0100, .046), 52, 6, 5)):
        with an(ort, (0, grad, 0)):
            kiste((.020, .020, .020), (0, 0, 0), "elfenbein", .0028, stufen=3)
            for x, z in augen[zahl]:
                kugel(.0019, (x * .0055, .0100, z * .0055), "tinte", (1, .25, 1))
            for x, y in augen[vorn]:
                kugel(.0019, (x * .0055, y * .0055, .0100), "tinte", (1, 1, .25))
            for y, z in augen[7 - vorn if vorn != 5 else 4]:
                kugel(.0019, (.0100, y * .0055, z * .0055), "tinte", (.25, 1, 1))


def teedose():
    # Blechdose mit Klappdeckel, Etikett und einem Schlitz im Deckel
    with an((0, 0, 0), (0, 22, 0)):
        kiste((.078, .086, .078), (0, .0435, 0), "email_blau", .0060, stufen=4)
        kiste((.081, .014, .081), (0, .0930, 0), "email_blau", .0055, stufen=4)
        kiste((.0815, .0016, .0815), (0, .0858, 0), "messing_matt", .0006)
        kiste((.022, .0006, .0030), (0, .1002, 0), "tinte", 0)
        kiste((.054, .046, .0008), (0, .0450, .0392), "papier_gelb", .0003)
        kiste((.0008, .046, .054), (.0392, .0450, 0), "papier_gelb", .0003)
        for y, lang in ((.056, .038), (.046, .026), (.036, .032)):
            kiste((lang, .0026, .0004), (0, y, .0397), "tinte", 0)
        drehteil([(0, 0), (.0110, .0002), (.0110, .0006), (0, .0008)], (.0395, .0480, 0), "stempelrot", (0, 0, -90), 28)
        for ecke in (-1, 1):
            walze(.0013, .076, (ecke * .0360, .0060, .0372), "messing_matt", .0003, teile=8)


ARTEN = {
    "fahrschein": lambda: blatt("fahrschein", .005, falz=.007), "terminkarte": lambda: blatt("terminkarte", .002, ecke=.010, dicke=.0012),
    "bestellzettel": lambda: blatt("bestellzettel", .007, falz=.009, ecke=.02), "abholschein": lambda: blatt("abholschein", .004, ecke=.022),
    "besucherzettel": lambda: blatt("besucherzettel", .004, falz=.006), "fundzettel": lambda: blatt("fundzettel", .003, ecke=.02),
    "uhr": uhr, "halsband": halsband, "thermosbecher": thermosbecher, "werkzeugrolle": werkzeugrolle, "notenmappe": notenmappe, "lieferliste": lieferliste,
    "muetze": muetze, "bild": bild, "taktstock": taktstock, "absagebrief": absagebrief, "wimpelkette": wimpelkette, "dienstschild": dienstschild, "fahrkarte": fahrkarte,
    "kuchentafel": kuchentafel, "liederheft": liederheft, "signalkelle": signalkelle,
    "regenschirm": regenschirm, "ente": ente, "brille": brille, "mundharmonika": mundharmonika, "schluesselbund": schluesselbund, "schachfigur": schachfigur, "buch": buch,
    "strauss": strauss, "holzpferd": holzpferd, "krone": krone,
    # Neue Arten hinten anfügen: Die Lage der Struktur ist ausgelost, sonst sehen alle danach anders aus.
    "modell": modell, "skatblatt": skatblatt, "kreisel": kreisel, "kompass": kompass, "jojo": jojo, "wuerfel": wuerfel, "teedose": teedose,
}

leeren()
for art, bauen in ARTEN.items():
    gruppe[0] = art
    bauen()
ausgeben(ZIEL)
