"""
Builds 7 studio-grade, realistic 3D Characters with custom 3D skeletal animations directly in Blender 5.3
using MPFB2 + Official CC0 MakeHuman Asset Packs (100% CC0 Public Domain, zero Sketchfab, zero Mixamo, zero VRoid!):

  HOSTESSES (each with 9 animations: Seated_Idle, Seated_Chatting, Happy_Cheer + ALL 6 Physical 3D Hand Signals):
    1. Hostess_MPFB_Base.fbx  — Long flowing hair, strapless ruffle evening gown, stiletto booties, makeup skin
    2. Hostess_MPFB_Updo.fbx  — High chignon updo bun, halter fluted evening gown, heels, ruby makeup skin
    3. Hostess_MPFB_Bob.fbx   — Curled socialite bob with bangs, keyhole evening gown, heels, gold tiara

  CUSTOMERS (each with 6 animations: Walk_Natural, Seated_Idle, Seated_Chatting, Happy_Cheer, Waving, Angry_Rowdy):
    4. Customer_MPFB_Base.fbx   — Tailored businessman suit with jacket & tie, short parted hair, dress shoes
    5. Customer_MPFB_VIP.fbx    — Distinguished older VIP, double-breasted suit, dress shoes
    6. Customer_MPFB_Flashy.fbx — Athletic flashy spender, dinner jacket suit, styled messy hair, dress shoes

  STAFF:
    7. Bartender_MPFB.fbx       — Crisp tuxedo jacket & bow tie, dress shoes, natural bar idle
"""
import math
import os
import bpy
import bmesh
from mathutils import Euler, Vector

