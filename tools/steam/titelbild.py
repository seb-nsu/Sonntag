"""Baut die Kulisse für das Titelbild (Wecker auf 16:00 Uhr, gebrochene Brücke, Stadt) in Blender: tools/steam/titelbild.glb.

Aufruf:  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P tools/steam/titelbild.py
Mütze und Tisch kommen aus dem Spiel dazu, siehe game/src/StoreArt.cs. Die Datei gehört nicht ins fertige Spiel.
"""
import math
import random
import sys
from pathlib import Path

import bmesh
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "buero"))
from formen import an, ausgeben, drehteil, fertig, gruppe, kiste, kugel, leeren, ring, rohr, walze

ZIEL = Path(__file__).with_name("titelbild.glb")
wuerfel = random.Random(16)


def wecker():
    """Steht mit den Füßen auf y = 0, das Zifferblatt zeigt nach vorn."""
    with an((0, .168, 0), (90, 0, 0)):
        drehteil([(0, -.045), (.120, -.045), (.140, -.030), (.146, -.010), (.146, .022), (.150, .030), (.146, .038), (.136, .038), (.132, .030), (0, .030)], (0, 0, 0), "email_blau", teile=80)
        drehteil([(.133, .028), (.146, .036), (.141, .043), (.131, .040), (.128, .030)], (0, 0, 0), "messing", teile=80, deckel=False)
        drehteil([(0, .030), (.130, .030), (.130, .0315), (0, .032)], (0, 0, 0), "zifferblatt", teile=80)
        for i in range(60):
            lang, dick = (.024, .0085) if i % 15 == 0 else (.018, .0055) if i % 5 == 0 else (.006, .0018)
            w = math.tau * i / 60
            r = .123 - lang / 2
            kiste((dick, .001, lang), (r * math.sin(w), .0325, -r * math.cos(w)), "tinte", 0, (0, -math.degrees(w), 0), 1)
        # 16:00 Uhr
        for grad, lang, dick, hoch in ((120, .072, .0125, .0345), (0, .104, .0085, .0365)):
            w = math.radians(grad)
            m = lang / 2 - .012
            kiste((dick, .0014, lang + .024), (m * math.sin(w), hoch, -m * math.cos(w)), "tinte", .0005, (0, -grad, 0), 1)
        drehteil([(0, .032), (.010, .032), (.0085, .040), (0, .041)], (0, 0, 0), "messing", teile=24)
        # Sprung im Glas
        sprung = [(.128, -.012), (.094, -.030), (.080, -.012), (.052, -.034), (.038, -.022), (.018, -.040)]
        for a, b in zip(sprung, sprung[1:]):
            d = Vector((b[0] - a[0], b[1] - a[1]))
            kiste((d.length, .0008, .0018), ((a[0] + b[0]) / 2, .0395, (a[1] + b[1]) / 2), "tinte", 0, (0, -math.degrees(math.atan2(d.y, d.x)), 0), 1)
        for a, b in (((.094, -.030), (.090, -.062)), ((.052, -.034), (.060, -.060))):
            d = Vector((b[0] - a[0], b[1] - a[1]))
            kiste((d.length, .0008, .0014), ((a[0] + b[0]) / 2, .0395, (a[1] + b[1]) / 2), "tinte", 0, (0, -math.degrees(math.atan2(d.y, d.x)), 0), 1)
    for s in (-1, 1):
        with an((s * .094, .040, 0), (0, 0, s * 26)):
            drehteil([(.010, -.052), (.013, -.046), (.0085, -.020), (.0085, .02)], (0, 0, 0), "messing", teile=20)
        with an((s * .080, .312, 0), (0, 0, s * -28)):
            drehteil([(.058, 0), (.060, .004), (.054, .024), (.034, .042), (.010, .049), (0, .050)], (0, 0, 0), "messing", teile=48)
            drehteil([(.005, -.03), (.005, .052), (.009, .054), (.007, .062), (0, .064)], (0, 0, 0), "messing", teile=16)
    rohr([(0, .30, 0), (0, .345, 0)], .0035, "chrom", glatt=False)
    kiste((.030, .016, .016), (0, .350, 0), "chrom", .004)
    rohr([(-.080, .372, 0), (-.050, .410, 0), (0, .424, 0), (.050, .410, 0), (.080, .372, 0)], .005, "messing")


def flach(punkte, z, mat):
    bm = bmesh.new()
    bm.faces.new([bm.verts.new((x, y, z)) for x, y in punkte])
    fertig(bm, mat)


def strich(a, b, dick, z, mat):
    a, b = Vector(a), Vector(b)
    q = Vector((-(b - a).y, (b - a).x)).normalized() * dick / 2
    flach([tuple(a + q), tuple(b + q), tuple(b - q), tuple(a - q)], z, mat)


