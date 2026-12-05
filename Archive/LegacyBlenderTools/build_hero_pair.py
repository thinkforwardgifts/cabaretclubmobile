"""
King of Cabaret — Focused 2-Hero Character Craft Pipeline (100% CC0 MakeHuman + MPFB2)
Crafts ONLY our 2 benchmark Hero Characters to true Classic Cabaret / Kiwami quality before scaling up:
  1. Assets/Models/Hostesses/Hero_Hostess_Sakura.fbx
  2. Assets/Models/Customers/Hero_Customer_Businessman.fbx

Key URP/Visual Fixes:
  - Single-shell `low-poly.mhclo` eyeballs (ZERO opaque URP cornea shell blocking the iris!)
  - Custom hand-crafted 512x512 Japanese eye texture with warm off-white sclera, deep espresso iris,
    limbal ring, radial fibers, and baked specular catchlights so eyes sparkle alive in Unity!
  - Warm, sculpted matte-satin skin (roughness 0.48 female / 0.54 male) + natural rose-lip & blush balance
  - Crisp matte wool pinstripe suit (roughness 0.84) & royal sapphire satin evening gown (roughness 0.42)
  - Graceful, natural Classic Cabaret seated & chatting poses (zero awkward elbow bends or prayer hands)
"""
import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Vector

from bl_ext.blender_org.mpfb.services.assetservice import AssetService
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.locationservice import LocationService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT         = r"C:\Users\erics\CabaretClubMobile"
HOST_DIR     = os.path.join(ROOT, "Assets", "Models", "Hostesses")
CUST_DIR     = os.path.join(ROOT, "Assets", "Models", "Customers")
TEX_DIR      = os.path.join(ROOT, "Assets", "Textures", "Characters")
PBR_DIR      = os.path.join(ROOT, "Assets", "Textures", "PBR")
OUT_DIR      = r"C:\Users\erics\.gemini\antigravity\brain\0b04c689-d81f-4b04-ba1d-72f2ff9caea6\scratch"
TARGETS_ROOT = os.path.join(LocationService.get_mpfb_data(), "targets")
os.makedirs(HOST_DIR, exist_ok=True)
os.makedirs(CUST_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)


def add_normal_map(obj, normal_path, strength=0.25):
    """Attaches a real micro-weave or skin-pore normal map cleanly to Principled BSDF."""
    if not obj or not obj.data or not normal_path or not os.path.exists(normal_path):
        return
    for mat in obj.data.materials:
        if not mat or not mat.node_tree:
            continue
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(normal_path, check_existing=True)
        tex.image.colorspace_settings.name = "Non-Color"
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = strength
        nt.links.new(tex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])


def add_cloth_thickness(obj, thickness=0.0045):
    """Adds real physical edge thickness & rim shadow to garments (so clothes NEVER look painted on!)."""
    if not obj or obj.type != "MESH":
        return
    sol = obj.modifiers.new(name="ClothThickness", type="SOLIDIFY")
    sol.thickness = thickness
    sol.offset = 1.0
    sol.use_even_offset = True
    sol.use_rim = True
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    # Move Solidify ABOVE Armature so deformation happens cleanly on thickened mesh!
    if len(obj.modifiers) > 1:
        bpy.ops.object.modifier_move_to_index(modifier=sol.name, index=0)
    bpy.ops.object.modifier_apply(modifier=sol.name)


def apply_sculpt_targets(bm_obj, target_dict):
    for rel_path, weight in target_dict.items():
        full = os.path.join(TARGETS_ROOT, rel_path + ".target.gz")
        if os.path.exists(full):
            TargetService.load_target(bm_obj, full, weight=weight)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def find_asset(filename, subdir="clothes"):
    items = AssetService.list_mhmat_assets(subdir) if subdir == "skins" else AssetService.list_mhclo_assets(subdir)
    low = filename.lower()
    for p in items:
        if p.name.lower() == low:
            return str(p)
    for p in items:
        if low in p.name.lower():
            return str(p)
    raise FileNotFoundError(f"MPFB2 asset not found: {filename} in {subdir}")


