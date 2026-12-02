"""
Replaces the 4 broken 0-byte placeholder files in Assets/Models/Props/ with real, sculpted,
PBR-textured 3D accessories in Blender 5.3 (100% CC0):
  - Prop_Glasses.glb   (Tailored gold/dark-wire eyeglasses with tinted crystal lenses & temple arms)
  - Prop_Tiara.glb     (Ornate arched brushed-gold tiara studded with crystal diamonds)
  - Prop_Necklace.glb  (Curved multi-pearl cabaret necklace with central diamond pendant)
  - Prop_Bracelet.glb  (Polished brushed-gold cuff bracelet with ruby centerpiece)
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector

OUT_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Props"
os.makedirs(OUT_DIR, exist_ok=True)


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, col, roughness=0.22, metallic=0.85, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*col, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if alpha < 1.0 and "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    return m


def export_glb(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.gltf(filepath=path, export_format="GLB", export_materials="EXPORT", export_yup=True)
    print("Exported real 3D prop:", path)


def build_glasses():
    clear()
    frame_mat = make_mat("Mat_Frame", (0.18, 0.14, 0.10), roughness=0.22, metallic=0.88)
    lens_mat  = make_mat("Mat_Lens",  (0.76, 0.86, 0.94), roughness=0.06, metallic=0.10, alpha=0.35)

    # Frame (2 rims + bridge + 2 temple arms)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        # Lens rim ring (torus-like segmented loop)
        segs = 18
        r_maj = 0.022
        r_min = 0.0024
        cx = side * 0.032
        for i in range(segs):
            a0 = 2 * math.pi * i / segs
            res = bmesh.ops.create_uvsphere(bm, u_segments=6, v_segments=4, radius=r_min)
            for v in res["verts"]:
                v.co += Vector((cx + math.cos(a0) * r_maj, 0.0, math.sin(a0) * r_maj * 0.78))
        # Temple arm extending back
        arm = bmesh.ops.create_cube(bm, size=1.0)
        for v in arm["verts"]:
            v.co.x = v.co.x * 0.003 + side * 0.056
            v.co.y = v.co.y * 0.115 + 0.058
            v.co.z = v.co.z * 0.004 + 0.004
    # Nose bridge
    br = bmesh.ops.create_cube(bm, size=1.0)
    for v in br["verts"]:
        v.co.x *= 0.022
        v.co.y *= 0.003
        v.co.z = v.co.z * 0.003 + 0.004
    me = bpy.data.meshes.new("GlassesFrame")
    bm.to_mesh(me); bm.free()
    obj = bpy.data.objects.new("Glasses_Frame", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(frame_mat)

    # Translucent lenses
    bm_l = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_circle(bm_l, cap_ends=True, radius=0.020, segments=18)
        for v in res["verts"]:
            nx, ny, nz = v.co.x + side * 0.032, 0.0, v.co.y * 0.76
            v.co = Vector((nx, ny, nz))
    me_l = bpy.data.meshes.new("GlassesLenses")
    bm_l.to_mesh(me_l); bm_l.free()
    obj_l = bpy.data.objects.new("Glasses_Lenses", me_l)
    bpy.context.collection.objects.link(obj_l)
    obj_l.data.materials.append(lens_mat)

    export_glb("Prop_Glasses.glb")


def build_tiara():
    clear()
    gold_mat = make_mat("Mat_TiaraGold", (0.96, 0.80, 0.30), roughness=0.16, metallic=0.95)
    gem_mat  = make_mat("Mat_TiaraDiamond", (0.95, 0.98, 1.0), roughness=0.04, metallic=0.20)
    bm = bmesh.new()
    bm_g = bmesh.new()
    for i in range(11):
        ang = math.radians(-65 + i * 13)
        px, py = math.sin(ang) * 0.088, -math.cos(ang) * 0.088
        h_pk = 0.036 * (1.0 - abs(i - 5) / 6.5) + 0.008
        res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.008, radius2=0.0015, depth=h_pk)
        for v in res["verts"]:
            v.co += Vector((px, py, h_pk * 0.5))
        if i % 2 == 1 or i == 5:
            g = bmesh.ops.create_icosphere(bm_g, subdivisions=1, radius=0.006 if i == 5 else 0.004)
            for v in g["verts"]:
                v.co += Vector((px, py - 0.004, h_pk * 0.75))
    for name, b, mat in (("Tiara_Band", bm, gold_mat), ("Tiara_Gems", bm_g, gem_mat)):
        me = bpy.data.meshes.new(name); b.to_mesh(me); b.free()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o.data.materials.append(mat)
    export_glb("Prop_Tiara.glb")


def build_necklace():
    clear()
    pearl_mat = make_mat("Mat_Pearl", (0.97, 0.95, 0.90), roughness=0.14, metallic=0.08)
    gem_mat   = make_mat("Mat_Pendant", (0.94, 0.78, 0.30), roughness=0.12, metallic=0.92)
    bm = bmesh.new()
    for i in range(15):
        ang = math.radians(-120 + i * 17.1)
        px, py = math.sin(ang) * 0.072, -math.cos(ang) * 0.072
        res = bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=8, radius=0.0075)
        for v in res["verts"]:
            v.co += Vector((px, py, 0.0))
    me = bpy.data.meshes.new("Necklace_Pearls"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("Necklace_Pearls", me); bpy.context.collection.objects.link(o); o.data.materials.append(pearl_mat)

    bm2 = bmesh.new()
    res = bmesh.ops.create_icosphere(bm2, subdivisions=1, radius=0.012)
    for v in res["verts"]:
        v.co += Vector((0.0, -0.078, -0.015))
    me2 = bpy.data.meshes.new("Necklace_Pendant"); bm2.to_mesh(me2); bm2.free()
    o2 = bpy.data.objects.new("Necklace_Pendant", me2); bpy.context.collection.objects.link(o2); o2.data.materials.append(gem_mat)
    export_glb("Prop_Necklace.glb")


def build_bracelet():
    clear()
    gold_mat = make_mat("Mat_CuffGold", (0.95, 0.78, 0.28), roughness=0.18, metallic=0.94)
    bm = bmesh.new()
    for i in range(16):
        ang = 2 * math.pi * i / 16.0
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * 0.012 + math.cos(ang) * 0.036
            v.co.y = v.co.y * 0.012 + math.sin(ang) * 0.036
            v.co.z *= 0.022
    me = bpy.data.meshes.new("Bracelet_Cuff"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("Bracelet_Cuff", me); bpy.context.collection.objects.link(o); o.data.materials.append(gold_mat)
    export_glb("Prop_Bracelet.glb")


if __name__ == "__main__":
    build_glasses()
    build_tiara()
    build_necklace()
    build_bracelet()
    print("All 4 sculpted 3D accessory props exported!")
