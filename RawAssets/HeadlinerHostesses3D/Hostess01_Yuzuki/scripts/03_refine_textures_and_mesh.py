import math
import os
import bpy
import bmesh
from mathutils import Vector

BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"
TEX_DIR = os.path.join(BASE_DIR, "textures")


# ---------------------------------------------------------------------------
# 1. 2K PBR + Stylized Texture Authoring (Body, Head_Hair, Outfit_Shoes)
# ---------------------------------------------------------------------------
def generate_2k_textures():
    """Author 2K BaseColor, Roughness, Metallic, Normal, AO, and Alpha maps."""
    # --- A. Body Texture Set (2048x2048) ---
    body_dir = os.path.join(TEX_DIR, "Body")
    os.makedirs(body_dir, exist_ok=True)
    # Clean warm fair porcelain-peach skin (#F6D7C3) removing VRoid default lingerie/stockings
    bc_body = Image.new("RGB", (2048, 2048), (246, 215, 195))
    draw = ImageDraw.Draw(bc_body)
    # Subtle warm blush/shading variation
    for y in range(0, 2048, 4):
        shade = int(4 * math.sin(y / 2048.0 * math.pi))
        draw.line([(0, y), (2047, y)], fill=(246 - shade, 213 - shade, 193 - shade), width=4)
    bc_body.save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_BaseColor.png"))

    Image.new("L", (2048, 2048), 118).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Roughness.png"))
    Image.new("L", (2048, 2048), 0).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Normal.png"))
    Image.new("L", (2048, 2048), 245).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_AO.png"))

    # --- B. Head_Hair Texture Set (2048x2048) ---
    hh_dir = os.path.join(TEX_DIR, "Head_Hair")
    os.makedirs(hh_dir, exist_ok=True)

    # Hair BaseColor with root-to-tip gradient & fine strand streaks
    # V=1 (top of image, y=0) = root (darker #46281A), V=0 (bottom, y=2047) = tip (#7E513A)
    bc_hair = Image.new("RGB", (2048, 2048), (106, 66, 46))
    px_h = bc_hair.load()
    rough_hair = Image.new("L", (2048, 2048), 90)
    px_r = rough_hair.load()
    ao_hair = Image.new("L", (2048, 2048), 230)
    px_ao = ao_hair.load()

    for x in range(2048):
        streak = math.sin(x * 0.085) * 0.5 + math.sin(x * 0.23) * 0.3 + math.cos(x * 0.51) * 0.2
        for y in range(0, 2048, 4):
            t = y / 2047.0  # 0 at root, 1 at tip
            # Rich chestnut brown root-to-tip gradient
            r_base = 68 + 56 * (t ** 0.75) + 14 * streak
            g_base = 38 + 38 * (t ** 0.75) + 9 * streak
            b_base = 24 + 28 * (t ** 0.75) + 6 * streak
            # Glossy angel-ring highlight band around t=0.28..0.38
            ring = math.exp(-((t - 0.30) / 0.06) ** 2) * (0.65 + 0.35 * streak)
            r = int(max(0, min(255, r_base + 42 * ring)))
            g = int(max(0, min(255, g_base + 30 * ring)))
            b = int(max(0, min(255, b_base + 22 * ring)))
            rv = int(max(45, min(145, 92 - 28 * ring + 14 * streak)))
            aov = int(max(140, min(255, 185 + 65 * t + 12 * streak)))
            for dy in range(4):
                if y + dy < 2048:
                    px_h[x, y + dy] = (r, g, b)
                    px_r[x, y + dy] = rv
                    px_ao[x, y + dy] = aov

    bc_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_BaseColor.png"))
    rough_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Roughness.png"))
    Image.new("L", (2048, 2048), 0).save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Normal.png"))
    ao_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_AO.png"))

    # --- C. Outfit_Shoes Texture Set (2048x2048) ---
    out_dir = os.path.join(TEX_DIR, "Outfit_Shoes")
    os.makedirs(out_dir, exist_ok=True)

    # Satin Champagne-Blush BaseColor with subtle woven sheen
    bc_satin = Image.new("RGB", (2048, 2048), (235, 205, 186))
    px_s = bc_satin.load()
    rough_satin = Image.new("L", (2048, 2048), 72)
    px_sr = rough_satin.load()
    for y in range(0, 2048, 2):
        t = y / 2047.0
        # Subtle vertical champagne gradient
        grad = 1.0 - 0.06 * t
        for x in range(0, 2048, 2):
            weave = math.sin(x * 0.4) * math.cos(y * 0.4) * 3.0
            r = int(max(0, min(255, 236 * grad + weave)))
            g = int(max(0, min(255, 204 * grad + weave)))
            b = int(max(0, min(255, 185 * grad + weave)))
            rv = int(max(45, min(110, 72 + weave * 2.5)))
            for dy in range(2):
                for dx in range(2):
                    px_s[x + dx, y + dy] = (r, g, b)
                    px_sr[x + dx, y + dy] = rv

    bc_satin.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"))
    rough_satin.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"))
    Image.new("L", (2048, 2048), 10).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"))
    Image.new("L", (2048, 2048), 240).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"))

    # Tulle Alpha map: airy sheer champagne organza/tulle (opaque enough to catch light, sheer at bottom hem)
    alpha_tulle = Image.new("L", (2048, 2048), 130)
    px_a = alpha_tulle.load()
    for y in range(0, 2048, 2):
        t = y / 2047.0  # 0 at top waist, 1 at bottom hem
        base_a = 150 - 35 * t
        for x in range(0, 2048, 2):
            mesh_pat = 14 * math.sin(x * 0.9) * math.sin(y * 0.9)
            a = int(max(85, min(185, base_a + mesh_pat)))
            for dy in range(2):
                for dx in range(2):
                    px_a[x + dx, y + dy] = a
    alpha_tulle.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Tulle_Alpha.png"))
    print("Generated 2K PBR texture maps in", TEX_DIR)