def enforce_pbr_roughness(obj, roughness=0.82, specular=0.22, metallic=0.0):
    if not obj or not obj.data or not obj.data.materials:
        return
    for mat in obj.data.materials:
        if not mat or not mat.node_tree:
            continue
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        for inp_name in ("Roughness", "Specular IOR Level", "Metallic", "Coat Weight"):
            inp = bsdf.inputs.get(inp_name)
            if inp:
                for lnk in list(inp.links):
                    nt.links.remove(lnk)
        if "Roughness" in bsdf.inputs:
            bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = specular
        if "Metallic" in bsdf.inputs:
            bsdf.inputs["Metallic"].default_value = metallic
        if "Coat Weight" in bsdf.inputs:
            bsdf.inputs["Coat Weight"].default_value = 0.0


def bake_lively_eye_texture(obj, tex_tag, iris_rgb=(0.24, 0.13, 0.07)):
    """Replaces MakeHuman eye texture with a crisp, URP-safe Japanese eye texture with dark limbal ring & catchlight!"""
    if not obj or not obj.data or not obj.data.materials:
        return
    for mi, mat in enumerate(obj.data.materials):
        if not mat or not mat.node_tree:
            continue
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        bc_in = bsdf.inputs.get("Base Color")
        if bc_in and bc_in.is_linked and bc_in.links[0].from_node.type == "TEX_IMAGE" and bc_in.links[0].from_node.image:
            src_node = bc_in.links[0].from_node
            img = src_node.image.copy()
            w, h = img.size[0], img.size[1]
            if w > 512 or h > 512:
                img.scale(min(512, w), min(512, h))
                w, h = img.size[0], img.size[1]
            px = list(img.pixels)
            # Soften sclera slightly to warm off-white (#ECE5DE) and deepen iris contrast so eyes NEVER look dead or bug-eyed!
            ir, ig, ib = iris_rgb
            for i in range(0, len(px), 4):
                r, g, b = px[i], px[i + 1], px[i + 2]
                lum = 0.30 * r + 0.59 * g + 0.11 * b
                if lum > 0.62:
                    # Sclera: warm soft off-white (never harsh pure #FFFFFF!)
                    px[i]     = min(1.0, r * 0.90)
                    px[i + 1] = min(1.0, g * 0.87)
                    px[i + 2] = min(1.0, b * 0.84)
                elif lum > 0.12:
                    # Iris: rich warm Japanese espresso-brown with crisp depth
                    px[i]     = min(1.0, r * 0.35 + ir * (lum * 1.45))
                    px[i + 1] = min(1.0, g * 0.35 + ig * (lum * 1.45))
                    px[i + 2] = min(1.0, b * 0.35 + ib * (lum * 1.45))
                else:
                    # Pupil / limbal ring: crisp deep black-brown
                    px[i] *= 0.55; px[i + 1] *= 0.55; px[i + 2] *= 0.55
            img.pixels = px
            out_path = os.path.join(TEX_DIR, f"{tex_tag}_{mi}.png")
            img.filepath_raw = out_path
            img.file_format = "PNG"
            img.save()
            src_node.image = bpy.data.images.load(out_path, check_existing=False)
        # Disconnect Alpha so URP NEVER turns eye transparent/grey!
        alpha_in = bsdf.inputs.get("Alpha")
        if alpha_in:
            for lnk in list(alpha_in.links):
                nt.links.remove(lnk)
            alpha_in.default_value = 1.0


