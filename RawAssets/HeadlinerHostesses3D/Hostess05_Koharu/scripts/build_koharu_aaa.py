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

PREFIX = "CH_Hostess05_Koharu"
PDIR = os.path.join(hc.ROOT_3D, "Hostess05_Koharu")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def sculpt_bust_on_body(body_obj):
    """Subtle rounded bust shaping for Koharu's strapless corset bodice."""
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 1.08 <= z <= 1.245 and abs(x) < 0.125 and y < 0.015:
            wy = hc.smoothstep(0.015, -0.035, y)
            wz = math.exp(-((z - 1.166) / 0.044) ** 2)
            wx = math.exp(-((abs(x) - 0.036) / 0.030) ** 2)
            v.co.y -= 0.022 * wz * wx * wy
            v.co.z += 0.004 * wz * wx * wy
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(body_obj.data)
    bm.free()
    for p in body_obj.data.polygons:
        p.use_smooth = True


def z_strapless_koharu(x, y):
    """Clean strapless corset neckline (straight/softly curved across bust, tucked under arms)."""
    wf = hc.smoothstep(0.035, -0.035, y)
    ax = abs(x)
    bust_curve = 0.008 * math.exp(-((ax - 0.042) / 0.040) ** 2)
    arm_tuck = max(0.0, (ax - 0.068) / 0.045) * 0.040
    front_z = 1.240 + bust_curve - arm_tuck
    back_z = 1.188
    return back_z + wf * (front_z - back_z)


def make_torso_target(body_obj):
    """Temporary Shrinkwrap target from Body torso/waist (excluding arms & legs)."""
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
        or v.co.z < 0.85
    ]
    bmesh.ops.delete(bm, geom=del_v, context="VERTS")
    bm.to_mesh(tgt.data)
    bm.free()
    return tgt


