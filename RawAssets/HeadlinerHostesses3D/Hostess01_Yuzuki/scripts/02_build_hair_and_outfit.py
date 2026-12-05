import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"


def get_or_create_collection(name):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def link_obj_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def set_smooth_shading(obj):
    for poly in obj.data.polygons:
        poly.use_smooth = True


def make_simple_mat(name, color, roughness=0.5, metallic=0.0, alpha=1.0, specular=0.5, sheen=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color[:3], 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = alpha
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = specular
        if "Sheen Weight" in bsdf.inputs:
            bsdf.inputs["Sheen Weight"].default_value = sheen
    return mat


def add_hair_strand(bm, points, widths, thicknesses, crown_normal_bias=Vector((0, 0, 1))):
    """
    Create a clean all-quad 3D sculpted anime hair clump (diamond/crescent cross-section)
    along a 3D spline of points, tapering smoothly to a crisp tip.
    Cross-section has 6 verts around (front-ridge, right, back-right, back-ridge, back-left, left)
    for smooth anime highlight readability and clean UV flow.
    """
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

        # Outward radial direction from head/torso centerline (0, 0, p.z)
        radial = Vector((p.x, p.y, 0.0))
        if radial.length < 1e-4:
            radial = Vector((0.0, -1.0, 0.0))
        radial.normalize()
        out_dir = (radial * 0.85 + crown_normal_bias * 0.15).normalized()
        side_dir = tangent.cross(out_dir)
        if side_dir.length < 1e-4:
            side_dir = Vector((1.0, 0.0, 0.0))
        side_dir.normalize()
        out_dir = side_dir.cross(tangent).normalized()

        w = widths[i]
        th = thicknesses[i]
        # 6-vert diamond/crescent section: outer-center, outer-right, inner-right, inner-center, inner-left, outer-left
        offsets = [
            out_dir * (th * 0.65),
            side_dir * (w * 0.5) + out_dir * (th * 0.15),
            side_dir * (w * 0.35) - out_dir * (th * 0.35),
            -out_dir * (th * 0.45),
            -side_dir * (w * 0.35) - out_dir * (th * 0.35),
            -side_dir * (w * 0.5) + out_dir * (th * 0.15),
        ]
        ring = [bm.verts.new(p + off) for off in offsets]
        rings.append(ring)

    # Bridge rings
    for i in range(n_pts - 1):
        ra, rb = rings[i], rings[i + 1]
        for k in range(6):
            k2 = (k + 1) % 6
            bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    # Quad cap root & tip
    r0 = rings[0]
    c0 = bm.verts.new(Vector(points[0]) - (Vector(points[1]) - Vector(points[0])).normalized() * 0.004)
    for k in range(0, 6, 2):
        bm.faces.new((r0[(k + 2) % 6], r0[(k + 1) % 6], r0[k], c0))

    r_end = rings[-1]
    c_end = bm.verts.new(Vector(points[-1]) + (Vector(points[-1]) - Vector(points[-2])).normalized() * 0.006)
    for k in range(0, 6, 2):
        bm.faces.new((r_end[k], r_end[(k + 1) % 6], r_end[(k + 2) % 6], c_end))


def build_hair(col_hair):
    """
    Build CH_Hostess01_Yuzuki_Hair:
    Faithful to Yuzuki's reference:
    - Full chestnut-brown dome cap
    - Side-swept bangs parted slightly to her right (X=-0.025) sweeping to her left (X=+0.055)
    - Two signature S-curve front tendrils draping over collarbones/upper bust
    - Lush cascading back & side waves flaring softly past shoulders to mid-torso
    """
    bm = bmesh.new()

    # 1. Hair base dome cap (slightly larger than cranium)
    segs = 28
    cap_profile = [
        (1.425, 0.026, 0.054, 0.055),  # nape
        (1.465, 0.024, 0.068, 0.070),  # occiput lower
        (1.505, 0.018, 0.077, 0.080),  # mid back/sides
        (1.545, 0.008, 0.080, 0.088),  # temple/crown side
        (1.580, 0.004, 0.077, 0.088),  # upper forehead
        (1.615, 0.006, 0.064, 0.075),  # upper crown
        (1.642, 0.006, 0.036, 0.044),  # crown top
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            # Cut away front face opening below Z=1.575
            if z < 1.575 and y < -0.020:
                y = -0.020 + (y + 0.020) * 0.25
            ring.append(bm.verts.new((x, y, z)))
        cap_rings.append(ring)

    for i in range(len(cap_rings) - 1):
        ra, rb = cap_rings[i], cap_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    c_top = bm.verts.new((0.0, 0.006, 1.650))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[-1][k], cap_rings[-1][(k + 1) % segs], cap_rings[-1][(k + 2) % segs], c_top))
    c_bot = bm.verts.new((0.0, 0.026, 1.420))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))

    # 2. Side-swept bangs (parted at X ~ -0.022, sweeping across forehead to +X)
    bang_strands = [
        # Main sweeping bang clumps across center & right-side of face (+X)
        (
            [(-0.020, -0.055, 1.615), (-0.005, -0.079, 1.580), (0.015, -0.086, 1.554), (0.038, -0.081, 1.535), (0.056, -0.072, 1.522)],
            [0.028, 0.032, 0.028, 0.020, 0.008],
            [0.014, 0.015, 0.013, 0.010, 0.005],
        ),
        (
            [(-0.012, -0.052, 1.622), (0.010, -0.076, 1.585), (0.034, -0.080, 1.556), (0.054, -0.070, 1.532), (0.068, -0.056, 1.515)],
            [0.026, 0.030, 0.026, 0.018, 0.007],
            [0.014, 0.014, 0.012, 0.009, 0.005],
        ),
        (
            [(-0.025, -0.058, 1.610), (-0.022, -0.081, 1.576), (-0.008, -0.086, 1.552), (0.010, -0.084, 1.538), (0.024, -0.080, 1.530)],
            [0.024, 0.026, 0.022, 0.015, 0.006],
            [0.012, 0.013, 0.011, 0.008, 0.004],
        ),
        # Shorter left-side fringe framing left temple (-X)
        (
            [(-0.028, -0.056, 1.612), (-0.044, -0.074, 1.578), (-0.058, -0.070, 1.550), (-0.068, -0.058, 1.525), (-0.072, -0.045, 1.502)],
            [0.024, 0.026, 0.022, 0.015, 0.006],
            [0.013, 0.013, 0.011, 0.008, 0.005],
        ),
    ]
    for pts, ws, ths in bang_strands:
        add_hair_strand(bm, pts, ws, ths)

    # 3. Signature S-curve front tendrils draping over collarbones & upper bust
    for side in (-1.0, 1.0):
        tendril_pts = [
            (side * 0.058, -0.032, 1.595),
            (side * 0.078, -0.030, 1.535),
            (side * 0.080, -0.042, 1.465),
            (side * 0.072, -0.058, 1.390),
            (side * 0.084, -0.068, 1.315),
            (side * 0.098, -0.074, 1.245),
            (side * 0.088, -0.076, 1.185),
            (side * 0.076, -0.072, 1.145),
        ]
        tendril_w = [0.026, 0.030, 0.030, 0.028, 0.026, 0.022, 0.015, 0.006]
        tendril_t = [0.014, 0.016, 0.016, 0.015, 0.014, 0.012, 0.009, 0.005]
        add_hair_strand(bm, tendril_pts, tendril_w, tendril_t)

    # 4. Lush cascading back & side waves (9 overlapping clumps fanning behind shoulders)
    back_angles = [-0.82, -0.60, -0.38, -0.18, 0.0, 0.18, 0.38, 0.60, 0.82]
    for idx, ang_frac in enumerate(back_angles):
        # ang = 0 is straight back (+Y); +/-0.82 wraps toward sides (+/-X)
        theta = ang_frac * (math.pi * 0.58)
        sx = math.sin(theta)
        sy = math.cos(theta)
        # Outer clumps flare slightly wider at shoulder/elbow level
        flare = 1.0 + 0.35 * abs(ang_frac)
        wave_phase = 0.012 if idx % 2 == 0 else -0.010

        pts = [
            (sx * 0.045,  0.010 + sy * 0.048, 1.615),
            (sx * 0.078,  0.015 + sy * 0.072, 1.535),
            (sx * 0.095 * flare, 0.020 + sy * 0.076, 1.440),
            (sx * 0.125 * flare, 0.028 + sy * 0.074 + wave_phase, 1.340),
            (sx * 0.155 * flare, 0.035 + sy * 0.072 - wave_phase, 1.240),
            (sx * 0.172 * flare, 0.038 + sy * 0.070 + wave_phase, 1.150),
            (sx * 0.160 * flare, 0.034 + sy * 0.065, 1.085),
        ]
        ws = [0.036, 0.046, 0.052, 0.056, 0.052, 0.038, 0.014]
        ths = [0.018, 0.022, 0.024, 0.024, 0.020, 0.014, 0.007]
        add_hair_strand(bm, pts, ws, ths)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    hair_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Hair_Mesh")
    bm.to_mesh(hair_mesh)
    bm.free()

    hair_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Hair", hair_mesh)
    link_obj_to_collection(hair_obj, col_hair)
    set_smooth_shading(hair_obj)
    sub = hair_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    hair_mat = make_simple_mat("MAT_Hostess01_Hair", (0.36, 0.21, 0.14), roughness=0.35, specular=0.65)
    hair_obj.data.materials.append(hair_mat)
    return hair_obj


