"""
Phase 1-3 Workbench: Preparation (Metric, real-world scale), Adult Proportions, and
Head & Face Sculpting (Highest Priority) — Front, 3/4, and Side neutral-lighting turnarounds!

Do NOT proceed to Phases 4-12 until BOTH faces read unmistakably as Classic Cabaret / Kiwami in neutral lighting.
"""
import math
import os
import bpy
from mathutils import Vector

from bl_ext.blender_org.mpfb.services.assetservice import AssetService
from bl_ext.blender_org.mpfb.services.humanservice import HumanService
from bl_ext.blender_org.mpfb.services.locationservice import LocationService
from bl_ext.blender_org.mpfb.services.targetservice import TargetService

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\0b04c689-d81f-4b04-ba1d-72f2ff9caea6\scratch"
TARGETS_ROOT = os.path.join(LocationService.get_mpfb_data(), "targets")


def apply_sculpt_targets(bm_obj, target_dict):
    """Applies MPFB2 anatomical sculpting targets (Category/Filename -> weight) cleanly."""
    for rel_path, weight in target_dict.items():
        full = os.path.join(TARGETS_ROOT, rel_path + ".target.gz")
        if os.path.exists(full):
            TargetService.load_target(bm_obj, full, weight=weight)
        else:
            print("  [skip missing target]", rel_path)


def find_asset(filename, subdir="clothes"):
    items = AssetService.list_mhmat_assets(subdir) if subdir == "skins" else AssetService.list_mhclo_assets(subdir)
    low = filename.lower()
    for p in items:
        if p.name.lower() == low:
            return str(p)
    raise FileNotFoundError(filename)


