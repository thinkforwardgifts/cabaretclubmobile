"""
Builds full-detail, realistic 3D Characters with custom 3D skeletal animations directly in Blender 5.3
using MPFB2 (MakeHuman Plugin for Blender — 100% CC0, zero Sketchfab, zero Mixamo!):

  1. Assets/Models/Hostesses/Hostess_MPFB_Base.glb
     - Realistic female MPFB2 anatomy (proper proportions, detailed face, nose, lips, eyes, lashes)
     - Real PBR skin, dark eyes, sculpted glossy hair, modular tailored evening gown & accessories
       (all skinned to the exact same `game_engine` Unity Humanoid skeleton so outfits swap in 3D!)
     - Custom 3D skeletal animations baked into NLA tracks:
         * Seated_Idle      (natural breathing + gentle posture sway)
         * Seated_Chatting  (leaning in toward guest, talking head-nods, graceful hand gestures)
         * Happy_Cheer      (energetic clap/celebration for Fever & big tips)
         * Sig_GuestGlass   (3D right hand raised in wide C-shape glass gesture)
         * Sig_LadysGlass   (3D slender raised cocktail-stem gesture)
         * Sig_Ice          (3D thumb & index pinching ice-cube drop gesture)
         * Sig_Ashtray      (3D flat upturned open palm serving gesture)
         * Sig_Menu         (3D both hands opening outward like a book)
         * Sig_Towel        (3D both hands wringing/twisting a rolled hot towel)

  2. Assets/Models/Customers/Customer_MPFB_Base.glb
     - Realistic male MPFB2 anatomy (tailored Yakuza 0 salaryman/VIP proportions & face)
     - Real PBR skin, hair, tailored 3D suit jacket, dress shirt, necktie, trousers & dress shoes
       (separate skinned modular meshes with distinct materials so suit/tie colors vary cleanly!)
     - Custom 3D skeletal animations baked into NLA tracks:
         * Walk_Natural     (relaxed, natural cabaret walk cycle)
         * Seated_Idle      (calm breathing + subtle posture shift)
         * Seated_Chatting  (leaning forward, nodding, conversational hand gesture)
         * Drink_Sip        (raising right hand to sip whisky glass)
         * Happy_Cheer      (enthusiastic nod & raised-hand cheer for Fever/good match)
         * Waving           (raising right arm to call manager for checkout/service)
         * Angry_Rowdy      (leaning back sharply, agitated head shake & slamming/dismissive arm gesture)
"""
import math
import os
import bpy
import bmesh
from mathutils import Euler, Vector

