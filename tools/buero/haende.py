"""Baut die Hand des Fundbeamten (mit Stempel, Hörer und Lupe) in Blender und schreibt game/models/haende.glb.

Aufruf:  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P tools/buero/haende.py
Jede Haltung ist ein eigenes Teil und so gedreht, wie der Spieler sie sieht: x rechts, y oben, z zum Betrachter.
"""
import math
import sys
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector

sys.path.insert(0, str(Path(__file__).parent))
from formen import an, ausgeben, drehteil, fertig, gruppe, kiste, leeren, ring, rohr, stoffnummer, walze

ZIEL = Path(__file__).resolve().parents[2] / "game" / "models" / "haende.glb"


def kette(bm, punkte):
    """Kugeln entlang eines Wegs aus (Punkt, Halbmesser), so dicht, dass sie beim Verschmelzen einen Finger ergeben."""
    for (a, ra), (b, rb) in zip(punkte, punkte[1:]):
        a, b = Vector(a), Vector(b)
        n = max(2, int((b - a).length / 0.0018))
        for i in range(n + 1):
            t = i / n
            neu = bmesh.ops.create_icosphere(bm, subdivisions=2, radius=ra + (rb - ra) * t)["verts"]
            bmesh.ops.translate(bm, vec=a.lerp(b, t), verts=neu)


def haut(teile):
    bm = bmesh.new()
    for t in teile:
        kette(bm, t)
    me = bpy.data.meshes.new("roh")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("roh", me)
    bpy.context.scene.collection.objects.link(ob)
    netz = ob.modifiers.new("Netz", "REMESH")
    netz.mode, netz.voxel_size = "VOXEL", 0.0014
    glatt = ob.modifiers.new("Glatt", "SMOOTH")
    glatt.factor, glatt.iterations = 0.5, 5
    ob.modifiers.new("Weniger", "DECIMATE").ratio = 0.22
    fest = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    bm = bmesh.new()
    bm.from_mesh(fest)
    bpy.data.objects.remove(ob, do_unlink=True)
    fertig(bm, "haut", 70)


def faust(r, arm):
    """Rechte Hand um einen Griff entlang y, der den Halbmesser r hat. arm zeigt vom Handgelenk zum Ellenbogen."""
    g = r - 0.011
    finger = []
    for y, lang, dick in [(.086, .96, .0086), (.0675, 1.04, .0090), (.049, 1.0, .0087), (.032, .86, .0076)]:
        finger.append([((.040 + g, y - .001, -.004), dick + .0022), ((.033 + g, y, -.024 - g), dick + .0014), ((.010, y, -.0235 * lang - .006 - g), dick + .0004),
                       ((-.0165 * lang - g, y - .001, -.0185 - g * .6), dick), ((-.0215 * lang - g, y - .002, .001), dick - .0006), ((-.0135 * lang - g, y - .002, .0135 + g), dick - .0014)])
    handflaeche = [[((.041 + g, y, -.004), .0138), ((.047 + g, .058 + (y - .058) * .80, .020), .0160), ((.060 + g, .057 + (y - .057) * .45, .044), .0165)] for y in (.083, .069, .054, .038)]
    ballen = [[((.030 + g, .070, .012), .0120), ((.046 + g, .068, .034), .0170), ((.060 + g, .062, .046), .0170)]]
    daumen = [[((.052 + g, .068, .040), .0165), ((.036 + g, .080, .033 + g), .0138), ((.014, .092, .028 + g), .0106), ((-.007 - g, .096, .0215 + g), .0100), ((-.021 - g, .094, .010), .0082)]]
    arm = Vector(arm).normalized()
    beuge = Vector((.062 + g, .057, .048))
    gelenk = [[(beuge, .0225), (beuge + arm * .045, .0205)]]
    haut(finger + handflaeche + ballen + daumen + gelenk)

    # Manschette und Dienstärmel mit Messingknöpfen. Der Ärmel ist lang genug, um immer aus dem Bild zu laufen.
    start = beuge + arm * .030
    rohr([start, start + arm * .012, start + arm * .030], .026, "wolle_hell", 28, radien=[.0262, .0278, .0282])
    rohr([start + arm * a for a in (.016, .022, .060, .14, .30, .60, 1.1)], .033, "uniform", 28, radien=[.0308, .0330, .0336, .0375, .0430, .0480, .0520])
    quer = (Vector((0, 0, 1)) - arm * arm.z).normalized()
    quer = (quer - arm.cross(quer) * .5).normalized()
    for weg in (.045, .068):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=.0062)
        bmesh.ops.translate(bm, vec=start + arm * weg + quer * .0325, verts=bm.verts)
        fertig(bm, "messing", 60)


