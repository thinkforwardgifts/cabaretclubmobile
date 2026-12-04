"""
Renders ALL 3 Mandatory Visual Deliverables under warm 2800K cabaret lighting + measures exact adult proportion ratios:
  1. deliverable_1_fullbody_turnaround.png  — Front, 3/4, and Side full-body turnaround of BOTH Hero Characters
  2. deliverable_2_face_closeups.png        — Warm 2800K close-up face renders of BOTH Hero Characters
  3. deliverable_3_booth_gameplay_test.png  — Seated pose test inside the ACTUAL 3D Booth_Sofa_Corner.glb + Booth_Table.glb
                                              viewed from the elevated cabaret management camera angle!
"""
import math
import os
import bpy
from mathutils import Vector

ROOT     = r"C:\Users\erics\CabaretClubMobile"
HOST_FBX = os.path.join(ROOT, "Assets", "Models", "Hostesses", "Hero_Hostess_Sakura.fbx")
CUST_FBX = os.path.join(ROOT, "Assets", "Models", "Customers", "Hero_Customer_Businessman.fbx")
SOFA_GLB = os.path.join(ROOT, "Assets", "Models", "Furniture", "Booth_Sofa_Corner.glb")
TBL_GLB  = os.path.join(ROOT, "Assets", "Models", "Furniture", "Booth_Table.glb")
OUT_DIR  = r"C:\Users\erics\.gemini\antigravity\brain\0b04c689-d81f-4b04-ba1d-72f2ff9caea6\scratch"


def setup_warm_club_lights(look_at, cam_loc, lens=50, res=(1280, 720)):
    world = bpy.data.worlds.new("Club2800K")
    bpy.context.scene.world = world
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.04, 0.015, 0.02, 1.0)
        bg.inputs["Strength"].default_value = 0.55

    def add_light(name, loc, energy, color, size=2.2):
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy; ld.color = color; ld.size = size
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector(look_at) - lo.location).to_track_quat("-Z", "Y").to_euler()

    # 2800K warm practical tungsten key + soft rose fill + golden back rim
    add_light("Key2800K",  (0.3, -2.8, 2.4), 210.0, (1.0, 0.80, 0.56), size=2.4)
    add_light("FillWarm",  (-2.4, -1.8, 1.5), 75.0, (0.98, 0.72, 0.68), size=2.2)
    add_light("RimGold",   (1.8,  2.2, 2.2), 130.0, (1.0, 0.76, 0.42), size=2.0)

    cd = bpy.data.cameras.new("Cam"); cd.lens = lens
    co = bpy.data.objects.new("Cam", cd)
    bpy.context.collection.objects.link(co)
    co.location = Vector(cam_loc)
    co.rotation_euler = (Vector(look_at) - co.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = co

    bpy.context.scene.render.engine = "BLENDER_EEVEE"
    bpy.context.scene.render.resolution_x = res[0]
    bpy.context.scene.render.resolution_y = res[1]


def import_char(fbx_path, pos, yaw_deg=0.0, clip_hint=None, scale=1.0):
    before_o = set(bpy.data.objects); before_a = set(bpy.data.actions)
    bpy.ops.import_scene.fbx(filepath=fbx_path)
    added_o = [o for o in bpy.data.objects if o not in before_o]
    added_a = [a for a in bpy.data.actions if a not in before_a]
    holder = bpy.data.objects.new(f"Holder_{os.path.basename(fbx_path)}_{yaw_deg}", None)
    bpy.context.collection.objects.link(holder)
    holder.location = Vector(pos)
    holder.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))
    holder.scale = Vector((scale, scale, scale))
    rig_out = None
    for r in [o for o in added_o if o.parent is None]:
        r.parent = holder
        if r.type == "ARMATURE":
            rig_out = r
            if clip_hint:
                if not r.animation_data: r.animation_data_create()
                for act in added_a:
                    if clip_hint in act.name:
                        r.animation_data.action = act
                        break
            else:
                # Standing rest/A-pose (clear action!)
                if r.animation_data:
                    r.animation_data.action = None
                    for tr in list(r.animation_data.nla_tracks):
                        r.animation_data.nla_tracks.remove(tr)
    return holder, added_o, rig_out


