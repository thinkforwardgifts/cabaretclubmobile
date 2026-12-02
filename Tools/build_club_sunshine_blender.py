import os
import math
import bpy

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


def add_ottoman(prefix, x, y, velvet_cushion, mahogany, brass):
    """Iconic Yakuza 0 Club Sunshine red velvet square footstool/ottoman in front of each booth."""
    add_box(f"{prefix}_Base", (x, y, 0.07), (0.50, 0.50, 0.14), mahogany, bevel=0.015)
    add_box(f"{prefix}_Kick", (x, y, 0.025), (0.52, 0.52, 0.04), brass, bevel=0.008)
    add_box(f"{prefix}_Cushion", (x, y, 0.28), (0.54, 0.54, 0.30), velvet_cushion, bevel=0.075)


def add_tiffany_pedestal(prefix, x, y, stone, mahogany, brass, tiffany):
    add_box(f"{prefix}_Base", (x, y, 0.48), (0.34, 0.34, 0.96), stone, bevel=0.02)
    add_box(f"{prefix}_Cap", (x, y, 0.98), (0.40, 0.40, 0.08), mahogany, bevel=0.015)
    add_cyl(f"{prefix}_Collar", (x, y, 1.05), 0.10, 0.06, brass)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=0.17, location=(x, y, 1.22))
    orb = bpy.context.active_object
    orb.name = f"{prefix}_Orb"
    orb.data.materials.append(tiffany)
    bpy.ops.object.shade_smooth()


def get_common_mats():
    return {
        "velvet": make_mat("CrimsonVelvet", (0.20, 0.009, 0.018, 1.0), metallic=0.02, roughness=0.84),
        "cushion": make_mat("VelvetCushion", (0.27, 0.014, 0.028, 1.0), metallic=0.02, roughness=0.76),
        "mahogany": make_mat("DarkMahogany", (0.11, 0.042, 0.026, 1.0), metallic=0.05, roughness=0.35),
        "brass": make_mat("BrushedBrass", (0.88, 0.68, 0.22, 1.0), metallic=0.92, roughness=0.22),
        "stone": make_mat("PedestalStone", (0.24, 0.18, 0.15, 1.0), metallic=0.05, roughness=0.55),
        "amber": make_mat("StainedAmber", (0.95, 0.52, 0.12, 1.0), metallic=0.1, roughness=0.2, emission_color=(1.0, 0.58, 0.18, 1.0), emission_strength=0.85),
        "teal": make_mat("StainedTeal", (0.14, 0.65, 0.58, 1.0), metallic=0.1, roughness=0.2, emission_color=(0.18, 0.72, 0.62, 1.0), emission_strength=0.65),
        "tiffany": make_mat("TiffanyOrb", (1.0, 0.84, 0.42, 1.0), metallic=0.05, roughness=0.18, emission_color=(1.0, 0.82, 0.38, 1.0), emission_strength=2.4),
    }


