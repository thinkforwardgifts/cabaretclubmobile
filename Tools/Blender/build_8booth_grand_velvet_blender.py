import math
import os
import random
import sys
import bpy

THEME = "classic"
if "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    for i, a in enumerate(args):
        if a == "--theme" and i + 1 < len(args):
            THEME = args[i + 1].lower()
import bmesh
from mathutils import Vector
import numpy as np

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\aa239b22-2a7d-460e-a73d-63287a4c7942"
SCRATCH_DIR = os.path.join(OUT_DIR, "scratch")
TEX_DIR = os.path.join(SCRATCH_DIR, f"textures_8booth_gv_{THEME}")
os.makedirs(TEX_DIR, exist_ok=True)

BLEND_PATH = os.path.join(SCRATCH_DIR, f"club_8booth_grand_velvet_{THEME}.blend")
GLB_PATH = os.path.join(SCRATCH_DIR, f"club_8booth_grand_velvet_{THEME}.glb")
RENDER_PATH = os.path.join(OUT_DIR, f"blender_8booth_grand_velvet_{THEME}_render.png")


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
    rng = np.random.default_rng(77)
    w, h = 512, 512
    y, x = np.mgrid[0:h, 0:w]

    # 1. Deep crimson damask wallpaper
    u = (x / w) * 2.0 * math.pi * 4.0
    v = (y / h) * 2.0 * math.pi * 4.0
    ogee = np.cos(u) * np.cos(v) + 0.45 * np.cos(2 * u) * np.cos(2 * v)
    floral = np.exp(-((np.sin(u * 0.5) ** 2 + np.sin(v * 0.5) ** 2) * 3.5))
    motif = np.clip(0.5 + 0.35 * ogee + 0.25 * floral, 0.0, 1.0)
    nd = (rng.random((h, w)) - 0.5) * 0.025
    dr = np.clip(0.28 + 0.12 * motif + nd, 0.05, 0.75)
    dg = np.clip(0.035 + 0.025 * motif + nd * 0.4, 0.01, 0.30)
    db = np.clip(0.055 + 0.03 * motif + nd * 0.5, 0.02, 0.35)
    damask_crimson = save_np_image("damask_crimson", np.stack([dr, dg, db, np.ones_like(dr)], axis=-1))

    # 2. Espresso-walnut wood
    wg = np.sin((y + 4.0 * np.sin(x * 0.04)) * 0.55) * 0.025 + (rng.random((h, w)) - 0.5) * 0.016
    walnut = save_np_image("espresso_walnut", np.stack([
        np.clip(0.22 + wg, 0.04, 0.65),
        np.clip(0.11 + wg * 0.6, 0.02, 0.50),
        np.clip(0.05 + wg * 0.3, 0.01, 0.40),
        np.ones_like(wg),
    ], axis=-1))

    # 3. Deep oxblood-crimson velvet
    weave = (np.sin(x * 1.4) * np.sin(y * 1.4)) * 0.012 + (rng.random((h, w)) - 0.5) * 0.025
    velvet = save_np_image("crimson_velvet", np.stack([
        np.clip(0.32 + weave, 0.06, 0.72),
        np.clip(0.04 + weave * 0.3, 0.01, 0.28),
        np.clip(0.07 + weave * 0.4, 0.02, 0.35),
        np.ones_like(weave),
    ], axis=-1))

    # 4. Dark Nero Marquina marble (floor & tabletops)
    vein1 = np.abs(np.sin(x * 0.022 + y * 0.018 + 2.5 * np.sin(x * 0.015 - y * 0.02)))
    vein = np.power(np.clip(1.0 - vein1 * 4.8, 0.0, 1.0), 2.8)
    marble_dark = save_np_image("nero_marble", np.stack([
        np.clip(0.045 + 0.48 * vein, 0.02, 0.88),
        np.clip(0.045 + 0.44 * vein, 0.02, 0.84),
        np.clip(0.052 + 0.34 * vein, 0.02, 0.78),
        np.ones_like(vein),
    ], axis=-1))

    # 5. Cream travertine marble for pillars & piano stage
    tv = np.sin(x * 0.03 + 2.0 * np.sin(y * 0.04)) * 0.04 + (rng.random((h, w)) - 0.5) * 0.025
    travertine = save_np_image("cream_travertine", np.stack([
        np.clip(0.78 + tv, 0.4, 0.95),
        np.clip(0.70 + tv, 0.35, 0.90),
        np.clip(0.58 + tv, 0.3, 0.85),
        np.ones_like(tv),
    ], axis=-1))

    # 6. Crimson & Gold Medallion Foreground Runner (1024x256) with 4 ornate radial rosettes
    rw, rh = 1024, 256
    ry, rx = np.mgrid[0:rh, 0:rw]
    border = (ry < 22) | (ry >= rh - 22) | (rx < 20) | (rx >= rw - 20)
    gold_stripe = ((ry >= 22) & (ry < 30)) | ((ry >= rh - 30) & (ry < rh - 22))
    scroll = ((np.sin(rx * 0.20) * np.cos((ry - 11) * 0.38)) > 0.32) & ((ry < 22) | (ry >= rh - 22))
    med = np.zeros((rh, rw), dtype=bool)
    med_ring = np.zeros((rh, rw), dtype=bool)
    for mx in (128, 384, 640, 896):
        dx = (rx - mx) * 2.15
        dy = ry - rh * 0.5
        dist = np.sqrt(dx ** 2 + dy ** 2)
        ang = np.arctan2(dy, dx)
        spoke = (np.abs(np.sin(ang * 8.0)) > 0.80) & (dist >= 10) & (dist < 42)
        med |= (dist < 44)
        med_ring |= ((dist >= 37) & (dist < 45)) | ((dist >= 14) & (dist < 20)) | spoke
    dam_r = 0.26 + 0.08 * np.sin(rx * 0.08) * np.cos(ry * 0.08)
    cr = np.where(gold_stripe | med_ring | scroll, 0.84, np.where(med, 0.36, np.where(border, 0.16, dam_r)))
    cg = np.where(gold_stripe | med_ring | scroll, 0.64, np.where(med, 0.18, np.where(border, 0.035, 0.045)))
    cb = np.where(gold_stripe | med_ring | scroll, 0.18, np.where(med, 0.06, np.where(border, 0.045, 0.065)))
    runner_tex = save_np_image("crimson_runner", np.stack([cr, cg, cb, np.ones_like(cr)], axis=-1))

    # 7. Koi Aquarium Water, Aquatic Plants & Bright Koi Fish (512x256)
    kw, kh = 512, 256
    ky, kx = np.mgrid[0:kh, 0:kw]
    water_g = 0.42 + 0.32 * (ky / kh) + 0.06 * np.sin(kx * 0.05 + ky * 0.07)
    kr = np.clip(0.04 + 0.04 * np.sin(kx * 0.04), 0.02, 0.9)
    kg = np.clip(water_g * 0.82, 0.08, 0.95)
    kb = np.clip(water_g * 1.05, 0.16, 1.0)
    # Lush teal-emerald aquatic plants along bottom third
    plant_h = 65 + 28 * np.sin(kx * 0.09) + 14 * np.cos(kx * 0.23)
    plant_mask = ky < plant_h
    kr = np.where(plant_mask, 0.03, kr)
    kg = np.where(plant_mask, 0.36 + 0.10 * np.sin(kx * 0.15), kg)
    kb = np.where(plant_mask, 0.28 + 0.06 * np.cos(kx * 0.12), kb)
    # Bright orange/gold/white koi fish with dorsal koi spots clearly visible in upper tank!
    for fx, fy, sx, sy, col, spot_col in (
        (68, 178, 30, 11, (1.00, 0.38, 0.06), (0.98, 0.94, 0.88)),
        (145, 198, 26, 9, (0.98, 0.92, 0.80), (0.92, 0.24, 0.06)),
        (225, 168, 34, 12, (1.00, 0.32, 0.08), (0.14, 0.12, 0.12)),
        (312, 192, 28, 10, (1.00, 0.68, 0.12), (0.98, 0.92, 0.84)),
        (395, 172, 32, 11, (1.00, 0.42, 0.10), (0.98, 0.94, 0.88)),
        (462, 196, 25, 9, (0.98, 0.90, 0.76), (0.95, 0.30, 0.08)),
    ):
        koi_mask = (((kx - fx) / sx) ** 2 + ((ky - fy) / sy) ** 2) < 1.0
        tail_mask = (((kx - (fx - sx * 1.05)) / (sx * 0.45)) ** 2 + ((ky - fy) / (sy * 0.65)) ** 2) < 1.0
        spot_mask = (((kx - (fx + sx * 0.18)) / (sx * 0.32)) ** 2 + ((ky - (fy + sy * 0.15)) / (sy * 0.42)) ** 2) < 1.0
        fish = koi_mask | tail_mask
        kr = np.where(fish, np.where(spot_mask, spot_col[0], col[0]), kr)
        kg = np.where(fish, np.where(spot_mask, spot_col[1], col[1]), kg)
        kb = np.where(fish, np.where(spot_mask, spot_col[2], col[2]), kb)
    koi_tex = save_np_image("koi_aquarium", np.stack([kr, kg, kb, np.ones_like(kr)], axis=-1))

    # 8. Jewel-toned Tiffany Stained-Glass Mosaic globes (256x256)
    gy2, gx2 = np.mgrid[0:256, 0:256]
    cell = 16
    gx_s, gy_s = (gx2 // cell).astype(int), (gy2 // cell).astype(int)
    lead_s = ((gx2 % cell) < 2) | ((gy2 % cell) < 2)
    cell_hash = (gx_s * 13 + gy_s * 29 + (gx_s ^ gy_s) * 7) % 6
    s_pal = np.array([
        [0.95, 0.62, 0.14],
        [0.82, 0.14, 0.12],
        [0.16, 0.62, 0.24],
        [0.96, 0.78, 0.28],
        [0.88, 0.34, 0.10],
        [0.20, 0.52, 0.78],
    ])
    s_col = s_pal[cell_hash]
    s_col[lead_s] = [0.04, 0.03, 0.02]
    filigree = save_np_image("stained_glass", np.concatenate([s_col, np.ones((256, 256, 1))], axis=-1))

    # 9. Disco ball faceted mirror tile grid (256x128)
    dy, dx = np.mgrid[0:128, 0:256]
    tx, ty = dx // 8, dy // 8
    tile_val = 0.48 + 0.50 * (((tx * 17 + ty * 31 + (tx ^ ty) * 11) % 10) / 9.0)
    seam_d = ((dx % 8) == 0) | ((dy % 8) == 0)
    dv = np.where(seam_d, 0.20, tile_val)
    disco_tex = save_np_image("disco_tiles", np.stack([dv * 0.96, dv * 0.98, dv, np.ones_like(dv)], axis=-1))

    # Theme-specific carpets, wall panels & filigree globes
    w_t, h_t = 1024, 1024
    yt, xt = np.mgrid[0:h_t, 0:w_t]
    ut, vt = (xt / w_t) * 2.0 * math.pi * 14.0, (yt / h_t) * 2.0 * math.pi * 14.0
    ring_t = np.abs(np.sin(ut) * np.sin(vt))
    oval_t = np.exp(-((np.cos(ut) ** 2 + np.cos(vt) ** 2) * 2.4))
    pile_t = (rng.random((h_t, w_t)) - 0.5) * 0.025
    theme_floor = None
    sakura_panel = None
    gold_filigree_img = None
    if THEME == "imperial":
        theme_floor = save_np_image("imperial_carpet", np.stack([
            np.clip(0.32 + 0.34 * ring_t + 0.18 * oval_t + pile_t, 0.12, 0.88),
            np.clip(0.18 + 0.22 * ring_t + 0.12 * oval_t + pile_t * 0.7, 0.06, 0.64),
            np.clip(0.04 + 0.06 * ring_t + 0.03 * oval_t + pile_t * 0.3, 0.01, 0.24),
            np.ones_like(ring_t),
        ], axis=-1))
        lat_g, lon_g = (gy2 % 20) < 3, (gx2 % 20) < 3
        grid_g = lat_g | lon_g | (((gx2 + gy2) % 28) < 3)
        gold_filigree_img = save_np_image("gold_filigree", np.stack([
            np.where(grid_g, 0.16, 1.0),
            np.where(grid_g, 0.10, 0.78),
            np.where(grid_g, 0.04, 0.34),
            np.ones_like(gy2, dtype=float),
        ], axis=-1))
    elif THEME == "roppongi":
        theme_floor = save_np_image("roppongi_carpet", np.stack([
            np.clip(0.018 + 0.018 * ring_t + 0.022 * oval_t + pile_t * 0.2, 0.005, 0.12),
            np.clip(0.026 + 0.036 * ring_t + 0.048 * oval_t + pile_t * 0.3, 0.01, 0.20),
            np.clip(0.068 + 0.088 * ring_t + 0.115 * oval_t + pile_t * 0.5, 0.02, 0.36),
            np.ones_like(ring_t),
        ], axis=-1))
    elif THEME == "sakura":
        theme_floor = bpy.data.images.load(r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\cabaret_carpet_sakura.png")
        theme_floor.pack()
        sakura_panel = bpy.data.images.load(r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Textures\sakura_wall_panel.png")
        sakura_panel.pack()

    return {
        "theme_floor": theme_floor,
        "sakura_panel": sakura_panel,
        "gold_filigree": gold_filigree_img,
        "damask": damask_crimson,
        "walnut": walnut,
        "velvet": velvet,
        "marble_dark": marble_dark,
        "travertine": travertine,
        "runner": runner_tex,
        "koi": koi_tex,
        "filigree": filigree,
        "disco": disco_tex,
    }


def make_mat(name, base_color=(0.5, 0.5, 0.5, 1.0), roughness=0.5, metallic=0.0,
             tex=None, tex_scale=(1.0, 1.0), emission_color=None, emission_strength=0.0,
             bump_strength=0.0, transmission=0.0, coat=0.0, ior=1.45, sheen=0.0):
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
    if "IOR" in bsdf.inputs:
        bsdf.inputs["IOR"].default_value = ior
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
    sx, sy, sz = max(size[0], 1e-4), max(size[1], 1e-4), max(size[2], 1e-4)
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


def add_cyl(name, loc, radius, depth, mat, segs=32, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, loc, r1, r2, depth, mat, segs=32, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_sphere(name, loc, radius, mat, segs=32, rings=20, scale=(1, 1, 1), parent=None):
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
            loop[uv_layer].uv = (co.x * 0.6 + co.y * 0.6, co.z * 0.6)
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


def build_room(mats):
    room = bpy.data.objects.new("Room_8Booth_GrandVelvet", None)
    bpy.context.collection.objects.link(room)

    # Dark Nero Marquina marble floor + Crimson/Gold Medallion Foreground Runner
    f_mat = mats["theme_floor"] if THEME != "classic" else mats["marble_dark"]
    add_box("Floor_DarkMarble", (-3.5, -2.0, -0.05), (29.0, 18.0, 0.10), f_mat, bevel=0.0, parent=room)
    if THEME in ("imperial", "sakura"):
        add_box("ForegroundRunner_Cream", (-3.5, -4.35, 0.006), (27.6, 1.30, 0.012), mats["travertine"], bevel=0.004, parent=room)
        add_box("Runner_TopLine", (-3.5, -3.72, 0.010), (27.6, 0.05, 0.012), mats["brass"], bevel=0.0, parent=room)
        add_box("Runner_BotLine", (-3.5, -4.98, 0.010), (27.6, 0.05, 0.012), mats["brass"], bevel=0.0, parent=room)
        for mx in (-11.2, -8.4, -5.6, -2.8, 0.0, 2.8, 5.6, 8.4):
            add_cyl(f"Runner_Med_{mx}", (mx, -4.35, 0.011), 0.30, 0.012, mats["brass"], segs=24, parent=room)
            add_cyl(f"Runner_MedIn_{mx}", (mx, -4.35, 0.012), 0.22, 0.012, mats["theme_floor"], segs=20, parent=room)
    elif THEME == "roppongi":
        add_box("ForegroundRunner_Dark", (-3.5, -4.35, 0.006), (27.6, 1.30, 0.012), mats["walnut"], bevel=0.004, parent=room)
        add_box("Runner_TopCyan", (-3.5, -3.72, 0.010), (27.6, 0.07, 0.014), mats["neon_cyan"], bevel=0.0, parent=room)
        add_box("Runner_BotMag", (-3.5, -4.98, 0.010), (27.6, 0.07, 0.014), mats["neon_magenta"], bevel=0.0, parent=room)
        for m_i, mx in enumerate((-11.2, -8.4, -5.6, -2.8, 0.0, 2.8, 5.6, 8.4)):
            mc = mats["neon_cyan"] if m_i % 2 == 0 else mats["neon_magenta"]
            add_cyl(f"Runner_Med_{mx}", (mx, -4.35, 0.011), 0.28, 0.012, mc, segs=24, parent=room)
            add_cyl(f"Runner_MedIn_{mx}", (mx, -4.35, 0.012), 0.19, 0.012, mats["walnut"], segs=20, parent=room)
    else:
        add_box("ForegroundRunner_CrimsonGold", (-3.5, -4.35, 0.006), (27.6, 1.55, 0.012), mats["runner"], bevel=0.004, parent=room, uv_01=True)
    # Level 2 (z=0.45m)
    l2_mat = mats["theme_floor"] if THEME in ("roppongi", "sakura") else mats["velvet"]
    add_box("BackTier_Platform", (-3.5, 2.35, 0.225), (27.6, 6.20, 0.45), l2_mat, bevel=0.006, parent=room)
    add_box("BackTier_StepNosing", (-3.5, -0.75, 0.445), (27.6, 0.10, 0.035), mats["brass"] if THEME != "roppongi" else mats["neon_cyan"], bevel=0.004, parent=room)
    add_box("BackTier_UnderGlow", (-3.5, -0.77, 0.415), (27.6, 0.03, 0.022), mats["sconce_glow"] if THEME != "roppongi" else mats["neon_cyan"], bevel=0.0, parent=room)
    add_box("BackTier_StepRiser", (-3.5, -0.74, 0.22), (27.6, 0.06, 0.42), mats["travertine"] if THEME != "roppongi" else mats["walnut"], bevel=0.004, parent=room)
    # Level 3 (z=0.95m): Gleaming White Travertine Grand Showcase Stage with illuminated gold fascia + stage stairs!
    add_box("Level3_Terrace", (-3.5, 4.22, 0.70), (27.6, 2.20, 0.50), mats["travertine"], bevel=0.008, parent=room)
    add_box("Level3_StageDeck", (-3.5, 4.22, 0.945), (27.6, 2.22, 0.03), mats["travertine"], bevel=0.006, parent=room)
    add_box("Level3_StepNosing", (-3.5, 3.12, 0.945), (27.6, 0.10, 0.04), mats["brass"], bevel=0.004, parent=room)
    add_box("Level3_UnderGlow", (-3.5, 3.10, 0.91), (27.6, 0.03, 0.025), mats["sconce_glow"], bevel=0.0, parent=room)
    add_box("Level3_StepRiser", (-3.5, 3.13, 0.70), (27.6, 0.06, 0.46), mats["walnut"], bevel=0.004, parent=room)
    for sx in (-1.05, 3.15):
        add_box(f"MezzStair1_{sx}", (sx, -0.88, 0.11), (1.10, 0.30, 0.22), mats["travertine"], bevel=0.006, parent=room)
        add_box(f"MezzStair1Gold_{sx}", (sx, -1.03, 0.215), (1.12, 0.04, 0.025), mats["brass"], bevel=0.003, parent=room)
        add_box(f"StageStair1_{sx}", (sx, 2.98, 0.57), (1.15, 0.30, 0.24), mats["travertine"], bevel=0.006, parent=room)
        add_box(f"StageStair1Gold_{sx}", (sx, 2.83, 0.685), (1.17, 0.04, 0.025), mats["brass"], bevel=0.003, parent=room)

    # Crimson Damask Walls
    add_box("Wall_Back_Damask", (-3.5, 5.15, 3.05), (28.4, 0.12, 6.10), mats["damask"], bevel=0.0, parent=room)
    add_box("Wall_Left_Damask", (-17.50, -2.0, 3.05), (0.12, 17.5, 6.10), mats["damask"], bevel=0.0, parent=room)
    add_box("Wall_Right_Damask", (9.65, -2.0, 3.05), (0.12, 17.5, 6.10), mats["damask"], bevel=0.0, parent=room)

    # Coffered Crimson & Gold Ceiling (no beam at x=0 right above disco ball!)
    add_box("Ceiling_Base", (-3.5, -2.0, 6.08), (29.0, 18.0, 0.10), mats["crimson_ceiling"], bevel=0.0, parent=room)
    for gx in (-12.0, -9.0, -6.0, -3.0, 3.0, 6.0, 9.0):
        add_box(f"Ceiling_BeamX_{gx}", (gx, -1.8, 6.00), (0.24, 17.2, 0.14), mats["walnut"], bevel=0.01, parent=room)
        add_box(f"Ceiling_GoldX_{gx}", (gx, -1.8, 5.94), (0.28, 17.2, 0.03), mats["brass"], bevel=0.004, parent=room)
    for gy in (-5.5, -2.5, 0.5, 3.5):
        add_box(f"Ceiling_BeamY_{gy}", (-3.5, gy, 6.00), (28.0, 0.24, 0.14), mats["walnut"], bevel=0.01, parent=room)
        add_box(f"Ceiling_GoldY_{gy}", (-3.5, gy, 5.94), (28.0, 0.28, 0.03), mats["brass"], bevel=0.004, parent=room)
    for dlx in (-10.5, -7.5, -4.5, -1.5, 1.5, 4.5, 7.5):
        for dly in (-4.0, 2.0):
            add_cyl(f"Ceiling_Downlight_{dlx}_{dly}", (dlx, dly, 6.02), 0.11, 0.03, mats["sconce_glow"], segs=16, parent=room)
            add_box(f"Ceiling_CofferFrameF_{dlx}_{dly}", (dlx, dly - 1.05, 6.02), (2.25, 0.04, 0.03), mats["brass"], bevel=0.003, parent=room)
            add_box(f"Ceiling_CofferFrameB_{dlx}_{dly}", (dlx, dly + 1.05, 6.02), (2.25, 0.04, 0.03), mats["brass"], bevel=0.003, parent=room)
            add_box(f"Ceiling_CofferFrameL_{dlx}_{dly}", (dlx - 1.12, dly, 6.02), (0.04, 2.10, 0.03), mats["brass"], bevel=0.003, parent=room)
            add_box(f"Ceiling_CofferFrameR_{dlx}_{dly}", (dlx + 1.12, dly, 6.02), (0.04, 2.10, 0.03), mats["brass"], bevel=0.003, parent=room)

    # Wainscoting + Brass Dado Trim
    def build_wainscot_wall(prefix, start_pt, end_pt, normal_dir, num_panels, rot_z):
        length = (Vector(end_pt) - Vector(start_pt)).length
        mid = (Vector(start_pt) + Vector(end_pt)) * 0.5
        n = Vector(normal_dir)
        add_box(f"{prefix}_Back", (mid.x + n.x * 0.03, mid.y + n.y * 0.03, 0.58), (length, 0.05, 1.16), mats["walnut"], bevel=0.005, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_DadoBrass", (mid.x + n.x * 0.065, mid.y + n.y * 0.065, 1.18), (length, 0.07, 0.045), mats["brass"], bevel=0.006, rot=(0, 0, rot_z), parent=room)
        step = length / num_panels
        tangent = (Vector(end_pt) - Vector(start_pt)).normalized()
        for i in range(num_panels + 1):
            p = Vector(start_pt) + tangent * (i * step)
            add_box(f"{prefix}_Stile_{i}", (p.x + n.x * 0.055, p.y + n.y * 0.055, 0.58), (0.09, 0.04, 1.00), mats["walnut"], bevel=0.006, rot=(0, 0, rot_z), parent=room)

    build_wainscot_wall("Wainscot_Left", (-17.44, -9.2), (-17.44, 5.08), (1, 0, 0), 18, math.pi / 2)
    build_wainscot_wall("Wainscot_BackL", (-17.40, 5.08), (-1.50, 5.08), (0, -1, 0), 20, 0.0)
    build_wainscot_wall("Wainscot_BackR", (3.85, 5.08), (9.55, 5.08), (0, -1, 0), 7, 0.0)
    build_wainscot_wall("Wainscot_Right", (9.59, 5.08), (9.59, -9.2), (-1, 0, 0), 18, -math.pi / 2)

    # Fluted Pilasters + Gold Diamond Medallions on Walls
    for px in (-14.5, -11.8, -9.1, -6.4, -3.7, -1.6, 4.1, 6.7, 9.6):
        add_box(f"BackPilaster_{px}", (px, 5.05, 2.75), (0.28, 0.14, 5.45), mats["ebony"], bevel=0.01, parent=room)
    for dx in (-13.15, -10.45, -7.75, -5.05, -2.65, 5.40):
        if THEME == "sakura":
            add_box(f"BackSakuraPanel_{dx}", (dx, 5.085, 3.10), (1.68, 0.025, 2.86), mats["sakura_wall"], bevel=0.004, parent=room)
        elif THEME == "imperial":
            add_box(f"BackCreamPanel_{dx}", (dx, 5.085, 3.10), (1.68, 0.025, 2.86), mats["travertine"], bevel=0.004, parent=room)
        if THEME == "roppongi":
            for dz_r in (2.30, 3.10, 3.90):
                d_s = 0.24
                off = d_s * 0.5
                add_box(f"BackNeonTL_{dx}_{dz_r}", (dx - off * 0.707, 5.06, dz_r + off * 0.707), (d_s, 0.025, 0.026), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
                add_box(f"BackNeonTR_{dx}_{dz_r}", (dx + off * 0.707, 5.06, dz_r + off * 0.707), (d_s, 0.025, 0.026), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackNeonBL_{dx}_{dz_r}", (dx - off * 0.707, 5.06, dz_r - off * 0.707), (d_s, 0.025, 0.026), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(45), 0), parent=room)
                add_box(f"BackNeonBR_{dx}_{dz_r}", (dx + off * 0.707, 5.06, dz_r - off * 0.707), (d_s, 0.025, 0.026), mats["neon_cyan"], bevel=0.002, rot=(0, math.radians(-45), 0), parent=room)
        elif THEME != "sakura":
            dm = add_box(f"BackDiamond_{dx}", (dx, 5.07, 3.05), (0.30, 0.04, 0.30), mats["antique_gold"], bevel=0.006, rot=(0, math.radians(45), 0), parent=room)
            dm.scale = (1.0, 1.0, 1.55)
            dm_in = add_box(f"BackDiamondIn_{dx}", (dx, 5.055, 3.05), (0.20, 0.03, 0.20), mats["crimson_ceiling"], bevel=0.004, rot=(0, math.radians(45), 0), parent=room)
            dm_in.scale = (1.0, 1.0, 1.55)
        f_col = mats["neon_cyan"] if THEME == "roppongi" else mats["brass"]
        add_box(f"BackFrameTop_{dx}", (dx, 5.08, 4.55), (1.75, 0.03, 0.04), f_col, bevel=0.004, parent=room)
        add_box(f"BackFrameBot_{dx}", (dx, 5.08, 1.65), (1.75, 0.03, 0.04), f_col, bevel=0.004, parent=room)
        add_box(f"BackFrameL_{dx}", (dx - 0.86, 5.08, 3.10), (0.04, 0.03, 2.90), f_col, bevel=0.004, parent=room)
        add_box(f"BackFrameR_{dx}", (dx + 0.86, 5.08, 3.10), (0.04, 0.03, 2.90), f_col, bevel=0.004, parent=room)
    for ly in (-2.2, 0.4, 3.0):
        add_box(f"LeftPilaster_{ly}", (-17.40, ly, 2.75), (0.14, 0.28, 5.45), mats["ebony"], bevel=0.01, parent=room)
        ldm = add_box(f"LeftDiamond_{ly}", (-17.42, ly + 1.3, 3.05), (0.04, 0.30, 0.30), mats["antique_gold"], bevel=0.006, rot=(math.radians(45), 0, 0), parent=room)
        ldm.scale = (1.0, 1.0, 1.55)
        ldm_in = add_box(f"LeftDiamondIn_{ly}", (-17.405, ly + 1.3, 3.05), (0.03, 0.20, 0.20), mats["crimson_ceiling"], bevel=0.004, rot=(math.radians(45), 0, 0), parent=room)
        ldm_in.scale = (1.0, 1.0, 1.55)
        add_box(f"LeftFrameTop_{ly}", (-17.43, ly + 1.3, 4.55), (0.03, 1.85, 0.04), mats["brass"], bevel=0.004, parent=room)
        add_box(f"LeftFrameBot_{ly}", (-17.43, ly + 1.3, 1.65), (0.03, 1.85, 0.04), mats["brass"], bevel=0.004, parent=room)
        add_box(f"LeftFrameL_{ly}", (-17.43, ly + 0.38, 3.10), (0.03, 0.04, 2.90), mats["brass"], bevel=0.004, parent=room)
        add_box(f"LeftFrameR_{ly}", (-17.43, ly + 2.22, 3.10), (0.03, 0.04, 2.90), mats["brass"], bevel=0.004, parent=room)

    # Staff Door (back-right)
    sd_x, sd_y, sd_z = 8.15, 5.04, 0.95
    add_box("StaffDoor_JambL", (sd_x - 0.45, sd_y - 0.02, sd_z + 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_JambR", (sd_x + 0.45, sd_y - 0.02, sd_z + 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Header", (sd_x, sd_y - 0.02, sd_z + 2.26), (0.98, 0.10, 0.09), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Leaf", (sd_x, sd_y - 0.01, sd_z + 1.12), (0.82, 0.06, 2.20), mats["walnut"], bevel=0.008, parent=room)
    add_cyl("StaffDoor_PortholeRim", (sd_x, sd_y - 0.05, sd_z + 1.52), 0.13, 0.04, mats["brass"], segs=24, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("StaffDoor_PortholeGlass", (sd_x, sd_y - 0.055, sd_z + 1.52), 0.10, 0.04, mats["glass_dark"], segs=24, rot=(math.pi / 2, 0, 0), parent=room)

    # Right Double Entrance Doors + Hostess Podium + Velvet Ropes
    dd_x, dd_y, dd_z = 9.52, 0.45, 0.45
    add_box("EntranceDoor_JambL", (dd_x - 0.02, dd_y - 0.88, dd_z + 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_JambR", (dd_x - 0.02, dd_y + 0.88, dd_z + 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_Header", (dd_x - 0.02, dd_y, dd_z + 2.60), (0.12, 1.86, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafL", (dd_x - 0.01, dd_y - 0.42, dd_z + 1.28), (0.06, 0.78, 2.50), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafR", (dd_x - 0.01, dd_y + 0.42, dd_z + 1.28), (0.06, 0.78, 2.50), mats["walnut"], bevel=0.01, parent=room)
    for dy_off in (-0.42, 0.42):
        add_box(f"EntranceDoor_PanelTop_{dy_off}", (dd_x - 0.045, dd_y + dy_off, dd_z + 1.78), (0.03, 0.56, 0.92), mats["brass"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelTopIn_{dy_off}", (dd_x - 0.055, dd_y + dy_off, dd_z + 1.78), (0.02, 0.46, 0.82), mats["walnut"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBot_{dy_off}", (dd_x - 0.045, dd_y + dy_off, dd_z + 0.68), (0.03, 0.56, 0.82), mats["brass"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBotIn_{dy_off}", (dd_x - 0.055, dd_y + dy_off, dd_z + 0.68), (0.02, 0.46, 0.72), mats["walnut"], bevel=0.006, parent=room)
    add_cyl("EntranceDoor_HandleL", (dd_x - 0.07, dd_y - 0.08, dd_z + 1.12), 0.020, 0.58, mats["brass"], parent=room)
    add_cyl("EntranceDoor_HandleR", (dd_x - 0.07, dd_y + 0.08, dd_z + 1.12), 0.020, 0.58, mats["brass"], parent=room)
    # Warm entrance sconce fill light
    elt = bpy.data.lights.new("EntranceDoor_Fill", type='POINT')
    elt.energy = 105.0
    elt.color = (1.0, 0.78, 0.48)
    elt.shadow_soft_size = 0.40
    elt_obj = bpy.data.objects.new("EntranceDoor_Fill", elt)
    elt_obj.location = (8.35, 0.65, 2.85)
    elt_obj.parent = room
    bpy.context.collection.objects.link(elt_obj)

    pod_x, pod_y = 8.95, -1.20
    add_box("HostessPodium_Base", (pod_x, pod_y, 0.05), (0.64, 0.58, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("HostessPodium_Body", (pod_x, pod_y, 0.56), (0.56, 0.50, 0.94), mats["walnut"], bevel=0.012, parent=room)
    add_box("HostessPodium_Top", (pod_x, pod_y, 1.06), (0.62, 0.56, 0.06), mats["walnut"], bevel=0.012, parent=room)

    # Velvet Rope Stanchions on right
    for si, sy in enumerate((-2.35, -1.65, -0.95)):
        add_cyl(f"Stanchion_Base_{si}", (8.45, sy, 0.025), 0.14, 0.05, mats["brass"], segs=20, parent=room)
        add_cyl(f"Stanchion_Post_{si}", (8.45, sy, 0.48), 0.025, 0.88, mats["brass"], segs=14, parent=room)
        add_sphere(f"Stanchion_Ball_{si}", (8.45, sy, 0.94), 0.045, mats["brass"], segs=14, rings=10, parent=room)
    add_cyl("VelvetRope_1", (8.45, -2.00, 0.78), 0.025, 0.70, mats["velvet"], segs=12, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("VelvetRope_2", (8.45, -1.30, 0.78), 0.025, 0.70, mats["velvet"], segs=12, rot=(math.pi / 2, 0, 0), parent=room)

    # Wall Sconces centered cleanly on the pilasters (never overlapping gold frames or diamonds!)
    sconce_specs = [
        ((-9.10, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-6.40, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-3.70, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-1.60, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((4.10, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((6.70, 4.96, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((9.49, 2.40, 2.85), (0, 0, math.pi / 2), (-1, 0, 0)),
    ]
    for idx, (pos, rot, nrm) in enumerate(sconce_specs):
        px, py, pz = pos
        nx, ny, nz = nrm
        add_cyl(f"Sconce_{idx}_Plate", (px, py, pz), 0.085, 0.03, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cyl(f"Sconce_{idx}_Arm", (px + nx * 0.08, py + ny * 0.08, pz + 0.02), 0.016, 0.14, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cone(f"Sconce_{idx}_Shade", (px + nx * 0.16, py + ny * 0.16, pz + 0.11), 0.055, 0.095, 0.19, mats["sconce_glow"], segs=24, parent=room)
        lt = bpy.data.lights.new(f"SconceLight_{idx}", type='POINT')
        lt.energy = 38.0
        lt.color = (1.0, 0.76, 0.42)
        lt.shadow_soft_size = 0.25
        lt_obj = bpy.data.objects.new(f"SconceLight_{idx}", lt)
        lt_obj.location = (px + nx * 0.26, py + ny * 0.26, pz + 0.14)
        lt_obj.parent = room
        bpy.context.collection.objects.link(lt_obj)

    return room


def build_chandeliers_and_disco(mats):
    grp = bpy.data.objects.new("Ceiling_Chandeliers", None)
    bpy.context.collection.objects.link(grp)
    # 4 Ornate Tiered Crystal Chandeliers (center bay kept clear!)
    add_cyl("DiscoBall_Rod", (1.75, -0.45, 5.25), 0.028, 1.40, mats["brass"], segs=12, parent=grp)
    add_sphere("DiscoBall_Sphere", (1.75, -0.45, 4.48), 0.52, mats["disco"], segs=28, rings=16, parent=grp)
    for i, (cx, cy, cz) in enumerate(((-6.2, 0.9, 4.55), (-2.2, 1.6, 4.62), (5.3, 1.6, 4.62), (8.6, 0.9, 4.55))):
        scale_c = 1.45 if i in (0, 3) else 1.25
        add_cyl(f"Chand_{i}_Stem", (cx, cy, cz + 0.72), 0.028, 1.45, mats["brass"], segs=12, parent=grp)
        add_cyl(f"Chand_{i}_CrownRing", (cx, cy, cz + 0.36), 0.22 * scale_c, 0.035, mats["brass"], segs=18, parent=grp)
        for cr_i in range(6):
            ang_c = cr_i * (2 * math.pi / 6)
            add_cone(f"Chand_{i}_CrownDrop_{cr_i}", (cx + math.cos(ang_c) * 0.20 * scale_c, cy + math.sin(ang_c) * 0.20 * scale_c, cz + 0.24), 0.022 * scale_c, 0.004, 0.14 * scale_c, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        add_cyl(f"Chand_{i}_Ring1", (cx, cy, cz + 0.02), 0.62 * scale_c, 0.04, mats["brass"], segs=24, parent=grp)
        add_cyl(f"Chand_{i}_Ring2", (cx, cy, cz - 0.22), 0.40 * scale_c, 0.04, mats["brass"], segs=20, parent=grp)
        add_cyl(f"Chand_{i}_Ring3", (cx, cy, cz - 0.42), 0.20 * scale_c, 0.035, mats["brass"], segs=16, parent=grp)
        for c_i in range(12):
            ang = c_i * (2 * math.pi / 12)
            ca, sa = math.cos(ang), math.sin(ang)
            add_box(f"Chand_{i}_Arm_{c_i}", (cx + ca * 0.34 * scale_c, cy + sa * 0.34 * scale_c, cz + 0.02), (0.58 * scale_c, 0.02, 0.025), mats["brass"], bevel=0.003, rot=(0, 0, ang), parent=grp)
            add_sphere(f"Chand_{i}_Bulb_{c_i}", (cx + ca * 0.60 * scale_c, cy + sa * 0.60 * scale_c, cz + 0.11), 0.042 * scale_c, mats["sconce_glow"], segs=10, rings=8, parent=grp)
            add_cone(f"Chand_{i}_Drop_{c_i}", (cx + ca * 0.56 * scale_c, cy + sa * 0.56 * scale_c, cz - 0.14), 0.030 * scale_c, 0.004, 0.24 * scale_c, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        for c_i in range(8):
            ang = c_i * (2 * math.pi / 8)
            add_cone(f"Chand_{i}_Drop2_{c_i}", (cx + math.cos(ang) * 0.36 * scale_c, cy + math.sin(ang) * 0.36 * scale_c, cz - 0.36), 0.028 * scale_c, 0.004, 0.20 * scale_c, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        c_glow = mats["crystal_glow"]
        c_lt = (1.0, 0.80, 0.52)
        if THEME == "roppongi":
            is_c = (i < 2)
            c_glow = mats["neon_cyan"] if is_c else mats["neon_magenta"]
            c_lt = (0.14, 0.88, 1.0) if is_c else (1.0, 0.20, 0.84)
        elif THEME == "sakura":
            c_glow = mats["sakura_shoji_glow"]
            c_lt = (1.0, 0.72, 0.80)
        add_cone(f"Chand_{i}_Finial", (cx, cy, cz - 0.56), 0.055 * scale_c, 0.005, 0.18 * scale_c, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        add_sphere(f"Chand_{i}_CoreGlow", (cx, cy, cz - 0.12), 0.14 * scale_c, c_glow, segs=14, rings=10, scale=(1.2, 1.2, 0.8), parent=grp)
        lt = bpy.data.lights.new(f"ChandLight_{i}", type='POINT')
        lt.energy = 90.0
        lt.color = c_lt
        lt.shadow_soft_size = 0.55
        lt_obj = bpy.data.objects.new(f"ChandLight_{i}", lt)
        lt_obj.location = (cx, cy, cz - 0.15)
        lt_obj.parent = grp
        bpy.context.collection.objects.link(lt_obj)


def build_grand_piano_stage(mats):
    g = bpy.data.objects.new("GrandPiano_Stage", None)
    bpy.context.collection.objects.link(g)
    g.location = (-6.85, 4.10, 0.95)
    g.scale = (1.12, 1.06, 1.15)
    g.rotation_euler = (0.0, 0.0, math.radians(-26.0))

    # Slim flush velvet rug directly on Level 3 terrace (no protruding marble steps behind CurvedBooth_2!)
    add_box("GrandPiano_Rug", (0.0, -0.10, 0.015), (2.20, 2.10, 0.03), mats["velvet"], bevel=0.008, parent=g)
    pz = 0.03
    rim_pts = [
        (-0.74, -0.45), (-0.74, 0.35), (-0.65, 0.85), (-0.38, 1.12),
        (-0.02, 1.12), (0.20, 0.85), (0.28, 0.42), (0.50, 0.05),
        (0.72, -0.18), (0.74, -0.45)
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

    make_piano_slab("GrandPiano_Body", rim_pts, pz + 0.68, pz + 0.94, mats["ebony"])
    make_piano_slab("GrandPiano_GoldRim", rim_pts, pz + 0.93, pz + 0.955, mats["brass"])
    lid = make_piano_slab("GrandPiano_Lid", rim_pts, 0.0, 0.035, mats["ebony"])
    lid.location = (0.0, 0.0, pz + 0.96)
    lid.rotation_euler = (0.0, math.radians(-26.0), 0.0)
    # Brass lid prop stick
    add_cyl("GrandPiano_Prop", (0.48, -0.08, pz + 1.18), 0.014, 0.56, mats["brass"], segs=10, rot=(0, math.radians(-14), 0), parent=g)
    # Keybed, cheek blocks, 88 keys & music desk
    add_box("GrandPiano_Keybed", (0.0, -0.60, pz + 0.69), (1.48, 0.38, 0.11), mats["ebony"], bevel=0.012, parent=g)
    add_box("GrandPiano_CheekL", (-0.70, -0.62, pz + 0.78), (0.08, 0.34, 0.09), mats["ebony"], bevel=0.008, parent=g)
    add_box("GrandPiano_CheekR", (0.70, -0.62, pz + 0.78), (0.08, 0.34, 0.09), mats["ebony"], bevel=0.008, parent=g)
    add_box("GrandPiano_Keys", (0.0, -0.64, pz + 0.755), (1.30, 0.22, 0.03), mats["ivory"], bevel=0.002, parent=g)
    for k in range(28):
        if k % 7 not in (2, 6):
            add_box(f"GrandPiano_BlackKey_{k}", (-0.58 + k * 0.043, -0.58, pz + 0.775), (0.018, 0.12, 0.02), mats["ebony"], bevel=0.002, parent=g)
    add_box("GrandPiano_MusicDesk", (0.0, -0.44, pz + 1.05), (0.58, 0.02, 0.22), mats["ebony"], bevel=0.005, rot=(math.radians(-18), 0, 0), parent=g)
    add_box("GrandPiano_Sheet", (0.0, -0.46, pz + 1.06), (0.42, 0.015, 0.18), mats["ivory"], bevel=0.002, rot=(math.radians(-18), 0, 0), parent=g)
    # 3 Tapered legs + brass casters + pedal lyre
    for lx, ly in ((-0.64, -0.60), (0.64, -0.60), (-0.18, 0.86)):
        add_cone(f"GrandPiano_Leg_{lx}_{ly}", (lx, ly, pz + 0.34), 0.038, 0.068, 0.68, mats["ebony"], segs=16, parent=g)
        add_cyl(f"GrandPiano_Caster_{lx}_{ly}", (lx, ly, pz + 0.025), 0.038, 0.05, mats["brass"], segs=14, parent=g)
    add_box("GrandPiano_PedalLyre", (0.0, -0.46, pz + 0.32), (0.18, 0.04, 0.62), mats["ebony"], bevel=0.006, parent=g)
    add_box("GrandPiano_Pedals", (0.0, -0.48, pz + 0.05), (0.20, 0.12, 0.03), mats["brass"], bevel=0.004, parent=g)
    # Tufted leather piano bench
    add_box("GrandPiano_BenchTop", (0.0, -1.08, pz + 0.47), (0.82, 0.34, 0.07), mats["ebony"], bevel=0.015, parent=g)
    for bx in (-0.34, 0.34):
        add_box(f"GrandPiano_BenchLeg_{bx}", (bx, -1.08, pz + 0.23), (0.06, 0.28, 0.44), mats["ebony"], bevel=0.006, parent=g)
    # Dedicated warm spotlight illuminating grand piano & marble stage
    plt = bpy.data.lights.new("PianoStage_Spot", type='POINT')
    plt.energy = 175.0
    plt.color = (1.0, 0.85, 0.62)
    plt.shadow_soft_size = 0.50
    plt_obj = bpy.data.objects.new("PianoStage_Spot", plt)
    plt_obj.location = (0.0, -0.8, 2.8)
    plt_obj.parent = g
    bpy.context.collection.objects.link(plt_obj)


def build_champagne_fountain(mats):
    cf = bpy.data.objects.new("Champagne_Fountain", None)
    bpy.context.collection.objects.link(cf)
    cf.location = (-3.65, 3.90, 0.95)
    cf.scale = (1.32, 1.32, 1.32)
    # Ornate Fluted White Marble Pedestal with 12 fluted ribs & stepped brass collars
    add_cyl("Champagne_PedBase", (0.0, 0.0, 0.06), 0.52, 0.12, mats["travertine"], segs=24, parent=cf)
    add_cyl("Champagne_PedBaseTrim", (0.0, 0.0, 0.13), 0.46, 0.03, mats["brass"], segs=24, parent=cf)
    add_cyl("Champagne_PedBody", (0.0, 0.0, 0.54), 0.34, 0.84, mats["travertine"], segs=20, parent=cf)
    for f_i in range(12):
        fang = f_i * (2 * math.pi / 12)
        add_cyl(f"Champagne_PedFlute_{f_i}", (math.cos(fang) * 0.34, math.sin(fang) * 0.34, 0.54), 0.028, 0.78, mats["travertine"], segs=8, parent=cf)
    add_cyl("Champagne_PedBrass", (0.0, 0.0, 0.96), 0.42, 0.035, mats["brass"], segs=24, parent=cf)
    add_cyl("Champagne_PedCap", (0.0, 0.0, 1.01), 0.50, 0.08, mats["travertine"], segs=24, parent=cf)
    add_cyl("Champagne_PedTopBrass", (0.0, 0.0, 1.055), 0.51, 0.02, mats["brass"], segs=24, parent=cf)

    # Ring of 12 Crystal Champagne Coupes around the base of the fountain
    for c_i in range(12):
        cang = c_i * (2 * math.pi / 12)
        cx_c, cy_c = math.cos(cang) * 0.41, math.sin(cang) * 0.41
        add_cyl(f"ChampBaseCoupeFoot_{c_i}", (cx_c, cy_c, 1.07), 0.026, 0.008, mats["crystal_glass"], segs=10, parent=cf)
        add_cyl(f"ChampBaseCoupeStem_{c_i}", (cx_c, cy_c, 1.105), 0.005, 0.065, mats["crystal_glass"], segs=8, parent=cf)
        add_cone(f"ChampBaseCoupeBowl_{c_i}", (cx_c, cy_c, 1.155), 0.010, 0.042, 0.042, mats["crystal_glass"], segs=12, parent=cf)
        add_cone(f"ChampBaseCoupeLiq_{c_i}", (cx_c, cy_c, 1.158), 0.008, 0.037, 0.030, mats["champagne_liquid"], segs=12, parent=cf)

    # Detailed 5-Tier Crystal Champagne Fountain with crystal prism fringes & sparkling cascades
    add_cyl("Champagne_CoreSpire", (0.0, 0.0, 1.66), 0.046, 1.24, mats["crystal_glass"], segs=18, parent=cf)
    add_cone("Champagne_TopSpire", (0.0, 0.0, 2.34), 0.038, 0.004, 0.16, mats["crystal_glass"], segs=12, parent=cf)
    add_sphere("Champagne_Finial", (0.0, 0.0, 2.42), 0.055, mats["crystal_glow"], segs=14, rings=10, parent=cf)
    tiers = [
        (0.46, 1.18, 16, 18),
        (0.37, 1.44, 14, 14),
        (0.28, 1.69, 12, 12),
        (0.20, 1.93, 10, 10),
        (0.12, 2.15, 8, 8),
    ]
    for t_idx, (rad, z_t, n_streams, n_drops) in enumerate(tiers):
        add_cone(f"Champagne_Bowl_{t_idx}", (0.0, 0.0, z_t), rad * 0.42, rad, 0.095, mats["crystal_glass"], segs=28, parent=cf)
        add_cyl(f"Champagne_Pool_{t_idx}", (0.0, 0.0, z_t + 0.034), rad * 0.91, 0.026, mats["champagne_liquid"], segs=24, parent=cf)
        add_cyl(f"Champagne_Rim_{t_idx}", (0.0, 0.0, z_t + 0.048), rad * 1.02, 0.018, mats["brass"], segs=28, parent=cf)
        # Hanging crystal prism drop fringe under each tier
        for d_i in range(n_drops):
            dang = d_i * (2 * math.pi / n_drops)
            add_cone(f"Champagne_Drop_{t_idx}_{d_i}", (math.cos(dang) * rad * 0.94, math.sin(dang) * rad * 0.94, z_t - 0.025), 0.014, 0.003, 0.065, mats["crystal_glass"], segs=6, rot=(math.pi, 0, 0), parent=cf)
        if t_idx > 0:
            prev_z = tiers[t_idx - 1][1] + 0.03
            stream_h = z_t - prev_z
            for s_i in range(n_streams):
                ang = s_i * (2 * math.pi / n_streams) + t_idx * 0.25
                add_cyl(f"Champagne_Stream_{t_idx}_{s_i}", (math.cos(ang) * rad * 0.95, math.sin(ang) * rad * 0.95, prev_z + stream_h * 0.5), 0.008, stream_h, mats["champagne_liquid"], segs=6, parent=cf)
                add_sphere(f"Champagne_Splash_{t_idx}_{s_i}", (math.cos(ang) * rad * 0.95, math.sin(ang) * rad * 0.95, prev_z + 0.02), 0.018, mats["crystal_glow"], segs=8, rings=6, parent=cf)
    clt = bpy.data.lights.new("ChampagneTower_Glow", type='POINT')
    clt.energy = 60.0
    clt.color = (1.0, 0.88, 0.65)
    clt.shadow_soft_size = 0.25
    clt_obj = bpy.data.objects.new("ChampagneTower_Glow", clt)
    clt_obj.location = (0.0, -0.45, 1.85)
    clt_obj.parent = cf
    bpy.context.collection.objects.link(clt_obj)


def add_realistic_bottle(name, loc, height, radius, glass_mat, foil_mat, label_mat, style, parent):
    """Build a realistic lathed glass bottle with curved shoulder, tapered neck, foil capsule, and front label."""
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    if style == 0:  # Bordeaux tall wine/spirit
        profile = [(0.0, radius*0.95), (0.58, radius), (0.68, radius*0.86), (0.76, radius*0.42), (0.94, radius*0.36), (0.97, radius*0.44), (1.0, radius*0.38)]
    elif style == 1:  # Cognac rounded decanter
        profile = [(0.0, radius*0.85), (0.25, radius*1.12), (0.52, radius*1.08), (0.68, radius*0.60), (0.88, radius*0.35), (0.96, radius*0.45), (1.0, radius*0.38)]
    elif style == 2:  # Champagne sloped shoulder
        profile = [(0.0, radius*0.96), (0.42, radius*1.02), (0.66, radius*0.72), (0.86, radius*0.36), (0.96, radius*0.44), (1.0, radius*0.38)]
    else:  # Whiskey broad shoulder
        profile = [(0.0, radius*1.04), (0.54, radius*1.06), (0.63, radius*0.92), (0.72, radius*0.40), (0.94, radius*0.38), (1.0, radius*0.44)]

    segs = 14
    rings = []
    for t_z, r_cur in profile:
        z_cur = t_z * height
        ring = [bm.verts.new((math.cos(i * 2 * math.pi / segs) * r_cur, math.sin(i * 2 * math.pi / segs) * r_cur, z_cur)) for i in range(segs)]
        rings.append(ring)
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

    # Gold/crimson foil capsule & cream front paper label
    add_cyl(f"{name}_Foil", (loc[0], loc[1], loc[2] + height * 0.90), radius * 0.41, height * 0.21, foil_mat, segs=12, parent=parent)
    add_cyl(f"{name}_Label", (loc[0], loc[1], loc[2] + height * 0.34), radius * 1.03, height * 0.28, label_mat, segs=14, parent=parent)
    return obj


def build_koi_bar(mats):
    bar = bpy.data.objects.new("Koi_Grand_Bar", None)
    bpy.context.collection.objects.link(bar)
    bx, by = 2.00, 4.55
    # Sits on Level 3 Grand Stage Terrace (z=0.95m) — LONGER 8.2m Bar matching concept art!
    dais_z = 0.95

    add_box("BackBar_Base", (bx, by + 0.30, dais_z + 0.48), (8.20, 0.50, 0.96), mats["walnut"], bevel=0.012, parent=bar)
    add_box("BackBar_Back", (bx, by + 0.50, dais_z + 1.85), (8.20, 0.08, 1.95), mats["walnut"], bevel=0.008, parent=bar)
    add_box("BackBar_Crown", (bx, by + 0.28, dais_z + 2.90), (8.45, 0.56, 0.16), mats["walnut"], bevel=0.015, parent=bar)
    for i, px in enumerate((-3.98, -1.33, 1.33, 3.98)):
        add_box(f"BackBar_Pilaster_{i}", (bx + px, by + 0.22, dais_z + 1.88), (0.18, 0.36, 1.96), mats["walnut"], bevel=0.01, parent=bar)

    rng = random.Random(202)
    bottle_mats = [mats["bottle_amber"], mats["bottle_green"], mats["bottle_ruby"], mats["bottle_clear"]]
    for bay in range(3):
        cx = bx + (-2.65 + bay * 2.65)
        b_gl = mats["bar_backlight"]
        if THEME == "roppongi":
            b_gl = mats["bar_backlight_cyan"] if bay == 0 else mats["bar_backlight_magenta"]
        add_box(f"BackBar_Glow_{bay}", (cx, by + 0.44, dais_z + 1.82), (2.42, 0.03, 1.65), b_gl, bevel=0.0, parent=bar)
        add_box(f"BackBar_ArchTop_{bay}", (cx, by + 0.28, dais_z + 2.68), (2.46, 0.24, 0.14), mats["walnut"], bevel=0.012, parent=bar)
        add_box(f"BackBar_ArchTrim_{bay}", (cx, by + 0.22, dais_z + 2.60), (2.36, 0.05, 0.04), mats["brass"], bevel=0.005, parent=bar)
        add_box(f"BackBar_CorbelL_{bay}", (cx - 1.05, by + 0.28, dais_z + 2.50), (0.22, 0.24, 0.22), mats["walnut"], bevel=0.015, parent=bar)
        add_box(f"BackBar_CorbelR_{bay}", (cx + 1.05, by + 0.28, dais_z + 2.50), (0.22, 0.24, 0.22), mats["walnut"], bevel=0.015, parent=bar)
        for sh in range(3):
            sz = dais_z + 1.24 + sh * 0.46
            add_box(f"BackBar_Shelf_{bay}_{sh}", (cx, by + 0.32, sz), (2.44, 0.28, 0.04), mats["walnut"], bevel=0.006, parent=bar)
            for b in range(11):
                bot_x = cx - 1.02 + b * 0.20 + rng.uniform(-0.02, 0.02)
                bm_mat = bottle_mats[(bay * 11 + sh * 3 + b) % len(bottle_mats)]
                bh = rng.uniform(0.24, 0.34)
                brad = rng.uniform(0.034, 0.044)
                style = (bay + sh + b) % 4
                foil = mats["brass"] if (b % 2 == 0) else mats["velvet"]
                add_realistic_bottle(f"Bottle_{bay}_{sh}_{b}", (bot_x, by + 0.29, sz + 0.02), bh, brad, bm_mat, foil, mats["ivory"], style, bar)

    fy = by - 0.95
    add_box("FrontBar_Base", (bx, fy, dais_z + 0.14), (8.10, 0.62, 0.28), mats["walnut"], bevel=0.01, parent=bar)
    add_box("FrontBar_KoiBackWall", (bx, fy + 0.21, dais_z + 0.72), (7.84, 0.05, 0.82), mats["koi_water_glow"], bevel=0.0, parent=bar)
    add_box("FrontBar_KoiBed", (bx, fy - 0.02, dais_z + 0.31), (7.84, 0.46, 0.04), mats["marble_dark"], bevel=0.0, parent=bar)
    rng_k = random.Random(404)
    for kp in range(48):
        px_k = bx - 3.68 + kp * 0.156 + rng_k.uniform(-0.03, 0.03)
        py_k = fy + rng_k.uniform(-0.08, 0.12)
        ph_k = rng_k.uniform(0.22, 0.44)
        add_cone(f"KoiPlant_{kp}", (px_k, py_k, dais_z + 0.33 + ph_k * 0.5), 0.048, 0.008, ph_k, mats["bottle_green"], segs=6, rot=(rng_k.uniform(-0.18, 0.18), rng_k.uniform(-0.22, 0.22), 0), parent=bar)
    koi_specs = [
        (-3.25, -0.02, 0.86, 0.34, 0.08, mats["koi_orange"], mats["koi_white"]),
        (-2.45, -0.06, 0.95, 0.30, -0.15, mats["koi_white"], mats["koi_orange"]),
        (-1.65, 0.00, 0.80, 0.36, 0.12, mats["koi_orange"], mats["koi_gold"]),
        (-0.85, -0.05, 0.94, 0.32, -0.08, mats["koi_gold"], mats["koi_white"]),
        (-0.10, 0.00, 0.86, 0.35, 0.10, mats["koi_orange"], mats["koi_white"]),
        (0.65, -0.04, 0.95, 0.30, -0.12, mats["koi_white"], mats["koi_orange"]),
        (1.45, 0.01, 0.82, 0.34, 0.14, mats["koi_gold"], mats["koi_orange"]),
        (2.25, -0.05, 0.92, 0.32, -0.10, mats["koi_orange"], mats["koi_white"]),
        (3.05, 0.00, 0.85, 0.30, 0.12, mats["koi_white"], mats["koi_orange"]),
    ]
    for ki, (kx_o, ky_o, kz_o, klen, krot, kmat, smat) in enumerate(koi_specs):
        add_sphere(f"KoiFish_Body_{ki}", (bx + kx_o, fy + ky_o, dais_z + kz_o), klen * 0.22, kmat, segs=12, rings=8, scale=(2.3, 0.72, 0.95), parent=bar)
        add_sphere(f"KoiFish_Spot_{ki}", (bx + kx_o + klen * 0.12, fy + ky_o - 0.015, dais_z + kz_o + 0.015), klen * 0.11, smat, segs=10, rings=6, scale=(1.5, 0.65, 0.85), parent=bar)
        add_cone(f"KoiFish_Tail_{ki}", (bx + kx_o - klen * 0.50, fy + ky_o, dais_z + kz_o), 0.068, 0.01, 0.12, smat, segs=6, rot=(0, math.pi / 2, krot), parent=bar)
    add_box("FrontBar_KoiGlassFront", (bx, fy - 0.27, dais_z + 0.72), (7.90, 0.025, 0.86), mats["aquarium_glass"], bevel=0.004, parent=bar)
    add_box("FrontBar_KoiBrassBot", (bx, fy - 0.28, dais_z + 0.29), (7.96, 0.04, 0.035), mats["brass"], bevel=0.004, parent=bar)
    add_box("FrontBar_KoiSideL", (bx - 3.96, fy - 0.02, dais_z + 0.72), (0.08, 0.56, 0.86), mats["walnut"], bevel=0.008, parent=bar)
    add_box("FrontBar_KoiSideR", (bx + 3.96, fy - 0.02, dais_z + 0.72), (0.08, 0.56, 0.86), mats["walnut"], bevel=0.008, parent=bar)
    add_box("FrontBar_Top", (bx, fy, dais_z + 1.18), (8.24, 0.74, 0.08), mats["marble_dark"], bevel=0.012, parent=bar)
    add_box("FrontBar_BrassTrim", (bx, fy - 0.34, dais_z + 1.14), (8.20, 0.04, 0.04), mats["brass"], bevel=0.005, parent=bar)

    for s_i, sx in enumerate((-3.10, -1.86, -0.62, 0.62, 1.86, 3.10)):
        st_x, st_y = bx + sx, fy - 0.66
        add_cyl(f"BarStool_{s_i}_Base", (st_x, st_y, dais_z + 0.02), 0.18, 0.04, mats["brass"], segs=20, parent=bar)
        add_cyl(f"BarStool_{s_i}_Stem", (st_x, st_y, dais_z + 0.36), 0.032, 0.66, mats["brass"], segs=14, parent=bar)
        add_cyl(f"BarStool_{s_i}_Seat", (st_x, st_y, dais_z + 0.72), 0.19, 0.10, mats["velvet"], segs=24, parent=bar)


def build_orchid_urn(mats):
    urn = bpy.data.objects.new("Orchid_Urn", None)
    bpy.context.collection.objects.link(urn)
    urn.location = (7.75, 3.55, 0.95)
    # Tall Tapered Nero-Marble & Gold Amphora Urn
    add_cyl("Urn_Base", (0.0, 0.0, 0.08), 0.28, 0.16, mats["brass"], segs=24, parent=urn)
    add_cone("Urn_BodyLow", (0.0, 0.0, 0.38), 0.22, 0.36, 0.44, mats["marble_dark"], segs=24, parent=urn)
    add_cone("Urn_BodyHigh", (0.0, 0.0, 0.84), 0.36, 0.26, 0.48, mats["marble_dark"], segs=24, parent=urn)
    add_cyl("Urn_GoldBand", (0.0, 0.0, 0.60), 0.365, 0.05, mats["brass"], segs=24, parent=urn)
    add_cyl("Urn_Rim", (0.0, 0.0, 1.10), 0.30, 0.06, mats["brass"], segs=24, parent=urn)
    # Broad glossy green basal leaves
    for li in range(8):
        lang = li * (2 * math.pi / 8)
        add_sphere(f"Orchid_Leaf_{li}", (math.cos(lang) * 0.26, math.sin(lang) * 0.26, 1.18), 0.11, mats["bottle_green"], segs=10, rings=6, scale=(2.1, 0.7, 0.22), parent=urn)
    # 9 Graceful Arched Orchid Sprays with lush 5-petal white/blush blossoms + rose-gold centers
    for sp in range(9):
        ang = sp * (2 * math.pi / 9) + 0.15
        ca, sa = math.cos(ang), math.sin(ang)
        for seg in range(7):
            t = (seg + 1) / 7.0
            rad = 0.08 + 0.64 * (t ** 0.85)
            bz = 1.18 + 1.05 * math.sin(t * math.pi * 0.68)
            ox, oy = ca * rad, sa * rad
            if seg > 0:
                add_cyl(f"Orchid_Stem_{sp}_{seg}", (ox * 0.88, oy * 0.88, bz - 0.06), 0.011, 0.16, mats["bottle_green"], segs=6, rot=(sa * 0.45, -ca * 0.45, 0), parent=urn)
            if seg >= 1:
                b_size = 0.066 * (1.15 - 0.35 * t)
                for pt in range(5):
                    pa = pt * (2 * math.pi / 5) + seg * 0.4
                    px_b = ox + math.cos(pa) * b_size * 0.88
                    py_b = oy + math.sin(pa) * b_size * 0.88
                    add_sphere(f"Orchid_Petal_{sp}_{seg}_{pt}", (px_b, py_b, bz), b_size * 0.72, mats["ivory"], segs=8, rings=6, scale=(1.15, 1.15, 0.45), parent=urn)
                add_sphere(f"Orchid_Core_{sp}_{seg}", (ox, oy, bz), b_size * 0.44, mats["orchid_center"], segs=8, rings=6, parent=urn)


def build_connected_booth_row(row_name, y_center, z_base, has_ottomans, mats):
    """3 connected Option A (3.25m x 2.25m) booths sharing dividers and 4 travertine pillars with colorful stained-glass globes."""
    row = bpy.data.objects.new(row_name, None)
    bpy.context.collection.objects.link(row)
    row.location = (1.75, y_center, z_base)

    bw = 3.25
    bd = 2.25
    total_w = bw * 3.0
    # Continuous back wall & raised top rail so exposed gold diamond frieze sits cleanly above velvet ribs!
    add_box(f"{row_name}_BackWall", (0.0, bd * 0.5 - 0.07, 0.62), (total_w, 0.14, 1.08), mats["walnut"], bevel=0.012, parent=row)
    add_box(f"{row_name}_BackTopRail", (0.0, bd * 0.5 - 0.07, 1.18), (total_w + 0.06, 0.18, 0.07), mats["walnut"], bevel=0.012, parent=row)
    add_box(f"{row_name}_Plinth", (0.0, 0.0, 0.05), (total_w + 0.08, bd + 0.06, 0.10), mats["walnut"], bevel=0.012, parent=row)
    # Gold diamond frieze cleanly exposed above velvet ribs (z = 1.05)!
    for d_i in range(18):
        dx = -total_w * 0.5 + 0.22 + d_i * ((total_w - 0.44) / 17.0)
        add_box(f"{row_name}_FriezeDiamond_{d_i}", (dx, bd * 0.5 - 0.145, 1.05), (0.14, 0.03, 0.14), mats["brass"], bevel=0.004, rot=(0, math.radians(45), 0), parent=row)

    # 4 shared divider walls + 4 travertine pillars + filigree globes
    for p_i in range(4):
        div_x = -total_w * 0.5 + p_i * bw
        add_box(f"{row_name}_Divider_{p_i}", (div_x, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=row)
        add_box(f"{row_name}_DividerTop_{p_i}", (div_x, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=row)

        px, py = div_x, -bd * 0.5 - 0.02
        add_box(f"{row_name}_PillarBase_{p_i}", (px, py, 0.05), (0.40, 0.40, 0.10), mats["travertine"], bevel=0.012, parent=row)
        add_box(f"{row_name}_PillarCol_{p_i}", (px, py, 0.56), (0.30, 0.30, 0.92), mats["travertine"], bevel=0.012, parent=row)
        add_box(f"{row_name}_PillarCap_{p_i}", (px, py, 1.05), (0.38, 0.38, 0.07), mats["travertine"], bevel=0.012, parent=row)
        add_cyl(f"{row_name}_Collar_{p_i}", (px, py, 1.11), 0.075, 0.05, mats["brass"], segs=20, parent=row)
        if THEME == "sakura":
            add_cyl(f"{row_name}_ShojiBot_{p_i}", (px, py, 1.15), 0.135, 0.03, mats["walnut"], segs=20, parent=row)
            add_cyl(f"{row_name}_ShojiBody_{p_i}", (px, py, 1.32), 0.125, 0.32, mats["sakura_shoji_glow"], segs=24, parent=row)
            add_cyl(f"{row_name}_ShojiTop_{p_i}", (px, py, 1.49), 0.138, 0.03, mats["walnut"], segs=20, parent=row)
        elif THEME == "roppongi":
            add_sphere(f"{row_name}_NeonOrb_{p_i}", (px, py, 1.29), 0.17, mats["neon_cyan"] if p_i % 2 == 0 else mats["neon_magenta"], segs=24, rings=14, parent=row)
        else:
            add_sphere(f"{row_name}_FiligreeGlobe_{p_i}", (px, py, 1.29), 0.17, mats["filigree_glow"], segs=28, rings=18, parent=row)

    # 3 booth bays
    v_row = mats["velvet_bronze"] if (THEME == "imperial" and z_base == 0.0) else mats["velvet"]
    for b_i in range(3):
        cx = -bw + b_i * bw
        add_box(f"{row_name}_SeatBack_{b_i}", (cx, bd * 0.5 - 0.34, 0.28), (bw - 0.28, 0.46, 0.24), v_row, bevel=0.035, parent=row)
        add_box(f"{row_name}_SeatL_{b_i}", (cx - bw * 0.5 + 0.32, -0.18, 0.28), (0.42, bd - 0.50, 0.24), v_row, bevel=0.035, parent=row)
        add_box(f"{row_name}_SeatR_{b_i}", (cx + bw * 0.5 - 0.32, -0.18, 0.28), (0.42, bd - 0.50, 0.24), v_row, bevel=0.035, parent=row)

        rib_w = (bw - 0.32) / 7.0
        for r_i in range(7):
            rx = cx - (bw - 0.32) * 0.5 + (r_i + 0.5) * rib_w
            add_box(f"{row_name}_BackRib_{b_i}_{r_i}", (rx, bd * 0.5 - 0.22, 0.68), (rib_w - 0.02, 0.18, 0.58), v_row, bevel=0.035, parent=row)

        ty = -0.14
        add_box(f"{row_name}_TableTop_{b_i}", (cx, ty, 0.68), (1.06, 0.66, 0.045), mats["marble_dark"], bevel=0.01, parent=row)
        if THEME == "roppongi":
            nc = mats["neon_cyan"] if (b_i % 2 == 0) else mats["neon_magenta"]
            add_cyl(f"{row_name}_NeonCoaster1_{b_i}", (cx - 0.24, ty - 0.10, 0.706), 0.085, 0.006, nc, segs=20, parent=row)
            add_cyl(f"{row_name}_NeonCoaster2_{b_i}", (cx + 0.24, ty + 0.10, 0.706), 0.085, 0.006, nc, segs=20, parent=row)
        add_box(f"{row_name}_TableTrim_{b_i}", (cx, ty, 0.645), (1.08, 0.68, 0.035), mats["brass"], bevel=0.008, parent=row)
        add_cyl(f"{row_name}_TableCol_{b_i}", (cx, ty, 0.36), 0.072, 0.56, mats["walnut"], segs=20, parent=row)
        add_cyl(f"{row_name}_TableFoot_{b_i}", (cx, ty, 0.12), 0.22, 0.05, mats["brass"], segs=24, parent=row)

        add_cyl(f"{row_name}_LampBase_{b_i}", (cx, ty + 0.08, 0.73), 0.045, 0.05, mats["brass"], segs=18, parent=row)
        add_cone(f"{row_name}_LampShade_{b_i}", (cx, ty + 0.08, 0.84), 0.088, 0.062, 0.12, mats["lamp_amber"], segs=20, parent=row)
        add_cyl(f"{row_name}_IceBucket_{b_i}", (cx + 0.32, ty - 0.06, 0.77), 0.064, 0.14, mats["brass"], segs=18, parent=row)
        add_cyl(f"{row_name}_IceBottle_{b_i}", (cx + 0.32, ty - 0.06, 0.86), 0.020, 0.10, mats["bottle_green"], segs=12, parent=row)
        for g_i, gx in enumerate((-0.26, -0.16)):
            add_cyl(f"{row_name}_FluteFoot_{b_i}_{g_i}", (cx + gx, ty - 0.04, 0.705), 0.024, 0.008, mats["bottle_clear"], segs=12, parent=row)
            add_cyl(f"{row_name}_FluteStem_{b_i}_{g_i}", (cx + gx, ty - 0.04, 0.745), 0.005, 0.075, mats["bottle_clear"], segs=8, parent=row)
            add_cone(f"{row_name}_FluteBowl_{b_i}_{g_i}", (cx + gx, ty - 0.04, 0.81), 0.008, 0.024, 0.075, mats["bottle_clear"], segs=12, parent=row)

        if has_ottomans:
            for o_i, ox in enumerate((-0.36, 0.36)):
                oy = -bd * 0.5 - 0.22
                add_box(f"{row_name}_OttomanBase_{b_i}_{o_i}", (cx + ox, oy, 0.06), (0.38, 0.38, 0.12), mats["walnut"], bevel=0.01, parent=row)
                add_box(f"{row_name}_OttomanCushion_{b_i}_{o_i}", (cx + ox, oy, 0.22), (0.40, 0.40, 0.22), v_row, bevel=0.042, parent=row)


def build_curved_left_booth(idx, loc, mats):
    """Curved semi-circular booth facing STRAIGHT FORWARD (-Y toward camera) with crimson plinth & gold rim."""
    b = bpy.data.objects.new(f"CurvedBooth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc

    add_cyl(f"CurvedBooth_{idx}_PlinthRim", (0.0, 0.0, 0.04), 1.98, 0.08, mats["brass"], segs=40, parent=b)
    add_cyl(f"CurvedBooth_{idx}_PlinthCarpet", (0.0, 0.0, 0.05), 1.92, 0.08, mats["velvet"], segs=40, parent=b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_Shell", 1.56, 1.72, 0.08, 1.00, 32, mats["walnut"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_TopRail", 1.54, 1.74, 1.00, 1.07, 32, mats["walnut"], b)

    for s in range(13):
        ang = math.radians(10 + s * (160.0 / 12.0))
        rot_z = ang - math.pi * 0.5
        add_box(f"CurvedBooth_{idx}_BackRib_{s}", (math.cos(ang) * 1.32, math.sin(ang) * 1.32, 0.66), (0.32, 0.18, 0.56), mats["velvet"], bevel=0.032, rot=(0, 0, rot_z), parent=b)
        add_box(f"CurvedBooth_{idx}_Seat_{s}", (math.cos(ang) * 1.12, math.sin(ang) * 1.12, 0.27), (0.38, 0.48, 0.22), mats["velvet"], bevel=0.032, rot=(0, 0, rot_z), parent=b)

    ty = 0.08
    add_cyl(f"CurvedBooth_{idx}_TableTop", (0.0, ty, 0.68), 0.62, 0.045, mats["marble_dark"], segs=32, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableTrim", (0.0, ty, 0.645), 0.635, 0.035, mats["brass"], segs=32, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableCol", (0.0, ty, 0.36), 0.072, 0.56, mats["walnut"], segs=20, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableFoot", (0.0, ty, 0.12), 0.22, 0.05, mats["brass"], segs=24, parent=b)
    add_cyl(f"CurvedBooth_{idx}_LampBase", (0.0, ty + 0.08, 0.73), 0.045, 0.05, mats["brass"], segs=18, parent=b)
    add_cone(f"CurvedBooth_{idx}_LampShade", (0.0, ty + 0.08, 0.84), 0.088, 0.060, 0.12, mats["lamp_amber"], segs=20, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBucket", (0.24, ty - 0.06, 0.77), 0.058, 0.13, mats["brass"], segs=18, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBottle", (0.24, ty - 0.06, 0.85), 0.018, 0.09, mats["bottle_green"], segs=12, parent=b)
    for g_i, gx in enumerate((-0.22, -0.12)):
        add_cyl(f"CurvedBooth_{idx}_FluteFoot_{g_i}", (gx, ty - 0.06, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=12, parent=b)
        add_cyl(f"CurvedBooth_{idx}_FluteStem_{g_i}", (gx, ty - 0.06, 0.745), 0.005, 0.075, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"CurvedBooth_{idx}_FluteBowl_{g_i}", (gx, ty - 0.06, 0.81), 0.008, 0.022, 0.075, mats["bottle_clear"], segs=12, parent=b)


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

    world = bpy.data.worlds.new("CabaretGrandWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.045, 0.025, 0.028, 1.0)
    bg.inputs["Strength"].default_value = 0.55

    cam_data = bpy.data.cameras.new("MainCamera")
    cam_data.lens = 18.5
    cam_data.sensor_width = 36.0
    cam_obj = bpy.data.objects.new("MainCamera", cam_data)
    cam_obj.location = (0.85, -12.00, 5.45)
    direction = Vector((0.85, 0.85, 1.35)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    fill = bpy.data.lights.new("WarmRoomFill", type='AREA')
    fill.energy = 380.0
    fill.color = (1.0, 0.84, 0.68)
    fill.size = 6.0
    fill_obj = bpy.data.objects.new("WarmRoomFill", fill)
    fill_obj.location = (0.0, -3.8, 3.70)
    fill_obj.rotation_euler = (math.radians(32), 0, 0)
    fill_obj.visible_camera = False
    fill_obj.visible_glossy = False
    bpy.context.collection.objects.link(fill_obj)


def main():
    clear_scene()
    texs = generate_textures()
    mats = {
        "damask": make_mat("DamaskCrimson_Mat", roughness=0.72, tex=texs["damask"], tex_scale=(5.2, 2.4), bump_strength=0.06),
        "walnut": make_mat("EspressoWalnut_Mat", roughness=0.38, tex=texs["walnut"], tex_scale=(2.6, 2.6), bump_strength=0.06),
        "velvet": make_mat("CrimsonVelvet_Mat", roughness=0.72, tex=texs["velvet"], tex_scale=(2.2, 2.2), bump_strength=0.08, sheen=0.70),
        "marble_dark": make_mat("NeroMarble_Mat", roughness=0.16, tex=texs["marble_dark"], tex_scale=(2.0, 2.0), bump_strength=0.02),
        "travertine": make_mat("CreamTravertine_Mat", roughness=0.34, tex=texs["travertine"], tex_scale=(1.5, 1.5), bump_strength=0.04),
        "runner": make_mat("CrimsonRunner_Mat", roughness=0.84, tex=texs["runner"], tex_scale=(1.0, 1.0), bump_strength=0.10),
        "koi_tank": make_mat("KoiAquarium_Mat", roughness=0.12, tex=texs["koi"], tex_scale=(1.0, 1.0), emission_color=(0.3, 0.85, 1.0, 1.0), emission_strength=1.45),
        "filigree_glow": make_mat("FiligreeGlobe_Mat", roughness=0.25, tex=texs["filigree"], tex_scale=(1.0, 1.0), emission_color=(1.0, 0.82, 0.44, 1.0), emission_strength=1.65),
        "brass": make_mat("BrushedBrass_Mat", base_color=(0.74, 0.54, 0.22, 1.0), roughness=0.28, metallic=0.88),
        "antique_gold": make_mat("AntiqueGold_Mat", base_color=(0.56, 0.38, 0.14, 1.0), roughness=0.46, metallic=0.84),
        "silver": make_mat("Silver_Mat", base_color=(0.82, 0.84, 0.88, 1.0), roughness=0.20, metallic=0.92),
        "disco": make_mat("DiscoBall_Mat", base_color=(0.90, 0.92, 0.96, 1.0), roughness=0.08, metallic=0.92, tex=texs["disco"], tex_scale=(1.0, 1.0), emission_color=(0.85, 0.88, 0.95, 1.0), emission_strength=0.22),
        "sconce_glow": make_mat("SconceGlow_Mat", base_color=(1.0, 0.80, 0.42, 1.0), roughness=0.30, emission_color=(1.0, 0.72, 0.30, 1.0), emission_strength=1.35),
        "lamp_amber": make_mat("LampAmber_Mat", base_color=(1.0, 0.68, 0.22, 1.0), roughness=0.32, emission_color=(1.0, 0.66, 0.20, 1.0), emission_strength=1.55),
        "bar_backlight": make_mat("BarBacklight_Mat", base_color=(0.68, 0.34, 0.08, 1.0), roughness=0.45, emission_color=(0.74, 0.36, 0.08, 1.0), emission_strength=0.28),
        "crystal_glow": make_mat("CrystalGlow_Mat", base_color=(0.94, 0.96, 1.0, 1.0), roughness=0.10, emission_color=(0.95, 0.90, 0.80, 1.0), emission_strength=0.65),
        "crystal_glass": make_mat("CrystalGlass_Mat", base_color=(0.96, 0.97, 1.0, 1.0), roughness=0.04, metallic=0.15, emission_color=(0.92, 0.94, 1.0, 1.0), emission_strength=0.35, transmission=0.80, coat=0.6),
        "champagne_liquid": make_mat("ChampagneLiquid_Mat", base_color=(0.98, 0.82, 0.34, 1.0), roughness=0.08, emission_color=(0.96, 0.76, 0.26, 1.0), emission_strength=0.45, transmission=0.65),
        "koi_water_glow": make_mat("KoiWaterGlow_Mat", base_color=(0.06, 0.64, 0.82, 1.0), roughness=0.25, emission_color=(0.08, 0.78, 0.96, 1.0), emission_strength=1.55),
        "aquarium_glass": make_mat("AquariumGlass_Mat", base_color=(0.72, 0.95, 1.0, 1.0), roughness=0.03, transmission=0.90, coat=0.80, ior=1.48),
        "koi_orange": make_mat("KoiOrange_Mat", base_color=(1.0, 0.34, 0.06, 1.0), roughness=0.22, emission_color=(0.95, 0.28, 0.04, 1.0), emission_strength=0.35),
        "koi_white": make_mat("KoiWhite_Mat", base_color=(0.98, 0.94, 0.86, 1.0), roughness=0.22, emission_color=(0.95, 0.90, 0.80, 1.0), emission_strength=0.30),
        "koi_gold": make_mat("KoiGold_Mat", base_color=(1.0, 0.72, 0.14, 1.0), roughness=0.22, emission_color=(0.96, 0.64, 0.10, 1.0), emission_strength=0.35),
        "orchid_center": make_mat("OrchidCenter_Mat", base_color=(0.96, 0.52, 0.68, 1.0), roughness=0.30, emission_color=(0.92, 0.46, 0.62, 1.0), emission_strength=0.20),
        "crimson_ceiling": make_mat("CrimsonCeiling_Mat", base_color=(0.24, 0.04, 0.06, 1.0), roughness=0.78),
        "ebony": make_mat("PianoEbony_Mat", base_color=(0.03, 0.03, 0.035, 1.0), roughness=0.14),
        "ivory": make_mat("Ivory_Mat", base_color=(0.94, 0.91, 0.85, 1.0), roughness=0.28),
        "glass_dark": make_mat("GlassDark_Mat", base_color=(0.12, 0.14, 0.16, 1.0), roughness=0.12, metallic=0.2),
        "bottle_amber": make_mat("BottleAmber_Mat", base_color=(0.72, 0.30, 0.04, 1.0), roughness=0.04, metallic=0.02, transmission=0.82, coat=0.75, ior=1.52),
        "bottle_green": make_mat("BottleGreen_Mat", base_color=(0.08, 0.38, 0.12, 1.0), roughness=0.04, metallic=0.02, transmission=0.82, coat=0.75, ior=1.52),
        "bottle_ruby": make_mat("BottleRuby_Mat", base_color=(0.64, 0.06, 0.08, 1.0), roughness=0.04, metallic=0.02, transmission=0.78, coat=0.75, ior=1.52),
        "bottle_clear": make_mat("BottleClear_Mat", base_color=(0.86, 0.93, 0.98, 1.0), roughness=0.03, metallic=0.05, transmission=0.88, coat=0.80, ior=1.52),
        "theme_floor": make_mat("ThemeFloor_Mat", roughness=0.84, tex=texs["theme_floor"], tex_scale=(4.5, 4.5), bump_strength=0.10),
        "sakura_wall": make_mat("SakuraWall_Mat", base_color=(0.96, 0.90, 0.86, 1.0), roughness=0.68, tex=texs["sakura_panel"], tex_scale=(1.0, 1.0)),
        "velvet_bronze": make_mat("VelvetBronze_Mat", base_color=(0.24, 0.12, 0.05, 1.0), roughness=0.72, sheen=0.70),
        "neon_cyan": make_mat("NeonCyan_Mat", base_color=(0.06, 0.90, 1.0, 1.0), roughness=0.20, emission_color=(0.06, 0.90, 1.0, 1.0), emission_strength=2.2),
        "neon_magenta": make_mat("NeonMagenta_Mat", base_color=(1.0, 0.14, 0.84, 1.0), roughness=0.20, emission_color=(1.0, 0.14, 0.84, 1.0), emission_strength=2.2),
        "bar_backlight_cyan": make_mat("BarBacklightCyan_Mat", base_color=(0.08, 0.82, 0.98, 1.0), roughness=0.40, emission_color=(0.08, 0.82, 0.98, 1.0), emission_strength=0.75),
        "bar_backlight_magenta": make_mat("BarBacklightMagenta_Mat", base_color=(0.92, 0.12, 0.82, 1.0), roughness=0.40, emission_color=(0.92, 0.12, 0.82, 1.0), emission_strength=0.75),
        "sakura_shoji_glow": make_mat("SakuraShojiGlow_Mat", base_color=(1.0, 0.82, 0.86, 1.0), roughness=0.55, emission_color=(1.0, 0.74, 0.80, 1.0), emission_strength=1.55),
    }
    if THEME == "imperial":
        mats["damask"] = make_mat("DamaskImperial_Mat", base_color=(0.36, 0.22, 0.08, 1.0), roughness=0.72)
        mats["walnut"] = make_mat("WalnutImperial_Mat", base_color=(0.34, 0.19, 0.07, 1.0), roughness=0.38)
        mats["velvet"] = make_mat("VelvetImperial_Mat", base_color=(0.64, 0.42, 0.18, 1.0), roughness=0.72, sheen=0.70)
        mats["crimson_ceiling"] = make_mat("CeilingImperial_Mat", base_color=(0.24, 0.14, 0.05, 1.0), roughness=0.78)
        mats["filigree_glow"] = make_mat("FiligreeImperial_Mat", roughness=0.25, tex=texs["gold_filigree"], tex_scale=(1.0, 1.0), emission_color=(1.0, 0.78, 0.32, 1.0), emission_strength=1.65)
        mats["bar_backlight"] = make_mat("BarImperial_Mat", base_color=(0.95, 0.64, 0.14, 1.0), roughness=0.45, emission_color=(0.95, 0.64, 0.14, 1.0), emission_strength=0.45)
    elif THEME == "roppongi":
        mats["damask"] = make_mat("DamaskRoppongi_Mat", base_color=(0.025, 0.03, 0.055, 1.0), roughness=0.72)
        mats["walnut"] = make_mat("WalnutRoppongi_Mat", base_color=(0.05, 0.06, 0.09, 1.0), roughness=0.38)
        mats["velvet"] = make_mat("VelvetRoppongi_Mat", base_color=(0.07, 0.08, 0.12, 1.0), roughness=0.72, sheen=0.70)
        mats["travertine"] = make_mat("TravertineRoppongi_Mat", base_color=(0.08, 0.09, 0.12, 1.0), roughness=0.34)
        mats["crimson_ceiling"] = make_mat("CeilingRoppongi_Mat", base_color=(0.02, 0.025, 0.05, 1.0), roughness=0.78)
        mats["sconce_glow"] = make_mat("SconceRoppongi_Mat", base_color=(0.10, 0.86, 1.0, 1.0), roughness=0.30, emission_color=(0.10, 0.86, 1.0, 1.0), emission_strength=1.35)
        mats["lamp_amber"] = make_mat("LampRoppongi_Mat", base_color=(0.10, 0.86, 1.0, 1.0), roughness=0.32, emission_color=(0.10, 0.86, 1.0, 1.0), emission_strength=1.65)
    elif THEME == "sakura":
        mats["damask"] = make_mat("DamaskSakura_Mat", base_color=(0.68, 0.48, 0.28, 1.0), roughness=0.72)
        mats["walnut"] = make_mat("HinokiSakura_Mat", base_color=(0.68, 0.48, 0.28, 1.0), roughness=0.38)
        mats["velvet"] = make_mat("VelvetSakura_Mat", base_color=(0.24, 0.06, 0.14, 1.0), roughness=0.72, sheen=0.70)
        mats["crimson_ceiling"] = make_mat("CeilingSakura_Mat", base_color=(0.30, 0.14, 0.18, 1.0), roughness=0.78)
        mats["sconce_glow"] = make_mat("SconceSakura_Mat", base_color=(1.0, 0.74, 0.80, 1.0), roughness=0.30, emission_color=(1.0, 0.74, 0.80, 1.0), emission_strength=1.35)
        mats["bar_backlight"] = make_mat("BarSakura_Mat", base_color=(1.0, 0.64, 0.74, 1.0), roughness=0.45, emission_color=(1.0, 0.64, 0.74, 1.0), emission_strength=0.45)

    build_room(mats)
    build_chandeliers_and_disco(mats)
    build_grand_piano_stage(mats)
    build_champagne_fountain(mats)
    build_koi_bar(mats)
    build_orchid_urn(mats)

    # Connected 3-booth front row + connected 3-booth back row + 2 straight-facing curved left booths
    build_connected_booth_row("BoothRow_Front", -2.10, 0.0, True, mats)
    build_connected_booth_row("BoothRow_Back", 1.25, 0.45, False, mats)
    build_curved_left_booth(1, (-5.75, -2.05, 0.0), mats)
    build_curved_left_booth(2, (-5.45, 1.35, 0.45), mats)

    setup_camera_and_render()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.context.scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format='GLB', export_texcoords=True, export_normals=True)
    print(f"DONE 8-BOOTH GRAND VELVET: {RENDER_PATH} and {GLB_PATH}")


if __name__ == "__main__":
    main()
