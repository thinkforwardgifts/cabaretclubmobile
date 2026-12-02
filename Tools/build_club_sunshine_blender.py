import os
import math
import bpy
import bmesh

BASE = r"C:\Users\erics\CabaretClubMobile"
FURN_DIR = os.path.join(BASE, "Assets", "Models", "Furniture")
ENV_DIR = os.path.join(BASE, "Assets", "Models", "Environment")
os.makedirs(FURN_DIR, exist_ok=True)
os.makedirs(ENV_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, base_color, metallic=0.0, roughness=0.5, emission_color=None, emission_strength=0.0):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if emission_color is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def add_bevel_and_smooth(obj, width=0.03, segments=3):
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = width
    bev.segments = segments
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def add_box(name, loc, dim, mat, rot=(0, 0, 0), bevel=0.025):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (dim[0], dim[1], dim[2])
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    if bevel > 0:
        add_bevel_and_smooth(obj, width=bevel, segments=3)
    return obj


def add_cyl(name, loc, radius, depth, mat, rot=(0, 0, 0), verts=28):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def build_yakuza_booth_sofa_glb():
    """High-detail curved Yakuza 0 Club Sunshine velvet booth + stained-glass divider + Tiffany orb lamp."""
    clear_scene()
    velvet = make_mat("CrimsonVelvet", (0.19, 0.008, 0.018, 1.0), metallic=0.02, roughness=0.84)
    velvet_cushion = make_mat("VelvetCushion", (0.25, 0.012, 0.026, 1.0), metallic=0.02, roughness=0.78)
    mahogany = make_mat("DarkMahogany", (0.12, 0.045, 0.028, 1.0), metallic=0.05, roughness=0.35)
    brass = make_mat("BrushedBrass", (0.88, 0.68, 0.22, 1.0), metallic=0.92, roughness=0.22)
    stone = make_mat("PedestalStone", (0.24, 0.18, 0.15, 1.0), metallic=0.05, roughness=0.55)
    stained_amber = make_mat("StainedAmber", (0.95, 0.52, 0.12, 1.0), metallic=0.1, roughness=0.2, emission_color=(1.0, 0.58, 0.18, 1.0), emission_strength=0.8)
    stained_teal = make_mat("StainedTeal", (0.14, 0.65, 0.58, 1.0), metallic=0.1, roughness=0.2, emission_color=(0.18, 0.72, 0.62, 1.0), emission_strength=0.6)
    tiffany = make_mat("TiffanyOrb", (1.0, 0.84, 0.42, 1.0), metallic=0.05, roughness=0.18, emission_color=(1.0, 0.82, 0.38, 1.0), emission_strength=2.4)

    # Note: Blender Z-up -> glTF exports Y-up (Blender Y becomes -Z in Unity)
    # Plinth base
    add_box("BoothPlinth", (0, -0.58, 0.08), (3.35, 1.90, 0.16), mahogany, bevel=0.02)
    add_box("BrassKick", (0, -0.58, 0.025), (3.39, 1.94, 0.05), brass, bevel=0.01)

    # Plush rounded velvet seat cushions (5-piece horseshoe)
    for i, x in enumerate([-0.96, 0.0, 0.96]):
        add_box(f"SeatBack_{i}", (x, -0.84, 0.30), (0.94, 0.80, 0.28), velvet_cushion, bevel=0.09)
    add_box("SeatLeft", (-1.26, -0.04, 0.30), (0.76, 0.90, 0.28), velvet_cushion, bevel=0.09)
    add_box("SeatRight", (1.26, -0.04, 0.30), (0.76, 0.90, 0.28), velvet_cushion, bevel=0.09)

    # Tufted vertical-ribbed backrest (7 plush ribs along the back)
    for r in range(-3, 4):
        add_box(f"BackRib_{r+3}", (r * 0.45, -1.28, 0.68), (0.43, 0.28, 0.74), velvet, rot=(0.12, 0, 0), bevel=0.075)
    # Curved mahogany & brass top rail behind sofa
    add_box("BackWoodRail", (0, -1.42, 0.98), (3.44, 0.14, 0.42), mahogany, bevel=0.025)
    add_box("BackBrassTrim", (0, -1.42, 1.21), (3.48, 0.16, 0.05), brass, bevel=0.015)

    # Art-Nouveau Stained-Glass Diamond Divider Panels along Back & Sides (like Yakuza 0 19:52!)
    for d in range(-4, 5):
        mat_d = stained_amber if (d % 2 == 0) else stained_teal
        add_box(f"StainedBack_{d+4}", (d * 0.34, -1.42, 1.06), (0.18, 0.08, 0.18), mat_d, rot=(0, math.pi * 0.25, 0), bevel=0.008)

    for side, sx in [("L", -1.52), ("R", 1.52)]:
        add_box(f"SideBack_{side}", (sx, -0.45, 0.62), (0.28, 1.72, 0.64), velvet, bevel=0.07)
        add_box(f"SideDividerWood_{side}", (sx * 1.10, -0.45, 0.68), (0.14, 1.88, 0.92), mahogany, bevel=0.02)
        add_box(f"SideDividerBrass_{side}", (sx * 1.10, -0.45, 1.16), (0.16, 1.92, 0.05), brass, bevel=0.012)
        for sd in range(-2, 3):
            mat_s = stained_amber if (sd % 2 == 0) else stained_teal
            add_box(f"StainedSide_{side}_{sd+2}", (sx * 1.10, -0.45 + sd * 0.32, 0.98), (0.08, 0.17, 0.17), mat_s, rot=(math.pi * 0.25, 0, 0), bevel=0.006)

    # Iconic Yakuza 0 Stone Pedestal + Glowing Tiffany Mosaic Orb Lamp on Right Front Corner
    add_box("LampPedestalBase", (1.68, 0.56, 0.48), (0.34, 0.34, 0.96), stone, bevel=0.02)
    add_box("LampPedestalCap", (1.68, 0.56, 0.98), (0.40, 0.40, 0.08), mahogany, bevel=0.015)
    add_cyl("LampCollar", (1.68, 0.56, 1.05), 0.10, 0.06, brass)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=0.17, location=(1.68, 0.56, 1.22))
    orb = bpy.context.active_object
    orb.name = "TiffanyOrbLamp"
    orb.data.materials.append(tiffany)
    bpy.ops.object.shade_smooth()

    out_path = os.path.join(FURN_DIR, "Booth_Sofa.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Blender Yakuza 0 Booth_Sofa.glb ->", out_path)


