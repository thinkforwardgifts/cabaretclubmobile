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

PREFIX = "CH_Hostess03_Hinata"
PDIR = os.path.join(hc.ROOT_3D, "Hostess03_Hinata")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def sculpt_pushup_cleavage_on_body(body_obj):
    """Sculpt plump, rounded push-up breasts on Body's clean quad topology."""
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
            v.co.y += 0.015 * cleave * wy

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(body_obj.data)
    bm.free()
    for p in body_obj.data.polygons:
        p.use_smooth = True


def z_one_shoulder_hinata(x, y):
    """
    Smooth asymmetric one-shoulder neckline for Hinata (smooth front-to-back blend):
    - Her RIGHT shoulder (-X) is bare: neckline sweeps smoothly over her right breast (~1.238) and tucks under right arm (~1.192).
    - Her LEFT side (+X) rises diagonally up to meet the left-shoulder strap (~1.268).
    """
    u = max(-1.0, min(1.0, x / 0.11))
    wf = hc.smoothstep(0.035, -0.035, y)
    front_z = (
        1.240 + 0.024 * u + 0.010 * (u ** 2)
        + 0.012 * math.exp(-((x + 0.035) / 0.038) ** 2)
        - max(0.0, (-x - 0.064) / 0.05) * 0.030
    )
    back_z = 1.202 + 0.038 * u - max(0.0, (x - 0.075) / 0.04) * 0.025
    return back_z + wf * (front_z - back_z)


