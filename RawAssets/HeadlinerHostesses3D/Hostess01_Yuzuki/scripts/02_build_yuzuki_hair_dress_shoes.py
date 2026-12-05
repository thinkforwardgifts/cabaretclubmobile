import math
import os
import bpy
import bmesh
from mathutils import Vector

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


def make_mat(name, color, roughness=0.5, metallic=0.0, alpha=1.0, specular=0.5, sheen=0.0):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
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


def bind_to_head_bone(obj, arm):
    """Parent obj to armature and assign 100% weight to the Head bone."""
    obj.parent = arm
    head_bone = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    if head_bone:
        vg = obj.vertex_groups.new(name=head_bone)
        vg.add(list(range(len(obj.data.vertices))), 1.0, 'REPLACE')
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm


def bind_via_data_transfer(obj, src_body, arm):
    """Parent obj to armature and transfer skin weights from Body."""
    obj.parent = arm
    for vg in src_body.vertex_groups:
        if vg.name not in obj.vertex_groups:
            obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", 'DATA_TRANSFER')
    dt.object = src_body
    dt.use_vert_data = True
    dt.data_types_verts = {'VGROUP_WEIGHTS'}
    dt.vert_mapping = 'POLYINTERP_NEAREST'
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    mod = obj.modifiers.new("Armature", 'ARMATURE')
    mod.object = arm


