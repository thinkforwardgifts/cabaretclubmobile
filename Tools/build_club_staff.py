"""
Sculpts & exports 2 animated 3D Club Staff characters in Blender 5.3 using MPFB2 (100% CC0):
  1. Assets/Models/Customers/Waiter_MPFB.fbx  — Tuxedo Host / Floor Waiter at the Grand Entrance podium
     (crisp white dress shirt, black tuxedo jacket, crimson bow tie, sculpted face/hair, holding a polished
      silver serving tray with champagne flute, smooth `Staff_Idle` welcoming nod & posture sway)
  2. Assets/Models/Customers/Bouncer_MPFB.fbx — Imposing Security Bouncer flanking the Grand Entrance doors
     (broad athletic build, jet-black suit, dark tie, sculpted tinted sunglasses, alert `Staff_Idle` stance)
"""
import math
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
PBR_DIR  = os.path.join(ROOT, "Assets", "Textures", "PBR")


def build_silver_tray(rig):
    """Builds a polished silver serving tray with a tall champagne flute weighted to `hand_l`."""
    hl = rig.data.bones.get("hand_l")
    pos = hl.head_local if hl else Vector((-0.34, -0.10, 0.92))
    silver_mat = mpfb_base.make_pbr_mat("Mat_SilverTray", (0.86, 0.88, 0.92), roughness=0.14, metallic=0.95)
    glass_mat  = mpfb_base.make_pbr_mat("Mat_FluteGlass", (0.95, 0.90, 0.72), roughness=0.06, metallic=0.10)

    bm = bmesh.new()
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=20, radius1=0.16, radius2=0.175, depth=0.014)
    for v in res["verts"]:
        v.co += pos + Vector((0.0, -0.08, 0.04))
    me = bpy.data.meshes.new("SilverTray_Mesh"); bm.to_mesh(me); bm.free()
    tray = bpy.data.objects.new("Prop_WaiterTray", me)
    bpy.context.collection.objects.link(tray)
    tray.data.materials.append(silver_mat)
    mpfb_base.weight_to_bone(tray, rig, "hand_l")

    bm2 = bmesh.new()
    fl = bmesh.ops.create_cone(bm2, cap_ends=True, cap_tris=False, segments=12, radius1=0.022, radius2=0.028, depth=0.16)
    for v in fl["verts"]:
        v.co += pos + Vector((0.0, -0.08, 0.13))
    me2 = bpy.data.meshes.new("TrayFlute_Mesh"); bm2.to_mesh(me2); bm2.free()
    flute = bpy.data.objects.new("Prop_TrayFlute", me2)
    bpy.context.collection.objects.link(flute)
    flute.data.materials.append(glass_mat)
    mpfb_base.weight_to_bone(flute, rig, "hand_l")