def make_torso_target(body_obj, include_left_shoulder=False):
    """Create a temporary Shrinkwrap target from Body excluding arms/lower legs."""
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
    if include_left_shoulder:
        del_v = [
            v for v in bm.verts
            if v.co.x < -0.02 or v.co.x > 0.122 or v.co.z < 1.14 or v.co.z > 1.38
            or (v.co.z < 1.26 and v.co.x > 0.105)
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


def build_one_shoulder_mini(body_obj, arm, col_outfit, sequin_mat, satin_mat):
    """
    Build Hinata's gold sequin one-shoulder mini dress:
    - Shrinkwrap upper bodice/hips (Z=0.845 to z_one_shoulder_hinata) onto Body
    - Extrude clean bodycon mini skirt down from Z=0.845 to Z=0.725
    - Smoothly wrap satin sash BEFORE dress Solidify so there's zero rim-snagging
    - Seamless draped left-shoulder strap + sculpted 3D hip bow
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 64, 22
    z_hip_split = 0.845

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            z_top = z_one_shoulder_hinata(gx, gy)
            z = z_hip_split + t * (z_top - z_hip_split)
            ring.append(bm.verts.new((gx, gy, z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0 = 0.30 + 0.70 * (r_i / (rings_n - 1))
        v1 = 0.30 + 0.70 * ((r_i + 1) / (rings_n - 1))
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    dress_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Mini_Mesh")
    bm.to_mesh(dress_mesh)
    bm.free()

    dress = bpy.data.objects.new(f"{PREFIX}_Outfit_Mini", dress_mesh)
    bpy.context.collection.objects.link(dress)

    torso_tgt = make_torso_target(body_obj, include_left_shoulder=False)
    sw = dress.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0090
    bpy.context.view_layer.objects.active = dress
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    # Smooth only the top neckline ring so front & back edges are razor-clean
    bm_sm = bmesh.new()
    bm_sm.from_mesh(dress.data)
    top_v = [v for v in bm_sm.verts if v.is_boundary and v.co.z > 1.10]
    bmesh.ops.smooth_vert(bm_sm, verts=top_v, factor=0.45, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm_sm.to_mesh(dress.data)
    bm_sm.free()

    # Smoothly extrude bodycon mini skirt from Z=0.845 down to Z=0.725
    bm = bmesh.new()
    bm.from_mesh(dress.data)
    uv_layer = bm.loops.layers.uv.verify()
    bot_verts = [v for v in bm.verts if v.is_boundary and v.co.z < 0.90]
    bot_verts.sort(key=lambda v: math.atan2(v.co.x, -v.co.y))
    n_hip = len(bot_verts)
    skirt_rings = [bot_verts]
    n_skirt_steps = 6
    for s_i in range(1, n_skirt_steps + 1):
        t = s_i / n_skirt_steps
        ring = []
        for v_hip in bot_verts:
            hx, hy, hz = v_hip.co.x, v_hip.co.y, v_hip.co.z
            z = hz - t * (hz - 0.725)
            taper = 1.0 - 0.08 * (t ** 1.1)
            ring.append(bm.verts.new((hx * taper, hy * taper, z)))
        skirt_rings.append(ring)

    for r_i in range(len(skirt_rings) - 1):
        ra, rb = skirt_rings[r_i], skirt_rings[r_i + 1]
        v0 = 0.30 * (1.0 - r_i / n_skirt_steps)
        v1 = 0.30 * (1.0 - (r_i + 1) / n_skirt_steps)
        for k in range(n_hip):
            k2 = (k + 1) % n_hip
            f = bm.faces.new((ra[k2], ra[k], rb[k], rb[k2]))
            f.loops[0][uv_layer].uv = (k / n_hip, v0)
            f.loops[1][uv_layer].uv = ((k + 1) / n_hip, v0)
            f.loops[2][uv_layer].uv = ((k + 1) / n_hip, v1)
            f.loops[3][uv_layer].uv = (k / n_hip, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(dress.data)
    bm.free()

    # Build Sash directly around dress waist (Z=0.948..1.004) pushed radially outward +0.0085m
    # so it NEVER snaps inward inside the dress!
    bm_d_ref = bmesh.new()
    bm_d_ref.from_mesh(dress.data)
    bm_b = bmesh.new()
    uv_b = bm_b.loops.layers.uv.new("UVMap")
    b_segs, b_rings_n = 64, 7
    # Precompute waist radial profile of dress by angle at z in [0.94, 1.01]
    waist_pts = [v.co for v in bm_d_ref.verts if 0.940 <= v.co.z <= 1.015]
    b_rings = []
    for r_i in range(b_rings_n):
        t = r_i / (b_rings_n - 1)
        z = 0.948 + t * 0.056
        pleat_r = 0.0020 * math.sin(t * math.pi * 3.0)
        ring = []
        for s_i in range(b_segs):
            th = (2.0 * math.pi * s_i) / b_segs
            dx, dy = math.sin(th), -math.cos(th)
            # Find nearest angle dress verts near z
            best_r = 0.105
            best_d = 999.0
            for p in waist_pts:
                d = abs(p.z - z) + 0.06 * abs(math.atan2(p.x, -p.y) - th)
                # handle wrap-around
                ang_p = math.atan2(p.x, -p.y)
                da = abs((ang_p - th + math.pi) % (2 * math.pi) - math.pi)
                d = abs(p.z - z) + 0.08 * da
                if d < best_d:
                    best_d = d
                    best_r = math.hypot(p.x, p.y)
            rad = best_r + 0.0072 + pleat_r
            ring.append(bm_b.verts.new((dx * rad, dy * rad, z)))
        b_rings.append(ring)
    bm_d_ref.free()

    for r_i in range(b_rings_n - 1):
        ra, rb = b_rings[r_i], b_rings[r_i + 1]
        for s_i in range(b_segs):
            s2 = (s_i + 1) % b_segs
            f = bm_b.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_b].uv = (s_i / b_segs, r_i / (b_rings_n - 1))
            f.loops[1][uv_b].uv = ((s_i + 1) / b_segs, r_i / (b_rings_n - 1))
            f.loops[2][uv_b].uv = ((s_i + 1) / b_segs, (r_i + 1) / (b_rings_n - 1))
            f.loops[3][uv_b].uv = (s_i / b_segs, (r_i + 1) / (b_rings_n - 1))

    bmesh.ops.recalc_face_normals(bm_b, faces=bm_b.faces)
    belt_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Sash_Mesh")
    bm_b.to_mesh(belt_mesh)
    bm_b.free()

    belt = bpy.data.objects.new(f"{PREFIX}_Outfit_Sash", belt_mesh)
    bpy.context.collection.objects.link(belt)

    sol_b = belt.modifiers.new("Solidify", "SOLIDIFY")
    sol_b.thickness = 0.0036
    sol_b.offset = 1.0
    sol_b.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_b.name)

    for p in belt.data.polygons:
        p.use_smooth = True
    belt.data.materials.append(satin_mat)
    hc.link_obj_to_collection(belt, col_outfit)
    hc.transfer_weights_and_bind(belt, body_obj, arm)

    # Now apply Solidify to dress
    bpy.context.view_layer.objects.active = dress
    sol = dress.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0038
    sol.offset = 1.0
    sol.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in dress.data.polygons:
        p.use_smooth = True
    dress.data.materials.append(sequin_mat)
    hc.link_obj_to_collection(dress, col_outfit)
    hc.transfer_weights_and_bind(dress, body_obj, arm)

    # 2) Seamless Draped One-Shoulder Strap over her LEFT shoulder (+X)
    bm_s = bmesh.new()
    uv_s = bm_s.loops.layers.uv.new("UVMap")
    n_len, n_wid = 24, 7
    strap_grid = []
    for i in range(n_len):
        t = i / (n_len - 1)
        ang = (t - 0.5) * math.pi * 1.12
        cy = math.sin(ang) * 0.078 + 0.004
        cz = 1.192 + math.cos(ang) * 0.165
        end_flare = 1.0 + 0.12 * ((2.0 * abs(t - 0.5)) ** 2)
        cx = 0.058 + 0.008 * math.cos(ang)
        row = []
        for j in range(n_wid):
            u = (j / (n_wid - 1)) - 0.5
            width = (0.032 * end_flare)
            pleat_z = 0.0018 * math.cos(u * math.pi * 4.0)
            row.append(bm_s.verts.new((cx + u * width, cy, cz + pleat_z)))
        strap_grid.append(row)

    for i in range(n_len - 1):
        for j in range(n_wid - 1):
            f = bm_s.faces.new((
                strap_grid[i][j], strap_grid[i + 1][j],
                strap_grid[i + 1][j + 1], strap_grid[i][j + 1]
            ))
            f.loops[0][uv_s].uv = (j / (n_wid - 1), i / (n_len - 1))
            f.loops[1][uv_s].uv = (j / (n_wid - 1), (i + 1) / (n_len - 1))
            f.loops[2][uv_s].uv = ((j + 1) / (n_wid - 1), (i + 1) / (n_len - 1))
            f.loops[3][uv_s].uv = ((j + 1) / (n_wid - 1), i / (n_len - 1))

    bmesh.ops.recalc_face_normals(bm_s, faces=bm_s.faces)
    strap_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Strap_Mesh")
    bm_s.to_mesh(strap_mesh)
    bm_s.free()

    strap = bpy.data.objects.new(f"{PREFIX}_Outfit_Strap", strap_mesh)
    bpy.context.collection.objects.link(strap)

    sh_tgt = make_torso_target(body_obj, include_left_shoulder=True)
    sw_s = strap.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw_s.target = sh_tgt
    sw_s.wrap_method = "NEAREST_SURFACEPOINT"
    sw_s.wrap_mode = "ABOVE_SURFACE"
    sw_s.offset = 0.0085
    bpy.context.view_layer.objects.active = strap
    bpy.ops.object.modifier_apply(modifier=sw_s.name)
    bpy.data.objects.remove(sh_tgt, do_unlink=True)

    sm_s = strap.modifiers.new("Smooth", "SMOOTH")
    sm_s.factor = 0.45
    sm_s.iterations = 2
    bpy.ops.object.modifier_apply(modifier=sm_s.name)

    sol_s = strap.modifiers.new("Solidify", "SOLIDIFY")
    sol_s.thickness = 0.0038
    sol_s.offset = 1.0
    sol_s.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_s.name)

    for p in strap.data.polygons:
        p.use_smooth = True
    strap.data.materials.append(sequin_mat)
    hc.link_obj_to_collection(strap, col_outfit)
    hc.transfer_weights_and_bind(strap, body_obj, arm)

    # 3) Sculpted 3D Champagne-Gold Satin Hip Bow
    build_sculpted_hip_bow(dress, body_obj, arm, col_outfit, satin_mat)


def build_sculpted_hip_bow(dress_obj, body_obj, arm, col_outfit, satin_mat):
    """Build a sculpted 3D satin bow on Hinata's front-left hip (x ~ +0.052)."""
    bm_d = bmesh.new()
    bm_d.from_mesh(dress_obj.data)
    front_pts = [v.co for v in bm_d.verts if v.co.y < -0.02 and abs(v.co.z - 0.972) < 0.025 and abs(v.co.x - 0.052) < 0.022]
    if front_pts:
        knot_c = sum(front_pts, Vector()) / len(front_pts)
    else:
        knot_c = Vector((0.052, -0.095, 0.972))
    knot_c.y -= 0.013
    bm_d.free()

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    kx, ky, kz = knot_c.x, knot_c.y, knot_c.z

    n_u, n_v = 16, 10
    knot_rings = []
    for iv in range(n_v):
        tv = (iv / (n_v - 1)) - 0.5
        ring = []
        for iu in range(n_u):
            ang = (2.0 * math.pi * iu) / n_u
            rx = 0.014 * (1.0 - 0.25 * (tv * 2) ** 2)
            ry = 0.012 * (1.0 - 0.25 * (tv * 2) ** 2)
            ring.append(bm.verts.new((kx + math.cos(ang) * rx, ky + math.sin(ang) * ry, kz + tv * 0.026)))
        knot_rings.append(ring)
    for iv in range(n_v - 1):
        for iu in range(n_u):
            iu2 = (iu + 1) % n_u
            f = bm.faces.new((knot_rings[iv][iu], knot_rings[iv][iu2], knot_rings[iv + 1][iu2], knot_rings[iv + 1][iu]))
            for l in f.loops:
                l[uv_layer].uv = (iu / n_u, iv / (n_v - 1))
    bm.faces.new(knot_rings[0][::-1])
    bm.faces.new(knot_rings[-1])

    def add_bow_loop(side_sign, yaw_curve, tilt_z, loop_len=0.088, loop_height=0.064):
        n_path, n_prof = 24, 12
        loop_rings = []
        for ip in range(n_path):
            tp = (2.0 * math.pi * ip) / n_path
            s_out = 0.5 * (1.0 - math.cos(tp))
            half_w = 0.008 + (loop_height * 0.5) * (s_out ** 0.65)
            open_d = 0.016 * math.sin(tp) * (0.4 + 0.6 * s_out)
            lx = side_sign * s_out * loop_len
            ly = open_d + yaw_curve * (s_out ** 1.35)
            lz = tilt_z * s_out - 0.008 * math.sin(tp)

            ring = []
            for j in range(n_prof):
                tj = (2.0 * math.pi * j) / n_prof
                wz = math.cos(tj) * half_w
                wy = math.sin(tj) * 0.0034 + 0.0028 * math.cos(tj * 3.0) * s_out
                pinch = 1.0 - 0.16 * math.exp(-((math.cos(tj)) / 0.35) ** 2) * s_out
                ring.append(bm.verts.new((kx + lx * pinch, ky + ly + wy, kz + lz + wz)))
            loop_rings.append(ring)

        for ip in range(n_path):
            ip2 = (ip + 1) % n_path
            for j in range(n_prof):
                j2 = (j + 1) % n_prof
                f = bm.faces.new((loop_rings[ip][j], loop_rings[ip2][j], loop_rings[ip2][j2], loop_rings[ip][j2]))
                for l in f.loops:
                    l[uv_layer].uv = (ip / n_path, j / n_prof)

    add_bow_loop(side_sign=-1.0, yaw_curve=-0.016, tilt_z=-0.015, loop_len=0.086, loop_height=0.064)
    add_bow_loop(side_sign=+1.0, yaw_curve=+0.044, tilt_z=-0.014, loop_len=0.080, loop_height=0.064)

    def add_ribbon_tail(x_end_offset, y_end_offset, z_end, width_bot, twist_deg):
        n_steps, n_w = 16, 8
        grid = []
        for i in range(n_steps):
            t = i / (n_steps - 1)
            cx = kx + x_end_offset * (t ** 1.05)
            cy = ky - 0.006 + y_end_offset * (t ** 0.85) - 0.016 * math.sin(t * math.pi)
            cz = kz - 0.010 - t * (kz - 0.010 - z_end)
            w = 0.022 + (width_bot - 0.022) * (t ** 0.78)
            row = []
            for j in range(n_w):
                u = (j / (n_w - 1)) - 0.5
                ang_t = math.radians(twist_deg * t)
                dx = u * w * math.cos(ang_t)
                dy = u * w * math.sin(ang_t) + 0.003 * math.cos(u * math.pi * 3.0) * t
                dz_tip = -0.015 * u * (t ** 3)
                row.append(bm.verts.new((cx + dx, cy + dy, cz + dz_tip)))
            grid.append(row)

        for i in range(n_steps - 1):
            for j in range(n_w - 1):
                f = bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
                for l in f.loops:
                    l[uv_layer].uv = (j / (n_w - 1), i / (n_steps - 1))

    add_ribbon_tail(x_end_offset=-0.022, y_end_offset=-0.024, z_end=0.675, width_bot=0.048, twist_deg=-10.0)
    add_ribbon_tail(x_end_offset=+0.054, y_end_offset=+0.012, z_end=0.692, width_bot=0.052, twist_deg=+18.0)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bow_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Bow_Mesh")
    bm.to_mesh(bow_mesh)
    bm.free()

    bow = bpy.data.objects.new(f"{PREFIX}_Outfit_Bow", bow_mesh)
    bpy.context.collection.objects.link(bow)

    sol_bow = bow.modifiers.new("Solidify", "SOLIDIFY")
    sol_bow.thickness = 0.0028
    sol_bow.offset = 0.0
    sol_bow.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol_bow.name)

    for p in bow.data.polygons:
        p.use_smooth = True
    bow.data.materials.append(satin_mat)
    hc.link_obj_to_collection(bow, col_outfit)
    hc.transfer_weights_and_bind(bow, body_obj, arm)


