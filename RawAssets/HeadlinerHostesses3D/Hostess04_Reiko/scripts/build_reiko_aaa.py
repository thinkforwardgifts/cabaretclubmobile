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

PREFIX = "CH_Hostess04_Reiko"
PDIR = os.path.join(hc.ROOT_3D, "Hostess04_Reiko")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def sculpt_pushup_cleavage_on_body(body_obj):
    """Sculpt plump, rounded push-up breasts for Reiko's deep-plunge halter bodice."""
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 1.08 <= z <= 1.248 and abs(x) < 0.125 and y < 0.015:
            wy = hc.smoothstep(0.015, -0.035, y)
            wz = math.exp(-((z - 1.164) / 0.044) ** 2)
            wx = math.exp(-((abs(x) - 0.036) / 0.030) ** 2)
            inward_pull = -math.copysign(0.007, x) * wz * math.exp(-((abs(x) - 0.065) / 0.025) ** 2) * wy
            v.co.x += inward_pull
            v.co.y -= 0.027 * wz * wx * wy
            v.co.z += 0.005 * wz * wx * wy

            cleave = math.exp(-(x / 0.008) ** 2) * math.exp(-((z - 1.178) / 0.032) ** 2)
            v.co.y += 0.011 * cleave * wy

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(body_obj.data)
    bm.free()
    for p in body_obj.data.polygons:
        p.use_smooth = True


def z_plunge_reiko(x, y):
    """
    Crisp, taut crossover V-plunge halter neckline for Reiko (matches 4. Reiko):
    - Front center (x=0): clean rounded-V nadir at Z=1.115
    - Taut straight diagonal rise from |x|=0 to |x|=0.056 (Z=1.244) over bust cups
    - Clean tuck under arms (Z=1.185) and smooth low halter back (Z=1.148)
    """
    wf = hc.smoothstep(0.035, -0.035, y)
    ax = abs(x)
    # Taut linear-ish V rise from x=0..0.056, rounded slightly at the very nadir (ax < 0.008)
    u = min(1.0, ax / 0.056)
    v_curve = (u ** 1.35)
    front_v = 1.118 + 0.126 * v_curve
    arm_tuck = max(0.0, (ax - 0.064) / 0.045) * 0.052
    front_z = front_v - arm_tuck
    back_z = 1.148 + 0.010 * math.exp(-(ax / 0.05) ** 2)
    return back_z + wf * (front_z - back_z)


def make_torso_target(body_obj, include_neck=False):
    """Temporary Shrinkwrap target from Body torso/hips (excluding arms and lower legs)."""
    bpy.ops.object.select_all(action="DESELECT")
    body_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    bpy.ops.object.duplicate()
    tgt = bpy.context.active_object
    tgt.name = "_TempTorsoTarget"
    for m in list(tgt.modifiers):
        tgt.modifiers.remove(m)
    bm = bmesh.new()
    bm.from_mesh(tgt.data)
    if include_neck:
        del_v = [
            v for v in bm.verts
            if abs(v.co.x) > 0.088 or v.co.z < 1.15 or v.co.z > 1.40
        ]
    else:
        del_v = [
            v for v in bm.verts
            if abs(v.co.x) > 0.148
            or (v.co.z > 1.08 and abs(v.co.x) > 0.108)
            or v.co.z < 0.78
        ]
    bmesh.ops.delete(bm, geom=del_v, context="VERTS")
    bm.to_mesh(tgt.data)
    bm.free()
    return tgt


