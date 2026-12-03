"""
Sculpts & exports 2 studio-grade animated 3D Club Staff characters in Blender 5.3 using MPFB2 + Official CC0 MakeHuman assets:
  1. Assets/Models/Customers/Waiter_MPFB.fbx  — Tuxedo Host / Floor Waiter at the Grand Entrance podium
     (real CC0 tuxedo jacket & bowtie, dress shoes, sculpted hair/eyes, holding a silver serving tray + champagne flute)
  2. Assets/Models/Customers/Bouncer_MPFB.fbx — Imposing Security Bouncer flanking the Grand Entrance doors
     (broad athletic build, real CC0 double-breasted dark suit, dress shoes, dark security sunglasses, alert stance)
"""
import os
import sys
import bpy
import bmesh
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_mpfb_characters as mpfb_base
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT = r"C:\Users\erics\CabaretClubMobile"
CUST_DIR = os.path.join(ROOT, "Assets", "Models", "Customers")


def build_silver_tray(rig):
    """Builds a polished silver serving tray with a tall champagne flute weighted to `hand_l`."""
    hl = rig.data.bones.get("hand_l")
    pos = (rig.matrix_world @ hl.head_local) if hl else Vector((0.34, -0.10, 0.92))
    silver_mat = mpfb_base.make_metallic_mat("Mat_SilverTray", (0.86, 0.88, 0.92), roughness=0.14, metallic=0.95)
    glass_mat  = mpfb_base.make_metallic_mat("Mat_FluteGlass", (0.95, 0.90, 0.72), roughness=0.06, metallic=0.10)

    bm = bmesh.new()
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=20, radius1=0.15, radius2=0.165, depth=0.012)
    for v in res["verts"]:
        v.co += pos + Vector((0.0, -0.06, 0.03))
    me = bpy.data.meshes.new("SilverTray_Mesh"); bm.to_mesh(me); bm.free()
    tray = bpy.data.objects.new("Prop_WaiterTray", me)
    bpy.context.collection.objects.link(tray)
    tray.data.materials.append(silver_mat)
    mpfb_base.weight_to_bone(tray, rig, "hand_l")

    bm2 = bmesh.new()
    fl = bmesh.ops.create_cone(bm2, cap_ends=True, cap_tris=False, segments=12, radius1=0.020, radius2=0.026, depth=0.15)
    for v in fl["verts"]:
        v.co += pos + Vector((0.0, -0.06, 0.11))
    me2 = bpy.data.meshes.new("TrayFlute_Mesh"); bm2.to_mesh(me2); bm2.free()
    flute = bpy.data.objects.new("Prop_TrayFlute", me2)
    bpy.context.collection.objects.link(flute)
    flute.data.materials.append(glass_mat)
    mpfb_base.weight_to_bone(flute, rig, "hand_l")


def build_bouncer_shades(rig, bm_obj):
    """Builds sleek dark security sunglasses aligned directly to the character's actual eye-socket bounds."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    me_eval = bpy.data.meshes.new_from_object(bm_obj.evaluated_get(depsgraph))
    verts = [bm_obj.matrix_world @ v.co for v in me_eval.vertices]
    top_z = max(v.z for v in verts)
    # Front-most vertex near eye height (~0.105m below top_z)
    eye_z = top_z - 0.108
    front_y = min((v.y for v in verts if abs(v.z - eye_z) < 0.02 and abs(v.x) < 0.06), default=-0.10)
    bpy.data.meshes.remove(me_eval)

    shade_mat = mpfb_base.make_metallic_mat("Mat_BouncerShades", (0.04, 0.04, 0.06), roughness=0.08, metallic=0.72)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * 0.046 + side * 0.035
            v.co.y = v.co.y * 0.010 + (front_y - 0.008)
            v.co.z = v.co.z * 0.026 + eye_z
    br = bmesh.ops.create_cube(bm, size=1.0)
    for v in br["verts"]:
        v.co.x *= 0.024
        v.co.y = v.co.y * 0.008 + (front_y - 0.008)
        v.co.z = v.co.z * 0.007 + (eye_z + 0.004)
    me = bpy.data.meshes.new("BouncerShades_Mesh"); bm.to_mesh(me); bm.free()
    obj = bpy.data.objects.new("Prop_BouncerShades", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(shade_mat)
    mpfb_base.weight_to_bone(obj, rig, "head")


def build_staff(filename, is_bouncer=False):
    mpfb_base.clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0
    macro["age"]    = 0.56 if is_bouncer else 0.44
    macro["muscle"] = 0.85 if is_bouncer else 0.48
    macro["weight"] = 0.72 if is_bouncer else 0.44
    macro["height"] = 0.76 if is_bouncer else 0.56
    macro["race"]   = {"asian": 0.80, "caucasian": 0.20, "african": 0.0}

    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    HumanService.set_character_skin(mpfb_base.find_asset("middleage_asian_male.mhmat" if is_bouncer else "young_asian_male.mhmat", "skins"), bm_obj, skin_type="GAMEENGINE")

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Staff_Rig"

    mpfb_base.attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes")
    mpfb_base.attach_asset(bm_obj, "eyebrow004.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows")
    mpfb_base.attach_asset(bm_obj, "short04.mhclo" if is_bouncer else "short01.mhclo", subdir="hair", asset_type="Hair", rename="Modular_Hair", tint_rgb=(0.05, 0.04, 0.04))

    suit_file = "toigo_male_double-breasted_suit.mhclo" if is_bouncer else "toigo_suit_with_jacket_and_bowtie.mhclo"
    mpfb_base.attach_asset(bm_obj, suit_file, subdir="clothes", asset_type="Clothes", rename="Modular_SuitJacket")
    mpfb_base.attach_asset(bm_obj, "shoes03.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes")

    if is_bouncer:
        build_bouncer_shades(rig, bm_obj)
    else:
        build_silver_tray(rig)

    mpfb_base.ground_rig_feet(rig, bm_obj)

    if is_bouncer:
        def anim_bouncer(r):
            for f, sw in ((1, -1.0), (24, 1.0), (48, -1.0)):
                mpfb_base.set_pose_bone_rot(r, "spine_01", (-1.5, 0.0, sw * 2.5), f)
                mpfb_base.set_pose_bone_rot(r, "head", (0.0, 0.0, sw * 12.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_l", (-14.0, 32.0, -10.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -74.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_r", (-14.0, -32.0, 10.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 74.0), f)
        mpfb_base.push_action_to_nla(rig, "Staff_Idle", anim_bouncer)
    else:
        def anim_waiter(r):
            for f, bow in ((1, 0.0), (20, 1.0), (40, 0.0)):
                mpfb_base.set_pose_bone_rot(r, "spine_01", (-4.0 - bow * 6.0, 0.0, 0.0), f)
                mpfb_base.set_pose_bone_rot(r, "head", (-2.0 - bow * 6.0, 0.0, -6.0 + bow * 12.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_l", (-24.0, 28.0, -8.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_l", (0.0, 0.0, -82.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_r", (6.0, -34.0, 0.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_r", (0.0, 0.0, 22.0), f)
        mpfb_base.push_action_to_nla(rig, "Staff_Idle", anim_waiter)

    mpfb_base.export_fbx(os.path.join(CUST_DIR, filename))


if __name__ == "__main__":
    build_staff("Waiter_MPFB.fbx", is_bouncer=False)
    build_staff("Bouncer_MPFB.fbx", is_bouncer=True)
    print("Exported CC0 MakeHuman Tuxedo Host (Waiter_MPFB.fbx) & Security Bouncer (Bouncer_MPFB.fbx)!")
