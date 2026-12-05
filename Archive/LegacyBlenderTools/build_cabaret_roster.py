"""
King of Cabaret — Full Unified RGG Studio Character Replacement Pipeline (100% CC0 MakeHuman + MPFB2)
Implements every specification in `Classic Cabaret_unified_character_replacement_spec.md`:
  - 6 Platinum Hostesses (Hostess_P01_Sakura .. Hostess_P06_Ayaka)
  - 20 Male Customers    (Customer_01_YoungSalaryman .. Customer_20_OilBaronVIP)

Usage:
  blender --background --python Tools/build_cabaret_roster.py -- --hostesses
  blender --background --python Tools/build_cabaret_roster.py -- --customers-a   (01..10)
  blender --background --python Tools/build_cabaret_roster.py -- --customers-b   (11..20)
"""
import math
import os
import sys
import bpy
import bmesh
from mathutils import Euler, Vector

from bl_ext.blender_org.mpfb.services.assetservice import AssetService
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT     = r"C:\Users\erics\CabaretClubMobile"
HOST_DIR = os.path.join(ROOT, "Assets", "Models", "Hostesses")
CUST_DIR = os.path.join(ROOT, "Assets", "Models", "Customers")
TEX_DIR  = os.path.join(ROOT, "Assets", "Textures", "Characters")
os.makedirs(HOST_DIR, exist_ok=True)
os.makedirs(CUST_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)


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


def apply_clean_texture(obj, rgb, tex_tag, solid_satin=False, blend_strength=0.65):
    """Saves a clean 1K-capped tinted/satin PNG to disk so FBX embeds exact cabaret-spec colors without >50MB bloat."""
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
                 tint_rgb=None, tex_tag=None, solid_satin=False, blend_strength=0.75,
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


def make_metallic_mat(name, base_color, roughness=0.18, metallic=0.92):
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


