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


def make_cel_pbr_mat(name, col, shadow_col=None, roughness=0.55, rim_boost=0.14, alpha=1.0):
    """
    Hybrid anime cel + PBR material matching the studio's non-headliner & headliner
    shader look: soft toon shadow step, velvety highlights, zero harsh plastic blobs.
    """
    if shadow_col is None:
        shadow_col = (col[0] * 0.68, col[1] * 0.62, col[2] * 0.62)
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = (1.0, 1.0, 1.0, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.12
    s2r = nt.nodes.new("ShaderNodeShaderToRGB")
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.interpolation = "LINEAR"
    ramp.color_ramp.elements[0].position = 0.24
    ramp.color_ramp.elements[0].color = (*shadow_col, 1.0)
    ramp.color_ramp.elements[1].position = 0.52
    ramp.color_ramp.elements[1].color = (*col, 1.0)
    nt.links.new(bsdf.outputs["BSDF"], s2r.inputs["Shader"])
    nt.links.new(s2r.outputs["Color"], ramp.inputs["Fac"])

    surface_src = ramp.outputs["Color"]
    if rim_boost > 0.0:
        lw = nt.nodes.new("ShaderNodeLayerWeight")
        lw.inputs["Blend"].default_value = 0.20
        mul = nt.nodes.new("ShaderNodeMath")
        mul.operation = "MULTIPLY"
        mul.inputs[1].default_value = rim_boost
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "ADD"
        mix.inputs["B"].default_value = (min(1.0, col[0] + 0.16), min(1.0, col[1] + 0.16), min(1.0, col[2] + 0.16), 1.0)
        nt.links.new(lw.outputs["Facing"], mul.inputs[0])
        nt.links.new(mul.outputs["Value"], mix.inputs["Factor"])
        nt.links.new(surface_src, mix.inputs["A"])
        surface_src = mix.outputs["Result"]

    if alpha < 0.99:
        # Blend with Transparent BSDF for sheer tulle
        trans = nt.nodes.new("ShaderNodeBsdfTransparent")
        emit = nt.nodes.new("ShaderNodeEmission")
        emit.inputs["Strength"].default_value = 1.0
        nt.links.new(surface_src, emit.inputs["Color"])
        mshader = nt.nodes.new("ShaderNodeMixShader")
        mshader.inputs["Fac"].default_value = alpha
        nt.links.new(trans.outputs["BSDF"], mshader.inputs[1])
        nt.links.new(emit.outputs["Emission"], mshader.inputs[2])
        nt.links.new(mshader.outputs["Shader"], out.inputs["Surface"])
    else:
        nt.links.new(surface_src, out.inputs["Surface"])
    return m


def apply_bodice_texture_to_mat(mat, img_path):
    """Multiply the 2K surplice crossover texture onto the cel-PBR bodice shader."""
    if not os.path.exists(img_path):
        return
    nt = mat.node_tree
    out = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if not out or not out.inputs["Surface"].links:
        return
    prev_sock = out.inputs["Surface"].links[0].from_socket
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(img_path)
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    mix.blend_type = "MULTIPLY"
    mix.inputs["Factor"].default_value = 0.92
    nt.links.new(prev_sock, mix.inputs["A"])
    nt.links.new(tex.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], out.inputs["Surface"])


def make_outline_mat(name="YuzukiInkOutline", col=(0.18, 0.08, 0.07)):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs["Color"].default_value = (*col, 1.0)
    emit.inputs["Strength"].default_value = 1.0
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    m.use_backface_culling = True
    return m


def add_ink_outline(obj, outline_mat, thickness=0.0018):
    if len(obj.data.materials) == 1:
        obj.data.materials.append(outline_mat)
    ol = obj.modifiers.new("InkOutline", "SOLIDIFY")
    ol.thickness = thickness
    ol.offset = 1.0
    ol.use_flip_normals = True
    ol.material_offset = 1
    ol.use_rim = False


