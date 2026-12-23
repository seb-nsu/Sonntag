"""Baut das Fundbüro (Wand, Schreibtisch, Geräte) in Blender und schreibt game/models/buero.glb.

Aufruf:  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P tools/buero/buero_bauen.py
Maße in Metern und in Godot-Richtungen: x rechts, y oben, z zum Betrachter. Die Tischplatte liegt auf y = 0.
Die Datei enthält nur Formen und Materialnamen. Farbe und Struktur setzt game/src/Surfaces.cs nach diesen Namen.
"""
import math
import random
from contextlib import contextmanager
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

ZIEL = Path(__file__).resolve().parents[2] / "game" / "models" / "buero.glb"
WAND = -1.45
zufall = random.Random(4)
rahmen = [Matrix.Identity(4)]
gruppen: dict[str, list] = {}
gruppe = "Raum"


@contextmanager
def an(ort=(0, 0, 0), dreh=(0, 0, 0), mass=1.0):
    """Alles darin wird verschoben und gedreht (Grad)."""
    m = Matrix.Translation(ort) @ Euler([math.radians(d) for d in dreh], "YXZ").to_matrix().to_4x4() @ Matrix.Scale(mass, 4)
    rahmen.append(rahmen[-1] @ m)
    yield
    rahmen.pop()


def stoffnummer(name):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return mat


def fertig(bm, mat, kante=32.0, uv=None):
    """Weiche und harte Kanten, Abwicklung in Metern, dann in die Gruppe."""
    if uv is None:
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        # Bei flachen Scheiben rät Blender die Außenseite manchmal falsch, das Volumen verrät es.
        if bm.calc_volume(signed=True) < 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
    lage = bm.loops.layers.uv.verify()
    groesse = [max(v.co[i] for v in bm.verts) - min(v.co[i] for v in bm.verts) for i in range(3)]
    lang = max(range(3), key=lambda i: groesse[i])
    versatz = (zufall.random() * 5, zufall.random() * 5)
    for f in bm.faces:
        f.smooth = True
        if uv is None:
            achse = max(range(3), key=lambda i: abs(f.normal[i]))
            rest = [i for i in range(3) if i != achse]
            if lang in rest and rest[0] != lang:
                rest.reverse()
            for l in f.loops:
                l[lage].uv = (l.vert.co[rest[0]] + versatz[0], l.vert.co[rest[1]] + versatz[1])
    for e in bm.edges:
        e.smooth = len(e.link_faces) == 2 and e.calc_face_angle(0) < math.radians(kante)
    bm.transform(rahmen[-1])
    bm.transform(Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))))
    me = bpy.data.meshes.new(mat)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(stoffnummer(mat))
    ob = bpy.data.objects.new(mat, me)
    bpy.context.scene.collection.objects.link(ob)
    gruppen.setdefault(gruppe, []).append(ob)


def kiste(mass, ort, mat, fase=0.004, dreh=(0, 0, 0), stufen=2):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=mass, verts=bm.verts)
    fase = min(fase, min(mass) * 0.45)
    if fase > 0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=fase, segments=stufen, profile=0.5, affect="EDGES")
    with an(ort, dreh):
        fertig(bm, mat)


def drehteil(profil, ort, mat, dreh=(0, 0, 0), teile=40, kante=32.0, deckel=True):
    """profil: Liste (Radius, Höhe) von unten nach oben, um y gedreht."""
    bm = bmesh.new()
    ringe = []
    for r, y in profil:
        if r < 1e-5:
            ringe.append([bm.verts.new((0, y, 0))])
        else:
            ringe.append([bm.verts.new((r * math.cos(t), y, r * math.sin(t))) for t in (math.tau * i / teile for i in range(teile))])
    for a, b in zip(ringe, ringe[1:]):
        for i in range(teile):
            j = (i + 1) % teile
            ecken = [a[i % len(a)], a[j % len(a)], b[j % len(b)], b[i % len(b)]]
            ecken = list(dict.fromkeys(ecken))
            if len(ecken) > 2:
                bm.faces.new(ecken)
    for r in (ringe[0], ringe[-1]):
        if deckel and len(r) > 1:
            bm.faces.new(r)
    with an(ort, dreh):
        fertig(bm, mat, kante)


def walze(r, h, ort, mat, fase=0.002, dreh=(0, 0, 0), teile=32):
    drehteil([(r - fase, 0), (r, fase), (r, h - fase), (r - fase, h)], ort, mat, dreh, teile, 50)


