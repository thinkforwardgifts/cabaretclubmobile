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
TEX_DIR = os.path.join(SCRATCH_DIR, f"textures_4booth_up_{THEME}")
os.makedirs(TEX_DIR, exist_ok=True)

BLEND_PATH = os.path.join(SCRATCH_DIR, f"club_4booth_upgraded_{THEME}.blend")
GLB_PATH = os.path.join(SCRATCH_DIR, f"club_4booth_upgraded_{THEME}.glb")
RENDER_PATH = os.path.join(OUT_DIR, f"blender_4booth_upgraded_{THEME}_render.png")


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
    rng = np.random.default_rng(404)

    # 1. Theme-appropriate damask floor/carpet texture (1024x1024)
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
        carpet_img = bpy.data.images.load(r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\cabaret_carpet_sakura.png")
        carpet_img.pack()
    else:
        carpet_img = save_np_image("theme_carpet", np.stack([cr, cg, cb, np.ones_like(cr)], axis=-1))

    sakura_panel_img = None
    if THEME == "sakura":
        sakura_panel_img = bpy.data.images.load(r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\sakura_wall_panel.png")
        sakura_panel_img.pack()

    # 2. Hardwood planks for classic perimeter (512x512)
    w2, h2 = 512, 512
    y2, x2 = np.mgrid[0:h2, 0:w2]
    plank_h = 64
    p_row = (y2 // plank_h).astype(int)
    p_hash = ((p_row * 37) % 11) / 11.0
    seam_y = ((y2 % plank_h) < 3)
    seam_x = (((x2 + p_row * 170) % 256) < 2)
    grain = np.sin((y2 + 5.0 * np.sin(x2 * 0.035)) * 0.50) * 0.024 + (rng.random((h2, w2)) - 0.5) * 0.02
    pr = np.clip(0.28 + 0.07 * p_hash + grain, 0.08, 0.55)
    pg = np.clip(0.16 + 0.04 * p_hash + grain * 0.6, 0.04, 0.38)
    pb = np.clip(0.08 + 0.02 * p_hash + grain * 0.4, 0.02, 0.22)
    pr[seam_y | seam_x] *= 0.35
    pg[seam_y | seam_x] *= 0.35
    pb[seam_y | seam_x] *= 0.35
    wood_planks = save_np_image("wood_planks", np.stack([pr, pg, pb, np.ones_like(pr)], axis=-1))

    # 3. Walnut wood (512x512)
    wg = np.sin((y2 + 4.0 * np.sin(x2 * 0.04)) * 0.55) * 0.022 + np.sin(y2 * 0.22) * 0.014 + (rng.random((h2, w2)) - 0.5) * 0.015
    walnut_tex = save_np_image("walnut_wood", np.stack([
        np.clip(0.20 + wg, 0.04, 0.55),
        np.clip(0.10 + wg * 0.60, 0.02, 0.40),
        np.clip(0.055 + wg * 0.35, 0.01, 0.30),
        np.ones_like(wg)
    ], axis=-1))

    # 4. Cream-ivory silk wall panel (512x512)
    weave_w = (np.sin(x2 * 1.1) * np.sin(y2 * 1.1)) * 0.008 + (rng.random((h2, w2)) - 0.5) * 0.015
    cream_silk = save_np_image("cream_silk", np.stack([
        np.clip(0.84 + weave_w, 0.65, 0.96),
        np.clip(0.77 + weave_w, 0.58, 0.92),
        np.clip(0.64 + weave_w, 0.48, 0.85),
        np.ones_like(weave_w)
    ], axis=-1))

    # 5. Deep burgundy velvet (512x512)
    weave = (np.sin(x2 * 1.4) * np.sin(y2 * 1.4)) * 0.012 + (rng.random((h2, w2)) - 0.5) * 0.025
    velvet_tex = save_np_image("burgundy_velvet", np.stack([
        np.clip(0.26 + weave, 0.05, 0.60),
        np.clip(0.045 + weave * 0.30, 0.01, 0.25),
        np.clip(0.068 + weave * 0.35, 0.02, 0.30),
        np.ones_like(weave)
    ], axis=-1))

    # 6. Warm cream-gold plinth carpet (512x512)
    pile2 = (rng.random((h2, w2)) - 0.5) * 0.025
    gold_carpet = save_np_image("gold_carpet", np.stack([
        np.clip(0.56 + pile2, 0.30, 0.80),
        np.clip(0.45 + pile2 * 0.8, 0.22, 0.70),
        np.clip(0.25 + pile2 * 0.5, 0.12, 0.45),
        np.ones_like(pile2)
    ], axis=-1))

    # 7. Nero Marquina dark marble (512x512)
    vein1 = np.abs(np.sin(x2 * 0.022 + y2 * 0.018 + 2.5 * np.sin(x2 * 0.015 - y2 * 0.02)))
    vein = np.power(np.clip(1.0 - vein1 * 4.5, 0.0, 1.0), 3.0)
    marble_tex = save_np_image("nero_marble", np.stack([
        np.clip(0.055 + 0.44 * vein, 0.02, 0.85),
        np.clip(0.055 + 0.38 * vein, 0.02, 0.80),
        np.clip(0.060 + 0.26 * vein, 0.02, 0.70),
        np.ones_like(vein)
    ], axis=-1))

    # 8. Open-cage bronze lattice over glowing amber core (256x256)
    w3, h3 = 256, 256
    y3, x3 = np.mgrid[0:h3, 0:w3]
    lead = ((x3 % 16) < 3) | ((y3 % 16) < 3)
    col = np.zeros((h3, w3, 3))
    col[:, :] = [1.0, 0.72, 0.30]
    col[lead] = [0.08, 0.05, 0.02]
    filigree_tex = save_np_image("filigree_globe", np.concatenate([col, np.ones((h3, w3, 1))], axis=-1))

    # 8b. Jewel-toned Tiffany Stained-Glass Mosaic for Velvet/Classic globes (256x256)
    gx_s, gy_s = (x3 // 16).astype(int), (y3 // 16).astype(int)
    lead_s = ((x3 % 16) < 2) | ((y3 % 16) < 2)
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

    # 9. Disco tiles (256x256)
    tile = 16
    gx_d, gy_d = (x3 // tile).astype(int), (y3 // tile).astype(int)
    grout = ((x3 % tile) < 2) | ((y3 % tile) < 2)
    sparkle = ((gx_d * 17 + gy_d * 31) % 7) / 6.0
    d_col = np.stack([0.65 + 0.35 * sparkle, 0.62 + 0.34 * sparkle, 0.58 + 0.32 * sparkle], axis=-1)
    d_col[grout] = [0.12, 0.10, 0.10]
    disco_tex = save_np_image("disco_tiles", np.concatenate([d_col, np.ones((h3, w3, 1))], axis=-1))

    # 10. Koi aquarium water backdrop (512x256)
    w4, h4 = 512, 256
    y4, x4 = np.mgrid[0:h4, 0:w4]
    grad = y4 / float(h4)
    caustic = 0.08 * np.sin(x4 * 0.06 + y4 * 0.04) * np.cos(x4 * 0.04 - y4 * 0.07)
    koi_water = save_np_image("koi_water", np.stack([
        np.clip(0.06 + 0.10 * grad + caustic, 0.02, 0.35),
        np.clip(0.36 + 0.32 * grad + caustic, 0.15, 0.85),
        np.clip(0.55 + 0.34 * grad + caustic, 0.25, 0.96),
        np.ones_like(grad)
    ], axis=-1))

    return {
        "crimson_carpet": carpet_img,
        "sakura_panel": sakura_panel_img,
        "wood_planks": wood_planks,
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
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
    if "Transmission Weight" in bsdf.inputs and transmission > 0.0:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if "Coat Weight" in bsdf.inputs and coat > 0.0:
        bsdf.inputs["Coat Weight"].default_value = coat

    if tex is not None:
        tc = nt.nodes.new("ShaderNodeTexCoord")
        mp = nt.nodes.new("ShaderNodeMapping")
        mp.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        ti = nt.nodes.new("ShaderNodeTexImage")
        ti.image = tex
        nt.links.new(tc.outputs["UV"], mp.inputs["Vector"])
        nt.links.new(mp.outputs["Vector"], ti.inputs["Vector"])
        nt.links.new(ti.outputs["Color"], bsdf.inputs["Base Color"])
        if bump_strength > 0.0:
            bmp = nt.nodes.new("ShaderNodeBump")
            bmp.inputs["Strength"].default_value = bump_strength
            bmp.inputs["Distance"].default_value = 0.02
            nt.links.new(ti.outputs["Color"], bmp.inputs["Height"])
            nt.links.new(bmp.outputs["Normal"], bsdf.inputs["Normal"])

    if emission_color is not None and emission_strength > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = emission_color
            bsdf.inputs["Emission Strength"].default_value = emission_strength
        if tex is not None and ("filigree" in tex.name.lower() or "stained" in tex.name.lower()):
            nt.links.new(ti.outputs["Color"], bsdf.inputs["Emission Color"])

    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return mat


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def set_smooth(obj):
    if obj.type != 'MESH':
        return
    for p in obj.data.polygons:
        p.use_smooth = True


def add_box(name, loc, size, mat, bevel=0.008, rot=(0, 0, 0), parent=None):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts[:])
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co
            if abs(n.z) > 0.7:
                loop[uv_layer].uv = (co.x * 0.25 + 0.5, co.y * 0.25 + 0.5)
            elif abs(n.y) > 0.7:
                loop[uv_layer].uv = (co.x * 0.25 + 0.5, co.z * 0.25 + 0.5)
            else:
                loop[uv_layer].uv = (co.y * 0.25 + 0.5, co.z * 0.25 + 0.5)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if bevel > 0.0:
        bev = obj.modifiers.new("Bevel", 'BEVEL')
        bev.width = bevel
        bev.segments = 2
        bev.limit_method = 'ANGLE'
    set_smooth(obj)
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


def add_throw_pillow(name, loc, rot, mat, trim_mat, parent):
    add_box(name, loc, (0.34, 0.12, 0.34), mat, bevel=0.042, rot=rot, parent=parent)
    add_box(f"{name}_Piping", loc, (0.355, 0.04, 0.355), trim_mat, bevel=0.015, rot=rot, parent=parent)


def build_room(mats):
    room = bpy.data.objects.new("Room_4Booth_Upgraded", None)
    bpy.context.collection.objects.link(room)

    floor_mat = mats["wood_planks"] if THEME == "classic" else mats["crimson_carpet"]
    add_box("Floor_Main", (0.0, -1.8, -0.05), (12.8, 14.2, 0.10), floor_mat, bevel=0.0, parent=room)
    if THEME == "classic":
        add_box("Floor_CenterRug", (0.0, -0.35, 0.008), (9.40, 6.20, 0.016), mats["crimson_carpet"], bevel=0.004, parent=room)
        add_box("Floor_RugBorder", (0.0, -0.35, 0.006), (9.54, 6.34, 0.012), mats["brass_dark"], bevel=0.004, parent=room)

    ry = -3.85
    if THEME in ("imperial", "sakura"):
        add_box("Runner_CreamCenter", (0.0, ry, 0.006), (12.0, 0.74, 0.010), mats["travertine"], bevel=0.002, parent=room)
    elif THEME == "roppongi":
        add_box("Runner_DarkCenter", (0.0, ry, 0.006), (12.0, 0.74, 0.010), mats["walnut_dark"], bevel=0.002, parent=room)
    add_box("Runner_BorderTop", (0.0, ry + 0.44, 0.008), (12.0, 0.10, 0.012), mats["travertine"] if THEME != "roppongi" else mats["neon_cyan"], bevel=0.003, parent=room)
    add_box("Runner_BorderBot", (0.0, ry - 0.44, 0.008), (12.0, 0.10, 0.012), mats["travertine"] if THEME != "roppongi" else mats["neon_magenta"], bevel=0.003, parent=room)
    for m_i, mx in enumerate((-4.2, -2.1, 0.0, 2.1, 4.2)):
        med_rim = mats["travertine"] if THEME != "roppongi" else (mats["neon_cyan"] if m_i % 2 == 0 else mats["neon_magenta"])
        med_star = mats["brass"] if THEME != "roppongi" else (mats["neon_magenta"] if m_i % 2 == 0 else mats["neon_cyan"])
        add_cyl(f"Runner_MedOuter_{mx}", (mx, ry, 0.009), 0.24, 0.012, med_rim, segs=24, parent=room)
        add_cyl(f"Runner_MedRing_{mx}", (mx, ry, 0.010), 0.18, 0.012, mats["crimson_carpet"], segs=20, parent=room)
        add_box(f"Runner_MedStar_{mx}", (mx, ry, 0.012), (0.17, 0.17, 0.012), med_star, bevel=0.002, rot=(0, 0, math.radians(45)), parent=room)

    add_box("Ceiling_Dark", (0.0, -1.8, 4.60), (13.0, 14.4, 0.12), mats["ceiling"], bevel=0.0, parent=room)
    add_box("Wall_Back_Base", (0.0, 4.95, 2.30), (12.8, 0.12, 4.60), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Left_Base", (-6.20, -1.8, 2.30), (0.12, 14.2, 4.60), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Right_Base", (6.20, -1.8, 2.30), (0.12, 14.2, 4.60), mats["walnut_dark"], bevel=0.0, parent=room)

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

    build_wainscot_wall("Wainscot_Left", (-6.14, -8.4), (-6.14, 4.88), (1, 0, 0), 17, math.pi / 2)
    build_wainscot_wall("Wainscot_BackL", (-6.10, 4.89), (-1.75, 4.89), (0, -1, 0), 6, 0.0)
    build_wainscot_wall("Wainscot_BackR", (3.45, 4.89), (6.10, 4.89), (0, -1, 0), 4, 0.0)
    build_wainscot_wall("Wainscot_Right", (6.14, 4.88), (6.14, -8.4), (-1, 0, 0), 17, -math.pi / 2)

    wall_inner_mat = mats["sakura_wall"] if THEME == "sakura" else mats["cream_silk"]
    for pi, px in enumerate((-4.85, -2.75)):
        add_box(f"BackPanel_Cream_{pi}", (px, 4.87, 2.95), (1.72, 0.04, 3.00), mats["cream_silk"], bevel=0.006, parent=room)
        add_box(f"BackPanel_Frame_{pi}", (px, 4.855, 2.95), (1.54, 0.02, 2.82), mats["brass"], bevel=0.004, parent=room)
        add_box(f"BackPanel_Inner_{pi}", (px, 4.845, 2.95), (1.46, 0.02, 2.74), wall_inner_mat, bevel=0.004, parent=room)
        if THEME == "roppongi":
            for dz in (2.15, 2.95, 3.75):
                d_s = 0.22
                off = d_s * 0.5
                add_box(f"BackPanel_NeonTL_{pi}_{dz}", (px - off * 0.707, 4.825, dz + off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
                add_box(f"BackPanel_NeonTR_{pi}_{dz}", (px + off * 0.707, 4.825, dz + off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackPanel_NeonBL_{pi}_{dz}", (px - off * 0.707, 4.825, dz - off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackPanel_NeonBR_{pi}_{dz}", (px + off * 0.707, 4.825, dz - off * 0.707), (d_s, 0.022, 0.024), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
        elif THEME != "sakura":
            for dz in (2.15, 2.95, 3.75):
                add_box(f"BackPanel_Diamond_{pi}_{dz}", (px, 4.83, dz), (0.34, 0.02, 0.34), mats["brass"], bevel=0.004, rot=(0, math.radians(45), 0), parent=room)

    for px in (-3.80, -1.78, 3.55, 5.95):
        add_box(f"Pilaster_Back_{px}", (px, 4.82, 2.95), (0.32, 0.14, 3.20), mats["walnut_dark"], bevel=0.01, parent=room)
        add_box(f"Pilaster_GoldL_{px}", (px - 0.10, 4.745, 2.95), (0.022, 0.02, 3.00), mats["brass"], bevel=0.0, parent=room)
        add_box(f"Pilaster_GoldR_{px}", (px + 0.10, 4.745, 2.95), (0.022, 0.02, 3.00), mats["brass"], bevel=0.0, parent=room)

    add_box("BackPanel_RightDoorFrame", (4.85, 4.87, 3.55), (1.70, 0.04, 1.75), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("BackPanel_RightDoorTrim", (4.85, 4.855, 3.55), (1.54, 0.02, 1.58), mats["brass"], bevel=0.004, parent=room)
    add_box("BackPanel_RightDoorInner", (4.85, 4.845, 3.55), (1.46, 0.02, 1.50), wall_inner_mat, bevel=0.004, parent=room)

    sd_x, sd_y = 4.85, 4.85
    add_box("StaffDoor_JambL", (sd_x - 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_JambR", (sd_x + 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Header", (sd_x, sd_y - 0.02, 2.26), (0.98, 0.10, 0.09), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Leaf", (sd_x, sd_y - 0.01, 1.12), (0.82, 0.06, 2.20), mats["walnut_dark"], bevel=0.008, parent=room)
    add_cyl("StaffDoor_PortholeRim", (sd_x, sd_y - 0.05, 1.52), 0.13, 0.04, mats["brass"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("StaffDoor_PortholeGlass", (sd_x, sd_y - 0.055, 1.52), 0.10, 0.04, mats["glass_dark"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)

    dd_x, dd_y = 6.08, -0.55
    add_box("Foyer_WallCream", (6.12, dd_y, 2.90), (0.04, 2.20, 2.75), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("Foyer_WallFrame", (6.10, dd_y, 2.90), (0.02, 2.02, 2.55), mats["brass"], bevel=0.004, parent=room)
    add_box("Foyer_WallInner", (6.09, dd_y, 2.90), (0.02, 1.92, 2.46), wall_inner_mat, bevel=0.004, parent=room)
    add_box("EntranceDoor_JambL", (dd_x - 0.02, dd_y - 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_JambR", (dd_x - 0.02, dd_y + 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_Header", (dd_x - 0.02, dd_y, 2.60), (0.12, 1.86, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafL", (dd_x - 0.01, dd_y - 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafR", (dd_x - 0.01, dd_y + 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    for dy_off in (-0.42, 0.42):
        add_box(f"EntranceDoor_PanelTop_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 1.78), (0.03, 0.56, 0.92), mats["walnut"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBot_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 0.68), (0.03, 0.56, 0.82), mats["walnut"], bevel=0.006, parent=room)
    add_cyl("EntranceDoor_HandleL", (dd_x - 0.07, dd_y - 0.08, 1.12), 0.020, 0.58, mats["brass"], parent=room)
    add_cyl("EntranceDoor_HandleR", (dd_x - 0.07, dd_y + 0.08, 1.12), 0.020, 0.58, mats["brass"], parent=room)

    pod_x, pod_y = 5.45, -2.15
    add_box("HostessPodium_Base", (pod_x, pod_y, 0.05), (0.64, 0.58, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("HostessPodium_Body", (pod_x, pod_y, 0.56), (0.56, 0.50, 0.94), mats["walnut"], bevel=0.012, parent=room)
    add_box("HostessPodium_Panel", (pod_x - 0.27, pod_y, 0.56), (0.03, 0.34, 0.68), mats["brass"], bevel=0.006, parent=room)
    add_box("HostessPodium_Top", (pod_x, pod_y, 1.06), (0.62, 0.56, 0.06), mats["travertine"], bevel=0.012, parent=room)
    add_cyl("HostessPodium_LampBase", (pod_x, pod_y, 1.12), 0.04, 0.05, mats["brass"], segs=12, parent=room)
    add_cone("HostessPodium_LampShade", (pod_x, pod_y, 1.22), 0.08, 0.05, 0.11, mats["lamp_amber"], segs=14, parent=room)
    add_cyl("Stanchion_Base", (5.25, -1.25, 0.02), 0.14, 0.04, mats["brass"], segs=18, parent=room)
    add_cyl("Stanchion_Post", (5.25, -1.25, 0.50), 0.022, 0.92, mats["brass"], segs=12, parent=room)
    add_sphere("Stanchion_Finial", (5.25, -1.25, 0.98), 0.04, mats["brass"], segs=12, rings=8, parent=room)

    sconce_specs = [
        ((-5.98, -1.6, 2.05), (0, 0, -math.pi / 2), (1, 0, 0)),
        ((-5.98, 0.8, 2.05), (0, 0, -math.pi / 2), (1, 0, 0)),
        ((-3.80, 4.72, 2.15), (0, 0, math.pi), (0, -1, 0)),
        ((5.98, 1.15, 2.05), (0, 0, math.pi / 2), (-1, 0, 0)),
    ]
    for idx, (pos, rot, nrm) in enumerate(sconce_specs):
        px, py, pz = pos
        nx, ny, nz = nrm
        add_cyl(f"Sconce_{idx}_Plate", (px, py, pz), 0.075, 0.03, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cyl(f"Sconce_{idx}_Arm", (px + nx * 0.09, py + ny * 0.09, pz - 0.02), 0.014, 0.16, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cone(f"Sconce_{idx}_Shade", (px + nx * 0.14, py + ny * 0.14, pz + 0.08), 0.055, 0.095, 0.19, mats["sconce_glow"], segs=20, parent=room)
        lt = bpy.data.lights.new(f"SconceLight_{idx}", type='POINT')
        lt.energy = 42.0
        lt.color = (1.0, 0.74, 0.42) if THEME != "roppongi" else (0.20, 0.85, 1.0)
        lt.shadow_soft_size = 0.22
        lt_obj = bpy.data.objects.new(f"SconceLight_{idx}", lt)
        lt_obj.location = (px + nx * 0.24, py + ny * 0.24, pz + 0.12)
        lt_obj.parent = room
        bpy.context.collection.objects.link(lt_obj)

    return room


def build_chandeliers_and_disco(mats):
    grp = bpy.data.objects.new("Ceiling_Chandeliers_Disco", None)
    bpy.context.collection.objects.link(grp)
    for i, (cx, cy, cz) in enumerate(((-3.20, 1.55, 3.65), (-1.05, 1.55, 3.65), (1.15, 1.55, 3.65), (3.30, 1.55, 3.65))):
        sc = 0.88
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
        add_cyl(f"Chand_{i}_Stem", (cx, cy, cz + 0.45), 0.020, 0.90, mats["brass"], segs=10, parent=grp)
        add_cyl(f"Chand_{i}_Ring1", (cx, cy, cz + 0.02), 0.54 * sc, 0.032, mats["brass"], segs=20, parent=grp)
        add_cyl(f"Chand_{i}_Ring2", (cx, cy, cz - 0.18), 0.34 * sc, 0.032, mats["brass"], segs=16, parent=grp)
        for c_i in range(10):
            ang = c_i * (2 * math.pi / 10)
            ca, sa = math.cos(ang), math.sin(ang)
            add_box(f"Chand_{i}_Arm_{c_i}", (cx + ca * 0.29 * sc, cy + sa * 0.29 * sc, cz + 0.02), (0.50 * sc, 0.016, 0.020), mats["brass"], bevel=0.002, rot=(0, 0, ang), parent=grp)
            add_sphere(f"Chand_{i}_Bulb_{c_i}", (cx + ca * 0.52 * sc, cy + sa * 0.52 * sc, cz + 0.09), 0.036 * sc, c_bulb, segs=10, rings=6, parent=grp)
            add_cone(f"Chand_{i}_Drop_{c_i}", (cx + ca * 0.48 * sc, cy + sa * 0.48 * sc, cz - 0.11), 0.024 * sc, 0.004, 0.20 * sc, mats["crystal_glass"], segs=6, rot=(math.pi, 0, 0), parent=grp)
        add_cone(f"Chand_{i}_Finial", (cx, cy, cz - 0.42), 0.045 * sc, 0.005, 0.15 * sc, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        add_sphere(f"Chand_{i}_CoreGlow", (cx, cy, cz - 0.09), 0.11 * sc, c_glow, segs=12, rings=8, scale=(1.2, 1.2, 0.8), parent=grp)
        lt = bpy.data.lights.new(f"ChandLight_{i}", type='POINT')
        lt.energy = 75.0
        lt.color = c_lt_col
        lt.shadow_soft_size = 0.50
        lt_obj = bpy.data.objects.new(f"ChandLight_{i}", lt)
        lt_obj.location = (cx, cy, cz - 0.15)
        lt_obj.parent = grp
        bpy.context.collection.objects.link(lt_obj)

    add_cyl("DiscoBall_Rod", (0.0, -0.35, 4.25), 0.018, 0.65, mats["brass"], segs=10, parent=grp)
    add_sphere("DiscoBall_Sphere", (0.0, -0.35, 3.72), 0.30, mats["disco_mirror"], segs=24, rings=14, parent=grp)


def build_grand_piano_stage(mats):
    g = bpy.data.objects.new("GrandPiano_Stage", None)
    bpy.context.collection.objects.link(g)
    g.location = (-4.55, 3.25, 0.0)
    g.rotation_euler = (0.0, 0.0, math.radians(-30.0))

    add_box("Stage_Step1", (0.0, 0.0, 0.09), (2.45, 1.85, 0.18), mats["travertine"], bevel=0.015, parent=g)
    add_box("Stage_Step1Gold", (0.0, -0.91, 0.17), (2.47, 0.04, 0.025), mats["brass"], bevel=0.004, parent=g)
    add_box("Stage_Step2", (0.0, 0.08, 0.25), (2.10, 1.55, 0.16), mats["travertine"], bevel=0.015, parent=g)
    add_box("Stage_Step2Gold", (0.0, -0.68, 0.32), (2.12, 0.04, 0.025), mats["brass"], bevel=0.004, parent=g)

    pz = 0.33
    add_box("GrandPiano_Body", (0.0, 0.05, pz + 0.64), (1.16, 1.10, 0.20), mats["ebony"], bevel=0.025, parent=g)
    add_cyl("GrandPiano_TailCurve", (-0.18, 0.42, pz + 0.64), 0.48, 0.20, mats["ebony"], segs=24, parent=g)
    add_box("GrandPiano_Keybed", (0.0, -0.48, pz + 0.56), (1.16, 0.32, 0.08), mats["ebony"], bevel=0.008, parent=g)
    add_box("GrandPiano_WhiteKeys", (0.0, -0.54, pz + 0.61), (1.02, 0.20, 0.025), mats["ivory"], bevel=0.002, parent=g)
    for k in range(22):
        if k % 7 in (2, 6):
            continue
        kx = -0.45 + k * 0.042
        add_box(f"GrandPiano_BlackKey_{k}", (kx, -0.50, pz + 0.63), (0.020, 0.11, 0.022), mats["ebony"], bevel=0.002, parent=g)
    add_box("GrandPiano_OpenLid", (-0.16, 0.12, pz + 0.96), (1.02, 1.00, 0.03), mats["ebony"], bevel=0.01, rot=(0.0, math.radians(-26), 0.0), parent=g)
    add_cyl("GrandPiano_LidProp", (0.28, 0.05, pz + 0.90), 0.012, 0.46, mats["brass"], segs=8, rot=(0.0, math.radians(14), 0.0), parent=g)
    for lx, ly in ((-0.48, -0.45), (0.48, -0.45), (-0.18, 0.68)):
        add_cyl(f"GrandPiano_Leg_{lx}_{ly}", (lx, ly, pz + 0.28), 0.042, 0.56, mats["ebony"], segs=12, parent=g)
    add_box("GrandPiano_BenchTop", (0.0, -0.84, pz + 0.42), (0.68, 0.30, 0.06), mats["ebony"], bevel=0.01, parent=g)
    for lx, ly in ((-0.26, -0.94), (0.26, -0.94), (-0.26, -0.74), (0.26, -0.74)):
        add_box(f"GrandPiano_BenchLeg_{lx}_{ly}", (lx, ly, pz + 0.20), (0.045, 0.045, 0.40), mats["ebony"], bevel=0.005, parent=g)


def build_orchid_and_champagne(mats):
    # Nero-marble Orchid Urn on left flank
    ox, oy = -4.95, -0.45
    og = bpy.data.objects.new("Orchid_Urn_Stand", None)
    bpy.context.collection.objects.link(og)
    og.location = (ox, oy, 0.0)
    add_box("OrchidStand_Base", (0.0, 0.0, 0.04), (0.52, 0.52, 0.08), mats["marble"], bevel=0.01, parent=og)
    add_box("OrchidStand_Col", (0.0, 0.0, 0.38), (0.36, 0.36, 0.62), mats["marble"], bevel=0.01, parent=og)
    add_cyl("OrchidUrn_Foot", (0.0, 0.0, 0.72), 0.16, 0.06, mats["brass"], segs=20, parent=og)
    add_sphere("OrchidUrn_Body", (0.0, 0.0, 0.92), 0.24, mats["marble"], segs=20, rings=12, scale=(1.0, 1.0, 0.85), parent=og)
    add_cyl("OrchidUrn_Rim", (0.0, 0.0, 1.12), 0.24, 0.04, mats["brass"], segs=20, parent=og)
    for lx in range(6):
        ang = lx * (2 * math.pi / 6)
        add_box(f"OrchidLeaf_{lx}", (math.cos(ang)*0.16, math.sin(ang)*0.16, 1.18), (0.22, 0.09, 0.015), mats["bottle_green"], bevel=0.004, rot=(0.25, 0.25, ang), parent=og)
    for sp in range(5):
        ang = sp * (2 * math.pi / 5) + 0.2
        ca, sa = math.cos(ang), math.sin(ang)
        for j in range(5):
            t = j / 4.0
            r_out = 0.08 + t * 0.28
            z_cur = 1.24 + math.sin(t * 2.1) * 0.32 - t * 0.12
            bx_o, by_o = ca * r_out, sa * r_out
            add_sphere(f"OrchidStemNode_{sp}_{j}", (bx_o, by_o, z_cur), 0.012, mats["orchid_stem"], segs=6, rings=4, parent=og)
            if j >= 1:
                for p in range(5):
                    pa = p * (2 * math.pi / 5)
                    add_sphere(f"OrchidPetal_{sp}_{j}_{p}", (bx_o + math.cos(pa)*0.032, by_o + math.sin(pa)*0.032, z_cur + 0.015), 0.028, mats["ivory"], segs=8, rings=6, scale=(1.2, 0.65, 1.1), parent=og)
                add_sphere(f"OrchidLip_{sp}_{j}", (bx_o, by_o, z_cur), 0.014, mats["orchid_center"], segs=6, rings=4, parent=og)

    # Crystal Champagne Tower on right flank
    cx, cy = 4.65, 2.35
    cg = bpy.data.objects.new("Champagne_Tower", None)
    bpy.context.collection.objects.link(cg)
    cg.location = (cx, cy, 0.0)
    add_cyl("ChampagnePed_Base", (0.0, 0.0, 0.04), 0.44, 0.08, mats["travertine"], segs=24, parent=cg)
    add_cyl("ChampagnePed_Col", (0.0, 0.0, 0.44), 0.26, 0.72, mats["travertine"], segs=24, parent=cg)
    add_cyl("ChampagnePed_Top", (0.0, 0.0, 0.84), 0.44, 0.08, mats["travertine"], segs=24, parent=cg)
    add_cyl("ChampagnePed_GoldTrim", (0.0, 0.0, 0.88), 0.45, 0.02, mats["brass"], segs=24, parent=cg)
    z_base = 0.89
    for tier, n_grid in enumerate((4, 3, 2, 1)):
        tz = z_base + tier * 0.145
        step = 0.132
        off = -(n_grid - 1) * step * 0.5
        for gx in range(n_grid):
            for gy in range(n_grid):
                px_c = off + gx * step
                py_c = off + gy * step
                add_cyl(f"ChampFoot_{tier}_{gx}_{gy}", (px_c, py_c, tz + 0.005), 0.036, 0.008, mats["crystal_glass"], segs=10, parent=cg)
                add_cyl(f"ChampStem_{tier}_{gx}_{gy}", (px_c, py_c, tz + 0.045), 0.006, 0.072, mats["crystal_glass"], segs=8, parent=cg)
                add_cone(f"ChampBowl_{tier}_{gx}_{gy}", (px_c, py_c, tz + 0.105), 0.012, 0.062, 0.055, mats["crystal_glass"], segs=12, parent=cg)
                add_cone(f"ChampLiq_{tier}_{gx}_{gy}", (px_c, py_c, tz + 0.108), 0.010, 0.056, 0.042, mats["champagne_liquid"], segs=12, parent=cg)
    add_sphere("Champ_HighlightGlow", (0.0, 0.0, z_base + 0.56), 0.06, mats["champagne_liquid"], segs=10, rings=8, parent=cg)


def add_realistic_bottle(name, loc, height, radius, glass_mat, foil_mat, label_mat, style, parent):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    profile = [(0.0, radius*0.95), (0.58, radius), (0.68, radius*0.86), (0.76, radius*0.42), (0.94, radius*0.36), (0.97, radius*0.44), (1.0, radius*0.38)] if style % 2 == 0 else [(0.0, radius*0.85), (0.35, radius*1.10), (0.65, radius*0.65), (0.88, radius*0.36), (0.97, radius*0.44), (1.0, radius*0.38)]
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
    bx, by, bz = 0.85, 4.35, 0.0

    add_box("BackBar_Base", (bx, by + 0.30, bz + 0.48), (4.65, 0.50, 0.96), mats["walnut"], bevel=0.012, parent=bar)
    add_box("BackBar_Back", (bx, by + 0.50, bz + 1.95), (4.65, 0.08, 2.25), mats["walnut_dark"], bevel=0.008, parent=bar)
    add_box("BackBar_Crown", (bx, by + 0.28, bz + 3.12), (4.85, 0.56, 0.16), mats["walnut"], bevel=0.015, parent=bar)
    for i, px in enumerate((-2.25, -0.75, 0.75, 2.25)):
        add_box(f"BackBar_Pilaster_{i}", (bx + px, by + 0.22, bz + 2.02), (0.16, 0.36, 2.20), mats["walnut"], bevel=0.01, parent=bar)

    rng = random.Random(406)
    bottle_mats = [mats["bottle_amber"], mats["bottle_green"], mats["bottle_ruby"], mats["bottle_clear"]]
    for bay in range(3):
        cx = bx + (-1.50 + bay * 1.50)
        bay_glow = mats["bar_backlight"]
        if THEME == "roppongi":
            bay_glow = mats["bar_backlight_cyan"] if bay == 0 else mats["bar_backlight_magenta"]
        add_box(f"BackBar_Glow_{bay}", (cx, by + 0.44, bz + 1.92), (1.30, 0.03, 1.85), bay_glow, bevel=0.0, parent=bar)
        for sh in range(3):
            sz = bz + 1.24 + sh * 0.48
            add_box(f"BackBar_Shelf_{bay}_{sh}", (cx, by + 0.32, sz), (1.32, 0.28, 0.04), mats["walnut"], bevel=0.006, parent=bar)
            for b in range(6):
                bot_x = cx - 0.50 + b * 0.20 + rng.uniform(-0.02, 0.02)
                bm_mat = bottle_mats[(bay * 6 + sh * 3 + b) % len(bottle_mats)]
                bh = rng.uniform(0.24, 0.34)
                brad = rng.uniform(0.032, 0.042)
                foil = mats["brass"] if (b % 2 == 0) else mats["velvet"]
                add_realistic_bottle(f"Bottle_{bay}_{sh}_{b}", (bot_x, by + 0.29, sz + 0.02), bh, brad, bm_mat, foil, mats["ivory"], b, bar)

    blt = bpy.data.lights.new("BackBar_AreaLight", type='AREA')
    blt.energy = 50.0
    blt.color = (1.0, 0.72, 0.34)
    blt.shape = 'RECTANGLE'
    blt.size = 4.0
    blt.size_y = 1.5
    blt_obj = bpy.data.objects.new("BackBar_AreaLight", blt)
    blt_obj.location = (bx, by + 0.15, bz + 1.90)
    blt_obj.rotation_euler = (math.radians(90), 0, 0)
    blt_obj.parent = bar
    bpy.context.collection.objects.link(blt_obj)

    fy = by - 0.85
    add_box("FrontBar_Base", (bx, fy, bz + 0.12), (4.60, 0.56, 0.24), mats["walnut"], bevel=0.01, parent=bar)
    add_box("FrontBar_KoiBackWall", (bx, fy + 0.16, bz + 0.62), (4.36, 0.05, 0.76), mats["koi_water_glow"], bevel=0.0, parent=bar)
    add_box("FrontBar_KoiBed", (bx, fy - 0.02, bz + 0.26), (4.36, 0.44, 0.04), mats["marble"], bevel=0.0, parent=bar)
    rng_k = random.Random(407)
    for kp in range(24):
        px_k = bx - 2.00 + kp * 0.17 + rng_k.uniform(-0.02, 0.02)
        py_k = fy + rng_k.uniform(-0.08, 0.10)
        ph_k = rng_k.uniform(0.20, 0.38)
        add_cone(f"KoiPlant_{kp}", (px_k, py_k, bz + 0.28 + ph_k * 0.5), 0.042, 0.008, ph_k, mats["bottle_green"], segs=6, rot=(rng_k.uniform(-0.18, 0.18), rng_k.uniform(-0.20, 0.20), 0), parent=bar)
    koi_specs = [
        (-1.60, -0.02, 0.74, 0.32, 0.08, mats["koi_orange"], mats["koi_white"]),
        (-0.95, -0.06, 0.82, 0.28, -0.15, mats["koi_white"], mats["koi_orange"]),
        (-0.25, 0.00, 0.66, 0.34, 0.12, mats["koi_orange"], mats["koi_gold"]),
        (0.42, -0.05, 0.80, 0.30, -0.08, mats["koi_gold"], mats["koi_white"]),
        (1.08, 0.00, 0.72, 0.33, 0.10, mats["koi_orange"], mats["koi_white"]),
        (1.68, -0.04, 0.81, 0.28, -0.12, mats["koi_white"], mats["koi_orange"]),
    ]
    for ki, (kx_o, ky_o, kz_o, klen, krot, kmat, smat) in enumerate(koi_specs):
        add_sphere(f"KoiFish_Body_{ki}", (bx + kx_o, fy + ky_o, bz + kz_o), klen * 0.22, kmat, segs=12, rings=8, scale=(2.3, 0.72, 0.95), parent=bar)
        add_sphere(f"KoiFish_Spot_{ki}", (bx + kx_o + klen * 0.12, fy + ky_o - 0.015, bz + kz_o + 0.015), klen * 0.11, smat, segs=10, rings=6, scale=(1.5, 0.65, 0.85), parent=bar)
        add_cone(f"KoiFish_Tail_{ki}", (bx + kx_o - klen * 0.50, fy + ky_o, bz + kz_o), 0.065, 0.01, 0.12, smat, segs=6, rot=(0, math.pi / 2, krot), parent=bar)
    add_box("FrontBar_KoiGlassFront", (bx, fy - 0.25, bz + 0.62), (4.40, 0.025, 0.76), mats["aquarium_glass"], bevel=0.004, parent=bar)
    add_box("FrontBar_KoiBrassBot", (bx, fy - 0.26, bz + 0.25), (4.44, 0.04, 0.035), mats["brass"], bevel=0.004, parent=bar)
    add_box("FrontBar_Top", (bx, fy, bz + 1.03), (4.76, 0.70, 0.07), mats["travertine"], bevel=0.012, parent=bar)

    for s_i, sx in enumerate((-1.45, -0.48, 0.48, 1.45)):
        st_x, st_y = bx + sx, fy - 0.58
        add_cyl(f"BarStool_{s_i}_Base", (st_x, st_y, bz + 0.02), 0.16, 0.04, mats["brass"], segs=18, parent=bar)
        add_cyl(f"BarStool_{s_i}_Stem", (st_x, st_y, bz + 0.36), 0.024, 0.66, mats["brass"], segs=12, parent=bar)
        add_cyl(f"BarStool_{s_i}_Seat", (st_x, st_y, bz + 0.72), 0.17, 0.09, mats["velvet"], segs=20, parent=bar)


def build_booth(idx, loc, has_ottomans, mats):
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


def setup_camera_and_render(pal):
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
    cam_data.lens = 19.5
    cam_data.sensor_width = 36.0
    cam_obj = bpy.data.objects.new("MainCamera", cam_data)
    cam_obj.location = (0.0, -8.80, 4.25)
    direction = Vector((0.0, 0.45, 0.95)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    fill = bpy.data.lights.new("WarmRoomFill", type='AREA')
    fill.energy = 320.0
    fill.color = pal["fill"]
    fill.size = 8.5
    fill_obj = bpy.data.objects.new("WarmRoomFill", fill)
    fill_obj.location = (0.0, -3.5, 4.05)
    fill_obj.rotation_euler = (math.radians(32), 0, 0)
    bpy.context.collection.objects.link(fill_obj)


def get_theme_palette(theme):
    if theme == "imperial":
        return {
            "carpet_base": (0.46, 0.27, 0.06), "velvet": (0.64, 0.42, 0.18), "pillow": (0.58, 0.36, 0.14),
            "walnut": (0.36, 0.20, 0.08), "walnut_dark": (0.22, 0.11, 0.04),
            "wall_panel": (0.90, 0.82, 0.62), "trim": (0.88, 0.68, 0.22, 1.0), "trim_em": 0.10,
            "sconce": (1.0, 0.78, 0.32, 1.0), "bar_glow": (0.95, 0.64, 0.14, 1.0),
            "fill": (1.0, 0.88, 0.64), "plinth_carpet": (0.76, 0.60, 0.32),
        }
    elif theme == "roppongi":
        return {
            "carpet_base": (0.03, 0.04, 0.09), "velvet": (0.07, 0.08, 0.12), "pillow": (0.10, 0.64, 0.88),
            "walnut": (0.05, 0.06, 0.09), "walnut_dark": (0.025, 0.03, 0.05),
            "wall_panel": (0.03, 0.035, 0.055), "trim": (0.06, 0.84, 1.0, 1.0), "trim_em": 0.85,
            "sconce": (0.10, 0.86, 1.0, 1.0), "bar_glow": (0.84, 0.12, 0.92, 1.0),
            "fill": (0.74, 0.84, 1.0), "plinth_carpet": (0.06, 0.08, 0.14),
        }
    elif theme == "sakura":
        return {
            "carpet_base": (0.24, 0.06, 0.14), "velvet": (0.24, 0.06, 0.14), "pillow": (0.24, 0.06, 0.14),
            "walnut": (0.68, 0.48, 0.28), "walnut_dark": (0.46, 0.30, 0.16),
            "wall_panel": (0.94, 0.88, 0.84), "trim": (0.80, 0.60, 0.32, 1.0), "trim_em": 0.05,
            "sconce": (1.0, 0.74, 0.80, 1.0), "bar_glow": (1.0, 0.64, 0.74, 1.0),
            "fill": (1.0, 0.88, 0.90), "plinth_carpet": (0.86, 0.72, 0.74),
        }
    return {
        "carpet_base": (0.14, 0.018, 0.026), "velvet": (0.26, 0.045, 0.068), "pillow": (0.26, 0.045, 0.068),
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
        "crimson_carpet": make_mat("CrimsonCarpet_Mat", base_color=(*pal["carpet_base"], 1.0), roughness=0.88, tex=texs["crimson_carpet"], tex_scale=(4.0, 4.0), bump_strength=0.10),
        "wood_planks": make_mat("WoodPlanks_Mat", roughness=0.44, tex=texs["wood_planks"], tex_scale=(2.6, 2.6), bump_strength=0.16),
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
        "marble": make_mat("NeroMarble_Mat", roughness=0.18, tex=texs["marble"], tex_scale=(1.0, 1.0), bump_strength=0.02),
        "filigree_globe": make_mat("FiligreeGlobe_Mat", roughness=0.25, tex=texs["stained"] if THEME == "classic" else texs["filigree"], tex_scale=(1.0, 1.0), emission_color=pal["sconce"], emission_strength=1.35 if THEME == "classic" else 1.55),
        "brass": make_mat("TrimAccent_Mat", base_color=pal["trim"], roughness=0.28, metallic=0.88 if pal["trim_em"] == 0.0 else 0.35, emission_color=pal["trim"], emission_strength=pal["trim_em"]),
        "brass_dark": make_mat("AgedBrass_Mat", base_color=(0.45, 0.32, 0.14, 1.0) if THEME != "roppongi" else (0.12, 0.14, 0.18, 1.0), roughness=0.36, metallic=0.85),
        "sconce_glow": make_mat("SconceGlow_Mat", base_color=pal["sconce"], roughness=0.30, emission_color=pal["sconce"], emission_strength=1.25),
        "lamp_amber": make_mat("LampAmber_Mat", base_color=pal["sconce"], roughness=0.30, emission_color=pal["sconce"], emission_strength=1.80),
        "bar_backlight": make_mat("BarBacklight_Mat", base_color=pal["bar_glow"], roughness=0.45, emission_color=pal["bar_glow"], emission_strength=0.45),
        "neon_cyan": make_mat("NeonCyan_Mat", base_color=(0.06, 0.90, 1.0, 1.0), roughness=0.20, emission_color=(0.06, 0.90, 1.0, 1.0), emission_strength=2.2),
        "neon_magenta": make_mat("NeonMagenta_Mat", base_color=(1.0, 0.14, 0.84, 1.0), roughness=0.20, emission_color=(1.0, 0.14, 0.84, 1.0), emission_strength=2.2),
        "bar_backlight_cyan": make_mat("BarBacklightCyan_Mat", base_color=(0.08, 0.82, 0.98, 1.0), roughness=0.40, emission_color=(0.08, 0.82, 0.98, 1.0), emission_strength=0.75),
        "bar_backlight_magenta": make_mat("BarBacklightMagenta_Mat", base_color=(0.92, 0.12, 0.82, 1.0), roughness=0.40, emission_color=(0.92, 0.12, 0.82, 1.0), emission_strength=0.75),
        "sakura_shoji_glow": make_mat("SakuraShojiGlow_Mat", base_color=(1.0, 0.82, 0.86, 1.0), roughness=0.55, emission_color=(1.0, 0.74, 0.80, 1.0), emission_strength=1.55),
        "sakura_crystal_glow": make_mat("SakuraCrystalGlow_Mat", base_color=(1.0, 0.76, 0.84, 1.0), roughness=0.25, emission_color=(1.0, 0.68, 0.78, 1.0), emission_strength=1.80),
        "koi_water_glow": make_mat("KoiWaterGlow_Mat", base_color=(0.14, 0.65, 0.82, 1.0), roughness=0.30, tex=texs["koi_water"], tex_scale=(1.0, 1.0), emission_color=(0.16, 0.68, 0.86, 1.0), emission_strength=1.35),
        "aquarium_glass": make_mat("AquariumGlass_Mat", base_color=(0.84, 0.96, 1.0, 1.0), roughness=0.04, transmission=0.90, coat=0.8),
        "koi_orange": make_mat("KoiOrange_Mat", base_color=(0.98, 0.38, 0.08, 1.0), roughness=0.25, emission_color=(0.98, 0.38, 0.08, 1.0), emission_strength=0.65),
        "koi_white": make_mat("KoiWhite_Mat", base_color=(0.98, 0.96, 0.92, 1.0), roughness=0.25, emission_color=(0.98, 0.96, 0.92, 1.0), emission_strength=0.50),
        "koi_gold": make_mat("KoiGold_Mat", base_color=(0.98, 0.72, 0.12, 1.0), roughness=0.25, emission_color=(0.98, 0.72, 0.12, 1.0), emission_strength=0.65),
        "orchid_stem": make_mat("OrchidStem_Mat", base_color=(0.20, 0.56, 0.24, 1.0), roughness=0.38),
        "orchid_center": make_mat("OrchidCenter_Mat", base_color=(0.88, 0.42, 0.56, 1.0), roughness=0.35),
        "disco_mirror": make_mat("DiscoMirror_Mat", base_color=(0.90, 0.92, 0.96, 1.0), roughness=0.14, metallic=0.92, tex=texs["disco"], tex_scale=(2.0, 2.0), bump_strength=0.18, emission_color=(1.0, 0.92, 0.78, 1.0), emission_strength=0.40),
        "champagne_liquid": make_mat("ChampagneLiquid_Mat", base_color=(0.96, 0.78, 0.32, 1.0), roughness=0.10, emission_color=(1.0, 0.82, 0.36, 1.0), emission_strength=1.65),
        "ceiling": make_mat("Ceiling_Mat", base_color=(0.09, 0.05, 0.04, 1.0), roughness=0.85),
        "ivory": make_mat("Ivory_Mat", base_color=(0.92, 0.90, 0.84, 1.0), roughness=0.25),
        "ebony": make_mat("PianoEbony_Mat", base_color=(0.03, 0.03, 0.035, 1.0), roughness=0.14, coat=0.75),
        "glass_dark": make_mat("GlassDark_Mat", base_color=(0.12, 0.14, 0.16, 1.0), roughness=0.12, metallic=0.2),
        "crystal_glass": make_mat("CrystalGlass_Mat", base_color=(0.96, 0.94, 0.88, 1.0), roughness=0.06, transmission=0.85, coat=0.75),
        "crystal_glow": make_mat("CrystalGlow_Mat", base_color=(1.0, 0.86, 0.56, 1.0), roughness=0.25, emission_color=(1.0, 0.84, 0.50, 1.0), emission_strength=1.80),
        "bottle_amber": make_mat("BottleAmber_Mat", base_color=(0.74, 0.34, 0.06, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_green": make_mat("BottleGreen_Mat", base_color=(0.10, 0.42, 0.14, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_ruby": make_mat("BottleRuby_Mat", base_color=(0.68, 0.08, 0.10, 1.0), roughness=0.05, metallic=0.02, transmission=0.76, coat=0.75),
        "bottle_clear": make_mat("BottleClear_Mat", base_color=(0.84, 0.92, 0.98, 1.0), roughness=0.04, metallic=0.05, transmission=0.86, coat=0.80),
    }

    build_room(mats)
    build_chandeliers_and_disco(mats)
    build_grand_piano_stage(mats)
    build_orchid_and_champagne(mats)
    build_koi_bar(mats)

    build_booth(1, (-2.15, -1.70, 0.0), True, mats)
    build_booth(2, (2.15, -1.70, 0.0), True, mats)
    build_booth(3, (-2.05, 1.05, 0.0), False, mats)
    build_booth(4, (2.10, 1.05, 0.0), False, mats)

    setup_camera_and_render(pal)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.context.scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format='GLB', export_texcoords=True, export_normals=True)
    print(f"DONE 4-BOOTH UPGRADED: {RENDER_PATH} and {GLB_PATH}")


if __name__ == "__main__":
    main()