def tint_vrm_emission_or_bsdf(mat, mul_rgb):
    """Preserve VRoid texture & alpha while tinting cleanly."""
    if not mat or not mat.use_nodes:
        return
    nt = mat.node_tree
    tex = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
    emit = next((n for n in nt.nodes if n.type == "EMISSION"), None)
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if tex and emit:
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["B"].default_value = (*mul_rgb, 1.0)
        nt.links.new(tex.outputs["Color"], mix.inputs["A"])
        nt.links.new(mix.outputs["Result"], emit.inputs["Color"])
    elif tex and bsdf:
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["B"].default_value = (*mul_rgb, 1.0)
        nt.links.new(tex.outputs["Color"], mix.inputs["A"])
        nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.65
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.12


def apply_a_pose_to_rest(arm, meshes, angle_deg=56.0):
    """Pose arms into natural A-pose (~56 deg down from horizontal) and bake into rest pose."""
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    for bname, ang in [("J_Bip_L_UpperArm", angle_deg), ("J_Bip_R_UpperArm", -angle_deg)]:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_mode = "XYZ"
            pb.rotation_euler = (0.0, 0.0, math.radians(ang))
    for bname, ang in [("J_Bip_L_LowerArm", 6.0), ("J_Bip_R_LowerArm", -6.0)]:
        pb = arm.pose.bones.get(bname)
        if pb:
            pb.rotation_mode = "XYZ"
            pb.rotation_euler = (0.0, math.radians(ang), 0.0)
    bpy.ops.object.mode_set(mode="OBJECT")

    # Apply Armature modifier on meshes without shape keys (Body/Hair), apply pose as rest pose on Armature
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
    """Measure exact X/Y radius and Y-center of body_obj torso (excluding lowered arms) around height z."""
    x_lim = 0.092 if z > 1.13 else 0.112
    pts = [v.co for v in body_obj.data.vertices if abs(v.co.z - z) < 0.025 and abs(v.co.x) < x_lim]
    if not pts:
        return 0.090, yc_default, 0.075
    min_x = min(p.x for p in pts)
    max_x = max(p.x for p in pts)
    min_y = min(p.y for p in pts)
    max_y = max(p.y for p in pts)
    return (max_x - min_x) * 0.5, (min_y + max_y) * 0.5, (max_y - min_y) * 0.5


