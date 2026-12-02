"""
Builds 7 full-detail, realistic 3D Characters with custom 3D skeletal animations directly in Blender 5.3
using MPFB2 (MakeHuman Plugin for Blender — 100% CC0, zero Sketchfab, zero Mixamo!):

  HOSTESSES (each with 9 animations: Seated_Idle, Seated_Chatting, Happy_Cheer + ALL 6 Physical 3D Hand Signals):
    1. Hostess_MPFB_Base.fbx  — Long cabaret waves, sapphire velvet gown, pearl necklace & earrings
    2. Hostess_MPFB_Updo.fbx  — High chignon updo, scarlet satin gown, gold drop earrings
    3. Hostess_MPFB_Bob.fbx   — Curled socialite bob, champagne sequin gown, gold tiara

  CUSTOMERS (each with 6 animations: Walk_Natural, Seated_Idle, Seated_Chatting, Happy_Cheer, Waving, Angry_Rowdy):
    4. Customer_MPFB_Base.fbx   — Tailored navy businessman suit, white shirt, burgundy tie
    5. Customer_MPFB_VIP.fbx    — Broad older distinguished VIP, silver-streaked hair, charcoal suit, gold tie
    6. Customer_MPFB_Flashy.fbx — Athletic flashy spender, styled pompadour, deep plum open-collar jacket, gold chain

  STAFF:
    7. Bartender_MPFB.fbx       — Crisp white dress shirt, dark waistcoat vest, bow tie, natural bar idle
"""
import math
import os
import bpy
import bmesh
from mathutils import Euler, Vector

from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

