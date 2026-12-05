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

PREFIX = "CH_Hostess07_Kanae"
PDIR = os.path.join(hc.ROOT_3D, "Hostess07_Kanae")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def sculpt_pushup_cleavage_on_body(body_obj):
    """Sculpt rounded push-up breasts for Kanae's off-shoulder sweetheart gown."""
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 1.08 <= z <= 1.245 and abs(x) < 0.125 and y < 0.015:
            wy = hc.smoothstep(0.015, -0.035, y)
            wz = math.exp(-((z - 1.164) / 0.044) ** 2)
            wx = math.exp(-((abs(x) - 0.036) / 0.030) ** 2)
            inward_pull = -math.copysign(0.007, x) * wz * math.exp(-((abs(x) - 0.065) / 0.025) ** 2) * wy
            v.co.x += inward_pull
            v.co.y -= 0.027 * wz * wx * wy
            v.co.z += 0.005 * wz * wx * wy

            cleave = math.exp(-(x / 0.008) ** 2) * math.exp(-((z - 1.178) / 0.032) ** 2)
            v.co.y += 0.014 * cleave * wy
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(body_obj.data)
    bm.free()
    for p in body_obj.data.polygons:
        p.use_smooth = True


def z_sweetheart_kanae(x, y):
    """Sweetheart off-shoulder neckline for Kanae."""
    wf = hc.smoothstep(0.035, -0.035, y)
    ax = abs(x)
    peaks = math.exp(-((ax - 0.048) / 0.036) ** 2)
    dip = math.exp(-(x / 0.020) ** 2)
    side_drop = max(0.0, (ax - 0.068) / 0.050)
    front_z = 1.224 + 0.020 * peaks - 0.022 * dip - 0.020 * side_drop
    back_z = 1.185
    return back_z + wf * (front_z - back_z)


def make_torso_target(body_obj):
    """Temporary Shrinkwrap target from Body torso/hips (excluding arms & lower legs)."""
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