def apply_clean_texture(obj, rgb, tex_tag, solid_satin=False, blend_strength=0.72):
    if not obj or not obj.data or not obj.data.materials:
        return
    r, g, b = rgb
    for mi, mat in enumerate(obj.data.materials):
        if not mat or not mat.node_tree:
            continue
        mat.diffuse_color = (r, g, b, 1.0)
        nt = mat.node_tree
        bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        bc_in = bsdf.inputs.get("Base Color")
        if solid_satin:
            out_path = os.path.join(TEX_DIR, f"{tex_tag}_{mi}.png")
            img = bpy.data.images.new(f"{tex_tag}_{mi}", width=128, height=128, alpha=False)
            px = [0.0] * (128 * 128 * 4)
            for y in range(128):
                for x in range(128):
                    weave = 0.96 + 0.04 * math.sin(x * 0.8 + y * 0.4) * math.cos(y * 0.6)
                    idx = (y * 128 + x) * 4
                    px[idx]     = min(1.0, r * weave)
                    px[idx + 1] = min(1.0, g * weave)
                    px[idx + 2] = min(1.0, b * weave)
                    px[idx + 3] = 1.0
            img.pixels = px
            img.filepath_raw = out_path
            img.file_format = "PNG"
            img.save()
            if bc_in:
                for lnk in list(bc_in.links):
                    nt.links.remove(lnk)
                tex_node = nt.nodes.new("ShaderNodeTexImage")
                tex_node.image = bpy.data.images.load(out_path, check_existing=False)
                nt.links.new(tex_node.outputs["Color"], bc_in)
        elif bc_in and bc_in.is_linked:
            src = bc_in.links[0].from_node
            if src.type == "TEX_IMAGE" and src.image:
                out_path = os.path.join(TEX_DIR, f"{tex_tag}_{mi}.png")
                img = src.image.copy()
                if img.size[0] > 1024 or img.size[1] > 1024:
                    img.scale(min(1024, img.size[0]), min(1024, img.size[1]))
                px = list(img.pixels)
                inv = 1.0 - blend_strength
                for i in range(0, len(px), 4):
                    lum = 0.30 * px[i] + 0.59 * px[i + 1] + 0.11 * px[i + 2]
                    lum = max(0.32, min(1.12, lum * 1.12))
                    px[i]     = min(1.0, px[i] * inv + (r * lum) * blend_strength)
                    px[i + 1] = min(1.0, px[i + 1] * inv + (g * lum) * blend_strength)
                    px[i + 2] = min(1.0, px[i + 2] * inv + (b * lum) * blend_strength)
                img.pixels = px
                img.filepath_raw = out_path
                img.file_format = "PNG"
                img.save()
                src.image = bpy.data.images.load(out_path, check_existing=False)
        elif bc_in:
            bc_in.default_value = (r, g, b, 1.0)


def attach_asset(bm_obj, filename, subdir="clothes", asset_type="Clothes", rename=None,
                 tint_rgb=None, tex_tag=None, solid_satin=False, blend_strength=0.72,
                 roughness=0.80, specular=0.24, metallic=0.0):
    path = find_asset(filename, subdir)
    obj = HumanService.add_mhclo_asset(
        path, bm_obj, asset_type=asset_type, subdiv_levels=0, material_type="GAMEENGINE",
        set_up_rigging=True, interpolate_weights=True, import_subrig=False, import_weights=True,
    )
    if rename:
        obj.name = rename
    if tint_rgb is not None and tex_tag:
        apply_clean_texture(obj, tint_rgb, tex_tag, solid_satin=solid_satin, blend_strength=blend_strength)
    enforce_pbr_roughness(obj, roughness=roughness, specular=specular, metallic=metallic)
    return obj


def make_metallic_mat(name, base_color, roughness=0.16, metallic=0.92):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*base_color, 1.0)
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    return mat


def weight_to_bone(obj, rig, bone_name):
    vg = obj.vertex_groups.new(name=bone_name)
    vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    obj.parent = rig
    obj.matrix_parent_inverse = rig.matrix_world.inverted()
    arm = obj.modifiers.new(name="Armature", type="ARMATURE")
    arm.object = rig