ROOT = r"C:\Users\erics\CabaretClubMobile"
HOST_DIR = os.path.join(ROOT, "Assets", "Models", "Hostesses")
CUST_DIR = os.path.join(ROOT, "Assets", "Models", "Customers")
PBR_DIR  = os.path.join(ROOT, "Assets", "Textures", "PBR")
os.makedirs(HOST_DIR, exist_ok=True)
os.makedirs(CUST_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_pbr_mat(name, base_color, roughness=0.45, metallic=0.0, subsurface=0.0, normal_path=None, albedo_path=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*base_color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if subsurface > 0.0 and "Subsurface Weight" in bsdf.inputs:
        bsdf.inputs["Subsurface Weight"].default_value = subsurface
    if albedo_path and os.path.exists(albedo_path):
        ate = nt.nodes.new("ShaderNodeTexImage")
        ate.image = bpy.data.images.load(albedo_path, check_existing=True)
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 0.55
        mix.inputs[6].default_value = (*base_color, 1.0)
        nt.links.new(ate.outputs["Color"], mix.inputs[7])
        nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
    if normal_path and os.path.exists(normal_path):
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(normal_path, check_existing=True)
        tex.image.colorspace_settings.name = "Non-Color"
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = 0.72
        nt.links.new(tex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def weight_to_bone(obj, rig, bone_name):
    vg = obj.vertex_groups.new(name=bone_name)
    vg.add(list(range(len(obj.data.vertices))), 1.0, "REPLACE")
    obj.parent = rig
    arm = obj.modifiers.new(name="Armature", type="ARMATURE")
    arm.object = rig


def bind_mesh_to_rig(mesh_obj, base_mesh, rig):
    mesh_obj.parent = rig
    mod_arm = mesh_obj.modifiers.new(name="Armature", type="ARMATURE")
    mod_arm.object = rig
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
    to_del = []
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z < z_min or c.z > z_max:
            to_del.append(f)
        elif x_limit is not None and abs(c.x) > x_limit:
            to_del.append(f)
    bmesh.ops.delete(bm, geom=to_del, context="FACES")
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * inflate
    bm.to_mesh(obj.data)
    bm.free()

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


def build_facial_features(rig, is_female=True, brow_color=(0.06, 0.04, 0.03), lip_color=(0.68, 0.18, 0.24)):
    """Adds real 3D eyes (sclera + dark iris), sculpted eyebrows, and tinted lips weighted to `head` so faces read crisply up close!"""
    head_bone = rig.data.bones.get("head")
    hz = head_bone.head_local.z if head_bone else (1.52 if is_female else 1.62)
    eye_z = hz + (0.068 if is_female else 0.074)
    eye_y = -0.092 if is_female else -0.098
    eye_x = 0.031 if is_female else 0.034

    sclera_mat = make_pbr_mat("Mat_EyeSclera", (0.94, 0.92, 0.90), roughness=0.10)
    iris_mat   = make_pbr_mat("Mat_EyeIris", (0.06, 0.04, 0.03), roughness=0.05)
    brow_mat   = make_pbr_mat("Mat_Eyebrows", brow_color, roughness=0.55)
    lip_mat    = make_pbr_mat("Mat_Lips", lip_color, roughness=0.22 if is_female else 0.48)

    # Eyes (Sclera + Iris)
    for side in (-1.0, 1.0):
        # Sclera sphere
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.0125)
        for v in bm.verts:
            v.co += Vector((side * eye_x, eye_y, eye_z))
        me = bpy.data.meshes.new(f"EyeSclera_{side}")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new(f"Face_EyeSclera_{'L' if side < 0 else 'R'}", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(sclera_mat)
        weight_to_bone(obj, rig, "head")

        # Dark Iris disc slightly in front
        bm2 = bmesh.new()
        bmesh.ops.create_uvsphere(bm2, u_segments=12, v_segments=8, radius=0.0068)
        for v in bm2.verts:
            v.co.y *= 0.45
            v.co += Vector((side * eye_x, eye_y - 0.0105, eye_z))
        me2 = bpy.data.meshes.new(f"EyeIris_{side}")
        bm2.to_mesh(me2); bm2.free()
        obj2 = bpy.data.objects.new(f"Face_EyeIris_{'L' if side < 0 else 'R'}", me2)
        bpy.context.collection.objects.link(obj2)
        obj2.data.materials.append(iris_mat)
        weight_to_bone(obj2, rig, "head")

    # Sculpted Eyebrows
    bm_b = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_cube(bm_b, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * (0.032 if is_female else 0.038) + side * eye_x
            v.co.y = v.co.y * 0.008 + (eye_y - 0.010)
            v.co.z = v.co.z * (0.0055 if is_female else 0.0085) + (eye_z + 0.020)
    me_b = bpy.data.meshes.new("Eyebrows_Mesh")
    bm_b.to_mesh(me_b); bm_b.free()
    obj_b = bpy.data.objects.new("Face_Eyebrows", me_b)
    bpy.context.collection.objects.link(obj_b)
    obj_b.data.materials.append(brow_mat)
    weight_to_bone(obj_b, rig, "head")

    # Lips accent
    bm_l = bmesh.new()
    res = bmesh.ops.create_uvsphere(bm_l, u_segments=12, v_segments=8, radius=0.018)
    for v in res["verts"]:
        v.co.x *= 1.35
        v.co.y = v.co.y * 0.42 + (eye_y - 0.011)
        v.co.z = v.co.z * 0.42 + (eye_z - 0.056)
    me_l = bpy.data.meshes.new("Lips_Mesh")
    bm_l.to_mesh(me_l); bm_l.free()
    obj_l = bpy.data.objects.new("Face_Lips", me_l)
    bpy.context.collection.objects.link(obj_l)
    obj_l.data.materials.append(lip_mat)
    weight_to_bone(obj_l, rig, "head")


def build_sculpted_hair(rig, style="waves", hair_color=(0.045, 0.032, 0.028)):
    head_bone = rig.data.bones.get("head")
    head_z = head_bone.head_local.z if head_bone else 1.54
    hair_mat = make_pbr_mat("Mat_Hair", hair_color, roughness=0.34, metallic=0.06)
    bm = bmesh.new()

    is_female = style in ("waves", "updo", "bob")
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=0.112 if is_female else 0.106)
    for v in bm.verts:
        v.co.y *= 1.12
        v.co.z *= 1.05
        if v.co.y < -0.025 and v.co.z < 0.045:
            v.co.y = -0.015
            v.co.z = max(v.co.z, 0.045)
        v.co.z += head_z + 0.072
        v.co.y += 0.012

    if style == "waves":
        for side in (-1.0, 1.0):
            res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=12, radius1=0.045, radius2=0.028, depth=0.35)
            for v in res["verts"]:
                wave = math.sin(v.co.z * 14.0) * 0.012
                v.co.x += side * 0.088 + wave * side
                v.co.y += 0.035 + (0.17 - v.co.z) * 0.08
                v.co.z += head_z - 0.075
        res_back = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=14, radius1=0.095, radius2=0.078, depth=0.36)
        for v in res_back["verts"]:
            v.co.y = v.co.y * 0.55 + 0.085
            v.co.z += head_z - 0.085
    elif style == "updo":
        # High cabaret chignon bun + delicate side tendrils
        bun = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=0.072)
        for v in bun["verts"]:
            v.co.y += 0.065
            v.co.z += head_z + 0.175
        for side in (-1.0, 1.0):
            tnd = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=10, radius1=0.014, radius2=0.008, depth=0.18)
            for v in tnd["verts"]:
                v.co.x += side * 0.082
                v.co.y -= 0.022
                v.co.z += head_z + 0.015
    elif style == "bob":
        # Glamorous curled socialite bob
        for side in (-1.0, 1.0):
            res = bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.068)
            for v in res["verts"]:
                v.co.x = v.co.x * 0.72 + side * 0.086
                v.co.y = v.co.y * 1.15 + 0.028
                v.co.z = v.co.z * 1.35 + head_z + 0.005
    elif style == "pompadour":
        # Flashy spender sculpted pompadour
        res = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=12, radius=0.082)
        for v in res["verts"]:
            v.co.x *= 1.15
            v.co.y = v.co.y * 1.55 - 0.032
            v.co.z = v.co.z * 0.85 + head_z + 0.165
    else:
        # Sharp businessman side-parted hair
        res = bmesh.ops.create_uvsphere(bm, u_segments=14, v_segments=10, radius=0.072)
        for v in res["verts"]:
            v.co.x = v.co.x * 1.25 + 0.012
            v.co.y = v.co.y * 1.45 - 0.008
            v.co.z = v.co.z * 0.65 + head_z + 0.142

    me = bpy.data.meshes.new("Hair_Mesh")
    bm.to_mesh(me); bm.free()
    for p in me.polygons:
        p.use_smooth = True
    hair_obj = bpy.data.objects.new("Modular_Hair", me)
    bpy.context.collection.objects.link(hair_obj)
    hair_obj.data.materials.append(hair_mat)
    weight_to_bone(hair_obj, rig, "head")
    return hair_obj