def build_kanae_gown(body_obj, arm, col_outfit, gown_mat, gold_mat):
    """
    Build Kanae's emerald-green off-shoulder sweetheart gown:
    - Shrinkwrapped sweetheart bodice/hips (Z=0.845 to z_sweetheart_kanae)
    - Floor-length mermaid skirt (Z=0.845 to Z=0.055)
    - Off-shoulder draped arm bands wrapped cleanly around upper arms
    - Sculpted antique-gold rose hip brooch on her front-left hip (+X)
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 64, 18
    z_hip_split = 0.845

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            z_top = z_sweetheart_kanae(gx, gy)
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

    torso_tgt = make_torso_target(body_obj)
    sw = gown.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0115
    bpy.context.view_layer.objects.active = gown
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    bm = bmesh.new()
    bm.from_mesh(gown.data)
    uv_layer = bm.loops.layers.uv.verify()
    interior_v = [v for v in bm.verts if not v.is_boundary and v.co.z <= 1.10]
    bmesh.ops.smooth_vert(bm, verts=interior_v, factor=0.25, use_axis_x=True, use_axis_y=True, use_axis_z=True)

    # Sample hip brooch position at front-left hip (x ~ +0.055, z ~ 0.96)
    hip_pts = [v.co.copy() for v in bm.verts if v.co.y < -0.02 and abs(v.co.z - 0.960) < 0.025 and abs(v.co.x - 0.055) < 0.025]
    brooch_c = sum(hip_pts, Vector()) / len(hip_pts) if hip_pts else Vector((0.055, -0.095, 0.960))

    # Extrude sleek mermaid skirt from Z=0.845 down to Z=0.055
    bot_verts = [v for v in bm.verts if v.is_boundary and v.co.z < 0.89]
    bot_verts.sort(key=lambda v: math.atan2(v.co.x, -v.co.y))
    n_hip = len(bot_verts)
    skirt_rings = [bot_verts]
    n_skirt_steps = 16
    for s_i in range(1, n_skirt_steps + 1):
        t = s_i / n_skirt_steps
        ring = []
        for v_hip in bot_verts:
            hx, hy, hz = v_hip.co.x, v_hip.co.y, v_hip.co.z
            th = math.atan2(hx, -hy)
            z = hz - t * (hz - 0.055)
            if t <= 0.45:
                k_knee = t / 0.45
                scale_xy = 1.0 - 0.14 * math.sin(k_knee * math.pi * 0.5)
                x = hx * scale_xy
                y = hy * scale_xy
            else:
                k_fl = ((t - 0.45) / 0.55) ** 1.28
                pleat = 0.010 * k_fl * math.cos(10.0 * th)
                x = hx * 0.86 * (1.0 + 0.95 * k_fl) + math.sin(th) * pleat
                y = hy * 0.86 * (1.0 + 0.85 * k_fl) - math.cos(th) * pleat
            front_w = max(0.0, math.cos(th))
            back_w = max(0.0, -math.cos(th))
            y += -0.028 * (t ** 1.1) * front_w + 0.058 * (t ** 0.95) * back_w
            ring.append(bm.verts.new((x, y, z)))
        skirt_rings.append(ring)

    for r_i in range(len(skirt_rings) - 1):
        ra, rb = skirt_rings[r_i], skirt_rings[r_i + 1]
        v0 = 0.35 * (1.0 - r_i / n_skirt_steps)
        v1 = 0.35 * (1.0 - (r_i + 1) / n_skirt_steps)
        for k in range(n_hip):
            k2 = (k + 1) % n_hip
            f = bm.faces.new((ra[k2], ra[k], rb[k], rb[k2]))
            f.loops[0][uv_layer].uv = (k / n_hip, v0)
            f.loops[1][uv_layer].uv = ((k + 1) / n_hip, v0)
            f.loops[2][uv_layer].uv = ((k + 1) / n_hip, v1)
            f.loops[3][uv_layer].uv = (k / n_hip, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(gown.data)
    bm.free()

    sol = gown.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0032
    sol.offset = 1.0
    sol.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in gown.data.polygons:
        p.use_smooth = True
    gown.data.materials.append(gown_mat)
    hc.link_obj_to_collection(gown, col_outfit)
    hc.transfer_weights_and_bind(gown, body_obj, arm)

    # 2) Off-shoulder draped arm bands wrapped 360 degrees around upper arms
    bpy.context.view_layer.update()
    l_sh = arm.matrix_world @ arm.pose.bones["J_Bip_L_UpperArm"].head
    l_el = arm.matrix_world @ arm.pose.bones["J_Bip_L_LowerArm"].head
    r_sh = arm.matrix_world @ arm.pose.bones["J_Bip_R_UpperArm"].head
    r_el = arm.matrix_world @ arm.pose.bones["J_Bip_R_LowerArm"].head

    # Temporary arm-only target for Shrinkwrap
    bpy.ops.object.select_all(action="DESELECT")
    body_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    bpy.ops.object.duplicate()
    arm_tgt = bpy.context.active_object
    arm_tgt.name = "_TempArmTarget"
    for m in list(arm_tgt.modifiers):
        arm_tgt.modifiers.remove(m)
    bm_at = bmesh.new()
    bm_at.from_mesh(arm_tgt.data)
    del_at = [v for v in bm_at.verts if abs(v.co.x) < 0.085 or v.co.z < 1.05]
    bmesh.ops.delete(bm_at, geom=del_at, context="VERTS")
    bm_at.to_mesh(arm_tgt.data)
    bm_at.free()

    bm_s = bmesh.new()
    uv_s = bm_s.loops.layers.uv.new("UVMap")
    for side, sh, el in ((1.0, l_sh, l_el), (-1.0, r_sh, r_el)):
        adir = (el - sh).normalized()
        alen = (el - sh).length
        # Orthonormal basis around arm axis
        up_ref = Vector((0.0, 0.0, 1.0))
        u_vec = adir.cross(up_ref).normalized()
        v_vec = u_vec.cross(adir).normalized()

        n_ring, n_len = 24, 9
        rings_s = []
        for il in range(n_len):
            t = il / (n_len - 1)
            d = (0.08 + t * 0.30) * alen
            c = sh + adir * d
            # Gentle inward tilt at top edge so inner sleeve tucks toward bodice
            pleat = 0.0022 * math.sin(t * math.pi * 3.0)
            rad = 0.068 + pleat
            ring = []
            for ir in range(n_ring):
                ang = (2.0 * math.pi * ir) / n_ring
                pt = c + (u_vec * math.cos(ang) + v_vec * math.sin(ang)) * rad
                ring.append(bm_s.verts.new(pt))
            rings_s.append(ring)

        for il in range(n_len - 1):
            ra, rb = rings_s[il], rings_s[il + 1]
            for ir in range(n_ring):
                ir2 = (ir + 1) % n_ring
                f = bm_s.faces.new((ra[ir], ra[ir2], rb[ir2], rb[ir]))
                for lp in f.loops:
                    lp[uv_s].uv = (ir / n_ring, il / (n_len - 1))

    bmesh.ops.recalc_face_normals(bm_s, faces=bm_s.faces)
    sl_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Sleeves_Mesh")
    bm_s.to_mesh(sl_mesh)
    bm_s.free()
    sleeves = bpy.data.objects.new(f"{PREFIX}_Outfit_Sleeves", sl_mesh)
    bpy.context.collection.objects.link(sleeves)

    sw_sl = sleeves.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw_sl.target = arm_tgt
    sw_sl.wrap_method = "NEAREST_SURFACEPOINT"
    sw_sl.wrap_mode = "ABOVE_SURFACE"
    sw_sl.offset = 0.0055
    bpy.context.view_layer.objects.active = sleeves
    bpy.ops.object.modifier_apply(modifier=sw_sl.name)
    bpy.data.objects.remove(arm_tgt, do_unlink=True)

    sol_s = sleeves.modifiers.new("Solidify", "SOLIDIFY")
    sol_s.thickness = 0.0028
    sol_s.offset = 1.0
    sol_s.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_s.name)

    for p in sleeves.data.polygons:
        p.use_smooth = True
    sleeves.data.materials.append(gown_mat)
    hc.link_obj_to_collection(sleeves, col_outfit)
    hc.transfer_weights_and_bind(sleeves, body_obj, arm)

    # 3) Sculpted Antique-Gold Rose Hip Brooch at brooch_c
    build_gold_rose_brooch(brooch_c, body_obj, arm, col_outfit, gold_mat)


def build_gold_rose_brooch(center_co, body_obj, arm, col_outfit, gold_mat):
    """Build a sculpted antique-gold rose rosette brooch on Kanae's front-left hip."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    cx, cy, cz = center_co.x, center_co.y - 0.008, center_co.z

    def add_petal(r_in, r_out, ang_mid, ang_span, z_tilt, y_pop, segs_u=6, segs_v=5):
        grid = []
        for iv in range(segs_v):
            tv = iv / (segs_v - 1)
            r = r_in + tv * (r_out - r_in)
            row = []
            for iu in range(segs_u):
                tu = (iu / (segs_u - 1)) - 0.5
                ang = ang_mid + tu * ang_span * (0.55 + 0.55 * math.sin(tv * math.pi * 0.75))
                cup = 0.005 * math.cos(tu * math.pi) * math.sin(tv * math.pi)
                px = cx + math.cos(ang) * r
                pz = cz + math.sin(ang) * r + z_tilt * tv
                py = cy - y_pop * (tv ** 0.8) - cup
                row.append(bm.verts.new((px, py, pz)))
            grid.append(row)
        for iv in range(segs_v - 1):
            for iu in range(segs_u - 1):
                f = bm.faces.new((grid[iv][iu], grid[iv + 1][iu], grid[iv + 1][iu + 1], grid[iv][iu + 1]))
                for lp in f.loops:
                    lp[uv_layer].uv = (iu / (segs_u - 1), iv / (segs_v - 1))

    # Inner bud petals (5)
    for k in range(5):
        add_petal(0.004, 0.020, (2.0 * math.pi * k) / 5.0, 1.35, 0.001, 0.015)
    # Outer rose petals (7)
    for k in range(7):
        add_petal(0.014, 0.040, (2.0 * math.pi * k) / 7.0 + 0.3, 1.15, -0.002, 0.010)
    # Two gold leaves below-right of the rose
    add_petal(0.024, 0.058, -0.65, 0.55, -0.004, 0.006)
    add_petal(0.024, 0.055, -1.25, 0.55, -0.004, 0.006)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Brooch_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    brooch = bpy.data.objects.new(f"{PREFIX}_Outfit_Brooch", mesh)
    bpy.context.collection.objects.link(brooch)
    sol_b = brooch.modifiers.new("Solidify", "SOLIDIFY")
    sol_b.thickness = 0.0022
    sol_b.offset = 0.0
    sol_b.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_b.name)

    for p in brooch.data.polygons:
        p.use_smooth = True
    brooch.data.materials.append(gold_mat)
    hc.link_obj_to_collection(brooch, col_outfit)
    hc.transfer_weights_and_bind(brooch, body_obj, arm)