def build_club_sunshine_interior_glb():
    """Ornate gold-framed damask wall panels, arched alcoves, crown molding, and brass sconces."""
    clear_scene()
    mahogany = make_mat("DarkMahogany", (0.11, 0.04, 0.025, 1.0), metallic=0.05, roughness=0.38)
    damask = make_mat("DamaskRedGold", (0.38, 0.09, 0.07, 1.0), metallic=0.22, roughness=0.48)
    brass = make_mat("BrushedBrass", (0.90, 0.70, 0.24, 1.0), metallic=0.92, roughness=0.22)
    warm_glass = make_mat("SconceWarmGlass", (1.0, 0.86, 0.52, 1.0), metallic=0.05, roughness=0.15, emission_color=(1.0, 0.84, 0.46, 1.0), emission_strength=2.6)

    # Ornate Back Wall Architectural Molding + Framed Damask Panels (z_unity = 5.9 -> y_blender = -5.9)
    for px in [-6.0, -3.6, -1.2, 1.2, 3.6, 6.0, 8.8, 11.2, 13.6, 16.0, 18.4]:
        # Framed Damask Wall Panel
        add_box(f"DamaskFrame_{px}", (px, -5.85, 3.3), (1.75, 0.10, 3.8), brass, bevel=0.02)
        add_box(f"DamaskInset_{px}", (px, -5.80, 3.3), (1.55, 0.08, 3.55), damask, bevel=0.01)
        # Fluted Mahogany Pilaster between panels
        add_box(f"Pilaster_{px}", (px + 1.2, -5.82, 3.1), (0.38, 0.24, 6.2), mahogany, bevel=0.025)
        add_box(f"PilasterCap_{px}", (px + 1.2, -5.80, 5.75), (0.48, 0.30, 0.24), brass, bevel=0.02)
        # Sculpted Brass Wall Sconce on every other pilaster
        if int(abs(px) * 10) % 2 == 0:
            add_cyl(f"SconceMount_{px}", (px + 1.2, -5.66, 3.55), 0.09, 0.26, brass)
            add_cyl(f"SconceShade_{px}", (px + 1.2, -5.58, 3.82), 0.14, 0.28, warm_glass)

    # Grand Stepped Crown Molding along entire back wall
    add_box("CrownMoldingWood", (6.0, -5.78, 6.15), (34.0, 0.36, 0.45), mahogany, bevel=0.03)
    add_box("CrownMoldingBrass", (6.0, -5.66, 5.92), (34.0, 0.14, 0.10), brass, bevel=0.015)

    out_path = os.path.join(ENV_DIR, "ClubInterior.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Blender Yakuza 0 ClubInterior.glb ->", out_path)


if __name__ == "__main__":
    build_yakuza_booth_sofa_glb()
    build_club_sunshine_interior_glb()