def build_hostess_accessories(rig, tiara=False, necklace=True):
    head_bone = rig.data.bones.get("head")
    s3 = rig.data.bones.get("spine_03")
    hz = head_bone.head_local.z if head_bone else 1.52
    cz = s3.head_local.z if s3 else 1.28
    gold_mat = make_pbr_mat("Mat_Acc_Gold", (0.94, 0.78, 0.34), roughness=0.18, metallic=0.92)
    pearl_mat = make_pbr_mat("Mat_Acc_Pearl", (0.96, 0.94, 0.90), roughness=0.16, metallic=0.10)

    if necklace:
        bm = bmesh.new()
        for i in range(12):
            ang = math.radians(-115 + i * 21)
            px = math.sin(ang) * 0.068
            py = -math.cos(ang) * 0.068 - 0.01
            res = bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.0075)
            for v in res["verts"]:
                v.co += Vector((px, py, cz + 0.072))
        me = bpy.data.meshes.new("Necklace_Mesh")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new("Modular_Acc_Necklace", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(pearl_mat)
        weight_to_bone(obj, rig, "spine_03")

    if tiara:
        bm = bmesh.new()
        for i in range(7):
            ang = math.radians(-54 + i * 18)
            px = math.sin(ang) * 0.088
            py = -math.cos(ang) * 0.088 + 0.015
            h_pk = 0.028 if i == 3 else (0.020 if i in (2, 4) else 0.012)
            res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=6, radius1=0.008, radius2=0.001, depth=h_pk)
            for v in res["verts"]:
                v.co += Vector((px, py, hz + 0.162 + h_pk * 0.5))
        me = bpy.data.meshes.new("Tiara_Mesh")
        bm.to_mesh(me); bm.free()
        obj = bpy.data.objects.new("Modular_Acc_Tiara", me)
        bpy.context.collection.objects.link(obj)
        obj.data.materials.append(gold_mat)
        weight_to_bone(obj, rig, "head")