def build_hostess_jewelry(rig, bm_obj, tiara=False, necklace=True, gold=False):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me_eval = bpy.data.meshes.new_from_object(bm_obj.evaluated_get(depsgraph))
    verts = [bm_obj.matrix_world @ v.co for v in me_eval.vertices]
    top_z = max(v.z for v in verts)
    bpy.data.meshes.remove(me_eval)

    gold_mat  = make_metallic_mat("Mat_Acc_Gold", (0.94, 0.78, 0.34), roughness=0.16, metallic=0.94)
    pearl_mat = make_metallic_mat("Mat_Acc_Pearl", (0.96, 0.94, 0.90), roughness=0.16, metallic=0.12)

    if necklace:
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
        me = bpy.data.meshes.new("Necklace_Mesh")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new("Modular_Acc_Necklace", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(gold_mat if gold else pearl_mat)
        weight_to_bone(obj, rig, "spine_03")

    if tiara:
        crown_z = top_z - 0.020
        bm = bmesh.new()
        for i in range(7):
            ang = math.radians(-54 + i * 18)
            px = math.sin(ang) * 0.078
            py = -math.cos(ang) * 0.076 + 0.006
            h_pk = 0.026 if i == 3 else (0.018 if i in (2, 4) else 0.011)
            res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.007, radius2=0.001, depth=h_pk)
            for v in res["verts"]:
                v.co += Vector((px, py, crown_z + h_pk * 0.5))
        me = bpy.data.meshes.new("Tiara_Mesh")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new("Modular_Acc_Tiara", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(gold_mat)
        weight_to_bone(obj, rig, "head")


# ── Pose & Animation Helpers ─────────────────────────────────────────────────────────────────────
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


def build_hostess_animations(rig):
    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0 + b, spread=3.0)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -60.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-12.0, -12.0, 4.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 60.0), f)
            set_pose_bone_rot(r, "head", (-2.0 + b * 0.6, 0.0, 5.0), f)

    def anim_chatting(r):
        for f, nod, gest in ((1, 0.0, 0.0), (15, 6.0, 12.0), (30, -2.0, -4.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=3.0)
            set_pose_bone_rot(r, "spine_02", (-3.0, 0.0, -8.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, -12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-14.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -62.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-26.0 - gest * 0.5, -10.0, 6.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 72.0 + gest), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 3.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-5.0 * up, 0.0, 4.0 * up), f)
            set_pose_bone_rot(r, "upperarm_l", (-48.0 - up * 16.0, 10.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -80.0 - up * 10.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0 - up * 16.0, -10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 80.0 + up * 10.0), f)

    def anim_sig_guestglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -60.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-62.0 - p * 12.0, -10.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 84.0 + p * 8.0), f)

    def anim_sig_ladysglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-4.0, 4.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -60.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-74.0 - p * 8.0, -8.0, 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 80.0), f)

    def anim_sig_ice(r):
        for f, p in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -60.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-68.0 + p * 12.0, -10.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 84.0 + p * 10.0), f)

    def anim_sig_ashtray(r):
        for f, sw in ((1, -1.0), (15, 1.0), (30, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 12.0, -4.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -60.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-52.0, -12.0, 10.0 + sw * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 78.0), f)

    def anim_sig_menu(r):
        for f, op in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-48.0, 14.0 - op * 8.0, -10.0 + op * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -82.0 + op * 16.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0, -14.0 + op * 8.0, 10.0 - op * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 82.0 - op * 16.0), f)

    def anim_sig_towel(r):
        for f, tw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.0)
            set_pose_bone_rot(r, "head", (-4.0, tw * 3.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-46.0, 14.0, -14.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (tw * 12.0, 0.0, -88.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-46.0, -14.0, 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-tw * 12.0, 0.0, 88.0), f)

    for name, fn in (
        ("Seated_Idle", anim_seated_idle), ("Seated_Chatting", anim_chatting), ("Happy_Cheer", anim_happy),
        ("Sig_GuestGlass", anim_sig_guestglass), ("Sig_LadysGlass", anim_sig_ladysglass), ("Sig_Ice", anim_sig_ice),
        ("Sig_Ashtray", anim_sig_ashtray), ("Sig_Menu", anim_sig_menu), ("Sig_Towel", anim_sig_towel),
    ):
        push_action_to_nla(rig, name, fn)


def build_customer_animations(rig):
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
        # True Classic Cabaret reference seated posture: palms resting naturally down on knees/thighs!
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 + b, spread=12.0)
            set_pose_bone_rot(r, "upperarm_l", (-16.0, 36.0, -2.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-16.0, 0.0, -36.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-16.0, -36.0, 2.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-16.0, 0.0, 36.0), f)
            set_pose_bone_rot(r, "head", (2.0 + b * 0.5, 0.0, -10.0), f)

    def anim_chatting(r):
        for f, nod, g in ((1, 0.0, 0.0), (15, 5.0, 10.0), (30, -2.0, -4.0), (45, 4.0, 8.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=11.0)
            set_pose_bone_rot(r, "spine_02", (-4.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-28.0 - g * 0.5, 28.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-8.0, 0.0, -66.0 - g), f)
            set_pose_bone_rot(r, "upperarm_r", (-16.0, -36.0, 2.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-16.0, 0.0, 36.0), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (12, 1.0), (24, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 4.0, spread=12.0)
            set_pose_bone_rot(r, "head", (-6.0 * up, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-58.0 - up * 18.0, -14.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 80.0 + up * 10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-42.0 - up * 12.0, 20.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -72.0), f)

    def anim_waving(r):
        for f, sw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=11.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, -8.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-92.0, -12.0 + sw * 10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, sw * 12.0, 74.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-16.0, 36.0, -2.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (-16.0, 0.0, -36.0), f)

    def anim_angry_rowdy(r):
        for f, ag in ((1, -1.0), (8, 1.0), (16, -1.0), (24, 1.0), (32, -1.0)):
            apply_seated_base(r, f, spine_lean=-8.0 + ag * 3.0, spread=14.0)
            set_pose_bone_rot(r, "spine_02", (5.0, 0.0, ag * 7.0), f)
            set_pose_bone_rot(r, "head", (-4.0, ag * 5.0, ag * 16.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-46.0 - ag * 14.0, -20.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 76.0 - ag * 14.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-40.0 + ag * 12.0, 20.0, -10.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -72.0 - ag * 12.0), f)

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


# ── 6 PLATINUM HOSTESSES (100% Matched to Specification) ─────────────────────────────────────────
PLATINUM_HOSTESSES = [
    # (filename, height, weight, hair_asset, hair_col, dress_asset, dress_col, dress_rough, dress_metal, tiara, necklace, gold_jewelry)
    ("Hostess_P01_Sakura.fbx", 0.46, 0.40, "long01.mhclo",                         (0.08, 0.06, 0.05), "toigo_halter_dress_midi.mhclo",      (0.10, 0.24, 0.64), 0.40, 0.06, False, True,  False),
    ("Hostess_P02_Reiko.fbx",  0.52, 0.42, "elvs_reverse_french_braid_bun.mhclo",  (0.06, 0.04, 0.04), "toigo_halter_dress_midi.mhclo",      (0.62, 0.07, 0.14), 0.62, 0.02, False, True,  True),
    ("Hostess_P03_Kaguya.fbx", 0.50, 0.40, "toigo_curled_under_bob_with_bangs.mhclo",(0.34, 0.22, 0.11),"toigo_halter_dress_midi.mhclo",      (0.84, 0.68, 0.36), 0.36, 0.18, True,  True,  True),
    ("Hostess_P04_Hinata.fbx", 0.43, 0.39, "toigo_inverted_bob_with_bangs.mhclo",    (0.32, 0.16, 0.08), "toigo_halter_dress_midi.mhclo",      (0.86, 0.42, 0.54), 0.48, 0.04, False, True,  True),
    ("Hostess_P05_Yuzuki.fbx", 0.51, 0.42, "bob01.mhclo",                          (0.14, 0.08, 0.06), "toigo_halter_dress_midi.mhclo",      (0.07, 0.40, 0.26), 0.40, 0.05, False, True,  False),
    ("Hostess_P06_Ayaka.fbx",  0.48, 0.40, "elvs_french_braid_variation.mhclo",    (0.05, 0.04, 0.05), "mindfront_kimono.mhclo",             (0.24, 0.10, 0.38), 0.38, 0.08, False, False, True),
]


def build_platinum_hostess(spec):
    fname, height, weight, hair_asset, hair_col, dress_asset, dress_col, d_rough, d_metal, tiara, necklace, gold_j = spec
    clear_scene()
    tag = os.path.splitext(fname)[0]
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 0.0; macro["age"] = 0.36; macro["muscle"] = 0.32; macro["weight"] = weight; macro["height"] = height
    macro["race"] = {"asian": 0.92, "caucasian": 0.08, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    HumanService.set_character_skin(find_asset("young_asian_female.mhmat", "skins"), bm_obj, skin_type="GAMEENGINE")
    enforce_pbr_roughness(bm_obj, roughness=0.48, specular=0.35)

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Hostess_Rig"

    # High-poly eyes (recessed iris + crisp wet catchlight, NEVER white bug-eyes!)
    attach_asset(bm_obj, "high-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes", roughness=0.06, specular=0.85)
    attach_asset(bm_obj, "eyebrow001.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows",
                 tint_rgb=hair_col, tex_tag=f"{tag}_brows", roughness=0.72)
    attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes", roughness=0.72)

    attach_asset(bm_obj, hair_asset, subdir="hair", asset_type="Hair", rename="Modular_Hair",
                 tint_rgb=hair_col, tex_tag=f"{tag}_hair", solid_satin=False, blend_strength=0.70, roughness=0.38, specular=0.45)

    attach_asset(bm_obj, dress_asset, subdir="clothes", asset_type="Clothes", rename="Modular_Dress",
                 tint_rgb=dress_col, tex_tag=f"{tag}_dress", solid_satin=True, roughness=d_rough, specular=0.38, metallic=d_metal)

    attach_asset(bm_obj, "cortu_t-bar.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes",
                 tint_rgb=(0.14, 0.07, 0.09), tex_tag=f"{tag}_shoes", solid_satin=True, roughness=0.24, specular=0.50)

    build_hostess_jewelry(rig, bm_obj, tiara=tiara, necklace=necklace, gold=gold_j)
    ground_rig_feet(rig, bm_obj)
    build_hostess_animations(rig)
    export_fbx(os.path.join(HOST_DIR, fname))


# ── 20 MALE CUSTOMERS (100% Matched to Specification) ────────────────────────────────────────────
# (filename, age, height, weight, muscle, race_asian, hair_asset, hair_col, suit_asset, suit_tint, glasses_asset, glasses_dark)
CUSTOMERS_20 = [
    # Tier A — Salarymen & Working-Class Regulars (01-08)
    ("Customer_01_YoungSalaryman.fbx",  0.34, 0.54, 0.44, 0.44, 0.90, "short01.mhclo",               (0.05, 0.04, 0.04), "male_elegantsuit01.mhclo",            (0.14, 0.19, 0.30), None, False),
    ("Customer_02_OverworkedClerk.fbx", 0.48, 0.50, 0.38, 0.32, 0.90, "cortu_short_messy_hair.mhclo",(0.08, 0.07, 0.07), "male_elegantsuit01.mhclo",            (0.32, 0.32, 0.34), None, False),
    ("Customer_03_SalesRep.fbx",        0.44, 0.58, 0.50, 0.54, 0.88, "short02.mhclo",               (0.06, 0.05, 0.04), "toigo_male_suit_tie_and_jacket.mhclo",None,               None, False),
    ("Customer_04_MiddleManager.fbx",   0.62, 0.52, 0.66, 0.46, 0.90, "short04.mhclo",               (0.26, 0.25, 0.25), "male_elegantsuit01.mhclo",            (0.20, 0.20, 0.22), "frankyaye_glasses_library_male.mhclo", False),
    ("Customer_05_NightShiftForeman.fbx",0.58,0.59, 0.68, 0.72, 0.90, "short03.mhclo",               (0.06, 0.05, 0.05), "male_casualsuit01.mhclo",             (0.28, 0.24, 0.18), None, False),
    ("Customer_06_TechFounder.fbx",     0.38, 0.60, 0.38, 0.42, 0.88, "cortu_short_messy_hair.mhclo",(0.09, 0.06, 0.05), "male_casualsuit01.mhclo",             (0.12, 0.16, 0.26), "kwnet_at_optical_glasses.mhclo", False),
    ("Customer_07_JuniorBanker.fbx",    0.42, 0.61, 0.48, 0.52, 0.88, "short01.mhclo",               (0.05, 0.04, 0.04), "toigo_male_suit_tie_and_jacket.mhclo",(0.16, 0.20, 0.28), None, False),
    ("Customer_08_DrunkRegular.fbx",    0.66, 0.49, 0.74, 0.40, 0.90, "short02.mhclo",               (0.30, 0.28, 0.26), "male_elegantsuit01.mhclo",            (0.40, 0.32, 0.24), None, False),

    # Tier B — Wealthy Businessmen, Creatives & Nightlife Spenders (09-14)
    ("Customer_09_FlashySpender.fbx",   0.50, 0.62, 0.54, 0.62, 0.88, "cortu_short_messy_hair.mhclo",(0.14, 0.08, 0.05), "toigo_male_suit_tie_and_jacket.mhclo",(0.36, 0.10, 0.18), None, False),
    ("Customer_10_NightlifePlayboy.fbx",0.46, 0.61, 0.48, 0.58, 0.88, "short02.mhclo",               (0.05, 0.04, 0.04), "male_elegantsuit01.mhclo",            (0.24, 0.14, 0.09), "spamrakuen_sagerfrogs_glasses_01.mhclo", True),
    ("Customer_11_SeniorAttorney.fbx",  0.68, 0.60, 0.50, 0.48, 0.88, "short04.mhclo",               (0.38, 0.37, 0.37), "male_elegantsuit01.mhclo",            (0.18, 0.19, 0.22), "frankyaye_glasses_library_male.mhclo", False),
    ("Customer_12_RecordProducer.fbx",  0.60, 0.56, 0.64, 0.52, 0.88, "short02.mhclo",               (0.14, 0.12, 0.11), "toigo_suit_with_dinner_jacket.mhclo", (0.76, 0.70, 0.58), "kwnet_at_optical_glasses.mhclo", False),
    ("Customer_13_DoctorSurgeon.fbx",   0.64, 0.58, 0.48, 0.46, 0.90, "short01.mhclo",               (0.16, 0.15, 0.15), "male_elegantsuit01.mhclo",            (0.10, 0.14, 0.24), "frankyaye_glasses_library_male.mhclo", False),
    ("Customer_14_BoutiqueOwner.fbx",   0.54, 0.59, 0.44, 0.48, 0.86, "short02.mhclo",               (0.18, 0.11, 0.07), "male_casualsuit01.mhclo",             (0.58, 0.46, 0.32), None, False),

    # Tier C — Mega-Rich VIPs, Tycoons & Syndicate Figures (15-20)
    ("Customer_15_DistinguishedVIP.fbx",0.78, 0.59, 0.62, 0.54, 0.90, "short04.mhclo",               (0.68, 0.68, 0.70), "toigo_suit_with_jacket_and_bowtie.mhclo", None,            None, False),
    ("Customer_16_SyndicateBoss.fbx",   0.70, 0.66, 0.78, 0.76, 0.92, "short04.mhclo",               (0.10, 0.10, 0.11), "toigo_male_suit_tie_and_jacket.mhclo",(0.09, 0.09, 0.11), "spamrakuen_sagerfrogs_glasses_01.mhclo", True),
    ("Customer_17_WhiteDinnerVIP.fbx",  0.52, 0.63, 0.52, 0.56, 0.88, "short01.mhclo",               (0.08, 0.06, 0.05), "toigo_suit_with_dinner_jacket.mhclo", None,               None, False),
    ("Customer_18_OldMoneyPatriarch.fbx",0.82,0.52, 0.46, 0.38, 0.94, "short04.mhclo",               (0.62, 0.62, 0.64), "male_elegantsuit01.mhclo",            (0.20, 0.22, 0.18), None, False),
    ("Customer_19_ForeignExecutive.fbx",0.60, 0.68, 0.62, 0.60, 0.05, "short01.mhclo",               (0.36, 0.26, 0.18), "toigo_male_suit_tie_and_jacket.mhclo",(0.14, 0.18, 0.28), None, False),
    ("Customer_20_OilBaronVIP.fbx",     0.68, 0.62, 0.76, 0.62, 0.90, "short02.mhclo",               (0.24, 0.22, 0.21), "toigo_suit_with_dinner_jacket.mhclo", (0.64, 0.50, 0.24), "spamrakuen_sagerfrogs_glasses_02.mhclo", True),
]


def build_customer_spec(spec):
    fname, age, height, weight, muscle, r_asian, hair_asset, hair_col, suit_asset, suit_tint, glasses_asset, glasses_dark = spec
    clear_scene()
    tag = os.path.splitext(fname)[0]
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0; macro["age"] = age; macro["muscle"] = muscle; macro["weight"] = weight; macro["height"] = height
    macro["race"] = {"asian": r_asian, "caucasian": 1.0 - r_asian, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    if r_asian < 0.2:
        skin_file = "middleage_caucasian_male.mhmat"
    elif age >= 0.72:
        skin_file = "old_asian_male.mhmat"
    elif age >= 0.48:
        skin_file = "middleage_asian_male.mhmat"
    else:
        skin_file = "young_asian_male.mhmat"

    HumanService.set_character_skin(find_asset(skin_file, "skins"), bm_obj, skin_type="GAMEENGINE")
    enforce_pbr_roughness(bm_obj, roughness=0.56, specular=0.30)

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Customer_Rig"

    # High-poly realistic eyes (untinted natural iris + sclera!) + dark brows + subtle lashline (ZERO bug-eyes!)
    attach_asset(bm_obj, "high-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes", roughness=0.06, specular=0.85)
    attach_asset(bm_obj, "eyebrow004.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows",
                 tint_rgb=hair_col, tex_tag=f"{tag}_brows", roughness=0.75)
    attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes", roughness=0.75)

    attach_asset(bm_obj, hair_asset, subdir="hair", asset_type="Hair", rename="Modular_Hair",
                 tint_rgb=hair_col, tex_tag=f"{tag}_hair", solid_satin=False, blend_strength=0.72, roughness=0.42, specular=0.40)

    # Crisp matte tailored wool / leather suit (roughness 0.84 -> ZERO wet plastic glare!)
    attach_asset(bm_obj, suit_asset, subdir="clothes", asset_type="Clothes", rename="Modular_SuitJacket",
                 tint_rgb=suit_tint, tex_tag=f"{tag}_suit" if suit_tint else None,
                 solid_satin=False, blend_strength=0.48, roughness=0.84, specular=0.20, metallic=0.0)

    attach_asset(bm_obj, "shoes03.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes",
                 roughness=0.24, specular=0.50, metallic=0.05)

    if glasses_asset:
        attach_asset(bm_obj, glasses_asset, subdir="clothes", asset_type="Clothes", rename="Modular_Glasses",
                     tint_rgb=(0.06, 0.06, 0.08) if glasses_dark else None,
                     tex_tag=f"{tag}_glasses" if glasses_dark else None,
                     solid_satin=glasses_dark, roughness=0.10, specular=0.80, metallic=0.45)

    ground_rig_feet(rig, bm_obj)
    build_customer_animations(rig)
    export_fbx(os.path.join(CUST_DIR, fname))


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["--hostesses"]
    if "--hostesses" in argv:
        for sp in PLATINUM_HOSTESSES:
            build_platinum_hostess(sp)
        print("ALL 6 Platinum Hostesses exported cleanly!")
    if "--customers-a" in argv:
        for sp in CUSTOMERS_20[:10]:
            build_customer_spec(sp)
        print("Customers 01..10 exported cleanly!")
    if "--customers-b" in argv:
        for sp in CUSTOMERS_20[10:]:
            build_customer_spec(sp)
        print("Customers 11..20 exported cleanly!")