def build_reiko_plunge_gown(body_obj, arm, col_outfit, satin_mat):
    """
    Build Reiko's crimson silk-satin plunge halter gown:
    - 80-segment Shrinkwrapped bodice/hips (Z=0.845 to z_plunge_reiko) for razor-clean V-edges
    - Sleek column-to-mermaid silhouette (hugs hips-to-knees, flares gracefully at hem)
    - Diagonal wrap slit exposing her left leg (+X) cleanly
    - Seamless tapered halter straps from bust cups around back of neck
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 80, 26
    z_hip_split = 0.845

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            z_top = z_plunge_reiko(gx, gy)
            z = z_hip_split + t * (z_top - z_hip_split)
            ring.append(bm.verts.new((gx, gy, z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0 = 0.35 + 0.65 * (r_i / (rings_n - 1))
        v1 = 0.35 + 0.65 * ((r_i + 1) / (rings_n - 1))
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    gown_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Gown_Mesh")
    bm.to_mesh(gown_mesh)
    bm.free()

    gown = bpy.data.objects.new(f"{PREFIX}_Outfit_Gown", gown_mesh)
    bpy.context.collection.objects.link(gown)

    torso_tgt = make_torso_target(body_obj, include_neck=False)
    sw = gown.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0130
    bpy.context.view_layer.objects.active = gown
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    bm = bmesh.new()
    bm.from_mesh(gown.data)
    uv_layer = bm.loops.layers.uv.verify()
    # Unfold any Shrinkwrap triangle overlaps along the steep V-plunge edges, then offset forward off bust
    v_zone = [v for v in bm.verts if v.co.y < 0.0 and abs(v.co.x) < 0.058 and 1.10 <= v.co.z <= 1.23]
    for _ in range(3):
        bmesh.ops.smooth_vert(bm, verts=v_zone, factor=0.45, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    for v in v_zone:
        v.co.y -= 0.0090

    bust_l_pts = [v.co.copy() for v in bm.verts if v.co.y < -0.03 and 0.048 <= v.co.x <= 0.068 and v.co.z > 1.21]
    bust_r_pts = [v.co.copy() for v in bm.verts if v.co.y < -0.03 and -0.068 <= v.co.x <= -0.048 and v.co.z > 1.21]
    peak_l = max(bust_l_pts, key=lambda p: p.z) if bust_l_pts else Vector((0.056, -0.095, 1.238))
    peak_r = max(bust_r_pts, key=lambda p: p.z) if bust_r_pts else Vector((-0.056, -0.095, 1.238))

    # Smooth waist/hip ring (Z=0.84..1.05) before extruding skirt so there are zero pinched triangles
    hip_v = [v for v in bm.verts if not v.is_boundary and 0.84 <= v.co.z <= 1.05]
    bmesh.ops.smooth_vert(bm, verts=hip_v, factor=0.35, use_axis_x=True, use_axis_y=True, use_axis_z=True)

    # Extrude sleek column-to-mermaid skirt from Z=0.845 down to Z=0.045 with DIAGONAL WRAP SLIT (+X)
    bot_verts = [v for v in bm.verts if v.is_boundary and v.co.z < 0.89]
    bot_verts.sort(key=lambda v: math.atan2(v.co.x, -v.co.y))
    n_hip = len(bot_verts)

    slit_th = 0.36
    slit_idx = min(
        range(n_hip),
        key=lambda i: abs((math.atan2(bot_verts[i].co.x, -bot_verts[i].co.y) - slit_th + math.pi) % (2 * math.pi) - math.pi),
    )

    ordered_hip = bot_verts[slit_idx:] + bot_verts[:slit_idx]
    v_slit_dup = bm.verts.new(ordered_hip[0].co.copy())
    skirt_rings = [ordered_hip + [v_slit_dup]]

    n_skirt_steps = 18
    for s_i in range(1, n_skirt_steps + 1):
        t = s_i / n_skirt_steps
        ring = []
        n_ring = n_hip + 1
        for k in range(n_ring):
            v_hip = skirt_rings[0][k]
            hx, hy, hz = v_hip.co.x, v_hip.co.y, v_hip.co.z
            th = math.atan2(hx, -hy)
            z = hz - t * (hz - 0.045)

            # Column-to-mermaid profile: sleekly fitted down to knees (t=0.52), then graceful evening flare!
            if t <= 0.52:
                k_knee = t / 0.52
                scale_xy = 1.0 - 0.02 * math.sin(k_knee * math.pi * 0.5)
                flare_x = scale_xy
                flare_y = scale_xy
            else:
                k_fl = ((t - 0.52) / 0.48) ** 1.28
                flare_x = 0.98 * (1.0 + 0.82 * k_fl)
                flare_y = 0.98 * (1.0 + 0.76 * k_fl)

            pleat = 0.006 * (t ** 1.1) * math.cos(10.0 * th)
            x = hx * flare_x + math.sin(th) * pleat
            front_w = max(0.0, math.cos(th))
            back_w = max(0.0, -math.cos(th))
            y = hy * flare_y - math.cos(th) * pleat - 0.048 * (t ** 1.15) * front_w + 0.075 * (t ** 0.95) * back_w

            # Smooth slit opening around exposed left leg (+X) with zero outer-thigh clipping
            if k < 9:
                w_f = ((9 - k) / 9.0) ** 1.35
                open_amt = (t ** 0.55) * w_f
                x += 0.128 * open_amt
                y -= 0.018 * open_amt
            elif k > n_ring - 10:
                w_f = ((k - (n_ring - 10)) / 9.0) ** 1.35
                open_amt = (t ** 0.55) * w_f
                x -= 0.105 * open_amt
                y -= 0.032 * open_amt

            ring.append(bm.verts.new((x, y, z)))
        skirt_rings.append(ring)

    for r_i in range(len(skirt_rings) - 1):
        ra, rb = skirt_rings[r_i], skirt_rings[r_i + 1]
        v0 = 0.35 * (1.0 - r_i / n_skirt_steps)
        v1 = 0.35 * (1.0 - (r_i + 1) / n_skirt_steps)
        for k in range(n_hip):
            f = bm.faces.new((ra[k + 1], ra[k], rb[k], rb[k + 1]))
            f.loops[0][uv_layer].uv = ((k + 1) / n_hip, v0)
            f.loops[1][uv_layer].uv = (k / n_hip, v0)
            f.loops[2][uv_layer].uv = (k / n_hip, v1)
            f.loops[3][uv_layer].uv = ((k + 1) / n_hip, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(gown.data)
    bm.free()

    sol = gown.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0022
    sol.offset = 1.0
    sol.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in gown.data.polygons:
        p.use_smooth = True
    gown.data.materials.append(satin_mat)
    hc.link_obj_to_collection(gown, col_outfit)
    hc.transfer_weights_and_bind(gown, body_obj, arm)

    # Seamless Shrinkwrapped Halter Straps: start 3.5cm inside bust cup, centered on outer cup, flush offset!
    bm_st = bmesh.new()
    uv_st = bm_st.loops.layers.uv.new("UVMap")
    for side, pk in ((-1.0, peak_r), (1.0, peak_l)):
        n_len, n_wid = 22, 6
        grid = []
        for i in range(n_len):
            t = i / (n_len - 1)
            p_start = Vector((side * max(abs(pk.x), 0.058), pk.y + 0.008, pk.z - 0.035))
            p_mid = Vector((side * 0.048, -0.050, 1.305))
            p_neck_side = Vector((side * 0.040, 0.004, 1.372))
            p_neck_back = Vector((side * 0.022, 0.042, 1.378))
            u1 = 1.0 - t
            c = (
                (u1 ** 3) * p_start
                + 3 * (u1 ** 2) * t * p_mid
                + 3 * u1 * (t ** 2) * p_neck_side
                + (t ** 3) * p_neck_back
            )
            w = 0.028 - 0.011 * (t ** 0.85)
            row = []
            for j in range(n_wid):
                u = (j / (n_wid - 1)) - 0.5
                row.append(bm_st.verts.new((c.x + side * u * w * 0.85, c.y + u * w * 0.40, c.z)))
            grid.append(row)
        for i in range(n_len - 1):
            for j in range(n_wid - 1):
                f = bm_st.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
                for lp in f.loops:
                    lp[uv_st].uv = (j / (n_wid - 1), i / (n_len - 1))

    bmesh.ops.recalc_face_normals(bm_st, faces=bm_st.faces)
    halter_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Halter_Mesh")
    bm_st.to_mesh(halter_mesh)
    bm_st.free()
    halter = bpy.data.objects.new(f"{PREFIX}_Outfit_Halter", halter_mesh)
    bpy.context.collection.objects.link(halter)

    neck_tgt = make_torso_target(body_obj, include_neck=True)
    sw_h = halter.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw_h.target = neck_tgt
    sw_h.wrap_method = "NEAREST_SURFACEPOINT"
    sw_h.wrap_mode = "ABOVE_SURFACE"
    sw_h.offset = 0.0105
    bpy.context.view_layer.objects.active = halter
    bpy.ops.object.modifier_apply(modifier=sw_h.name)
    bpy.data.objects.remove(neck_tgt, do_unlink=True)

    sol_h = halter.modifiers.new("Solidify", "SOLIDIFY")
    sol_h.thickness = 0.0022
    sol_h.offset = 1.0
    sol_h.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_h.name)

    for p in halter.data.polygons:
        p.use_smooth = True
    halter.data.materials.append(satin_mat)
    hc.link_obj_to_collection(halter, col_outfit)
    hc.transfer_weights_and_bind(halter, body_obj, arm)


def build_reiko_opera_gloves(body_obj, arm, col_outfit, glove_mat):
    """
    Build elbow-length opera gloves sliced PERPENDICULAR to the arm bone axis
    for razor-clean circular cuffs right above the elbows!
    """
    bpy.context.view_layer.update()
    l_sh = arm.matrix_world @ arm.pose.bones["J_Bip_L_UpperArm"].head
    l_el = arm.matrix_world @ arm.pose.bones["J_Bip_L_LowerArm"].head
    r_sh = arm.matrix_world @ arm.pose.bones["J_Bip_R_UpperArm"].head
    r_el = arm.matrix_world @ arm.pose.bones["J_Bip_R_LowerArm"].head

    l_dir = (l_el - l_sh).normalized()
    r_dir = (r_el - r_sh).normalized()
    l_cuff_d = 0.72 * (l_el - l_sh).length
    r_cuff_d = 0.72 * (r_el - r_sh).length

    def is_in_glove(co, margin=0.0):
        if co.z > 1.26:
            return False
        if co.x > 0.08:
            return (co - l_sh).dot(l_dir) >= (l_cuff_d + margin)
        if co.x < -0.08:
            return (co - r_sh).dot(r_dir) >= (r_cuff_d + margin)
        return False

    bpy.ops.object.select_all(action="DESELECT")
    body_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    bpy.ops.object.duplicate()
    gloves = bpy.context.active_object
    gloves.name = f"{PREFIX}_Outfit_Gloves"

    bm = bmesh.new()
    bm.from_mesh(gloves.data)
    del_v = [v for v in bm.verts if not is_in_glove(v.co, margin=0.0)]
    bmesh.ops.delete(bm, geom=del_v, context="VERTS")
    # Snap cuff boundary vertices onto the exact perpendicular plane so there are ZERO sawtooth notches!
    for v in bm.verts:
        if v.is_boundary and abs(v.co.x) < 0.28 and v.co.z > 1.00:
            if v.co.x > 0:
                d = (v.co - l_sh).dot(l_dir)
                v.co += l_dir * (l_cuff_d - d)
            else:
                d = (v.co - r_sh).dot(r_dir)
                v.co += r_dir * (r_cuff_d - d)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * 0.0024
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(gloves.data)
    bm.free()

    sol_g = gloves.modifiers.new("Solidify", "SOLIDIFY")
    sol_g.thickness = 0.0018
    sol_g.offset = 1.0
    sol_g.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_g.name)

    for p in gloves.data.polygons:
        p.use_smooth = True
    gloves.data.materials.clear()
    gloves.data.materials.append(glove_mat)
    hc.link_obj_to_collection(gloves, col_outfit)

    # Cull covered forearm/hand vertices from Body (keep 2.5cm overlap under cuff)
    bm_b = bmesh.new()
    bm_b.from_mesh(body_obj.data)
    cull_b = [v for v in bm_b.verts if is_in_glove(v.co, margin=0.025)]
    bmesh.ops.delete(bm_b, geom=cull_b, context="VERTS")
    bm_b.to_mesh(body_obj.data)
    bm_b.free()


def build_reiko_hair(cols, arm, hair_mat):
    """
    Build Reiko's Old-Hollywood auburn side-swept waves:
    - Smooth Hair_FullCap tucked above forehead hairline (no horizontal shelf!)
    - Lush sweeping Veronica Lake S-curve waves cascading over her RIGHT shoulder (-X)
    - Smooth overlapping back waves covering Body's back skull (y_max=+0.1216)
    """
    bm_c = bmesh.new()
    uv_c = bm_c.loops.layers.uv.new("UVMap")
    segs = 32
    cap_profile = [
        (1.428, 0.022, 0.086, 0.106),
        (1.470, 0.014, 0.094, 0.115),
        (1.515, 0.008, 0.098, 0.122),
        (1.562, 0.004, 0.094, 0.118),
        (1.595, 0.002, 0.076, 0.098),
        (1.616, 0.000, 0.044, 0.058),
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            # Tuck front behind forehead all the way up to Z=1.618 so the swept wave forms the natural hairline!
            if z < 1.618 and y < -0.020:
                y = -0.020 + (y + 0.020) * 0.10
            ring.append(bm_c.verts.new((x, y, z)))
        cap_rings.append(ring)
    for i in range(len(cap_rings) - 1):
        ra, rb = cap_rings[i], cap_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            f = bm_c.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
            for lp in f.loops:
                lp[uv_c].uv = (k / segs, 0.7)
    c_top = bm_c.verts.new((0.0, 0.000, 1.622))
    for k in range(0, segs, 2):
        bm_c.faces.new((cap_rings[-1][k], cap_rings[-1][(k + 1) % segs], cap_rings[-1][(k + 2) % segs], c_top))
    c_bot = bm_c.verts.new((0.0, 0.022, 1.424))
    for k in range(0, segs, 2):
        bm_c.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))

    bmesh.ops.recalc_face_normals(bm_c, faces=bm_c.faces)
    bcap_mesh = bpy.data.meshes.new(f"{PREFIX}_Hair_FullCap_Mesh")
    bm_c.to_mesh(bcap_mesh)
    bm_c.free()
    bcap = bpy.data.objects.new(f"{PREFIX}_Hair_FullCap", bcap_mesh)
    bpy.context.collection.objects.link(bcap)
    for p in bcap.data.polygons:
        p.use_smooth = True
    bcap.data.materials.append(hair_mat)
    hc.link_obj_to_collection(bcap, cols["Hair"])
    hb = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    bcap.parent = arm
    if hb:
        bcap.vertex_groups.new(name=hb).add(list(range(len(bcap.data.vertices))), 1.0, "REPLACE")
    bcap.modifiers.new("Armature", "ARMATURE").object = arm

    strands = [
        # Swept front-crown arch from left part (+X=0.042) sweeping UP & across forehead down RIGHT side (-X)
        ([(0.044, -0.056, 1.588), (0.012, -0.090, 1.612), (-0.045, -0.095, 1.592), (-0.092, -0.068, 1.530),
          (-0.122, -0.028, 1.462), (-0.088, -0.045, 1.395), (-0.124, -0.032, 1.325), (-0.088, -0.048, 1.250)],
         [1.05, 1.55, 1.85, 1.90, 1.80, 1.60, 1.28, 0.35], 10),
        ([(0.030, -0.066, 1.586), (-0.012, -0.096, 1.602), (-0.068, -0.088, 1.568), (-0.106, -0.050, 1.500),
          (-0.130, -0.014, 1.430), (-0.095, -0.030, 1.362), (-0.126, -0.020, 1.298), (-0.092, -0.038, 1.235)],
         [0.95, 1.45, 1.75, 1.80, 1.68, 1.50, 1.18, 0.32], 16),
        ([(0.045, -0.038, 1.600), (0.002, -0.068, 1.622), (-0.058, -0.065, 1.595), (-0.105, -0.020, 1.522),
          (-0.134, 0.012, 1.448), (-0.102, 0.002, 1.375), (-0.128, 0.010, 1.308), (-0.096, -0.010, 1.245)],
         [1.00, 1.45, 1.70, 1.75, 1.65, 1.45, 1.12, 0.30], 24),
        # Outer-right S-curve volume wave (-X)
        ([(-0.042, -0.020, 1.602), (-0.090, -0.022, 1.565), (-0.125, 0.022, 1.488), (-0.138, 0.042, 1.408),
          (-0.108, 0.020, 1.340), (-0.130, 0.015, 1.278), (-0.095, -0.008, 1.232)],
         [0.95, 1.40, 1.65, 1.60, 1.38, 1.02, 0.28], 30),
        # Left-side tucked wave (+X, curving behind left ear down to Z~1.34)
        ([(0.042, -0.056, 1.588), (0.074, -0.070, 1.564), (0.094, -0.036, 1.508), (0.098, 0.008, 1.438),
          (0.088, 0.032, 1.378), (0.072, 0.012, 1.338)],
         [0.95, 1.35, 1.42, 1.28, 0.95, 0.28], -18),
        ([(0.048, -0.032, 1.598), (0.084, -0.025, 1.558), (0.104, 0.018, 1.492), (0.105, 0.048, 1.418),
          (0.092, 0.050, 1.355), (0.074, 0.022, 1.325)],
         [0.95, 1.30, 1.38, 1.22, 0.90, 0.25], -25),
        # Smooth overlapping back-of-head waves covering Body's back skull (y=+0.1216) cleanly
        ([(-0.060, 0.055, 1.592), (-0.078, 0.105, 1.535), (-0.085, 0.110, 1.455), (-0.082, 0.088, 1.380), (-0.075, 0.055, 1.315)],
         [1.10, 1.55, 1.55, 1.35, 0.38], 160),
        ([(-0.025, 0.070, 1.595), (-0.032, 0.124, 1.535), (-0.036, 0.126, 1.455), (-0.042, 0.102, 1.380), (-0.048, 0.068, 1.320)],
         [1.15, 1.60, 1.60, 1.40, 0.38], 180),
        ([(0.012, 0.072, 1.595), (0.012, 0.128, 1.535), (0.010, 0.128, 1.455), (0.000, 0.102, 1.380), (-0.012, 0.068, 1.325)],
         [1.15, 1.60, 1.60, 1.40, 0.38], 180),
        ([(0.048, 0.062, 1.592), (0.056, 0.118, 1.535), (0.060, 0.116, 1.455), (0.058, 0.090, 1.380), (0.055, 0.055, 1.330)],
         [1.10, 1.55, 1.55, 1.32, 0.38], -165),
        ([(0.072, 0.038, 1.585), (0.088, 0.088, 1.530), (0.092, 0.090, 1.450), (0.085, 0.068, 1.375), (0.075, 0.038, 1.332)],
         [1.00, 1.40, 1.40, 1.18, 0.35], -145),
    ]

    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.57, res_u=6)


def build_reiko_all():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX,
        skin_srgb=(0.99, 0.87, 0.82),
        skin_ao_srgb=(0.86, 0.64, 0.58),
        iris_srgb=(0.42, 0.10, 0.14),
        brow_srgb=(0.32, 0.11, 0.06),
        lip_srgb=(0.64, 0.04, 0.08),
        bust_boost=0.030,
        bust_inward=0.044,
        cleave_depth=0.015,
        waist_tuck=0.07,
    )
    sculpt_pushup_cleavage_on_body(body)

    if face.data.shape_keys:
        for kb in face.data.shape_keys.key_blocks:
            if kb.name == "target_1":
                kb.value = 0.22

    hair_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Hair", (0.44, 0.15, 0.07),
        roughness=0.28, specular=0.68, aniso=0.58, ao_dark=(0.18, 0.05, 0.02)
    )
    build_reiko_hair(cols, arm, hair_mat)

    # Rich deep crimson-burgundy silk/velvet (non-plastic! soft diagonal wrap drape bump)
    satin_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Gown", (0.32, 0.012, 0.028),
        roughness=0.42, specular=0.46, sheen=0.30, aniso=0.38
    )
    g_nt = satin_mat.node_tree
    g_bsdf = g_nt.nodes.get("Principled BSDF")
    tc = g_nt.nodes.new("ShaderNodeTexCoord")
    wv = g_nt.nodes.new("ShaderNodeTexWave")
    wv.wave_type = "BANDS"
    wv.bands_direction = "DIAGONAL"
    wv.inputs["Scale"].default_value = 9.0
    wv.inputs["Distortion"].default_value = 3.2
    gbump = g_nt.nodes.new("ShaderNodeBump")
    gbump.inputs["Strength"].default_value = 0.14
    g_nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
    g_nt.links.new(wv.outputs["Fac"], gbump.inputs["Height"])
    g_nt.links.new(gbump.outputs["Normal"], g_bsdf.inputs["Normal"])

    build_reiko_plunge_gown(body, arm, cols["Outfit"], satin_mat)

    glove_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Gloves", (0.26, 0.010, 0.024),
        roughness=0.44, specular=0.42, sheen=0.25, aniso=0.30
    )
    build_reiko_opera_gloves(body, arm, cols["Outfit"], glove_mat)

    shoe_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Shoes", (0.34, 0.015, 0.035),
        roughness=0.20, specular=0.88
    )
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc, ankle_strap=False)

    # Cull hidden Body faces inside the gown AFTER Shrinkwrap & weight transfer:
    # - Covered torso/hips: Z in [0.85, 1.095]
    # - Covered under-bust cups ONLY (|x| > 0.036, Z in [1.095, 1.210]) — center plunge cleavage untouched!
    # - Covered RIGHT leg ONLY (x < -0.012, Z in [0.12, 0.85])
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    # Keep ALL chest/bust skin above Z=1.06 intact; cull full torso+hips below Z=1.06 (abs(x)<0.15)
    # and covered RIGHT leg (x < -0.012) so zero outer-hip or thigh skin ever pokes through!
    hidden_v = [
        v for v in bm_cull.verts
        if (0.84 <= v.co.z <= 1.060 and abs(v.co.x) < 0.150)
        or (0.00 <= v.co.z < 0.84 and v.co.x < -0.012 and v.co.x > -0.145)
    ]
    bmesh.ops.delete(bm_cull, geom=hidden_v, context="VERTS")
    bm_cull.to_mesh(body.data)
    bm_cull.free()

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
            ld.spot_blend = 0.5
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    add_l("AREA", "KeyWarm", (1.3, -2.1, 2.0), (0, 0, 1.05), 185, (1.0, 0.90, 0.78), size=1.6)
    add_l("AREA", "FillCool", (-1.8, -1.6, 1.5), (0, 0, 1.05), 85, (0.78, 0.86, 1.0), size=2.0)
    add_l("SPOT", "RimCrimson", (-0.8, 1.9, 2.15), (0, 0, 1.25), 220, (1.0, 0.55, 0.60))
    add_l("AREA", "FaceSoft", (0.0, -1.35, 1.58), (0, -0.05, 1.48), 28, (1.0, 0.95, 0.90), size=0.9)

    cam_d = bpy.data.cameras.new("Cam")
    cam_d.lens = 58.0
    cam = bpy.data.objects.new("Cam", cam_d)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    views = [
        ("cabaret_front", (0.0, -2.75, 0.95), (0.0, 0.0, 0.88), 52.0),
        ("cabaret_face_closeup", (0.06, -0.82, 1.54), (0.02, 0.0, 1.50), 64.0),
        ("cabaret_bodice_closeup", (0.00, -0.92, 1.18), (0.00, -0.02, 1.12), 62.0),
        ("cabaret_34", (1.45, -2.25, 1.05), (0.0, 0.0, 0.90), 54.0),
        ("cabaret_back", (0.0, 2.65, 1.02), (0.0, 0.0, 0.95), 52.0),
    ]
    for vname, loc, tgt, lens in views:
        cam_d.lens = lens
        cam.location = loc
        cam.rotation_euler = (Vector(tgt) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, f"{vname}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    build_reiko_all()