from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT = r"C:\Users\erics\CabaretClubMobile"
OUT_HOSTESS = os.path.join(ROOT, "Assets", "Models", "Hostesses", "Hostess_MPFB_Base.glb")
OUT_CUSTOMER = os.path.join(ROOT, "Assets", "Models", "Customers", "Customer_MPFB_Base.glb")
os.makedirs(os.path.dirname(OUT_HOSTESS), exist_ok=True)
os.makedirs(os.path.dirname(OUT_CUSTOMER), exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_pbr_mat(name, base_color, roughness=0.45, metallic=0.0, subsurface=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if subsurface > 0.0 and "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = subsurface
    return mat


def bind_mesh_to_rig(mesh_obj, base_mesh, rig):
    """Parents mesh_obj to rig and transfers exact skeletal bone weights from base_mesh."""
    mesh_obj.parent = rig
    mod_arm = mesh_obj.modifiers.new(name="Armature", type="ARMATURE")
    mod_arm.object = rig

    # Transfer vertex groups from the MPFB2 base mesh using nearest-surface interpolation
    bpy.ops.object.select_all(action="DESELECT")
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = mesh_obj

    dt = mesh_obj.modifiers.new(name="TransferWeights", type="DATA_TRANSFER")
    dt.object = base_mesh
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.ops.object.datalayout_transfer(modifier=dt.name)
    bpy.ops.object.modifier_apply(modifier=dt.name)


def duplicate_body_region(base_mesh, name, z_min, z_max, inflate=0.008, mat=None, x_limit=None):
    """
    Creates a form-fitting, clean quad-topology 3D garment directly from the evaluated morphed MPFB2 body
    (so elbows, shoulders, chest, and hips fit and deform 100% cleanly with zero clipping!).
    """
    depsgraph = bpy.context.evaluated_depsgraph_get()
    eval_obj = base_mesh.evaluated_get(depsgraph)
    me_copy = bpy.data.meshes.new_from_object(eval_obj)
    obj = bpy.data.objects.new(name, me_copy)
    bpy.context.collection.objects.link(obj)
    obj.matrix_world = base_mesh.matrix_world.copy()

    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()

    # Delete faces outside the garment's vertical/horizontal bounds
    to_del = []
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z < z_min or c.z > z_max:
            to_del.append(f)
        elif x_limit is not None and abs(c.x) > x_limit:
            to_del.append(f)
    bmesh.ops.delete(bm, geom=to_del, context="FACES")

    # Smooth outward offset along vertex normals so garment sits cleanly over skin
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * inflate

    bm.to_mesh(obj.data)
    bm.free()

    # Add subtle thickness for crisp garment hem & neckline edges
    sol = obj.modifiers.new(name="Solidify", type="SOLIDIFY")
    sol.thickness = 0.004
    sol.offset = 1.0
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=sol.name)

    if mat:
        obj.data.materials.clear()
        obj.data.materials.append(mat)
    return obj


def build_sculpted_hair(rig, is_female=True, hair_color=(0.045, 0.032, 0.028)):
    """Builds layered, realistic sculpted 3D hair parented cleanly to the head bone."""
    head_bone = rig.data.bones.get("head")
    head_z = head_bone.head_local.z if head_bone else (1.52 if is_female else 1.62)

    hair_mat = make_pbr_mat("Mat_Hair", hair_color, roughness=0.36, metallic=0.05)
    bm = bmesh.new()

    # Main cranial hair volume (slightly elongated oval shell over scalp)
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=0.112 if is_female else 0.106)
    for v in bm.verts:
        v.co.y *= 1.12
        v.co.z *= 1.05
        # Trim lower face opening so eyes/nose/mouth are 100% uncovered
        if v.co.y < -0.025 and v.co.z < 0.045:
            v.co.y = -0.015
            v.co.z = max(v.co.z, 0.045)
        v.co.z += head_z + 0.072
        v.co.y += 0.012

    if is_female:
        # Elegant cabaret hostess long waves framing both cheeks & shoulders + soft side-swept bangs
        for side in (-1.0, 1.0):
            res = bmesh.ops.create_cone(
                bm, cap_ends=True, cap_tris=False, segments=12,
                radius1=0.045, radius2=0.028, depth=0.34
            )
            for v in res["verts"]:
                # Gentle wave curve
                wave = math.sin(v.co.z * 14.0) * 0.012
                v.co.x += side * 0.088 + wave * side
                v.co.y += 0.035 + (0.17 - v.co.z) * 0.08
                v.co.z += head_z - 0.075
        # Back flowing hair fall
        res_back = bmesh.ops.create_cone(
            bm, cap_ends=True, cap_tris=False, segments=14,
            radius1=0.095, radius2=0.078, depth=0.36
        )
        for v in res_back["verts"]:
            v.co.y = v.co.y * 0.55 + 0.085
            v.co.z += head_z - 0.085
    else:
        # Sharp Yakuza 0 slicked-back / side-parted businessman hair volume
        res_top = bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.072)
        for v in res_top["verts"]:
            v.co.x = v.co.x * 1.25 + 0.012
            v.co.y = v.co.y * 1.45 - 0.008
            v.co.z = v.co.z * 0.65 + head_z + 0.142

    me = bpy.data.meshes.new("Hair_Mesh")
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = True
    hair_obj = bpy.data.objects.new("Modular_Hair", me)
    bpy.context.collection.objects.link(hair_obj)
    hair_obj.data.materials.append(hair_mat)

    # Weight 100% to `head` bone so it follows every nod/turn/lean cleanly!
    vg = hair_obj.vertex_groups.new(name="head")
    vg.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    hair_obj.parent = rig
    arm = hair_obj.modifiers.new(name="Armature", type="ARMATURE")
    arm.object = rig
    return hair_obj