def build_outfit(col_outfit):
    """
    Build Yuzuki's Champagne-Blush Strapless Cocktail/Midi Dress:
    1. CH_Hostess01_Yuzuki_Outfit_Bodice (sweetheart cross-draped ruched bodice)
    2. CH_Hostess01_Yuzuki_Outfit_Waistband (ruched satin cummerbund)
    3. CH_Hostess01_Yuzuki_Outfit_Skirt_Inner (pleated satin lining skirt)
    4. CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle (sheer tulle overlay extending ~3.5cm past lining)
    """
    segs = 48

    # --- 1. Bodice ---
    bm_bod = bmesh.new()
    # (z, y_off, rx, ry, bust_push)
    bod_levels = [
        (1.010, 0.000, 0.096, 0.070, 0.000),  # waist under cummerbund
        (1.055, 0.002, 0.104, 0.075, 0.002),  # lower ribcage
        (1.105, 0.002, 0.114, 0.080, 0.006),  # underbust
        (1.150, -0.002, 0.124, 0.090, 0.022), # mid bust
        (1.188, -0.002, 0.123, 0.086, 0.018), # upper bust
        (1.215, 0.000, 0.119, 0.080, 0.010),  # sweetheart rim
    ]
    b_rings = []
    for lvl_idx, (z, yc, rx, ry, b_push) in enumerate(bod_levels):
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            # ang=0 is -Y (front center)
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry

            # Bust contour
            if y < 0 and b_push > 0:
                mound = math.exp(-((abs(x) - 0.052) / 0.042) ** 2)
                cleave = math.exp(-(x / 0.018) ** 2)
                y -= b_push * mound
                y += (b_push * 0.35) * cleave

            # Sweetheart neckline height shaping on top ring (and blend on ring below)
            z_cur = z
            if lvl_idx >= 4:
                blend = 1.0 if lvl_idx == 5 else 0.45
                if math.cos(ang) > 0:  # front half
                    # Dip at center front (ang=0), rise over bust (abs(x)~0.055), dip slightly underarm
                    dip_center = -0.026 * math.exp(-(x / 0.022) ** 2)
                    rise_bust = 0.014 * math.exp(-((abs(x) - 0.056) / 0.036) ** 2)
                    z_cur += blend * (dip_center + rise_bust)
                else:
                    # Smooth lower back neckline
                    z_cur -= blend * 0.032 * (-math.cos(ang))

            # Subtle diagonal cross-drape pleats on front bodice
            if y < -0.02 and 1.04 < z_cur < 1.20:
                drape = 0.0018 * math.sin((x * 55.0) + (z_cur * 45.0))
                y -= drape

            ring.append(bm_bod.verts.new((x, y, z_cur)))
        b_rings.append(ring)

    for i in range(len(b_rings) - 1):
        ra, rb = b_rings[i], b_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            bm_bod.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    bmesh.ops.recalc_face_normals(bm_bod, faces=bm_bod.faces)
    bod_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Outfit_Bodice_Mesh")
    bm_bod.to_mesh(bod_mesh)
    bm_bod.free()

    bod_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Outfit_Bodice", bod_mesh)
    link_obj_to_collection(bod_obj, col_outfit)
    set_smooth_shading(bod_obj)
    sol_b = bod_obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol_b.thickness = 0.003
    sol_b.offset = 1.0
    sub_b = bod_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub_b.levels = 1
    sub_b.render_levels = 1

    satin_mat = make_simple_mat("MAT_Hostess01_Dress_Satin", (0.89, 0.75, 0.66), roughness=0.30, specular=0.60, sheen=0.45)
    bod_obj.data.materials.append(satin_mat)

    # --- 2. Ruched Waistband / Cummerbund ---
    bm_wb = bmesh.new()
    wb_levels = [
        (0.964, 0.098, 0.072),
        (0.978, 0.099, 0.073),
        (0.992, 0.097, 0.071),
        (1.006, 0.100, 0.074),
        (1.020, 0.099, 0.073),
    ]
    w_rings = []
    for idx, (z, rx, ry) in enumerate(wb_levels):
        # Alternate slight bulge for horizontal ruching
        ruche = 0.0018 if idx in (1, 3) else 0.0
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * (rx + ruche)
            y = -math.cos(ang) * (ry + ruche)
            ring.append(bm_wb.verts.new((x, y, z)))
        w_rings.append(ring)

    for i in range(len(w_rings) - 1):
        ra, rb = w_rings[i], w_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            bm_wb.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    bmesh.ops.recalc_face_normals(bm_wb, faces=bm_wb.faces)
    wb_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Outfit_Waistband_Mesh")
    bm_wb.to_mesh(wb_mesh)
    bm_wb.free()

    wb_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Outfit_Waistband", wb_mesh)
    link_obj_to_collection(wb_obj, col_outfit)
    set_smooth_shading(wb_obj)
    sol_w = wb_obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol_w.thickness = 0.0035
    sol_w.offset = 1.0
    sub_w = wb_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub_w.levels = 1
    sub_w.render_levels = 1

    wb_mat = make_simple_mat("MAT_Hostess01_Dress_Waistband", (0.76, 0.59, 0.50), roughness=0.25, specular=0.70, sheen=0.50)
    wb_obj.data.materials.append(wb_mat)

    # --- 3. Inner Pleated Satin Skirt & 4. Outer Sheer Tulle Skirt ---
    def make_skirt(name, z_bottom, flare_scale, pleat_amp, mat, thickness=0.0025):
        bm_s = bmesh.new()
        s_segs = 64
        # (t_frac, z, rx_base, ry_base)
        skirt_stations = [
            (0.00, 0.970, 0.097, 0.071),
            (0.15, 0.885, 0.165 * flare_scale, 0.135 * flare_scale),
            (0.35, 0.760, 0.228 * flare_scale, 0.185 * flare_scale),
            (0.60, 0.610, 0.295 * flare_scale, 0.235 * flare_scale),
            (0.85, 0.480, 0.348 * flare_scale, 0.275 * flare_scale),
            (1.00, z_bottom, 0.372 * flare_scale, 0.295 * flare_scale),
        ]
        s_rings = []
        for t, z, rx, ry in skirt_stations:
            ring = []
            for i in range(s_segs):
                ang = (2.0 * math.pi * i) / s_segs
                pleat = pleat_amp * (0.15 + 0.85 * t) * math.cos(16.0 * ang)
                x = math.sin(ang) * (rx + pleat)
                y = 0.006 - math.cos(ang) * (ry + pleat)
                ring.append(bm_s.verts.new((x, y, z)))
            s_rings.append(ring)

        for i in range(len(s_rings) - 1):
            ra, rb = s_rings[i], s_rings[i + 1]
            for k in range(s_segs):
                k2 = (k + 1) % s_segs
                bm_s.faces.new((ra[k2], ra[k], rb[k], rb[k2]))

        bmesh.ops.recalc_face_normals(bm_s, faces=bm_s.faces)
        smesh = bpy.data.meshes.new(name + "_Mesh")
        bm_s.to_mesh(smesh)
        bm_s.free()

        sobj = bpy.data.objects.new(name, smesh)
        link_obj_to_collection(sobj, col_outfit)
        set_smooth_shading(sobj)
        sol = sobj.modifiers.new("Solidify", 'SOLIDIFY')
        sol.thickness = thickness
        sol.offset = 1.0
        sub = sobj.modifiers.new("Subsurf", 'SUBSURF')
        sub.levels = 1
        sub.render_levels = 1
        sobj.data.materials.append(mat)
        return sobj

    make_skirt("CH_Hostess01_Yuzuki_Outfit_Skirt_Inner", 0.405, 0.96, 0.010, satin_mat, thickness=0.0025)
    tulle_mat = make_simple_mat("MAT_Hostess01_Dress_Tulle", (0.91, 0.78, 0.70), roughness=0.55, alpha=0.52, specular=0.35, sheen=0.75)
    make_skirt("CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle", 0.370, 1.01, 0.014, tulle_mat, thickness=0.0015)


def main():
    blend_path = os.path.join(BASE_DIR, "Hostess01_Yuzuki_WIP.blend")
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    col_hair = get_or_create_collection("Hair")
    col_outfit = get_or_create_collection("Outfit")

    build_hair(col_hair)
    build_outfit(col_outfit)

    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print(f"Updated {blend_path} with Hair and Outfit")


if __name__ == "__main__":
    main()
