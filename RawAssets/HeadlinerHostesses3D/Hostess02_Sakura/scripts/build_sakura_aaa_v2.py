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

PREFIX = "CH_Hostess02_Sakura"
PDIR = os.path.join(hc.ROOT_3D, "Hostess02_Sakura")
RENDER_DIR = os.path.join(PDIR, "renders")
BLEND_PATH = os.path.join(PDIR, f"{PREFIX}.blend")
GLB_PATH = os.path.join(PDIR, "exports", f"{PREFIX}.glb")


def z_sweetheart_sakura(x, y):
    """Exact sweetheart neckline height on Sakura's chest/bust/back."""
    if y < 0.01:  # front & sides
        # Center cleavage dip at x=0 (Z=1.160), rising over bust peaks at |x|=0.048 (Z=1.208),
        # curving smoothly down underarms at |x|=0.105 (Z=1.152)
        peaks = math.exp(-((abs(x) - 0.050) / 0.032) ** 2)
        dip = math.exp(-(x / 0.022) ** 2)
        side_drop = max(0.0, (abs(x) - 0.065) / 0.055)
        return 1.198 + 0.025 * peaks - 0.028 * dip - 0.024 * side_drop
    else:  # back
        return 1.135


def build_body_wrapped_mermaid_gown(body_obj, arm, col_outfit, navy_mat, silver_mat):
    """
    Build Sakura's gown using a clean all-quad 56x28 mesh Shrinkwrapped onto Body's
    exact bust, cleavage, ribcage, waist, and hips (zero zig-zag cuts or knobby pinches!),
    flaring smoothly below Z=0.80 into a 12-pleat mermaid fishtail hem.
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 56, 28

    # 1. Build clean all-quad cylinder from Z=0.80 (hip) to z_sweetheart_sakura(x,y)
    #    and Shrinkwrap upper portion (Z >= 0.80) directly onto Body!
    upper_rings_n = 16
    rings = []
    for r_i in range(upper_rings_n):
        t = r_i / (upper_rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            gx = math.sin(th) * 0.14
            gy = -math.cos(th) * 0.14
            z_top = z_sweetheart_sakura(gx, gy)
            z = 0.80 + t * (z_top - 0.80)
            ring.append(bm.verts.new((gx, gy, z)))
        rings.append(ring)

    for r_i in range(upper_rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0, v1 = 0.35 + 0.65 * (r_i / (upper_rings_n - 1)), 0.35 + 0.65 * ((r_i + 1) / (upper_rings_n - 1))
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

    # Create a clean torso-only shrinkwrap target (no arms!) so Shrinkwrap never snaps to arms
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
    del_t = [v for v in bm_t.verts if abs(v.co.x) > 0.145 or (v.co.z > 1.10 and abs(v.co.x) > 0.105) or v.co.z < 0.72]
    bmesh.ops.delete(bm_t, geom=del_t, context="VERTS")
    bm_t.to_mesh(torso_tgt.data)
    bm_t.free()

    # Shrinkwrap the clean all-quad bodice/hip mesh onto _TempTorsoTarget (+3.8mm offset)
    sw = gown.modifiers.new("Shrinkwrap", "SHRINKWRAP")
    sw.target = torso_tgt
    sw.wrap_method = "NEAREST_SURFACEPOINT"
    sw.wrap_mode = "ABOVE_SURFACE"
    sw.offset = 0.0038
    bpy.context.view_layer.objects.active = gown
    bpy.ops.object.modifier_apply(modifier=sw.name)
    bpy.data.objects.remove(torso_tgt, do_unlink=True)

    # Smooth the shrinkwrapped upper mesh gently (1 Laplacian pass) so bust & cleavage curves are silky
    sm = gown.modifiers.new("Smooth", "SMOOTH")
    sm.factor = 0.35
    sm.iterations = 2
    bpy.ops.object.modifier_apply(modifier=sm.name)

    # Now extrude the mermaid skirt cleanly from the bottom hip loop (Z ~ 0.80) down to Z=0.048
    bm = bmesh.new()
    bm.from_mesh(gown.data)
    uv_layer = bm.loops.layers.uv.verify()
    bot_verts = [v for v in bm.verts if v.is_boundary and v.co.z < 0.86]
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
    sub = gown.modifiers.new("Subsurf", "SUBSURF")
    sub.levels = 1
    sub.render_levels = 1
    sol = gown.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0022
    sol.offset = 1.0

    gown.data.materials.clear()
    gown.data.materials.append(navy_mat)
    hc.link_obj_to_collection(gown, col_outfit)
    hc.transfer_weights_and_bind(gown, body_obj, arm)

    # --- 3D Silver-Beaded Trim (Sweetheart Rim + Curved Princess Seams + Floor Hem) ---
    # Sample exact points on the evaluated gown surface for 100% flush 3D trim!
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_gown = gown.evaluated_get(depsgraph)
    eval_mesh = eval_gown.to_mesh()

    from mathutils.bvhtree import BVHTree
    bvh = BVHTree.FromBMesh(bmesh.new())  # placeholder
    bm_eval = bmesh.new()
    bm_eval.from_mesh(eval_mesh)
    bvh = BVHTree.FromBMesh(bm_eval)

    def snap_to_gown(pt_guess, push_out=0.0032):
        loc, norm, idx, dist = bvh.find_nearest(pt_guess)
        if loc is not None:
            return loc + norm * push_out
        return pt_guess

    cd_trim = bpy.data.curves.new(f"{PREFIX}_SilverTrim_Curve", type="CURVE")
    cd_trim.dimensions = "3D"
    cd_trim.bevel_depth = 0.0055
    cd_trim.bevel_resolution = 1
    cd_trim.use_fill_caps = True

    # 1. Sweetheart neckline 3D trim (front + back)
    sw_pts = []
    for i in range(41):
        th = (2.0 * math.pi * i) / 40.0
        gx = math.sin(th) * 0.11
        gy = -math.cos(th) * 0.11
        gz = z_sweetheart_sakura(gx, gy)
        sw_pts.append(snap_to_gown(Vector((gx, gy, gz)), 0.0035))
    sp_sw = cd_trim.splines.new("POLY")
    sp_sw.points.add(len(sw_pts) - 1)
    sp_sw.use_cyclic_u = True
    for i, p in enumerate(sw_pts):
        sp_sw.points[i].co = (*p, 1.0)

    # 2. Floor hem 3D trim
    hem_pts = []
    for i in range(48):
        th = (2.0 * math.pi * i) / 48.0
        hem_pts.append(snap_to_gown(Vector((math.sin(th) * 0.35, -math.cos(th) * 0.30, 0.052)), 0.0035))
    sp_hem = cd_trim.splines.new("POLY")
    sp_hem.points.add(len(hem_pts) - 1)
    sp_hem.use_cyclic_u = True
    for i, p in enumerate(hem_pts):
        sp_hem.points[i].co = (*p, 1.0)

    # 3. Left & Right Curved Princess-Seam 3D Piping (stops cleanly at sweetheart rim)
    for side in (-1.0, 1.0):
        seam_pts = []
        for i in range(28):
            t = i / 27.0
            z = 0.055 + t * 1.120
            # Curve in at waist (Z~1.00), out at hip (Z~0.82), in at knee (Z~0.48), wide at floor
            if z >= 0.78:
                u_x = side * (0.048 + 0.018 * math.exp(-((z - 0.82) / 0.10) ** 2))
            elif z >= 0.48:
                u_x = side * (0.045 + 0.020 * ((z - 0.48) / 0.30))
            else:
                k_fl = ((0.48 - z) / 0.425) ** 1.32
                u_x = side * (0.045 + 0.115 * k_fl)
            seam_pts.append(snap_to_gown(Vector((u_x, -0.25, z)), 0.0035))
        sp_s = cd_trim.splines.new("NURBS")
        sp_s.points.add(len(seam_pts) - 1)
        for i, p in enumerate(seam_pts):
            sp_s.points[i].co = (*p, 1.0)
        sp_s.use_endpoint_u = True
        sp_s.order_u = 4

    bm_eval.free()
    eval_gown.to_mesh_clear()

    trim_obj = bpy.data.objects.new(f"{PREFIX}_Outfit_SilverTrim", cd_trim)
    bpy.context.collection.objects.link(trim_obj)
    bpy.ops.object.select_all(action="DESELECT")
    trim_obj.select_set(True)
    bpy.context.view_layer.objects.active = trim_obj
    bpy.ops.object.convert(target="MESH")
    for p in trim_obj.data.polygons:
        p.use_smooth = True
    trim_obj.data.materials.append(silver_mat)
    hc.link_obj_to_collection(trim_obj, col_outfit)
    hc.transfer_weights_and_bind(trim_obj, body_obj, arm)

    return gown, trim_obj


def main():
    arm, body, face, fc, cols = hc.prepare_vroid_base(
        PREFIX, skin_srgb=(0.95, 0.84, 0.78), skin_ao_srgb=(0.74, 0.54, 0.50),
        iris_srgb=(0.48, 0.38, 0.62), brow_srgb=(0.12, 0.12, 0.16), lip_srgb=(0.86, 0.56, 0.56),
        bust_boost=0.025, bust_inward=0.042, cleave_depth=0.014, z_scale=1.01, waist_tuck=0.03
    )

    hair_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Hair", (0.08, 0.09, 0.13), roughness=0.45, specular=0.50, aniso=0.45)
    strands = [
        ([(-0.026, -0.086, 1.605), (-0.008, -0.112, 1.572), (0.016, -0.116, 1.545), (0.044, -0.106, 1.522), (0.064, -0.090, 1.505)], [0.85, 0.96, 0.85, 0.52, 0.04], 14.0),
        ([(-0.015, -0.084, 1.610), (0.014, -0.108, 1.576), (0.040, -0.110, 1.548), (0.064, -0.096, 1.520)], [0.78, 0.88, 0.72, 0.04], 20.0),
        ([(-0.032, -0.086, 1.602), (-0.054, -0.102, 1.568), (-0.068, -0.092, 1.535), (-0.074, -0.076, 1.502)], [0.75, 0.82, 0.58, 0.04], -18.0),
    ]
    hc.build_hair_from_strands(cols["Hair"], arm, PREFIX, hair_mat, strands, cap_z_min=1.42)

    bpy.ops.mesh.primitive_torus_add(major_radius=0.064, minor_radius=0.014, major_segments=28, minor_segments=10, location=(0.0, 0.014, 1.588), rotation=(math.radians(32), 0, 0))
    halo = bpy.context.active_object
    halo.name = f"{PREFIX}_Hair_BraidHalo"
    for p in halo.data.polygons:
        p.use_smooth = True
    halo.data.materials.append(hair_mat)
    hc.link_obj_to_collection(halo, cols["Hair"])

    bpy.ops.mesh.primitive_uv_sphere_add(segments=18, ring_count=12, radius=0.050, location=(0.0, 0.055, 1.545))
    bun = bpy.context.active_object
    bun.name = f"{PREFIX}_Hair_Bun"
    bun.scale = (1.05, 0.82, 0.95)
    bpy.ops.object.transform_apply(scale=True)
    for p in bun.data.polygons:
        p.use_smooth = True
    bun.data.materials.append(hair_mat)
    hc.link_obj_to_collection(bun, cols["Hair"])

    hb = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    for ho in (halo, bun):
        ho.parent = arm
        if hb:
            ho.vertex_groups.new(name=hb).add(list(range(len(ho.data.vertices))), 1.0, "REPLACE")
        ho.modifiers.new("Armature", "ARMATURE").object = arm

    navy_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Gown", (0.10, 0.14, 0.30), roughness=0.28, specular=0.65, sheen=0.50)
    silver_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_SilverTrim", (0.82, 0.86, 0.92), roughness=0.20, metallic=0.90, specular=0.85)
    build_body_wrapped_mermaid_gown(body, arm, cols["Outfit"], navy_mat, silver_mat)

    shoe_mat = hc.make_pbr_mat(f"MAT_{PREFIX}_Shoes", (0.10, 0.13, 0.27), roughness=0.26, specular=0.68)
    hc.build_fitted_heels(body, arm, cols["Shoes"], PREFIX, shoe_mat, fc)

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