def measure_proportions(added_o, label):
    body = next((o for o in added_o if o.type == "MESH" and "Body_Skin" in o.name), None)
    if not body:
        return
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(body.evaluated_get(deps))
    verts = [body.matrix_world @ v.co for v in me.vertices]
    bpy.data.meshes.remove(me)
    min_z = min(v.z for v in verts)
    max_z = max(v.z for v in verts)
    h = max_z - min_z
    # Head width (verts within top 0.08..0.16m of crown)
    head_xs = [v.x for v in verts if max_z - 0.16 <= v.z <= max_z - 0.06]
    head_w = (max(head_xs) - min(head_xs)) if head_xs else 0.15
    # Shoulder width (verts around shoulder height 80-84% of body height, excluding outstretched arms)
    sh_xs = [v.x for v in verts if (min_z + h * 0.79) <= v.z <= (min_z + h * 0.84) and abs(v.x) < 0.28]
    sh_w = (max(sh_xs) - min(sh_xs)) if sh_xs else 0.40
    print(f"[METRICS] {label}: Height={h:.3f}m, HeadW={head_w:.3f}m, ShoulderW={sh_w:.3f}m, Shoulder/Head={sh_w/head_w:.2f}x")


# ── DELIVERABLE 1: Full-Body Turnaround (Front, 3/4, Side) for BOTH Hero Characters ──────────────
bpy.ops.wm.read_factory_settings(use_empty=True)
_, f_objs, _ = import_char(HOST_FBX, (-1.65, 0.0, 0.0),   0.0, clip_hint=None)
import_char(HOST_FBX, (-1.05, 0.0, 0.0), -38.0, clip_hint=None)
import_char(HOST_FBX, (-0.45, 0.0, 0.0), -88.0, clip_hint=None)
_, m_objs, _ = import_char(CUST_FBX, ( 0.45, 0.0, 0.0),   0.0, clip_hint=None)
import_char(CUST_FBX, ( 1.05, 0.0, 0.0), -38.0, clip_hint=None)
import_char(CUST_FBX, ( 1.65, 0.0, 0.0), -88.0, clip_hint=None)
measure_proportions(f_objs, "Hero_Hostess_Sakura")
measure_proportions(m_objs, "Hero_Customer_Businessman")
setup_warm_club_lights((0.0, 0.0, 0.90), (0.0, -4.8, 0.95), lens=48)
bpy.context.scene.render.filepath = os.path.join(OUT_DIR, "deliverable_1_fullbody_turnaround.png")
bpy.ops.render.render(write_still=True)

# ── DELIVERABLE 2: Warm 2800K Close-Up Face Render (BOTH Hero Characters) ──────────────────────
bpy.ops.wm.read_factory_settings(use_empty=True)
import_char(HOST_FBX, (-0.28, 0.0, 0.14), -14.0, clip_hint="Seated_Idle")
import_char(CUST_FBX, ( 0.28, 0.0, 0.00),  14.0, clip_hint="Seated_Idle")
bpy.context.scene.frame_set(10)
setup_warm_club_lights((0.0, 0.0, 1.24), (0.0, -1.45, 1.28), lens=80)
bpy.context.scene.render.filepath = os.path.join(OUT_DIR, "deliverable_2_face_closeups.png")
bpy.ops.render.render(write_still=True)

# ── DELIVERABLE 3: Seated Pose Test in ACTUAL 3D Booth from Elevated Management Camera ─────────
bpy.ops.wm.read_factory_settings(use_empty=True)
if os.path.exists(SOFA_GLB):
    bpy.ops.import_scene.gltf(filepath=SOFA_GLB)
if os.path.exists(TBL_GLB):
    bpy.ops.import_scene.gltf(filepath=TBL_GLB)
import_char(CUST_FBX, (-0.58, -0.82, 0.24), 0.0, clip_hint="Seated_Idle",     scale=1.18)
import_char(HOST_FBX, ( 0.54, -0.80, 0.24), 0.0, clip_hint="Seated_Chatting", scale=1.15)
bpy.context.scene.frame_set(15)
# Elevated cabaret management camera angle (matching Unity Gameplay camera!)
setup_warm_club_lights((0.0, -0.2, 0.90), (0.0, 3.6, 2.55), lens=42)
# Point key light from camera/table side
for o in bpy.data.objects:
    if o.type == "LIGHT":
        o.location.y = -o.location.y
        o.rotation_euler = (Vector((0.0, -0.2, 0.90)) - o.location).to_track_quat("-Z", "Y").to_euler()
bpy.context.scene.render.filepath = os.path.join(OUT_DIR, "deliverable_3_booth_gameplay_test.png")
bpy.ops.render.render(write_still=True)
print("ALL 3 Grandmaster Deliverables saved!")