def kulisse():
    flach([(-9, -2), (9, -2), (9, 5), (-9, 5)], -4.0, "t_himmel")
    flach([(.62 * math.cos(t), .52 + .62 * math.sin(t)) for t in (math.tau * i / 90 for i in range(90))], -3.9, "t_sonne")
    for band, (hoehe, z, mat) in enumerate((( .26, -3.6, "t_stadt_fern"), (.13, -3.4, "t_stadt_nah"))):
        x = -8.0
        while x < 8:
            b = wuerfel.uniform(.16, .34)
            h = hoehe + wuerfel.uniform(-.07, .09)
            flach([(x, -1), (x + b, -1), (x + b, h), (x + b / 2, h + b * wuerfel.uniform(.28, .5)), (x, h)], z, mat)
            if wuerfel.random() < .4:
                s = x + b * .72
                flach([(s, h), (s + .03, h), (s + .03, h + .13), (s, h + .13)], z, mat)
            x += b * wuerfel.uniform(.92, 1.02)
    for x, b, h in ((-1.72, .20, .92), (2.35, .16, .74)):
        flach([(x, 0), (x + b, 0), (x + b, h), (x + b / 2, h + .42), (x, h)], -3.5, "t_stadt_fern")

    # Fußgängerbrücke mit Bogen, in der Mitte gebrochen
    z, mat = -2.6, "t_bruecke"

    def deck(x):
        return .37 - .050 * min(x * x, 2.05 ** 2)

    def stueck(von, bis, wohin=lambda x, y: (x, y)):
        n = max(2, round((bis - von) / .115))
        xs = [von + (bis - von) * i / n for i in range(n + 1)]
        for a, b in zip(xs, xs[1:]):
            strich(wohin(a, deck(a)), wohin(b, deck(b)), .034, z, mat)
            strich(wohin(a, deck(a) + .150), wohin(b, deck(b) + .150), .016, z, mat)
            strich(wohin(a, deck(a) + .080), wohin(b, deck(b) + .080), .008, z, mat)
            strich(wohin(a, deck(a) - .01), wohin(b, deck(b) + .15), .007, z, mat)
        for a in xs:
            strich(wohin(a, deck(a)), wohin(a, deck(a) + .155), .013, z, mat)

    def bogen(x):
        return .33 - .200 * x * x

    def drehung(mx, my, grad, dx, dy):
        w = math.radians(grad)
        return lambda x, y: (mx + dx + (x - mx) * math.cos(w) - (y - my) * math.sin(w), my + dy + (x - mx) * math.sin(w) + (y - my) * math.cos(w))

    for s in (-1, 1):
        stueck(*sorted((s * 5.0, s * .40)))
        for i in range(18):
            a, b = .46 + i * .085, .46 + (i + 1) * .085
            strich((s * a, bogen(a)), (s * b, bogen(b)), .030, z, mat)
            if i % 2 == 0:
                strich((s * a, bogen(a)), (s * a, deck(a)), .012, z, mat)
        for x in (2.07, 3.1, 4.1):
            flach([(s * (x - .09), -1), (s * (x + .09), -1), (s * (x + .05), deck(x)), (s * (x - .05), deck(x))], z, mat)
    stueck(-.40, -.17, drehung(-.40, deck(.40), -34, 0, 0))
    stueck(.13, .40, drehung(.40, deck(.40), 52, 0, 0))
    for x, y, g, l in ((-.02, .17, 35, .13), (.07, .04, -60, .10), (-.11, .03, 80, .08), (.02, .31, -15, .07)):
        w = math.radians(g)
        strich((x, y), (x + l * math.cos(w), y + l * math.sin(w)), .022, z, mat)

    # Wimpelkette vom Fest, gerissen
    for s, ende in ((-1, -.33), (1, .30)):
        for i in range(12):
            a = s * 2.2 + (ende - s * 2.2) * i / 12
            b = s * 2.2 + (ende - s * 2.2) * (i + 1) / 12
            ya, yb = (deck(q) + .165 + .035 * math.cos((q - ende) * 9) for q in (a, b))
            strich((a, ya), (b, yb), .006, z + .01, mat)
            m = (a + b) / 2
            flach([(m - .034, (ya + yb) / 2), (m + .034, (ya + yb) / 2), (m, (ya + yb) / 2 - .080)], z + .02, ("t_wimpel_a", "t_wimpel_b")[i % 2])
    flach([(-9, -2), (9, -2), (9, -.02), (-9, -.02)], -2.9, "t_fluss")
    for i in range(46):
        x, y, b = wuerfel.uniform(-3.2, 3.2), wuerfel.uniform(-.34, -.05), wuerfel.uniform(.08, .34)
        flach([(x, y), (x + b, y), (x + b * .9, y + .008), (x + b * .1, y + .008)], -2.88, "t_glanz")


leeren()
gruppe[0] = "wecker"
wecker()
gruppe[0] = "kulisse"
kulisse()
ausgeben(ZIEL)