def build_yakuza_booth_sofa_glb():
    """Center U-shaped Club Sunshine velvet booth + stained-glass divider + Tiffany orb lamp + 2 red velvet ottomans."""
    clear_scene()
    m = get_common_mats()

    # Plinth base
    add_box("BoothPlinth", (0, -0.58, 0.08), (3.35, 1.90, 0.16), m["mahogany"], bevel=0.02)
    add_box("BrassKick", (0, -0.58, 0.025), (3.39, 1.94, 0.05), m["brass"], bevel=0.01)

    # Plush rounded velvet seat cushions (5-piece horseshoe)
    for i, x in enumerate([-0.96, 0.0, 0.96]):
        add_box(f"SeatBack_{i}", (x, -0.84, 0.30), (0.94, 0.80, 0.28), m["cushion"], bevel=0.09)
    add_box("SeatLeft", (-1.26, -0.04, 0.30), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09)
    add_box("SeatRight", (1.26, -0.04, 0.30), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09)

    # Tufted vertical-ribbed backrest (7 plush ribs along the back)
    for r in range(-3, 4):
        add_box(f"BackRib_{r+3}", (r * 0.45, -1.28, 0.68), (0.43, 0.28, 0.74), m["velvet"], rot=(0.12, 0, 0), bevel=0.075)
    add_box("BackWoodRail", (0, -1.42, 0.98), (3.44, 0.14, 0.42), m["mahogany"], bevel=0.025)
    add_box("BackBrassTrim", (0, -1.42, 1.21), (3.48, 0.16, 0.05), m["brass"], bevel=0.015)

    # Art-Nouveau Stained-Glass Diamond Divider Panels
    for d in range(-4, 5):
        mat_d = m["amber"] if (d % 2 == 0) else m["teal"]
        add_box(f"StainedBack_{d+4}", (d * 0.34, -1.42, 1.06), (0.18, 0.08, 0.18), mat_d, rot=(0, math.pi * 0.25, 0), bevel=0.008)

    for side, sx in [("L", -1.52), ("R", 1.52)]:
        add_box(f"SideBack_{side}", (sx, -0.45, 0.62), (0.28, 1.72, 0.64), m["velvet"], bevel=0.07)
        add_box(f"SideDividerWood_{side}", (sx * 1.10, -0.45, 0.68), (0.14, 1.88, 0.92), m["mahogany"], bevel=0.02)
        add_box(f"SideDividerBrass_{side}", (sx * 1.10, -0.45, 1.16), (0.16, 1.92, 0.05), m["brass"], bevel=0.012)
        for sd in range(-2, 3):
            mat_s = m["amber"] if (sd % 2 == 0) else m["teal"]
            add_box(f"StainedSide_{side}_{sd+2}", (sx * 1.10, -0.45 + sd * 0.32, 0.98), (0.08, 0.17, 0.17), mat_s, rot=(math.pi * 0.25, 0, 0), bevel=0.006)

    # Iconic Stone Pedestal + Glowing Tiffany Mosaic Orb Lamp
    add_tiffany_pedestal("LampPedestal", 1.68, 0.56, m["stone"], m["mahogany"], m["brass"], m["tiffany"])

    # Two Iconic Red Velvet Square Ottomans in front of the booth (Blender +Y = Unity -Z front!)
    add_ottoman("OttomanL", -0.58, 1.18, m["cushion"], m["mahogany"], m["brass"])
    add_ottoman("OttomanR", 0.58, 1.18, m["cushion"], m["mahogany"], m["brass"])

    out_path = os.path.join(FURN_DIR, "Booth_Sofa.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa.glb ->", out_path)


def build_yakuza_corner_booth_glb():
    """Curved Corner VIP Booth (adds authentic Yakuza 0 booth variety for outer left/right booths)."""
    clear_scene()
    m = get_common_mats()

    # Sweeping curved arc banquette along the back/corners (9 curved segments)
    num_seg = 9
    radius_seat = 1.18
    radius_back = 1.54
    for i in range(num_seg):
        frac = i / (num_seg - 1)
        ang = math.radians(-165.0 + frac * 150.0)  # Sweeps around the back (-Y in Blender)
        sx = math.cos(ang) * radius_seat
        sy = math.sin(ang) * radius_seat * 0.82 - 0.18
        rot_z = ang + math.pi * 0.5
        add_box(f"CurveSeat_{i}", (sx, sy, 0.30), (0.58, 0.78, 0.28), m["cushion"], rot=(0, 0, rot_z), bevel=0.085)

        bx = math.cos(ang) * radius_back
        by = math.sin(ang) * radius_back * 0.82 - 0.18
        add_box(f"CurveBack_{i}", (bx, by, 0.68), (0.56, 0.28, 0.74), m["velvet"], rot=(0.10, 0, rot_z), bevel=0.075)
        add_box(f"CurveWood_{i}", (bx * 1.07, by * 1.06 - 0.03, 0.88), (0.60, 0.12, 0.58), m["mahogany"], rot=(0, 0, rot_z), bevel=0.02)
        add_box(f"CurveBrass_{i}", (bx * 1.07, by * 1.06 - 0.03, 1.18), (0.62, 0.14, 0.05), m["brass"], rot=(0, 0, rot_z), bevel=0.012)
        mat_d = m["amber"] if (i % 2 == 0) else m["teal"]
        add_box(f"CurveGlass_{i}", (bx * 1.07, by * 1.06 - 0.03, 1.02), (0.18, 0.08, 0.18), mat_d, rot=(0, math.pi * 0.25, rot_z), bevel=0.008)

    # Curved dark mahogany plinth
    add_cyl("CurvePlinth", (0, -0.35, 0.08), 1.65, 0.16, m["mahogany"], verts=32)
    add_cyl("CurveBrassKick", (0, -0.35, 0.025), 1.68, 0.05, m["brass"], verts=32)

    # Dual front corner Tiffany Orb pedestals on outer curve
    add_tiffany_pedestal("CornerLampR", 1.68, 0.52, m["stone"], m["mahogany"], m["brass"], m["tiffany"])

    # Two Red Velvet Ottomans facing the curved booth
    add_ottoman("CornerOttomanL", -0.56, 1.15, m["cushion"], m["mahogany"], m["brass"])
    add_ottoman("CornerOttomanR", 0.56, 1.15, m["cushion"], m["mahogany"], m["brass"])

    out_path = os.path.join(FURN_DIR, "Booth_Sofa_Corner.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa_Corner.glb ->", out_path)