def rohr(punkte, r, mat, teile=12, glatt=True, radien=None):
    """Schlauch durch die Punkte (Catmull-Rom)."""
    p = [Vector(q) for q in punkte]
    weg, dicke = [], []
    radien = radien or [r] * len(p)
    if glatt and len(p) > 2:
        q = [2 * p[0] - p[1], *p, 2 * p[-1] - p[-2]]
        for i in range(1, len(q) - 2):
            for s in range(8):
                t = s / 8
                weg.append(0.5 * (2 * q[i] + (q[i + 1] - q[i - 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t
                                  + (3 * q[i] - q[i - 1] - 3 * q[i + 1] + q[i + 2]) * t ** 3))
                dicke.append(radien[i - 1] * (1 - t) + radien[i] * t)
        weg.append(p[-1])
        dicke.append(radien[-1])
    else:
        weg, dicke = p, radien
    bm = bmesh.new()
    ringe, quer = [], None
    for i, w in enumerate(weg):
        richtung = (weg[min(i + 1, len(weg) - 1)] - weg[max(i - 1, 0)]).normalized()
        quer = richtung.orthogonal() if quer is None else (quer - richtung * quer.dot(richtung))
        quer.normalize()
        hoch = richtung.cross(quer)
        ringe.append([bm.verts.new(w + (quer * math.cos(t) + hoch * math.sin(t)) * dicke[i]) for t in (math.tau * k / teile for k in range(teile))])
    for a, b in zip(ringe, ringe[1:]):
        for i in range(teile):
            bm.faces.new([a[i], a[(i + 1) % teile], b[(i + 1) % teile], b[i]])
    bm.faces.new(ringe[0])
    bm.faces.new(ringe[-1])
    fertig(bm, mat, 50)


def flaeche(f, nu, nv, mat, dicke=0.0, breite=1.0, hoehe=1.0):
    """Gewölbte Fläche f(u, v) -> Punkt, u und v von 0 bis 1."""
    bm = bmesh.new()
    lage = bm.loops.layers.uv.verify()
    v = [[bm.verts.new(f(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    for j in range(nv):
        for i in range(nu):
            ecken = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
            face = bm.faces.new([v[b][a] for a, b in ecken])
            for l, (a, b) in zip(face.loops, ecken):
                l[lage].uv = (a / nu * breite, b / nv * hoehe)
    if dicke:
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=dicke)
    fertig(bm, mat, 60, uv=True)


def kugel(r, ort, mat, mass=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=r)
    bmesh.ops.scale(bm, vec=mass, verts=bm.verts)
    with an(ort):
        fertig(bm, mat, 60)


def ring(r, d, ort, mat, dreh=(0, 0, 0)):
    drehteil([(r + d * math.cos(t), d * math.sin(t)) for t in (math.tau * i / 10 for i in range(11))], ort, mat, dreh, 32, 60, deckel=False)


# ---------------------------------------------------------------- Tisch

def tisch():
    breit = 0.235
    for i in range(6):
        kiste((2.72, 0.045, breit - 0.0012), (0, -0.0225, -0.60 + (i + 0.5) * breit), "eiche", 0.003)
    for s in (-1, 1):
        kiste((0.13, 0.047, 6 * breit), (s * 1.425, -0.0225, -0.60 + 3 * breit), "eiche", 0.006)
    kiste((2.94, 0.035, 0.03), (0, -0.062, -0.585), "eiche", 0.004)

    # Schreibunterlage: Lederrahmen mit Prägung, Filz
    kiste((1.86, 0.007, 1.08), (0, 0.0035, 0.07), "leder_dunkel", 0.003)
    kiste((1.735, 0.003, 0.955), (0, 0.0066, 0.07), "messing_matt", 0.001)
    kiste((1.725, 0.003, 0.945), (0, 0.0072, 0.07), "filz", 0.001)
    for x in (-1, 1):
        for z in (-1, 1):
            with an((x * 0.895, 0.008, 0.07 + z * 0.505)):
                kiste((0.07, 0.003, 0.07), (0, 0, 0), "messing", 0.0012)
                walze(0.006, 0.004, (0, 0.001, 0), "messing", 0.001)

    telefon()
    lampe()
    kartei()
    notizbuch()
    stempel()
    kleinkram()


def telefon():
    with an((-1.145, 0, -0.06), (0, 16, 0), 1.12):
        # Gehäuse: gerundeter Sockel, der sich nach oben verjüngt
        bm = bmesh.new()
        stufen = [(0, .112, .100), (.012, .116, .104), (.026, .112, .100), (.050, .086, .078), (.078, .070, .058), (.090, .062, .048), (.094, .050, .038)]
        ringe = []
        for y, a, b in stufen:
            punkte = []
            for i in range(48):
                t = math.tau * i / 48
                c, s = math.cos(t), math.sin(t)
                e = 0.42
                punkte.append(bm.verts.new((a * math.copysign(abs(c) ** e, c), y, b * math.copysign(abs(s) ** e, s) - 0.012 * y / 0.09)))
            ringe.append(punkte)
        for r, q in zip(ringe, ringe[1:]):
            for i in range(48):
                bm.faces.new([r[i], r[(i + 1) % 48], q[(i + 1) % 48], q[i]])
        bm.faces.new(ringe[0])
        bm.faces.new(ringe[-1])
        fertig(bm, "bakelit", 40)

        # Wählscheibe, leicht nach vorn geneigt
        with an((0, 0.066, 0.040), (38, 0, 0)):
            walze(0.056, 0.008, (0, 0, 0), "bakelit", 0.003)
            walze(0.050, 0.003, (0, 0.007, 0), "papier", 0.001)
            drehteil([(0.018, 0), (0.052, 0), (0.054, 0.002), (0.052, 0.004), (0.018, 0.004)], (0, 0.012, 0), "chrom")
            for i in range(10):
                w = math.radians(60 + i * 30)
                walze(0.0072, 0.0012, (0.037 * math.sin(w), 0.0155, -0.037 * math.cos(w)), "bakelit", 0.0004, teile=20)
            walze(0.017, 0.006, (0, 0.012, 0), "papier", 0.001)
            kiste((0.004, 0.004, 0.022), (0.043, 0.018, 0.030), "chrom", 0.001, (0, 50, 0))
        # Gabel und Hörer
        for s in (-1, 1):
            kiste((0.016, 0.030, 0.030), (s * 0.044, 0.104, -0.014), "bakelit", 0.005)
        rohr([(-.098, .112, -.014), (-.080, .134, -.014), (-.045, .146, -.014), (0, .149, -.014), (.045, .146, -.014), (.080, .134, -.014), (.098, .112, -.014)],
             0.0125, "bakelit", 14, radien=[.014, .0145, .0125, .012, .0125, .0145, .014])
        for s in (-1, 1):
            drehteil([(0, 0), (.026, 0), (.029, .004), (.027, .014), (.016, .026), (0, .030)], (s * 0.102, 0.088, -0.014), "bakelit", (0, 0, s * -14))
            walze(0.012, 0.002, (s * 0.102, 0.0865, -0.014), "chrom", 0.0005)
        # Schnur
        punkte = [Vector((-0.10, 0.02, -0.03)) + Vector((-0.075 * t, 0.012 * math.sin(math.tau * t * 13) - 0.006, -0.10 * t + 0.09 * math.sin(3 * t) + 0.012 * math.cos(math.tau * t * 13))) for t in (i / 160 for i in range(161))]
        rohr(punkte, 0.0032, "bakelit", 6, glatt=False)


def lampe():
    with an((1.02, 0, -0.43), (0, -14, 0)):
        drehteil([(0, 0), (.082, 0), (.086, .005), (.084, .012), (.060, .020), (.026, .027), (.014, .040), (.011, .060), (.015, .068), (.011, .076), (.0085, .10), (.0085, .30), (.013, .31), (.013, .318), (0, .325)], (0, 0, 0), "messing")
        rohr([(0, .30, 0), (0, .355, 0), (0, .375, .02), (0, .372, .05)], 0.006, "messing")
        for s in (-1, 1):
            rohr([(0, .318, 0), (s * .07, .322, 0), (s * .118, .322, .02), (s * .122, .318, .050)], 0.0035, "messing")
            kugel(0.008, (s * .125, .318, .050), "messing")

        def schirm(u, v):
            t = math.radians(-22 + 194 * v)
            return Vector(((u - .5) * .262, .318 + .064 * math.sin(t), .050 + .070 * math.cos(t)))

        flaeche(schirm, 24, 24, "lampenschirm", 0.004)
        for s in (-1, 1):
            flaeche(lambda u, v, s=s: Vector((s * .131, .318 + .064 * math.sin(math.radians(-22 + 194 * u)) * v, .050 + .070 * math.cos(math.radians(-22 + 194 * u)) * v)), 24, 3, "lampenschirm", 0.003)
        walze(0.011, 0.17, (0.085, .335, .050), "gluehlicht", 0.004, (0, 0, 90), 16)
        rohr([(.055, .30, .055), (.055, .235, .058)], 0.0012, "messing", 6, glatt=False)
        kugel(0.006, (.055, .232, .058), "messing")


def kartei():
    with an((1.115, 0, -0.10), (0, -13, 0), 1.08):
        for s in (-1, 1):
            kiste((0.010, 0.095, 0.29), (s * 0.095, 0.0475, 0), "eiche", 0.002)
        kiste((0.20, 0.125, 0.010), (0, 0.0625, -0.145), "eiche", 0.002)
        kiste((0.20, 0.085, 0.012), (0, 0.0425, 0.145), "eiche", 0.002)
        kiste((0.18, 0.008, 0.28), (0, 0.004, 0), "eiche", 0.001)
        kiste((0.060, 0.026, 0.003), (0, 0.052, 0.1525), "messing", 0.001)
        kiste((0.050, 0.017, 0.0035), (0, 0.053, 0.1528), "papier", 0.0005)
        ring(0.011, 0.0025, (0, 0.026, 0.156), "messing", (90, 0, 0))
        for i in range(26):
            z = -0.128 + i * 0.0098
            kiste((0.168, 0.104 + zufall.uniform(-.003, .003), 0.0016), (zufall.uniform(-.002, .002), 0.062, z), "papier", 0.0004, (-9 if i < 15 else -3, 0, 0), 1)
            if i % 3 == 0:
                kiste((0.036, 0.016, 0.002), (-0.058 + (i // 3) % 4 * 0.038, 0.120, z - (.009 if i < 15 else .003)), ["stempelrot", "stoff_ocker", "stoff_blau"][i // 3 % 3], 0.001, (-9 if i < 15 else -3, 0, 0), 1)


def notizbuch():
    with an((1.085, 0, 0.27), (0, -8, 0)):
        kiste((0.215, 0.004, 0.295), (0, 0.002, 0), "leder_rot", 0.0018)
        kiste((0.200, 0.022, 0.280), (0.004, 0.015, 0), "papier", 0.001)
        kiste((0.215, 0.004, 0.295), (0, 0.028, 0), "leder_rot", 0.0018)
        kiste((0.010, 0.029, 0.293), (-0.105, 0.015, 0), "leder_rot", 0.0045)
        for z in (-0.095, 0.095):
            kiste((0.013, 0.031, 0.006), (-0.105, 0.0155, z), "messing_matt", 0.002)
        for x in (-1, 1):
            for z in (-1, 1):
                kiste((0.024, 0.002, 0.024), (x * 0.0965 + 0.002, 0.0302, z * 0.1355), "messing", 0.0008)
        kiste((0.115, 0.0012, 0.060), (0.004, 0.0305, -0.055), "papier", 0.0004)
        for i in range(2):
            kiste((0.080 - i * .02, 0.0006, 0.0025), (0.004, 0.0313, -0.062 + i * 0.016), "tinte", 0, stufen=1)
        kiste((0.008, 0.001, 0.055), (0.040, 0.003, 0.170), "stempelrot", 0.0003)
        with an((0.015, 0.0365, 0.055), (0, 28, 0)):
            drehteil([(0, -.085), (.0016, -.078), (.0045, -.055), (.0055, -.030), (.0062, 0), (.0062, .040), (.0056, .074), (0, .078)], (0, 0, 0), "bakelit", (90, 0, 0), 20)
            ring(0.0058, 0.0010, (0, 0, -0.006), "messing", (90, 0, 0))
            kiste((0.0025, 0.002, 0.040), (0, 0.0075, 0.045), "messing", 0.0008)


def stempel():
    # Karussell mit Stempeln und Stempelkissen
    with an((-1.10, 0, -0.42)):
        drehteil([(0, 0), (.060, 0), (.063, .005), (.058, .011), (.010, .016), (.007, .030), (.007, .125), (.012, .132), (.009, .142), (0, .146)], (0, 0, 0), "messing")
        ring(0.052, 0.003, (0, 0.108, 0), "messing")
        for i in range(6):
            w = math.tau * i / 6 + 0.3
            with an((0.052 * math.cos(w), 0.022, 0.052 * math.sin(w)), (0, 0, 0)):
                walze(0.015, 0.012, (0, 0, 0), "nussbaum", 0.003, teile=20)
                drehteil([(.007, .010), (.0055, .045), (.0065, .070), (.0125, .092), (.0130, .102), (.008, .112), (0, .114)], (0, 0, 0), ["eiche", "nussbaum"][i % 2], (0, 0, 0), 20)
    with an((-0.955, 0, -0.355), (0, 14, 0)):
        kiste((0.115, 0.014, 0.078), (0, 0.007, 0), "blech_dunkel", 0.004)
        kiste((0.100, 0.006, 0.063), (0, 0.0135, 0), "stempelrot_stoff", 0.002)
        kiste((0.115, 0.006, 0.078), (0, 0.040, -0.052), "blech_dunkel", 0.003, (72, 0, 0))
    with an((-0.955, 0, -0.50), (0, -6, 0)):
        for i in range(9):
            kiste((0.17, 0.0018, 0.115), (zufall.uniform(-.004, .004), 0.001 + i * 0.002, zufall.uniform(-.004, .004)), "papier", 0.0004, (0, zufall.uniform(-3, 3), 0), 1)


def kleinkram():
    # Klingel am hinteren Rand
    with an((-0.60, 0, -0.515)):
        drehteil([(0, 0), (.044, 0), (.046, .004), (.042, .009), (.034, .010), (0, .010)], (0, 0, 0), "bakelit")
        drehteil([(.037, .012), (.0385, .016), (.036, .030), (.028, .042), (.015, .049), (0, .051)], (0, 0, 0), "messing", kante=60)
        walze(0.004, 0.012, (0, .050, 0), "messing", 0.001)
        kugel(0.0065, (0, .063, 0), "messing")
    # Tintenfass und Federschale
    with an((0.45, 0, -0.520)):
        kiste((0.24, 0.014, 0.085), (0, 0.007, 0), "nussbaum", 0.004)
        for x, farbe in ((-0.075, "tinte"), (0.075, "stempelrot")):
            drehteil([(0, 0), (.022, 0), (.024, .003), (.024, .020), (.018, .027), (.011, .029), (.011, .033), (0, .033)], (x, 0.014, 0), "glas")
            walze(0.014, 0.009, (x, 0.046, 0), "messing", 0.002)
            walze(0.020, 0.012, (x, 0.0165, 0), farbe, 0.002)
        with an((0, 0.021, 0.012), (0, 82, 0)):
            drehteil([(0, -.080), (.0012, -.070), (.0035, -.050), (.0040, 0), (.0030, .070), (0, .078)], (0, 0, 0), "stempelrot", (90, 0, 0), 16)
    # Kaffeetasse
    with an((-0.06, 0, -0.525), (0, -35, 0)):
        drehteil([(0, .003), (.034, 0), (.062, .007), (.068, .012), (.066, .014), (.040, .007), (0, .007)], (0, 0, 0), "porzellan", kante=60)
        drehteil([(0, .008), (.022, .008), (.026, .014), (.036, .035), (.040, .062), (.0385, .063), (.0345, .036), (.024, .016), (0, .015)], (0, 0, 0), "porzellan", kante=60)
        drehteil([(0, .050), (.0365, .050), (.0365, .051), (0, .0515)], (0, 0, 0), "kaffee")
        rohr([(.036, .050, 0), (.055, .052, 0), (.058, .036, 0), (.034, .026, 0)], 0.0035, "porzellan", 10)


# ---------------------------------------------------------------- Raum

def raum():
    # Wand mit Ausschnitt für das Fenster (x -1.25 bis -0.35, y -0.14 bis 0.74)
    for b, h, x, y in [(2.75, 3.2, -2.625, .9), (4.35, 3.2, 1.825, .9), (.90, .56, -.80, -.42), (.90, 1.76, -.80, 1.62)]:
        kiste((b, h, 0.06), (x, y, WAND - 0.03), "putz", 0)
    # Vertäfelung in Lackfarbe: Rahmen und Füllungen
    kiste((8, 1.2, 0.03), (0, -0.70, WAND + 0.005), "lack", 0)
    for i in range(-7, 8):
        x = i * 0.46 + 0.07
        kiste((0.075, 1.05, 0.022), (x, -0.62, WAND + 0.030), "lack", 0.003)
        kiste((0.300, 0.62, 0.016), (x + 0.23, -0.52, WAND + 0.022), "lack", 0.012, stufen=1)
    kiste((8, 0.075, 0.024), (0, -0.155, WAND + 0.031), "lack", 0.003)
    kiste((8, 0.030, 0.075), (0, -0.105, WAND + 0.035), "lack", 0.010, stufen=4)
    kiste((8, 0.020, 0.050), (0, -0.128, WAND + 0.030), "lack", 0.008, stufen=3)
    kiste((8, 0.05, 5), (0, -0.98, 0.5), "nussbaum", 0)

    fenster()
    uhr()
    brett()
    regal()
    garderobe()


def fenster():
    with an((-0.80, 0.30, WAND)):
        # Himmel und drei Reihen Dächer, dahinter nichts
        kiste((1.30, 1.00, 0.004), (0, 0.05, -0.050), "himmel", 0)
        for reihe, (tiefe, name, hoch, breit) in enumerate([(-.044, "daecher_fern", .24, .10), (-.038, "daecher_mitte", .17, .14), (-.032, "daecher_nah", .09, .20)]):
            x = -0.60
            while x < 0.60:
                b, h = breit * zufall.uniform(.7, 1.25), hoch * zufall.uniform(.75, 1.25)
                bm = bmesh.new()
                umriss = [(x, -.45), (x + b, -.45), (x + b, -.36 + h), (x + b / 2, -.36 + h + b * .42), (x, -.36 + h)]
                bm.faces.new([bm.verts.new((px, py, tiefe)) for px, py in umriss])
                fertig(bm, name)
                if zufall.random() < .6:
                    kiste((b * .12, b * .3, 0.001), (x + b * .75, -.36 + h + b * .28, tiefe), name, 0)
                x += b * zufall.uniform(.9, 1.0)
        # Kirchturm
        bm = bmesh.new()
        bm.faces.new([bm.verts.new((px, py, -.042)) for px, py in [(.12, -.4), (.19, -.4), (.19, .06), (.155, .24), (.12, .06)]])
        fertig(bm, "daecher_fern")

        w, h = 0.88, 0.86
        for s in (-1, 1):
            kiste((0.075, h + 0.15, 0.050), (s * (w / 2 + 0.030), 0, 0.022), "lack_hell", 0.006)
            kiste((0.030, h, 0.030), (s * (w / 2 - 0.012), 0, 0.012), "lack_hell", 0.004)
        kiste((w + 0.135, 0.075, 0.050), (0, h / 2 + 0.035, 0.022), "lack_hell", 0.006)
        kiste((0.055, h, 0.036), (0, 0, 0.012), "lack_hell", 0.006)
        for y in (-0.12, 0.16):
            for s in (-1, 1):
                kiste((w / 2 - 0.03, 0.020, 0.024), (s * w / 4, y, 0.010), "lack_hell", 0.004)
        kiste((w, 0.045, 0.034), (0, -h / 2 + 0.02, 0.012), "lack_hell", 0.004)
        kiste((w + 0.24, 0.032, 0.150), (0, -h / 2 - 0.020, 0.070), "lack_hell", 0.010, stufen=4)
        kiste((w + 0.12, 0.050, 0.030), (0, -h / 2 - 0.060, 0.025), "lack_hell", 0.006)
        drehteil([(0, 0), (.008, 0), (.008, .012), (.011, .016), (.006, .022), (0, .022)], (0.012, 0.02, 0.030), "messing", (90, 0, 0), 16)
        kiste((0.010, 0.065, 0.008), (0.012, -0.012, 0.054), "messing", 0.003)

        # Vorhänge mit Falten, unten weiter als oben
        for s in (-1, 1):
            def vorhang(u, v, s=s):
                weite = 0.20 + 0.05 * v + 0.02 * math.sin(3 * v)
                falte = math.sin(u * math.tau * 5.5 + 0.8 * math.sin(v * 3 + s)) * (0.016 + 0.012 * v)
                return Vector((s * (0.435 + u * weite - 0.03 * math.sin(math.pi * v) * (1 - u)), 0.52 - v * 0.955, 0.120 + falte + 0.008 * math.sin(u * 40 + v * 5)))
            flaeche(vorhang, 90, 20, "stoff_ocker", 0.003, 0.7, 1.1)

        # Topfpflanze auf der Fensterbank
        with an((-0.27, -h / 2 - 0.004, 0.075)):
            drehteil([(0, 0), (.036, 0), (.048, .070), (.053, .072), (.053, .088), (.046, .088), (.043, .076), (0, .076)], (0, 0, 0), "terrakotta")
            for i in range(26):
                w0, neig, lang = i * 2.4, zufall.uniform(.35, 1.1), zufall.uniform(.09, .17)
                def blatt(u, v, w0=w0, neig=neig, lang=lang):
                    r = lang * v * math.sin(neig)
                    y = .076 + lang * v * math.cos(neig) + .02 * math.sin(math.pi * v) - .05 * v * v * neig
                    q = (u - .5) * .030 * math.sin(math.pi * min(1, v * .93 + .07))
                    return Vector((r * math.cos(w0) - q * math.sin(w0), y + abs(q) * .35, r * math.sin(w0) + q * math.cos(w0)))
                flaeche(blatt, 4, 8, "blatt", 0.0012)


def uhr():
    # Die Zeiger setzt das Spiel an den leeren Punkt "Uhr".
    with an((0.24, 0.205, WAND + 0.005), (90, 0, 0)):
        drehteil([(0, 0), (.196, 0), (.204, .008), (.206, .022), (.198, .034), (.186, .040), (.178, .038), (.172, .028), (.170, .022), (0, .022)], (0, 0, 0), "nussbaum", teile=72, kante=40)
        drehteil([(.171, .022), (.171, .032), (.166, .034), (.162, .030), (.162, .022)], (0, 0, 0), "messing", teile=72)
        drehteil([(0, .022), (.163, .022), (.163, .0235), (0, .0245)], (0, 0, 0), "zifferblatt", teile=72)
        for i in range(60):
            lang, dick = (.026, .0085) if i % 15 == 0 else (.020, .0055) if i % 5 == 0 else (.008, .0018)
            w = math.tau * i / 60
            r = 0.150 - lang / 2
            kiste((dick, 0.001, lang), (r * math.sin(w), 0.0250, -r * math.cos(w)), "tinte", 0, (0, -math.degrees(w), 0), 1)
        ring(0.153, 0.0006, (0, 0.0246, 0), "tinte")


def brett():
    with an((0.665, 0.20, WAND)):
        kiste((0.36, 0.44, 0.012), (0, 0, 0.008), "kork", 0)
        for s in (-1, 1):
            kiste((0.026, 0.49, 0.024), (s * 0.186, 0, 0.012), "eiche", 0.004)
            kiste((0.398, 0.026, 0.024), (0, s * 0.232, 0.012), "eiche", 0.004)
        for x, y, b, h, dreh, farbe in [(-.095, .115, .125, .165, 3, "papier"), (.070, .135, .130, .095, -4, "papier_gelb"), (.085, -.045, .140, .190, 2, "papier"),
                                        (-.090, -.090, .120, .135, -3, "papier_blau"), (-.050, -.150, .100, .070, 6, "papier")]:
            with an((x, y, 0.017 + 0.001 * dreh / 6), (0, 0, dreh)):
                def zettel(u, v, b=b, h=h):
                    return Vector(((u - .5) * b, (.5 - v) * h, 0.012 * max(0, v - .55) ** 1.5 + .003 * abs(u - .5) * v))
                flaeche(zettel, 8, 8, farbe, 0, b, h)
                zeilen = int(h / 0.018) - 2
                for i in range(zeilen):
                    kiste((b * zufall.uniform(.45, .78), 0.0035 if i else 0.008, 0.0004), (-b * .05, h / 2 - 0.030 - i * 0.018, 0.0012 + 0.012 * max(0, (0.030 + i * .018) / h - .55) ** 1.5), "tinte_blass", 0, stufen=1)
                drehteil([(0, 0), (.004, 0), (.0065, .006), (.006, .009), (0, .011)], (0, h / 2 - 0.010, 0), "stempelrot", (90, 0, 0), 14)


def regal():
    with an((1.40, 0.19, WAND + 0.13)):
        b, h, t = 0.94, 0.86, 0.24
        kiste((b, h, 0.012), (0, 0, -0.112), "nussbaum", 0)
        for s in (-1, 1):
            kiste((0.026, h + 0.02, t), (s * b / 2, 0, 0), "nussbaum", 0.003)
        faecher = [-0.42, -0.135, 0.150, 0.420]
        for y in faecher:
            kiste((b, 0.022, t), (0, y, 0), "nussbaum", 0.003)
        kiste((0.020, 0.27, t - .01), (-0.12, 0.0075, 0), "nussbaum", 0.002)
        kiste((0.020, 0.27, t - .01), (0.17, -0.2775, 0), "nussbaum", 0.002)
        for y in faecher[:3]:
            for x in (-.30, .02, .32):
                kiste((0.060, 0.016, 0.002), (x, y, t / 2 + 0.001), "papier", 0.0005)

        oben, mitte, unten = (y + 0.011 for y in (faecher[2], faecher[1], faecher[0]))
        koffer((-0.23, oben, 0.01), .36, .20, .15, "leder_braun")
        # Bücher
        x = 0.02
        for i in range(9):
            d, hh = zufall.uniform(.020, .036), zufall.uniform(.15, .205)
            with an((x + d / 2, oben + hh / 2, 0.02), (0, 0, -9 if i == 8 else 0)):
                kiste((d, hh, 0.14), (0, 0, 0), ["leder_rot", "stoff_blau", "stoff_ocker", "leder_braun", "stoff_gruen"][i * 3 % 5], 0.004)
                for q in (-.33, .33):
                    kiste((d + .001, .004, .141), (0, hh * q, 0), "messing_matt", 0.0005)
            x += d + 0.002 + (.016 if i == 7 else 0)
        # Mitte: Teddybär, Hut, Pakete
        with an((-0.31, mitte, 0.03), (0, 18, 0)):
            kugel(.062, (0, .060, 0), "pluesch", (1, 1.05, .85))
            kugel(.050, (0, .152, .004), "pluesch")
            for s in (-1, 1):
                kugel(.019, (s * .038, .192, 0), "pluesch", (1, 1, .6))
                kugel(.026, (s * .050, .018, .060), "pluesch", (.9, .9, 1.7))
                kugel(.021, (s * .066, .085, .020), "pluesch", (.9, 1.9, .9))
                kugel(.0055, (s * .017, .164, .046), "tinte")
            kugel(.021, (0, .142, .043), "papier_gelb", (1, .8, .8))
            kugel(.0065, (0, .149, .060), "tinte")
        paket((0.06, mitte, 0.01), .24, .13, .16, 5)
        paket((0.05, mitte + .13, 0.01), .16, .07, .12, -9)
        with an((0.33, mitte, 0.01), (0, 20, 0)):
            drehteil([(0, .004), (.080, .003), (.118, .010), (.126, .020), (.122, .021), (.082, .010), (.078, .030), (.074, .085), (.060, .102), (.030, .094), (0, .096)], (0, 0, 0), "filz_grau", kante=70)
            drehteil([(.0795, .012), (.0800, .014), (.0785, .034), (.0775, .036)], (0, 0, 0), "tinte", kante=70)
        # Unten: Koffer, Schirme, Ball, Schachteln
        koffer((-0.20, unten, 0.01), .44, .19, .17, "stoff_blau")
        with an((0.32, unten, 0.02)):
            kugel(.075, (.035, .075, .02), "leder_braun")
            ring(.0745, .0015, (.035, .075, .02), "leder_dunkel")
            ring(.0745, .0015, (.035, .075, .02), "leder_dunkel", (90, 0, 0))
            kiste((.10, .19, .13), (-.085, .095, -.01), "karton", .003)
        # Oben drauf
        with an((-0.20, 0.431, 0)):
            paket((0, 0, 0), .30, .12, .18, 6)


def koffer(ort, b, h, t, mat):
    with an((ort[0], ort[1] + h / 2, ort[2])):
        kiste((b, h, t), (0, 0, 0), mat, 0.014, stufen=4)
        kiste((b + .003, .005, t + .003), (0, h * .22, 0), "messing_matt", 0.001)
        for s in (-1, 1):
            kiste((.024, h + .004, t + .005), (s * b * .30, 0, 0), "leder_dunkel", 0.002)
            kiste((.030, .022, .006), (s * b * .30, h * .22, t / 2 + .003), "messing", 0.002)
            for q in (-1, 1):
                kiste((.034, .034, t + .004), (s * (b / 2 - .015), q * (h / 2 - .015), 0), "leder_dunkel", 0.010, stufen=3)
        rohr([(-.045, h * .30, t / 2), (-.040, h * .30, t / 2 + .022), (0, h * .28, t / 2 + .028), (.040, h * .30, t / 2 + .022), (.045, h * .30, t / 2)], .006, "leder_dunkel")
        anhaenger((b * .12, -h * .02, t / 2 + .006))


def paket(ort, b, h, t, dreh):
    with an((ort[0], ort[1] + h / 2, ort[2]), (0, dreh, 0)):
        kiste((b, h, t), (0, 0, 0), "karton", 0.004)
        kiste((.004, h + .004, t + .004), (-b * .12, 0, 0), "schnur", 0.0015)
        kiste((b + .004, h * .02 + .003, t + .004), (0, h * .06, 0), "schnur", 0.0012)
        kiste((b * .34, h * .36, .001), (b * .20, -h * .16, t / 2 + .001), "papier", 0.0003)


def anhaenger(ort):
    with an(ort, (0, 0, zufall.uniform(-12, 12))):
        kiste((.034, .056, .0015), (0, -.028, 0), "papier_gelb", 0.0005)
        ring(.0035, .0009, (0, -.006, .001), "messing", (90, 0, 0))
        rohr([(0, -.006, .001), (.004, .012, -.001), (0, .028, .001)], .0009, "schnur", 6)


def garderobe():
    with an((-1.72, 0.40, WAND)):
        kiste((0.56, 0.085, 0.022), (0, 0, 0.012), "nussbaum", 0.005)
        for x in (-.20, 0, .20):
            rohr([(x, -.005, .02), (x, -.02, .06), (x, 0, .088), (x, .028, .086)], .006, "messing")
            kugel(.010, (x, .032, .086), "messing")

        def mantel(u, v):
            w = math.tau * u
            weite = .075 + .135 * min(1, v * 3.2) ** .7 + .045 * v
            tief = .040 + .030 * min(1, v * 3) + .020 * v
            falte = 1 + (.10 * math.sin(w * 7 + 2 * v) + .05 * math.sin(w * 13 + 4 * v)) * min(1, v * 1.6)
            return Vector((weite * math.cos(w) * falte - .02 * v, -.02 - .92 * v, .085 + tief * math.sin(w) * falte))
        with an((0.02, 0.01, 0)):
            flaeche(mantel, 96, 30, "stoff_blau", 0, 1.2, 1.0)
            for s in (-1, 1):
                rohr([(s * .150, -.13, .085), (s * .222, -.28, .10), (s * .238, -.48, .10), (s * .228, -.66, .115)], .05, "stoff_blau", 18, radien=[.050, .052, .046, .050])
                flaeche(lambda u, v, s=s: Vector((s * (.012 + .075 * u * (1 - v * .55)), -.055 - .26 * v - .02 * u, .150 + .018 * math.sin(math.pi * u) + .035 * v)), 8, 10, "stoff_blau", 0.004)
            for i in range(4):
                drehteil([(0, 0), (.011, 0), (.012, .003), (0, .004)], (.026, -.34 - i * .10, .182 + .008 * i), "messing", (90, 0, 0), 16)


def ausgeben():
    for name, teile in gruppen.items():
        bpy.ops.object.select_all(action="DESELECT")
        for ob in teile:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = teile[0]
        bpy.ops.object.join()
        ob = bpy.context.view_layer.objects.active
        ob.name = ob.data.name = name
        # Große Flächen bleiben eben, nur die Fasen runden.
        mod = ob.modifiers.new("Normalen", "WEIGHTED_NORMAL")
        mod.keep_sharp = True
        ob.modifiers.new("Dreiecke", "TRIANGULATE").keep_custom_normals = True
        ob.data.calc_loop_triangles()
        print(f"{name}: {len(teile)} Teile, {len(ob.data.loop_triangles)} Dreiecke, {len(ob.data.materials)} Materialien")
    bpy.ops.export_scene.gltf(filepath=str(ZIEL), export_format="GLB", export_apply=True, export_yup=True, export_tangents=True,
                              export_materials="EXPORT", export_animations=False, export_cameras=False, export_lights=False)


for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob, do_unlink=True)
gruppe = "Tisch"
tisch()
gruppe = "Raum"
raum()
ausgeben()