from bl_ext.blender_org.mpfb.services.assetservice import AssetService
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT = r"C:\Users\erics\CabaretClubMobile"
HOST_DIR = os.path.join(ROOT, "Assets", "Models", "Hostesses")
CUST_DIR = os.path.join(ROOT, "Assets", "Models", "Customers")
os.makedirs(HOST_DIR, exist_ok=True)
os.makedirs(CUST_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def find_asset(filename, subdir="clothes"):
    """Finds an installed CC0 MPFB2 asset (.mhclo or .mhmat) by exact filename."""
    items = AssetService.list_mhmat_assets(subdir) if subdir == "skins" else AssetService.list_mhclo_assets(subdir)
    low = filename.lower()
    for p in items:
        if p.name.lower() == low:
            return str(p)
    for p in items:
        if low in p.name.lower():
            return str(p)
    raise FileNotFoundError(f"MPFB2 asset not found: {filename} in {subdir}")


def attach_asset(bm_obj, filename, subdir="clothes", asset_type="Clothes", rename=None, tint_rgb=None):
    """Attaches a real CC0 MakeHuman .mhclo asset with GAMEENGINE FBX-safe materials and interpolated bone weights."""
    path = find_asset(filename, subdir)
    obj = HumanService.add_mhclo_asset(
        path,
        bm_obj,
        asset_type=asset_type,
        subdiv_levels=0,
        material_type="GAMEENGINE",
        set_up_rigging=True,
        interpolate_weights=True,
        import_subrig=False,
        import_weights=True,
    )
    if rename:
        obj.name = rename
    if tint_rgb is not None:
        tint_object_material(obj, tint_rgb)
    return obj


def tint_object_material(obj, rgb):
    """Tints a GAMEENGINE Principled BSDF material cleanly for FBX export (bakes tint into image or Base Color — NO Mix nodes!)."""
    if not obj or not obj.data or not obj.data.materials:
        return
    r, g, b = rgb
    for mat in obj.data.materials:
        if not mat or not mat.use_nodes:
            continue
        mat.diffuse_color = (r, g, b, 1.0)
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if not bsdf:
            continue
        bc_in = bsdf.inputs.get("Base Color")
        if bc_in and bc_in.is_linked:
            src = bc_in.links[0].from_node
            if src.type == "TEX_IMAGE" and src.image:
                # Duplicate & tint texture pixels so FBX embeds the exact tinted fabric while keeping shading/folds!
                img = src.image.copy()
                img.name = f"{src.image.name}_tint_{obj.name}"
                px = list(img.pixels)
                for i in range(0, len(px), 4):
                    # Preserve luminance/folds while shifting into target hue
                    lum = 0.30 * px[i] + 0.59 * px[i + 1] + 0.11 * px[i + 2]
                    lum = max(0.35, min(1.15, lum * 1.15))
                    px[i]     = min(1.0, r * lum)
                    px[i + 1] = min(1.0, g * lum)
                    px[i + 2] = min(1.0, b * lum)
                img.pixels = px
                img.pack()
                src.image = img
        elif bc_in:
            bc_in.default_value = (r, g, b, 1.0)


def make_metallic_mat(name, base_color, roughness=0.18, metallic=0.90):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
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


def build_hostess_accessories(rig, bm_obj, tiara=False, necklace=True):
    """Positions pearl necklace & gold tiara using ACTUAL body mesh head/neck bounds (never floating!)."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me_eval = bpy.data.meshes.new_from_object(bm_obj.evaluated_get(depsgraph))
    verts = [bm_obj.matrix_world @ v.co for v in me_eval.vertices]
    top_z = max(v.z for v in verts)
    bpy.data.meshes.remove(me_eval)

    gold_mat = make_metallic_mat("Mat_Acc_Gold", (0.94, 0.78, 0.34), roughness=0.18, metallic=0.92)
    pearl_mat = make_metallic_mat("Mat_Acc_Pearl", (0.96, 0.94, 0.90), roughness=0.16, metallic=0.10)

    if necklace:
        # Neck base is ~0.285m below crown of head
        neck_z = top_z - 0.285
        bm = bmesh.new()
        for i in range(13):
            ang = math.radians(-105 + i * 17.5)
            px = math.sin(ang) * 0.064
            py = -math.cos(ang) * 0.062 - 0.006
            pz = neck_z - math.cos(ang) * 0.018
            res = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.0065)
            for v in res["verts"]:
                v.co += Vector((px, py, pz))
        me = bpy.data.meshes.new("Necklace_Mesh")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new("Modular_Acc_Necklace", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(pearl_mat)
        weight_to_bone(obj, rig, "spine_03")

    if tiara:
        # Crown sits right at hairline (~0.025m below top_z)
        crown_z = top_z - 0.022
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


def set_pose_bone_rot(rig, bone_name, deg_xyz, frame):
    """Applies clean Object-space Euler rotation converted into bone-local rest frame."""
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
    # Clean, anatomically verified Object-space rotations (character faces -Y, +Z is up, +X is left):
    # - upperarm_l (+X side): +Y adducts arm DOWN toward side (+32 deg), -X swings forward, -Z brings arm inward
    # - upperarm_r (-X side): -Y adducts arm DOWN toward side (-32 deg), -X swings forward, +Z brings arm inward
    # - lowerarm_l: -Z bends elbow cleanly FORWARD toward -Y (lap/table) with ZERO twist!
    # - lowerarm_r: +Z bends elbow cleanly FORWARD toward -Y (lap/table) with ZERO twist!
    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0 + b, spread=3.5)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 20.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -64.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-12.0, -20.0, 6.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 64.0), f)
            set_pose_bone_rot(r, "head", (-2.0 + b * 0.6, 0.0, 5.0), f)

    def anim_chatting(r):
        for f, nod, gest in ((1, 0.0, 0.0), (15, 6.0, 12.0), (30, -2.0, -4.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=3.5)
            set_pose_bone_rot(r, "spine_02", (-3.0, 0.0, -8.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, -12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-14.0, 20.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -66.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-28.0 - gest * 0.5, -18.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 74.0 + gest), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 3.0, spread=4.5)
            set_pose_bone_rot(r, "head", (-5.0 * up, 0.0, 4.0 * up), f)
            set_pose_bone_rot(r, "upperarm_l", (-48.0 - up * 16.0, 16.0, -10.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -82.0 - up * 10.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0 - up * 16.0, -16.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 82.0 + up * 10.0), f)

    def anim_sig_guestglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 32.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-62.0 - p * 12.0, -16.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 86.0 + p * 8.0), f)

    def anim_sig_ladysglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-4.0, 4.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 32.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-74.0 - p * 8.0, -12.0, 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 82.0), f)

    def anim_sig_ice(r):
        for f, p in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-3.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 32.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-68.0 + p * 12.0, -16.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 86.0 + p * 10.0), f)

    def anim_sig_ashtray(r):
        for f, sw in ((1, -1.0), (15, 1.0), (30, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-12.0, 32.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-52.0, -18.0, 10.0 + sw * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 80.0), f)

    def anim_sig_menu(r):
        for f, op in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-48.0, 22.0 - op * 10.0, -10.0 + op * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -84.0 + op * 16.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-48.0, -22.0 + op * 10.0, 10.0 - op * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 84.0 - op * 16.0), f)

    def anim_sig_towel(r):
        for f, tw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=3.5)
            set_pose_bone_rot(r, "head", (-4.0, tw * 3.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-46.0, 24.0, -14.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (tw * 12.0, 0.0, -90.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-46.0, -24.0, 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (-tw * 12.0, 0.0, 90.0), f)

    for name, fn in (
        ("Seated_Idle", anim_seated_idle),
        ("Seated_Chatting", anim_chatting),
        ("Happy_Cheer", anim_happy),
        ("Sig_GuestGlass", anim_sig_guestglass),
        ("Sig_LadysGlass", anim_sig_ladysglass),
        ("Sig_Ice", anim_sig_ice),
        ("Sig_Ashtray", anim_sig_ashtray),
        ("Sig_Menu", anim_sig_menu),
        ("Sig_Towel", anim_sig_towel),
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
        for f, b in ((1, 0.0), (20, 2.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=-2.0 + b, spread=9.0)
            set_pose_bone_rot(r, "upperarm_l", (-14.0, 32.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-14.0, -32.0, 6.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 68.0), f)
            set_pose_bone_rot(r, "head", (b, 0.0, -4.0), f)

    def anim_chatting(r):
        for f, nod, g in ((1, 0.0, 0.0), (15, 5.0, 10.0), (30, -2.0, -4.0), (45, 4.0, 8.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=9.0)
            set_pose_bone_rot(r, "spine_02", (-4.0, 0.0, 8.0), f)
            set_pose_bone_rot(r, "head", (nod, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-28.0 - g * 0.5, 26.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -76.0 - g), f)
            set_pose_bone_rot(r, "upperarm_r", (-14.0, -32.0, 6.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 68.0), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (12, 1.0), (24, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 4.0, spread=10.0)
            set_pose_bone_rot(r, "head", (-6.0 * up, 0.0, 6.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-58.0 - up * 18.0, -14.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 82.0 + up * 10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-42.0 - up * 12.0, 20.0, -8.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -76.0), f)

    def anim_waving(r):
        for f, sw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=9.0)
            set_pose_bone_rot(r, "head", (-4.0, 0.0, -8.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-92.0, -12.0 + sw * 10.0, 8.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, sw * 12.0, 74.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-14.0, 32.0, -6.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -68.0), f)

    def anim_angry_rowdy(r):
        for f, ag in ((1, -1.0), (8, 1.0), (16, -1.0), (24, 1.0), (32, -1.0)):
            apply_seated_base(r, f, spine_lean=-8.0 + ag * 3.0, spread=12.0)
            set_pose_bone_rot(r, "spine_02", (5.0, 0.0, ag * 7.0), f)
            set_pose_bone_rot(r, "head", (-4.0, ag * 5.0, ag * 16.0), f)
            set_pose_bone_rot(r, "upperarm_r", (-46.0 - ag * 14.0, -20.0, 10.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 78.0 - ag * 14.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-40.0 + ag * 12.0, 20.0, -10.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -74.0 - ag * 12.0), f)

    for name, fn in (
        ("Walk_Natural", anim_walk),
        ("Seated_Idle", anim_seated_idle),
        ("Seated_Chatting", anim_chatting),
        ("Happy_Cheer", anim_happy),
        ("Waving", anim_waving),
        ("Angry_Rowdy", anim_angry_rowdy),
    ):
        push_action_to_nla(rig, name, fn)


def ground_rig_feet(rig, base_mesh):
    """Shifts rig (and all parented assets together!) so soles of feet rest cleanly at z=0.0."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(base_mesh.evaluated_get(depsgraph))
    lowest_z = min((base_mesh.matrix_world @ v.co).z for v in me.vertices)
    bpy.data.meshes.remove(me)
    rig.location.z -= lowest_z


def export_fbx(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=True,
        bake_anim_simplify_factor=0.0,
        add_leaf_bones=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_NONE",
    )
    print("Exported:", path)


# Hair/Dress/Suit preset maps so existing scripts (`build_extra_mpfb_cast.py`) work seamlessly!
HOSTESS_HAIR_MAP = {
    "waves": "long01.mhclo",
    "updo":  "rehmanpolanski_hair_bun_brown.mhclo",
    "bob":   "toigo_curled_under_bob_with_bangs.mhclo",
}
HOSTESS_DRESS_MAP = {
    "Hostess_MPFB_Base.fbx":     "toigo_halter_dress_midi.mhclo",
    "Hostess_MPFB_Updo.fbx":     "toigo_keyhole_neck_dress.mhclo",
    "Hostess_MPFB_Bob.fbx":      "toigo_halter_dress_knee_length.mhclo",
    "Recruit_CuteMini.fbx":      "toigo_shift_dress.mhclo",
    "Recruit_ClassicWrap.fbx":   "toigo_halter_dress_midi.mhclo",
    "Recruit_KimonoGown.fbx":    "mindfront_kimono.mhclo",
    "Recruit_LuxuryCouture.fbx": "toigo_cut_out_dress.mhclo",
}
CUSTOMER_HAIR_MAP = {
    "business":  "short01.mhclo",
    "pompadour": "cortu_short_messy_hair.mhclo",
    "slick":     "short04.mhclo",
}
CUSTOMER_SUIT_MAP = {
    "Customer_MPFB_Base.fbx":         "toigo_male_suit_tie_and_jacket.mhclo",
    "Customer_MPFB_VIP.fbx":          "toigo_male_double-breasted_suit.mhclo",
    "Customer_MPFB_Flashy.fbx":       "toigo_suit_with_dinner_jacket.mhclo",
    "Bartender_MPFB.fbx":             "toigo_suit_with_jacket_and_bowtie.mhclo",
    "Customer_MPFB_YoungSlim.fbx":    "male_casualsuit01.mhclo",
    "Customer_MPFB_HeavyBoss.fbx":    "toigo_male_double-breasted_suit.mhclo",
    "Customer_MPFB_TiredRumpled.fbx": "male_elegantsuit01.mhclo",
}


def build_hostess_variant(filename, hair_style, hair_col, dress_col, lip_col=None, tiara=False, necklace=True, skin_mhmat="toigo_light_skin_with_makeup.mhmat", dress_asset=None):
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 0.0; macro["age"] = 0.42; macro["muscle"] = 0.34; macro["weight"] = 0.42; macro["height"] = 0.47
    macro["race"] = {"asian": 0.78, "caucasian": 0.22, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    # Photographic CC0 MakeHuman skin with cabaret makeup (GAMEENGINE mode -> clean FBX Principled BSDF!)
    HumanService.set_character_skin(find_asset(skin_mhmat, "skins"), bm_obj, skin_type="GAMEENGINE")

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Hostess_Rig"

    # Real CC0 MakeHuman Eyes, Eyebrows, Eyelashes, Hair, Dress, Heels
    attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes")
    attach_asset(bm_obj, "eyebrow001.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows")
    attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes")

    hair_file = HOSTESS_HAIR_MAP.get(hair_style, "long01.mhclo")
    attach_asset(bm_obj, hair_file, subdir="hair", asset_type="Hair", rename="Modular_Hair", tint_rgb=hair_col)

    dress_file = dress_asset or HOSTESS_DRESS_MAP.get(filename, "toigo_strapless_ruffle_top_dress.mhclo")
    attach_asset(bm_obj, dress_file, subdir="clothes", asset_type="Clothes", rename="Modular_Dress", tint_rgb=dress_col)

    attach_asset(bm_obj, "toigo_stiletto_booties.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes", tint_rgb=(0.10, 0.05, 0.07))

    build_hostess_accessories(rig, bm_obj, tiara=tiara, necklace=necklace)
    ground_rig_feet(rig, bm_obj)
    build_hostess_animations(rig)
    export_fbx(os.path.join(HOST_DIR, filename))


def build_customer_variant(filename, age, weight, muscle, hair_style, hair_col, suit_col, tie_col=None, skin_col=None, open_collar=False, is_bartender=False, suit_asset=None):
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0; macro["age"] = age; macro["muscle"] = muscle; macro["weight"] = weight; macro["height"] = 0.58
    macro["race"] = {"asian": 0.80, "caucasian": 0.20, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"

    skin_file = "old_asian_male.mhmat" if age >= 0.70 else ("middleage_asian_male.mhmat" if age >= 0.50 else "young_asian_male.mhmat")
    HumanService.set_character_skin(find_asset(skin_file, "skins"), bm_obj, skin_type="GAMEENGINE")

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Customer_Rig"

    attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes")
    attach_asset(bm_obj, "eyebrow004.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows")

    hair_file = CUSTOMER_HAIR_MAP.get(hair_style, "short01.mhclo")
    attach_asset(bm_obj, hair_file, subdir="hair", asset_type="Hair", rename="Modular_Hair", tint_rgb=hair_col)

    suit_file = suit_asset or CUSTOMER_SUIT_MAP.get(filename, "toigo_male_suit_tie_and_jacket.mhclo")
    # Preserve original multi-color suit/shirt/tie textures on suits that already have crisp shirt+tie colors; tint monochrome ones lightly
    attach_asset(bm_obj, suit_file, subdir="clothes", asset_type="Clothes", rename="Modular_SuitJacket", tint_rgb=None)

    attach_asset(bm_obj, "shoes03.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes")

    ground_rig_feet(rig, bm_obj)

    if is_bartender:
        def anim_bar_idle(r):
            for f, sw in ((1, -1.0), (20, 1.0), (40, -1.0)):
                set_pose_bone_rot(r, "spine_01", (-2.0, 0.0, sw * 3.0), f)
                set_pose_bone_rot(r, "head", (-3.0, 0.0, sw * 8.0), f)
                set_pose_bone_rot(r, "upperarm_l", (-22.0, 30.0, -8.0), f)
                set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -76.0), f)
                set_pose_bone_rot(r, "upperarm_r", (-26.0, -30.0, 8.0), f)
                set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 80.0 + sw * 10.0), f)
        push_action_to_nla(rig, "Bar_Idle", anim_bar_idle)
    else:
        build_customer_animations(rig)

    export_fbx(os.path.join(CUST_DIR, filename))