def build_yakuza_booth_table_glb():
    """Authentic Yakuza 0 warm speckled-granite / burled-wood square cocktail table + brass pedestal + table lamp + menu."""
    clear_scene()
    m = get_common_mats()
    warm_granite = make_mat("WarmGraniteTop", (0.36, 0.26, 0.19, 1.0), metallic=0.08, roughness=0.22)
    menu_leather = make_mat("MenuLeather", (0.18, 0.04, 0.05, 1.0), metallic=0.05, roughness=0.45)
    lamp_glow = make_mat("TableLampShade", (1.0, 0.86, 0.52, 1.0), metallic=0.05, roughness=0.2, emission_color=(1.0, 0.84, 0.45, 1.0), emission_strength=1.9)

    # Sculpted weighted pedestal base + brass ring + column
    add_cyl("TableFoot", (0, 0.22, 0.03), 0.42, 0.06, m["mahogany"], verts=28)
    add_cyl("TableFootBrass", (0, 0.22, 0.065), 0.36, 0.025, m["brass"], verts=28)
    add_cyl("TableColumn", (0, 0.22, 0.34), 0.10, 0.56, m["mahogany"], verts=20)
    add_cyl("TableCollar", (0, 0.22, 0.60), 0.16, 0.05, m["brass"], verts=20)

    # Warm rectangular cocktail tabletop with mahogany apron & brass bevel
    add_box("TableTopWoodRim", (0, 0.22, 0.65), (1.62, 0.94, 0.065), m["mahogany"], bevel=0.018)
    add_box("TableTopStone", (0, 0.22, 0.688), (1.52, 0.84, 0.025), warm_granite, bevel=0.008)
    add_box("TableBrassEdge", (0, 0.22, 0.648), (1.64, 0.96, 0.018), m["brass"], bevel=0.005)

    # Small standing leather drink menu & brass table lamp
    add_box("MenuStand", (-0.52, 0.30, 0.78), (0.04, 0.18, 0.18), menu_leather, rot=(0, 0.18, 0.2), bevel=0.004)
    add_cyl("LampStem", (0.58, 0.22, 0.78), 0.03, 0.16, m["brass"], verts=16)
    add_cyl("LampShade", (0.58, 0.22, 0.89), 0.10, 0.11, lamp_glow, verts=20)

    out_path = os.path.join(FURN_DIR, "Booth_Table.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Table.glb ->", out_path)