def stempel():
    # Holzklotz mit rotem Gummi, gedrechselter Griff
    kiste((.082, .004, .027), (0, .002, 0), "stempelrot", .0008)
    kiste((.086, .017, .031), (0, .0125, 0), "nussbaum", .003)
    drehteil([(.013, .020), (.0095, .026), (.0085, .040), (.0105, .075), (.0150, .098), (.0165, .110), (.0130, .121), (0, .125)], (0, 0, 0), "eiche", teile=28)


def hoerer():
    bogen = [(-.034, -.052, 0), (-.012, -.030, 0), (-.002, .010, 0), (0, .058, 0), (-.002, .106, 0), (-.012, .146, 0), (-.034, .168, 0)]
    rohr(bogen, .013, "bakelit", 18, radien=[.017, .0165, .0135, .0125, .0135, .0165, .017])
    for y, dreh in ((-.054, 97), (.170, 83)):
        drehteil([(0, 0), (.020, .003), (.029, .012), (.031, .022), (.029, .028), (.024, .029), (0, .027)], (-.026, y, 0), "bakelit", (0, 0, dreh), 32)
        drehteil([(.0225, 0), (.0275, 0), (.0275, .002), (.0225, .002)], (-.0545, y, 0), "chrom", (0, 0, 90), 32)
    schnur = [Vector((-.030 + .020 * t + .0055 * math.cos(math.tau * t * 26), -.075 - .26 * t, .0055 * math.sin(math.tau * t * 26))) for t in (i / 320 for i in range(321))]
    rohr(schnur, .0026, "bakelit", 6, glatt=False)


def lupe():
    drehteil([(0, -.022), (.0090, -.020), (.0125, -.008), (.0110, .030), (.0105, .085), (.0125, .104), (.0095, .112), (.0065, .116)], (0, 0, 0), "nussbaum", teile=28)
    drehteil([(.0100, .108), (.0104, .112), (.0070, .120), (.0055, .134), (.0060, .140)], (0, 0, 0), "messing", teile=24)
    ring(.046, .0052, (0, .188, 0), "messing", (90, 0, 0))
    walze(.0445, .0012, (0, .188, -.0006), "linse", .0004, (90, 0, 0), 40)


# Ding, Halbmesser des Griffs, Drehung um den Griff nur für die Hand, Richtung des Arms, Blickwinkel (kippen, drehen, neigen)
HALTUNGEN = {
    "stempel": (stempel, .0105, -26, (.80, -.10, .60), (46, 0, 0)),
    "hoerer": (hoerer, .0125, 0, (.55, -.80, .40), (14, -28, 12)),
    "lupe": (lupe, .0110, 0, (.10, -.80, .50), (22, -8, 30)),
}

if __name__ == "__main__":
    leeren()
    for name, (ding, griff, um, arm, dreh) in HALTUNGEN.items():
        gruppe[0] = name
        # Erst seitlich neigen, dann zum Betrachter kippen
        with an((0, 0, 0), (0, 0, dreh[2])), an((0, 0, 0), (dreh[0], dreh[1], 0)):
            ding()
            with an((0, 0, 0), (0, um, 0)):
                faust(griff, arm)
    ausgeben(ZIEL)

    if "--vorschau" in sys.argv:
        farben = {"haut": (.80, .52, .38), "uniform": (.10, .14, .22), "wolle_hell": (.9, .87, .78), "messing": (.8, .6, .25), "nussbaum": (.33, .18, .10), "eiche": (.6, .38, .2), "bakelit": (.05, .05, .055), "stempelrot": (.6, .08, .08), "chrom": (.7, .7, .7), "linse": (.7, .85, .9)}
        for n, f in farben.items():
            stoffnummer(n).diffuse_color = (*f, 1)
        s = bpy.context.scene
        s.render.engine = "BLENDER_WORKBENCH"
        s.display.shading.color_type, s.display.shading.show_cavity, s.display.shading.light = "MATERIAL", True, "STUDIO"
        s.render.resolution_x, s.render.resolution_y = 1500, 600
        kamera = bpy.data.objects.new("K", bpy.data.cameras.new("K"))
        kamera.data.type, kamera.data.ortho_scale = "ORTHO", 1.15
        kamera.location, kamera.rotation_euler = (0.40, -2, .03), (math.radians(90), 0, 0)
        s.collection.objects.link(kamera)
        s.camera = kamera
        for i, n in enumerate(HALTUNGEN):
            bpy.data.objects[n].location.x += i * .38 + (0, 0, .05)[i]
        s.render.filepath = sys.argv[-1]
        bpy.ops.render.render(write_still=True)
