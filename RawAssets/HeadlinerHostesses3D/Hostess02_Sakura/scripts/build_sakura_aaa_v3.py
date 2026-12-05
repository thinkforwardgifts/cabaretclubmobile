import math
import os
import sys
import bpy
import bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SCRIPTS_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\scripts"
if SCRIPTS_DIR not in sys.path:
    sys.path.insert(0, SCRIPTS_DIR)

import hostess_aaa_common as hc

PREFIX = "CH_Hostess02_Sakura"
PDIR = os.path.join(hc.ROOT_3D, "Hostess02_Sakura")
TEX_DIR = os.path.join(PDIR, "textures", "Outfit_Shoes")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}_v5.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}_v5.glb")


def sculpt_pushup_cleavage_on_body(body_obj):
    """
    Sculpt plump, rounded push-up breasts pressed inward toward x=0 on Body's
    clean all-quad topology, then apply Subsurf(levels=1) for silky-smooth quads
    with zero T-junctions or mottled shading.
    """
    bm = bmesh.new()
    bm.from_mesh(body_obj.data)
    bm.verts.ensure_lookup_table()
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 1.08 <= z <= 1.245 and abs(x) < 0.125 and y < 0.015:
            wy = hc.smoothstep(0.015, -0.035, y)
            wz = math.exp(-((z - 1.162) / 0.044) ** 2)
            wx = math.exp(-((abs(x) - 0.035) / 0.030) ** 2)
            inward_pull = -math.copysign(0.008, x) * wz * math.exp(-((abs(x) - 0.065) / 0.025) ** 2) * wy
            v.co.x += inward_pull
            v.co.y -= 0.030 * wz * wx * wy
            v.co.z += 0.006 * wz * wx * wy

            cleave = math.exp(-(x / 0.0075) ** 2) * math.exp(-((z - 1.178) / 0.034) ** 2)
            v.co.y += 0.018 * cleave * wy

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(body_obj.data)
    bm.free()
    for p in body_obj.data.polygons:
        p.use_smooth = True


def z_sweetheart_sakura(x, y):
    """Exact sweetheart corset neckline going UP and OVER Sakura's breasts (only top cleavage peeks out)."""
    if y < 0.01:
        # Center V-dip at x=0 (Z=1.198); rises UP over bust peaks at |x|=0.048 (Z=1.242);
        # tucks cleanly under arms (Z=1.202)
        peaks = math.exp(-((abs(x) - 0.048) / 0.036) ** 2)
        dip = math.exp(-(x / 0.020) ** 2)
        side_drop = max(0.0, (abs(x) - 0.068) / 0.050)
        return 1.222 + 0.022 * peaks - 0.024 * dip - 0.022 * side_drop
    return 1.185