def build_club_sunshine_interior_glb():
    """Ornate gold-framed arched alcoves, damask panels, brass sconces, aisle step-riser lights, and Grand Club Entrance."""
    clear_scene()
    mahogany = make_mat("DarkMahogany", (0.10, 0.036, 0.022, 1.0), metallic=0.05, roughness=0.38)
    damask = make_mat("DamaskRedGold", (0.36, 0.08, 0.06, 1.0), metallic=0.22, roughness=0.48)
    brass = make_mat("BrushedBrass", (0.90, 0.70, 0.24, 1.0), metallic=0.92, roughness=0.22)
    warm_glass = make_mat("SconceWarmGlass", (1.0, 0.86, 0.52, 1.0), metallic=0.05, roughness=0.15, emission_color=(1.0, 0.84, 0.46, 1.0), emission_strength=2.6)
    step_led = make_mat("StepRiserLED", (1.0, 0.88, 0.50, 1.0), metallic=0.05, roughness=0.15, emission_color=(1.0, 0.86, 0.44, 1.0), emission_strength=3.2)
    velvet_rope = make_mat("VelvetRopeRed", (0.45, 0.02, 0.05, 1.0), metallic=0.05, roughness=0.72)

    # 1. Ornate Back Wall Architectural Molding + Arched Damask Alcoves (Unity z = +5.9 -> Blender y = -5.9)
    for idx, px in enumerate([-6.0, -3.6, -1.2, 1.2, 3.6, 6.0, 8.8, 11.2, 13.6, 16.0, 18.4]):
        # Framed Damask Wall Panel with Arched Brass Crown
        add_box(f"DamaskFrame_{idx}", (px, -5.85, 3.25), (1.76, 0.10, 3.70), brass, bevel=0.02)
        add_box(f"DamaskInset_{idx}", (px, -5.80, 3.25), (1.56, 0.08, 3.45), damask, bevel=0.01)
        # Decorative brass diamond lattice inside alcove
        for lz in [2.3, 3.25, 4.2]:
            add_box(f"AlcoveDiamond_{idx}_{lz}", (px, -5.74, lz), (0.42, 0.04, 0.42), brass, rot=(0, math.pi * 0.25, 0), bevel=0.005)
        # Fluted Mahogany Pilaster between panels
        add_box(f"Pilaster_{idx}", (px + 1.2, -5.82, 3.1), (0.42, 0.28, 6.2), mahogany, bevel=0.025)
        add_box(f"PilasterCap_{idx}", (px + 1.2, -5.78, 5.75), (0.52, 0.34, 0.26), brass, bevel=0.02)
        add_box(f"PilasterBase_{idx}", (px + 1.2, -5.78, 0.35), (0.50, 0.32, 0.70), mahogany, bevel=0.02)
        # Sculpted Brass Wall Sconce on every pilaster
        add_cyl(f"SconceMount_{idx}", (px + 1.2, -5.64, 3.55), 0.09, 0.26, brass)
        add_cyl(f"SconceShade_{idx}", (px + 1.2, -5.56, 3.82), 0.14, 0.28, warm_glass)

    # Grand Stepped Crown Molding along entire back wall
    add_box("CrownMoldingWood", (6.0, -5.78, 6.15), (34.0, 0.38, 0.48), mahogany, bevel=0.03)
    add_box("CrownMoldingBrass", (6.0, -5.64, 5.92), (34.0, 0.14, 0.10), brass, bevel=0.015)

    # 2. Iconic Yakuza 0 Glowing Aisle Step-Riser Lights (between back and front rows in Left & Right Wings)
    for wing_x in [-1.92, 1.92, 12.58, 16.42]:
        # Subtle dark wood step riser trim between rows (Unity z = 0.55 -> Blender y = -0.55)
        add_box(f"AisleStepRiser_{wing_x}", (wing_x, -0.55, 0.05), (0.92, 0.22, 0.10), mahogany, bevel=0.01)
        for lx_off in [-0.28, 0.0, 0.28]:
            add_cyl(f"StepLED_{wing_x}_{lx_off}", (wing_x + lx_off, -0.44, 0.06), 0.032, 0.03, step_led, rot=(math.pi * 0.5, 0, 0), verts=14)
            add_cyl(f"StepLED2_{wing_x}_{lx_off}", (wing_x + lx_off, 0.85, 0.06), 0.032, 0.03, step_led, rot=(math.pi * 0.5, 0, 0), verts=14)

    # 3. GRAND CLUB ENTRANCE (Left Wall at x = -7.95, Unity z = 1.6 -> Blender y = -1.6)
    # Visible from the main gameplay camera so guests have a real architectural doorway!
    ex = -7.95
    ey = -1.60
    # Ornate Mahogany & Brass Portal Frame
    add_box("EntranceFrameL", (ex, ey - 1.18, 2.05), (0.36, 0.32, 4.10), mahogany, bevel=0.025)
    add_box("EntranceFrameR", (ex, ey + 1.18, 2.05), (0.36, 0.32, 4.10), mahogany, bevel=0.025)
    add_box("EntranceHeader", (ex, ey, 4.15), (0.42, 2.75, 0.38), mahogany, bevel=0.025)
    add_box("EntranceHeaderBrass", (ex + 0.18, ey, 4.02), (0.10, 2.65, 0.12), brass, bevel=0.012)
    # Glowing Frosted Foyer Transom Window above doors
    add_box("EntranceTransom", (ex + 0.04, ey, 3.62), (0.12, 2.05, 0.62), warm_glass, bevel=0.01)
    # Double Mahogany Club Doors (slightly ajar / welcoming with brass kickplates & long brass handles)
    add_box("EntranceDoorL", (ex - 0.02, ey - 0.52, 1.62), (0.14, 1.00, 3.18), mahogany, bevel=0.02)
    add_box("EntranceDoorR", (ex - 0.02, ey + 0.52, 1.62), (0.14, 1.00, 3.18), mahogany, bevel=0.02)
    add_box("DoorBrassTrimL", (ex + 0.06, ey - 0.52, 2.10), (0.04, 0.72, 1.45), brass, bevel=0.008)
    add_box("DoorBrassTrimR", (ex + 0.06, ey + 0.52, 2.10), (0.04, 0.72, 1.45), brass, bevel=0.008)
    add_cyl("DoorHandleL", (ex + 0.12, ey - 0.12, 1.35), 0.028, 0.62, brass, verts=16)
    add_cyl("DoorHandleR", (ex + 0.12, ey + 0.12, 1.35), 0.028, 0.62, brass, verts=16)
    add_box("DoorKickL", (ex + 0.06, ey - 0.52, 0.18), (0.04, 0.96, 0.32), brass, bevel=0.006)
    add_box("DoorKickR", (ex + 0.06, ey + 0.52, 0.18), (0.04, 0.96, 0.32), brass, bevel=0.006)
    # Brass Entrance Sconces flanking the doorway
    for sy in [ey - 1.42, ey + 1.42]:
        add_cyl(f"EntranceSconceM_{sy}", (ex + 0.18, sy, 2.75), 0.08, 0.24, brass)
        add_cyl(f"EntranceSconceG_{sy}", (ex + 0.24, sy, 2.98), 0.13, 0.26, warm_glass)
    # Velvet Rope Stanchions welcoming guests from the foyer
    for sy in [ey - 1.15, ey + 1.15]:
        add_cyl(f"StanchionBase_{sy}", (ex + 0.95, sy, 0.03), 0.16, 0.06, brass, verts=18)
        add_cyl(f"StanchionPost_{sy}", (ex + 0.95, sy, 0.50), 0.035, 0.94, brass, verts=16)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=16, ring_count=10, radius=0.065, location=(ex + 0.95, sy, 0.99))
        bpy.context.active_object.data.materials.append(brass)
        add_box(f"VelvetRope_{sy}", (ex + 0.52, sy, 0.78), (0.85, 0.05, 0.05), velvet_rope, bevel=0.01)

    out_path = os.path.join(ENV_DIR, "ClubInterior.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported ClubInterior.glb ->", out_path)


if __name__ == "__main__":
    build_yakuza_booth_sofa_glb()
    build_yakuza_corner_booth_glb()
    build_yakuza_booth_table_glb()
    build_club_sunshine_interior_glb()