def build_kanae_hair(cols, arm, hair_mat):
    """
    Build Kanae's chestnut-brown braided crown & curled chignon updo:
    - Full skull cap covering Body's back-of-head skull (y_max=+0.1216)
    - Center-parted soft waves sweeping back around temples
    - Braided halo crown over top of head
    - Curled chignon bun cluster at nape
    """
    bm_c = bmesh.new()
    uv_c = bm_c.loops.layers.uv.new("UVMap")
    segs = 32
    cap_profile = [
        (1.428, 0.022, 0.086, 0.106),
        (1.470, 0.014, 0.094, 0.115),
        (1.515, 0.008, 0.098, 0.122),
        (1.558, 0.004, 0.094, 0.118),
        (1.592, 0.002, 0.076, 0.098),
        (1.615, 0.000, 0.044, 0.058),
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            if z < 1.568 and y < -0.050:
                y = -0.050 + (y + 0.050) * 0.12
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
        # Center-parted soft waves sweeping back around temples on both sides
        ([(-0.008, -0.072, 1.588), (-0.045, -0.088, 1.568), (-0.088, -0.055, 1.522), (-0.095, 0.002, 1.468), (-0.068, 0.055, 1.425)],
         [0.95, 1.38, 1.45, 1.25, 0.55], 15),
        ([(0.008, -0.072, 1.588), (0.045, -0.088, 1.568), (0.088, -0.055, 1.522), (0.095, 0.002, 1.468), (0.068, 0.055, 1.425)],
         [0.95, 1.38, 1.45, 1.25, 0.55], -15),
        # Lower temple & ear-framing curled puffs
        ([(-0.025, -0.055, 1.580), (-0.075, -0.065, 1.535), (-0.098, -0.020, 1.468), (-0.082, 0.025, 1.418)],
         [0.85, 1.25, 1.25, 0.65], 20),
        ([(0.025, -0.055, 1.580), (0.075, -0.065, 1.535), (0.098, -0.020, 1.468), (0.082, 0.025, 1.418)],
         [0.85, 1.25, 1.25, 0.65], -20),
        # Swept back-of-head updo strands converging into nape chignon (y=+0.125 -> +0.095, z=1.43)
        ([(-0.045, 0.058, 1.592), (-0.058, 0.118, 1.535), (-0.048, 0.118, 1.465), (-0.025, 0.095, 1.425)],
         [1.05, 1.45, 1.35, 0.65], 180),
        ([(0.000, 0.062, 1.596), (0.000, 0.126, 1.535), (0.000, 0.124, 1.465), (0.000, 0.098, 1.425)],
         [1.10, 1.55, 1.40, 0.65], 180),
        ([(0.045, 0.058, 1.592), (0.058, 0.118, 1.535), (0.048, 0.118, 1.465), (0.025, 0.095, 1.425)],
         [1.05, 1.45, 1.35, 0.65], 180),
    ]

    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.55, res_u=6)

    # Braided halo crown over top of head
    bpy.ops.mesh.primitive_torus_add(
        major_radius=0.078, minor_radius=0.017,
        major_segments=32, minor_segments=10,
        location=(0.0, -0.018, 1.578),
        rotation=(math.radians(38), 0, 0),
    )
    halo = bpy.context.active_object
    halo.name = f"{PREFIX}_Hair_BraidCrown"
    for p in halo.data.polygons:
        p.use_smooth = True
    halo.data.materials.append(hair_mat)
    hc.link_obj_to_collection(halo, cols["Hair"])

    # Curled low chignon bun cluster at nape (visible from front at lower neck sides & back!)
    bun_specs = [
        ("BunCenter", (0.000, 0.095, 1.432), (1.15, 0.85, 0.90), 0.046),
        ("BunCurlL", (0.058, 0.022, 1.415), (0.85, 0.85, 0.95), 0.028),
        ("BunCurlR", (-0.058, 0.022, 1.415), (0.85, 0.85, 0.95), 0.028),
    ]
    bun_objs = [halo]
    for bname, loc, sc, rad in bun_specs:
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=rad, location=loc)
        bo = bpy.context.active_object
        bo.name = f"{PREFIX}_Hair_{bname}"
        bo.scale = sc
        bpy.ops.object.transform_apply(scale=True)
        for p in bo.data.polygons:
            p.use_smooth = True
        bo.data.materials.append(hair_mat)
        hc.link_obj_to_collection(bo, cols["Hair"])
        bun_objs.append(bo)

    for ho in bun_objs:
        ho.parent = arm
        if hb:
            ho.vertex_groups.new(name=hb).add(list(range(len(ho.data.vertices))), 1.0, "REPLACE")
        ho.modifiers.new("Armature", "ARMATURE").object = arm