def build_hinata_hair(cols, arm, body_obj, face_obj, hair_mat):
    """
    Build Hinata's golden-blonde hair:
    - Shrinkwrap Hair_FullCap onto Body (z>1.425, which holds the back of VRoid's skull y_max=+0.1216!)
      plus upper Face forehead, so 0% of the back skull is ever exposed.
    - Swept-up back/nape strands + side-swept bangs + S-curve high ponytail.
    """
    # 1) Build Hair_FullCap wrapping the true skull (x: -0.088..+0.088, y: -0.105..+0.122, z: 1.425..1.603)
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
            # Keep forehead/face open in front below Z=1.558
            if z < 1.558 and y < -0.056:
                y = -0.056 + (y + 0.056) * 0.12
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

    # 2) Lush overlapping bangs + side locks + S-curve high ponytail (scale=1.0 => 4.4cm wide)
    strands = [
        # Side-swept bangs (parted on her left x=+0.040, overlapping smoothly across forehead to -X)
        ([(0.042, -0.048, 1.594), (0.022, -0.088, 1.570), (-0.008, -0.100, 1.532), (-0.042, -0.092, 1.494), (-0.070, -0.068, 1.460)],
         [1.05, 1.45, 1.45, 1.05, 0.25], -8),
        ([(0.032, -0.056, 1.592), (0.008, -0.092, 1.564), (-0.022, -0.098, 1.524), (-0.054, -0.086, 1.484)],
         [1.00, 1.38, 1.28, 0.25], -5),
        ([(0.018, -0.064, 1.590), (-0.008, -0.095, 1.558), (-0.038, -0.094, 1.516), (-0.068, -0.074, 1.472)],
         [0.95, 1.32, 1.15, 0.22], 0),
        ([(-0.002, -0.070, 1.588), (-0.028, -0.094, 1.552), (-0.056, -0.086, 1.508), (-0.080, -0.062, 1.465)],
         [0.90, 1.20, 0.95, 0.20], 6),
        # Right-temple bangs & face-framing lock (-X)
        ([(-0.025, -0.055, 1.586), (-0.060, -0.082, 1.545), (-0.084, -0.056, 1.494), (-0.088, -0.028, 1.448)],
         [0.95, 1.25, 0.95, 0.24], 16),
        # Left-side swept wisp & temple lock (+X)
        ([(0.040, -0.054, 1.590), (0.068, -0.078, 1.546), (0.086, -0.050, 1.494), (0.086, -0.020, 1.445)],
         [1.00, 1.28, 0.95, 0.24], -16),
        # Crown sweep into high ponytail tie (0.028, 0.072, 1.612)
        ([(-0.038, -0.032, 1.600), (-0.010, 0.010, 1.622), (0.015, 0.048, 1.622), (0.028, 0.072, 1.612)],
         [1.20, 1.40, 1.10, 0.65], 0),
        ([(0.005, -0.040, 1.604), (0.015, 0.008, 1.625), (0.024, 0.048, 1.622), (0.028, 0.072, 1.612)],
         [1.25, 1.45, 1.15, 0.65], 0),
        ([(0.045, -0.028, 1.596), (0.050, 0.012, 1.618), (0.038, 0.048, 1.618), (0.028, 0.072, 1.612)],
         [1.20, 1.35, 1.05, 0.65], 0),
        # Swept-up back & nape strands (placed outside Body skull y=+0.1216, tilted 180 deg so crescent belly faces +Y!)
        ([(-0.052, 0.088, 1.430), (-0.042, 0.122, 1.495), (-0.015, 0.118, 1.560), (0.028, 0.072, 1.612)],
         [1.05, 1.45, 1.30, 0.65], 180),
        ([(-0.020, 0.105, 1.425), (-0.016, 0.132, 1.495), (0.004, 0.122, 1.562), (0.028, 0.072, 1.612)],
         [1.15, 1.55, 1.35, 0.65], 180),
        ([(0.012, 0.108, 1.425), (0.018, 0.132, 1.495), (0.024, 0.120, 1.562), (0.028, 0.072, 1.612)],
         [1.15, 1.55, 1.35, 0.65], 180),
        ([(0.044, 0.092, 1.430), (0.054, 0.122, 1.495), (0.045, 0.114, 1.562), (0.028, 0.072, 1.612)],
         [1.08, 1.45, 1.25, 0.65], 180),
        ([(0.068, 0.055, 1.435), (0.078, 0.092, 1.500), (0.062, 0.096, 1.565), (0.028, 0.072, 1.612)],
         [0.98, 1.35, 1.15, 0.60], 150),
        ([(-0.068, 0.050, 1.438), (-0.072, 0.092, 1.502), (-0.038, 0.102, 1.568), (0.028, 0.072, 1.612)],
         [0.98, 1.35, 1.15, 0.60], -150),
    ]

    # Lush, cohesive S-curve high wavy ponytail cascading over her LEFT shoulder (+X)
    ax, ay, az = 0.028, 0.072, 1.612
    pony_specs = [
        # (dx_arch, dy_arch, dz_peak, x_end, y_end, z_end, sc_mid, tilt_deg)
        (0.000, 0.000, 0.095, 0.145, 0.012, 1.240, 2.05, 0),
        (0.024, -0.015, 0.088, 0.165, -0.010, 1.268, 1.75, -18),
        (-0.022, 0.015, 0.082, 0.125, 0.035, 1.225, 1.75, 18),
        (0.036, 0.008, 0.075, 0.178, 0.022, 1.298, 1.55, -28),
        (-0.012, -0.020, 0.084, 0.132, -0.024, 1.275, 1.55, 12),
        (0.016, 0.024, 0.068, 0.152, 0.048, 1.252, 1.45, 28),
        (0.042, -0.006, 0.060, 0.188, 0.004, 1.328, 1.28, -35),
        (-0.024, 0.002, 0.072, 0.112, 0.018, 1.262, 1.28, 25),
        (0.010, -0.010, 0.098, 0.155, 0.004, 1.255, 1.60, 8),
        (-0.008, 0.012, 0.090, 0.138, 0.026, 1.235, 1.55, -10),
    ]
    for idx, (dxm, dym, dzp, xe, ye, ze, sc_mid, tilt) in enumerate(pony_specs):
        ph = idx * 0.55
        p0 = (ax, ay, az)
        p1 = (ax + 0.036 + dxm * 0.4, ay + 0.015 + dym * 0.4, az + dzp)
        p2 = (ax + 0.092 + dxm, ay + 0.025 + dym, az + dzp * 0.38)
        p3 = (xe - 0.035 + 0.018 * math.sin(ph), ye + 0.020, 0.5 * (az + ze) + 0.01)
        p4 = (xe + 0.028 + 0.014 * math.cos(ph), ye - 0.018, ze + 0.065)
        p5 = (xe - 0.005, ye - 0.012, ze + 0.025)
        p6 = (xe + 0.048, ye - 0.002, ze)  # bouncy outward anime curl tip
        strands.append((
            [p0, p1, p2, p3, p4, p5, p6],
            [0.95, sc_mid, sc_mid * 1.14, sc_mid * 0.98, sc_mid * 0.78, sc_mid * 0.52, 0.22],
            tilt,
        ))

    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.42, res_u=6)

    bpy.ops.mesh.primitive_torus_add(
        major_radius=0.025, minor_radius=0.007,
        major_segments=22, minor_segments=8,
        location=(0.028, 0.072, 1.612),
        rotation=(math.radians(48), math.radians(-18), 0),
    )
    tie = bpy.context.active_object
    tie.name = f"{PREFIX}_Hair_Tie"
    for p in tie.data.polygons:
        p.use_smooth = True
    tie.data.materials.append(hair_mat)
    hc.link_obj_to_collection(tie, cols["Hair"])
    tie.parent = arm
    if hb:
        tie.vertex_groups.new(name=hb).add(list(range(len(tie.data.vertices))), 1.0, "REPLACE")
    tie.modifiers.new("Armature", "ARMATURE").object = arm