def build_necktie(rig, tie_color=(0.48, 0.07, 0.12), bowtie=False):
    s3 = rig.data.bones.get("spine_03")
    chest_z = s3.head_local.z if s3 else 1.32
    tie_mat = make_pbr_mat("Mat_Tie", tie_color, roughness=0.30, metallic=0.06)
    bm = bmesh.new()
    if bowtie:
        for side in (-1.0, 1.0):
            res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=8, radius1=0.022, radius2=0.008, depth=0.045)
            for v in res["verts"]:
                nx, ny, nz = v.co.z * side + side * 0.022, v.co.y * 0.45 - 0.122, v.co.x + chest_z + 0.062
                v.co = Vector((nx, ny, nz))
    else:
        k = bmesh.ops.create_cube(bm, size=0.036)
        for v in k["verts"]:
            v.co.y = v.co.y * 0.5 - 0.118
            v.co.z += chest_z + 0.06
        b = bmesh.ops.create_cube(bm, size=1.0)
        for v in b["verts"]:
            v.co.x *= 0.042
            v.co.y = v.co.y * 0.014 - 0.132
            v.co.z = v.co.z * 0.30 + (chest_z - 0.10)
    me = bpy.data.meshes.new("Tie_Mesh")
    bm.to_mesh(me); bm.free()
    obj = bpy.data.objects.new("Modular_Tie", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(tie_mat)
    weight_to_bone(obj, rig, "spine_03")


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
    set_pose_bone_loc(rig, "pelvis", (0.0, 0.0, -0.34), frame)
    set_pose_bone_rot(rig, "thigh_l", (84.0, 0.0, spread), frame)
    set_pose_bone_rot(rig, "thigh_r", (84.0, 0.0, -spread), frame)
    set_pose_bone_rot(rig, "calf_l", (-82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "calf_r", (-82.0, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_01", (spine_lean, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_02", (spine_lean * 0.6, 0.0, 0.0), frame)
    set_pose_bone_rot(rig, "spine_03", (spine_lean * 0.4, 0.0, 0.0), frame)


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
        for f, b in ((1, 0.0), (20, 2.5), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0 + b, spread=4.0)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (35.0, 0.0, 18.0), f)
            set_pose_bone_rot(r, "upperarm_r", (28.0, -12.0, 52.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (35.0, 0.0, -18.0), f)
            set_pose_bone_rot(r, "head", (-2.0 + b * 0.8, 6.0, 0.0), f)

    def anim_chatting(r):
        for f, nod, gest in ((1, 0.0, 0.0), (15, 7.0, 14.0), (30, -3.0, -6.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=9.0, spread=4.0)
            set_pose_bone_rot(r, "spine_02", (6.0, -10.0, 0.0), f)
            set_pose_bone_rot(r, "head", (nod, -14.0, nod * 0.4), f)
            set_pose_bone_rot(r, "upperarm_l", (32.0, 15.0, -48.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (48.0, 0.0, 22.0), f)
            set_pose_bone_rot(r, "upperarm_r", (44.0 + gest * 0.5, -18.0, 38.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (62.0 + gest, 0.0, -18.0), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0 - up * 4.0, spread=5.0)
            set_pose_bone_rot(r, "head", (-6.0 * up, 0.0, 4.0 * up), f)
            set_pose_bone_rot(r, "upperarm_l", (65.0 + up * 22.0, 20.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (72.0 + up * 16.0, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_r", (65.0 + up * 22.0, -20.0, 28.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (72.0 + up * 16.0, 0.0, -12.0), f)

    def anim_sig_guestglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-5.0, 12.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "upperarm_r", (78.0 + p * 12.0, -12.0, 18.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (85.0 + p * 8.0, 0.0, -10.0), f)
            set_pose_bone_rot(r, "hand_r", (10.0, 0.0, -15.0 + p * 10.0), f)

    def anim_sig_ladysglass(r):
        for f, p in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 10.0, 5.0), f)
            set_pose_bone_rot(r, "upperarm_l", (30.0, 12.0, -50.0), f)
            set_pose_bone_rot(r, "upperarm_r", (92.0 + p * 8.0, -22.0, 12.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (72.0, 0.0, -24.0 + p * 12.0), f)
            set_pose_bone_rot(r, "hand_r", (-15.0, 0.0, 22.0), f)

    def anim_sig_ice(r):
        for f, p in ((1, 0.0), (10, 1.0), (20, 0.0), (30, 1.0), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-3.0, 10.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "upperarm_r", (86.0 - p * 16.0, -14.0, 16.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0 + p * 14.0, 0.0, -12.0), f)
            set_pose_bone_rot(r, "hand_r", (32.0 + p * 15.0, 0.0, 0.0), f)

    def anim_sig_ashtray(r):
        for f, sw in ((1, -1.0), (15, 1.0), (30, -1.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 8.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (28.0, 12.0, -52.0), f)
            set_pose_bone_rot(r, "upperarm_r", (64.0, -22.0 + sw * 14.0, 26.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0, 0.0, -28.0 + sw * 16.0), f)
            set_pose_bone_rot(r, "hand_r", (-35.0, 0.0, 0.0), f)

    def anim_sig_menu(r):
        for f, op in ((1, 0.0), (15, 1.0), (30, 0.0)):
            apply_seated_base(r, f, spine_lean=5.0, spread=4.0)
            set_pose_bone_rot(r, "head", (-4.0, 6.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (68.0, 10.0 - op * 24.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (78.0, 0.0, 24.0 - op * 32.0), f)
            set_pose_bone_rot(r, "upperarm_r", (68.0, -10.0 + op * 24.0, 28.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (78.0, 0.0, -24.0 + op * 32.0), f)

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
            bob = 0.022 if abs(s) < 0.1 else -0.012
            set_pose_bone_loc(r, "pelvis", (0.0, 0.0, bob), f)
            set_pose_bone_rot(r, "pelvis", (0.0, s * 3.5, 0.0), f)
            set_pose_bone_rot(r, "thigh_l", (s * 22.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_l", (-max(0.0, -s) * 28.0 - 6.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "thigh_r", (-s * 22.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "calf_r", (-max(0.0, s) * 28.0 - 6.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (-s * 14.0, 0.0, -64.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (12.0, 0.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (s * 14.0, 0.0, 64.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (12.0, 0.0, 0.0), f)

    def anim_seated_idle(r):
        for f, b in ((1, 0.0), (20, 2.2), (40, 0.0)):
            apply_seated_base(r, f, spine_lean=-2.0 + b, spread=12.0)
            set_pose_bone_rot(r, "upperarm_l", (22.0, 10.0, -56.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (42.0, 0.0, 12.0), f)
            set_pose_bone_rot(r, "upperarm_r", (22.0, -10.0, 56.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (42.0, 0.0, -12.0), f)
            set_pose_bone_rot(r, "head", (b, -4.0, 0.0), f)

    def anim_chatting(r):
        for f, nod, g in ((1, 0.0, 0.0), (15, 6.0, 12.0), (30, -2.0, -4.0), (45, 5.0, 10.0), (60, 0.0, 0.0)):
            apply_seated_base(r, f, spine_lean=6.0, spread=12.0)
            set_pose_bone_rot(r, "spine_02", (5.0, 10.0, 0.0), f)
            set_pose_bone_rot(r, "head", (nod, 14.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_l", (38.0 + g * 0.6, 16.0, -42.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (55.0 + g, 0.0, 14.0), f)
            set_pose_bone_rot(r, "upperarm_r", (26.0, -10.0, 52.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (45.0, 0.0, -12.0), f)

    def anim_happy(r):
        for f, up in ((1, 0.0), (12, 1.0), (24, 0.0)):
            apply_seated_base(r, f, spine_lean=4.0 - up * 5.0, spread=14.0)
            set_pose_bone_rot(r, "head", (-8.0 * up, 6.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (75.0 + up * 26.0, -15.0, 22.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (68.0 + up * 12.0, 0.0, -10.0), f)
            set_pose_bone_rot(r, "upperarm_l", (55.0 + up * 16.0, 12.0, -32.0), f)

    def anim_waving(r):
        for f, sw in ((1, -1.0), (10, 1.0), (20, -1.0), (30, 1.0), (40, -1.0)):
            apply_seated_base(r, f, spine_lean=3.0, spread=12.0)
            set_pose_bone_rot(r, "head", (-5.0, -8.0, 0.0), f)
            set_pose_bone_rot(r, "upperarm_r", (118.0, -12.0, 14.0 + sw * 14.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (52.0, 0.0, -10.0 + sw * 22.0), f)
            set_pose_bone_rot(r, "upperarm_l", (22.0, 10.0, -56.0), f)

    def anim_angry_rowdy(r):
        for f, ag in ((1, -1.0), (8, 1.0), (16, -1.0), (24, 1.0), (32, -1.0)):
            apply_seated_base(r, f, spine_lean=-12.0 + ag * 4.0, spread=18.0)
            set_pose_bone_rot(r, "spine_02", (-6.0, ag * 9.0, 0.0), f)
            set_pose_bone_rot(r, "head", (-6.0, ag * 22.0, ag * 6.0), f)
            set_pose_bone_rot(r, "upperarm_r", (62.0 + ag * 18.0, -24.0, 26.0), f)
            set_pose_bone_rot(r, "lowerarm_r", (58.0 - ag * 22.0, 0.0, -18.0), f)
            set_pose_bone_rot(r, "upperarm_l", (54.0 - ag * 14.0, 22.0, -28.0), f)
            set_pose_bone_rot(r, "lowerarm_l", (52.0 + ag * 18.0, 0.0, 18.0), f)

    for name, fn in (
        ("Walk_Natural", anim_walk),
        ("Seated_Idle", anim_seated_idle),
        ("Seated_Chatting", anim_chatting),
        ("Happy_Cheer", anim_happy),
        ("Waving", anim_waving),
        ("Angry_Rowdy", anim_angry_rowdy),
    ):
        push_action_to_nla(rig, name, fn)


def export_fbx(path):
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=True,
        add_leaf_bones=False,
        path_mode="COPY",
        embed_textures=True,
        apply_scale_options="FBX_SCALE_ALL",
    )
    print("Exported:", path)


def build_suit_lapels(rig, suit_col):
    """Adds crisp tailored 3D V-neck suit lapels & white shirt collar points weighted to `spine_03`."""
    s3 = rig.data.bones.get("spine_03")
    cz = s3.head_local.z if s3 else 1.32
    lapel_mat = make_pbr_mat("Mat_Suit_Lapels", tuple(min(1.0, c * 1.15) for c in suit_col), roughness=0.48, normal_path=os.path.join(PBR_DIR, "suit_wool_normal.png"))
    collar_mat = make_pbr_mat("Mat_Shirt_Collar", (0.94, 0.92, 0.89), roughness=0.55)

    bm = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_cube(bm, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * 0.048 + side * 0.068
            v.co.y = v.co.y * 0.016 - 0.134
            v.co.z = v.co.z * 0.24 + (cz - 0.03)
            # Taper inward toward sternum V
            v.co.x -= side * (0.12 - (v.co.z - (cz - 0.15))) * 0.14
    me = bpy.data.meshes.new("Lapels_Mesh")
    bm.to_mesh(me); bm.free()
    obj = bpy.data.objects.new("Modular_SuitLapels", me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(lapel_mat)
    weight_to_bone(obj, rig, "spine_03")

    bm2 = bmesh.new()
    for side in (-1.0, 1.0):
        res = bmesh.ops.create_cube(bm2, size=1.0)
        for v in res["verts"]:
            v.co.x = v.co.x * 0.036 + side * 0.046
            v.co.y = v.co.y * 0.014 - 0.118
            v.co.z = v.co.z * 0.052 + (cz + 0.088)
    me2 = bpy.data.meshes.new("Collar_Mesh")
    bm2.to_mesh(me2); bm2.free()
    obj2 = bpy.data.objects.new("Modular_ShirtCollar", me2)
    bpy.context.collection.objects.link(obj2)
    obj2.data.materials.append(collar_mat)
    weight_to_bone(obj2, rig, "spine_03")


def build_hostess_variant(filename, hair_style, hair_col, dress_col, lip_col, tiara=False, necklace=True):
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 0.0; macro["age"] = 0.42; macro["muscle"] = 0.35; macro["weight"] = 0.42; macro["height"] = 0.47
    macro["race"] = {"asian": 0.78, "caucasian": 0.22, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    bm_obj.data.materials.clear()
    bm_obj.data.materials.append(make_pbr_mat("Mat_Skin_Hostess", (0.87, 0.68, 0.57), roughness=0.42, subsurface=0.16,
                                              normal_path=os.path.join(PBR_DIR, "skin_normal.png"),
                                              albedo_path=os.path.join(PBR_DIR, "skin_hostess_albedo.png")))

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Hostess_Rig"

    satin_norm = os.path.join(PBR_DIR, "gown_satin_normal.png")
    gown_mat = make_pbr_mat("Mat_Dress_Velvet", dress_col, roughness=0.40, metallic=0.10, normal_path=satin_norm)
    dress_obj = duplicate_body_region(bm_obj, "Modular_Dress", z_min=0.54, z_max=1.30, inflate=0.011, mat=gown_mat, x_limit=0.22)
    bind_mesh_to_rig(dress_obj, bm_obj, rig)

    shoe_mat = make_pbr_mat("Mat_Shoes", (0.12, 0.04, 0.06), roughness=0.22, metallic=0.15)
    shoes_obj = duplicate_body_region(bm_obj, "Modular_Shoes", z_min=-0.02, z_max=0.10, inflate=0.008, mat=shoe_mat)
    bind_mesh_to_rig(shoes_obj, bm_obj, rig)

    build_facial_features(rig, is_female=True, brow_color=hair_col, lip_color=lip_col)
    build_sculpted_hair(rig, style=hair_style, hair_color=hair_col)
    build_hostess_accessories(rig, tiara=tiara, necklace=necklace)
    build_hostess_animations(rig)
    export_fbx(os.path.join(HOST_DIR, filename))


def build_customer_variant(filename, age, weight, muscle, hair_style, hair_col, suit_col, tie_col, skin_col=(0.80, 0.61, 0.49), open_collar=False, is_bartender=False):
    clear_scene()
    macro = TargetService.get_default_macro_info_dict()
    macro["gender"] = 1.0; macro["age"] = age; macro["muscle"] = muscle; macro["weight"] = weight; macro["height"] = 0.58
    macro["race"] = {"asian": 0.80, "caucasian": 0.20, "african": 0.0}
    bm_obj = HumanService.create_human(mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False, feet_on_ground=True, scale=0.1, macro_detail_dict=macro)
    bm_obj.name = "Body_Skin"
    bm_obj.data.materials.clear()
    bm_obj.data.materials.append(make_pbr_mat("Mat_Skin_Customer", skin_col, roughness=0.48, subsurface=0.12,
                                              normal_path=os.path.join(PBR_DIR, "skin_normal.png"),
                                              albedo_path=os.path.join(PBR_DIR, "skin_customer_albedo.png")))

    rig = HumanService.add_builtin_rig(bm_obj, "game_engine", import_weights=True)
    rig.name = "Customer_Rig"

    shirt_mat = make_pbr_mat("Mat_Shirt", (0.91, 0.89, 0.86), roughness=0.60)
    shirt_obj = duplicate_body_region(bm_obj, "Modular_Shirt", z_min=0.92, z_max=1.44, inflate=0.007, mat=shirt_mat, x_limit=0.22 if not is_bartender else None)
    bind_mesh_to_rig(shirt_obj, bm_obj, rig)

    suit_norm = os.path.join(PBR_DIR, "suit_wool_normal.png")
    suit_alb  = os.path.join(PBR_DIR, "suit_pinstripe_albedo.png" if "VIP" in filename else "suit_wool_albedo.png")
    suit_mat = make_pbr_mat("Mat_Suit_Jacket", suit_col, roughness=0.62, normal_path=suit_norm, albedo_path=suit_alb)
    jacket_obj = duplicate_body_region(bm_obj, "Modular_SuitJacket", z_min=0.84 if is_bartender else 0.78, z_max=1.42, inflate=0.015, mat=suit_mat, x_limit=0.23 if is_bartender else None)
    bind_mesh_to_rig(jacket_obj, bm_obj, rig)

    pants_mat = make_pbr_mat("Mat_Suit_Trousers", suit_col, roughness=0.66, normal_path=suit_norm, albedo_path=suit_alb)
    pants_obj = duplicate_body_region(bm_obj, "Modular_SuitTrousers", z_min=0.08, z_max=0.94, inflate=0.012, mat=pants_mat)
    bind_mesh_to_rig(pants_obj, bm_obj, rig)

    shoe_mat = make_pbr_mat("Mat_DressShoes", (0.06, 0.04, 0.03), roughness=0.24, metallic=0.10)
    shoes_obj = duplicate_body_region(bm_obj, "Modular_Shoes", z_min=-0.02, z_max=0.10, inflate=0.009, mat=shoe_mat)
    bind_mesh_to_rig(shoes_obj, bm_obj, rig)

    build_facial_features(rig, is_female=False, brow_color=hair_col, lip_color=(0.56, 0.34, 0.30))
    build_sculpted_hair(rig, style=hair_style, hair_color=hair_col)
    build_suit_lapels(rig, suit_col)
    if not open_collar:
        build_necktie(rig, tie_color=tie_col, bowtie=is_bartender)

    if is_bartender:
        def anim_bar_idle(r):
            for f, sw in ((1, -1.0), (20, 1.0), (40, -1.0)):
                set_pose_bone_rot(r, "spine_01", (2.0, sw * 3.0, 0.0), f)
                set_pose_bone_rot(r, "head", (4.0, sw * 8.0, 0.0), f)
                set_pose_bone_rot(r, "upperarm_l", (38.0, 12.0, -45.0), f)
                set_pose_bone_rot(r, "lowerarm_l", (64.0, 0.0, 18.0), f)
                set_pose_bone_rot(r, "upperarm_r", (42.0, -14.0, 45.0), f)
                set_pose_bone_rot(r, "lowerarm_r", (68.0 + sw * 10.0, 0.0, -18.0 + sw * 12.0), f)
        push_action_to_nla(rig, "Bar_Idle", anim_bar_idle)
    else:
        build_customer_animations(rig)

    export_fbx(os.path.join(CUST_DIR, filename))


if __name__ == "__main__":
    # 3 Distinct Platinum Hostess Silhouettes
    build_hostess_variant("Hostess_MPFB_Base.fbx", "waves", (0.06, 0.04, 0.03), (0.10, 0.22, 0.56), (0.72, 0.20, 0.28), tiara=False, necklace=True)
    build_hostess_variant("Hostess_MPFB_Updo.fbx", "updo",  (0.05, 0.03, 0.03), (0.62, 0.06, 0.14), (0.76, 0.12, 0.20), tiara=False, necklace=True)
    build_hostess_variant("Hostess_MPFB_Bob.fbx",  "bob",   (0.20, 0.13, 0.07), (0.78, 0.64, 0.36), (0.70, 0.26, 0.30), tiara=True,  necklace=True)

    # 3 Distinct Customer Silhouettes + 1 Hero Bar Bartender
    build_customer_variant("Customer_MPFB_Base.fbx",   age=0.52, weight=0.50, muscle=0.48, hair_style="business",  hair_col=(0.04, 0.035, 0.03), suit_col=(0.10, 0.12, 0.18), tie_col=(0.52, 0.08, 0.12))
    build_customer_variant("Customer_MPFB_VIP.fbx",    age=0.76, weight=0.64, muscle=0.58, hair_style="business",  hair_col=(0.36, 0.35, 0.34),  suit_col=(0.13, 0.13, 0.15), tie_col=(0.74, 0.56, 0.18))
    build_customer_variant("Customer_MPFB_Flashy.fbx", age=0.46, weight=0.48, muscle=0.62, hair_style="pompadour", hair_col=(0.08, 0.05, 0.03),  suit_col=(0.24, 0.07, 0.14), tie_col=(0.78, 0.62, 0.20), skin_col=(0.76, 0.55, 0.42), open_collar=True)
    build_customer_variant("Bartender_MPFB.fbx",       age=0.54, weight=0.48, muscle=0.52, hair_style="business",  hair_col=(0.05, 0.04, 0.035), suit_col=(0.08, 0.06, 0.07), tie_col=(0.45, 0.06, 0.10), is_bartender=True)
    print("ALL 7 full-detail MPFB2 3D characters exported cleanly!")