def add_hair_strand(bm, points, widths, thicknesses, center_xy=Vector((0.0, -0.025))):
    """
    Create a clean all-quad 3D sculpted anime hair clump (6-vert diamond/crescent cross-section)
    along a 3D spline of points, tapering smoothly to a crisp tip.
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

        radial = Vector((p.x - center_xy.x, p.y - center_xy.y, 0.0))
        if radial.length < 1e-4:
            radial = Vector((0.0, -1.0, 0.0))
        radial.normalize()
        out_dir = (radial * 0.90 + Vector((0.0, 0.0, 0.10))).normalized()
        side_dir = tangent.cross(out_dir)
        if side_dir.length < 1e-4:
            side_dir = Vector((1.0, 0.0, 0.0))
        side_dir.normalize()
        out_dir = side_dir.cross(tangent).normalized()

        w = widths[i]
        th = thicknesses[i]
        offsets = [
            out_dir * (th * 0.65),
            side_dir * (w * 0.50) + out_dir * (th * 0.15),
            side_dir * (w * 0.35) - out_dir * (th * 0.35),
            -out_dir * (th * 0.45),
            -side_dir * (w * 0.35) - out_dir * (th * 0.35),
            -side_dir * (w * 0.50) + out_dir * (th * 0.15),
        ]
        rings.append([bm.verts.new(p + off) for off in offsets])

    for i in range(n_pts - 1):
        ra, rb = rings[i], rings[i + 1]
        for k in range(6):
            k2 = (k + 1) % 6
            bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    r0 = rings[0]
    c0 = bm.verts.new(Vector(points[0]) - (Vector(points[1]) - Vector(points[0])).normalized() * 0.004)
    for k in range(0, 6, 2):
        bm.faces.new((r0[(k + 2) % 6], r0[(k + 1) % 6], r0[k], c0))

    r_end = rings[-1]
    c_end = bm.verts.new(Vector(points[-1]) + (Vector(points[-1]) - Vector(points[-2])).normalized() * 0.006)
    for k in range(0, 6, 2):
        bm.faces.new((r_end[k], r_end[(k + 1) % 6], r_end[(k + 2) % 6], c_end))


def build_hair(col_hair, arm):
    """
    Build CH_Hostess01_Yuzuki_Hair fitted to Face (Z=1.37..1.595, Y=[-0.117, +0.034]).
    Head center is roughly (0.0, -0.032, 1.50).
    """
    bm = bmesh.new()

    # 1. Hair base dome cap
    segs = 28
    cap_profile = [
        (1.400, -0.010, 0.056, 0.056),  # nape
        (1.445, -0.014, 0.072, 0.074),  # lower occiput
        (1.485, -0.022, 0.082, 0.082),  # mid back/sides
        (1.525, -0.030, 0.086, 0.086),  # temple/crown
        (1.560, -0.034, 0.082, 0.086),  # upper forehead
        (1.592, -0.032, 0.066, 0.074),  # upper crown
        (1.612, -0.030, 0.036, 0.044),  # crown top
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            # Open front face below Z=1.555
            if z < 1.555 and y < -0.052:
                y = -0.052 + (y + 0.052) * 0.20
            ring.append(bm.verts.new((x, y, z)))
        cap_rings.append(ring)

    for i in range(len(cap_rings) - 1):
        ra, rb = cap_rings[i], cap_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

    c_top = bm.verts.new((0.0, -0.030, 1.618))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[-1][k], cap_rings[-1][(k + 1) % segs], cap_rings[-1][(k + 2) % segs], c_top))
    c_bot = bm.verts.new((0.0, -0.010, 1.394))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))

    # 2. Side-swept bangs (parted at X ~ -0.022, sweeping across forehead to +X)
    bang_strands = [
        (
            [(-0.022, -0.088, 1.595), (-0.006, -0.114, 1.562), (0.016, -0.120, 1.535), (0.040, -0.114, 1.515), (0.058, -0.104, 1.500)],
            [0.030, 0.034, 0.030, 0.022, 0.008],
            [0.014, 0.015, 0.013, 0.010, 0.005],
        ),
        (
            [(-0.012, -0.085, 1.600), (0.012, -0.110, 1.566), (0.036, -0.114, 1.538), (0.056, -0.102, 1.512), (0.072, -0.088, 1.494)],
            [0.028, 0.032, 0.028, 0.020, 0.008],
            [0.014, 0.014, 0.012, 0.009, 0.005],
        ),
        (
            [(-0.028, -0.090, 1.590), (-0.024, -0.116, 1.558), (-0.008, -0.120, 1.534), (0.012, -0.118, 1.518), (0.026, -0.114, 1.508)],
            [0.026, 0.028, 0.024, 0.016, 0.007],
            [0.012, 0.013, 0.011, 0.008, 0.004],
        ),
        # Shorter left-side fringe framing left temple (-X)
        (
            [(-0.032, -0.088, 1.592), (-0.050, -0.106, 1.558), (-0.066, -0.102, 1.530), (-0.076, -0.090, 1.502), (-0.080, -0.078, 1.478)],
            [0.026, 0.028, 0.024, 0.016, 0.007],
            [0.013, 0.013, 0.011, 0.008, 0.005],
        ),
    ]
    for pts, ws, ths in bang_strands:
        add_hair_strand(bm, pts, ws, ths)

    # 3. Signature S-curve front tendrils draping over collarbones & upper bust
    for side in (-1.0, 1.0):
        tendril_pts = [
            (side * 0.062, -0.065, 1.575),
            (side * 0.086, -0.064, 1.515),
            (side * 0.088, -0.076, 1.445),
            (side * 0.078, -0.094, 1.370),
            (side * 0.090, -0.106, 1.295),
            (side * 0.104, -0.112, 1.225),
            (side * 0.092, -0.114, 1.170),
            (side * 0.080, -0.108, 1.132),
        ]
        tendril_w = [0.028, 0.032, 0.032, 0.028, 0.026, 0.022, 0.015, 0.006]
        tendril_t = [0.014, 0.016, 0.016, 0.015, 0.014, 0.012, 0.009, 0.005]
        add_hair_strand(bm, tendril_pts, tendril_w, tendril_t)

    # 4. Lush cascading back & side waves (11 overlapping clumps fanning behind shoulders)
    back_angles = [-0.88, -0.70, -0.52, -0.34, -0.16, 0.0, 0.16, 0.34, 0.52, 0.70, 0.88]
    for idx, ang_frac in enumerate(back_angles):
        theta = ang_frac * (math.pi * 0.56)
        sx = math.sin(theta)
        sy = math.cos(theta)
        flare = 1.0 + 0.38 * abs(ang_frac)
        wave_phase = 0.012 if idx % 2 == 0 else -0.010

        pts = [
            (sx * 0.048, -0.022 + sy * 0.048, 1.595),
            (sx * 0.084, -0.016 + sy * 0.072, 1.515),
            (sx * 0.104 * flare, -0.010 + sy * 0.076, 1.420),
            (sx * 0.135 * flare, -0.002 + sy * 0.074 + wave_phase, 1.320),
            (sx * 0.165 * flare,  0.006 + sy * 0.072 - wave_phase, 1.220),
            (sx * 0.182 * flare,  0.010 + sy * 0.070 + wave_phase, 1.135),
            (sx * 0.168 * flare,  0.006 + sy * 0.064, 1.075),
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

    hair_mat = make_mat("MAT_Hostess01_Hair", (0.34, 0.19, 0.12), roughness=0.34, specular=0.68)
    hair_obj.data.materials.append(hair_mat)
    bind_to_head_bone(hair_obj, arm)
    return hair_obj


def build_outfit(col_outfit, body_obj, arm):
    """
    Build Yuzuki's Champagne-Blush Strapless Sweetheart Cocktail/Midi Dress
    fitted to the exact measured VRoid Base Body coordinates:
    - Waist (Z=1.00..1.05): X=[-0.096,0.096], Y=[-0.096,0.046] (Y_center = -0.025)
    - Underbust (Z=1.11..1.14): X=[-0.081,0.081], Y=[-0.106,0.025] (Y_center = -0.040)
    - Bust (Z=1.16..1.21): X=[-0.097,0.097], Y=[-0.126,0.046] (Y_center = -0.040)
    """
    segs = 48

    # --- 1. Sweetheart Cross-Draped Bodice ---
    bm_bod = bmesh.new()
    # (z, y_center, rx, ry, bust_push)
    bod_levels = [
        (1.005, -0.025, 0.102, 0.076, 0.000),  # waist under cummerbund
        (1.055, -0.032, 0.096, 0.072, 0.002),  # lower ribcage
        (1.115, -0.040, 0.092, 0.072, 0.006),  # underbust
        (1.165, -0.042, 0.106, 0.086, 0.016),  # mid bust
        (1.198, -0.040, 0.106, 0.084, 0.012),  # upper bust
        (1.222, -0.038, 0.103, 0.078, 0.006),  # sweetheart rim
    ]
    b_rings = []
    for lvl_idx, (z, yc, rx, ry, b_push) in enumerate(bod_levels):
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry

            if math.cos(ang) > 0 and b_push > 0:
                mound = math.exp(-((abs(x) - 0.052) / 0.042) ** 2)
                cleave = math.exp(-(x / 0.018) ** 2)
                y -= b_push * mound
                y += (b_push * 0.30) * cleave

            z_cur = z
            if lvl_idx >= 4:
                blend = 1.0 if lvl_idx == 5 else 0.45
                if math.cos(ang) > 0:
                    dip_center = -0.028 * math.exp(-(x / 0.022) ** 2)
                    rise_bust = 0.014 * math.exp(-((abs(x) - 0.054) / 0.036) ** 2)
                    z_cur += blend * (dip_center + rise_bust)
                else:
                    z_cur -= blend * 0.034 * (-math.cos(ang))

            # Diagonal surplice crossover drape pleats on front bodice
            if math.cos(ang) > 0.15 and 1.03 < z_cur < 1.21:
                drape = 0.0022 * math.sin((x * 58.0) + (z_cur * 48.0))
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

    satin_mat = make_mat("MAT_Hostess01_Dress_Satin", (0.89, 0.75, 0.66), roughness=0.28, specular=0.62, sheen=0.45)
    bod_obj.data.materials.append(satin_mat)
    bind_via_data_transfer(bod_obj, body_obj, arm)

    # --- 2. Ruched Satin Waistband / Cummerbund ---
    bm_wb = bmesh.new()
    wb_levels = [
        (0.962, -0.021, 0.105, 0.078),
        (0.976, -0.022, 0.106, 0.079),
        (0.990, -0.024, 0.103, 0.076),
        (1.004, -0.025, 0.106, 0.079),
        (1.018, -0.026, 0.105, 0.078),
    ]
    w_rings = []
    for idx, (z, yc, rx, ry) in enumerate(wb_levels):
        ruche = 0.0020 if idx in (1, 3) else 0.0
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * (rx + ruche)
            y = yc - math.cos(ang) * (ry + ruche)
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

    wb_mat = make_mat("MAT_Hostess01_Dress_Waistband", (0.76, 0.59, 0.50), roughness=0.24, specular=0.72, sheen=0.50)
    wb_obj.data.materials.append(wb_mat)
    bind_via_data_transfer(wb_obj, body_obj, arm)

    # --- 3. Inner Pleated Satin Skirt & 4. Outer Sheer Tulle Skirt ---
    def make_skirt(name, z_bottom, flare_scale, pleat_amp, mat, thickness=0.0025):
        bm_s = bmesh.new()
        s_segs = 64
        skirt_stations = [
            (0.00, 0.968, -0.021, 0.104, 0.077),
            (0.15, 0.880, -0.008, 0.172 * flare_scale, 0.138 * flare_scale),
            (0.35, 0.755, -0.002, 0.236 * flare_scale, 0.190 * flare_scale),
            (0.60, 0.605,  0.000, 0.305 * flare_scale, 0.242 * flare_scale),
            (0.85, 0.475,  0.000, 0.356 * flare_scale, 0.282 * flare_scale),
            (1.00, z_bottom, 0.000, 0.382 * flare_scale, 0.302 * flare_scale),
        ]
        s_rings = []
        for t, z, yc, rx, ry in skirt_stations:
            ring = []
            for i in range(s_segs):
                ang = (2.0 * math.pi * i) / s_segs
                pleat = pleat_amp * (0.15 + 0.85 * t) * math.cos(16.0 * ang)
                x = math.sin(ang) * (rx + pleat)
                y = yc - math.cos(ang) * (ry + pleat)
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
        bind_via_data_transfer(sobj, body_obj, arm)
        return sobj

    make_skirt("CH_Hostess01_Yuzuki_Outfit_Skirt_Inner", 0.405, 0.96, 0.010, satin_mat, thickness=0.0025)
    tulle_mat = make_mat("MAT_Hostess01_Dress_Tulle", (0.91, 0.78, 0.70), roughness=0.55, alpha=0.52, specular=0.35, sheen=0.75)
    make_skirt("CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle", 0.370, 1.01, 0.014, tulle_mat, thickness=0.0015)


def build_shoes(col_shoes, body_obj, arm):
    """
    Build CH_Hostess01_Yuzuki_Shoes fitted to Foot (Z=0.055..0.12, X=+/-0.050, Y=[-0.099, 0.070]).
    Stiletto heel extends cleanly down to Z=0.000.
    """
    bm = bmesh.new()
    segs = 16

    for side in (-1.0, 1.0):
        xc = side * 0.050
        shoe_profile = [
            ( 0.068, 0.095, 0.025, 0.024),  # heel collar back
            ( 0.035, 0.084, 0.028, 0.024),  # heel cup
            ( 0.000, 0.070, 0.029, 0.020),  # arch / low-cut vamp
            (-0.040, 0.062, 0.030, 0.018),  # ball of foot
            (-0.082, 0.058, 0.024, 0.014),  # toe taper
            (-0.120, 0.056, 0.010, 0.008),  # pointed toe tip
        ]
        s_rings = []
        for yc, zc, rx, rz in shoe_profile:
            ring = []
            for k in range(segs):
                ang = (2.0 * math.pi * k) / segs
                px = xc + math.cos(ang) * rx
                pz = zc + math.sin(ang) * rz
                ring.append(bm.verts.new((px, yc, pz)))
            s_rings.append(ring)

        for i in range(len(s_rings) - 1):
            ra, rb = s_rings[i], s_rings[i + 1]
            for k in range(segs):
                k2 = (k + 1) % segs
                bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))

        c_back = bm.verts.new((xc, 0.075, 0.095))
        c_tip = bm.verts.new((xc, -0.128, 0.055))
        for k in range(0, segs, 2):
            k1, k2 = (k + 1) % segs, (k + 2) % segs
            bm.faces.new((s_rings[0][k2], s_rings[0][k1], s_rings[0][k], c_back))
            bm.faces.new((s_rings[-1][k], s_rings[-1][k1], s_rings[-1][k2], c_tip))

        # Stiletto heel post from Z=0.064 down to Z=0.000
        h_segs = 8
        heel_profile = [
            (0.055, 0.066, 0.010, 0.011),
            (0.057, 0.035, 0.006, 0.007),
            (0.058, 0.000, 0.005, 0.006),
        ]
        h_rings = []
        for yc, zc, rx, ry in heel_profile:
            ring = []
            for k in range(h_segs):
                ang = (2.0 * math.pi * k) / h_segs
                ring.append(bm.verts.new((xc + math.sin(ang) * rx, yc - math.cos(ang) * ry, zc)))
            h_rings.append(ring)
        for i in range(len(h_rings) - 1):
            ra, rb = h_rings[i], h_rings[i + 1]
            for k in range(h_segs):
                k2 = (k + 1) % h_segs
                bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
        c_hb = bm.verts.new((xc, 0.058, 0.000))
        c_ht = bm.verts.new((xc, 0.055, 0.070))
        for k in range(0, h_segs, 2):
            k1, k2 = (k + 1) % h_segs, (k + 2) % h_segs
            bm.faces.new((h_rings[-1][k2], h_rings[-1][k1], h_rings[-1][k], c_hb))
            bm.faces.new((h_rings[0][k], h_rings[0][k1], h_rings[0][k2], c_ht))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    shoe_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Shoes_Mesh")
    bm.to_mesh(shoe_mesh)
    bm.free()

    shoe_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Shoes", shoe_mesh)
    link_obj_to_collection(shoe_obj, col_shoes)
    set_smooth_shading(shoe_obj)
    sub = shoe_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    shoe_mat = make_mat("MAT_Hostess01_Shoes", (0.86, 0.72, 0.65), roughness=0.26, specular=0.65)
    shoe_obj.data.materials.append(shoe_mat)
    bind_via_data_transfer(shoe_obj, body_obj, arm)
    return shoe_obj


def main():
    blend_path = os.path.join(BASE_DIR, "Hostess01_Yuzuki_WIP.blend")
    bpy.ops.wm.open_mainfile(filepath=blend_path)

    arm = bpy.data.objects["CH_Hostess01_Yuzuki_Armature"]
    body = bpy.data.objects["CH_Hostess01_Yuzuki_Body"]

    col_hair = get_or_create_collection("Hair")
    col_outfit = get_or_create_collection("Outfit")
    col_shoes = get_or_create_collection("Shoes")

    build_hair(col_hair, arm)
    build_outfit(col_outfit, body, arm)
    build_shoes(col_shoes, body, arm)

    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    # Report total triangle count across all meshes
    depsgraph = bpy.context.evaluated_depsgraph_get()
    total_tris = 0
    for obj in bpy.data.objects:
        if obj.type == 'MESH':
            eval_obj = obj.evaluated_get(depsgraph)
            mesh = eval_obj.to_mesh()
            tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
            total_tris += tris
            print(f"  {obj.name}: {tris} tris")
            eval_obj.to_mesh_clear()
    print(f"TOTAL CHARACTER TRIS: {total_tris}")


if __name__ == "__main__":
    main()