def build_bouncer_shades(rig):
    """Builds sleek dark Yakuza-style security sunglasses weighted to `head`."""
    hb = rig.data.bones.get("head")
    hz = hb.head_local.z if hb else 1.62
    shade_mat = mpfb_base.make_pbr_mat("Mat_BouncerShades", (0.04, 0.04, 0.06), roughness=0.08, metallic=0.65)
    bm = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * 0.048 + side * 0.036
            v.co.y = v.co.y * 0.012 - 0.108
            v.co.z = v.co.z * 0.028 + (hz + 0.074)
    br = bmesh.ops.create_cube(bm, size=1.0)
    for v in br["verts"]:
        v.co.x *= 0.024
        v.co.y = v.co.y * 0.010 - 0.108
        v.co.z = v.co.z * 0.008 + (hz + 0.078)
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

    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    bm_obj.data.materials.clear()
    bm_obj.data.materials.append(mpfb_base.make_pbr_mat("Mat_Skin_Staff", (0.78, 0.59, 0.47), roughness=0.48, subsurface=0.12,
                                                        normal_path=os.path.join(PBR_DIR, "skin_normal.png"),
                                                        albedo_path=os.path.join(PBR_DIR, "skin_customer_albedo.png")))

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Staff_Rig"

    shirt_mat = mpfb_base.make_pbr_mat("Mat_Shirt", (0.94, 0.92, 0.90), roughness=0.58)
    shirt_obj = mpfb_base.duplicate_body_region(bm_obj, "Modular_Shirt", z_min=0.92, z_max=1.44, inflate=0.007, mat=shirt_mat, x_limit=0.22)
    mpfb_base.bind_mesh_to_rig(shirt_obj, bm_obj, rig)

    suit_col = (0.05, 0.05, 0.06) if is_bouncer else (0.07, 0.06, 0.08)
    suit_norm = os.path.join(PBR_DIR, "suit_wool_normal.png")
    suit_mat = mpfb_base.make_pbr_mat("Mat_Suit_Jacket", suit_col, roughness=0.56, normal_path=suit_norm)
    jacket_obj = mpfb_base.duplicate_body_region(bm_obj, "Modular_SuitJacket", z_min=0.78, z_max=1.42, inflate=0.015, mat=suit_mat)
    mpfb_base.bind_mesh_to_rig(jacket_obj, bm_obj, rig)

    pants_mat = mpfb_base.make_pbr_mat("Mat_Suit_Trousers", suit_col, roughness=0.62, normal_path=suit_norm)
    pants_obj = mpfb_base.duplicate_body_region(bm_obj, "Modular_SuitTrousers", z_min=0.08, z_max=0.94, inflate=0.012, mat=pants_mat)
    mpfb_base.bind_mesh_to_rig(pants_obj, bm_obj, rig)

    shoe_mat = mpfb_base.make_pbr_mat("Mat_DressShoes", (0.04, 0.03, 0.03), roughness=0.20, metallic=0.14)
    shoes_obj = mpfb_base.duplicate_body_region(bm_obj, "Modular_Shoes", z_min=-0.02, z_max=0.10, inflate=0.009, mat=shoe_mat)
    mpfb_base.bind_mesh_to_rig(shoes_obj, bm_obj, rig)

    mpfb_base.build_facial_features(rig, is_female=False, brow_color=(0.04, 0.035, 0.03), lip_color=(0.54, 0.34, 0.30))
    mpfb_base.build_sculpted_hair(rig, style="business", hair_color=(0.04, 0.035, 0.03))
    mpfb_base.build_suit_lapels(rig, suit_col)
    mpfb_base.build_necktie(rig, tie_color=(0.08, 0.08, 0.10) if is_bouncer else (0.58, 0.06, 0.12), bowtie=not is_bouncer)

    if is_bouncer:
        build_bouncer_shades(rig)
        def anim_bouncer(r):
            for f, sw in ((1, -1.0), (24, 1.0), (48, -1.0)):
                mpfb_base.set_pose_bone_rot(r, "spine_01", (1.5, sw * 2.5, 0.0), f)
                mpfb_base.set_pose_bone_rot(r, "head", (0.0, sw * 14.0, 0.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_l", (24.0, 12.0, -56.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_l", (62.0, 0.0, 38.0), f)
                mpfb_base.set_pose_bone_rot(r, "upperarm_r", (24.0, -12.0, 56.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_r", (62.0, 0.0, -38.0), f)
        mpfb_base.push_action_to_nla(rig, "Staff_Idle", anim_bouncer)
    else:
        build_silver_tray(rig)
        def anim_waiter(r):
            for f, bow in ((1, 0.0), (20, 1.0), (40, 0.0)):
                mpfb_base.set_pose_bone_rot(r, "spine_01", (4.0 + bow * 7.0, 0.0, 0.0), f)
                mpfb_base.set_pose_bone_rot(r, "head", (2.0 + bow * 8.0, -6.0 + bow * 12.0, 0.0), f)
                # Left arm gracefully holds the silver champagne tray up at chest level
                mpfb_base.set_pose_bone_rot(r, "upperarm_l", (42.0, 14.0, -42.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_l", (82.0, 0.0, 14.0), f)
                # Right arm poised cleanly behind back / side
                mpfb_base.set_pose_bone_rot(r, "upperarm_r", (-12.0, -8.0, 62.0), f)
                mpfb_base.set_pose_bone_rot(r, "lowerarm_r", (32.0, 0.0, -24.0), f)
        mpfb_base.push_action_to_nla(rig, "Staff_Idle", anim_waiter)

    mpfb_base.export_fbx(os.path.join(CUST_DIR, filename))


if __name__ == "__main__":
    build_staff("Waiter_MPFB.fbx", is_bouncer=False)
    build_staff("Bouncer_MPFB.fbx", is_bouncer=True)
    print("Exported 3D Tuxedo Host (Waiter_MPFB.fbx) & Security Bouncer (Bouncer_MPFB.fbx)!")