# ---------------------------------------------------------------------------
# 2. Rebuild Hair (Gap-free lush chestnut-brown layered waves)
# ---------------------------------------------------------------------------
def add_hair_ribbon_uv(bm, uv_layer, points, widths, thicknesses, center_xy=Vector((0.0, -0.025)), u_range=(0.0, 1.0)):
    n_pts = len(points)
    rings = []
    for i in range(n_pts):
        p = Vector(points[i])
        if i == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif i == n_pts - 1:
            tangent = (p - Vector(points[i - 1])).normalized()
        else:
            tangent = (Vector(points[i + 1]) - Vector(points[i - 1])).normalized()

        radial = Vector((p.x - center_xy.x, p.y - center_xy.y, 0.0))
        if radial.length < 1e-4:
            radial = Vector((0.0, -1.0, 0.0))
        radial.normalize()
        out_dir = (radial * 0.92 + Vector((0.0, 0.0, 0.08))).normalized()
        side_dir = tangent.cross(out_dir)
        if side_dir.length < 1e-4:
            side_dir = Vector((1.0, 0.0, 0.0))
        side_dir.normalize()
        out_dir = side_dir.cross(tangent).normalized()

        w = widths[i]
        th = thicknesses[i]
        offsets = [
            out_dir * (th * 0.60),
            side_dir * (w * 0.50) + out_dir * (th * 0.15),
            side_dir * (w * 0.38) - out_dir * (th * 0.30),
            -out_dir * (th * 0.42),
            -side_dir * (w * 0.38) - out_dir * (th * 0.30),
            -side_dir * (w * 0.50) + out_dir * (th * 0.15),
        ]
        rings.append([bm.verts.new(p + off) for off in offsets])

    for i in range(n_pts - 1):
        ra, rb = rings[i], rings[i + 1]
        v0 = 1.0 - (i / (n_pts - 1))
        v1 = 1.0 - ((i + 1) / (n_pts - 1))
        for k in range(6):
            k2 = (k + 1) % 6
            u0 = u_range[0] + (u_range[1] - u_range[0]) * (k / 6.0)
            u1 = u_range[0] + (u_range[1] - u_range[0]) * ((k + 1) / 6.0)
            f = bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    r0 = rings[0]
    c0 = bm.verts.new(Vector(points[0]) - (Vector(points[1]) - Vector(points[0])).normalized() * 0.004)
    for k in range(0, 6, 2):
        f = bm.faces.new((r0[(k + 2) % 6], r0[(k + 1) % 6], r0[k], c0))
        for lp in f.loops:
            lp[uv_layer].uv = ((u_range[0] + u_range[1]) * 0.5, 1.0)

    r_end = rings[-1]
    c_end = bm.verts.new(Vector(points[-1]) + (Vector(points[-1]) - Vector(points[-2])).normalized() * 0.006)
    for k in range(0, 6, 2):
        f = bm.faces.new((r_end[k], r_end[(k + 1) % 6], r_end[(k + 2) % 6], c_end))
        for lp in f.loops:
            lp[uv_layer].uv = ((u_range[0] + u_range[1]) * 0.5, 0.0)


