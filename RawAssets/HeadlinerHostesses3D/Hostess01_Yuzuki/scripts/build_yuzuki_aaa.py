import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

VRM_PATH = r"C:\Users\erics\CabaretClubMobile\RawAssets\VRoid\Backup_AvatarSample_A.vrm"
BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"
TEX_DIR = os.path.join(BASE_DIR, "textures")
RENDER_DIR = os.path.join(BASE_DIR, "renders")
EXPORT_PATH = os.path.join(BASE_DIR, "exports", "CH_Hostess01_Yuzuki.glb")
BLEND_PATH = os.path.join(BASE_DIR, "CH_Hostess01_Yuzuki.blend")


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


def smoothstep(e0, e1, x):
    if e1 == e0:
        return 0.0
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3.0 - 2.0 * t)


def srgb_to_lin(c):
    """Convert 0-1 sRGB tuple to Blender linear RGB."""
    out = []
    for v in c:
        if v <= 0.04045:
            out.append(v / 12.92)
        else:
            out.append(((v + 0.055) / 1.055) ** 2.4)
    return tuple(out)


def make_pbr_mat(name, srgb_col, roughness=0.45, metallic=0.0, specular=0.45, sheen=0.0, sss=0.0, alpha=1.0, aniso=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    lin = srgb_to_lin(srgb_col)
    bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    if "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
    if "Subsurface Weight" in bsdf.inputs and sss > 0.0:
        bsdf.inputs["Subsurface Weight"].default_value = sss
        bsdf.inputs["Subsurface Scale"].default_value = 0.015
    if "Anisotropic" in bsdf.inputs and aniso > 0.0:
        bsdf.inputs["Anisotropic"].default_value = aniso
    if "Alpha" in bsdf.inputs and alpha < 0.999:
        bsdf.inputs["Alpha"].default_value = alpha
    return m


def convert_vrm_mat_to_pbr(mat, srgb_tint=(1.0, 1.0, 1.0), roughness=0.48, specular=0.35, sss=0.0, emit_strength=0.0, use_alpha=False):
    """Convert VRM material to true Principled BSDF PBR while preserving its texture & optional alpha."""
    if not mat or not mat.use_nodes:
        return
    nt = mat.node_tree
    tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
    out = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if not out:
        out = nt.nodes.new("ShaderNodeOutputMaterial")
    for n in list(nt.nodes):
        if n not in (tex, out):
            nt.nodes.remove(n)

    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    if "Subsurface Weight" in bsdf.inputs and sss > 0.0:
        bsdf.inputs["Subsurface Weight"].default_value = sss
        bsdf.inputs["Subsurface Scale"].default_value = 0.012
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    lin_tint = srgb_to_lin(srgb_tint)
    if tex:
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["B"].default_value = (*lin_tint, 1.0)
        nt.links.new(tex.outputs["Color"], mix.inputs["A"])
        nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        if use_alpha and "Alpha" in bsdf.inputs:
            nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        if emit_strength > 0.0 and "Emission Color" in bsdf.inputs:
            nt.links.new(mix.outputs["Result"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = emit_strength
    else:
        bsdf.inputs["Base Color"].default_value = (*lin_tint, 1.0)


def apply_a_pose_to_rest(arm, meshes, angle_deg=58.0):
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    for bname, ang in [("J_Bip_L_UpperArm", angle_deg), ("J_Bip_R_UpperArm", -angle_deg)]:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_mode = "XYZ"
            pb.rotation_euler = (0.0, 0.0, math.radians(ang))
    for bname, ang in [("J_Bip_L_LowerArm", 5.0), ("J_Bip_R_LowerArm", -5.0)]:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_mode = "XYZ"
            pb.rotation_euler = (0.0, math.radians(ang), 0.0)
    bpy.ops.object.mode_set(mode="OBJECT")

    applied = []
    for mobj in meshes:
        if mobj.data.shape_keys is not None:
            continue
        arm_mod = next((m for m in mobj.modifiers if m.type == "ARMATURE"), None)
        if arm_mod:
            bpy.context.view_layer.objects.active = mobj
            bpy.ops.object.modifier_apply(modifier=arm_mod.name)
            applied.append(mobj)

    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")

    for mobj in applied:
        arm_mod = mobj.modifiers.new("Armature", "ARMATURE")
        arm_mod.object = arm


def get_torso_slice(body_obj, z, yc_default=-0.03):
    x_lim = 0.092 if z > 1.12 else 0.112
    pts = [v.co for v in body_obj.data.vertices if abs(v.co.z - z) < 0.025 and abs(v.co.x) < x_lim]
    if not pts:
        return 0.090, yc_default, 0.075
    min_x = min(p.x for p in pts)
    max_x = max(p.x for p in pts)
    min_y = min(p.y for p in pts)
    max_y = max(p.y for p in pts)
    return (max_x - min_x) * 0.5, (min_y + max_y) * 0.5, (max_y - min_y) * 0.5


def transfer_weights_and_bind(obj, src_body, arm):
    obj.parent = arm
    for vg in src_body.vertex_groups:
        if vg.name not in obj.vertex_groups:
            obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt.object = src_body
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm


def build_yuzuki_hair(col_hair, arm, hair_mat):
    """
    Build custom warm-chestnut anime hair matching 1. Yuzuki:
    - Fitted scalp cap (Z=1.40..1.605)
    - Side-swept bangs parted at X=-0.024 sweeping to +X
    - Two signature front S-curve collarbone tendrils
    - Lush S-curved cascading back & side waves
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")

    # 1. Scalp dome cap
    segs = 32
    cap_profile = [
        (1.390, -0.008, 0.056, 0.056),
        (1.435, -0.014, 0.073, 0.074),
        (1.480, -0.022, 0.082, 0.082),
        (1.525, -0.028, 0.085, 0.085),
        (1.565, -0.032, 0.081, 0.085),
        (1.592, -0.032, 0.064, 0.072),
        (1.610, -0.030, 0.034, 0.042),
    ]
    cap_rings = []
    for z, yc, rx, ry in cap_profile:
        ring = []
        for i in range(segs):
            ang = (2.0 * math.pi * i) / segs
            x = math.sin(ang) * rx
            y = yc - math.cos(ang) * ry
            if z < 1.560 and y < -0.048:
                y = -0.048 + (y + 0.048) * 0.18
            ring.append(bm.verts.new((x, y, z)))
        cap_rings.append(ring)

    for i in range(len(cap_rings) - 1):
        ra, rb = cap_rings[i], cap_rings[i + 1]
        for k in range(segs):
            k2 = (k + 1) % segs
            f = bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
            for lp in f.loops:
                lp[uv_layer].uv = (k / segs, 0.7)

    c_top = bm.verts.new((0.0, -0.030, 1.616))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[-1][k], cap_rings[-1][(k + 1) % segs], cap_rings[-1][(k + 2) % segs], c_top))
    c_bot = bm.verts.new((0.0, -0.008, 1.385))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cap_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Hair_Cap_Mesh")
    bm.to_mesh(cap_mesh)
    bm.free()
    cap_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Hair_Cap", cap_mesh)
    for p in cap_obj.data.polygons:
        p.use_smooth = True
    cap_obj.data.materials.append(hair_mat)
    link_obj_to_collection(cap_obj, col_hair)

    # 2. Crescent Ribbon Profile for sculpted anime hair strands
    prof = bpy.data.curves.new("HairCrescentProf", type="CURVE")
    prof.dimensions = "2D"
    sp_p = prof.splines.new("POLY")
    c_pts = [(-0.022, 0.0), (-0.012, 0.006), (0.0, 0.008), (0.012, 0.006), (0.022, 0.0), (0.009, -0.002), (-0.009, -0.002)]
    sp_p.points.add(len(c_pts) - 1)
    sp_p.use_cyclic_u = True
    for i, (x, y) in enumerate(c_pts):
        sp_p.points[i].co = (x, y, 0.0, 1.0)
    prof_obj = bpy.data.objects.new("HairCrescentProf", prof)
    bpy.context.collection.objects.link(prof_obj)

    cd = bpy.data.curves.new("CH_Hostess01_Yuzuki_Hair_Strands_Curve", type="CURVE")
    cd.dimensions = "3D"
    cd.bevel_mode = "OBJECT"
    cd.bevel_object = prof_obj
    cd.use_fill_caps = True
    cd.resolution_u = 5

    strands = []
    # Side-swept bangs (parted at X ~ -0.026, sweeping across forehead to +X)
    strands.extend([
        ([(-0.026, -0.086, 1.595), (-0.010, -0.112, 1.564), (0.012, -0.118, 1.538), (0.036, -0.112, 1.518), (0.056, -0.100, 1.504)], [0.80, 0.92, 0.85, 0.55, 0.04], 12.0),
        ([(-0.014, -0.082, 1.600), (0.012, -0.108, 1.568), (0.036, -0.112, 1.540), (0.056, -0.100, 1.514), (0.072, -0.086, 1.495)], [0.75, 0.88, 0.80, 0.52, 0.04], 18.0),
        ([(-0.028, -0.088, 1.592), (-0.024, -0.114, 1.560), (-0.008, -0.118, 1.536), (0.012, -0.115, 1.522), (0.026, -0.110, 1.512)], [0.68, 0.78, 0.68, 0.42, 0.04], 4.0),
        ([(-0.030, -0.086, 1.592), (-0.048, -0.104, 1.560), (-0.064, -0.098, 1.532), (-0.074, -0.086, 1.504), (-0.078, -0.072, 1.478)], [0.75, 0.82, 0.72, 0.45, 0.04], -18.0),
        ([(0.016, -0.074, 1.594), (0.048, -0.092, 1.556), (0.068, -0.086, 1.524), (0.078, -0.072, 1.488)], [0.72, 0.78, 0.58, 0.04], 24.0),
    ])

    # Signature S-curve front collarbone locks
    for side in (-1.0, 1.0):
        strands.append((
            [
                (side * 0.064, -0.056, 1.565),
                (side * 0.086, -0.056, 1.505),
                (side * 0.086, -0.070, 1.435),
                (side * 0.076, -0.086, 1.365),
                (side * 0.088, -0.096, 1.295),
                (side * 0.098, -0.100, 1.230),
                (side * 0.084, -0.094, 1.175),
            ],
            [0.75, 0.90, 0.92, 0.85, 0.75, 0.52, 0.04],
            side * 12.0,
        ))

    # Lush S-curved cascading back & side waves (11 overlapping ribbons)
    for idx, frac in enumerate([-0.92, -0.74, -0.55, -0.36, -0.18, 0.0, 0.18, 0.36, 0.55, 0.74, 0.92]):
        th = frac * math.pi * 0.55
        sx, sy = math.sin(th), math.cos(th)
        flare = 1.0 + 0.34 * abs(frac)
        w_off = 0.014 if idx % 2 == 0 else -0.012
        strands.append((
            [
                (sx * 0.044, -0.025 + sy * 0.044, 1.585),
                (sx * 0.082, -0.012 + sy * 0.072, 1.505),
                (sx * 0.096 * flare, -0.002 + sy * 0.076, 1.415),
                (sx * 0.132 * flare,  0.008 + sy * 0.078 + w_off, 1.320),
                (sx * 0.162 * flare,  0.016 + sy * 0.076 - w_off, 1.225),
                (sx * 0.152 * flare,  0.014 + sy * 0.070 + w_off, 1.145),
                (sx * 0.132 * flare,  0.010 + sy * 0.062, 1.080),
            ],
            [0.95, 1.25, 1.35, 1.45, 1.35, 0.85, 0.04],
            frac * 20.0,
        ))

    for pts, scales, tilt_deg in strands:
        sp = cd.splines.new("NURBS")
        sp.points.add(len(pts) - 1)
        for i, (pt, sc) in enumerate(zip(pts, scales)):
            sp.points[i].co = (pt[0], pt[1], pt[2], 1.0)
            sp.points[i].radius = sc
            sp.points[i].tilt = math.radians(tilt_deg)
        sp.use_endpoint_u = True
        sp.order_u = min(4, len(pts))

    strands_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Hair", cd)
    bpy.context.collection.objects.link(strands_obj)
    bpy.ops.object.select_all(action="DESELECT")
    strands_obj.select_set(True)
    bpy.context.view_layer.objects.active = strands_obj
    bpy.ops.object.convert(target="MESH")
    bpy.data.objects.remove(prof_obj, do_unlink=True)

    # Join cap_obj + strands_obj into single clean CH_Hostess01_Yuzuki_Hair mesh
    cap_obj.select_set(True)
    strands_obj.select_set(True)
    bpy.context.view_layer.objects.active = strands_obj
    bpy.ops.object.join()

    for p in strands_obj.data.polygons:
        p.use_smooth = True
    strands_obj.data.materials.clear()
    strands_obj.data.materials.append(hair_mat)
    link_obj_to_collection(strands_obj, col_hair)

    strands_obj.parent = arm
    head_bone = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    if head_bone:
        vg = strands_obj.vertex_groups.new(name=head_bone)
        vg.add(list(range(len(strands_obj.data.vertices))), 1.0, "REPLACE")
    amod = strands_obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    return strands_obj


def build_bodice_surplice(body_obj, arm, col_outfit, bodice_mat):
    """
    Build CH_Hostess01_Yuzuki_Outfit_Bodice:
    Fitted strapless sweetheart bodice sitting at Z=1.158 center dip (revealing soft cleavage)
    with sculpted bust cups and clean 2K surplice crossover texture.
    """
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 44, 14

    def z_top_fn(th):
        front = max(0.0, math.cos(th))
        peaks = math.exp(-((th - 0.56) / 0.34) ** 2) + math.exp(-((th - (2 * math.pi - 0.56)) / 0.34) ** 2)
        dip = math.exp(-((min(th, 2 * math.pi - th)) / 0.20) ** 2)
        back_dip = max(0.0, -math.cos(th)) * 0.032
        return 1.188 + 0.022 * peaks - 0.024 * dip * front - back_dip

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            z = 0.995 + t * (z_top_fn(th) - 0.995)
            rx, yc, ry = get_torso_slice(body_obj, z)
            rx += 0.008
            ry += 0.008

            x = math.sin(th) * rx
            y = yc - math.cos(th) * ry

            # Sculpted bust fullness matching Body bust sculpt
            if math.cos(th) > 0 and 1.09 <= z <= 1.21:
                mound = math.exp(-((abs(x) - 0.044) / 0.040) ** 2) * math.sin(((z - 1.09) / 0.12) * math.pi)
                cleave = math.exp(-(x / 0.011) ** 2)
                y -= 0.026 * max(0.0, mound)
                y += 0.010 * cleave

            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0, v1 = r_i / (rings_n - 1), (r_i + 1) / (rings_n - 1)
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Outfit_Bodice_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Outfit_Bodice", mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0025
    sol.offset = 1.0
    obj.data.materials.append(bodice_mat)
    link_obj_to_collection(obj, col_outfit)
    transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def build_waistband(body_obj, arm, col_outfit, sash_mat):
    """Sleek high-waist satin cummerbund (Z=0.990..1.040) with crisp horizontal satin tucks."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 44
    levels = [
        (0.990, 0.010),
        (0.998, 0.0115),
        (1.006, 0.0105),
        (1.015, 0.0120),
        (1.024, 0.0105),
        (1.032, 0.0115),
        (1.040, 0.010),
    ]
    rings = []
    for z, off in levels:
        rx, yc, ry = get_torso_slice(body_obj, z)
        ring = []
        for s_i in range(segs):
            ang = (2.0 * math.pi * s_i) / segs
            ring.append(bm.verts.new((math.sin(ang) * (rx + off), yc - math.cos(ang) * (ry + off), z)))
        rings.append(ring)

    for r_i in range(len(levels) - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0, v1 = r_i / (len(levels) - 1), (r_i + 1) / (len(levels) - 1)
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Outfit_Waistband_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Outfit_Waistband", mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.002
    sol.offset = 1.0
    obj.data.materials.append(sash_mat)
    link_obj_to_collection(obj, col_outfit)
    transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def build_skirt(body_obj, arm, col_outfit, name, mat, z_top=1.000, z_bot=0.405, flare_x=0.35, flare_y=0.28, pleats=16, pleat_amp=0.016, thickness=0.002):
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs, rings_n = 64, 12
    rx0, yc0, ry0 = get_torso_slice(body_obj, z_top)
    rx0 += 0.007
    ry0 += 0.007

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        z = z_top - t * (z_top - z_bot)
        yc = yc0 * (1.0 - t)
        k_flare = math.sin(t * math.pi * 0.5) ** 0.78
        rx = rx0 + (flare_x - rx0) * k_flare
        ry = ry0 + (flare_y - ry0) * k_flare
        ring = []
        for s_i in range(segs):
            ang = (2.0 * math.pi * s_i) / segs
            pleat = pleat_amp * (0.20 + 0.80 * t) * math.cos(pleats * ang)
            ring.append(bm.verts.new((math.sin(ang) * (rx + pleat), yc - math.cos(ang) * (ry + pleat), z)))
        rings.append(ring)

    for r_i in range(rings_n - 1):
        ra, rb = rings[r_i], rings[r_i + 1]
        v0, v1 = 1.0 - r_i / (rings_n - 1), 1.0 - (r_i + 1) / (rings_n - 1)
        for s_i in range(segs):
            s2 = (s_i + 1) % segs
            f = bm.faces.new((ra[s2], ra[s_i], rb[s_i], rb[s2]))
            f.loops[0][uv_layer].uv = (s_i / segs, v0)
            f.loops[1][uv_layer].uv = ((s_i + 1) / segs, v0)
            f.loops[2][uv_layer].uv = ((s_i + 1) / segs, v1)
            f.loops[3][uv_layer].uv = (s_i / segs, v1)

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = thickness
    sol.offset = 1.0
    obj.data.materials.append(mat)
    link_obj_to_collection(obj, col_outfit)
    transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def build_shoes(body_obj, arm, col_shoes, shoe_mat):
    foot_centers = {}
    for side_key, sign in [("L", 1.0), ("R", -1.0)]:
        fpts = [v.co for v in body_obj.data.vertices if v.co.z < 0.115 and v.co.x * sign > 0.01]
        foot_centers[side_key] = sum(p.x for p in fpts) / len(fpts) if fpts else sign * 0.055
    for v in body_obj.data.vertices:
        if v.co.z < 0.105:
            fc = foot_centers["L"] if v.co.x > 0 else foot_centers["R"]
            v.co.x = fc + (v.co.x - fc) * 0.72
            if v.co.y < 0.02:
                v.co.y = -0.01 + (v.co.y + 0.01) * 0.82
            v.co.z = 0.058 + (v.co.z - 0.058) * 0.78

    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 18
    for side_key in ("L", "R"):
        xc = foot_centers[side_key]
        shoe_profile = [
            ( 0.072, 0.098, 0.031, 0.028),
            ( 0.036, 0.086, 0.034, 0.027),
            ( 0.000, 0.074, 0.035, 0.024),
            (-0.042, 0.066, 0.035, 0.021),
            (-0.086, 0.060, 0.027, 0.016),
            (-0.126, 0.058, 0.011, 0.009),
        ]
        s_rings = []
        for yc, zc, rx, rz in shoe_profile:
            s_rings.append([bm.verts.new((xc + math.cos((2*math.pi*k)/segs)*rx, yc, zc + math.sin((2*math.pi*k)/segs)*rz)) for k in range(segs)])
        for i in range(len(s_rings) - 1):
            ra, rb = s_rings[i], s_rings[i + 1]
            for k in range(segs):
                k2 = (k + 1) % segs
                f = bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
                for lp in f.loops:
                    lp[uv_layer].uv = (k / segs, i / (len(s_rings) - 1))
        c_back = bm.verts.new((xc, 0.079, 0.098))
        c_tip = bm.verts.new((xc, -0.135, 0.057))
        for k in range(0, segs, 2):
            k1, k2 = (k + 1) % segs, (k + 2) % segs
            bm.faces.new((s_rings[0][k2], s_rings[0][k1], s_rings[0][k], c_back))
            bm.faces.new((s_rings[-1][k], s_rings[-1][k1], s_rings[-1][k2], c_tip))

        h_segs = 8
        heel_profile = [(0.056, 0.068, 0.010, 0.011), (0.058, 0.035, 0.006, 0.007), (0.059, 0.000, 0.005, 0.006)]
        h_rings = [[bm.verts.new((xc + math.sin((2*math.pi*k)/h_segs)*rx, yc - math.cos((2*math.pi*k)/h_segs)*ry, zc)) for k in range(h_segs)] for yc, zc, rx, ry in heel_profile]
        for i in range(len(h_rings) - 1):
            for k in range(h_segs):
                k2 = (k + 1) % h_segs
                bm.faces.new((h_rings[i][k], h_rings[i][k2], h_rings[i+1][k2], h_rings[i+1][k]))
        c_hb = bm.verts.new((xc, 0.059, 0.000))
        c_ht = bm.verts.new((xc, 0.056, 0.072))
        for k in range(0, h_segs, 2):
            k1, k2 = (k + 1) % h_segs, (k + 2) % h_segs
            bm.faces.new((h_rings[-1][k2], h_rings[-1][k1], h_rings[-1][k], c_hb))
            bm.faces.new((h_rings[0][k], h_rings[0][k1], h_rings[0][k2], c_ht))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Shoes_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Shoes", mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.materials.append(shoe_mat)
    link_obj_to_collection(obj, col_shoes)
    transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=VRM_PATH)

    for name in ("Icosphere", "Hairs", "secondary", "Hair001"):
        obj = bpy.data.objects.get(name)
        if obj:
            bpy.data.objects.remove(obj, do_unlink=True)

    arm = bpy.data.objects["Armature"]
    body = bpy.data.objects["Body"]
    face = bpy.data.objects["Face"]

    # 1. Strip Tops/Bottoms/Shoes & weld shoulder seam
    idx_set = {i for i, m in enumerate(body.data.materials) if m and any(k in m.name for k in ("Tops", "Bottoms", "Shoes"))}
    if idx_set:
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.mode_set(mode="EDIT")
        bm = bmesh.from_edit_mesh(body.data)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in idx_set], context="FACES")
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.003)
        bmesh.update_edit_mesh(body.data)
        bpy.ops.object.mode_set(mode="OBJECT")
        for idx in sorted(idx_set, reverse=True):
            body.data.materials.pop(index=idx)

    # 2. Rotate 180 deg around Z so she faces -Y, lift Z so heels sit at Z=0
    arm.rotation_mode = "XYZ"
    arm.rotation_euler = (0.0, 0.0, math.pi)
    bpy.context.view_layer.update()
    min_z = min((body.matrix_world @ v.co).z for v in body.data.vertices)
    arm.location = (0.0, 0.0, 0.055 - min_z)
    bpy.context.view_layer.update()

    for obj in (body, face):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
        obj.select_set(False)
    for obj in (arm, body, face):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)
    for obj in (body, face):
        obj.parent = arm
        obj.matrix_parent_inverse = arm.matrix_world.inverted()

    # 3. Bake natural A-pose (58 deg) into Armature rest pose & Body
    apply_a_pose_to_rest(arm, [body, face], angle_deg=58.0)

    # 4. Sculpt natural feminine bust fullness, cleavage valley, and waist taper on Body
    for v in body.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Bust & pronounced sternum cleavage sculpt
        if 1.09 <= z <= 1.24 and abs(x) < 0.12 and y < 0.01:
            wz = math.exp(-((z - 1.158) / 0.046) ** 2)
            wx = math.exp(-((abs(x) - 0.041) / 0.034) ** 2)
            wy = smoothstep(0.01, -0.04, y)
            v.co.y -= 0.027 * wz * wx * wy
            # Crisp, pronounced central cleavage crease
            cleave = math.exp(-(x / 0.009) ** 2) * math.exp(-((z - 1.175) / 0.036) ** 2)
            v.co.y += 0.015 * cleave * wy
        # Tuck covered hip/waist/feet slightly so zero clipping
        if 0.84 <= z <= 1.03:
            w = math.sin(((z - 0.84) / 0.19) * math.pi)
            v.co.x *= (1.0 - 0.07 * w)
            v.co.y *= (1.0 - 0.07 * w)

    # 5. Modular Collections & Strict Naming
    col_body = get_or_create_collection("Body")
    col_head = get_or_create_collection("Head_Face")
    col_hair = get_or_create_collection("Hair")
    col_outfit = get_or_create_collection("Outfit")
    col_shoes = get_or_create_collection("Shoes")
    get_or_create_collection("Accessories")

    arm.name = "CH_Hostess01_Yuzuki_Armature"
    body.name = "CH_Hostess01_Yuzuki_Body"
    face.name = "CH_Hostess01_Yuzuki_Head_Face"

    link_obj_to_collection(arm, col_body)
    link_obj_to_collection(body, col_body)
    link_obj_to_collection(face, col_head)

    # 6. True PBR Materials (AgX-calibrated warm peach skin, chestnut hair, champagne satin & tulle)
    skin_mat = make_pbr_mat("MAT_Hostess01_Skin", (0.94, 0.80, 0.72), roughness=0.48, specular=0.32, sss=0.14)
    # Add subtle Ambient Occlusion multiply into skin Base Color so cleavage & collarbone creases read crisply
    s_nt = skin_mat.node_tree
    s_bsdf = s_nt.nodes.get("Principled BSDF")
    s_ao = s_nt.nodes.new("ShaderNodeAmbientOcclusion")
    s_ao.samples = 8
    s_ao.inputs["Distance"].default_value = 0.035
    s_ao.inputs["Color"].default_value = (*srgb_to_lin((0.94, 0.80, 0.72)), 1.0)
    s_ramp = s_nt.nodes.new("ShaderNodeValToRGB")
    s_ramp.color_ramp.elements[0].position = 0.35
    s_ramp.color_ramp.elements[0].color = (*srgb_to_lin((0.74, 0.48, 0.40)), 1.0)
    s_ramp.color_ramp.elements[1].position = 0.92
    s_ramp.color_ramp.elements[1].color = (*srgb_to_lin((0.94, 0.80, 0.72)), 1.0)
    s_nt.links.new(s_ao.outputs["AO"], s_ramp.inputs["Fac"])
    s_nt.links.new(s_ramp.outputs["Color"], s_bsdf.inputs["Base Color"])
    for i, m in enumerate(body.data.materials):
        if m and "Body_00_SKIN" in m.name:
            body.data.materials[i] = skin_mat

    for m in face.data.materials:
        if not m:
            continue
        if "Face_00_SKIN" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.94, 0.81, 0.73), roughness=0.48, specular=0.30, sss=0.14)
        elif "EyeIris" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.82, 0.45, 0.28), roughness=0.35, specular=0.12, emit_strength=0.18)
        elif "EyeWhite" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.98, 0.97, 0.96), roughness=0.40, specular=0.10, emit_strength=0.20)
        elif "EyeHighlight" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(1.0, 1.0, 1.0), roughness=0.05, specular=0.5, emit_strength=0.85, use_alpha=True)
        elif "EyeExtra" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.24, 0.12, 0.08), roughness=0.40, specular=0.15, use_alpha=True)
        elif "FaceBrow" in m.name or "FaceEyelash" in m.name or "FaceEyeline" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.38, 0.22, 0.14), roughness=0.45, specular=0.15, use_alpha=True)
        elif "FaceMouth" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.92, 0.62, 0.56), roughness=0.38, specular=0.25, use_alpha=True)

    hair_mat = make_pbr_mat("MAT_Hostess01_Hair", (0.42, 0.25, 0.17), roughness=0.48, specular=0.42, sheen=0.25, aniso=0.35)

    # Bodice PBR material wired with 2K surplice crossover texture
    bodice_mat = make_pbr_mat("MAT_Hostess01_Dress_Bodice", (0.92, 0.78, 0.70), roughness=0.30, specular=0.65, sheen=0.45)
    bod_tex_path = os.path.join(TEX_DIR, "Outfit_Shoes", "CH_Hostess01_Yuzuki_Bodice_BaseColor.png")
    if os.path.exists(bod_tex_path):
        nt = bodice_mat.node_tree
        bsdf = nt.nodes.get("Principled BSDF")
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(bod_tex_path)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

    sash_mat = make_pbr_mat("MAT_Hostess01_Dress_Waistband", (0.72, 0.52, 0.43), roughness=0.22, metallic=0.10, specular=0.78, sheen=0.55)
    skirt_mat = make_pbr_mat("MAT_Hostess01_Dress_Satin", (0.90, 0.76, 0.68), roughness=0.32, specular=0.60, sheen=0.45)
    tulle_mat = make_pbr_mat("MAT_Hostess01_Dress_Tulle", (0.93, 0.80, 0.72), roughness=0.55, specular=0.35, sheen=0.80, alpha=0.42)
    shoe_mat = make_pbr_mat("MAT_Hostess01_Shoes", (0.86, 0.71, 0.64), roughness=0.26, specular=0.68, sheen=0.30)

    # 7. Build Hair, Dress & Shoes
    build_yuzuki_hair(col_hair, arm, hair_mat)
    build_bodice_surplice(body, arm, col_outfit, bodice_mat)
    build_waistband(body, arm, col_outfit, sash_mat)
    build_skirt(body, arm, col_outfit, "CH_Hostess01_Yuzuki_Outfit_Skirt_Inner", skirt_mat, z_top=1.000, z_bot=0.405, flare_x=0.35, flare_y=0.28, pleats=16, pleat_amp=0.016)
    build_skirt(body, arm, col_outfit, "CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle", tulle_mat, z_top=1.002, z_bot=0.370, flare_x=0.375, flare_y=0.30, pleats=16, pleat_amp=0.019, thickness=0.0015)
    build_shoes(body, arm, col_shoes, shoe_mat)

    # Save & Export
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    os.makedirs(os.path.dirname(EXPORT_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=EXPORT_PATH, export_format="GLB", use_selection=False, export_apply=True)

    # Audit polycount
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
    print(f"TOTAL CHARACTER TRIS: {total_tris}")

    # 8. AgX Cabaret Spotlight + Neon Rim Lighting
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1200
    scene.view_settings.view_transform = "AgX"
    try:
        scene.view_settings.look = "AgX - Medium High Contrast"
    except Exception:
        pass
    scene.view_settings.exposure = 0.0

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.016, 0.011, 0.022, 1.0)
        bg.inputs["Strength"].default_value = 0.45

    def add_light(ltype, name, loc, tgt, energy, color, size=1.4):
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

    add_light("SPOT", "Cabaret_KeySpot", (-1.35, -2.30, 2.30), (0.0, 0.0, 1.05), 185.0, (1.0, 0.90, 0.78))
    add_light("AREA", "Cabaret_Fill", (1.50, -2.10, 1.35), (0.0, 0.0, 1.15), 32.0, (1.0, 0.92, 0.88), 1.8)
    add_light("AREA", "Cabaret_NeonMagenta", (-1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 75.0, (1.0, 0.30, 0.60), 1.2)
    add_light("AREA", "Cabaret_NeonSapphire", (1.50, 1.45, 1.55), (0.0, 0.0, 1.0), 60.0, (0.40, 0.55, 1.0), 1.2)

    cam_d = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    for tag, loc, tgt, lens in [
        ("cabaret_front",          (0.0, -2.50, 0.88), (0.0, 0.0, 0.84), 50),
        ("cabaret_face_closeup",   (0.0, -0.58, 1.48), (0.0, -0.05, 1.47), 65),
        ("cabaret_bodice_closeup", (0.0, -0.82, 1.14), (0.0, -0.03, 1.12), 65),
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