def setup_neutral_studio(center_z):
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0

    world = bpy.data.worlds.new("NeutralWorld")
    bpy.context.scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.14, 0.14, 0.15, 1.0)
        bg.inputs["Strength"].default_value = 0.7

    def add_light(name, loc, energy, color=(1.0, 0.98, 0.96), size=1.4):
        ld = bpy.data.lights.new(name, type="AREA")
        ld.energy = energy; ld.color = color; ld.size = size
        lo = bpy.data.objects.new(name, ld)
        bpy.context.collection.objects.link(lo)
        lo.location = Vector(loc)
        lo.rotation_euler = (Vector((0.0, 0.0, center_z)) - lo.location).to_track_quat("-Z", "Y").to_euler()

    add_light("KeyNeutral",  (0.65, -1.5, center_z + 0.55), 55.0)
    add_light("FillNeutral", (-1.1, -1.2, center_z + 0.10), 24.0, (0.94, 0.96, 1.0))
    add_light("RimNeutral",  (0.0,   1.3, center_z + 0.45), 32.0)

    cd = bpy.data.cameras.new("FaceCam")
    cd.lens = 85  # Portrait telephoto lens (zero wide-angle facial distortion!)
    co = bpy.data.objects.new("FaceCam", cd)
    bpy.context.collection.objects.link(co)
    co.location = Vector((0.0, -1.55, center_z))
    co.rotation_euler = (Vector((0.0, 0.0, center_z)) - co.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = co

    bpy.context.scene.render.engine = "BLENDER_EEVEE"
    bpy.context.scene.render.resolution_x = 1280
    bpy.context.scene.render.resolution_y = 540


def build_turnaround(name, is_female, macro, targets, skin_mhmat, out_filename):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"

    # Build 3 copies side-by-side: Front (0 deg), 3/4 (-38 deg), Side (-85 deg)
    views = [(-0.28, 0.0), (0.0, -38.0), (0.28, -85.0)]
    eye_z = 1.52 if is_female else 1.66

    for idx, (xpos, yaw_deg) in enumerate(views):
        bm_obj = HumanService.create_human(
            mask_helpers=True, detailed_helpers=False, extra_vertex_groups=False,
            feet_on_ground=True, scale=0.1, macro_detail_dict=macro,
        )
        bm_obj.name = f"{name}_Body_{idx}"
        apply_sculpt_targets(bm_obj, targets)

        HumanService.set_character_skin(find_asset(skin_mhmat, "skins"), bm_obj, skin_type="GAMEENGINE")
        # Neutral matte-satin skin (NO plastic shine!)
        for mat in bm_obj.data.materials:
            if mat and mat.node_tree:
                bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
                if bsdf:
                    bsdf.inputs["Roughness"].default_value = 0.48 if is_female else 0.54
                    if "Specular IOR Level" in bsdf.inputs:
                        bsdf.inputs["Specular IOR Level"].default_value = 0.32
                    if "Subsurface Weight" in bsdf.inputs:
                        bsdf.inputs["Subsurface Weight"].default_value = 0.14

        eyes = HumanService.add_mhclo_asset(
            find_asset("low-poly.mhclo", "eyes"), bm_obj, asset_type="Eyes",
            subdiv_levels=0, material_type="GAMEENGINE", set_up_rigging=False,
        )
        brows = HumanService.add_mhclo_asset(
            find_asset("eyebrow002.mhclo" if is_female else "eyebrow007.mhclo", "eyebrows"), bm_obj,
            asset_type="Eyebrows", subdiv_levels=0, material_type="GAMEENGINE", set_up_rigging=False,
        )
        lashes = HumanService.add_mhclo_asset(
            find_asset("eyelashes01.mhclo", "eyelashes"), bm_obj,
            asset_type="Eyelashes", subdiv_levels=0, material_type="GAMEENGINE", set_up_rigging=False,
        )

        # Measure real-world height & head center on first copy
        if idx == 0:
            depsgraph = bpy.context.evaluated_depsgraph_get()
            me = bpy.data.meshes.new_from_object(bm_obj.evaluated_get(depsgraph))
            top_z = max((bm_obj.matrix_world @ v.co).z for v in me.vertices)
            bpy.data.meshes.remove(me)
            eye_z = top_z - 0.115
            print(f"{name} real-world height: {top_z:.3f}m, face center Z: {eye_z:.3f}m")

        # Parent parts to holder Empty and rotate cleanly for Front / 3-4 / Side view
        holder = bpy.data.objects.new(f"View_{idx}", None)
        bpy.context.collection.objects.link(holder)
        holder.location = Vector((xpos, 0.0, 0.0))
        holder.rotation_euler = (0.0, 0.0, math.radians(yaw_deg))
        for part in (bm_obj, eyes, brows, lashes):
            part.parent = holder

    setup_neutral_studio(eye_z)
    bpy.context.scene.render.filepath = os.path.join(OUT_DIR, out_filename)
    bpy.ops.render.render(write_still=True)
    print("Saved Phase 3 turnaround:", out_filename)


if __name__ == "__main__":
    # 1. Hero Hostess (Sakura — True Adult 24yo, real-world height ~1.62m!)
    m_f = TargetService.get_default_macro_info_dict()
    m_f["gender"] = 0.0; m_f["age"] = 0.50; m_f["muscle"] = 0.32; m_f["weight"] = 0.40; m_f["height"] = 0.46
    m_f["race"] = {"asian": 0.92, "caucasian": 0.08, "african": 0.0}
    t_f = {
        "head/head-oval": 0.36,
        "head/head-fat-decr": 0.24,
        "chin/chin-triangle": 0.28,
        "chin/chin-width-decr": 0.26,
        "cheek/l-cheek-bones-incr": 0.16,
        "cheek/r-cheek-bones-incr": 0.16,
        "eyes/l-eye-height2-incr": 0.28,
        "eyes/r-eye-height2-incr": 0.28,
        "eyes/l-eye-eyefold-up": 0.22,
        "eyes/r-eye-eyefold-up": 0.22,
        "eyes/l-eye-bag-decr": 0.38,
        "eyes/r-eye-bag-decr": 0.38,
        "eyebrows/eyebrows-trans-up": 0.14,
        "nose/nose-point-width-decr": 0.32,
        "nose/nose-nostrils-width-decr": 0.24,
        "nose/nose-scale-depth-incr": 0.18,
        "mouth/mouth-lowerlip-volume-incr": 0.26,
        "mouth/mouth-cupidsbow-incr": 0.22,
        "mouth/mouth-angles-up": 0.24,
        "asym/asym-cheek-1-l": 0.08,
    }
    build_turnaround("Hero_Hostess_Sakura", True, m_f, t_f, "young_asian_female.mhmat", "phase3_hostess_face_turnaround.png")

    # 2. Hero Customer (Businessman — True Adult 34yo, real-world height ~1.78m!)
    m_m = TargetService.get_default_macro_info_dict()
    m_m["gender"] = 1.0; m_m["age"] = 0.56; m_m["muscle"] = 0.54; m_m["weight"] = 0.50; m_m["height"] = 0.56
    m_m["race"] = {"asian": 0.90, "caucasian": 0.10, "african": 0.0}
    t_m = {
        "head/head-square": 0.30,
        "head/head-fat-decr": 0.26,
        "chin/chin-bones-incr": 0.28,
        "chin/chin-jaw-drop-incr": 0.14,
        "cheek/l-cheek-bones-incr": 0.26,
        "cheek/r-cheek-bones-incr": 0.26,
        "eyebrows/eyebrows-trans-forward": 0.14,
        "eyebrows/eyebrows-trans-down": 0.16,
        "eyes/l-eye-height2-incr": 0.14,
        "eyes/r-eye-height2-incr": 0.14,
        "eyes/l-eye-eyefold-down": 0.14,
        "eyes/r-eye-eyefold-down": 0.14,
        "nose/nose-scale-depth-incr": 0.24,
        "nose/nose-scale-vert-incr": 0.12,
        "nose/nose-point-width-decr": 0.14,
        "mouth/mouth-angles-up": 0.08,
        "asym/asym-cheek-1-r": 0.10,
    }
    build_turnaround("Hero_Customer_Businessman", False, m_m, t_m, "middleage_asian_male.mhmat", "phase3_customer_face_turnaround.png")