def rebuild_hair(arm):
    old_hair = bpy.data.objects.get("CH_Hostess01_Yuzuki_Hair")
    if old_hair:
        bpy.data.objects.remove(old_hair, do_unlink=True)

    col_hair = bpy.data.collections["Hair"]
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    # 1. Fitted scalp dome cap
    segs = 32
    cap_profile = [
        (1.380, -0.006, 0.058, 0.058),
        (1.430, -0.012, 0.075, 0.076),
        (1.480, -0.020, 0.085, 0.085),
        (1.525, -0.028, 0.088, 0.088),
        (1.565, -0.032, 0.084, 0.088),
        (1.595, -0.032, 0.068, 0.076),
        (1.615, -0.030, 0.038, 0.046),
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            if z < 1.560 and y < -0.050:
                y = -0.050 + (y + 0.050) * 0.18
            ring.append(bm.verts.new((x, y, z)))
        cap_rings.append(ring)

    for i in range(len(cap_rings) - 1):
        ra, rb = cap_rings[i], cap_rings[i + 1]
        v0 = 0.35 + 0.65 * (i / (len(cap_rings) - 1))
        v1 = 0.35 + 0.65 * ((i + 1) / (len(cap_rings) - 1))
        for k in range(segs):
            k2 = (k + 1) % segs
            f = bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
            f.loops[0][uv_layer].uv = (k / segs, v0)
            f.loops[1][uv_layer].uv = ((k + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((k + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (k / segs, v1)

    c_top = bm.verts.new((0.0, -0.030, 1.622))
    for k in range(0, segs, 2):
        f = bm.faces.new((cap_rings[-1][k], cap_rings[-1][(k + 1) % segs], cap_rings[-1][(k + 2) % segs], c_top))
        for lp in f.loops:
            lp[uv_layer].uv = (0.5, 1.0)
    c_bot = bm.verts.new((0.0, -0.006, 1.375))
    for k in range(0, segs, 2):
        f = bm.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))
        for lp in f.loops:
            lp[uv_layer].uv = (0.5, 0.35)

    # 2. Inner continuous back-hair volume curtain (tucked cleanly inside outer waves, wavy hem)
    curtain_z = [1.56, 1.48, 1.40, 1.32, 1.24, 1.16, 1.11]
    curtain_r = [0.082, 0.088, 0.102, 0.125, 0.146, 0.154, 0.140]
    curtain_segs = 18
    c_rings = []
    for idx, (z, rad) in enumerate(zip(curtain_z, curtain_r)):
        ring = []
        yc = -0.022 + 0.015 * (idx / (len(curtain_z) - 1))
        for j in range(curtain_segs):
            ang = math.radians(-105.0 + 210.0 * (j / (curtain_segs - 1)))
            x = math.sin(ang) * rad
            y = yc + math.cos(ang) * (rad * 0.52)
            # Soft wavy hem on bottom 2 rows so it never forms a blunt horizontal bar
            z_cur = z + (0.028 * math.cos(ang * 4.0) if idx >= 5 else 0.0)
            ring.append(bm.verts.new((x, y, z_cur)))
        c_rings.append(ring)

    for i in range(len(c_rings) - 1):
        ra, rb = c_rings[i], c_rings[i + 1]
        v0 = 1.0 - (i / (len(c_rings) - 1))
        v1 = 1.0 - ((i + 1) / (len(c_rings) - 1))
        for j in range(curtain_segs - 1):
            f = bm.faces.new((ra[j], ra[j + 1], rb[j + 1], rb[j]))
            u0 = j / (curtain_segs - 1)
            u1 = (j + 1) / (curtain_segs - 1)
            f.loops[0][uv_layer].uv = (u0, v0)
            f.loops[1][uv_layer].uv = (u1, v0)
            f.loops[2][uv_layer].uv = (u1, v1)
            f.loops[3][uv_layer].uv = (u0, v1)

    # 3. Fuller Side-swept bangs (parted at X=-0.022, sweeping smoothly to +X)
    bang_strands = [
        (
            [(-0.022, -0.086, 1.595), (-0.008, -0.112, 1.564), (0.012, -0.119, 1.538), (0.036, -0.113, 1.518), (0.055, -0.103, 1.503)],
            [0.036, 0.040, 0.036, 0.024, 0.009],
            [0.012, 0.013, 0.011, 0.008, 0.004],
        ),
        (
            [(-0.010, -0.082, 1.602), (0.014, -0.108, 1.568), (0.038, -0.112, 1.540), (0.058, -0.100, 1.515), (0.072, -0.086, 1.495)],
            [0.034, 0.038, 0.034, 0.022, 0.008],
            [0.012, 0.012, 0.010, 0.008, 0.004],
        ),
        (
            [(-0.028, -0.088, 1.592), (-0.025, -0.114, 1.560), (-0.010, -0.119, 1.536), (0.010, -0.116, 1.520), (0.024, -0.112, 1.510)],
            [0.032, 0.034, 0.028, 0.018, 0.007],
            [0.011, 0.012, 0.010, 0.007, 0.004],
        ),
        (
            [(-0.028, -0.086, 1.594), (-0.046, -0.104, 1.562), (-0.062, -0.100, 1.532), (-0.074, -0.088, 1.504), (-0.078, -0.076, 1.480)],
            [0.034, 0.034, 0.028, 0.018, 0.007],
            [0.011, 0.012, 0.010, 0.007, 0.004],
        ),
        # Extra temple filler lock on right (+X)
        (
            [(0.018, -0.074, 1.596), (0.048, -0.092, 1.558), (0.068, -0.088, 1.524), (0.078, -0.074, 1.490)],
            [0.032, 0.032, 0.024, 0.010],
            [0.011, 0.011, 0.009, 0.005],
        ),
    ]
    for idx, (pts, ws, ths) in enumerate(bang_strands):
        add_hair_ribbon_uv(bm, uv_layer, pts, ws, ths, u_range=(0.0, 0.25))

    # 4. Signature S-curve front tendrils over collarbones & upper bust
    for side in (-1.0, 1.0):
        tendril_pts = [
            (side * 0.062, -0.064, 1.575),
            (side * 0.086, -0.062, 1.515),
            (side * 0.088, -0.076, 1.445),
            (side * 0.076, -0.094, 1.370),
            (side * 0.088, -0.108, 1.295),
            (side * 0.102, -0.114, 1.225),
            (side * 0.090, -0.114, 1.170),
            (side * 0.078, -0.108, 1.132),
        ]
        tendril_w = [0.032, 0.036, 0.036, 0.032, 0.028, 0.024, 0.016, 0.006]
        tendril_t = [0.014, 0.015, 0.015, 0.014, 0.013, 0.011, 0.008, 0.004]
        add_hair_ribbon_uv(bm, uv_layer, tendril_pts, tendril_w, tendril_t, u_range=(0.25, 0.50))

    # 5. Lush overlapping sculpted outer wave clumps over the inner curtain
    back_angles = [-0.90, -0.72, -0.54, -0.36, -0.18, 0.0, 0.18, 0.36, 0.54, 0.72, 0.90]
    for idx, ang_frac in enumerate(back_angles):
        theta = ang_frac * (math.pi * 0.56)
        sx = math.sin(theta)
        sy = math.cos(theta)
        flare = 1.0 + 0.38 * abs(ang_frac)
        wave_phase = 0.014 if idx % 2 == 0 else -0.012
        pts = [
            (sx * 0.048, -0.018 + sy * 0.056, 1.596),
            (sx * 0.086, -0.008 + sy * 0.082, 1.515),
            (sx * 0.108 * flare,  0.002 + sy * 0.088, 1.420),
            (sx * 0.140 * flare,  0.012 + sy * 0.088 + wave_phase, 1.320),
            (sx * 0.170 * flare,  0.020 + sy * 0.086 - wave_phase, 1.220),
            (sx * 0.186 * flare,  0.022 + sy * 0.084 + wave_phase, 1.135),
            (sx * 0.168 * flare,  0.018 + sy * 0.076, 1.068),
        ]
        ws = [0.052, 0.068, 0.076, 0.082, 0.076, 0.054, 0.018]
        ths = [0.016, 0.020, 0.022, 0.022, 0.018, 0.013, 0.006]
        add_hair_ribbon_uv(bm, uv_layer, pts, ws, ths, u_range=(0.50, 1.0))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    hair_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Hair_Mesh")
    bm.to_mesh(hair_mesh)
    bm.free()

    hair_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Hair", hair_mesh)
    col_hair.objects.link(hair_obj)
    for p in hair_obj.data.polygons:
        p.use_smooth = True
    sub = hair_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    hair_obj.parent = arm
    head_bone = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    if head_bone:
        vg = hair_obj.vertex_groups.new(name=head_bone)
        vg.add(list(range(len(hair_obj.data.vertices))), 1.0, 'REPLACE')
    amod = hair_obj.modifiers.new("Armature", 'ARMATURE')
    amod.object = arm
    return hair_obj


# ---------------------------------------------------------------------------
# 3. Fix Body/Outfit/Shoe Clearances & Clean UVs
# ---------------------------------------------------------------------------
def fix_clearances_and_uvs():
    body = bpy.data.objects["CH_Hostess01_Yuzuki_Body"]

    # Weld any split UV/material boundary vertices at shoulders from VRM Tops removal
    bm_weld = bmesh.new()
    bm_weld.from_mesh(body.data)
    bmesh.ops.remove_doubles(bm_weld, verts=bm_weld.verts, dist=0.003)
    bm_weld.to_mesh(body.data)
    bm_weld.free()

    # Slightly tuck covered skin vertices under bust/hips/feet so ZERO skin pokes through clothes/shoes
    for v in body.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Tuck upper hip/glute skin slightly inside skirt/waistband (Z=0.84..1.02)
        if 0.84 <= z <= 1.01:
            w = math.sin(((z - 0.84) / 0.17) * math.pi)
            v.co.x *= (1.0 - 0.07 * w)
            v.co.y *= (1.0 - 0.07 * w)
        # Tuck bust peak slightly inside bodice (Z=1.13..1.20)
        if 1.13 <= z <= 1.20 and y < -0.04 and abs(x) < 0.11:
            v.co.y += 0.008
        # Tuck feet slightly inside pointed-toe pumps (Z < 0.105)
        if z < 0.105:
            v.co.x *= 0.88
            if y < -0.03:
                v.co.y *= 0.90

    # Expand Outfit_Waistband & Skirt_Inner/Tulle top slightly for clean clearance
    for name, expand_xy in [
        ("CH_Hostess01_Yuzuki_Outfit_Bodice", 1.03),
        ("CH_Hostess01_Yuzuki_Outfit_Waistband", 1.06),
        ("CH_Hostess01_Yuzuki_Outfit_Skirt_Inner", 1.03),
        ("CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle", 1.03),
        ("CH_Hostess01_Yuzuki_Shoes", 1.08),
    ]:
        obj = bpy.data.objects.get(name)
        if not obj:
            continue
        if "Shoes" in name:
            for v in obj.data.vertices:
                # Expand shoe around each foot center (X=+/-0.050)
                xc = 0.050 if v.co.x > 0 else -0.050
                v.co.x = xc + (v.co.x - xc) * expand_xy
                if v.co.z > 0.04:
                    v.co.z += 0.004
        else:
            for v in obj.data.vertices:
                v.co.x *= expand_xy
                if "Bodice" in name and v.co.y < -0.03:
                    v.co.y -= 0.008
                elif "Waistband" in name:
                    v.co.y = -0.024 + (v.co.y + 0.024) * 1.08

        # Ensure clean UVMap on every outfit/shoe mesh (cylindrical/smart projection)
        if not obj.data.uv_layers:
            obj.data.uv_layers.new(name="UVMap")
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        uv_l = bm.loops.layers.uv.active
        z_min = min(v.co.z for v in bm.verts)
        z_max = max(v.co.z for v in bm.verts)
        z_span = max(z_max - z_min, 1e-4)
        for f in bm.faces:
            for lp in f.loops:
                co = lp.vert.co
                u = (math.atan2(co.x, -co.y) / (2.0 * math.pi)) + 0.5
                v_coord = (co.z - z_min) / z_span
                lp[uv_l].uv = (u, v_coord)
        bm.to_mesh(obj.data)
        bm.free()


# ---------------------------------------------------------------------------
# 4. Wire 2K PBR Image Textures into Principled BSDF Materials
# ---------------------------------------------------------------------------
def load_img(path, non_color=False):
    name = os.path.basename(path)
    if name in bpy.data.images:
        img = bpy.data.images[name]
        img.reload()
    else:
        img = bpy.data.images.load(path)
    if non_color:
        img.colorspace_settings.name = 'Non-Color'
    return img


def wire_pbr_mat(mat, bc_path, rough_path, metal_path, norm_path, ao_path, alpha_path=None, tint=(1, 1, 1), sheen=0.0):
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    # BaseColor * AO * Tint
    tex_bc = nt.nodes.new("ShaderNodeTexImage")
    tex_bc.image = load_img(bc_path, False)
    tex_ao = nt.nodes.new("ShaderNodeTexImage")
    tex_ao.image = load_img(ao_path, True)

    mix_ao = nt.nodes.new("ShaderNodeMix")
    mix_ao.data_type = 'RGBA'
    mix_ao.blend_type = 'MULTIPLY'
    mix_ao.inputs["Factor"].default_value = 0.65
    nt.links.new(tex_bc.outputs["Color"], mix_ao.inputs["A"])
    nt.links.new(tex_ao.outputs["Color"], mix_ao.inputs["B"])

    mix_tint = nt.nodes.new("ShaderNodeMix")
    mix_tint.data_type = 'RGBA'
    mix_tint.blend_type = 'MULTIPLY'
    mix_tint.inputs["Factor"].default_value = 1.0
    mix_tint.inputs["B"].default_value = (*tint, 1.0)
    nt.links.new(mix_ao.outputs["Result"], mix_tint.inputs["A"])
    nt.links.new(mix_tint.outputs["Result"], bsdf.inputs["Base Color"])

    # Roughness
    tex_r = nt.nodes.new("ShaderNodeTexImage")
    tex_r.image = load_img(rough_path, True)
    nt.links.new(tex_r.outputs["Color"], bsdf.inputs["Roughness"])

    # Metallic
    tex_m = nt.nodes.new("ShaderNodeTexImage")
    tex_m.image = load_img(metal_path, True)
    nt.links.new(tex_m.outputs["Color"], bsdf.inputs["Metallic"])

    # Normal
    tex_n = nt.nodes.new("ShaderNodeTexImage")
    tex_n.image = load_img(norm_path, True)
    nmap = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tex_n.outputs["Color"], nmap.inputs["Color"])
    nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    # Optional Alpha
    if alpha_path:
        tex_al = nt.nodes.new("ShaderNodeTexImage")
        tex_al.image = load_img(alpha_path, True)
        nt.links.new(tex_al.outputs["Color"], bsdf.inputs["Alpha"])


def wire_all_materials():
    # Body
    body_dir = os.path.join(TEX_DIR, "Body")
    for mat in bpy.data.materials:
        if "Body_00_SKIN" in mat.name:
            wire_pbr_mat(
                mat,
                os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_BaseColor.png"),
                os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Roughness.png"),
                os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Metallic.png"),
                os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Normal.png"),
                os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_AO.png"),
                tint=(1.0, 0.96, 0.93),
            )
        elif "EyeWhite" in mat.name:
            # Keep sclera crisp and bright
            bsdf = mat.node_tree.nodes.get("Principled BSDF")
            if bsdf and "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Color"].default_value = (1.0, 0.99, 0.98, 1.0)
                bsdf.inputs["Emission Strength"].default_value = 0.22

    # Hair
    hh_dir = os.path.join(TEX_DIR, "Head_Hair")
    hair_mat = bpy.data.materials.get("MAT_Hostess01_Hair")
    if hair_mat:
        wire_pbr_mat(
            hair_mat,
            os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_BaseColor.png"),
            os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Roughness.png"),
            os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Metallic.png"),
            os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Normal.png"),
            os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_AO.png"),
            tint=(1.0, 1.0, 1.0),
            sheen=0.25,
        )
    hair_obj = bpy.data.objects.get("CH_Hostess01_Yuzuki_Hair")
    if hair_obj and hair_mat:
        hair_obj.data.materials.clear()
        hair_obj.data.materials.append(hair_mat)

    # Outfit & Shoes
    out_dir = os.path.join(TEX_DIR, "Outfit_Shoes")
    satin_mat = bpy.data.materials.get("MAT_Hostess01_Dress_Satin")
    if satin_mat:
        wire_pbr_mat(
            satin_mat,
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"),
            tint=(0.94, 0.84, 0.78),
            sheen=0.45,
        )
    wb_mat = bpy.data.materials.get("MAT_Hostess01_Dress_Waistband")
    if wb_mat:
        wire_pbr_mat(
            wb_mat,
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"),
            tint=(0.74, 0.56, 0.48),
            sheen=0.55,
        )
    tulle_mat = bpy.data.materials.get("MAT_Hostess01_Dress_Tulle")
    if tulle_mat:
        wire_pbr_mat(
            tulle_mat,
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"),
            alpha_path=os.path.join(out_dir, "CH_Hostess01_Yuzuki_Tulle_Alpha.png"),
            tint=(0.98, 0.88, 0.82),
            sheen=0.75,
        )
    shoe_mat = bpy.data.materials.get("MAT_Hostess01_Shoes")
    if shoe_mat:
        wire_pbr_mat(
            shoe_mat,
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"),
            os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"),
            tint=(0.88, 0.75, 0.68),
            sheen=0.35,
        )


def main():
    blend_path = os.path.join(BASE_DIR, "Hostess01_Yuzuki_WIP.blend")
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    arm = bpy.data.objects["CH_Hostess01_Yuzuki_Armature"]
    rebuild_hair(arm)
    fix_clearances_and_uvs()
    wire_all_materials()

    # Save final production .blend
    final_blend = os.path.join(BASE_DIR, "CH_Hostess01_Yuzuki.blend")
    bpy.ops.wm.save_as_mainfile(filepath=final_blend)
    print(f"Saved production blend: {final_blend}")


if __name__ == "__main__":
    main()