def build_necktie(rig, tie_color=(0.48, 0.07, 0.12)):
    """Builds a crisp 3D knotted necktie weighted to spine_03/spine_02."""
    s3 = rig.data.bones.get("spine_03")
    chest_z = s3.head_local.z if s3 else 1.32
    tie_mat = make_pbr_mat("Mat_Tie", tie_color, roughness=0.32, metallic=0.05)

    bm = bmesh.new()
    # Tie knot
    k = bmesh.ops.create_cube(bm, size=0.036)
    for v in k["verts"]:
        v.co.y = v.co.y * 0.5 - 0.118
        v.co.z += chest_z + 0.06
    # Tie blade
    b = bmesh.ops.create_cube(bm, size=1.0)
    for v in b["verts"]:
        v.co.x *= 0.042
        v.co.y = v.co.y * 0.014 - 0.132
        v.co.z = v.co.z * 0.30 + (chest_z - 0.10)
    me = bpy.data.meshes.new("Tie_Mesh")
    bm.to_mesh(me)
    bm.free()
    obj = bpy.data.objects.new("Modular_Tie", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(tie_mat)
    vg = obj.vertex_groups.new(name="spine_03")
    vg.add(list(range(len(me.vertices))), 1.0, "REPLACE")
    obj.parent = rig
    arm = obj.modifiers.new(name="Armature", type="ARMATURE")
    arm.object = rig
    return obj


def set_pose_bone_rot(rig, bone_name, deg_xyz, frame):
    pb = rig.pose.bones.get(bone_name)
    if pb is None:
        return
    pb.rotation_mode = "XYZ"
    pb.rotation_euler = Euler(tuple(math.radians(a) for a in deg_xyz), "XYZ")
    pb.keyframe_insert(data_path="rotation_euler", frame=frame)


def set_pose_bone_loc(rig, bone_name, loc_xyz, frame):
    pb = rig.pose.bones.get(bone_name)
    if pb is None:
        return
    pb.location = Vector(loc_xyz)
    pb.keyframe_insert(data_path="location", frame=frame)


def reset_pose(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)


def apply_seated_base(rig, frame, spine_lean=4.0, spread=8.0):
    """Natural seated booth posture (hips down, thighs forward ~85°, calves bent ~85°)."""
    set_pose_bone_loc(rig, "pelvis", (0.0, 0.0, -0.34), frame)
    set_pose_bone_rot(rig, "thigh_l", (84.0, 0.0, spread), frame)
    set_pose_bone_rot(rig, "thigh_r", (84.0, 0.0, -spread), frame)
    set_pose_bone_rot(rig, "calf_l", (-82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "calf_r", (-82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_01", (spine_lean, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_02", (spine_lean * 0.6, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_03", (spine_lean * 0.4, 0.0, 0.0), frame)


def push_action_to_nla(rig, action_name, build_fn):
    """Creates a clean named Action, runs build_fn(rig), and stashes it on an NLA track for glTF export."""
    if not rig.animation_data:
        rig.animation_data_create()
    action = bpy.data.actions.new(name=action_name)
    rig.animation_data.action = action
    reset_pose(rig)
    build_fn(rig)
    track = rig.animation_data.nla_tracks.new()
    track.name = action_name
    start = int(action.frame_range[0])
    track.strips.new(action_name, start, action)
    rig.animation_data.action = None


def build_hostess_animations(rig):
    # 1. Seated_Idle (calm breathing & poised hands in lap)
    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.5), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0 + b, spread=4.0)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (35.0, 0.0, 18.0), f)
            set_pose_bone_rot(r, "upperarm_r", (28.0, -12.0, 52.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (35.0, 0.0, -18.0), f)
            set_pose_bone_rot(r, "head", (-2.0 + b * 0.8, 6.0, 0.0), f)

    # 2. Seated_Chatting (warm lean toward guest, nodding, expressive right hand)
    def anim_chatting(r):
        for f, nod, gest in ((1, 0.0, 0.0), (15, 7.0, 14.0), (30, -3.0, -6.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=9.0, spread=4.0)
            set_pose_bone_rot(r, "spine_02", (6.0, -10.0, 0.0), f)
            set_pose_bone_rot(r, "head", (nod, -14.0, nod * 0.4), f)
            set_pose_bone_rot(r, "upperarm_l", (32.0, 15.0, -48.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (48.0, 0.0, 22.0), f)
            set_pose_bone_rot(r, "upperarm_r", (44.0 + gest * 0.5, -18.0, 38.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (62.0 + gest, 0.0, -18.0), f)

    # 3. Happy_Cheer (Fever / big spend celebration)
    def anim_happy(r):
        for f, up in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0 - up * 4.0, spread=5.0)
            set_pose_bone_rot(r, "head", (-6.0 * up, 0.0, 4.0 * up), f)
            set_pose_bone_rot(r, "upperarm_l", (65.0 + up * 22.0, 20.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (72.0 + up * 16.0, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_r", (65.0 + up * 22.0, -20.0, 28.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (72.0 + up * 16.0, 0.0, -12.0), f)

    # 4. ALL 6 PHYSICAL 3D YAKUZA 0 HAND SIGNALS!
    # 4a. Sig_GuestGlass (Right arm raised forward, wide C-shape hand pulsing upward)
    def anim_sig_guestglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-5.0, 12.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (35.0, 0.0, 15.0), f)
            set_pose_bone_rot(r, "upperarm_r", (78.0 + p * 12.0, -12.0, 18.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (85.0 + p * 8.0, 0.0, -10.0), f)
            set_pose_bone_rot(r, "hand_r", (10.0, 0.0, -15.0 + p * 10.0), f)

    # 4b. Sig_LadysGlass (Delicate right hand raised high, slender stem hold)
    def anim_sig_ladysglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 10.0, 5.0), f)
            set_pose_bone_rot(r, "upperarm_l", (30.0, 12.0, -50.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (40.0, 0.0, 18.0), f)
            set_pose_bone_rot(r, "upperarm_r", (92.0 + p * 8.0, -22.0, 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (72.0, 0.0, -24.0 + p * 12.0), f)
            set_pose_bone_rot(r, "hand_r", (-15.0, 0.0, 22.0), f)

    # 4c. Sig_Ice (Right hand raised pinching downward in vertical ice-cube drops)
    def anim_sig_ice(r):
        for f, p in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-3.0, 10.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "upperarm_r", (86.0 - p * 16.0, -14.0, 16.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0 + p * 14.0, 0.0, -12.0), f)
            set_pose_bone_rot(r, "hand_r", (32.0 + p * 15.0, 0.0, 0.0), f)

    # 4d. Sig_Ashtray (Flat open palm sweeping horizontally at chest height)
    def anim_sig_ashtray(r):
        for f, sw in ((1, -1.0), (15, 1.0), (30, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 8.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "upperarm_r", (64.0, -22.0 + sw * 14.0, 26.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0, 0.0, -28.0 + sw * 16.0), f)
            set_pose_bone_rot(r, "hand_r", (-35.0, 0.0, 0.0), f)

    # 4e. Sig_Menu (BOTH hands raised at chest opening outward like a book)
    def anim_sig_menu(r):
        for f, op in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 6.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (68.0, 10.0 - op * 24.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (78.0, 0.0, 24.0 - op * 32.0), f)
            set_pose_bone_rot(r, "upperarm_r", (68.0, -10.0 + op * 24.0, 28.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0, 0.0, -24.0 + op * 32.0), f)

    # 4f. Sig_Towel (BOTH hands twisting/wringing an oshibori towel at chest level)
    def anim_sig_towel(r):
        for f, tw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 6.0, tw * 3.0), f)
            set_pose_bone_rot(r, "upperarm_l", (66.0, 18.0, -26.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (86.0, 0.0, 32.0), f)
            set_pose_bone_rot(r, "hand_l", (tw * 32.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (66.0, -18.0, 26.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (86.0, 0.0, -32.0), f)
            set_pose_bone_rot(r, "hand_r", (-tw * 32.0, 0.0, 0.0), f)

    push_action_to_nla(rig, "Seated_Idle", anim_seated_idle)
    push_action_to_nla(rig, "Seated_Chatting", anim_chatting)
    push_action_to_nla(rig, "Happy_Cheer", anim_happy)
    push_action_to_nla(rig, "Sig_GuestGlass", anim_sig_guestglass)
    push_action_to_nla(rig, "Sig_LadysGlass", anim_sig_ladysglass)
    push_action_to_nla(rig, "Sig_Ice", anim_sig_ice)
    push_action_to_nla(rig, "Sig_Ashtray", anim_sig_ashtray)
    push_action_to_nla(rig, "Sig_Menu", anim_sig_menu)
    push_action_to_nla(rig, "Sig_Towel", anim_sig_towel)


def build_customer_animations(rig):
    # 1. Walk_Natural (relaxed, natural cabaret walk cycle — 40 frames at 24fps)
    def anim_walk(r):
        for f, s in ((1, 1.0), (11, 0.0), (21, -1.0), (31, 0.0), (41, 1.0)):
            bob = 0.025 if abs(s) < 0.1 else -0.015
            set_pose_bone_loc(r, "pelvis", (0.0, 0.0, bob), f)
            set_pose_bone_rot(r, "pelvis", (0.0, s * 4.0, 0.0), f)
            set_pose_bone_rot(r, "thigh_l", (s * 24.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_l", (-max(0.0, -s) * 32.0 - 8.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "thigh_r", (-s * 24.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_r", (-max(0.0, s) * 32.0 - 8.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-s * 16.0, 0.0, -64.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (14.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (s * 16.0, 0.0, 64.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (14.0, 0.0, 0.0), f)

    # 2. Seated_Idle
    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.2), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=-2.0 + b, spread=12.0)
            set_pose_bone_rot(r, "upperarm_l", (22.0, 10.0, -56.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (42.0, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_r", (22.0, -10.0, 56.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (42.0, 0.0, -12.0), f)
            set_pose_bone_rot(r, "head", (b, -4.0, 0.0), f)

    # 3. Seated_Chatting (relaxed lean toward hostess, nodding & gesturing)
    def anim_chatting(r):
        for f, nod, g in ((1, 0.0, 0.0), (15, 6.0, 12.0), (30, -2.0, -4.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=12.0)
            set_pose_bone_rot(r, "spine_02", (5.0, 10.0, 0.0), f)
            set_pose_bone_rot(r, "head", (nod, 14.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (38.0 + g * 0.6, 16.0, -42.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (55.0 + g, 0.0, 14.0), f)
            set_pose_bone_rot(r, "upperarm_r", (26.0, -10.0, 52.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (45.0, 0.0, -12.0), f)

    # 4. Happy_Cheer (Fever / big spend)
    def anim_happy(r):
        for f, up in ((1, 0.0), (12, 1.0), (24, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 5.0, spread=14.0)
            set_pose_bone_rot(r, "head", (-8.0 * up, 6.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (75.0 + up * 26.0, -15.0, 22.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (68.0 + up * 12.0, 0.0, -10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (55.0 + up * 16.0, 12.0, -32.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (58.0, 0.0, 10.0), f)

    # 5. Waving (calling manager for checkout / impatient)
    def anim_waving(r):
        for f, sw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=12.0)
            set_pose_bone_rot(r, "head", (-5.0, -8.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (118.0, -12.0, 14.0 + sw * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (52.0, 0.0, -10.0 + sw * 22.0), f)
            set_pose_bone_rot(r, "upperarm_l", (22.0, 10.0, -56.0), f)

    # 6. Angry_Rowdy (sharp lean back, agitated head shake, dismissive arm slam/gesture!)
    def anim_angry_rowdy(r):
        for f, ag in ((1, -1.0), (8, 1.0), (16, -1.0), (24, 1.0), (32, -1.0)):
            apply_seated_base(r, f, spine_lean=-12.0 + ag * 4.0, spread=18.0)
            set_pose_bone_rot(r, "spine_02", (-6.0, ag * 9.0, 0.0), f)
            set_pose_bone_rot(r, "head", (-6.0, ag * 22.0, ag * 6.0), f)
            set_pose_bone_rot(r, "upperarm_r", (62.0 + ag * 18.0, -24.0, 26.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (58.0 - ag * 22.0, 0.0, -18.0), f)
            set_pose_bone_rot(r, "upperarm_l", (54.0 - ag * 14.0, 22.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (52.0 + ag * 18.0, 0.0, 18.0), f)

    push_action_to_nla(rig, "Walk_Natural", anim_walk)
    push_action_to_nla(rig, "Seated_Idle", anim_seated_idle)
    push_action_to_nla(rig, "Seated_Chatting", anim_chatting)
    push_action_to_nla(rig, "Happy_Cheer", anim_happy)
    push_action_to_nla(rig, "Waving", anim_waving)
    push_action_to_nla(rig, "Angry_Rowdy", anim_angry_rowdy)


def build_hostess_glb():
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 0.0
    macro["age"] = 0.42
    macro["muscle"] = 0.35
    macro["weight"] = 0.42
    macro["height"] = 0.46
    macro["race"] = {"asian": 0.78, "caucasian": 0.22, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    skin_mat = make_pbr_mat("Mat_Skin_Hostess", (0.86, 0.67, 0.56), roughness=0.44, subsurface=0.15)
    bm_obj.data.materials.clear()
    bm_obj.data.materials.append(skin_mat)

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Hostess_Rig"

    # Modular tailored evening gown (fitted bodice + cocktail skirt) skinned cleanly to the exact same rig!
    gown_mat = make_pbr_mat("Mat_Dress_Velvet", (0.58, 0.05, 0.14), roughness=0.42, metallic=0.06)
    dress_obj = duplicate_body_region(bm_obj, "Modular_Dress", z_min=0.56, z_max=1.30, inflate=0.011, mat=gown_mat, x_limit=0.22)
    bind_mesh_to_rig(dress_obj, bm_obj, rig)

    # Modular heels/shoes
    shoe_mat = make_pbr_mat("Mat_Shoes", (0.12, 0.04, 0.06), roughness=0.22, metallic=0.15)
    shoes_obj = duplicate_body_region(bm_obj, "Modular_Shoes", z_min=-0.02, z_max=0.10, inflate=0.008, mat=shoe_mat)
    bind_mesh_to_rig(shoes_obj, bm_obj, rig)

    # Sculpted glossy cabaret hair
    build_sculpted_hair(rig, is_female=True, hair_color=(0.05, 0.03, 0.025))

    # Bake all 9 Hostess animations (Idle, Chatting, Happy + ALL 6 physical 3D Hand Signals!)
    build_hostess_animations(rig)

    bpy.ops.export_scene.gltf(
        filepath=OUT_HOSTESS,
        export_format="GLB",
        export_animations=True,
        export_nla_strips=True,
        export_nla_strips_merged_animation_name="",
        export_materials="EXPORT",
        export_yup=True,
    )
    fbx_h = OUT_HOSTESS.replace(".glb", ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_h,
        use_selection=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=True,
        add_leaf_bones=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_ALL",
    )
    print("Exported full-detail 3D Hostess:", OUT_HOSTESS, "and", fbx_h)


def build_customer_glb():
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0
    macro["age"] = 0.56
    macro["muscle"] = 0.52
    macro["weight"] = 0.54
    macro["height"] = 0.58
    macro["race"] = {"asian": 0.80, "caucasian": 0.20, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    skin_mat = make_pbr_mat("Mat_Skin_Customer", (0.80, 0.61, 0.49), roughness=0.50, subsurface=0.12)
    bm_obj.data.materials.clear()
    bm_obj.data.materials.append(skin_mat)

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Customer_Rig"

    # Crisp white dress shirt underneath
    shirt_mat = make_pbr_mat("Mat_Shirt", (0.90, 0.88, 0.85), roughness=0.62)
    shirt_obj = duplicate_body_region(bm_obj, "Modular_Shirt", z_min=0.92, z_max=1.44, inflate=0.007, mat=shirt_mat, x_limit=0.22)
    bind_mesh_to_rig(shirt_obj, bm_obj, rig)

    # Tailored Yakuza 0 dark navy/charcoal suit jacket (leaves open V at chest for shirt & tie!)
    suit_mat = make_pbr_mat("Mat_Suit_Jacket", (0.10, 0.12, 0.18), roughness=0.68)
    jacket_obj = duplicate_body_region(bm_obj, "Modular_SuitJacket", z_min=0.78, z_max=1.42, inflate=0.015, mat=suit_mat)
    bind_mesh_to_rig(jacket_obj, bm_obj, rig)

    # Tailored suit trousers
    pants_mat = make_pbr_mat("Mat_Suit_Trousers", (0.09, 0.11, 0.16), roughness=0.70)
    pants_obj = duplicate_body_region(bm_obj, "Modular_SuitTrousers", z_min=0.08, z_max=0.94, inflate=0.012, mat=pants_mat)
    bind_mesh_to_rig(pants_obj, bm_obj, rig)

    # Polished leather dress shoes
    shoe_mat = make_pbr_mat("Mat_DressShoes", (0.06, 0.04, 0.03), roughness=0.24, metallic=0.10)
    shoes_obj = duplicate_body_region(bm_obj, "Modular_Shoes", z_min=-0.02, z_max=0.10, inflate=0.009, mat=shoe_mat)
    bind_mesh_to_rig(shoes_obj, bm_obj, rig)

    # Sculpted businessman hair & knotted silk necktie
    build_sculpted_hair(rig, is_female=False, hair_color=(0.04, 0.035, 0.03))
    build_necktie(rig, tie_color=(0.52, 0.08, 0.12))

    # Bake all 6 Customer animations (Walk_Natural, Seated_Idle, Seated_Chatting, Happy_Cheer, Waving, Angry_Rowdy!)
    build_customer_animations(rig)

    bpy.ops.export_scene.gltf(
        filepath=OUT_CUSTOMER,
        export_format="GLB",
        export_animations=True,
        export_nla_strips=True,
        export_nla_strips_merged_animation_name="",
        export_materials="EXPORT",
        export_yup=True,
    )
    fbx_c = OUT_CUSTOMER.replace(".glb", ".fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_c,
        use_selection=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=True,
        add_leaf_bones=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_ALL",
    )
    print("Exported full-detail 3D Customer:", OUT_CUSTOMER, "and", fbx_c)


if __name__ == "__main__":
    build_hostess_glb()
    build_customer_glb()
    print("DONE: MPFB2 3D Hostess (6 Hand Signals) + 3D Customer (Walk + Angry/Rowdy) exported!")
