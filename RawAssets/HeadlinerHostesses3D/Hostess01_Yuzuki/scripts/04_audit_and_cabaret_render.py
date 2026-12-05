import math
import os
import bpy
from mathutils import Vector

BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"
BLEND_PATH = os.path.join(BASE_DIR, "CH_Hostess01_Yuzuki.blend")
RENDER_DIR = os.path.join(BASE_DIR, "renders")
EXPORT_PATH = os.path.join(BASE_DIR, "exports", "CH_Hostess01_Yuzuki.glb")


def add_area_light(name, loc, target, energy, color, size=1.2):
    ld = bpy.data.lights.new(name, type='AREA')
    ld.energy = energy
    ld.color = color
    ld.size = size
    lo = bpy.data.objects.new(name, ld)
    bpy.context.scene.collection.objects.link(lo)
    lo.location = Vector(loc)
    lo.rotation_euler = (Vector(target) - lo.location).to_track_quat('-Z', 'Y').to_euler()
    return lo


def add_spot_light(name, loc, target, energy, color, spot_deg=38.0, blend=0.45, radius=0.25):
    ld = bpy.data.lights.new(name, type='SPOT')
    ld.energy = energy
    ld.color = color
    ld.spot_size = math.radians(spot_deg)
    ld.spot_blend = blend
    ld.shadow_soft_size = radius
    lo = bpy.data.objects.new(name, ld)
    bpy.context.scene.collection.objects.link(lo)
    lo.location = Vector(loc)
    lo.rotation_euler = (Vector(target) - lo.location).to_track_quat('-Z', 'Y').to_euler()
    return lo


def main():
    bpy.ops.wm.open_mainfile(filepath=BLEND_PATH)

    # 1. Production Audit
    depsgraph = bpy.context.evaluated_depsgraph_get()
    total_tris = 0
    z_min, z_max = 1e9, -1e9
    print("=== PRODUCTION AUDIT: CH_Hostess01_Yuzuki ===")
    print("Collections:", [c.name for c in bpy.data.collections])
    for obj in sorted(bpy.data.objects, key=lambda o: o.name):
        if obj.type == 'MESH':
            eval_obj = obj.evaluated_get(depsgraph)
            mesh = eval_obj.to_mesh()
            tris = sum(len(p.vertices) - 2 for p in mesh.polygons)
            total_tris += tris
            for v in mesh.vertices:
                wz = (obj.matrix_world @ v.co).z
                z_min = min(z_min, wz)
                z_max = max(z_max, wz)
            eval_obj.to_mesh_clear()
            print(f"  [MESH] {obj.name}: {tris} tris | loc={tuple(round(x,3) for x in obj.location)} rot={tuple(round(x,3) for x in obj.rotation_euler)} scale={tuple(round(x,3) for x in obj.scale)}")
        elif obj.type == 'ARMATURE':
            print(f"  [ARM]  {obj.name}: bones={len(obj.data.bones)} | loc={tuple(round(x,3) for x in obj.location)} rot={tuple(round(x,3) for x in obj.rotation_euler)} scale={tuple(round(x,3) for x in obj.scale)}")
    print(f"TOTAL TRIS: {total_tris} (Target: 25,000-45,000)")
    print(f"HEIGHT IN HEELS: {z_max - z_min:.3f}m (Z={z_min:.3f}m to {z_max:.3f}m)")

    # 2. Export Game-Ready GLB
    os.makedirs(os.path.dirname(EXPORT_PATH), exist_ok=True)
    bpy.ops.export_scene.gltf(
        filepath=EXPORT_PATH,
        export_format='GLB',
        use_selection=False,
        export_apply=True,
    )
    print(f"Exported GLB: {EXPORT_PATH}")

    # 3. Cabaret Club Dramatic Lighting Rig (Warm Spotlight + Magenta/Sapphire Neon Rims)
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 960
    scene.render.resolution_y = 1200

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.018, 0.012, 0.024, 1.0)
        bg.inputs["Strength"].default_value = 0.55

    # Warm golden-amber cabaret spotlight key
    add_spot_light("Cabaret_KeySpot", (-1.35, -2.35, 2.35), (0.0, 0.0, 1.05), 260.0, (1.0, 0.88, 0.74), spot_deg=44.0, blend=0.55, radius=0.35)
    # Soft warm front fill for dialogue face readability
    add_area_light("Cabaret_FaceFill", (0.85, -2.10, 1.45), (0.0, 0.0, 1.35), 42.0, (1.0, 0.92, 0.86), size=1.8)
    # Hot magenta/rose cabaret neon rim (left-rear)
    add_area_light("Cabaret_NeonMagenta", (-1.55, 1.45, 1.55), (0.0, 0.0, 1.0), 115.0, (1.0, 0.28, 0.58), size=1.2)
    # Cool sapphire-violet cabaret neon rim (right-rear)
    add_area_light("Cabaret_NeonSapphire", (1.55, 1.45, 1.55), (0.0, 0.0, 1.0), 95.0, (0.38, 0.52, 1.0), size=1.2)
    # Subtle warm champagne floor bounce
    add_area_light("Cabaret_FloorBounce", (0.0, -1.2, 0.08), (0.0, 0.0, 0.9), 22.0, (1.0, 0.82, 0.68), size=2.2)

    cam_d = bpy.data.cameras.new("CabaretCam")
    cam = bpy.data.objects.new("CabaretCam", cam_d)
    scene.collection.objects.link(cam)
    scene.camera = cam

    os.makedirs(RENDER_DIR, exist_ok=True)
    shots = [
        ("cabaret_front",        (0.0, -2.55, 0.88), (0.0, 0.0, 0.84), 50),
        ("cabaret_face_closeup", (0.0, -0.58, 1.48), (0.0, -0.05, 1.47), 65),
        ("cabaret_34",           (-1.60, -2.05, 1.05), (0.0, 0.0, 0.85), 50),
        ("cabaret_back",         (0.0,  2.55, 0.88), (0.0, 0.0, 0.84), 50),
    ]
    for tag, loc, tgt, lens in shots:
        cam_d.lens = lens
        cam.location = Vector(loc)
        cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, f"{tag}.png")
        bpy.ops.render.render(write_still=True)

    print("Cabaret lighting renders complete!")


if __name__ == "__main__":
    main()
