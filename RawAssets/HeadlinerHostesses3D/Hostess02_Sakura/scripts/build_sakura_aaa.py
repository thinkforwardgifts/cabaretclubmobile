import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector

SCRIPTS_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\scripts"
if SCRIPTS_DIR not in sys.path:
    sys.path.insert(0, SCRIPTS_DIR)

import hostess_aaa_common as hc

PREFIX = "CH_Hostess02_Sakura"
PDIR = os.path.join(hc.ROOT_3D, "Hostess02_Sakura")
TEX_DIR = os.path.join(PDIR, "textures", "Outfit_Shoes")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def build_sakura_gown(body_obj, arm, col_outfit, gown_mat):
    """
    Build CH_Hostess02_Sakura_Outfit_Gown:
    Flush midnight-navy mermaid gown with sweetheart neckline (Z=1.168 dip / 1.196 peaks),
    full hip clearance (zero clipping), knee taper, and 12-pleat fishtail hem (Z=0.048).
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 56, 28

    def z_top_fn(th):
        front = max(0.0, math.cos(th))
        peaks = math.exp(-((th - 0.56) / 0.34) ** 2) + math.exp(-((th - (2 * math.pi - 0.56)) / 0.34) ** 2)
        dip = math.exp(-((min(th, 2 * math.pi - th)) / 0.20) ** 2)
        side_tuck = math.exp(-((abs(math.sin(th)) - 1.0) / 0.35) ** 2)
        return 1.186 + 0.024 * peaks - 0.022 * dip * front - 0.018 * side_tuck - max(0.0, -math.cos(th)) * 0.032

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)  # 0 at floor hem, 1 at sweetheart top
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            z_top = z_top_fn(th)
            z = 0.048 + t * (z_top - 0.048)

            if z >= 0.78:
                rx_b, yc_b, ry_b = hc.get_torso_slice(body_obj, z)
            else:
                rx_b, yc_b, ry_b = hc.get_torso_slice(body_obj, 0.78)
                # Taper smoothly from hip (Z=0.78) down to knee (Z=0.48), then flare to floor (Z=0.048)
                if z >= 0.48:
                    k_leg = (z - 0.48) / 0.30
                    rx_b = 0.095 + (rx_b - 0.095) * (k_leg ** 0.7)
                    ry_b = 0.072 + (ry_b - 0.072) * (k_leg ** 0.7)
                    yc_b = yc_b * k_leg
                else:
                    k_fl = ((0.48 - z) / 0.432) ** 1.35
                    pleat = 0.014 * k_fl * math.cos(12.0 * th)
                    rx_b = 0.095 + 0.22 * k_fl + pleat
                    ry_b = 0.072 + 0.18 * k_fl + pleat
                    yc_b = 0.0

            hip_pad = 0.018 * math.exp(-((z - 0.83) / 0.08) ** 2)
            rx = rx_b + 0.009 + hip_pad
            ry = ry_b + 0.009 + hip_pad

            x = math.sin(th) * rx
            y = yc_b - math.cos(th) * ry

            if math.cos(th) > 0 and 1.09 <= z <= 1.22:
                mound = math.exp(-((abs(x) - 0.044) / 0.040) ** 2) * math.sin(((z - 1.09) / 0.13) * math.pi)
                cleave = math.exp(-(x / 0.011) ** 2)
                y -= 0.027 * max(0.0, mound)
                y += 0.010 * cleave

            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0, v1 = r_i / (rings_n - 1), (r_i + 1) / (rings_n - 1)
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Gown_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(f"{PREFIX}_Outfit_Gown", mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0025
    sol.offset = 1.0
    obj.data.materials.append(gown_mat)
    hc.link_obj_to_collection(obj, col_outfit)
    hc.transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def wire_sakura_gown_mat():
    m = bpy.data.materials.new(f"MAT_{PREFIX}_Gown")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.65
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = 0.45

    for fname, sock, non_col in [
        ("CH_Hostess02_Sakura_Gown_BaseColor.png", "Base Color", False),
        ("CH_Hostess02_Sakura_Gown_Metallic.png", "Metallic", True),
        ("CH_Hostess02_Sakura_Gown_Roughness.png", "Roughness", True),
    ]:
        p = os.path.join(TEX_DIR, fname)
        if os.path.exists(p):
            tex = nt.nodes.new("ShaderNodeTexImage")
            img = bpy.data.images.load(p)
            if non_col:
                img.colorspace_settings.name = "Non-Color"
            tex.image = img
            nt.links.new(tex.outputs["Color"], bsdf.inputs[sock])
    return m


def main():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX, skin_srgb=(0.95, 0.84, 0.78), skin_ao_srgb=(0.74, 0.54, 0.50),
        iris_srgb=(0.48, 0.38, 0.62), brow_srgb=(0.12, 0.12, 0.16), lip_srgb=(0.86, 0.56, 0.56),
        bust_boost=0.027, bust_inward=0.041, cleave_depth=0.015, z_scale=1.01
    )

    hair_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Hair", (0.08, 0.09, 0.13), roughness=0.44, specular=0.52, aniso=0.45)
    # Sleek jet-black side-swept bangs across forehead + temple locks
    strands = [
        ([(-0.026, -0.086, 1.605), (-0.008, -0.112, 1.572), (0.016, -0.116, 1.545), (0.044, -0.106, 1.522), (0.064, -0.090, 1.505)], [0.85, 0.96, 0.85, 0.52, 0.04], 14.0),
        ([(-0.015, -0.084, 1.610), (0.014, -0.108, 1.576), (0.040, -0.110, 1.548), (0.064, -0.096, 1.520)], [0.78, 0.88, 0.72, 0.04], 20.0),
        ([(-0.032, -0.086, 1.602), (-0.054, -0.102, 1.568), (-0.068, -0.092, 1.535), (-0.074, -0.076, 1.502)], [0.75, 0.82, 0.58, 0.04], -18.0),
    ]
    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.42)

    # Braided crown halo & sleek chignon bun (tucked cleanly to oval head contour)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.064, minor_radius=0.014, major_segments=28, minor_segments=10, location=(0.0, 0.014, 1.588), rotation=(math.radians(32), 0, 0))
    halo = bpy.context.active_object
    halo.name = f"{PREFIX}_Hair_BraidHalo"
    for p in halo.data.polygons:
        p.use_smooth = True
    halo.data.materials.append(hair_mat)
    hc.link_obj_to_collection(halo, cols["Hair"])

    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=0.050, location=(0.0, 0.055, 1.545))
    bun = bpy.context.active_object
    bun.name = f"{PREFIX}_Hair_Bun"
    bun.scale = (1.05, 0.82, 0.95)
    bpy.ops.object.transform_apply(scale=True)
    for p in bun.data.polygons:
        p.use_smooth = True
    bun.data.materials.append(hair_mat)
    hc.link_obj_to_collection(bun, cols["Hair"])

    hb = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    for ho in (halo, bun):
        ho.parent = arm
        if hb:
            ho.vertex_groups.new(name=hb).add(list(range(len(ho.data.vertices))), 1.0, "REPLACE")
        ho.modifiers.new("Armature", "ARMATURE").object = arm

    gown_mat = wire_sakura_gown_mat()
    build_sakura_gown(body, arm, cols["Outfit"], gown_mat)

    shoe_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Shoes", (0.10, 0.13, 0.27), roughness=0.26, specular=0.68)
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc)

    os.makedirs(os.path.dirname(BLEND_PATH), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    os.makedirs(os.path.dirname(GLB_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format="GLB", use_selection=False, export_apply=True)

    depsgraph = bpy.context.evaluated_depsgraph_get()
    total_tris = 0
    for obj in sorted(bpy.data.objects, key=lambda o: o.name):
        if obj.type == "MESH":
            eo = obj.evaluated_get(depsgraph)
            m = eo.to_mesh()
            tris = sum(len(p.vertices) - 2 for p in m.polygons)
            total_tris += tris
            print(f"  [MESH] {obj.name}: {tris} tris")
            eo.to_mesh_clear()
    print(f"TOTAL {PREFIX} TRIS: {total_tris}")

    # AgX Cabaret Renders (Front, Face, Bodice/Cleavage Close-up, 3/4, Back)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1200
    scene.view_settings.view_transform = "AgX"
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.016, 0.011, 0.022, 1.0)
        bg.inputs["Strength"].default_value = 0.45

    def add_l(ltype, name, loc, tgt, energy, color, size=1.4):
        ld = bpy.data.lights.new(name, type=ltype)
        ld.energy = energy
        ld.color = color
        if ltype == "AREA":
            ld.size = size
        elif ltype == "SPOT":
            ld.spot_size = math.radians(42.0)
            ld.spot_blend = 0.55
            ld.shadow_soft_size = 0.30
        lo = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector(tgt) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_l("SPOT", "Cabaret_KeySpot", (-1.35, -2.30, 2.30), (0.0, 0.0, 1.05), 185.0, (1.0, 0.90, 0.78))
    add_l("AREA", "Cabaret_Fill", (1.50, -2.10, 1.35), (0.0, 0.0, 1.15), 32.0, (1.0, 0.92, 0.88), 1.8)
    add_l("AREA", "Cabaret_NeonMagenta", (-1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 75.0, (1.0, 0.30, 0.60), 1.2)
    add_l("AREA", "Cabaret_NeonSapphire", (1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 60.0, (0.40, 0.55, 1.0), 1.2)

    cam_d = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    for tag, loc, tgt, lens in [
        ("cabaret_front",          (0.0, -2.50, 0.88), (0.0, 0.0, 0.84), 50),
        ("cabaret_face_closeup",   (0.0, -0.58, 1.49), (0.0, -0.05, 1.48), 65),
        ("cabaret_bodice_closeup", (0.0, -0.82, 1.15), (0.0, -0.03, 1.13), 65),
        ("cabaret_34",             (-1.55, -2.05, 1.05), (0.0, 0.0, 0.85), 50),
        ("cabaret_back",           (0.0,  2.50, 0.88), (0.0, 0.0, 0.84), 50),
    ]:
        cam_d.lens = lens
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, f"{tag}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