def build_body_wrapped_mermaid_gown(body_obj, arm, col_outfit, navy_mat, silver_mat):
    """
    Build Sakura's mermaid gown using a clean 64x18 all-quad mesh Shrinkwrapped onto
    the sculpted push-up Body torso/bust/hips, then extruded cleanly to Z=0.048,
    plus FLAT, flush 1.4cm wide silver-beaded trim strips (no round grey pipes!).
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, upper_rings_n = 64, 18

    rings = []
    for r_i in range(upper_rings_n):
        t = r_i / (upper_rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            z_top = z_sweetheart_sakura(gx, gy)
            z = 0.82 + t * (z_top - 0.82)
            ring.append(bm.verts.new((gx, gy, z)))
        rings.append(ring)

    for r_i in range(upper_rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0 = 0.35 + 0.65 * (r_i / (upper_rings_n - 1))
        v1 = 0.35 + 0.65 * ((r_i + 1) / (upper_rings_n - 1))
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

    # Torso-only Shrinkwrap target
    bpy.ops.object.select_all(action="DESELECT")
    body_obj.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    bpy.ops.object.duplicate()
    torso_tgt = bpy.context.active_object
    torso_tgt.name = "_TempTorsoTarget"
    for m in list(torso_tgt.modifiers):
        torso_tgt.modifiers.remove(m)
    bm_t = bmesh.new()
    bm_t.from_mesh(torso_tgt.data)
    del_t = [v for v in bm_t.verts if abs(v.co.x) > 0.145 or (v.co.z > 1.08 and abs(v.co.x) > 0.108) or v.co.z < 0.72]
    bmesh.ops.delete(bm_t, geom=del_t, context="VERTS")
    bm_t.to_mesh(torso_tgt.data)
    bm_t.free()

    sw = gown.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0045
    bpy.context.view_layer.objects.active = gown
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    # Extrude mermaid skirt from hip loop (Z ~ 0.82) down to Z=0.048
    bm = bmesh.new()
    bm.from_mesh(gown.data)
    uv_layer = bm.loops.layers.uv.verify()
    bot_verts = [v for v in bm.verts if v.is_boundary and v.co.z < 0.88]
    bot_verts.sort(key=lambda v: math.atan2(v.co.x, -v.co.y))
    n_hip = len(bot_verts)
    skirt_rings = [bot_verts]
    n_skirt_steps = 14
    for s_i in range(1, n_skirt_steps + 1):
        t = s_i / n_skirt_steps
        ring = []
        for v_hip in bot_verts:
            hx, hy, hz = v_hip.co.x, v_hip.co.y, v_hip.co.z
            th = math.atan2(hx, -hy)
            z = hz - t * (hz - 0.048)
            if t <= 0.42:
                k_knee = t / 0.42
                scale_xy = 1.0 - 0.24 * math.sin(k_knee * math.pi * 0.5)
                x = hx * scale_xy
                y = hy * scale_xy * (1.0 - 0.15 * k_knee)
            else:
                k_fl = ((t - 0.42) / 0.58) ** 1.32
                base_x, base_y = hx * 0.76, hy * 0.65
                pleat = 0.016 * k_fl * math.cos(12.0 * th)
                x = base_x * (1.0 + 2.35 * k_fl) + math.sin(th) * pleat
                y = base_y * (1.0 + 2.10 * k_fl) - math.cos(th) * pleat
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

    for p in gown.data.polygons:
        p.use_smooth = True
    sol = gown.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0018
    sol.offset = 1.0

    gown.data.materials.clear()
    gown.data.materials.append(navy_mat)
    hc.link_obj_to_collection(gown, col_outfit)
    hc.transfer_weights_and_bind(gown, body_obj, arm)

    # --- FLAT, Flush 3D Beaded Silver Trim Ribbons (NO round grey tubes!) ---
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_gown = gown.evaluated_get(depsgraph)
    eval_mesh = eval_gown.to_mesh()
    bm_eval = bmesh.new()
    bm_eval.from_mesh(eval_mesh)
    bvh = BVHTree.FromBMesh(bm_eval)

    def snap_pt(pt_guess, push=0.0040):
        loc, norm, idx, dist = bvh.find_nearest(pt_guess)
        if loc is not None:
            return loc + norm * push, norm
        return pt_guess, Vector((0, -1, 0))

    bm_trim = bmesh.new()

    def add_flat_ribbon(pts_with_norms, half_w=0.007, cyclic=False):
        n = len(pts_with_norms)
        rows_l, rows_r = [], []
        for i, (p, nrm) in enumerate(pts_with_norms):
            if i == 0:
                tang = (pts_with_norms[1][0] - p).normalized()
            elif i == n - 1:
                tang = (p - pts_with_norms[i - 1][0]).normalized()
            else:
                tang = (pts_with_norms[i + 1][0] - pts_with_norms[i - 1][0]).normalized()
            side = tang.cross(nrm).normalized()
            rows_l.append(bm_trim.verts.new(p - side * half_w))
            rows_r.append(bm_trim.verts.new(p + side * half_w))
        end_i = n if cyclic else n - 1
        for i in range(end_i):
            i2 = (i + 1) % n
            bm_trim.faces.new((rows_l[i], rows_r[i], rows_r[i2], rows_l[i2]))

    # 1. Sweetheart neckline flat beaded trim (exact top ring of Gown faces, offset +2.5mm)
    bm_g_copy = bmesh.new()
    bm_g_copy.from_mesh(gown.data)
    bm_g_copy.verts.ensure_lookup_table()
    bm_g_copy.faces.ensure_lookup_table()
    top_ring_faces = [f for f in bm_g_copy.faces if any(v.is_boundary and v.co.z > 1.05 for v in f.verts)]
    v_map = {}
    for f in top_ring_faces:
        new_vs = []
        for v in f.verts:
            if v not in v_map:
                v_map[v] = bm_trim.verts.new(v.co + v.normal * 0.0028)
            new_vs.append(v_map[v])
        bm_trim.faces.new(new_vs)
    bm_g_copy.free()

    # 2. Floor hem flat beaded trim (1.6cm wide)
    hem_samples = []
    for i in range(64):
        th = (2.0 * math.pi * i) / 64.0
        hem_samples.append(snap_pt(Vector((math.sin(th) * 0.35, -math.cos(th) * 0.30, 0.056)), 0.0042))
    add_flat_ribbon(hem_samples, half_w=0.0085, cyclic=True)

    # 3. Left & Right Smooth Curved Princess-Seam flat beaded trim (connects seamlessly into sweetheart rim)
    for side in (-1.0, 1.0):
        seam_samples = []
        for i in range(42):
            t = i / 41.0
            z = 0.056 + t * 1.184
            waist_in = -0.014 * math.exp(-((z - 1.01) / 0.12) ** 2)
            hip_out = 0.020 * math.exp(-((z - 0.80) / 0.14) ** 2)
            fl = ((0.48 - z) / 0.424) ** 1.32 if z < 0.48 else 0.0
            u_x = side * (0.052 + waist_in + hip_out + 0.115 * fl)
            seam_samples.append(snap_pt(Vector((u_x, -0.25, z)), 0.0042))
        add_flat_ribbon(seam_samples, half_w=0.006, cyclic=False)

    bm_eval.free()
    eval_gown.to_mesh_clear()

    bmesh.ops.recalc_face_normals(bm_trim, faces=bm_trim.faces)
    tm = bpy.data.meshes.new(f"{PREFIX}_Outfit_SilverTrim_Mesh")
    bm_trim.to_mesh(tm)
    bm_trim.free()
    trim_obj = bpy.data.objects.new(f"{PREFIX}_Outfit_SilverTrim", tm)
    for p in trim_obj.data.polygons:
        p.use_smooth = True
    sub_t = trim_obj.modifiers.new("Subsurf", "SUBSURF")
    sub_t.levels = 1
    sub_t.render_levels = 1
    sol_t = trim_obj.modifiers.new("Solidify", "SOLIDIFY")
    sol_t.thickness = 0.0016
    sol_t.offset = 1.0
    trim_obj.data.materials.append(silver_mat)
    hc.link_obj_to_collection(trim_obj, col_outfit)
    hc.transfer_weights_and_bind(trim_obj, body_obj, arm)
    return gown, trim_obj


def main():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX, skin_srgb=(0.95, 0.84, 0.78), skin_ao_srgb=(0.74, 0.54, 0.50),
        iris_srgb=(0.48, 0.38, 0.62), brow_srgb=(0.12, 0.12, 0.16), lip_srgb=(0.86, 0.56, 0.56),
        bust_boost=0.0, bust_inward=0.04, cleave_depth=0.0, z_scale=1.01, waist_tuck=0.03
    )

    # High-res push-up cleavage sculpt + Subsurf on Body
    sculpt_pushup_cleavage_on_body(body)

    hair_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Hair", (0.07, 0.08, 0.12), roughness=0.38, specular=0.60, sheen=0.15, aniso=0.55)
    # Sleek, flat combed side-swept bangs + full temple coverage down to tops of ears (Z=1.47)
    strands = [
        # Main sweeping bangs (wide & flat, sweeping from left -X across forehead to right +X)
        ([(-0.032, -0.084, 1.608), (-0.010, -0.112, 1.576), (0.018, -0.116, 1.550), (0.048, -0.106, 1.528), (0.072, -0.086, 1.510)], [1.15, 1.25, 1.10, 0.72, 0.05], 16.0),
        ([(-0.018, -0.082, 1.612), (0.014, -0.108, 1.580), (0.044, -0.108, 1.552), (0.070, -0.090, 1.526)], [1.05, 1.15, 0.90, 0.05], 22.0),
        ([(-0.036, -0.084, 1.604), (-0.056, -0.100, 1.570), (-0.070, -0.086, 1.535), (-0.076, -0.064, 1.495)], [1.05, 1.10, 0.82, 0.05], -22.0),
        # Left & right temple sweeps covering down to tops of ears (zero scalp gap!)
        ([(-0.042, -0.065, 1.592), (-0.068, -0.072, 1.550), (-0.076, -0.056, 1.505), (-0.074, -0.040, 1.462)], [1.25, 1.35, 1.15, 0.12], -28.0),
        ([(0.036, -0.062, 1.592), (0.066, -0.070, 1.550), (0.076, -0.054, 1.505), (0.074, -0.038, 1.462)], [1.25, 1.35, 1.15, 0.12], 28.0),
        ([(0.050, -0.045, 1.575), (0.072, -0.052, 1.530), (0.074, -0.036, 1.485), (0.070, -0.025, 1.455)], [1.05, 1.15, 0.95, 0.15], 20.0),
        ([(0.024, -0.076, 1.598), (0.054, -0.086, 1.560), (0.068, -0.078, 1.522), (0.070, -0.066, 1.490)], [1.15, 1.25, 1.05, 0.10], 24.0),
    ]
    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.41)

    # Woven braid material for halo & bun
    braid_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_HairBraid", (0.07, 0.08, 0.12), roughness=0.40, specular=0.58, sheen=0.15, aniso=0.50)
    b_nt = braid_mat.node_tree
    b_bsdf = b_nt.nodes.get("Principled BSDF")
    b_wave = b_nt.nodes.new("ShaderNodeTexWave")
    b_wave.wave_type = "BANDS"
    b_wave.inputs["Scale"].default_value = 38.0
    b_wave.inputs["Distortion"].default_value = 4.5
    b_bump = b_nt.nodes.new("ShaderNodeBump")
    b_bump.inputs["Strength"].default_value = 0.35
    b_nt.links.new(b_wave.outputs["Fac"], b_bump.inputs["Height"])
    b_nt.links.new(b_bump.outputs["Normal"], b_bsdf.inputs["Normal"])

    bpy.ops.mesh.primitive_torus_add(major_radius=0.064, minor_radius=0.014, major_segments=28, minor_segments=10, location=(0.0, 0.014, 1.588), rotation=(math.radians(32), 0, 0))
    halo = bpy.context.active_object
    halo.name = f"{PREFIX}_Hair_BraidHalo"
    for p in halo.data.polygons:
        p.use_smooth = True
    halo.data.materials.append(braid_mat)
    hc.link_obj_to_collection(halo, cols["Hair"])

    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=0.050, location=(0.0, 0.055, 1.545))
    bun = bpy.context.active_object
    bun.name = f"{PREFIX}_Hair_Bun"
    bun.scale = (1.05, 0.82, 0.95)
    bpy.ops.object.transform_apply(scale=True)
    for p in bun.data.polygons:
        p.use_smooth = True
    bun.data.materials.append(braid_mat)
    hc.link_obj_to_collection(bun, cols["Hair"])

    hb = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    for ho in (halo, bun):
        ho.parent = arm
        if hb:
            ho.vertex_groups.new(name=hb).add(list(range(len(ho.data.vertices))), 1.0, "REPLACE")
        ho.modifiers.new("Armature", "ARMATURE").object = arm

    navy_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Gown", (0.10, 0.14, 0.30), roughness=0.35, specular=0.52, sheen=0.65)
    silver_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_SilverTrim", (0.90, 0.93, 0.98), roughness=0.24, metallic=0.72, specular=0.92)
    s_nt = silver_mat.node_tree
    s_bsdf = s_nt.nodes.get("Principled BSDF")
    if s_bsdf and "Emission Color" in s_bsdf.inputs:
        s_bsdf.inputs["Emission Color"].default_value = (*hc.srgb_to_lin((0.86, 0.89, 0.96)), 1.0)
        s_bsdf.inputs["Emission Strength"].default_value = 0.12
    # Micro-beaded sequin glitter bump on SilverTrim
    vor = s_nt.nodes.new("ShaderNodeTexVoronoi")
    vor.inputs["Scale"].default_value = 420.0
    sbump = s_nt.nodes.new("ShaderNodeBump")
    sbump.inputs["Strength"].default_value = 0.45
    s_nt.links.new(vor.outputs["Distance"], sbump.inputs["Height"])
    s_nt.links.new(sbump.outputs["Normal"], s_bsdf.inputs["Normal"])

    # Dial in Sakura's poised "Cool Beauty" gaze (subtle brow angle & relaxed upper lid via Face shape keys if present)
    if face.data.shape_keys:
        for kb in face.data.shape_keys.key_blocks:
            if kb.name == "target_1":  # subtle calm/relaxed lid in VRoid
                kb.value = 0.18
    build_body_wrapped_mermaid_gown(body, arm, cols["Outfit"], navy_mat, silver_mat)

    shoe_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Shoes", (0.10, 0.13, 0.27), roughness=0.26, specular=0.68)
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc)

    # Cull hidden Body faces inside the floor-length gown AFTER Shrinkwrap & weight transfer
    bm_cull = bmesh.new()
    bm_cull.from_mesh(body.data)
    hidden_v = [v for v in bm_cull.verts if 0.12 <= v.co.z <= 1.11 and abs(v.co.x) < 0.125]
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
            ld.spot_blend = 0.55
            ld.shadow_soft_size = 0.30
        lo = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector(tgt) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_l("SPOT", "Cabaret_KeySpot", (-1.35, -2.30, 2.30), (0.0, 0.0, 1.05), 185.0, (1.0, 0.90, 0.78))
    add_l("AREA", "Cabaret_Fill", (1.50, -2.10, 1.35), (0.0, 0.0, 1.15), 32.0, (1.0, 0.92, 0.88), 1.8)
    add_l("AREA", "Cabaret_NeonMagenta", (-1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 75.0, (1.0, 0.30, 0.60), 1.2)
    add_l("AREA", "Cabaret_NeonSapphire", (1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 60.0, (0.40, 0.55, 1.0), 1.2)

    cam_d = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    for tag, loc, tgt, lens in [
        ("cabaret_front",          (0.0, -2.50, 0.88), (0.0, 0.0, 0.84), 50),
        ("cabaret_face_closeup",   (0.0, -0.58, 1.49), (0.0, -0.05, 1.48), 65),
        ("cabaret_bodice_closeup", (0.0, -0.82, 1.15), (0.0, -0.03, 1.13), 65),
        ("cabaret_34",             (-1.55, -2.05, 1.05), (0.0, 0.0, 0.85), 50),
        ("cabaret_back",           (0.0,  2.50, 0.88), (0.0, 0.0, 0.84), 50),
    ]:
        cam_d.lens = lens
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, f"{tag}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
