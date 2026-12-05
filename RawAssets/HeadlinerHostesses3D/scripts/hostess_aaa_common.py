import math
import os
import bpy
import bmesh
from mathutils import Vector

VRM_PATH = r"C:\Users\erics\CabaretClubMobile\RawAssets\VRoid\Backup_AvatarSample_A.vrm"
ROOT_3D = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D"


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
    out = []
    for v in c:
        out.append(v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4)
    return tuple(out)


def make_pbr_mat(name, srgb_col, roughness=0.45, metallic=0.0, specular=0.45, sheen=0.0, sss=0.0, alpha=1.0, aniso=0.0, ao_dark=None):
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
        bsdf.inputs["Subsurface Scale"].default_value = 0.014
    if "Anisotropic" in bsdf.inputs and aniso > 0.0:
        bsdf.inputs["Anisotropic"].default_value = aniso
    if "Alpha" in bsdf.inputs and alpha < 0.999:
        bsdf.inputs["Alpha"].default_value = alpha

    if ao_dark is not None:
        ao = nt.nodes.new("ShaderNodeAmbientOcclusion")
        ao.samples = 8
        ao.inputs["Distance"].default_value = 0.035
        ramp = nt.nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.35
        ramp.color_ramp.elements[0].color = (*srgb_to_lin(ao_dark), 1.0)
        ramp.color_ramp.elements[1].position = 0.92
        ramp.color_ramp.elements[1].color = (*lin, 1.0)
        nt.links.new(ao.outputs["AO"], ramp.inputs["Fac"])
        nt.links.new(ramp.outputs["Color"], bsdf.inputs["Base Color"])
    return m


def convert_vrm_mat_to_pbr(mat, srgb_tint=(1.0, 1.0, 1.0), roughness=0.48, specular=0.30, sss=0.0, emit_strength=0.0, use_alpha=False):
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