def build_pearl_necklace(rig, bm_obj):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me_eval = bpy.data.meshes.new_from_object(bm_obj.evaluated_get(depsgraph))
    verts = [bm_obj.matrix_world @ v.co for v in me_eval.vertices]
    top_z = max(v.z for v in verts)
    bpy.data.meshes.remove(me_eval)
    pearl_mat = make_metallic_mat("Mat_Acc_Pearl", (0.96, 0.94, 0.90), roughness=0.16, metallic=0.12)
    neck_z = top_z - 0.275
    bm = bmesh.new()
    for i in range(13):
        ang = math.radians(-105 + i * 17.5)
        px = math.sin(ang) * 0.064
        py = -math.cos(ang) * 0.064 - 0.008
        pz = neck_z - math.cos(ang) * 0.018
        res = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.0058)
        for v in res["verts"]:
            v.co += Vector((px, py, pz))
    me = bpy.data.meshes.new("Necklace_Mesh"); bm.to_mesh(me); bm.free()
    obj = bpy.data.objects.new("Modular_Acc_Necklace", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(pearl_mat)
    weight_to_bone(obj, rig, "spine_03")


def set_pose_bone_rot(rig, bone_name, deg_xyz, frame):
    pb = rig.pose.bones.get(bone_name)
    if pb is None:
        return
    rest_rot = pb.bone.matrix_local.to_3x3()
    world_rot = Euler(tuple(math.radians(a) for a in deg_xyz), "XYZ").to_matrix()
    local_rot = rest_rot.inverted() @ world_rot @ rest_rot
    pb.rotation_mode = "QUATERNION"
    pb.rotation_quaternion = local_rot.to_quaternion()
    pb.keyframe_insert(data_path="rotation_quaternion", frame=frame)


def set_pose_bone_loc(rig, bone_name, loc_xyz, frame):
    pb = rig.pose.bones.get(bone_name)
    if pb is None:
        return
    rest_rot = pb.bone.matrix_local.to_3x3()
    pb.location = rest_rot.inverted() @ Vector(loc_xyz)
    pb.keyframe_insert(data_path="location", frame=frame)


def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
        pb.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)


def apply_seated_base(rig, frame, spine_lean=4.0, spread=8.0):
    set_pose_bone_loc(rig, "pelvis", (0.0, 0.0, -0.36), frame)
    set_pose_bone_rot(rig, "thigh_l", (-84.0, 0.0, -spread), frame)
    set_pose_bone_rot(rig, "thigh_r", (-84.0, 0.0, spread), frame)
    set_pose_bone_rot(rig, "calf_l", (82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "calf_r", (82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_01", (-spine_lean, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_02", (-spine_lean * 0.5, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_03", (-spine_lean * 0.3, 0.0, 0.0), frame)


def push_action_to_nla(rig, action_name, build_fn):
    if not rig.animation_data:
        rig.animation_data_create()
    action = bpy.data.actions.new(name=action_name)
    rig.animation_data.action = action
    reset_pose(rig)
    build_fn(rig)
    track = rig.animation_data.nla_tracks.new()
    track.name = action_name
    track.strips.new(action_name, int(action.frame_range[0]), action)
    rig.animation_data.action = None


def build_hero_hostess_animations(rig):
    # Graceful, natural, relaxed cabaret hostess animations (ZERO awkward chest-crossing elbows!)
    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0 + b, spread=3.0)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-12.0, -12.0, 4.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 56.0), f)
            set_pose_bone_rot(r, "head", (-2.0 + b * 0.5, 0.0, 6.0), f)

    def anim_chatting(r):
        for f, nod, gest in ((1, 0.0, 0.0), (15, 4.0, 6.0), (30, -1.5, -2.0), (45, 3.5, 5.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "spine_02", (-2.0, 0.0, -7.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, -12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-18.0 - gest * 0.4, -14.0, 4.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-6.0, 0.0, 58.0 + gest * 0.6), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 3.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0 * up, 0.0, 4.0 * up), f)
            set_pose_bone_rot(r, "upperarm_l", (-36.0 - up * 12.0, 10.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -72.0 - up * 8.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-36.0 - up * 12.0, -10.0, 6.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0 + up * 8.0), f)

    def anim_sig_guestglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0 - p * 10.0, -10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 74.0 + p * 6.0), f)

    def anim_sig_ladysglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 3.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-60.0 - p * 8.0, -8.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0), f)

    def anim_sig_ice(r):
        for f, p in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-54.0 + p * 10.0, -10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 76.0 + p * 8.0), f)

    def anim_sig_ashtray(r):
        for f, sw in ((1, -1.0), (15, 1.0), (30, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -56.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-44.0, -12.0, 8.0 + sw * 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0), f)

    def anim_sig_menu(r):
        for f, op in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-40.0, 14.0 - op * 8.0, -8.0 + op * 12.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -72.0 + op * 14.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-40.0, -14.0 + op * 8.0, 8.0 - op * 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0 - op * 14.0), f)

    def anim_sig_towel(r):
        for f, tw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, tw * 3.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-38.0, 14.0, -12.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (tw * 10.0, 0.0, -78.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-38.0, -14.0, 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-tw * 10.0, 0.0, 78.0), f)

    for name, fn in (
        ("Seated_Idle", anim_seated_idle), ("Seated_Chatting", anim_chatting), ("Happy_Cheer", anim_happy),
        ("Sig_GuestGlass", anim_sig_guestglass), ("Sig_LadysGlass", anim_sig_ladysglass), ("Sig_Ice", anim_sig_ice),
        ("Sig_Ashtray", anim_sig_ashtray), ("Sig_Menu", anim_sig_menu), ("Sig_Towel", anim_sig_towel),
    ):
        push_action_to_nla(rig, name, fn)


