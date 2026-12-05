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

PREFIX = "CH_Hostess06_Chika"
PDIR = os.path.join(hc.ROOT_3D, "Hostess06_Chika")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def sculpt_bust_on_body(body_obj):
    """Smooth bust shaping for Chika's sleek strapless column gown."""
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


def z_strapless_chika(x, y):
    """Clean straight-across strapless tube neckline for Chika."""
    wf = hc.smoothstep(0.035, -0.035, y)
    ax = abs(x)
    arm_tuck = max(0.0, (ax - 0.068) / 0.045) * 0.040
    front_z = 1.242 - arm_tuck
    back_z = 1.188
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


def build_chika_column_gown(body_obj, arm, col_outfit, gown_mat):
    """
    Build Chika's deep eggplant-plum strapless column-to-mermaid gown:
    - Shrinkwrap bodice/hips (Z=0.845 to z_strapless_chika) onto Body
    - Smooth interior & add subtle vertical princess-seam tailoring
    - Extrude sleek column-mermaid skirt down to Z=0.075 (showing plum pump toes cleanly!)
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
            z_top = z_strapless_chika(gx, gy)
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
    sw.offset = 0.0095
    bpy.context.view_layer.objects.active = gown
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    # Smooth bodice interior slightly for silky-smooth tailoring
    bm = bmesh.new()
    bm.from_mesh(gown.data)
    uv_layer = bm.loops.layers.uv.verify()
    interior_v = [v for v in bm.verts if not v.is_boundary]
    bmesh.ops.smooth_vert(bm, verts=interior_v, factor=0.25, use_axis_x=True, use_axis_y=True, use_axis_z=True)

    # Extrude sleek column-to-mermaid skirt from Z=0.845 down to Z=0.075 (ankle/shoe-top hem)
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
            z = hz - t * (hz - 0.075)
            if t <= 0.48:
                k_knee = t / 0.48
                scale_xy = 1.0 - 0.14 * math.sin(k_knee * math.pi * 0.5)
                x = hx * scale_xy
                y = hy * scale_xy
            else:
                k_fl = ((t - 0.48) / 0.52) ** 1.30
                x = hx * 0.86 * (1.0 + 0.65 * k_fl)
                y = hy * 0.86 * (1.0 + 0.58 * k_fl)
            front_w = max(0.0, math.cos(th))
            back_w = max(0.0, -math.cos(th))
            y += -0.028 * (t ** 1.1) * front_w + 0.055 * (t ** 0.95) * back_w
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


def build_chika_hair(cols, arm, hair_mat):
    """
    Build Chika's platinum-silver sleek chin-length bob with blunt straight bangs:
    - Full skull cap covering Body's back-of-head skull (y_max=+0.1216)
    - Blunt straight-across bangs right at browline (Z ~ 1.505)
    - Sleek chin-length bob framing face (asymmetrical pointed right tip Z ~ 1.315, left Z ~ 1.335)
    - Sleek vertical back bob strands down to nape (Z ~ 1.36)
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
        # Blunt straight-across forehead bangs (5 overlapping strands ending cleanly at Z=1.505)
        ([(-0.042, -0.056, 1.594), (-0.046, -0.095, 1.562), (-0.048, -0.104, 1.530), (-0.048, -0.102, 1.504)],
         [0.95, 1.15, 1.10, 0.72], 0),
        ([(-0.020, -0.062, 1.596), (-0.022, -0.102, 1.564), (-0.022, -0.110, 1.532), (-0.022, -0.108, 1.504)],
         [0.95, 1.18, 1.12, 0.75], 0),
        ([(0.000, -0.065, 1.598), (0.000, -0.105, 1.565), (0.000, -0.112, 1.532), (0.000, -0.110, 1.504)],
         [0.95, 1.20, 1.15, 0.75], 0),
        ([(0.020, -0.062, 1.596), (0.022, -0.102, 1.564), (0.022, -0.110, 1.532), (0.022, -0.108, 1.504)],
         [0.95, 1.18, 1.12, 0.75], 0),
        ([(0.042, -0.056, 1.594), (0.046, -0.095, 1.562), (0.048, -0.104, 1.530), (0.048, -0.102, 1.504)],
         [0.95, 1.15, 1.10, 0.72], 0),
        # Temple bridge strands closing forehead gaps smoothly into the side bob curtains
        ([(-0.045, -0.052, 1.592), (-0.068, -0.082, 1.552), (-0.078, -0.082, 1.512), (-0.076, -0.074, 1.472)],
         [0.95, 1.15, 1.05, 0.45], 12),
        ([(0.045, -0.052, 1.592), (0.068, -0.082, 1.552), (0.078, -0.082, 1.512), (0.076, -0.074, 1.472)],
         [0.95, 1.15, 1.05, 0.45], -12),
        # Sleek chin-length asymmetrical bob sides (Right side -X slightly longer pointed tip Z=1.312)
        ([(-0.038, -0.045, 1.595), (-0.086, -0.062, 1.545), (-0.102, -0.032, 1.455), (-0.088, -0.025, 1.375), (-0.068, -0.032, 1.312)],
         [1.05, 1.40, 1.45, 1.25, 0.25], 22),
        ([(-0.045, -0.015, 1.592), (-0.092, -0.018, 1.540), (-0.106, 0.005, 1.450), (-0.092, 0.005, 1.375), (-0.072, -0.008, 1.325)],
         [1.05, 1.40, 1.45, 1.25, 0.30], 38),
        # Left side (+X, sleek chin-length Z=1.335)
        ([(0.038, -0.045, 1.595), (0.086, -0.062, 1.545), (0.102, -0.032, 1.455), (0.088, -0.025, 1.385), (0.068, -0.032, 1.335)],
         [1.05, 1.40, 1.45, 1.25, 0.28], -22),
        ([(0.045, -0.015, 1.592), (0.092, -0.018, 1.540), (0.106, 0.005, 1.450), (0.092, 0.005, 1.385), (0.072, -0.008, 1.345)],
         [1.05, 1.40, 1.45, 1.25, 0.30], -38),
        # Sleek vertical back bob strands covering Body's back skull (y_max=+0.1216) down to Z=1.355
        ([(-0.062, 0.035, 1.590), (-0.084, 0.088, 1.525), (-0.088, 0.095, 1.435), (-0.078, 0.068, 1.358)],
         [1.10, 1.55, 1.50, 0.45], 155),
        ([(-0.025, 0.060, 1.595), (-0.032, 0.120, 1.525), (-0.034, 0.122, 1.435), (-0.032, 0.088, 1.355)],
         [1.15, 1.65, 1.55, 0.35], 180),
        ([(0.000, 0.062, 1.596), (0.000, 0.124, 1.525), (0.000, 0.124, 1.435), (0.000, 0.090, 1.355)],
         [1.15, 1.65, 1.55, 0.35], 180),
        ([(0.025, 0.060, 1.595), (0.032, 0.122, 1.525), (0.034, 0.122, 1.435), (0.032, 0.088, 1.355)],
         [1.15, 1.65, 1.55, 0.35], 180),
        ([(0.060, 0.035, 1.590), (0.082, 0.088, 1.525), (0.086, 0.095, 1.435), (0.075, 0.068, 1.358)],
         [1.10, 1.55, 1.50, 0.45], -155),
    ]

    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.55, res_u=6)