def prepare_vroid_base(prefix, skin_srgb, skin_ao_srgb, iris_srgb, brow_srgb=(0.30, 0.18, 0.12), lip_srgb=(0.90, 0.58, 0.54),
                       bust_boost=0.026, bust_inward=0.041, cleave_depth=0.015, z_scale=1.0, waist_tuck=0.07):
    """Load Backup_AvatarSample_A.vrm, strip default clothes, orient -Y, bake A-pose, sculpt bust/cleavage, and set PBR skin/eyes."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=VRM_PATH)

    for name in ("Icosphere", "Hairs", "secondary", "Hair001"):
        obj = bpy.data.objects.get(name)
        if obj:
            bpy.data.objects.remove(obj, do_unlink=True)

    arm = bpy.data.objects["Armature"]
    body = bpy.data.objects["Body"]
    face = bpy.data.objects["Face"]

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

    arm.rotation_mode = "XYZ"
    arm.rotation_euler = (0.0, 0.0, math.pi)
    arm.scale = (1.0, 1.0, z_scale)
    bpy.context.view_layer.update()
    min_z = min((body.matrix_world @ v.co).z for v in body.data.vertices)
    arm.location = (0.0, 0.0, 0.058 - min_z)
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

    # Bake A-pose (58 deg)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    for bname, ang in [("J_Bip_L_UpperArm", 58.0), ("J_Bip_R_UpperArm", -58.0)]:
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

    arm_mod = next((m for m in body.modifiers if m.type == "ARMATURE"), None)
    if arm_mod:
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.modifier_apply(modifier=arm_mod.name)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="POSE")
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    arm_mod = body.modifiers.new("Armature", "ARMATURE")
    arm_mod.object = arm

    # Measure left/right foot X centers before tucking so shoes fit 100% cleanly!
    foot_centers = {}
    for side_key, sign in [("L", 1.0), ("R", -1.0)]:
        fpts = [v.co for v in body.data.vertices if v.co.z < 0.115 and v.co.x * sign > 0.01]
        foot_centers[side_key] = sum(p.x for p in fpts) / len(fpts) if fpts else sign * 0.055

    # Sculpt bust, cleavage, waist, and tuck feet cleanly inside shoe volume
    for v in body.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        if 1.09 * z_scale <= z <= 1.24 * z_scale and abs(x) < 0.12 and y < 0.01:
            wz = math.exp(-((z - 1.158 * z_scale) / 0.046) ** 2)
            wx = math.exp(-((abs(x) - bust_inward) / 0.034) ** 2)
            wy = smoothstep(0.01, -0.04, y)
            v.co.y -= bust_boost * wz * wx * wy
            cleave = math.exp(-(x / 0.009) ** 2) * math.exp(-((z - 1.175 * z_scale) / 0.036) ** 2)
            v.co.y += cleave_depth * cleave * wy
        if 0.84 * z_scale <= z <= 1.03 * z_scale:
            w = math.sin(((z - 0.84 * z_scale) / (0.19 * z_scale)) * math.pi)
            v.co.x *= (1.0 - waist_tuck * w)
            v.co.y *= (1.0 - waist_tuck * w)
        # Tuck bare foot vertices cleanly around each foot's own centerline so zero foot pokes out of pump!
        if z < 0.105:
            fc = foot_centers["L"] if x > 0 else foot_centers["R"]
            v.co.x = fc + (x - fc) * 0.72
            if y < 0.02:
                v.co.y = -0.01 + (y + 0.01) * 0.82
            v.co.z = 0.058 + (z - 0.058) * 0.78

    col_body = get_or_create_collection("Body")
    col_head = get_or_create_collection("Head_Face")
    col_hair = get_or_create_collection("Hair")
    col_outfit = get_or_create_collection("Outfit")
    col_shoes = get_or_create_collection("Shoes")
    col_acc = get_or_create_collection("Accessories")

    arm.name = f"{prefix}_Armature"
    body.name = f"{prefix}_Body"
    face.name = f"{prefix}_Head_Face"
    link_obj_to_collection(arm, col_body)
    link_obj_to_collection(body, col_body)
    link_obj_to_collection(face, col_head)

    skin_mat = make_pbr_mat(f"MAT_{prefix}_Skin", skin_srgb, roughness=0.48, specular=0.32, sss=0.14, ao_dark=skin_ao_srgb)
    for i, m in enumerate(body.data.materials):
        if m and "Body_00_SKIN" in m.name:
            body.data.materials[i] = skin_mat

    for m in face.data.materials:
        if not m:
            continue
        if "Face_00_SKIN" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=skin_srgb, roughness=0.48, specular=0.30, sss=0.14)
        elif "EyeIris" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=iris_srgb, roughness=0.35, specular=0.12, emit_strength=0.18)
        elif "EyeWhite" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(0.98, 0.97, 0.96), roughness=0.40, specular=0.10, emit_strength=0.20)
        elif "EyeHighlight" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=(1.0, 1.0, 1.0), roughness=0.05, specular=0.5, emit_strength=0.85, use_alpha=True)
        elif "EyeExtra" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=brow_srgb, roughness=0.40, specular=0.15, use_alpha=True)
        elif "FaceBrow" in m.name or "FaceEyelash" in m.name or "FaceEyeline" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=brow_srgb, roughness=0.45, specular=0.15, use_alpha=True)
        elif "FaceMouth" in m.name:
            convert_vrm_mat_to_pbr(m, srgb_tint=lip_srgb, roughness=0.38, specular=0.25, use_alpha=True)

    return arm, body, face, foot_centers, {
        "Body": col_body, "Head_Face": col_head, "Hair": col_hair,
        "Outfit": col_outfit, "Shoes": col_shoes, "Accessories": col_acc,
    }


def build_fitted_heels(body_obj, arm, col_shoes, prefix, shoe_mat, foot_centers, ankle_strap=False):
    """Build pointed-toe stiletto pumps centered on the exact measured foot centers (zero foot clipping)."""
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

        # Stiletto heel post down to Z=0.000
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

        if ankle_strap:
            # Sleek ankle strap ring around Z=0.125..0.133
            st_segs = 16
            r_bot = [bm.verts.new((xc + math.sin((2*math.pi*k)/st_segs)*0.033, 0.036 - math.cos((2*math.pi*k)/st_segs)*0.035, 0.124)) for k in range(st_segs)]
            r_top = [bm.verts.new((xc + math.sin((2*math.pi*k)/st_segs)*0.033, 0.036 - math.cos((2*math.pi*k)/st_segs)*0.035, 0.132)) for k in range(st_segs)]
            for k in range(st_segs):
                k2 = (k + 1) % st_segs
                bm.faces.new((r_bot[k], r_bot[k2], r_top[k2], r_top[k]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(f"{prefix}_Shoes_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(f"{prefix}_Shoes", mesh)
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.materials.append(shoe_mat)
    link_obj_to_collection(obj, col_shoes)
    transfer_weights_and_bind(obj, body_obj, arm)
    return obj


def build_hair_from_strands(col_hair, arm, prefix, hair_mat, strands, cap_z_min=1.39, res_u=5):
    """Build scalp cap + crescent NURBS strands joined into <prefix>_Hair."""
    bm = bmesh.new()
    uv_layer = bm.loops.layers.uv.new("UVMap")
    segs = 30
    cap_profile = [
        (cap_z_min, -0.008, 0.056, 0.056),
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
    c_bot = bm.verts.new((0.0, -0.008, cap_z_min - 0.005))
    for k in range(0, segs, 2):
        bm.faces.new((cap_rings[0][(k + 2) % segs], cap_rings[0][(k + 1) % segs], cap_rings[0][k], c_bot))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    cap_mesh = bpy.data.meshes.new(f"{prefix}_Hair_Cap_Mesh")
    bm.to_mesh(cap_mesh)
    bm.free()
    cap_obj = bpy.data.objects.new(f"{prefix}_Hair_Cap", cap_mesh)
    cap_obj.data.materials.append(hair_mat)
    bpy.context.collection.objects.link(cap_obj)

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

    cd = bpy.data.curves.new(f"{prefix}_Hair_Curve", type="CURVE")
    cd.dimensions = "3D"
    cd.bevel_mode = "OBJECT"
    cd.bevel_object = prof_obj
    cd.use_fill_caps = True
    cd.resolution_u = res_u

    for pts, scales, tilt_deg in strands:
        sp = cd.splines.new("NURBS")
        sp.points.add(len(pts) - 1)
        for i, (pt, sc) in enumerate(zip(pts, scales)):
            sp.points[i].co = (pt[0], pt[1], pt[2], 1.0)
            sp.points[i].radius = sc
            sp.points[i].tilt = math.radians(tilt_deg)
        sp.use_endpoint_u = True
        sp.order_u = min(4, len(pts))

    strands_obj = bpy.data.objects.new(f"{prefix}_Hair", cd)
    bpy.context.collection.objects.link(strands_obj)
    bpy.ops.object.select_all(action="DESELECT")
    strands_obj.select_set(True)
    bpy.context.view_layer.objects.active = strands_obj
    bpy.ops.object.convert(target="MESH")
    bpy.data.objects.remove(prof_obj, do_unlink=True)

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


def setup_agx_cabaret_render_and_export(blend_path, glb_path, front_render_path):
    os.makedirs(os.path.dirname(blend_path), exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    os.makedirs(os.path.dirname(glb_path), exist_ok=True)
    bpy.ops.export_scene.gltf(filepath=glb_path, export_format="GLB", use_selection=False, export_apply=True)

    depsgraph = bpy.context.evaluated_depsgraph_get()
    total_tris = 0
    for obj in bpy.data.objects:
        if obj.type == "MESH":
            eo = obj.evaluated_get(depsgraph)
            m = eo.to_mesh()
            total_tris += sum(len(p.vertices) - 2 for p in m.polygons)
            eo.to_mesh_clear()

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 760
    scene.render.resolution_y = 980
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
    cam_d.lens = 50
    cam = bpy.data.objects.new("Cam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam
    cam.location = Vector((0.0, -2.50, 0.88))
    cam.rotation_euler = (Vector((0.0, 0.0, 0.84)) - cam.location).to_track_quat("-Z", "Y").to_euler()

    os.makedirs(os.path.dirname(front_render_path), exist_ok=True)
    scene.render.filepath = front_render_path
    bpy.ops.render.render(write_still=True)
    return total_tris