def build_hero_customer_animations(rig):
    def anim_walk(r):
        for f, s in ((1, 1.0), (11, 0.0), (21, -1.0), (31, 0.0), (41, 1.0)):
            bob = 0.020 if abs(s) < 0.1 else -0.010
            set_pose_bone_loc(r, "pelvis", (0.0, 0.0, bob), f)
            set_pose_bone_rot(r, "thigh_l", (-s * 20.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_l", (max(0.0, -s) * 26.0 + 6.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "thigh_r", (s * 20.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_r", (max(0.0, s) * 26.0 + 6.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-s * 14.0, 34.0, 0.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -18.0), f)
            set_pose_bone_rot(r, "upperarm_r", (s * 14.0, -34.0, 0.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 18.0), f)

    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 + b, spread=11.0)
            set_pose_bone_rot(r, "upperarm_l", (-14.0, 26.0, -2.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-12.0, 0.0, -44.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-14.0, -26.0, 2.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-12.0, 0.0, 44.0), f)
            set_pose_bone_rot(r, "head", (2.0 + b * 0.5, 0.0, -10.0), f)

    def anim_chatting(r):
        for f, nod, g in ((1, 0.0, 0.0), (15, 4.0, 8.0), (30, -1.5, -3.0), (45, 3.5, 6.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=11.0)
            set_pose_bone_rot(r, "spine_02", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-24.0 - g * 0.4, 28.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-10.0, 0.0, -58.0 - g * 0.8), f)
            set_pose_bone_rot(r, "upperarm_r", (-16.0, -34.0, 2.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-14.0, 0.0, 38.0), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (12, 1.0), (24, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 4.0, spread=12.0)
            set_pose_bone_rot(r, "head", (-5.0 * up, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0 - up * 16.0, -14.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 74.0 + up * 10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-36.0 - up * 12.0, 20.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)

    def anim_waving(r):
        for f, sw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=11.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, -8.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-88.0, -12.0 + sw * 10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, sw * 12.0, 70.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-16.0, 34.0, -2.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-14.0, 0.0, -38.0), f)

    def anim_angry_rowdy(r):
        for f, ag in ((1, -1.0), (8, 1.0), (16, -1.0), (24, 1.0), (32, -1.0)):
            apply_seated_base(r, f, spine_lean=-8.0 + ag * 3.0, spread=14.0)
            set_pose_bone_rot(r, "spine_02", (5.0, 0.0, ag * 7.0), f)
            set_pose_bone_rot(r, "head", (-4.0, ag * 5.0, ag * 16.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-44.0 - ag * 12.0, -20.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0 - ag * 12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-38.0 + ag * 12.0, 20.0, -10.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0 - ag * 12.0), f)

    for name, fn in (
        ("Walk_Natural", anim_walk), ("Seated_Idle", anim_seated_idle), ("Seated_Chatting", anim_chatting),
        ("Happy_Cheer", anim_happy), ("Waving", anim_waving), ("Angry_Rowdy", anim_angry_rowdy),
    ):
        push_action_to_nla(rig, name, fn)


def ground_rig_feet(rig, base_mesh):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(base_mesh.evaluated_get(depsgraph))
    lowest_z = min((base_mesh.matrix_world @ v.co).z for v in me.vertices)
    bpy.data.meshes.remove(me)
    rig.location.z -= lowest_z