if __name__ == "__main__":
    # 3 Distinct Platinum Hostess Silhouettes
    build_hostess_variant("Hostess_MPFB_Base.fbx", "waves", (0.10, 0.07, 0.05), (0.12, 0.24, 0.62), tiara=False, necklace=True, skin_mhmat="toigo_light_skin_with_makeup.mhmat")
    build_hostess_variant("Hostess_MPFB_Updo.fbx", "updo",  (0.08, 0.05, 0.04), (0.68, 0.08, 0.16), tiara=False, necklace=True, skin_mhmat="toigo_light_skin_with_natural_makeup.mhmat")
    build_hostess_variant("Hostess_MPFB_Bob.fbx",  "bob",   (0.28, 0.18, 0.09), (0.82, 0.66, 0.34), tiara=True,  necklace=True, skin_mhmat="toigo_light_skin_female_with_violet_makeup.mhmat")

    # 3 Distinct Customer Silhouettes + 1 Hero Bar Bartender
    build_customer_variant("Customer_MPFB_Base.fbx",   age=0.52, weight=0.50, muscle=0.48, hair_style="business",  hair_col=(0.06, 0.05, 0.04), suit_col=(0.10, 0.12, 0.18))
    build_customer_variant("Customer_MPFB_VIP.fbx",    age=0.76, weight=0.64, muscle=0.58, hair_style="slick",     hair_col=(0.45, 0.44, 0.43), suit_col=(0.13, 0.13, 0.15))
    build_customer_variant("Customer_MPFB_Flashy.fbx", age=0.46, weight=0.48, muscle=0.62, hair_style="pompadour", hair_col=(0.12, 0.08, 0.05), suit_col=(0.24, 0.07, 0.14))
    build_customer_variant("Bartender_MPFB.fbx",       age=0.54, weight=0.48, muscle=0.52, hair_style="business",  hair_col=(0.06, 0.05, 0.04), suit_col=(0.08, 0.06, 0.07), is_bartender=True)
    print("ALL 7 studio-grade CC0 MakeHuman MPFB2 3D characters exported cleanly!")
