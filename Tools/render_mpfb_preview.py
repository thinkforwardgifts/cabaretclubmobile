"""Renders a quick 640x480 textured preview of Hostess_MPFB_Base and Customer_MPFB_Base in Seated_Idle so we visually verify real eyes, hair, clothes, skin, and poses BEFORE Unity!"""
import os, sys, bpy
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_mpfb_characters as m

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\0b04c689-d81f-4b04-ba1d-72f2ff9caea6\scratch"
os.makedirs(OUT_DIR, exist_ok=True)


def render_current_scene(filename, frame=10):
    bpy.context.scene.frame_set(frame)
    cam_data = bpy.data.cameras.new("PreviewCam")
    cam_obj = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam_obj)
    cam_obj.location = Vector((0.40, -2.15, 1.05))
    direction = Vector((0.0, 0.0, 0.88)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam_obj

    bpy.context.scene.render.engine = "BLENDER_WORKBENCH"
    bpy.context.scene.display.shading.light = "STUDIO"
    bpy.context.scene.display.shading.color_type = "TEXTURE"
    bpy.context.scene.render.resolution_x = 640
    bpy.context.scene.render.resolution_y = 480
    bpy.context.scene.render.filepath = os.path.join(OUT_DIR, filename)
    bpy.ops.render.render(write_still=True)


# 1. Build Customer in scene and render Seated_Idle
m.build_customer_variant("Customer_MPFB_Base.fbx", age=0.52, weight=0.50, muscle=0.48, hair_style="business", hair_col=(0.06, 0.05, 0.04), suit_col=(0.10, 0.12, 0.18))
rig = bpy.data.objects.get("Customer_Rig")
if rig and rig.animation_data:
    act = bpy.data.actions.get("Seated_Idle")
    if act: rig.animation_data.action = act
render_current_scene("preview_customer_seated.png", frame=10)

# 2. Build Hostess in scene and render Seated_Idle
m.build_hostess_variant("Hostess_MPFB_Base.fbx", "waves", (0.10, 0.07, 0.05), (0.12, 0.24, 0.62), tiara=False, necklace=True)
rig = bpy.data.objects.get("Hostess_Rig")
if rig and rig.animation_data:
    act = bpy.data.actions.get("Seated_Idle")
    if act: rig.animation_data.action = act
render_current_scene("preview_hostess_seated.png", frame=10)
print("Preview renders saved!")
