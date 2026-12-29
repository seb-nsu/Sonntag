"""Rechnet die Umgebungsverdeckung (AO) des festen Büros in Blender vor, als Ersatz für SSAO auf schwachen Grafikkarten.

Aufruf:  "C:\\Program Files\\Blender Foundation\\Blender 5.3\\blender.exe" -b --factory-startup -P tools/buero/ao_backen.py
Nach jeder Änderung an buero.glb neu laufen lassen. Liest game/models/buero.glb und schreibt daneben
  game/models/buero_ao.glb           dieselben Formen mit einer zweiten, überlappungsfreien Abwicklung (UV2)
  game/textures/ao_tisch.png, ao_raum.png   Graustufen: weiß = frei, dunkel = verdeckt
Fundstücke bewegen sich und sind nicht enthalten, unter ihnen gibt es dann nur noch den Schatten der Lampen.
"""
import sys
import time
from pathlib import Path

import bmesh
import bpy
import numpy as np

WURZEL = Path(__file__).resolve().parents[2] / "game"
KANTE = 2048
WEITE = 0.22        # Meter, etwas mehr als SsaoRadius in Desk.cs
STAERKE = 0.6       # Exponent: Blender zählt jeden Treffer in WEITE voll, das wäre deutlich dunkler als SSAO
PROBEN = 64
ZWEISEITIG = ("stoff", "papier", "wolle", "kaffee")     # wie in Surfaces.cs
anfang = time.time()


def blaetter_gewendet(netz):
    """Eine Kopie des Netzes mit gewendeten Blättern. Zettel und Stoffe sind einzelne Flächen, die Godot von beiden Seiten zeigt. Sie werden auch von der Rückseite gerechnet."""
    bm = bmesh.new()
    bm.from_mesh(netz)
    bmesh.ops.reverse_faces(bm, faces=[f for f in bm.faces if netz.materials[f.material_index].name.startswith(ZWEISEITIG)])
    kopie = netz.copy()
    bm.to_mesh(kopie)
    bm.free()
    return kopie


def backen(ob, bild):
    for m in ob.data.materials:
        m.use_nodes = True
        knoten = m.node_tree.nodes.new("ShaderNodeTexImage")
        knoten.image = bild
        m.node_tree.nodes.active = knoten
    bpy.ops.object.bake(type="AO", use_clear=False)
    werte = np.empty(KANTE * KANTE * 4, np.float32)
    bild.pixels.foreach_get(werte)
    for m in ob.data.materials:
        m.node_tree.nodes.remove(m.node_tree.nodes.active)
    return np.clip(werte.reshape(KANTE, KANTE, 4)[..., 0], 0, 1)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(WURZEL / "models" / "buero.glb"))
teile = [o for o in bpy.context.scene.objects if o.type == "MESH"]
szene = bpy.context.scene
szene.render.engine = "CYCLES"
szene.cycles.device = "CPU"
szene.cycles.samples = PROBEN
szene.render.bake.margin = 6
szene.world = bpy.data.worlds.new("Welt")
szene.world.light_settings.distance = WEITE

for ob in teile:
    bpy.ops.object.select_all(action="DESELECT")
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    netz = ob.data
    netz.uv_layers.new(name="AO")
    netz.uv_layers.active = netz.uv_layers["AO"]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.0008)
    bpy.ops.object.mode_set(mode="OBJECT")
    seiten = []
    for seite, form in (("vorn", netz), ("hinten", blaetter_gewendet(netz))):
        ob.data = form
        bild = bpy.data.images.new(f"{ob.name} {seite}", KANTE, KANTE, alpha=False, float_buffer=True)
        bild.generated_color = (1, 1, 1, 1)
        seiten.append(backen(ob, bild))
    ob.data = netz
    grau = np.maximum(*seiten) ** STAERKE
    # Als 8 Bit ohne Farbumrechnung speichern: AO ist eine Zahl, keine Farbe
    ziel = bpy.data.images.new(ob.name + "_8", KANTE, KANTE, alpha=False)
    ziel.colorspace_settings.name = "Non-Color"
    ziel.pixels.foreach_set(np.dstack([grau, grau, grau, np.ones_like(grau)]).astype(np.float32).ravel())
    ziel.filepath_raw = str(WURZEL / "textures" / f"ao_{ob.name.lower()}.png")
    ziel.file_format = "PNG"
    szene.render.image_settings.color_mode = "BW"
    ziel.save()
    netz.uv_layers.active = netz.uv_layers[0]
    print(f"AO {ob.name}: Mittel {grau.mean():.3f}, {time.time() - anfang:.0f} s", flush=True)

bpy.ops.export_scene.gltf(filepath=str(WURZEL / "models" / "buero_ao.glb"), export_format="GLB", export_yup=True, export_tangents=True,
                          export_materials="EXPORT", export_animations=False, export_cameras=False, export_lights=False)
sys.stdout.flush()