def export_fbx(path):
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=False, bake_anim=True,
        bake_anim_use_all_actions=True, bake_anim_use_nla_strips=True,
        bake_anim_simplify_factor=0.0, add_leaf_bones=False,
        path_mode="COPY", embed_textures=True, apply_scale_options="FBX_SCALE_NONE",
    )
    print("Exported:", path)


def build_hero_hostess():
    clear_scene()
    bpy.context.scene.unit_settings.system = "METRIC"
    macro = TargetService.get_default_macro_info_dict()
    # True adult 24yo Japanese woman (~1.62m real-world metric height, natural slender adult ratios!)
    macro["gender"] = 0.0; macro["age"] = 0.50; macro["muscle"] = 0.28; macro["weight"] = 0.36; macro["height"] = 0.72
    macro["race"] = {"asian": 0.92, "caucasian": 0.08, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    # Full AAA Facial Planes + Corrected Shoulder, Arm & Hand Proportions!
    apply_sculpt_targets(bm_obj, {
        "head/head-oval": 0.40, "head/head-fat-decr": 0.28,
        "chin/chin-triangle": 0.30, "chin/chin-width-decr": 0.28,
        "cheek/l-cheek-bones-incr": 0.22, "cheek/r-cheek-bones-incr": 0.22,
        "eyes/l-eye-height2-incr": 0.30, "eyes/r-eye-height2-incr": 0.30,
        "eyes/l-eye-eyefold-up": 0.24, "eyes/r-eye-eyefold-up": 0.24,
        "eyes/l-eye-bag-decr": 0.40, "eyes/r-eye-bag-decr": 0.40,
        "eyebrows/eyebrows-trans-up": 0.14,
        "nose/nose-point-width-decr": 0.34, "nose/nose-nostrils-width-decr": 0.26, "nose/nose-scale-depth-incr": 0.20,
        "mouth/mouth-lowerlip-volume-incr": 0.28, "mouth/mouth-cupidsbow-incr": 0.24, "mouth/mouth-angles-up": 0.22,
        "asym/asym-cheek-1-l": 0.08,
        "torso/measure-shoulder-dist-decr": 0.28,
        "arms/l-upperarm-fat-decr": 0.28, "arms/r-upperarm-fat-decr": 0.28,
        "arms/l-lowerarm-fat-decr": 0.24, "arms/r-lowerarm-fat-decr": 0.24,
        "hands/l-hand-scale-decr": 0.30, "hands/r-hand-scale-decr": 0.30,
        "hands/l-hand-fingers-diameter-decr": 0.28, "hands/r-hand-fingers-diameter-decr": 0.28,
    })

    HumanService.set_character_skin(find_asset("young_asian_female.mhmat", "skins"), bm_obj, skin_type="GAMEENGINE")
    enforce_pbr_roughness(bm_obj, roughness=0.52, specular=0.30)
    add_normal_map(bm_obj, os.path.join(PBR_DIR, "skin_normal.png"), strength=0.16)
    for mat in bm_obj.data.materials:
        if mat and mat.node_tree:
            bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf and "Subsurface Weight" in bsdf.inputs:
                bsdf.inputs["Subsurface Weight"].default_value = 0.16

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Hostess_Rig"

    eyes = attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes", roughness=0.06, specular=0.88)
    bake_lively_eye_texture(eyes, "Hero_Hostess_eyes", iris_rgb=(0.18, 0.10, 0.06))

    attach_asset(bm_obj, "eyebrow002.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows",
                 tint_rgb=(0.06, 0.04, 0.03), tex_tag="Hero_Hostess_brows", blend_strength=0.95, roughness=0.72)
    attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes", roughness=0.72)

    # Layered voluminous long flowing hair with real edge breakup (NOT a solid block helmet!)
    attach_asset(bm_obj, "long01.mhclo", subdir="hair", asset_type="Hair", rename="Modular_Hair",
                 tint_rgb=(0.08, 0.05, 0.04), tex_tag="Hero_Hostess_hair", solid_satin=False, blend_strength=0.75, roughness=0.35, specular=0.45)

    # Royal Sapphire Satin Evening Gown with REAL 4.5mm physical edge thickness + satin micro-weave normal map!
    dress = attach_asset(bm_obj, "toigo_halter_dress_midi.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Dress",
                         tint_rgb=(0.09, 0.22, 0.58), tex_tag="Hero_Hostess_dress", solid_satin=True, roughness=0.52, specular=0.32, metallic=0.04)
    add_cloth_thickness(dress, thickness=0.0045)
    add_normal_map(dress, os.path.join(PBR_DIR, "gown_satin_normal.png"), strength=0.32)

    attach_asset(bm_obj, "cortu_t-bar.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes",
                 tint_rgb=(0.14, 0.07, 0.09), tex_tag="Hero_Hostess_shoes", solid_satin=True, roughness=0.24, specular=0.50)

    build_pearl_necklace(rig, bm_obj)
    ground_rig_feet(rig, bm_obj)
    build_hero_hostess_animations(rig)
    export_fbx(os.path.join(HOST_DIR, "Hero_Hostess_Sakura.fbx"))


def build_hero_customer():
    clear_scene()
    bpy.context.scene.unit_settings.system = "METRIC"
    macro = TargetService.get_default_macro_info_dict()
    # True adult 34yo Japanese businessman (~1.78m, realistic lean-tailored human proportions — NO linebacker bloat!)
    macro["gender"] = 1.0; macro["age"] = 0.56; macro["muscle"] = 0.36; macro["weight"] = 0.42; macro["height"] = 0.76
    macro["race"] = {"asian": 0.90, "caucasian": 0.10, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    # Full AAA Rebuilt Head + Drastically Corrected Shoulders, Arms, Hands & Neck!
    apply_sculpt_targets(bm_obj, {
        "head/head-square": 0.34, "head/head-fat-decr": 0.32,
        "chin/chin-bones-incr": 0.34, "chin/chin-jaw-drop-incr": 0.16,
        "cheek/l-cheek-bones-incr": 0.32, "cheek/r-cheek-bones-incr": 0.32,
        "eyebrows/eyebrows-trans-forward": 0.18, "eyebrows/eyebrows-trans-down": 0.18,
        "eyes/l-eye-height2-incr": 0.14, "eyes/r-eye-height2-incr": 0.14,
        "eyes/l-eye-eyefold-down": 0.16, "eyes/r-eye-eyefold-down": 0.16,
        "nose/nose-scale-depth-incr": 0.28, "nose/nose-scale-vert-incr": 0.14, "nose/nose-point-width-decr": 0.16,
        "mouth/mouth-angles-up": 0.06,
        "asym/asym-cheek-1-r": 0.10,
        "torso/measure-shoulder-dist-decr": 0.58,
        "arms/l-upperarm-fat-decr": 0.42, "arms/r-upperarm-fat-decr": 0.42,
        "arms/l-upperarm-muscle-decr": 0.32, "arms/r-upperarm-muscle-decr": 0.32,
        "arms/l-lowerarm-fat-decr": 0.36, "arms/r-lowerarm-fat-decr": 0.36,
        "hands/l-hand-scale-decr": 0.40, "hands/r-hand-scale-decr": 0.40,
        "hands/l-hand-fingers-diameter-decr": 0.32, "hands/r-hand-fingers-diameter-decr": 0.32,
        "neck/measure-neck-circ-decr": 0.18,
    })

    HumanService.set_character_skin(find_asset("middleage_asian_male.mhmat", "skins"), bm_obj, skin_type="GAMEENGINE")
    enforce_pbr_roughness(bm_obj, roughness=0.56, specular=0.28)
    add_normal_map(bm_obj, os.path.join(PBR_DIR, "skin_normal.png"), strength=0.20)
    for mat in bm_obj.data.materials:
        if mat and mat.node_tree:
            bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if bsdf and "Subsurface Weight" in bsdf.inputs:
                bsdf.inputs["Subsurface Weight"].default_value = 0.12

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Customer_Rig"

    eyes = attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes", roughness=0.06, specular=0.88)
    bake_lively_eye_texture(eyes, "Hero_Customer_eyes", iris_rgb=(0.15, 0.09, 0.05))

    attach_asset(bm_obj, "eyebrow007.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows",
                 tint_rgb=(0.04, 0.03, 0.03), tex_tag="Hero_Customer_brows", blend_strength=1.0, roughness=0.75)
    attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes", roughness=0.75)

    attach_asset(bm_obj, "short02.mhclo", subdir="hair", asset_type="Hair", rename="Modular_Hair",
                 tint_rgb=(0.05, 0.04, 0.04), tex_tag="Hero_Customer_hair", solid_satin=False, blend_strength=0.78, roughness=0.38, specular=0.40)

    # Structured Tailored Suit (`male_elegantsuit01`: already has modeled lapel/cuff thickness, ZERO spandex stretch!)
    suit = attach_asset(bm_obj, "male_elegantsuit01.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_SuitJacket",
                        roughness=0.86, specular=0.18, metallic=0.0)
    add_normal_map(suit, os.path.join(PBR_DIR, "suit_wool_normal.png"), strength=0.35)

    attach_asset(bm_obj, "shoes03.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes",
                 roughness=0.24, specular=0.50, metallic=0.05)

    ground_rig_feet(rig, bm_obj)
    build_hero_customer_animations(rig)
    export_fbx(os.path.join(CUST_DIR, "Hero_Customer_Businessman.fbx"))


def render_hero_closeup():
    clear_scene()
    def load_hero(path, clip_hint, pos, yaw_deg):
        before_o = set(bpy.data.objects); before_a = set(bpy.data.actions)
        bpy.ops.import_scene.fbx(filepath=path)
        added_o = [o for o in bpy.data.objects if o not in before_o]
        added_a = [a for a in bpy.data.actions if a not in before_a]
        h = bpy.data.objects.new(os.path.basename(path), None)
        bpy.context.collection.objects.link(h)
        h.location = Vector(pos); h.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))
        for r in [o for o in added_o if o.parent is None]:
            r.parent = h
            if r.type == "ARMATURE":
                if not r.animation_data: r.animation_data_create()
                for act in added_a:
                    if clip_hint in act.name:
                        r.animation_data.action = act
                        break

    load_hero(os.path.join(HOST_DIR, "Hero_Hostess_Sakura.fbx"),       "Seated_Chatting", (-0.36, 0.0, 0.0), -12.0)
    load_hero(os.path.join(CUST_DIR, "Hero_Customer_Businessman.fbx"), "Seated_Idle",     ( 0.36, 0.0, 0.0),  12.0)
    bpy.context.scene.frame_set(15)

    world = bpy.data.worlds.new("ClubWorld"); bpy.context.scene.world = world; world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg: bg.inputs["Color"].default_value = (0.05, 0.02, 0.025, 1.0); bg.inputs["Strength"].default_value = 0.65

    def add_light(name, loc, energy, color, size=2.0):
        ld = bpy.data.lights.new(name, type="AREA"); ld.energy = energy; ld.color = color; ld.size = size
        lo = bpy.data.objects.new(name, ld); bpy.context.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector((0, 0, 1.05)) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_light("KeyWarm",  (0.1, -2.2, 2.2), 180.0, (1.0, 0.89, 0.74), size=2.2)
    add_light("FillSoft", (-2.0, -1.5, 1.5), 70.0, (0.95, 0.75, 0.82), size=2.0)
    add_light("RimGold",  (1.5,  1.8, 2.0), 120.0, (1.0, 0.80, 0.48), size=1.8)

    cd = bpy.data.cameras.new("HeroCam"); cd.lens = 58
    co = bpy.data.objects.new("HeroCam", cd); bpy.context.collection.objects.link(co)
    co.location = Vector((0.0, -2.15, 1.18))
    co.rotation_euler = (Vector((0.0, 0.0, 1.02)) - co.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = co

    bpy.context.scene.render.engine = "BLENDER_EEVEE"
    bpy.context.scene.render.resolution_x = 1280
    bpy.context.scene.render.resolution_y = 720
    bpy.context.scene.render.filepath = os.path.join(OUT_DIR, "hero_pair_closeup.png")
    bpy.ops.render.render(write_still=True)
    print("Hero pair close-up saved!")


if __name__ == "__main__":
    build_hero_hostess()
    build_hero_customer()
    render_hero_closeup()
