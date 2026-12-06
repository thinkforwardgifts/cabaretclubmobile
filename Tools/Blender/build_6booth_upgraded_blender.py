import math
import os
import random
import sys
import bpy
import bmesh
from mathutils import Vector
import numpy as np

THEME = "classic"
if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    for i, a in enumerate(args):
        if a == "--theme" and i + 1 < len(args):
            THEME = args[i + 1].lower()

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\aa239b22-2a7d-460e-a73d-63287a4c7942"
SCRATCH_DIR = os.path.join(OUT_DIR, "scratch")
TEX_DIR = os.path.join(SCRATCH_DIR, f"textures_6booth_{THEME}")
os.makedirs(TEX_DIR, exist_ok=True)

BLEND_PATH = os.path.join(SCRATCH_DIR, f"club_6booth_upgraded_{THEME}.blend")
GLB_PATH = os.path.join(SCRATCH_DIR, f"club_6booth_upgraded_{THEME}.glb")
RENDER_PATH = os.path.join(OUT_DIR, f"blender_6booth_upgraded_{THEME}_render.png")


def save_np_image(name, arr_rgba):
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name, width=w, height=h, alpha=True)
    flat = np.clip(arr_rgba, 0.0, 1.0).astype(np.float32)
    img.pixels.foreach_set(flat.ravel())
    path = os.path.join(TEX_DIR, f"{name}.png")
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    img.pack()
    return img