def build_chika_all():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX,
        skin_srgb=(0.78, 0.54, 0.39),
        skin_ao_srgb=(0.55, 0.34, 0.22),
        iris_srgb=(0.72, 0.76, 0.82),
        brow_srgb=(0.60, 0.62, 0.66),
        lip_srgb=(0.68, 0.48, 0.46),
        bust_boost=0.022,
        bust_inward=0.038,
        cleave_depth=0.010,
        waist_tuck=0.075,
    )
    sculpt_bust_on_body(body)

    if face.data.shape_keys:
        for kb in face.data.shape_keys.key_blocks:
            if kb.name == "target_1":
                kb.value = 0.22

    hair_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Hair", (0.90, 0.92, 0.96),
        roughness=0.25, specular=0.76, aniso=0.58, ao_dark=(0.46, 0.49, 0.58)
    )
    build_chika_hair(cols, arm, hair_mat)

    gown_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Gown", (0.16, 0.08, 0.24),
        roughness=0.38, specular=0.48, sheen=0.40
    )
    build_chika_column_gown(body, arm, cols["Outfit"], gown_mat)

    shoe_mat = hc.make_pbr_mat(
        f"MAT_{PREFIX}_Shoes", (0.15, 0.07, 0.22),
        roughness=0.24, specular=0.72
    )
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc, ankle_strap=False)

    # Cull hidden Body torso & legs inside the floor-length gown AFTER Shrinkwrap & weight transfer
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    hidden_v = [v for v in bm_cull.verts if 0.12 <= v.co.z <= 1.15 and abs(v.co.x) < 0.14]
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
    add_l("SPOT", "RimSilver", (-0.8, 1.9, 2.15), (0, 0, 1.25), 220, (0.85, 0.88, 1.0))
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
        ("cabaret_bodice_closeup", (0.00, -1.00, 1.10), (0.00, -0.02, 1.06), 62.0),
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
    build_chika_all()