def build_hinata_all():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX,
        skin_srgb=(0.98, 0.80, 0.70),
        skin_ao_srgb=(0.86, 0.56, 0.44),
        iris_srgb=(0.14, 0.62, 0.30),
        brow_srgb=(0.58, 0.40, 0.14),
        lip_srgb=(0.93, 0.58, 0.50),
        bust_boost=0.028,
        bust_inward=0.042,
        cleave_depth=0.015,
        waist_tuck=0.07,
    )
    sculpt_pushup_cleavage_on_body(body)

    hair_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Hair", (0.86, 0.64, 0.24),
        roughness=0.28, specular=0.72, aniso=0.58, ao_dark=(0.48, 0.30, 0.09)
    )
    build_hinata_hair(cols, arm, body, face, hair_mat)

    sequin_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_SequinGold", (0.95, 0.72, 0.22),
        roughness=0.23, metallic=0.80, specular=0.92, sheen=0.20
    )
    sq_nt = sequin_mat.node_tree
    sq_bsdf = sq_nt.nodes.get("Principled BSDF")
    vor = sq_nt.nodes.new("ShaderNodeTexVoronoi")
    vor.inputs["Scale"].default_value = 340.0
    vor.inputs["Randomness"].default_value = 0.85
    sbump = sq_nt.nodes.new("ShaderNodeBump")
    sbump.inputs["Strength"].default_value = 0.55
    sq_nt.links.new(vor.outputs["Distance"], sbump.inputs["Height"])
    sq_nt.links.new(sbump.outputs["Normal"], sq_bsdf.inputs["Normal"])
    cr = sq_nt.nodes.new("ShaderNodeValToRGB")
    cr.color_ramp.elements[0].position = 0.2
    cr.color_ramp.elements[0].color = (0.14, 0.14, 0.14, 1.0)
    cr.color_ramp.elements[1].position = 0.85
    cr.color_ramp.elements[1].color = (0.34, 0.34, 0.34, 1.0)
    sq_nt.links.new(vor.outputs["Color"], cr.inputs["Fac"])
    sq_nt.links.new(cr.outputs["Color"], sq_bsdf.inputs["Roughness"])

    satin_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_SatinGold", (0.97, 0.80, 0.36),
        roughness=0.21, metallic=0.58, specular=0.85, aniso=0.45, sheen=0.40
    )

    build_one_shoulder_mini(body, arm, cols["Outfit"], sequin_mat, satin_mat)

    shoe_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Shoes", (0.94, 0.72, 0.24),
        roughness=0.20, metallic=0.85, specular=0.92
    )
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc, ankle_strap=False)

    # Cull hidden Body faces inside the mini dress AFTER Shrinkwrap & weight transfer
    # Include covered bust up to Z=1.185 so zero skin ever pokes through the bodice!
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    hidden_v = [
        v for v in bm_cull.verts
        if (0.76 <= v.co.z <= 1.155 and abs(v.co.x) < 0.115)
        or (1.155 < v.co.z <= 1.190 and abs(v.co.x) < 0.085 and v.co.y < 0.02)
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
    add_l("SPOT", "RimGold", (-0.8, 1.9, 2.15), (0, 0, 1.25), 220, (1.0, 0.85, 0.55))
    add_l("AREA", "FaceSoft", (0.0, -1.35, 1.58), (0, -0.05, 1.48), 28, (1.0, 0.95, 0.90), size=0.9)

    cam_d = bpy.data.cameras.new("Cam")
    cam_d.lens = 58.0
    cam = bpy.data.objects.new("Cam", cam_d)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    views = [
        ("cabaret_front", (0.0, -2.75, 0.95), (0.0, 0.0, 0.88), 52.0),
        ("cabaret_face_closeup", (0.06, -0.82, 1.54), (0.03, 0.0, 1.50), 64.0),
        ("cabaret_bodice_closeup", (0.02, -1.08, 1.08), (0.02, -0.02, 1.02), 62.0),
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
    build_hinata_all()
