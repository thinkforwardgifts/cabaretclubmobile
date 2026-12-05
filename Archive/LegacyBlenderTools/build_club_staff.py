"""
Sculpts & exports 2 studio-grade animated 3D Club Staff characters in Blender 5.3 using MPFB2 + Official CC0 MakeHuman assets:
  1. Assets/Models/Customers/Waiter_MPFB.fbx  — Tuxedo Host / Floor Waiter (crisp matte tuxedo + bowtie + silver tray)
  2. Assets/Models/Customers/Bouncer_MPFB.fbx — Imposing Security Bouncer (crisp matte tailored black suit + REAL CC0 sculpted sunglasses!)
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


def build_staff(filename, is_bouncer=False):
    mpfb_base.clear_scene()
    tag = os.path.splitext(filename)[0]
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0
    macro["age"]    = 0.56 if is_bouncer else 0.44
    macro["muscle"] = 0.85 if is_bouncer else 0.48
    macro["weight"] = 0.72 if is_bouncer else 0.44
    macro["height"] = 0.76 if is_bouncer else 0.56
    macro["race"]   = {"asian": 0.85, "caucasian": 0.15, "african": 0.0}

    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=False, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    HumanService.set_character_skin(mpfb_base.find_asset("middleage_asian_male.mhmat" if is_bouncer else "young_asian_male.mhmat", "skins"), bm_obj, skin_type="GAMEENGINE")
    mpfb_base.enforce_pbr_roughness(bm_obj, roughness=0.56, specular=0.30)

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Staff_Rig"

    mpfb_base.attach_asset(bm_obj, "low-poly.mhclo", subdir="eyes", asset_type="Eyes", rename="Face_Eyes",
                           tint_rgb=(0.68, 0.65, 0.64), tex_tag=f"{tag}_eyes", roughness=0.14, specular=0.65)
    mpfb_base.attach_asset(bm_obj, "eyebrow004.mhclo", subdir="eyebrows", asset_type="Eyebrows", rename="Face_Eyebrows",
                           tint_rgb=(0.05, 0.04, 0.04), tex_tag=f"{tag}_brows", roughness=0.75)
    mpfb_base.attach_asset(bm_obj, "eyelashes01.mhclo", subdir="eyelashes", asset_type="Eyelashes", rename="Face_Eyelashes", roughness=0.75)
    mpfb_base.attach_asset(bm_obj, "short04.mhclo" if is_bouncer else "short01.mhclo", subdir="hair", asset_type="Hair", rename="Modular_Hair",
                           tint_rgb=(0.05, 0.04, 0.04), tex_tag=f"{tag}_hair", roughness=0.42, specular=0.40)

    suit_file = "male_elegantsuit01.mhclo" if is_bouncer else "toigo_suit_with_jacket_and_bowtie.mhclo"
    mpfb_base.attach_asset(bm_obj, suit_file, subdir="clothes", asset_type="Clothes", rename="Modular_SuitJacket",
                           roughness=0.84, specular=0.22, metallic=0.0)
    mpfb_base.attach_asset(bm_obj, "shoes03.mhclo", subdir="clothes", asset_type="Clothes", rename="Modular_Shoes",
                           roughness=0.24, specular=0.50, metallic=0.05)

    if is_bouncer:
        # REAL CC0 sculpted MakeHuman glasses tinted dark for cabaret security shades!
        mpfb_base.attach_asset(bm_obj, "spamrakuen_sagerfrogs_glasses_01.mhclo", subdir="clothes", asset_type="Clothes",
                               rename="Prop_BouncerShades", tint_rgb=(0.05, 0.05, 0.07), tex_tag="Bouncer_shades",
                               solid_satin=True, roughness=0.10, specular=0.80, metallic=0.40)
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
    print("Exported cabaret-grade Tuxedo Host & Security Bouncer!")