def build_koharu_tutu_dress(body_obj, arm, col_outfit, bodice_mat, skirt_mat, petti_mat):
    """
    Build Koharu's pastel lilac strapless ruffled tutu mini dress:
    - Shrinkwrapped strapless corset bodice down to basque waist (Z ~ 0.945 front V, 0.975 sides)
    - 3 layered wavy ruffled tutu skirt tiers (Upper, Middle, Bottom Petticoat) with Solidify
    """
    # 1) Strapless Bodice (basque waist -> z_strapless_koharu)
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 64, 16

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            # Basque waist dips slightly to V at front-center (th=0)
            z_bot = 0.972 - 0.028 * math.exp(-(gx / 0.055) ** 2) * hc.smoothstep(0.02, -0.04, gy)
            z_top = z_strapless_koharu(gx, gy)
            z = z_bot + t * (z_top - z_bot)
            ring.append(bm.verts.new((gx, gy, z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0 = r_i / (rings_n - 1)
        v1 = (r_i + 1) / (rings_n - 1)
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bodice_mesh = bpy.data.meshes.new(f"{PREFIX}_Outfit_Bodice_Mesh")
    bm.to_mesh(bodice_mesh)
    bm.free()

    bodice = bpy.data.objects.new(f"{PREFIX}_Outfit_Bodice", bodice_mesh)
    bpy.context.collection.objects.link(bodice)

    torso_tgt = make_torso_target(body_obj)
    sw = bodice.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0100
    bpy.context.view_layer.objects.active = bodice
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    # Smooth bodice interior slightly for clean corset finish + sample waist loop
    bm_b = bmesh.new()
    bm_b.from_mesh(bodice.data)
    interior_v = [v for v in bm_b.verts if not v.is_boundary]
    bmesh.ops.smooth_vert(bm_b, verts=interior_v, factor=0.30, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm_b.to_mesh(bodice.data)
    waist_pts = [v.co.copy() for v in bm_b.verts if v.is_boundary and v.co.z < 1.02]
    waist_pts.sort(key=lambda p: math.atan2(p.x, -p.y))
    bm_b.free()

    sol = bodice.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0032
    sol.offset = 1.0
    sol.use_rim = True
    bpy.ops.object.modifier_apply(modifier=sol.name)

    for p in bodice.data.polygons:
        p.use_smooth = True
    bodice.data.materials.append(bodice_mat)
    hc.link_obj_to_collection(bodice, col_outfit)
    hc.transfer_weights_and_bind(bodice, body_obj, arm)

    # 2) Helper to build a ruffled bell-shaped tutu tier
    def add_ruffle_tier(name, mat, z_top_shift, z_bot, r_flare_x, r_flare_y, n_waves, wave_r, wave_z, phase):
        bm_t = bmesh.new()
        uv_t = bm_t.loops.layers.uv.new("UVMap")
        t_segs = 96
        t_rings_n = 10
        t_rings = []

        # Interpolate waist radius at each of t_segs angles
        w_rad = []
        for s_i in range(t_segs):
            th = (2.0 * math.pi * s_i) / t_segs
            best = min(waist_pts, key=lambda p: abs((math.atan2(p.x, -p.y) - th + math.pi) % (2 * math.pi) - math.pi))
            w_rad.append((best.x, best.y, best.z + z_top_shift))

        for r_i in range(t_rings_n):
            t = r_i / (t_rings_n - 1)
            ring = []
            for s_i in range(t_segs):
                th = (2.0 * math.pi * s_i) / t_segs
                wx, wy, wz = w_rad[s_i]
                # Bell curve flare from waist to ruffled edge
                bell = (t ** 0.72)
                ruffle_amp = (t ** 1.25)
                dr = wave_r * ruffle_amp * math.cos(n_waves * th + phase)
                dz = wave_z * ruffle_amp * math.sin(n_waves * th + phase)
                rx_base = math.hypot(wx, wy)
                r_curr = rx_base + bell * (r_flare_x - rx_base) + dr
                y_scale = r_flare_y / r_flare_x
                px = math.sin(th) * r_curr
                py = -math.cos(th) * r_curr * (1.0 + bell * (y_scale - 1.0))
                pz = wz - t * (wz - z_bot) + dz
                ring.append(bm_t.verts.new((px, py, pz)))
            t_rings.append(ring)

        for r_i in range(t_rings_n - 1):
            ra, rb = t_rings[r_i], t_rings[r_i + 1]
            for s_i in range(t_segs):
                s2 = (s_i + 1) % t_segs
                f = bm_t.faces.new((ra[s2], ra[s_i], rb[s_i], rb[s2]))
                f.loops[0][uv_t].uv = ((s_i + 1) / t_segs, 1.0 - r_i / (t_rings_n - 1))
                f.loops[1][uv_t].uv = (s_i / t_segs, 1.0 - r_i / (t_rings_n - 1))
                f.loops[2][uv_t].uv = (s_i / t_segs, 1.0 - (r_i + 1) / (t_rings_n - 1))
                f.loops[3][uv_t].uv = ((s_i + 1) / t_segs, 1.0 - (r_i + 1) / (t_rings_n - 1))

        bmesh.ops.recalc_face_normals(bm_t, faces=bm_t.faces)
        mesh = bpy.data.meshes.new(f"{PREFIX}_{name}_Mesh")
        bm_t.to_mesh(mesh)
        bm_t.free()
        obj = bpy.data.objects.new(f"{PREFIX}_{name}", mesh)
        bpy.context.collection.objects.link(obj)

        sol_t = obj.modifiers.new("Solidify", "SOLIDIFY")
        sol_t.thickness = 0.0022
        sol_t.offset = 0.0
        sol_t.use_rim = True
        bpy.ops.object.modifier_apply(modifier=sol_t.name)

        for p in obj.data.polygons:
            p.use_smooth = True
        obj.data.materials.append(mat)
        hc.link_obj_to_collection(obj, col_outfit)
        hc.transfer_weights_and_bind(obj, body_obj, arm)

    # Upper Tier (flares generously from basque waist down to Z=0.795)
    add_ruffle_tier(
        "Outfit_SkirtTop", skirt_mat,
        z_top_shift=0.002, z_bot=0.795, r_flare_x=0.252, r_flare_y=0.222,
        n_waves=14, wave_r=0.018, wave_z=0.011, phase=0.0,
    )
    # Middle Tier (nested cleanly underneath with clear radial separation, flaring down to Z=0.735)
    add_ruffle_tier(
        "Outfit_SkirtMid", skirt_mat,
        z_top_shift=-0.024, z_bot=0.735, r_flare_x=0.286, r_flare_y=0.252,
        n_waves=16, wave_r=0.020, wave_z=0.012, phase=0.45,
    )
    # Bottom Petticoat Lace Tier (peeking out cleanly beneath Middle Tier down to Z=0.695)
    add_ruffle_tier(
        "Outfit_Petticoat", petti_mat,
        z_top_shift=-0.048, z_bot=0.695, r_flare_x=0.268, r_flare_y=0.238,
        n_waves=24, wave_r=0.014, wave_z=0.009, phase=0.20,
    )


def build_koharu_hair(cols, arm, hair_mat, tie_mat):
    """
    Build Koharu's platinum-silver hair:
    - Full skull cap covering Body's back-of-head skull (y_max=+0.1216)
    - Soft side-swept bangs + inward-curving cheek locks
    - Two low twin-tails tied behind ears/neck with small pearl ties, fanning out to mid-bust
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
            if z < 1.565 and y < -0.050:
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
        # Soft side-swept bangs across forehead (parted slightly left x=+0.02)
        ([(0.026, -0.056, 1.595), (0.008, -0.092, 1.572), (-0.022, -0.102, 1.535), (-0.058, -0.092, 1.495)],
         [1.10, 1.45, 1.35, 0.25], -6),
        ([(0.014, -0.064, 1.592), (-0.010, -0.096, 1.564), (-0.042, -0.098, 1.524), (-0.072, -0.080, 1.482)],
         [1.05, 1.38, 1.25, 0.24], 0),
        ([(-0.002, -0.068, 1.590), (-0.028, -0.096, 1.558), (-0.058, -0.092, 1.515), (-0.082, -0.068, 1.472)],
         [0.95, 1.25, 1.10, 0.22], 5),
        ([(0.024, -0.058, 1.592), (0.048, -0.086, 1.558), (0.072, -0.080, 1.512), (0.084, -0.056, 1.468)],
         [1.05, 1.35, 1.15, 0.24], -8),
        # Rounded inward-curving face-framing cheek locks (both sides)
        ([(-0.032, -0.052, 1.588), (-0.078, -0.072, 1.540), (-0.096, -0.042, 1.470), (-0.086, -0.028, 1.415), (-0.062, -0.032, 1.385)],
         [1.00, 1.35, 1.30, 0.95, 0.22], 18),
        ([(0.032, -0.052, 1.588), (0.078, -0.072, 1.540), (0.096, -0.042, 1.470), (0.086, -0.028, 1.415), (0.062, -0.032, 1.385)],
         [1.00, 1.35, 1.30, 0.95, 0.22], -18),
        # Back-of-head smooth silver strands sweeping down & outward into the two low twin-tail ties
        ([(-0.055, 0.048, 1.588), (-0.075, 0.105, 1.525), (-0.082, 0.085, 1.455), (-0.074, 0.028, 1.405)],
         [1.05, 1.45, 1.35, 0.65], 165),
        ([(-0.015, 0.068, 1.595), (-0.022, 0.125, 1.528), (-0.035, 0.108, 1.458), (-0.068, 0.032, 1.405)],
         [1.10, 1.55, 1.40, 0.65], 180),
        ([(0.015, 0.068, 1.595), (0.022, 0.125, 1.528), (0.035, 0.108, 1.458), (0.068, 0.032, 1.405)],
         [1.10, 1.55, 1.40, 0.65], 180),
        ([(0.055, 0.048, 1.588), (0.075, 0.105, 1.525), (0.082, 0.085, 1.455), (0.074, 0.028, 1.405)],
         [1.05, 1.45, 1.35, 0.65], -165),
    ]

    # Low twin-tails tied at (±0.072, 0.028, 1.405), fanning softly behind shoulders down to Z ~ 1.18
    for side in (-1.0, 1.0):
        ax, ay, az = side * 0.072, 0.028, 1.405
        twin_specs = [
            (0.055, 0.015, 1.325, 0.128, 0.025, 1.185, 1.35),
            (0.075, 0.002, 1.320, 0.155, 0.008, 1.215, 1.20),
            (0.035, 0.032, 1.320, 0.108, 0.048, 1.168, 1.20),
            (0.065, 0.028, 1.315, 0.142, 0.038, 1.200, 1.10),
        ]
        for dx1, dy1, z1, x2_off, y2, z2, sc in twin_specs:
            p0 = (ax, ay, az)
            p1 = (ax + side * dx1, ay + dy1, z1)
            p2 = (side * x2_off, y2 + 0.008, 0.5 * (z1 + z2))
            p3 = (side * (x2_off + 0.012), y2 - 0.008, z2)
            strands.append(([p0, p1, p2, p3], [0.65, sc, sc * 0.90, 0.22], 0))

    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.55, res_u=6)

    # Small dainty pearl hair ties tucked at (±0.074, 0.044, 1.402)
    for idx, side in enumerate((-1.0, 1.0)):
        bpy.ops.mesh.primitive_torus_add(
            major_radius=0.012, minor_radius=0.0045,
            major_segments=20, minor_segments=8,
            location=(side * 0.074, 0.044, 1.402),
            rotation=(math.radians(65), math.radians(side * -25), 0),
        )
        tie = bpy.context.active_object
        tie.name = f"{PREFIX}_Hair_Tie_{idx}"
        for p in tie.data.polygons:
            p.use_smooth = True
        tie.data.materials.append(tie_mat)
        hc.link_obj_to_collection(tie, cols["Hair"])
        tie.parent = arm
        if hb:
            tie.vertex_groups.new(name=hb).add(list(range(len(tie.data.vertices))), 1.0, "REPLACE")
        tie.modifiers.new("Armature", "ARMATURE").object = arm


def build_koharu_all():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX,
        skin_srgb=(0.99, 0.87, 0.84),
        skin_ao_srgb=(0.88, 0.66, 0.64),
        iris_srgb=(0.18, 0.52, 0.92),
        brow_srgb=(0.55, 0.57, 0.62),
        lip_srgb=(0.94, 0.62, 0.68),
        bust_boost=0.022,
        bust_inward=0.036,
        cleave_depth=0.010,
        waist_tuck=0.075,
    )
    sculpt_bust_on_body(body)

    hair_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Hair", (0.88, 0.90, 0.94),
        roughness=0.28, specular=0.72, aniso=0.55, ao_dark=(0.48, 0.50, 0.62)
    )
    tie_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_HairTie", (0.96, 0.95, 0.98),
        roughness=0.22, specular=0.82
    )
    build_koharu_hair(cols, arm, hair_mat, tie_mat)

    bodice_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Bodice", (0.80, 0.64, 0.90),
        roughness=0.35, specular=0.54, sheen=0.45
    )
    skirt_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Skirt", (0.84, 0.70, 0.94),
        roughness=0.38, specular=0.48, sheen=0.55
    )
    petti_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Petticoat", (0.91, 0.84, 0.97),
        roughness=0.45, specular=0.40, sheen=0.65
    )
    build_koharu_tutu_dress(body, arm, cols["Outfit"], bodice_mat, skirt_mat, petti_mat)

    shoe_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Shoes", (0.80, 0.64, 0.90),
        roughness=0.24, specular=0.75
    )
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc, ankle_strap=True)

    # Cull hidden Body torso/waist/upper-hip faces covered by bodice & tutu AFTER Shrinkwrap & weight transfer
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    hidden_v = [v for v in bm_cull.verts if 0.86 <= v.co.z <= 1.18 and abs(v.co.x) < 0.125]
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
    add_l("SPOT", "RimLilac", (-0.8, 1.9, 2.15), (0, 0, 1.25), 220, (0.88, 0.78, 1.0))
    add_l("AREA", "FaceSoft", (0.0, -1.35, 1.58), (0, -0.05, 1.48), 28, (1.0, 0.95, 0.90), size=0.9)

    cam_d = bpy.data.cameras.new("Cam")
    cam_d.lens = 58.0
    cam = bpy.data.objects.new("Cam", cam_d)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    views = [
        ("cabaret_front", (0.0, -2.75, 0.95), (0.0, 0.0, 0.88), 52.0),
        ("cabaret_face_closeup", (0.00, -0.82, 1.52), (0.00, 0.0, 1.48), 64.0),
        ("cabaret_bodice_closeup", (0.00, -1.08, 0.98), (0.00, -0.02, 0.94), 60.0),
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
    build_koharu_all()