def build_kanae_all():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX,
        skin_srgb=(0.99, 0.87, 0.82),
        skin_ao_srgb=(0.86, 0.64, 0.58),
        iris_srgb=(0.62, 0.52, 0.16),
        brow_srgb=(0.24, 0.12, 0.08),
        lip_srgb=(0.90, 0.56, 0.56),
        bust_boost=0.026,
        bust_inward=0.040,
        cleave_depth=0.014,
        waist_tuck=0.07,
    )
    sculpt_pushup_cleavage_on_body(body)

    if face.data.shape_keys:
        for kb in face.data.shape_keys.key_blocks:
            if kb.name == "target_1":
                kb.value = 0.16

    hair_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Hair", (0.24, 0.11, 0.08),
        roughness=0.34, specular=0.58, aniso=0.50, ao_dark=(0.10, 0.04, 0.03)
    )
    build_kanae_hair(cols, arm, hair_mat)

    gown_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Gown", (0.035, 0.24, 0.14),
        roughness=0.38, specular=0.48, sheen=0.35
    )
    g_nt = gown_mat.node_tree
    g_bsdf = g_nt.nodes.get("Principled BSDF")
    tc = g_nt.nodes.new("ShaderNodeTexCoord")
    wv = g_nt.nodes.new("ShaderNodeTexWave")
    wv.wave_type = "BANDS"
    wv.bands_direction = "DIAGONAL"
    wv.inputs["Scale"].default_value = 9.0
    wv.inputs["Distortion"].default_value = 3.0
    gbump = g_nt.nodes.new("ShaderNodeBump")
    gbump.inputs["Strength"].default_value = 0.10
    g_nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
    g_nt.links.new(wv.outputs["Fac"], gbump.inputs["Height"])
    g_nt.links.new(gbump.outputs["Normal"], g_bsdf.inputs["Normal"])

    gold_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_GoldBrooch", (0.88, 0.68, 0.24),
        roughness=0.24, metallic=0.85, specular=0.90
    )
    build_kanae_gown(body, arm, cols["Outfit"], gown_mat, gold_mat)

    shoe_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Shoes", (0.03, 0.20, 0.12),
        roughness=0.26, specular=0.68
    )
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc, ankle_strap=False)

    # Cull hidden Body torso & legs inside the floor-length gown AFTER Shrinkwrap & weight transfer
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    hidden_v = [
        v for v in bm_cull.verts
        if (0.12 <= v.co.z <= 1.135 and abs(v.co.x) < 0.145)
        or (1.135 < v.co.z <= 1.188 and 0.022 <= abs(v.co.x) < 0.105 and v.co.y < 0.02)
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
    add_l("SPOT", "RimGold", (-0.8, 1.9, 2.15), (0, 0, 1.25), 220, (1.0, 0.85, 0.60))
    add_l("AREA", "FaceSoft", (0.0, -1.35, 1.58), (0, -0.05, 1.48), 28, (1.0, 0.95, 0.90), size=0.9)

    cam_d = bpy.data.cameras.new("Cam")
    cam_d.lens = 58.0
    cam = bpy.data.objects.new("Cam", cam_d)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    views = [
        ("cabaret_front", (0.0, -2.75, 0.95), (0.0, 0.0, 0.88), 52.0),
        ("cabaret_face_closeup", (0.00, -0.82, 1.54), (0.00, 0.0, 1.50), 64.0),
        ("cabaret_bodice_closeup", (0.00, -1.02, 1.08), (0.00, -0.02, 1.04), 60.0),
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
    build_kanae_all()