def build_bodice_from_body(body_obj, arm, name, mat, z_top_fn, z_bot=0.975, offset=0.008, segs=28, rings_n=8):
    """Build a smooth, tight-fitting strapless sweetheart bodice hugging the body torso."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    rings = []

    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        ring = []
        for s_i in range(segs):
            th = (2.0 * math.pi * s_i) / segs
            z_top = z_top_fn(th)
            z = z_bot + t * (z_top - z_bot)
            rx, yc, ry = get_torso_slice(body_obj, z)
            rx = rx + offset
            ry = ry + offset

            x = math.sin(th) * rx
            y = yc - math.cos(th) * ry

            # Smooth bust contour (sits cleanly outside bust skin with zero clipping)
            if math.cos(th) > 0 and 1.10 <= z <= 1.235:
                mound = math.exp(-((abs(x) - 0.050) / 0.042) ** 2) * math.sin(((z - 1.10) / 0.135) * math.pi)
                cleave = math.exp(-(x / 0.014) ** 2)
                y -= 0.020 * max(0.0, mound)
                y += 0.003 * cleave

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
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    sub = obj.modifiers.new("Subsurf", "SUBSURF")
    sub.levels = 1
    sub.render_levels = 1
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.0025
    sol.offset = 1.0
    obj.data.materials.append(mat)

    # Transfer weights from body
    obj.parent = arm
    for vg in body_obj.vertex_groups:
        obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt.object = body_obj
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    return obj


def build_skirt_from_body(body_obj, arm, name, mat, z_top=0.985, z_bot=0.405, flare_x=0.36, flare_y=0.29, pleats=14, pleat_amp=0.013, thickness=0.002):
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 56
    rings_n = 10
    rx0, yc0, ry0 = get_torso_slice(body_obj, z_top)
    rx0 += 0.006
    ry0 += 0.006

    rings = []
    for r_i in range(rings_n):
        t = r_i / (rings_n - 1)
        z = z_top - t * (z_top - z_bot)
        yc = yc0 * (1.0 - t)
        # Graceful bell/tulip A-line curve matching Yuzuki reference (blooms from waist)
        k_flare = math.sin(t * math.pi * 0.5) ** 0.78
        rx = rx0 + (flare_x - rx0) * k_flare
        ry = ry0 + (flare_y - ry0) * k_flare
        ring = []
        for s_i in range(segs):
            ang = (2.0 * math.pi * s_i) / segs
            pleat = pleat_amp * (0.20 + 0.80 * t) * math.cos(pleats * ang)
            x = math.sin(ang) * (rx + pleat)
            y = yc - math.cos(ang) * (ry + pleat)
            ring.append(bm.verts.new((x, y, z)))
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
    sub = obj.modifiers.new("Subsurf", "SUBSURF")
    sub.levels = 1
    sub.render_levels = 1
    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = thickness
    sol.offset = 1.0
    obj.data.materials.append(mat)

    obj.parent = arm
    for vg in body_obj.vertex_groups:
        obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt.object = body_obj
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    return obj


def add_hair_ribbon_mesh(col_hair, arm, name, pts_list, scales_list, mat, outline_mat):
    """Create sleek flat-crescent anime hair ribbons (like build_yuzuki_anime_3d.py) weighted to Head."""
    prof = bpy.data.curves.new("RibbonProf", type="CURVE")
    prof.dimensions = "2D"
    sp_p = prof.splines.new("POLY")
    c_pts = [(-0.024, 0.0), (-0.013, 0.0055), (0.0, 0.0075), (0.013, 0.0055), (0.024, 0.0), (0.010, -0.002), (-0.010, -0.002)]
    sp_p.points.add(len(c_pts) - 1)
    sp_p.use_cyclic_u = True
    for i, (x, y) in enumerate(c_pts):
        sp_p.points[i].co = (x, y, 0.0, 1.0)
    prof_obj = bpy.data.objects.new("RibbonProf", prof)
    bpy.context.collection.objects.link(prof_obj)

    cd = bpy.data.curves.new(name + "_Curve", type="CURVE")
    cd.dimensions = "3D"
    cd.bevel_mode = "OBJECT"
    cd.bevel_object = prof_obj
    cd.use_fill_caps = True
    cd.resolution_u = 4

    for pts, scales, tilt_deg in zip(pts_list, scales_list, [0.0] * len(pts_list)):
        sp = cd.splines.new("NURBS")
        sp.points.add(len(pts) - 1)
        for i, (pt, sc) in enumerate(zip(pts, scales)):
            sp.points[i].co = (pt[0], pt[1], pt[2], 1.0)
            sp.points[i].radius = sc
            sp.points[i].tilt = math.radians(tilt_deg)
        sp.use_endpoint_u = True
        sp.order_u = min(4, len(pts))

    obj = bpy.data.objects.new(name, cd)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    bpy.data.objects.remove(prof_obj, do_unlink=True)

    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.materials.append(mat)
    add_ink_outline(obj, outline_mat, thickness=0.0014)
    link_obj_to_collection(obj, col_hair)

    obj.parent = arm
    head_bone = next((b.name for b in arm.data.bones if "Head" in b.name and "Top" not in b.name), None)
    if head_bone:
        vg = obj.vertex_groups.new(name=head_bone)
        vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    return obj


def build_shoes(col_shoes, body_obj, arm, shoe_mat, outline_mat):
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 16
    for side in (-1.0, 1.0):
        xc = side * 0.050
        shoe_profile = [
            ( 0.070, 0.095, 0.027, 0.025),
            ( 0.036, 0.084, 0.030, 0.025),
            ( 0.000, 0.072, 0.031, 0.021),
            (-0.040, 0.064, 0.032, 0.019),
            (-0.084, 0.058, 0.025, 0.015),
            (-0.124, 0.056, 0.010, 0.008),
        ]
        s_rings = []
        for yc, zc, rx, rz in shoe_profile:
            ring = []
            for k in range(segs):
                ang = (2.0 * math.pi * k) / segs
                ring.append(bm.verts.new((xc + math.cos(ang) * rx, yc, zc + math.sin(ang) * rz)))
            s_rings.append(ring)
        for i in range(len(s_rings) - 1):
            ra, rb = s_rings[i], s_rings[i + 1]
            for k in range(segs):
                k2 = (k + 1) % segs
                f = bm.faces.new((ra[k], ra[k2], rb[k2], rb[k]))
                for lp in f.loops:
                    lp[uv_layer].uv = (k / segs, i / (len(s_rings) - 1))
        c_back = bm.verts.new((xc, 0.077, 0.095))
        c_tip = bm.verts.new((xc, -0.132, 0.055))
        for k in range(0, segs, 2):
            k1, k2 = (k + 1) % segs, (k + 2) % segs
            bm.faces.new((s_rings[0][k2], s_rings[0][k1], s_rings[0][k], c_back))
            bm.faces.new((s_rings[-1][k], s_rings[-1][k1], s_rings[-1][k2], c_tip))

        # Stiletto heel
        h_segs = 8
        heel_profile = [
            (0.055, 0.066, 0.010, 0.011),
            (0.057, 0.035, 0.006, 0.007),
            (0.058, 0.000, 0.005, 0.006),
        ]
        h_rings = []
        for yc, zc, rx, ry in heel_profile:
            h_rings.append([bm.verts.new((xc + math.sin((2*math.pi*k)/h_segs)*rx, yc - math.cos((2*math.pi*k)/h_segs)*ry, zc)) for k in range(h_segs)])
        for i in range(len(h_rings) - 1):
            for k in range(h_segs):
                k2 = (k + 1) % h_segs
                bm.faces.new((h_rings[i][k], h_rings[i][k2], h_rings[i+1][k2], h_rings[i+1][k]))
        c_hb = bm.verts.new((xc, 0.058, 0.000))
        c_ht = bm.verts.new((xc, 0.055, 0.070))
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
    add_ink_outline(obj, outline_mat, thickness=0.0014)
    link_obj_to_collection(obj, col_shoes)

    obj.parent = arm
    for vg in body_obj.vertex_groups:
        obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt.object = body_obj
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=VRM_PATH)

    for name in ("Icosphere", "Hairs", "secondary"):
        obj = bpy.data.objects.get(name)
        if obj:
            bpy.data.objects.remove(obj, do_unlink=True)

    arm = bpy.data.objects["Armature"]
    body = bpy.data.objects["Body"]
    face = bpy.data.objects["Face"]
    hair_base = bpy.data.objects["Hair001"]

    # 1. Strip Tops/Bottoms/Shoes from Body & weld shoulder seam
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

    # 2. Rotate 180 deg around Z so she faces -Y (Blender forward), lift Z so heels sit at Z=0
    arm.rotation_mode = "XYZ"
    arm.rotation_euler = (0.0, 0.0, math.pi)
    bpy.context.view_layer.update()
    min_z = min((body.matrix_world @ v.co).z for v in body.data.vertices)
    arm.location = (0.0, 0.0, 0.055 - min_z)
    bpy.context.view_layer.update()

    for obj in (body, face, hair_base):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
        obj.select_set(False)
    for obj in (arm, body, face, hair_base):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)
    for obj in (body, face, hair_base):
        obj.parent = arm
        obj.matrix_parent_inverse = arm.matrix_world.inverted()

    # 3. Lower arms into graceful A-pose (~56 deg) matching Yuzuki reference
    apply_a_pose_to_rest(arm, [body, face, hair_base], angle_deg=56.0)

    # 4. Tuck covered skin slightly under waist/bust/feet so zero clipping
    for v in body.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 0.84 <= z <= 1.02:
            w = math.sin(((z - 0.84) / 0.18) * math.pi)
            v.co.x *= (1.0 - 0.06 * w)
            v.co.y *= (1.0 - 0.06 * w)
        if z < 0.105:
            v.co.x *= 0.88
            if y < -0.03:
                v.co.y *= 0.90

    # 5. Organize Collections & Naming
    col_body = get_or_create_collection("Body")
    col_head = get_or_create_collection("Head_Face")
    col_hair = get_or_create_collection("Hair")
    col_outfit = get_or_create_collection("Outfit")
    col_shoes = get_or_create_collection("Shoes")
    get_or_create_collection("Accessories")

    arm.name = "CH_Hostess01_Yuzuki_Armature"
    body.name = "CH_Hostess01_Yuzuki_Body"
    face.name = "CH_Hostess01_Yuzuki_Head_Face"
    hair_base.name = "CH_Hostess01_Yuzuki_Hair_Base"

    link_obj_to_collection(arm, col_body)
    link_obj_to_collection(body, col_body)
    link_obj_to_collection(face, col_head)
    link_obj_to_collection(hair_base, col_hair)

    # 6. Materials: Warm fair skin, chestnut-hazel eyes, chestnut Hair001, cel-PBR champagne dress
    skin_mat = make_cel_pbr_mat("MAT_Hostess01_Skin", (0.96, 0.80, 0.72), shadow_col=(0.82, 0.64, 0.58), roughness=0.72, rim_boost=0.06)
    for i, m in enumerate(body.data.materials):
        if m and "Body_00_SKIN" in m.name:
            body.data.materials[i] = skin_mat

    for m in face.data.materials:
        if not m:
            continue
        if "EyeIris" in m.name:
            tint_vrm_emission_or_bsdf(m, (1.15, 0.62, 0.34))
        elif "FaceBrow" in m.name or "FaceEyelash" in m.name or "FaceEyeline" in m.name:
            tint_vrm_emission_or_bsdf(m, (0.38, 0.20, 0.14))
        elif "Face_00_SKIN" in m.name:
            tint_vrm_emission_or_bsdf(m, (1.0, 0.96, 0.93))

    for m in hair_base.data.materials:
        if m:
            tint_vrm_emission_or_bsdf(m, (0.34, 0.16, 0.09))

    m_ink = make_outline_mat("MAT_Hostess01_Ink", (0.18, 0.08, 0.07))
    m_hair_wave = make_cel_pbr_mat("MAT_Hostess01_Hair_Waves", (0.16, 0.06, 0.03), shadow_col=(0.08, 0.03, 0.015), roughness=0.45, rim_boost=0.14)
    m_champ = make_cel_pbr_mat("MAT_Hostess01_Dress_Satin", (0.90, 0.67, 0.56), shadow_col=(0.66, 0.44, 0.36), roughness=0.40, rim_boost=0.18)
    m_bodice = make_cel_pbr_mat("MAT_Hostess01_Dress_Bodice", (0.95, 0.78, 0.68), shadow_col=(0.74, 0.54, 0.46), roughness=0.38, rim_boost=0.15)
    apply_bodice_texture_to_mat(m_bodice, os.path.join(TEX_DIR, "Outfit_Shoes", "CH_Hostess01_Yuzuki_Bodice_BaseColor.png"))
    m_sash = make_cel_pbr_mat("MAT_Hostess01_Dress_Waistband", (0.68, 0.44, 0.34), shadow_col=(0.45, 0.27, 0.21), roughness=0.30, rim_boost=0.22)
    m_tulle = make_cel_pbr_mat("MAT_Hostess01_Dress_Tulle", (0.92, 0.72, 0.62), shadow_col=(0.74, 0.54, 0.46), roughness=0.58, rim_boost=0.22, alpha=0.45)
    m_shoe = make_cel_pbr_mat("MAT_Hostess01_Shoes", (0.86, 0.65, 0.56), shadow_col=(0.62, 0.43, 0.36), roughness=0.35, rim_boost=0.15)

    # 7. Add Yuzuki's Long Wavy Chestnut Hair Extensions (front S-curve tendrils + lush back waves)
    wave_pts = []
    wave_scales = []
    for side in (-1.0, 1.0):
        # Signature front collarbone S-curve tendril
        wave_pts.append([
            (side * 0.068, -0.052, 1.50),
            (side * 0.086, -0.056, 1.43),
            (side * 0.078, -0.072, 1.36),
            (side * 0.088, -0.084, 1.29),
            (side * 0.096, -0.088, 1.23),
            (side * 0.082, -0.082, 1.18),
        ])
        wave_scales.append([0.65, 0.85, 0.85, 0.75, 0.50, 0.04])

    # Cascading back & side waves (9 overlapping flat-crescent ribbons)
    for idx, frac in enumerate([-0.85, -0.62, -0.40, -0.20, 0.0, 0.20, 0.40, 0.62, 0.85]):
        th = frac * math.pi * 0.52
        sx, sy = math.sin(th), math.cos(th)
        flare = 1.0 + 0.32 * abs(frac)
        w_off = 0.012 if idx % 2 == 0 else -0.010
        wave_pts.append([
            (sx * 0.045, -0.025 + sy * 0.045, 1.54),
            (sx * 0.088, -0.010 + sy * 0.072, 1.44),
            (sx * 0.115 * flare, 0.004 + sy * 0.078 + w_off, 1.34),
            (sx * 0.145 * flare, 0.014 + sy * 0.076 - w_off, 1.24),
            (sx * 0.162 * flare, 0.018 + sy * 0.072 + w_off, 1.16),
            (sx * 0.148 * flare, 0.014 + sy * 0.066, 1.09),
        ])
        wave_scales.append([0.95, 1.35, 1.45, 1.35, 0.85, 0.05])

    add_hair_ribbon_mesh(col_hair, arm, "CH_Hostess01_Yuzuki_Hair_Waves", wave_pts, wave_scales, m_hair_wave, m_ink)

    # 8. Build Yuzuki's Champagne-Blush Sweetheart Dress (single clean bodice, zero z-fighting)
    def sweetheart_fn(th):
        front = max(0.0, math.cos(th))
        peaks = math.exp(-((th - 0.58) / 0.36) ** 2) + math.exp(-((th - (2 * math.pi - 0.58)) / 0.36) ** 2)
        dip = math.exp(-((min(th, 2 * math.pi - th)) / 0.24) ** 2)
        back_dip = max(0.0, -math.cos(th)) * 0.030
        return 1.192 + 0.024 * peaks - 0.016 * dip * front - back_dip

    bodice = build_bodice_from_body(body, arm, "CH_Hostess01_Yuzuki_Outfit_Bodice", m_bodice, sweetheart_fn, z_bot=0.998, offset=0.009)
    add_ink_outline(bodice, m_ink, thickness=0.0016)
    link_obj_to_collection(bodice, col_outfit)

    # Sleek Fitted Satin Cummerbund Waistband at natural high waist (Z=0.992..1.042)
    bm_wb = bmesh.new()
    wb_segs = 40
    wb_levels = [
        (0.992, 0.011),
        (1.002, 0.012),
        (1.012, 0.0115),
        (1.022, 0.0125),
        (1.032, 0.0115),
        (1.042, 0.011),
    ]
    w_rings = []
    for z, off in wb_levels:
        rx_w, yc_w, ry_w = get_torso_slice(body, z)
        ring = []
        for s_i in range(wb_segs):
            ang = (2.0 * math.pi * s_i) / wb_segs
            ring.append(bm_wb.verts.new((math.sin(ang) * (rx_w + off), yc_w - math.cos(ang) * (ry_w + off), z)))
        w_rings.append(ring)
    for r_i in range(len(w_rings) - 1):
        ra, rb = w_rings[r_i], w_rings[r_i + 1]
        for s_i in range(wb_segs):
            s2 = (s_i + 1) % wb_segs
            bm_wb.faces.new((ra[s_i], ra[s2], rb[s2], rb[s_i]))
    bmesh.ops.recalc_face_normals(bm_wb, faces=bm_wb.faces)
    wb_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Outfit_Waistband_Mesh")
    bm_wb.to_mesh(wb_mesh)
    bm_wb.free()
    wb_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Outfit_Waistband", wb_mesh)
    for p in wb_obj.data.polygons:
        p.use_smooth = True
    sol_w = wb_obj.modifiers.new("Solidify", "SOLIDIFY")
    sol_w.thickness = 0.0025
    sol_w.offset = 1.0
    wb_obj.data.materials.append(m_sash)
    add_ink_outline(wb_obj, m_ink, thickness=0.0016)
    link_obj_to_collection(wb_obj, col_outfit)
    wb_obj.parent = arm
    for vg in body.vertex_groups:
        wb_obj.vertex_groups.new(name=vg.name)
    dt_w = wb_obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt_w.object = body
    dt_w.use_vert_data = True
    dt_w.data_types_verts = {"VGROUP_WEIGHTS"}
    dt_w.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.view_layer.objects.active = wb_obj
    bpy.ops.object.modifier_apply(modifier=dt_w.name)
    amod_w = wb_obj.modifiers.new("Armature", "ARMATURE")
    amod_w.object = arm

    # Inner Satin Skirt + Outer Sheer Tulle Skirt
    skirt_in = build_skirt_from_body(body, arm, "CH_Hostess01_Yuzuki_Outfit_Skirt_Inner", m_champ, z_top=1.005, z_bot=0.405, flare_x=0.35, flare_y=0.28, pleats=14, pleat_amp=0.015)
    add_ink_outline(skirt_in, m_ink, thickness=0.0018)
    link_obj_to_collection(skirt_in, col_outfit)

    skirt_tul = build_skirt_from_body(body, arm, "CH_Hostess01_Yuzuki_Outfit_Skirt_Tulle", m_tulle, z_top=1.008, z_bot=0.370, flare_x=0.375, flare_y=0.30, pleats=14, pleat_amp=0.018, thickness=0.0015)
    link_obj_to_collection(skirt_tul, col_outfit)

    # 9. Shoes
    build_shoes(col_shoes, body, arm, m_shoe, m_ink)

    # Save .blend & export .glb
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

    # Render Cabaret Showcase Shots
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1200
    scene.view_settings.view_transform = "Standard"

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.03, 0.02, 0.04, 1.0)
        bg.inputs["Strength"].default_value = 0.6

    def add_light(ltype, name, loc, tgt, energy, color, size=1.5):
        ld = bpy.data.lights.new(name, type=ltype)
        ld.energy = energy
        ld.color = color
        if ltype == "AREA":
            ld.size = size
        lo = bpy.data.objects.new(name, ld)
        scene.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector(tgt) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_light("SUN", "KeySun", (-1.5, -2.5, 2.8), (0.0, 0.0, 1.0), 2.4, (1.0, 0.94, 0.88))
    add_light("AREA", "FillArea", (1.6, -2.2, 1.5), (0.0, 0.0, 1.1), 45.0, (1.0, 0.92, 0.88), 2.0)
    add_light("AREA", "NeonMagenta", (-1.5, 1.5, 1.6), (0.0, 0.0, 1.0), 80.0, (1.0, 0.35, 0.65), 1.4)
    add_light("AREA", "NeonSapphire", (1.5, 1.5, 1.6), (0.0, 0.0, 1.0), 65.0, (0.45, 0.60, 1.0), 1.4)

    cam_d = bpy.data.cameras.new("Cam")
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    for tag, loc, tgt, lens in [
        ("cabaret_front",        (0.0, -2.50, 0.88), (0.0, 0.0, 0.84), 50),
        ("cabaret_face_closeup", (0.0, -0.58, 1.48), (0.0, -0.05, 1.47), 65),
        ("cabaret_bodice_closeup", (0.0, -0.82, 1.12), (0.0, -0.03, 1.10), 65),
        ("cabaret_34",           (-1.55, -2.05, 1.05), (0.0, 0.0, 0.85), 50),
        ("cabaret_back",         (0.0,  2.50, 0.88), (0.0, 0.0, 0.84), 50),
    ]:
        cam_d.lens = lens
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, f"{tag}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
