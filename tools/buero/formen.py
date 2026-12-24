"""Gemeinsame Bausteine für die Blender-Skripte: Kiste, Drehteil, Rohr, Fläche und die Ausgabe als GLB.

Maße in Metern und in Godot-Richtungen: x rechts, y oben, z zum Betrachter. Die Dateien enthalten nur Formen und
Materialnamen. Farbe und Struktur setzt game/src/Surfaces.cs nach diesen Namen.
"""
import math
import random
from contextlib import contextmanager

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

zufall = random.Random(4)
rahmen = [Matrix.Identity(4)]
gruppen: dict[str, list] = {}
gruppe = ["Raum"]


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
    gruppen.setdefault(gruppe[0], []).append(ob)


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
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    fertig(bm, mat, 60, uv=True)


def kugel(r, ort, mat, mass=(1, 1, 1)):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=r)
    bmesh.ops.scale(bm, vec=mass, verts=bm.verts)
    with an(ort):
        fertig(bm, mat, 60)


def ring(r, d, ort, mat, dreh=(0, 0, 0)):
    drehteil([(r + d * math.cos(t), d * math.sin(t)) for t in (math.tau * i / 10 for i in range(11))], ort, mat, dreh, 32, 60, deckel=False)


def leeren():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob, do_unlink=True)


def ausgeben(ziel):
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
    bpy.ops.export_scene.gltf(filepath=str(ziel), export_format="GLB", export_apply=True, export_yup=True, export_tangents=True,
                              export_materials="EXPORT", export_animations=False, export_cameras=False, export_lights=False)