def generate_textures():
    rng = np.random.default_rng(606)

    # 1. Theme-appropriate damask carpet (1024x1024)
    w, h = 1024, 1024
    y_idx, x_idx = np.mgrid[0:h, 0:w]
    u = (x_idx / w) * 2.0 * math.pi * 14.0
    v = (y_idx / h) * 2.0 * math.pi * 14.0
    ring = np.abs(np.sin(u) * np.sin(v))
    oval = np.exp(-((np.cos(u) ** 2 + np.cos(v) ** 2) * 2.4))
    pile = (rng.random((h, w)) - 0.5) * 0.025
    if THEME == "imperial":
        cr = np.clip(0.32 + 0.34 * ring + 0.18 * oval + pile, 0.12, 0.88)
        cg = np.clip(0.18 + 0.22 * ring + 0.12 * oval + pile * 0.7, 0.06, 0.64)
        cb = np.clip(0.04 + 0.06 * ring + 0.03 * oval + pile * 0.3, 0.01, 0.24)
    elif THEME == "roppongi":
        cr = np.clip(0.018 + 0.018 * ring + 0.022 * oval + pile * 0.2, 0.005, 0.12)
        cg = np.clip(0.026 + 0.036 * ring + 0.048 * oval + pile * 0.3, 0.01, 0.20)
        cb = np.clip(0.068 + 0.088 * ring + 0.115 * oval + pile * 0.5, 0.02, 0.36)
    else:
        cr = np.clip(0.14 + 0.22 * ring + 0.14 * oval + pile, 0.04, 0.62)
        cg = np.clip(0.018 + 0.028 * ring + 0.022 * oval + pile * 0.3, 0.01, 0.24)
        cb = np.clip(0.026 + 0.032 * ring + 0.026 * oval + pile * 0.3, 0.01, 0.26)
    if THEME == "sakura":
        sakura_carpet_path = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\cabaret_carpet_sakura.png"
        crimson_carpet = bpy.data.images.load(sakura_carpet_path)
        crimson_carpet.pack()
    else:
        crimson_carpet = save_np_image("crimson_carpet", np.stack([cr, cg, cb, np.ones_like(cr)], axis=-1))

    sakura_panel_img = None
    if THEME == "sakura":
        sakura_panel_path = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\sakura_wall_panel.png"
        sakura_panel_img = bpy.data.images.load(sakura_panel_path)
        sakura_panel_img.pack()

    # 2. Fine dark walnut wood (512x512)
    w2, h2 = 512, 512
    y2, x2 = np.mgrid[0:h2, 0:w2]
    wg = (
        np.sin((y2 + 4.0 * np.sin(x2 * 0.04)) * 0.55) * 0.022
        + np.sin(y2 * 0.22) * 0.014
        + (rng.random((h2, w2)) - 0.5) * 0.015
    )
    wr = np.clip(0.20 + wg, 0.04, 0.55)
    wg_c = np.clip(0.10 + wg * 0.60, 0.02, 0.40)
    wb = np.clip(0.055 + wg * 0.35, 0.01, 0.30)
    walnut_tex = save_np_image("walnut_wood", np.stack([wr, wg_c, wb, np.ones_like(wr)], axis=-1))

    # 3. Cream-ivory silk wall panel (512x512)
    weave_w = (np.sin(x2 * 1.1) * np.sin(y2 * 1.1)) * 0.008 + (rng.random((h2, w2)) - 0.5) * 0.015
    pr = np.clip(0.84 + weave_w, 0.65, 0.96)
    pg = np.clip(0.77 + weave_w, 0.58, 0.92)
    pb = np.clip(0.64 + weave_w, 0.48, 0.85)
    cream_silk = save_np_image("cream_silk", np.stack([pr, pg, pb, np.ones_like(pr)], axis=-1))

    # 4. Deep burgundy velvet (512x512)
    weave = (np.sin(x2 * 1.4) * np.sin(y2 * 1.4)) * 0.012 + (rng.random((h2, w2)) - 0.5) * 0.025
    vr = np.clip(0.26 + weave, 0.05, 0.60)
    vg = np.clip(0.045 + weave * 0.30, 0.01, 0.25)
    vb = np.clip(0.068 + weave * 0.35, 0.02, 0.30)
    velvet_tex = save_np_image("burgundy_velvet", np.stack([vr, vg, vb, np.ones_like(vr)], axis=-1))

    # 5. Warm cream-gold plinth carpet (512x512)
    pile2 = (rng.random((h2, w2)) - 0.5) * 0.025
    gr = np.clip(0.56 + pile2, 0.30, 0.80)
    gg = np.clip(0.45 + pile2 * 0.8, 0.22, 0.70)
    gb = np.clip(0.25 + pile2 * 0.5, 0.12, 0.45)
    gold_carpet = save_np_image("gold_carpet", np.stack([gr, gg, gb, np.ones_like(gr)], axis=-1))

    # 6. Nero Marquina dark marble (512x512)
    vein1 = np.abs(np.sin(x2 * 0.022 + y2 * 0.018 + 2.5 * np.sin(x2 * 0.015 - y2 * 0.02)))
    vein = np.power(np.clip(1.0 - vein1 * 4.5, 0.0, 1.0), 3.0)
    mr = np.clip(0.055 + 0.44 * vein, 0.02, 0.85)
    mg = np.clip(0.055 + 0.38 * vein, 0.02, 0.80)
    mb = np.clip(0.060 + 0.26 * vein, 0.02, 0.70)
    marble_tex = save_np_image("nero_marble", np.stack([mr, mg, mb, np.ones_like(mr)], axis=-1))

    # 7. Open-cage bronze lattice over glowing amber core texture (256x256)
    w3, h3 = 256, 256
    y3, x3 = np.mgrid[0:h3, 0:w3]
    cell = 16
    lead = ((x3 % cell) < 3) | ((y3 % cell) < 3)
    col = np.zeros((h3, w3, 3))
    col[:, :] = [1.0, 0.72, 0.30]
    col[lead] = [0.08, 0.05, 0.02]
    filigree_tex = save_np_image("filigree_globe", np.concatenate([col, np.ones((h3, w3, 1))], axis=-1))

    # 7b. Jewel-toned Tiffany Stained-Glass Mosaic for Velvet/Classic globes (256x256)
    gx_s = (x3 // cell).astype(int)
    gy_s = (y3 // cell).astype(int)
    lead_s = ((x3 % cell) < 2) | ((y3 % cell) < 2)
    cell_hash = (gx_s * 13 + gy_s * 29 + (gx_s ^ gy_s) * 7) % 6
    s_pal = np.array([
        [0.95, 0.62, 0.14],  # rich amber
        [0.82, 0.14, 0.12],  # deep ruby red
        [0.16, 0.62, 0.24],  # emerald green
        [0.96, 0.78, 0.28],  # warm gold
        [0.88, 0.34, 0.10],  # burnt orange
        [0.20, 0.52, 0.78],  # sapphire blue
    ])
    s_col = s_pal[cell_hash]
    s_col[lead_s] = [0.04, 0.03, 0.02]
    stained_tex = save_np_image("stained_glass", np.concatenate([s_col, np.ones((h3, w3, 1))], axis=-1))

    # 8. Faceted Disco Ball mirror tile grid (256x256)
    tile = 16
    gx_d = (x3 // tile).astype(int)
    gy_d = (y3 // tile).astype(int)
    grout = ((x3 % tile) < 2) | ((y3 % tile) < 2)
    sparkle = ((gx_d * 17 + gy_d * 31) % 7) / 6.0
    d_col = np.stack([0.65 + 0.35 * sparkle, 0.62 + 0.34 * sparkle, 0.58 + 0.32 * sparkle], axis=-1)
    d_col[grout] = [0.12, 0.10, 0.10]
    disco_tex = save_np_image("disco_tiles", np.concatenate([d_col, np.ones((h3, w3, 1))], axis=-1))

    # 8. Koi aquarium water backdrop (512x256)
    w4, h4 = 512, 256
    y4, x4 = np.mgrid[0:h4, 0:w4]
    grad = y4 / float(h4)
    caustic = 0.08 * np.sin(x4 * 0.06 + y4 * 0.04) * np.cos(x4 * 0.04 - y4 * 0.07)
    kr = np.clip(0.06 + 0.10 * grad + caustic, 0.02, 0.35)
    kg = np.clip(0.36 + 0.32 * grad + caustic, 0.15, 0.85)
    kb = np.clip(0.55 + 0.34 * grad + caustic, 0.25, 0.96)
    koi_water = save_np_image("koi_water", np.stack([kr, kg, kb, np.ones_like(kr)], axis=-1))

    return {
        "crimson_carpet": crimson_carpet,
        "sakura_panel": sakura_panel_img,
        "walnut": walnut_tex,
        "cream_silk": cream_silk,
        "velvet": velvet_tex,
        "gold_carpet": gold_carpet,
        "marble": marble_tex,
        "filigree": filigree_tex,
        "stained": stained_tex,
        "disco": disco_tex,
        "koi_water": koi_water,
    }


def make_mat(name, base_color=(0.5, 0.5, 0.5, 1.0), roughness=0.5, metallic=0.0,
             tex=None, tex_scale=(1.0, 1.0), emission_color=None, emission_strength=0.0,
             bump_strength=0.0, sheen=0.0, transmission=0.0, coat=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if sheen > 0.0 and "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
        if "Sheen Roughness" in bsdf.inputs:
            bsdf.inputs["Sheen Roughness"].default_value = 0.35
    if transmission > 0.0 and "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if coat > 0.0 and "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat
    if emission_color is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if tex is not None:
        tex_coord = nt.nodes.new("ShaderNodeTexCoord")
        mapping = nt.nodes.new("ShaderNodeMapping")
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        img_node = nt.nodes.new("ShaderNodeTexImage")
        img_node.image = tex
        nt.links.new(tex_coord.outputs["UV"], mapping.inputs["Vector"])
        nt.links.new(mapping.outputs["Vector"], img_node.inputs["Vector"])
        nt.links.new(img_node.outputs["Color"], bsdf.inputs["Base Color"])
        if emission_color is not None and emission_strength > 0.0:
            nt.links.new(img_node.outputs["Color"], bsdf.inputs["Emission Color"])
        if bump_strength > 0.0:
            bump = nt.nodes.new("ShaderNodeBump")
            bump.inputs["Strength"].default_value = bump_strength
            bump.inputs["Distance"].default_value = 0.012
            nt.links.new(img_node.outputs["Color"], bump.inputs["Height"])
            nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def set_smooth(obj):
    if obj.type == 'MESH':
        for p in obj.data.polygons:
            p.use_smooth = True


def add_box(name, loc, size, mat, bevel=0.012, rot=(0, 0, 0), parent=None, uv_01=False):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    uv_layer = bm.loops.layers.uv.verify()
    sx = max(size[0], 1e-4)
    sy = max(size[1], 1e-4)
    sz = max(size[2], 1e-4)
    for f in bm.faces:
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co
            if uv_01:
                if abs(n.z) > 0.6:
                    loop[uv_layer].uv = (co.x / sx + 0.5, co.y / sy + 0.5)
                elif abs(n.x) > 0.6:
                    loop[uv_layer].uv = (co.y / sy + 0.5, co.z / sz + 0.5)
                else:
                    loop[uv_layer].uv = (co.x / sx + 0.5, co.z / sz + 0.5)
            else:
                if abs(n.z) > 0.6:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.y * 0.6 + 0.5)
                elif abs(n.x) > 0.6:
                    loop[uv_layer].uv = (co.y * 0.6 + 0.5, co.z * 0.6 + 0.5)
                else:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.z * 0.6 + 0.5)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    bpy.context.collection.objects.link(obj)
    return obj


def add_cyl(name, loc, radius, depth, mat, segs=24, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, loc, r1, r2, depth, mat, segs=20, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_sphere(name, loc, radius, mat, segs=24, rings=14, scale=(1, 1, 1), parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_curved_arc_wall(name, r_in, r_out, z_bot, z_top, segs, mat, parent):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for s in range(segs + 1):
        ang = math.radians(4.0 + s * (172.0 / segs))
        ca, sa = math.cos(ang), math.sin(ang)
        rings.append((
            bm.verts.new((ca * r_in, sa * r_in, z_bot)),
            bm.verts.new((ca * r_out, sa * r_out, z_bot)),
            bm.verts.new((ca * r_out, sa * r_out, z_top)),
            bm.verts.new((ca * r_in, sa * r_in, z_top)),
        ))
    for s in range(segs):
        a, b = rings[s], rings[s + 1]
        bm.faces.new((a[0], a[1], b[1], b[0]))
        bm.faces.new((a[1], a[2], b[2], b[1]))
        bm.faces.new((a[2], a[3], b[3], b[2]))
        bm.faces.new((a[3], a[0], b[0], b[3]))
    bm.faces.new((rings[0][0], rings[0][3], rings[0][2], rings[0][1]))
    bm.faces.new((rings[-1][0], rings[-1][1], rings[-1][2], rings[-1][3]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x * 0.5 + 0.5, co.z * 0.5 + 0.5)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    bpy.context.collection.objects.link(obj)
    return obj


def add_throw_pillow(name, loc, rot, mat, trim_mat, parent):
    add_box(name, loc, (0.34, 0.12, 0.34), mat, bevel=0.042, rot=rot, parent=parent)
    add_box(f"{name}_Piping", loc, (0.355, 0.04, 0.355), trim_mat, bevel=0.015, rot=rot, parent=parent)


def build_room(mats):
    room = bpy.data.objects.new("Room_6Booth_Upgraded", None)
    bpy.context.collection.objects.link(room)

    add_box("Floor_CrimsonCarpet", (-5.0, -2.0, -0.05), (28.0, 16.6, 0.10), mats["crimson_carpet"], bevel=0.0, parent=room)

    ry = -3.85
    if THEME in ("imperial", "sakura"):
        add_box("Runner_CreamCenter", (-5.0, ry, 0.006), (27.2, 0.74, 0.010), mats["travertine"], bevel=0.002, parent=room)
    elif THEME == "roppongi":
        add_box("Runner_DarkCenter", (-5.0, ry, 0.006), (27.2, 0.74, 0.010), mats["walnut_dark"], bevel=0.002, parent=room)
    add_box("Runner_CreamBorderTop", (-5.0, ry + 0.44, 0.008), (27.2, 0.11, 0.012), mats["travertine"] if THEME != "roppongi" else mats["neon_cyan"], bevel=0.003, parent=room)
    add_box("Runner_CreamBorderBot", (-5.0, ry - 0.44, 0.008), (27.2, 0.11, 0.012), mats["travertine"] if THEME != "roppongi" else mats["neon_magenta"], bevel=0.003, parent=room)
    add_box("Runner_GoldLineTop", (-5.0, ry + 0.37, 0.009), (27.2, 0.025, 0.012), mats["brass"] if THEME != "roppongi" else mats["neon_cyan"], bevel=0.0, parent=room)
    add_box("Runner_GoldLineBot", (-5.0, ry - 0.37, 0.009), (27.2, 0.025, 0.012), mats["brass"] if THEME != "roppongi" else mats["neon_magenta"], bevel=0.0, parent=room)
    for m_i, mx in enumerate((-14.0, -11.2, -8.4, -5.6, -2.8, 0.0, 2.8, 5.6, 8.4)):
        med_rim = mats["travertine"] if THEME != "roppongi" else (mats["neon_cyan"] if m_i % 2 == 0 else mats["neon_magenta"])
        med_star = mats["brass"] if THEME != "roppongi" else (mats["neon_magenta"] if m_i % 2 == 0 else mats["neon_cyan"])
        add_cyl(f"Runner_MedallionOuter_{mx}", (mx, ry, 0.009), 0.26, 0.012, med_rim, segs=24, parent=room)
        add_cyl(f"Runner_MedallionRing_{mx}", (mx, ry, 0.010), 0.20, 0.012, mats["crimson_carpet"], segs=20, parent=room)
        add_box(f"Runner_MedallionStar_{mx}", (mx, ry, 0.012), (0.19, 0.19, 0.012), med_star, bevel=0.002, rot=(0, 0, math.radians(45)), parent=room)

    add_box("BackTier_Platform", (-5.0, 2.45, 0.14), (27.2, 5.60, 0.28), mats["crimson_carpet"], bevel=0.006, parent=room)
    add_box("BackTier_StepNosing", (-5.0, -0.35, 0.275), (27.2, 0.08, 0.03), mats["brass"], bevel=0.004, parent=room)
    add_box("BackTier_StepRiser", (-5.0, -0.34, 0.14), (27.2, 0.05, 0.26), mats["walnut"], bevel=0.004, parent=room)

    add_box("Ceiling_Dark", (-5.0, -2.0, 4.95), (28.2, 16.8, 0.12), mats["ceiling"], bevel=0.0, parent=room)

    add_box("Wall_Back_Base", (-5.0, 5.15, 2.48), (27.6, 0.12, 4.96), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Left_Base", (-18.50, -2.0, 2.48), (0.12, 16.2, 4.96), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Right_Base", (8.50, -2.0, 2.48), (0.12, 16.2, 4.96), mats["walnut_dark"], bevel=0.0, parent=room)

    def build_wainscot_wall(prefix, start_pt, end_pt, normal_dir, num_panels, rot_z):
        length = (Vector(end_pt) - Vector(start_pt)).length
        mid = (Vector(start_pt) + Vector(end_pt)) * 0.5
        n = Vector(normal_dir)
        add_box(f"{prefix}_Back", (mid.x + n.x * 0.03, mid.y + n.y * 0.03, 0.59), (length, 0.05, 1.18), mats["walnut_dark"], bevel=0.005, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Base", (mid.x + n.x * 0.055, mid.y + n.y * 0.055, 0.07), (length, 0.06, 0.14), mats["walnut"], bevel=0.008, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Rail", (mid.x + n.x * 0.065, mid.y + n.y * 0.065, 1.18), (length, 0.08, 0.07), mats["brass_dark"], bevel=0.008, rot=(0, 0, rot_z), parent=room)
        step = length / num_panels
        tangent = (Vector(end_pt) - Vector(start_pt)).normalized()
        for i in range(num_panels + 1):
            p = Vector(start_pt) + tangent * (i * step)
            add_box(f"{prefix}_Stile_{i}", (p.x + n.x * 0.055, p.y + n.y * 0.055, 0.62), (0.09, 0.04, 0.96), mats["walnut"], bevel=0.006, rot=(0, 0, rot_z), parent=room)

    build_wainscot_wall("Wainscot_Left", (-18.44, -8.8), (-18.44, 5.08), (1, 0, 0), 17, math.pi / 2)
    build_wainscot_wall("Wainscot_BackL", (-18.40, 5.08), (-1.90, 5.08), (0, -1, 0), 21, 0.0)
    build_wainscot_wall("Wainscot_BackR", (3.85, 5.08), (8.45, 5.08), (0, -1, 0), 6, 0.0)
    build_wainscot_wall("Wainscot_Right", (8.44, 5.08), (8.44, -8.8), (-1, 0, 0), 17, -math.pi / 2)

    wall_inner_mat = mats["sakura_wall"] if THEME == "sakura" else mats["cream_silk"]
    for pi, px in enumerate((-15.75, -13.35, -10.95, -8.55, -6.15, -3.75)):
        add_box(f"BackPanel_Cream_{pi}", (px, 5.07, 3.05), (1.72, 0.04, 3.15), mats["cream_silk"], bevel=0.006, parent=room)
        add_box(f"BackPanel_Frame_{pi}", (px, 5.055, 3.05), (1.54, 0.02, 2.95), mats["brass"], bevel=0.004, parent=room)
        add_box(f"BackPanel_Inner_{pi}", (px, 5.045, 3.05), (1.46, 0.02, 2.86), wall_inner_mat, bevel=0.004, parent=room)
        if THEME == "roppongi":
            for dz in (2.20, 3.05, 3.90):
                d_s = 0.24
                off = d_s * 0.5
                add_box(f"BackPanel_NeonDiamTL_{pi}_{dz}", (px - off * 0.707, 5.025, dz + off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
                add_box(f"BackPanel_NeonDiamTR_{pi}_{dz}", (px + off * 0.707, 5.025, dz + off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackPanel_NeonDiamBL_{pi}_{dz}", (px - off * 0.707, 5.025, dz - off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackPanel_NeonDiamBR_{pi}_{dz}", (px + off * 0.707, 5.025, dz - off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
        elif THEME != "sakura":
            for dz in (2.20, 3.05, 3.90):
                add_box(f"BackPanel_Diamond_{pi}_{dz}", (px, 5.03, dz), (0.36, 0.02, 0.36), mats["brass"], bevel=0.004, rot=(0, math.radians(45), 0), parent=room)

    for px in (-14.55, -12.15, -9.75, -7.35, -4.95, -2.52, 4.15, 8.15):
        add_box(f"Pilaster_Back_{px}", (px, 5.02, 3.05), (0.36, 0.14, 3.35), mats["walnut_dark"], bevel=0.01, parent=room)
        add_box(f"Pilaster_GoldL_{px}", (px - 0.11, 4.945, 3.05), (0.025, 0.02, 3.15), mats["brass"], bevel=0.0, parent=room)
        add_box(f"Pilaster_GoldR_{px}", (px + 0.11, 4.945, 3.05), (0.025, 0.02, 3.15), mats["brass"], bevel=0.0, parent=room)

    add_box("BackPanel_RightDoorFrame", (5.85, 5.07, 3.75), (1.75, 0.04, 1.85), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("BackPanel_RightDoorTrim", (5.85, 5.055, 3.75), (1.58, 0.02, 1.68), mats["brass"], bevel=0.004, parent=room)
    add_box("BackPanel_RightDoorInner", (5.85, 5.045, 3.75), (1.50, 0.02, 1.60), wall_inner_mat, bevel=0.004, parent=room)

    sd_x, sd_y = 5.75, 5.04
    add_box("StaffDoor_JambL", (sd_x - 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_JambR", (sd_x + 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Header", (sd_x, sd_y - 0.02, 2.26), (0.98, 0.10, 0.09), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Leaf", (sd_x, sd_y - 0.01, 1.12), (0.82, 0.06, 2.20), mats["walnut_dark"], bevel=0.008, parent=room)
    add_cyl("StaffDoor_PortholeRim", (sd_x, sd_y - 0.05, 1.52), 0.13, 0.04, mats["brass"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("StaffDoor_PortholeGlass", (sd_x, sd_y - 0.055, 1.52), 0.10, 0.04, mats["glass_dark"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)

    add_box("DividerWall_Right", (6.05, -0.45, 0.44), (2.40, 0.14, 0.88), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerCap_Right", (6.05, -0.45, 0.90), (2.44, 0.18, 0.06), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerTrim_Right", (6.05, -0.52, 0.84), (2.40, 0.02, 0.03), mats["brass"], bevel=0.0, parent=room)
    add_box("DividerWall_Left", (-4.80, -0.45, 0.44), (3.80, 0.14, 0.88), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerCap_Left", (-4.80, -0.45, 0.90), (3.84, 0.18, 0.06), mats["walnut"], bevel=0.01, parent=room)

    dd_x, dd_y = 8.32, -0.35
    add_box("Foyer_WallCream", (8.38, dd_y, 2.90), (0.04, 2.20, 2.95), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("Foyer_WallFrame", (8.36, dd_y, 2.90), (0.02, 2.02, 2.75), mats["brass"], bevel=0.004, parent=room)
    add_box("Foyer_WallInner", (8.35, dd_y, 2.90), (0.02, 1.92, 2.66), wall_inner_mat, bevel=0.004, parent=room)
    add_box("EntranceDoor_JambL", (dd_x - 0.02, dd_y - 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_JambR", (dd_x - 0.02, dd_y + 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_Header", (dd_x - 0.02, dd_y, 2.60), (0.12, 1.86, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafL", (dd_x - 0.01, dd_y - 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafR", (dd_x - 0.01, dd_y + 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    for dy_off in (-0.42, 0.42):
        add_box(f"EntranceDoor_PanelTop_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 1.78), (0.03, 0.56, 0.92), mats["brass_dark"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBot_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 0.68), (0.03, 0.56, 0.82), mats["brass_dark"], bevel=0.006, parent=room)
    add_cyl("EntranceDoor_HandleL", (dd_x - 0.07, dd_y - 0.08, 1.12), 0.020, 0.58, mats["brass"], segs=12, parent=room)
    add_cyl("EntranceDoor_HandleR", (dd_x - 0.07, dd_y + 0.08, 1.12), 0.020, 0.58, mats["brass"], segs=12, parent=room)
    add_cyl("Entrance_Curtain", (dd_x - 0.09, dd_y + 0.88, 1.32), 0.11, 2.56, mats["velvet"], segs=14, parent=room)
    add_box("Entrance_CurtainRod", (dd_x - 0.09, dd_y, 2.62), (0.06, 1.98, 0.05), mats["brass"], bevel=0.006, parent=room)

    pod_x, pod_y = 7.55, -1.65
    add_box("HostessPodium_Base", (pod_x, pod_y, 0.05), (0.64, 0.58, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("HostessPodium_Body", (pod_x, pod_y, 0.56), (0.56, 0.50, 0.94), mats["walnut"], bevel=0.012, parent=room)
    add_box("HostessPodium_Top", (pod_x, pod_y, 1.06), (0.62, 0.56, 0.06), mats["travertine"], bevel=0.012, parent=room)
    add_box("HostessPodium_Book", (pod_x - 0.06, pod_y, 1.11), (0.30, 0.22, 0.03), mats["ivory"], bevel=0.003, parent=room)
    add_cyl("HostessPodium_LampBase", (pod_x + 0.16, pod_y + 0.14, 1.11), 0.04, 0.04, mats["brass"], segs=12, parent=room)
    add_cone("HostessPodium_LampShade", (pod_x + 0.16, pod_y + 0.14, 1.20), 0.075, 0.05, 0.09, mats["lamp_amber"], segs=14, parent=room)

    for si, (sx, sy) in enumerate(((7.65, -2.55), (6.85, -2.55))):
        add_cyl(f"Stanchion_Base_{si}", (sx, sy, 0.025), 0.15, 0.05, mats["brass"], segs=16, parent=room)
        add_cyl(f"Stanchion_Post_{si}", (sx, sy, 0.48), 0.025, 0.88, mats["brass"], segs=12, parent=room)
        add_sphere(f"Stanchion_Ball_{si}", (sx, sy, 0.94), 0.045, mats["brass"], segs=12, rings=8, parent=room)
    add_cyl("Stanchion_Rope", (7.25, -2.55, 0.78), 0.022, 0.80, mats["velvet"], segs=10, rot=(0, math.pi / 2, 0), parent=room)
    add_cyl("CoatRack_Base", (7.05, 1.15, 0.31), 0.22, 0.06, mats["brass_dark"], segs=14, parent=room)
    add_cyl("CoatRack_Pole", (7.05, 1.15, 1.18), 0.026, 1.72, mats["brass"], segs=10, parent=room)
    for h_i in range(4):
        hang = h_i * (math.pi * 0.5)
        add_cyl(f"CoatRack_Hook_{h_i}", (7.05 + math.cos(hang) * 0.10, 1.15 + math.sin(hang) * 0.10, 1.98), 0.012, 0.18, mats["brass"], segs=8, rot=(math.sin(hang) * 0.6, -math.cos(hang) * 0.6, 0), parent=room)

    flt = bpy.data.lights.new("Foyer_WarmLight", type='POINT')
    flt.energy = 160.0
    flt.color = (1.0, 0.82, 0.58)
    flt.shadow_soft_size = 0.50
    flt_obj = bpy.data.objects.new("Foyer_WarmLight", flt)
    flt_obj.location = (7.20, -0.80, 3.05)
    flt_obj.parent = room
    bpy.context.collection.objects.link(flt_obj)

    sconce_specs = [
        ((-9.75, 4.94, 2.95), (0, 0, math.pi), (0, -1, 0)),
        ((-7.35, 4.94, 2.95), (0, 0, math.pi), (0, -1, 0)),
        ((-4.95, 4.94, 2.95), (0, 0, math.pi), (0, -1, 0)),
        ((-2.52, 4.94, 2.95), (0, 0, math.pi), (0, -1, 0)),
        ((-0.10, 4.94, 3.55), (0, 0, math.pi), (0, -1, 0)),
        ((2.50, 4.94, 3.55), (0, 0, math.pi), (0, -1, 0)),
        ((5.75, 4.94, 2.95), (0, 0, math.pi), (0, -1, 0)),
        ((8.32, 1.35, 2.85), (0, 0, math.pi / 2), (-1, 0, 0)),
    ]
    for idx, (pos, rot, nrm) in enumerate(sconce_specs):
        px, py, pz = pos
        nx, ny, nz = nrm
        add_cyl(f"Sconce_{idx}_Plate", (px, py, pz), 0.075, 0.03, mats["brass"], segs=16, rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cyl(f"Sconce_{idx}_Arm", (px + nx * 0.08, py + ny * 0.08, pz + 0.01), 0.014, 0.14, mats["brass"], segs=10, rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cone(f"Sconce_{idx}_Shade", (px + nx * 0.15, py + ny * 0.15, pz + 0.10), 0.055, 0.090, 0.18, mats["sconce_glow"], segs=18, parent=room)
        lt_data = bpy.data.lights.new(f"SconceLight_{idx}", type='POINT')
        lt_data.energy = 38.0
        lt_data.color = (1.0, 0.76, 0.44)
        lt_data.shadow_soft_size = 0.22
        lt_obj = bpy.data.objects.new(f"SconceLight_{idx}", lt_data)
        lt_obj.location = (px + nx * 0.24, py + ny * 0.24, pz + 0.14)
        lt_obj.parent = room
        bpy.context.collection.objects.link(lt_obj)

    return room


def build_chandeliers_and_disco(mats):
    grp = bpy.data.objects.new("Ceiling_Chandeliers_Disco", None)
    bpy.context.collection.objects.link(grp)
    for i, (cx, cy, cz) in enumerate(((-4.75, 1.85, 3.85), (-1.75, 1.85, 3.85), (1.35, 1.85, 3.85), (4.35, 1.85, 3.85))):
        sc = 1.02
        add_cyl(f"Chand_{i}_Stem", (cx, cy, cz + 0.45), 0.022, 0.90, mats["brass"], segs=10, parent=grp)
        add_cyl(f"Chand_{i}_Ring1", (cx, cy, cz + 0.02), 0.56 * sc, 0.035, mats["brass"], segs=20, parent=grp)
        add_cyl(f"Chand_{i}_Ring2", (cx, cy, cz - 0.20), 0.36 * sc, 0.035, mats["brass"], segs=16, parent=grp)
        c_glow = mats["crystal_glow"]
        c_bulb = mats["sconce_glow"]
        c_lt_col = (1.0, 0.80, 0.52)
        if THEME == "roppongi":
            is_cyan = (i < 2)
            c_glow = mats["neon_cyan"] if is_cyan else mats["neon_magenta"]
            c_bulb = c_glow
            c_lt_col = (0.15, 0.88, 1.0) if is_cyan else (1.0, 0.20, 0.82)
        elif THEME == "sakura":
            c_glow = mats["sakura_crystal_glow"]
            c_lt_col = (1.0, 0.72, 0.80)
        for c_i in range(10):
            ang = c_i * (2 * math.pi / 10)
            ca, sa = math.cos(ang), math.sin(ang)
            add_box(f"Chand_{i}_Arm_{c_i}", (cx + ca * 0.30 * sc, cy + sa * 0.30 * sc, cz + 0.02), (0.52 * sc, 0.018, 0.022), mats["brass"], bevel=0.002, rot=(0, 0, ang), parent=grp)
            add_sphere(f"Chand_{i}_Bulb_{c_i}", (cx + ca * 0.54 * sc, cy + sa * 0.54 * sc, cz + 0.10), 0.038 * sc, c_bulb, segs=10, rings=6, parent=grp)
            add_cone(f"Chand_{i}_Drop_{c_i}", (cx + ca * 0.50 * sc, cy + sa * 0.50 * sc, cz - 0.12), 0.026 * sc, 0.004, 0.22 * sc, mats["crystal_glass"], segs=6, rot=(math.pi, 0, 0), parent=grp)
        add_cone(f"Chand_{i}_Finial", (cx, cy, cz - 0.44), 0.05 * sc, 0.005, 0.16 * sc, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        add_sphere(f"Chand_{i}_CoreGlow", (cx, cy, cz - 0.10), 0.12 * sc, c_glow, segs=12, rings=8, scale=(1.2, 1.2, 0.8), parent=grp)
        lt = bpy.data.lights.new(f"ChandLight_{i}", type='POINT')
        lt.energy = 85.0
        lt.color = c_lt_col
        lt.shadow_soft_size = 0.55
        lt_obj = bpy.data.objects.new(f"ChandLight_{i}", lt)
        lt_obj.location = (cx, cy, cz - 0.15)
        lt_obj.parent = grp
        bpy.context.collection.objects.link(lt_obj)

    # Upgrade 5: Faceted Mirror-Tile Disco Ball centered cleanly between the 2 middle chandeliers & forward in atrium
    add_cyl("DiscoBall_Rod", (-0.20, 0.15, 4.45), 0.02, 0.60, mats["brass"], segs=10, parent=grp)
    add_sphere("DiscoBall_Sphere", (-0.20, 0.15, 3.92), 0.34, mats["disco_mirror"], segs=24, rings=14, parent=grp)


def build_grand_piano_stage(mats):
    g = bpy.data.objects.new("GrandPiano_Stage", None)
    bpy.context.collection.objects.link(g)
    g.location = (-5.10, 3.65, 0.40)
    g.rotation_euler = (0.0, 0.0, math.radians(-24.0))

    add_box("Stage_Step1", (0.0, 0.0, 0.10), (3.10, 2.25, 0.20), mats["travertine"], bevel=0.015, parent=g)
    add_box("Stage_Step1Gold", (0.0, -1.11, 0.19), (3.12, 0.04, 0.025), mats["brass"], bevel=0.004, parent=g)
    add_box("Stage_Step2", (0.0, 0.10, 0.29), (2.70, 1.90, 0.18), mats["travertine"], bevel=0.015, parent=g)
    add_box("Stage_Step2Gold", (0.0, -0.84, 0.37), (2.72, 0.04, 0.025), mats["brass"], bevel=0.004, parent=g)

    pz = 0.38
    rim_pts = [
        (-0.68, -0.40), (-0.68, 0.32), (-0.60, 0.78), (-0.34, 1.02),
        (-0.02, 1.02), (0.18, 0.78), (0.26, 0.38), (0.46, 0.04),
        (0.66, -0.16), (0.68, -0.40)
    ]
    def make_piano_slab(name, pts, z0, z1, mat):
        mesh = bpy.data.meshes.new(name)
        bm = bmesh.new()
        bot = [bm.verts.new((px, py, z0)) for px, py in pts]
        top = [bm.verts.new((px, py, z1)) for px, py in pts]
        bm.faces.new(bot[::-1])
        bm.faces.new(top)
        for i in range(len(pts)):
            ni = (i + 1) % len(pts)
            bm.faces.new((bot[i], bot[ni], top[ni], top[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(name, mesh)
        set_smooth(obj)
        obj.data.materials.append(mat)
        obj.parent = g
        bpy.context.collection.objects.link(obj)
        return obj

    make_piano_slab("GrandPiano_Body", rim_pts, pz + 0.64, pz + 0.88, mats["ebony"])
    make_piano_slab("GrandPiano_GoldRim", rim_pts, pz + 0.87, pz + 0.895, mats["brass"])
    lid = make_piano_slab("GrandPiano_Lid", rim_pts, 0.0, 0.032, mats["ebony"])
    lid.location = (0.0, 0.0, pz + 0.90)
    lid.rotation_euler = (0.0, math.radians(-26.0), 0.0)
    add_cyl("GrandPiano_Prop", (0.44, -0.06, pz + 1.12), 0.013, 0.52, mats["brass"], segs=10, rot=(0, math.radians(-14), 0), parent=g)
    add_box("GrandPiano_Keybed", (0.0, -0.54, pz + 0.65), (1.36, 0.34, 0.10), mats["ebony"], bevel=0.012, parent=g)
    add_box("GrandPiano_Keys", (0.0, -0.58, pz + 0.71), (1.20, 0.20, 0.025), mats["ivory"], bevel=0.002, parent=g)
    for k in range(24):
        if k % 7 not in (2, 6):
            add_box(f"GrandPiano_BlackKey_{k}", (-0.54 + k * 0.046, -0.52, pz + 0.728), (0.018, 0.11, 0.018), mats["ebony"], bevel=0.002, parent=g)
    add_box("GrandPiano_Sheet", (0.0, -0.40, pz + 0.98), (0.38, 0.015, 0.16), mats["ivory"], bevel=0.002, rot=(math.radians(-18), 0, 0), parent=g)
    for lx, ly in ((-0.58, -0.54), (0.58, -0.54), (-0.16, 0.78)):
        add_cone(f"GrandPiano_Leg_{lx}_{ly}", (lx, ly, pz + 0.32), 0.035, 0.062, 0.64, mats["ebony"], segs=14, parent=g)
        add_cyl(f"GrandPiano_Caster_{lx}_{ly}", (lx, ly, pz + 0.022), 0.035, 0.045, mats["brass"], segs=12, parent=g)
    add_box("GrandPiano_BenchTop", (0.0, -0.98, pz + 0.44), (0.74, 0.30, 0.06), mats["ebony"], bevel=0.012, parent=g)

    plt = bpy.data.lights.new("PianoStage_Spot", type='POINT')
    plt.energy = 150.0
    plt.color = (1.0, 0.85, 0.62)
    plt.shadow_soft_size = 0.50
    plt_obj = bpy.data.objects.new("PianoStage_Spot", plt)
    plt_obj.location = (0.0, -0.7, 2.6)
    plt_obj.parent = g
    bpy.context.collection.objects.link(plt_obj)


def build_champagne_fountain(mats):
    cf = bpy.data.objects.new("Champagne_Fountain", None)
    bpy.context.collection.objects.link(cf)
    cf.location = (-2.75, 3.95, 0.28)
    # Fluted travertine & brass pedestal
    add_cyl("Champagne_PedBase", (0.0, 0.0, 0.06), 0.44, 0.12, mats["travertine"], segs=20, parent=cf)
    add_cyl("Champagne_PedBody", (0.0, 0.0, 0.52), 0.30, 0.82, mats["travertine"], segs=16, parent=cf)
    add_cyl("Champagne_PedCap", (0.0, 0.0, 0.96), 0.44, 0.08, mats["travertine"], segs=20, parent=cf)
    add_cyl("Champagne_PedBrass", (0.0, 0.0, 0.92), 0.38, 0.03, mats["brass"], segs=20, parent=cf)

    # Wide lower crystal catch basin + golden champagne pool
    add_cone("Champagne_Basin", (0.0, 0.0, 1.05), 0.20, 0.42, 0.10, mats["crystal_glass"], segs=24, parent=cf)
    add_cyl("Champagne_BasinPool", (0.0, 0.0, 1.08), 0.37, 0.025, mats["champagne_liquid"], segs=22, parent=cf)

    # Pyramid of individual crystal champagne coupes with glowing golden pools!
    coupe_tiers = [
        (1.18, 0.26, 7),
        (1.36, 0.18, 5),
        (1.54, 0.10, 3),
        (1.72, 0.00, 1),
    ]
    for t_i, (zt, rad_ring, count) in enumerate(coupe_tiers):
        for c_i in range(count):
            ang = c_i * (2 * math.pi / count) + t_i * 0.35
            cx_c = math.cos(ang) * rad_ring if count > 1 else 0.0
            cy_c = math.sin(ang) * rad_ring if count > 1 else 0.0
            add_cyl(f"Coupe_Foot_{t_i}_{c_i}", (cx_c, cy_c, zt - 0.06), 0.045, 0.01, mats["crystal_glass"], segs=10, parent=cf)
            add_cyl(f"Coupe_Stem_{t_i}_{c_i}", (cx_c, cy_c, zt - 0.02), 0.008, 0.07, mats["crystal_glass"], segs=8, parent=cf)
            add_cone(f"Coupe_Bowl_{t_i}_{c_i}", (cx_c, cy_c, zt + 0.04), 0.012, 0.075, 0.06, mats["crystal_glass"], segs=14, parent=cf)
            add_cyl(f"Coupe_Liquid_{t_i}_{c_i}", (cx_c, cy_c, zt + 0.058), 0.064, 0.018, mats["champagne_liquid"], segs=12, parent=cf)
    # Warm champagne pyramid highlight light
    clt = bpy.data.lights.new("ChampagneTower_Spot", type='POINT')
    clt.energy = 65.0
    clt.color = (1.0, 0.86, 0.56)
    clt.shadow_soft_size = 0.25
    clt_obj = bpy.data.objects.new("ChampagneTower_Spot", clt)
    clt_obj.location = (0.0, -0.55, 1.85)
    clt_obj.parent = cf
    bpy.context.collection.objects.link(clt_obj)


def build_orchid_urn(mats):
    urn = bpy.data.objects.new("Orchid_Urn", None)
    bpy.context.collection.objects.link(urn)
    urn.location = (6.05, 2.45, 0.28)
    # Graceful Nero-marble & brass amphora urn with sculpted side handles
    add_cyl("Urn_Base", (0.0, 0.0, 0.08), 0.25, 0.16, mats["brass"], segs=20, parent=urn)
    add_cone("Urn_BodyLow", (0.0, 0.0, 0.36), 0.18, 0.33, 0.42, mats["marble"], segs=20, parent=urn)
    add_cone("Urn_BodyHigh", (0.0, 0.0, 0.78), 0.33, 0.23, 0.44, mats["marble"], segs=20, parent=urn)
    add_cyl("Urn_GoldBand", (0.0, 0.0, 0.56), 0.335, 0.045, mats["brass"], segs=20, parent=urn)
    add_cyl("Urn_Rim", (0.0, 0.0, 1.02), 0.27, 0.055, mats["brass"], segs=20, parent=urn)
    for hx in (-0.31, 0.31):
        add_box(f"Urn_Handle_{hx}", (hx, 0.0, 0.72), (0.07, 0.04, 0.28), mats["brass"], bevel=0.015, parent=urn)

    # Lush glossy basal leaves
    for li in range(8):
        lang = li * (2 * math.pi / 8)
        add_sphere(f"Orchid_Leaf_{li}", (math.cos(lang) * 0.22, math.sin(lang) * 0.22, 1.07), 0.11, mats["orchid_stem"], segs=10, rings=6, scale=(2.0, 0.65, 0.22), parent=urn)

    # 6 Graceful Cascading Arched Orchid Sprays (staggered buds & tilted blossoms, not a flat disc!)
    for sp in range(6):
        ang = sp * (2 * math.pi / 6) + 0.25
        ca, sa = math.cos(ang), math.sin(ang)
        spray_h = 0.85 + (sp % 2) * 0.22
        for seg in range(7):
            t = (seg + 1) / 7.0
            rad = 0.04 + 0.48 * (t ** 1.15)
            bz = 1.04 + spray_h * math.sin(t * math.pi * 0.78) - 0.24 * (t ** 2.2)
            ox, oy = ca * rad, sa * rad
            add_cyl(f"Orchid_Stem_{sp}_{seg}", (ox * 0.88, oy * 0.88, bz - 0.05), 0.013 * (1.1 - 0.4 * t), 0.16, mats["orchid_stem"], segs=6, rot=(sa * 0.55, -ca * 0.55, 0), parent=urn)
            if seg >= 2:
                b_size = 0.062 * (1.15 - 0.42 * t)
                tilt_x = math.radians(35 + 25 * t) * sa
                tilt_y = -math.radians(35 + 25 * t) * ca
                for pt in range(5):
                    pa = pt * (2 * math.pi / 5) + seg * 0.3
                    px_o = ox + math.cos(pa) * b_size * 0.82
                    py_o = oy + math.sin(pa) * b_size * 0.82
                    add_sphere(f"Orchid_Petal_{sp}_{seg}_{pt}", (px_o, py_o, bz), b_size * 0.66, mats["ivory"], segs=6, rings=5, scale=(1.15, 0.90, 0.45), parent=urn)
                add_sphere(f"Orchid_Core_{sp}_{seg}", (ox, oy, bz), b_size * 0.40, mats["orchid_center"], segs=6, rings=5, parent=urn)


def add_realistic_bottle(name, loc, height, radius, glass_mat, foil_mat, label_mat, style, parent):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    if style == 0:
        profile = [(0.0, radius*0.95), (0.58, radius), (0.68, radius*0.86), (0.76, radius*0.42), (0.94, radius*0.36), (0.97, radius*0.44), (1.0, radius*0.38)]
    elif style == 1:
        profile = [(0.0, radius*0.85), (0.25, radius*1.12), (0.52, radius*1.08), (0.68, radius*0.60), (0.88, radius*0.35), (0.96, radius*0.45), (1.0, radius*0.38)]
    elif style == 2:
        profile = [(0.0, radius*0.96), (0.42, radius*1.02), (0.66, radius*0.72), (0.86, radius*0.36), (0.96, radius*0.44), (1.0, radius*0.38)]
    else:
        profile = [(0.0, radius*1.04), (0.54, radius*1.06), (0.63, radius*0.92), (0.72, radius*0.40), (0.94, radius*0.38), (1.0, radius*0.44)]
    segs = 12
    rings = []
    for t_z, r_cur in profile:
        z_cur = t_z * height
        rings.append([bm.verts.new((math.cos(i * 2 * math.pi / segs) * r_cur, math.sin(i * 2 * math.pi / segs) * r_cur, z_cur)) for i in range(segs)])
    for ri in range(len(rings) - 1):
        r0, r1 = rings[ri], rings[ri + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    set_smooth(obj)
    obj.data.materials.append(glass_mat)
    obj.parent = parent
    bpy.context.collection.objects.link(obj)
    add_cyl(f"{name}_Foil", (loc[0], loc[1], loc[2] + height * 0.90), radius * 0.41, height * 0.21, foil_mat, segs=10, parent=parent)
    add_cyl(f"{name}_Label", (loc[0], loc[1], loc[2] + height * 0.34), radius * 1.03, height * 0.28, label_mat, segs=12, parent=parent)
    return obj


def build_koi_bar(mats):
    bar = bpy.data.objects.new("Koi_Upgraded_Bar", None)
    bpy.context.collection.objects.link(bar)
    bx, by, bz = 1.05, 4.52, 0.64

    add_box("BarDais_Platform", (bx, by - 0.55, 0.46), (5.80, 2.50, 0.36), mats["walnut_dark"], bevel=0.01, parent=bar)
    add_box("BarDais_StepNosing", (bx, by - 1.80, 0.63), (5.84, 0.06, 0.03), mats["brass"], bevel=0.004, parent=bar)

    add_box("BackBar_Base", (bx, by + 0.30, bz + 0.48), (5.20, 0.50, 0.96), mats["walnut"], bevel=0.012, parent=bar)
    add_box("BackBar_Back", (bx, by + 0.50, bz + 2.30), (5.20, 0.08, 2.85), mats["walnut_dark"], bevel=0.008, parent=bar)
    add_box("BackBar_MidCanopy", (bx, by + 0.26, bz + 2.95), (5.45, 0.60, 0.16), mats["walnut"], bevel=0.015, parent=bar)
    add_box("BackBar_TopCrown", (bx, by + 0.34, bz + 3.85), (5.35, 0.46, 0.14), mats["walnut"], bevel=0.015, parent=bar)
    for i, px in enumerate((-2.52, -0.84, 0.84, 2.52)):
        add_box(f"BackBar_Pilaster_{i}", (bx + px, by + 0.22, bz + 2.35), (0.18, 0.38, 2.90), mats["walnut"], bevel=0.01, parent=bar)

    rng = random.Random(606)
    bottle_mats = [mats["bottle_amber"], mats["bottle_green"], mats["bottle_ruby"], mats["bottle_clear"]]
    for bay in range(3):
        cx = bx + (-1.68 + bay * 1.68)
        bay_glow = mats["bar_backlight"]
        if THEME == "roppongi":
            bay_glow = mats["bar_backlight_cyan"] if bay == 0 else mats["bar_backlight_magenta"]
        add_box(f"BackBar_Glow_{bay}", (cx, by + 0.44, bz + 1.88), (1.46, 0.03, 1.78), bay_glow, bevel=0.0, parent=bar)
        add_box(f"BackBar_UpperGlow_{bay}", (cx, by + 0.44, bz + 3.40), (1.46, 0.03, 0.72), bay_glow, bevel=0.0, parent=bar)
        for sh in range(3):
            sz = bz + 1.24 + sh * 0.48
            add_box(f"BackBar_Shelf_{bay}_{sh}", (cx, by + 0.32, sz), (1.48, 0.28, 0.04), mats["walnut"], bevel=0.006, parent=bar)
            for b in range(7):
                bot_x = cx - 0.60 + b * 0.20 + rng.uniform(-0.02, 0.02)
                bm_mat = bottle_mats[(bay * 7 + sh * 3 + b) % len(bottle_mats)]
                bh = rng.uniform(0.24, 0.34)
                brad = rng.uniform(0.032, 0.042)
                style = (bay + sh + b) % 4
                foil = mats["brass"] if (b % 2 == 0) else mats["velvet"]
                add_realistic_bottle(f"Bottle_{bay}_{sh}_{b}", (bot_x, by + 0.29, sz + 0.02), bh, brad, bm_mat, foil, mats["ivory"], style, bar)

    blt = bpy.data.lights.new("BackBar_AreaLight", type='AREA')
    blt.energy = 60.0
    blt.color = (1.0, 0.72, 0.34)
    blt.shape = 'RECTANGLE'
    blt.size = 4.6
    blt.size_y = 1.6
    blt_obj = bpy.data.objects.new("BackBar_AreaLight", blt)
    blt_obj.location = (bx, by + 0.15, bz + 1.90)
    blt_obj.rotation_euler = (math.radians(90), 0, 0)
    blt_obj.parent = bar
    bpy.context.collection.objects.link(blt_obj)

    # Front Bar with 3D Recessed Glowing Cyan Koi Aquarium on raised bz = 0.64m!
    fy = by - 0.88
    add_box("FrontBar_Base", (bx, fy, bz + 0.12), (5.20, 0.56, 0.24), mats["walnut"], bevel=0.01, parent=bar)
    add_box("FrontBar_KoiBackWall", (bx, fy + 0.16, bz + 0.62), (4.96, 0.05, 0.76), mats["koi_water_glow"], bevel=0.0, parent=bar)
    add_box("FrontBar_KoiBed", (bx, fy - 0.02, bz + 0.26), (4.96, 0.44, 0.04), mats["marble"], bevel=0.0, parent=bar)
    rng_k = random.Random(404)
    for kp in range(28):
        px_k = bx - 2.30 + kp * 0.17 + rng_k.uniform(-0.03, 0.03)
        py_k = fy + rng_k.uniform(-0.08, 0.10)
        ph_k = rng_k.uniform(0.20, 0.40)
        add_cone(f"KoiPlant_{kp}", (px_k, py_k, bz + 0.28 + ph_k * 0.5), 0.044, 0.008, ph_k, mats["bottle_green"], segs=6, rot=(rng_k.uniform(-0.18, 0.18), rng_k.uniform(-0.20, 0.20), 0), parent=bar)
    koi_specs = [
        (-1.85, -0.02, 0.74, 0.34, 0.08, mats["koi_orange"], mats["koi_white"]),
        (-1.15, -0.06, 0.82, 0.30, -0.15, mats["koi_white"], mats["koi_orange"]),
        (-0.42, 0.00, 0.66, 0.36, 0.12, mats["koi_orange"], mats["koi_gold"]),
        (0.28, -0.05, 0.80, 0.32, -0.08, mats["koi_gold"], mats["koi_white"]),
        (0.98, 0.00, 0.72, 0.35, 0.10, mats["koi_orange"], mats["koi_white"]),
        (1.68, -0.04, 0.81, 0.30, -0.12, mats["koi_white"], mats["koi_orange"]),
        (2.15, 0.01, 0.70, 0.28, 0.18, mats["koi_gold"], mats["koi_orange"]),
    ]
    for ki, (kx_o, ky_o, kz_o, klen, krot, kmat, smat) in enumerate(koi_specs):
        add_sphere(f"KoiFish_Body_{ki}", (bx + kx_o, fy + ky_o, bz + kz_o), klen * 0.22, kmat, segs=12, rings=8, scale=(2.3, 0.72, 0.95), parent=bar)
        add_sphere(f"KoiFish_Spot_{ki}", (bx + kx_o + klen * 0.12, fy + ky_o - 0.015, bz + kz_o + 0.015), klen * 0.11, smat, segs=10, rings=6, scale=(1.5, 0.65, 0.85), parent=bar)
        add_cone(f"KoiFish_Tail_{ki}", (bx + kx_o - klen * 0.50, fy + ky_o, bz + kz_o), 0.068, 0.01, 0.12, smat, segs=6, rot=(0, math.pi / 2, krot), parent=bar)
    add_box("FrontBar_KoiGlassFront", (bx, fy - 0.25, bz + 0.62), (5.00, 0.025, 0.76), mats["aquarium_glass"], bevel=0.004, parent=bar)
    add_box("FrontBar_KoiBrassBot", (bx, fy - 0.26, bz + 0.25), (5.04, 0.04, 0.035), mats["brass"], bevel=0.004, parent=bar)
    add_box("FrontBar_KoiSideL", (bx - 2.52, fy - 0.02, bz + 0.62), (0.08, 0.54, 0.76), mats["walnut"], bevel=0.008, parent=bar)
    add_box("FrontBar_KoiSideR", (bx + 2.52, fy - 0.02, bz + 0.62), (0.08, 0.54, 0.76), mats["walnut"], bevel=0.008, parent=bar)
    add_box("FrontBar_Top", (bx, fy, bz + 1.03), (5.38, 0.70, 0.07), mats["travertine"], bevel=0.012, parent=bar)

    for sh_i, sx in enumerate((-2.15, -1.95, -1.75)):
        add_cone(f"Bar_Shaker_{sh_i}", (bx + sx, fy + 0.06, bz + 1.16), 0.042, 0.025, 0.18, mats["brass"], segs=12, parent=bar)
    add_cyl("Bar_TapBase", (bx + 1.35, fy + 0.10, bz + 1.22), 0.04, 0.30, mats["brass"], segs=12, parent=bar)
    add_box("Bar_TapCross", (bx + 1.35, fy + 0.10, bz + 1.36), (0.28, 0.05, 0.05), mats["brass"], bevel=0.006, parent=bar)
    for gi in range(6):
        gx = bx - 1.40 + gi * 0.56
        add_cone(f"Bar_HangGlass_{gi}", (gx, by + 0.06, bz + 2.74), 0.035, 0.006, 0.10, mats["bottle_clear"], segs=10, parent=bar)

    for s_i, sx in enumerate((-1.85, -0.62, 0.62, 1.85)):
        st_x = bx + sx
        st_y = fy - 0.60
        add_cyl(f"BarStool_{s_i}_Base", (st_x, st_y, bz + 0.02), 0.16, 0.04, mats["brass"], segs=18, parent=bar)
        add_cyl(f"BarStool_{s_i}_Stem", (st_x, st_y, bz + 0.36), 0.028, 0.66, mats["brass"], segs=12, parent=bar)
        add_cyl(f"BarStool_{s_i}_Seat", (st_x, st_y, bz + 0.72), 0.16, 0.08, mats["velvet"], segs=18, parent=bar)

    klt = bpy.data.lights.new("KoiTank_AquaLight", type='AREA')
    klt.energy = 45.0
    klt.color = (0.30, 0.85, 1.0)
    klt.shape = 'RECTANGLE'
    klt.size = 4.5
    klt.size_y = 0.6
    klt_obj = bpy.data.objects.new("KoiTank_AquaLight", klt)
    klt_obj.location = (bx, fy - 0.04, bz + 0.92)
    klt_obj.parent = bar
    bpy.context.collection.objects.link(klt_obj)


def build_curved_booth(idx, loc, rot_z_deg, mats):
    b = bpy.data.objects.new(f"CurvedBooth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc
    b.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))

    add_cyl(f"CurvedBooth_{idx}_PlinthRim", (0.0, 0.0, 0.04), 2.04, 0.08, mats["walnut"], segs=40, parent=b)
    add_cyl(f"CurvedBooth_{idx}_PlinthCarpet", (0.0, 0.0, 0.05), 1.98, 0.08, mats["gold_carpet"], segs=40, parent=b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_Shell", 1.56, 1.72, 0.08, 1.08, 32, mats["walnut"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_TopRail", 1.54, 1.74, 1.08, 1.15, 32, mats["walnut"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_SeatArc", 0.94, 1.55, 0.12, 0.38, 28, mats["velvet"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_BackArc", 1.32, 1.55, 0.38, 0.96, 28, mats["velvet"], b)

    for d_i in range(11):
        ang = math.radians(14 + d_i * (152.0 / 10.0))
        rot_z = ang - math.pi * 0.5
        add_box(f"CurvedBooth_{idx}_Diamond_{d_i}", (math.cos(ang) * 1.55, math.sin(ang) * 1.55, 1.02), (0.14, 0.025, 0.14), mats["travertine"], bevel=0.003, rot=(0, math.radians(45), rot_z), parent=b)
    for s in range(13):
        ang = math.radians(12 + s * (156.0 / 12.0))
        rot_z = ang - math.pi * 0.5
        add_box(f"CurvedBooth_{idx}_TuftRib_{s}", (math.cos(ang) * 1.31, math.sin(ang) * 1.31, 0.67), (0.26, 0.05, 0.54), mats["velvet"], bevel=0.02, rot=(0, 0, rot_z), parent=b)

    p_left = mats["pillow_sakura"] if THEME == "sakura" else mats["pillow"]
    p_right = mats["pillow"]
    add_throw_pillow(f"CurvedBooth_{idx}_PillowL", (-0.98, 0.68, 0.58), (math.radians(-14), 0, math.radians(-38)), p_left, mats["brass"], b)
    add_throw_pillow(f"CurvedBooth_{idx}_PillowR", (0.98, 0.68, 0.58), (math.radians(-14), 0, math.radians(38)), p_right, mats["brass"], b)

    ty = 0.02
    add_box(f"CurvedBooth_{idx}_TableTop", (0.0, ty, 0.68), (1.28, 0.78, 0.045), mats["marble"], bevel=0.01, parent=b)
    if THEME == "roppongi":
        add_cyl(f"CurvedBooth_{idx}_NeonCoaster1", (-0.30, ty - 0.14, 0.706), 0.085, 0.006, mats["neon_cyan"], segs=20, parent=b)
        add_cyl(f"CurvedBooth_{idx}_NeonCoaster2", (0.28, ty + 0.10, 0.706), 0.085, 0.006, mats["neon_magenta"], segs=20, parent=b)
    add_box(f"CurvedBooth_{idx}_TableApron", (0.0, ty, 0.645), (1.30, 0.80, 0.035), mats["brass_dark"], bevel=0.008, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableCol", (0.0, ty, 0.36), 0.075, 0.56, mats["walnut"], segs=20, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableFoot", (0.0, ty, 0.12), 0.24, 0.05, mats["brass_dark"], segs=24, parent=b)

    add_cyl(f"CurvedBooth_{idx}_LampBase", (-0.24, ty + 0.12, 0.73), 0.044, 0.05, mats["brass"], segs=16, parent=b)
    add_cone(f"CurvedBooth_{idx}_LampShade", (-0.24, ty + 0.12, 0.83), 0.084, 0.058, 0.11, mats["lamp_amber"], segs=18, parent=b)
    for g_i, (gx, gy) in enumerate(((-0.04, ty - 0.10), (0.14, ty + 0.08), (0.28, ty - 0.12))):
        add_cyl(f"CurvedBooth_{idx}_GlassFoot_{g_i}", (gx, gy, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=10, parent=b)
        add_cyl(f"CurvedBooth_{idx}_GlassStem_{g_i}", (gx, gy, 0.74), 0.005, 0.065, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"CurvedBooth_{idx}_GlassBowl_{g_i}", (gx, gy, 0.795), 0.010, 0.024, 0.055, mats["bottle_clear"], segs=12, parent=b)
    for p_i, (px_t, py_t) in enumerate(((-0.14, ty - 0.14), (0.12, ty - 0.12))):
        add_cyl(f"CurvedBooth_{idx}_Plate_{p_i}", (px_t, py_t, 0.71), 0.072, 0.012, mats["ivory"], segs=16, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBucket", (0.36, ty + 0.08, 0.76), 0.052, 0.11, mats["brass"], segs=16, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBottle", (0.36, ty + 0.08, 0.85), 0.018, 0.09, mats["bottle_green"], segs=10, parent=b)

    px, py = -2.06, -0.68
    add_box(f"CurvedBooth_{idx}_PillarPlinth", (px, py, 0.04), (0.46, 0.46, 0.08), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarBase", (px, py, 0.11), (0.38, 0.38, 0.08), mats["travertine"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarCol", (px, py, 0.60), (0.28, 0.28, 0.90), mats["travertine"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarCap", (px, py, 1.08), (0.36, 0.36, 0.07), mats["travertine"], bevel=0.01, parent=b)
    add_cyl(f"CurvedBooth_{idx}_GlobeCollar", (px, py, 1.14), 0.075, 0.05, mats["brass"], segs=16, parent=b)
    if THEME == "sakura":
        add_cyl(f"CurvedBooth_{idx}_ShojiBot", (px, py, 1.18), 0.135, 0.03, mats["walnut_dark"], segs=20, parent=b)
        add_cyl(f"CurvedBooth_{idx}_ShojiBody", (px, py, 1.35), 0.125, 0.32, mats["sakura_shoji_glow"], segs=24, parent=b)
        add_cyl(f"CurvedBooth_{idx}_ShojiTop", (px, py, 1.52), 0.138, 0.03, mats["walnut_dark"], segs=20, parent=b)
        add_cone(f"CurvedBooth_{idx}_GlobeFinial", (px, py, 1.56), 0.03, 0.004, 0.05, mats["brass"], segs=12, parent=b)
    elif THEME == "roppongi":
        add_sphere(f"CurvedBooth_{idx}_Globe", (px, py, 1.31), 0.17, mats["neon_cyan"], segs=24, rings=14, parent=b)
    else:
        add_sphere(f"CurvedBooth_{idx}_Globe", (px, py, 1.31), 0.17, mats["filigree_globe"], segs=24, rings=14, parent=b)
        add_cyl(f"CurvedBooth_{idx}_GlobeBand", (px, py, 1.31), 0.174, 0.018, mats["brass"], segs=24, parent=b)
        add_cone(f"CurvedBooth_{idx}_GlobeFinial", (px, py, 1.50), 0.025, 0.004, 0.06, mats["brass"], segs=12, parent=b)

    add_box(f"CurvedBooth_{idx}_OttomanBase", (-0.15, -1.16, 0.09), (0.44, 0.44, 0.12), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_OttomanCushion", (-0.15, -1.16, 0.25), (0.46, 0.46, 0.22), mats["velvet"], bevel=0.045, parent=b)


def build_straight_booth(idx, loc, has_ottomans, mats):
    b = bpy.data.objects.new(f"Booth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc

    bw = 3.25
    bd = 2.25
    add_box(f"Booth_{idx}_Plinth", (0.0, 0.0, 0.05), (bw + 0.08, bd + 0.06, 0.10), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_FloorCarpet", (0.0, -0.08, 0.105), (bw - 0.18, bd - 0.20, 0.02), mats["gold_carpet"], bevel=0.004, parent=b)
    add_box(f"Booth_{idx}_BackWall", (0.0, bd * 0.5 - 0.07, 0.62), (bw, 0.14, 1.08), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_BackTopRail", (0.0, bd * 0.5 - 0.07, 1.18), (bw + 0.04, 0.18, 0.07), mats["walnut"], bevel=0.012, parent=b)
    for d_i in range(9):
        dx = -bw * 0.5 + 0.26 + d_i * ((bw - 0.52) / 8.0)
        add_box(f"Booth_{idx}_Diamond_{d_i}", (dx, bd * 0.5 - 0.145, 1.05), (0.14, 0.025, 0.14), mats["travertine"], bevel=0.003, rot=(0, math.radians(45), 0), parent=b)

    add_box(f"Booth_{idx}_SideL", (-bw * 0.5 + 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideLTop", (-bw * 0.5 + 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideR", (bw * 0.5 - 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideRTop", (bw * 0.5 - 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)

    v_mat = mats["velvet_bronze"] if (THEME == "imperial" and idx in (1, 2)) else mats["velvet"]
    p_left = mats["pillow_sakura"] if THEME == "sakura" else (mats["pillow_bronze"] if (THEME == "imperial" and idx in (1, 2)) else mats["pillow"])
    p_right = mats["pillow_bronze"] if (THEME == "imperial" and idx in (1, 2)) else mats["pillow"]
    add_box(f"Booth_{idx}_SeatBack", (0.0, bd * 0.5 - 0.40, 0.28), (bw - 0.30, 0.56, 0.24), v_mat, bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatL", (-bw * 0.5 + 0.40, -0.20, 0.28), (0.52, bd - 0.56, 0.24), v_mat, bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatR", (bw * 0.5 - 0.40, -0.20, 0.28), (0.52, bd - 0.56, 0.24), v_mat, bevel=0.035, parent=b)

    num_back_ribs = 9
    rib_w = (bw - 0.34) / num_back_ribs
    for r_i in range(num_back_ribs):
        rx = -(bw - 0.34) * 0.5 + (r_i + 0.5) * rib_w
        add_box(f"Booth_{idx}_BackRib_{r_i}", (rx, bd * 0.5 - 0.22, 0.66), (rib_w - 0.025, 0.18, 0.56), v_mat, bevel=0.035, parent=b)
    for side_sign, side_name in ((-1, "L"), (1, "R")):
        sx = side_sign * (bw * 0.5 - 0.22)
        for s_i in range(4):
            sy = bd * 0.5 - 0.56 - s_i * 0.38
            add_box(f"Booth_{idx}_SideRib_{side_name}_{s_i}", (sx, sy, 0.66), (0.18, 0.35, 0.56), v_mat, bevel=0.035, parent=b)

    add_throw_pillow(f"Booth_{idx}_PillowL", (-1.02, 0.52, 0.58), (math.radians(-14), 0, math.radians(-26)), p_left, mats["brass"], b)
    add_throw_pillow(f"Booth_{idx}_PillowR", (1.02, 0.52, 0.58), (math.radians(-14), 0, math.radians(26)), p_right, mats["brass"], b)

    ty = -0.22
    add_box(f"Booth_{idx}_TableTop", (0.0, ty, 0.68), (1.28, 0.78, 0.045), mats["marble"], bevel=0.01, parent=b)
    if THEME == "roppongi":
        c_ring = mats["neon_cyan"] if idx in (1, 3) else mats["neon_magenta"]
        add_cyl(f"Booth_{idx}_NeonCoaster1", (-0.28, ty - 0.10, 0.706), 0.085, 0.006, c_ring, segs=20, parent=b)
        add_cyl(f"Booth_{idx}_NeonCoaster2", (0.28, ty + 0.10, 0.706), 0.085, 0.006, c_ring, segs=20, parent=b)
    add_box(f"Booth_{idx}_TableApron", (0.0, ty, 0.645), (1.30, 0.80, 0.035), mats["brass_dark"], bevel=0.008, parent=b)
    add_cyl(f"Booth_{idx}_TableCol", (0.0, ty, 0.36), 0.075, 0.56, mats["walnut"], segs=20, parent=b)
    add_cyl(f"Booth_{idx}_TableFoot", (0.0, ty, 0.12), 0.24, 0.05, mats["brass_dark"], segs=24, parent=b)

    add_cyl(f"Booth_{idx}_LampBase", (0.0, ty + 0.08, 0.73), 0.045, 0.05, mats["brass"], segs=16, parent=b)
    add_cone(f"Booth_{idx}_LampShade", (0.0, ty + 0.08, 0.83), 0.085, 0.060, 0.11, mats["lamp_amber"], segs=18, parent=b)
    tlt = bpy.data.lights.new(f"Booth_{idx}_TableLight", type='POINT')
    tlt.energy = 24.0
    tlt.color = (1.0, 0.74, 0.36)
    tlt.shadow_soft_size = 0.15
    tlt_obj = bpy.data.objects.new(f"Booth_{idx}_TableLight", tlt)
    tlt_obj.location = (0.0, ty + 0.08, 0.86)
    tlt_obj.parent = b
    bpy.context.collection.objects.link(tlt_obj)

    for g_i, (gx, gy) in enumerate(((-0.28, ty - 0.06), (0.20, ty - 0.08), (0.30, ty + 0.10))):
        add_cyl(f"Booth_{idx}_GlassFoot_{g_i}", (gx, gy, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=10, parent=b)
        add_cyl(f"Booth_{idx}_GlassStem_{g_i}", (gx, gy, 0.74), 0.005, 0.065, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"Booth_{idx}_GlassBowl_{g_i}", (gx, gy, 0.795), 0.010, 0.024, 0.055, mats["bottle_clear"], segs=12, parent=b)
    for p_i, (px_t, py_t) in enumerate(((-0.18, ty - 0.14), (0.14, ty - 0.12))):
        add_cyl(f"Booth_{idx}_Plate_{p_i}", (px_t, py_t, 0.71), 0.075, 0.012, mats["ivory"], segs=16, parent=b)
    add_box(f"Booth_{idx}_MenuTray", (-0.36, ty - 0.14, 0.715), (0.16, 0.12, 0.02), mats["walnut_dark"], bevel=0.003, parent=b)
    add_cyl(f"Booth_{idx}_IceBucket", (-0.34, ty + 0.12, 0.76), 0.052, 0.11, mats["brass"], segs=16, parent=b)
    add_cyl(f"Booth_{idx}_IceBottle", (-0.34, ty + 0.12, 0.85), 0.018, 0.09, mats["bottle_green"], segs=10, parent=b)

    px, py = -bw * 0.5 - 0.25, -bd * 0.5 + 0.16
    add_box(f"Booth_{idx}_PillarPlinth", (px, py, 0.04), (0.46, 0.46, 0.08), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"Booth_{idx}_PillarBase", (px, py, 0.11), (0.38, 0.38, 0.08), mats["travertine"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCol", (px, py, 0.60), (0.28, 0.28, 0.90), mats["travertine"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCap", (px, py, 1.08), (0.36, 0.36, 0.07), mats["travertine"], bevel=0.012, parent=b)
    add_cyl(f"Booth_{idx}_GlobeCollar", (px, py, 1.14), 0.075, 0.05, mats["brass"], segs=16, parent=b)
    plt = bpy.data.lights.new(f"Booth_{idx}_GlobeLight", type='POINT')
    plt.energy = 18.0
    plt.color = (1.0, 0.76, 0.44)
    if THEME == "sakura":
        add_cyl(f"Booth_{idx}_ShojiBot", (px, py, 1.18), 0.135, 0.03, mats["walnut_dark"], segs=20, parent=b)
        add_cyl(f"Booth_{idx}_ShojiBody", (px, py, 1.35), 0.125, 0.32, mats["sakura_shoji_glow"], segs=24, parent=b)
        add_cyl(f"Booth_{idx}_ShojiTop", (px, py, 1.52), 0.138, 0.03, mats["walnut_dark"], segs=20, parent=b)
        add_cone(f"Booth_{idx}_GlobeFinial", (px, py, 1.56), 0.03, 0.004, 0.05, mats["brass"], segs=12, parent=b)
        plt.color = (1.0, 0.74, 0.80)
    elif THEME == "roppongi":
        is_cyan = idx in (1, 3)
        add_sphere(f"Booth_{idx}_FiligreeGlobe", (px, py, 1.31), 0.17, mats["neon_cyan"] if is_cyan else mats["neon_magenta"], segs=24, rings=14, parent=b)
        plt.color = (0.14, 0.88, 1.0) if is_cyan else (1.0, 0.22, 0.84)
    else:
        add_sphere(f"Booth_{idx}_FiligreeGlobe", (px, py, 1.31), 0.17, mats["filigree_globe"], segs=24, rings=14, parent=b)
        add_cyl(f"Booth_{idx}_GlobeBand", (px, py, 1.31), 0.174, 0.018, mats["brass"], segs=24, parent=b)
        add_cone(f"Booth_{idx}_GlobeFinial", (px, py, 1.50), 0.025, 0.004, 0.06, mats["brass"], segs=12, parent=b)
    plt.shadow_soft_size = 0.22
    plt_obj = bpy.data.objects.new(f"Booth_{idx}_GlobeLight", plt)
    plt_obj.location = (px, py, 1.32)
    plt_obj.parent = b
    bpy.context.collection.objects.link(plt_obj)

    if has_ottomans:
        for o_i, ox in enumerate((-0.44, 0.44)):
            oy = -bd * 0.5 - 0.24
            add_box(f"Booth_{idx}_OttomanBase_{o_i}", (ox, oy, 0.06), (0.42, 0.42, 0.12), mats["walnut"], bevel=0.01, parent=b)
            add_box(f"Booth_{idx}_OttomanCushion_{o_i}", (ox, oy, 0.22), (0.44, 0.44, 0.22), v_mat, bevel=0.045, parent=b)


def setup_camera_and_render():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 56
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.view_settings.exposure = 0.25

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.045, 0.028, 0.028, 1.0)
    bg.inputs["Strength"].default_value = 0.55

    cam_data = bpy.data.cameras.new("MainCamera")
    cam_data.lens = 19.2
    cam_data.sensor_width = 36.0
    cam_obj = bpy.data.objects.new("MainCamera", cam_data)
    cam_obj.location = (0.15, -9.25, 4.45)
    direction = Vector((0.15, 0.55, 0.95)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    fill = bpy.data.lights.new("WarmRoomFill", type='AREA')
    fill.energy = 380.0
    fill.color = (1.0, 0.84, 0.66)
    fill.size = 9.5
    fill_obj = bpy.data.objects.new("WarmRoomFill", fill)
    fill_obj.location = (-0.25, -3.5, 4.25)
    fill_obj.rotation_euler = (math.radians(32), 0, 0)
    bpy.context.collection.objects.link(fill_obj)


    fill_left = bpy.data.lights.new("LeftWingFill", type='AREA')
    fill_left.energy = 110.0
    fill_left.color = (1.0, 0.84, 0.66)
    fill_left.size = 6.5
    fill_left_obj = bpy.data.objects.new("LeftWingFill", fill_left)
    fill_left_obj.location = (-9.5, 0.5, 3.6)
    fill_left_obj.rotation_euler = (math.radians(24), math.radians(-18), 0)
    bpy.context.collection.objects.link(fill_left_obj)


def get_theme_palette(theme):
    if theme == "imperial":
        return {
            "carpet_base": (0.46, 0.27, 0.06), "carpet_hi": (0.28, 0.20, 0.06),
            "velvet": (0.64, 0.42, 0.18), "pillow": (0.58, 0.36, 0.14),
            "walnut": (0.36, 0.20, 0.08), "walnut_dark": (0.22, 0.11, 0.04),
            "wall_panel": (0.90, 0.82, 0.62), "trim": (0.88, 0.68, 0.22, 1.0), "trim_em": 0.10,
            "sconce": (1.0, 0.78, 0.32, 1.0), "bar_glow": (0.95, 0.64, 0.14, 1.0),
            "fill": (1.0, 0.88, 0.64), "plinth_carpet": (0.76, 0.60, 0.32),
        }
    elif theme == "roppongi":
        return {
            "carpet_base": (0.03, 0.04, 0.09), "carpet_hi": (0.04, 0.08, 0.18),
            "velvet": (0.07, 0.08, 0.12), "pillow": (0.10, 0.64, 0.88),
            "walnut": (0.05, 0.06, 0.09), "walnut_dark": (0.025, 0.03, 0.05),
            "wall_panel": (0.03, 0.035, 0.055), "trim": (0.06, 0.84, 1.0, 1.0), "trim_em": 0.85,
            "sconce": (0.10, 0.86, 1.0, 1.0), "bar_glow": (0.84, 0.12, 0.92, 1.0),
            "fill": (0.74, 0.84, 1.0), "plinth_carpet": (0.06, 0.08, 0.14),
        }
    elif theme == "sakura":
        return {
            "carpet_base": (0.24, 0.06, 0.14), "carpet_hi": (0.22, 0.08, 0.16),
            "velvet": (0.24, 0.06, 0.14), "pillow": (0.24, 0.06, 0.14),
            "walnut": (0.68, 0.48, 0.28), "walnut_dark": (0.46, 0.30, 0.16),
            "wall_panel": (0.94, 0.88, 0.84), "trim": (0.80, 0.60, 0.32, 1.0), "trim_em": 0.05,
            "sconce": (1.0, 0.74, 0.80, 1.0), "bar_glow": (1.0, 0.64, 0.74, 1.0),
            "fill": (1.0, 0.88, 0.90), "plinth_carpet": (0.86, 0.72, 0.74),
        }
    return {
        "carpet_base": (0.14, 0.018, 0.026), "carpet_hi": (0.22, 0.028, 0.032),
        "velvet": (0.26, 0.045, 0.068), "pillow": (0.26, 0.045, 0.068),
        "walnut": (0.20, 0.10, 0.055), "walnut_dark": (0.14, 0.07, 0.04),
        "wall_panel": (0.84, 0.77, 0.64), "trim": (0.72, 0.54, 0.24, 1.0), "trim_em": 0.0,
        "sconce": (1.0, 0.70, 0.28, 1.0), "bar_glow": (0.88, 0.48, 0.10, 1.0),
        "fill": (1.0, 0.84, 0.66), "plinth_carpet": (0.56, 0.45, 0.25),
    }


def main():
    clear_scene()
    pal = get_theme_palette(THEME)
    texs = generate_textures()
    mats = {
        "crimson_carpet": make_mat("CrimsonCarpet_Mat", base_color=(*pal["carpet_base"], 1.0), roughness=0.88, tex=texs["crimson_carpet"], tex_scale=(4.5, 4.5) if THEME == "sakura" else (4.0, 4.0), bump_strength=0.10),
        "walnut": make_mat("Walnut_Mat", base_color=(*pal["walnut"], 1.0), roughness=0.38, tex=texs["walnut"] if THEME == "classic" else None, tex_scale=(3.2, 3.2), bump_strength=0.06),
        "walnut_dark": make_mat("WalnutDark_Mat", base_color=(*pal["walnut_dark"], 1.0), roughness=0.44, tex=texs["walnut"] if THEME == "classic" else None, tex_scale=(2.5, 2.5), bump_strength=0.06),
        "cream_silk": make_mat("CreamSilk_Mat", base_color=(*pal["wall_panel"], 1.0), roughness=0.72, tex=texs["cream_silk"] if THEME in ("classic", "imperial") else None, tex_scale=(2.0, 2.0), bump_strength=0.03),
        "sakura_wall": make_mat("SakuraWall_Mat", base_color=(0.96, 0.90, 0.86, 1.0), roughness=0.68, tex=texs["sakura_panel"], tex_scale=(1.0, 1.0), bump_strength=0.02),
        "travertine": make_mat("CreamTravertine_Mat", base_color=(0.86, 0.80, 0.68, 1.0) if THEME != "roppongi" else (0.08, 0.09, 0.12, 1.0), roughness=0.40),
        "velvet": make_mat("Velvet_Mat", base_color=(*pal["velvet"], 1.0), roughness=0.72, tex=texs["velvet"] if THEME == "classic" else None, tex_scale=(2.2, 2.2), bump_strength=0.08, sheen=0.70),
        "velvet_bronze": make_mat("VelvetBronze_Mat", base_color=(0.24, 0.12, 0.05, 1.0), roughness=0.72, sheen=0.70),
        "pillow": make_mat("Pillow_Mat", base_color=(*pal["pillow"], 1.0), roughness=0.68, sheen=0.70),
        "pillow_bronze": make_mat("PillowBronze_Mat", base_color=(0.30, 0.16, 0.07, 1.0), roughness=0.68, sheen=0.70),
        "pillow_sakura": make_mat("PillowSakura_Mat", base_color=(0.94, 0.62, 0.72, 1.0), roughness=0.68, sheen=0.70),
        "gold_carpet": make_mat("PlinthCarpet_Mat", base_color=(*pal["plinth_carpet"], 1.0), roughness=0.85, tex=texs["gold_carpet"] if THEME in ("classic", "imperial") else None, tex_scale=(1.5, 1.5), bump_strength=0.10),
        "neon_cyan": make_mat("NeonCyan_Mat", base_color=(0.06, 0.90, 1.0, 1.0), roughness=0.20, emission_color=(0.06, 0.90, 1.0, 1.0), emission_strength=2.2),
        "neon_magenta": make_mat("NeonMagenta_Mat", base_color=(1.0, 0.14, 0.84, 1.0), roughness=0.20, emission_color=(1.0, 0.14, 0.84, 1.0), emission_strength=2.2),
        "bar_backlight_cyan": make_mat("BarBacklightCyan_Mat", base_color=(0.08, 0.82, 0.98, 1.0), roughness=0.40, emission_color=(0.08, 0.82, 0.98, 1.0), emission_strength=0.75),
        "bar_backlight_magenta": make_mat("BarBacklightMagenta_Mat", base_color=(0.92, 0.12, 0.82, 1.0), roughness=0.40, emission_color=(0.92, 0.12, 0.82, 1.0), emission_strength=0.75),
        "sakura_shoji_glow": make_mat("SakuraShojiGlow_Mat", base_color=(1.0, 0.82, 0.86, 1.0), roughness=0.55, emission_color=(1.0, 0.74, 0.80, 1.0), emission_strength=1.55),
        "sakura_crystal_glow": make_mat("SakuraCrystalGlow_Mat", base_color=(1.0, 0.76, 0.84, 1.0), roughness=0.25, emission_color=(1.0, 0.68, 0.78, 1.0), emission_strength=1.80),
        "marble": make_mat("NeroMarble_Mat", roughness=0.18, tex=texs["marble"], tex_scale=(1.0, 1.0), bump_strength=0.02),
        "filigree_globe": make_mat("FiligreeGlobe_Mat", roughness=0.25, tex=texs["stained"] if THEME == "classic" else texs["filigree"], tex_scale=(1.0, 1.0),
                                   emission_color=pal["sconce"], emission_strength=1.35 if THEME == "classic" else 1.55),
        "brass": make_mat("TrimAccent_Mat", base_color=pal["trim"], roughness=0.28, metallic=0.88 if pal["trim_em"] == 0.0 else 0.35,
                          emission_color=pal["trim"], emission_strength=pal["trim_em"]),
        "brass_dark": make_mat("AgedBrass_Mat", base_color=(0.45, 0.32, 0.14, 1.0) if THEME != "roppongi" else (0.12, 0.14, 0.18, 1.0), roughness=0.36, metallic=0.85),
        "sconce_glow": make_mat("SconceGlow_Mat", base_color=pal["sconce"], roughness=0.30,
                                emission_color=pal["sconce"], emission_strength=1.25),
        "lamp_amber": make_mat("LampAmber_Mat", base_color=pal["sconce"], roughness=0.30,
                               emission_color=pal["sconce"], emission_strength=1.80),
        "bar_backlight": make_mat("BarBacklight_Mat", base_color=pal["bar_glow"], roughness=0.45,
                                  emission_color=pal["bar_glow"], emission_strength=0.45),
        "koi_water_glow": make_mat("KoiWaterGlow_Mat", base_color=(0.14, 0.65, 0.82, 1.0), roughness=0.30,
                                   tex=texs["koi_water"], tex_scale=(1.0, 1.0),
                                   emission_color=(0.16, 0.68, 0.86, 1.0), emission_strength=1.35),
        "aquarium_glass": make_mat("AquariumGlass_Mat", base_color=(0.84, 0.96, 1.0, 1.0), roughness=0.04, transmission=0.90, coat=0.8),
        "koi_orange": make_mat("KoiOrange_Mat", base_color=(0.98, 0.38, 0.08, 1.0), roughness=0.25,
                               emission_color=(0.98, 0.38, 0.08, 1.0), emission_strength=0.65),
        "koi_white": make_mat("KoiWhite_Mat", base_color=(0.98, 0.96, 0.92, 1.0), roughness=0.25,
                              emission_color=(0.98, 0.96, 0.92, 1.0), emission_strength=0.50),
        "koi_gold": make_mat("KoiGold_Mat", base_color=(0.98, 0.72, 0.12, 1.0), roughness=0.25,
                             emission_color=(0.98, 0.72, 0.12, 1.0), emission_strength=0.65),
        "orchid_stem": make_mat("OrchidStem_Mat", base_color=(0.20, 0.56, 0.24, 1.0), roughness=0.38),
        "orchid_center": make_mat("OrchidCenter_Mat", base_color=(0.88, 0.42, 0.56, 1.0), roughness=0.35),
        "disco_mirror": make_mat("DiscoMirror_Mat", base_color=(0.90, 0.92, 0.96, 1.0), roughness=0.14, metallic=0.92,
                                 tex=texs["disco"], tex_scale=(2.0, 2.0), bump_strength=0.18,
                                 emission_color=(1.0, 0.92, 0.78, 1.0), emission_strength=0.40),
        "champagne_liquid": make_mat("ChampagneLiquid_Mat", base_color=(0.96, 0.78, 0.32, 1.0), roughness=0.10,
                                     emission_color=(1.0, 0.82, 0.36, 1.0), emission_strength=1.65),
        "ceiling": make_mat("Ceiling_Mat", base_color=(0.09, 0.05, 0.04, 1.0), roughness=0.85),
        "ivory": make_mat("Ivory_Mat", base_color=(0.92, 0.90, 0.84, 1.0), roughness=0.25),
        "ebony": make_mat("PianoEbony_Mat", base_color=(0.03, 0.03, 0.035, 1.0), roughness=0.14, coat=0.75),
        "glass_dark": make_mat("GlassDark_Mat", base_color=(0.12, 0.14, 0.16, 1.0), roughness=0.12, metallic=0.2),
        "crystal_glass": make_mat("CrystalGlass_Mat", base_color=(0.96, 0.94, 0.88, 1.0), roughness=0.06, transmission=0.85, coat=0.75),
        "crystal_glow": make_mat("CrystalGlow_Mat", base_color=(1.0, 0.86, 0.56, 1.0), roughness=0.25,
                                 emission_color=(1.0, 0.84, 0.50, 1.0), emission_strength=1.80),
        "bottle_amber": make_mat("BottleAmber_Mat", base_color=(0.74, 0.34, 0.06, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_green": make_mat("BottleGreen_Mat", base_color=(0.10, 0.42, 0.14, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_ruby": make_mat("BottleRuby_Mat", base_color=(0.68, 0.08, 0.10, 1.0), roughness=0.05, metallic=0.02, transmission=0.76, coat=0.75),
        "bottle_clear": make_mat("BottleClear_Mat", base_color=(0.84, 0.92, 0.98, 1.0), roughness=0.04, metallic=0.05, transmission=0.86, coat=0.80),
    }

    build_room(mats)
    build_chandeliers_and_disco(mats)
    build_grand_piano_stage(mats)
    build_champagne_fountain(mats)
    build_orchid_urn(mats)
    build_koi_bar(mats)

    # 2 Curved Left Booths: 100% straight facing (-Y), 3.12m inner span matching Unity Booth_Sofa_Corner
    build_curved_booth(1, (-6.15, -1.75, 0.0), 0.0, mats)
    build_curved_booth(2, (-5.90, 1.15, 0.28), 0.0, mats)

    # 4 Straight Booths (2x2 grid, 3.25m x 2.25m matching Unity VelvetSofa3D customer footprint!)
    build_straight_booth(1, (-1.15, -1.75, 0.0), True, mats)
    build_straight_booth(2, (3.05, -1.75, 0.0), True, mats)
    build_straight_booth(3, (-1.05, 1.05, 0.28), False, mats)
    build_straight_booth(4, (3.05, 1.05, 0.28), False, mats)

    setup_camera_and_render()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.context.scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format='GLB', export_texcoords=True, export_normals=True)
    print(f"DONE 6-BOOTH UPGRADED: {RENDER_PATH} and {GLB_PATH}")


if __name__ == "__main__":
    main()
