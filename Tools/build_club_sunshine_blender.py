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


def add_bevel_and_smooth(obj, width=0.025, segments=3):
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = width
    bev.segments = segments
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def add_box(name, loc, dim, mat, rot=(0, 0, 0), bevel=0.02):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (dim[0], dim[1], dim[2])
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    if bevel > 0:
        add_bevel_and_smooth(obj, width=bevel, segments=2)
    return obj


def add_cyl(name, loc, radius, depth, mat, rot=(0, 0, 0), verts=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def add_sphere(name, loc, radius, mat, segs=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def get_common_mats():
    return {
        "velvet": make_mat("OxbloodVelvet", (0.20, 0.009, 0.018, 1.0), metallic=0.0, roughness=0.85),
        "cushion": make_mat("OxbloodCushion", (0.27, 0.014, 0.028, 1.0), metallic=0.0, roughness=0.78),
        "mahogany": make_mat("OiledMahogany", (0.10, 0.036, 0.022, 1.0), metallic=0.02, roughness=0.35),
        "brass": make_mat("BrushedBrass", (0.88, 0.68, 0.22, 1.0), metallic=0.92, roughness=0.24),
        "stone": make_mat("TravertineStone", (0.26, 0.20, 0.16, 1.0), metallic=0.04, roughness=0.52),
        "nero": make_mat("NeroMarquinaMarble", (0.07, 0.06, 0.06, 1.0), metallic=0.06, roughness=0.16),
        "granite": make_mat("WarmSpeckledGranite", (0.36, 0.26, 0.19, 1.0), metallic=0.05, roughness=0.22),
        "mirror": make_mat("SmokedBronzeMirror", (0.18, 0.13, 0.09, 1.0), metallic=0.86, roughness=0.10),
        "amber": make_mat("StainedAmber", (0.95, 0.52, 0.12, 1.0), metallic=0.08, roughness=0.20, emission_color=(1.0, 0.58, 0.18, 1.0), emission_strength=0.85),
        "teal": make_mat("StainedTeal", (0.14, 0.65, 0.58, 1.0), metallic=0.08, roughness=0.20, emission_color=(0.18, 0.72, 0.62, 1.0), emission_strength=0.65),
        "tiffany": make_mat("TiffanyOrb", (1.0, 0.84, 0.42, 1.0), metallic=0.05, roughness=0.18, emission_color=(1.0, 0.82, 0.38, 1.0), emission_strength=2.4),
        "warm_led": make_mat("WarmLED2700K", (1.0, 0.86, 0.48, 1.0), metallic=0.02, roughness=0.15, emission_color=(1.0, 0.84, 0.44, 1.0), emission_strength=2.8),
        "cool_chill": make_mat("ChillerGlow", (0.82, 0.90, 1.0, 1.0), metallic=0.05, roughness=0.20, emission_color=(0.75, 0.86, 1.0, 1.0), emission_strength=1.1),
        "crystal": make_mat("CutCrystal", (0.88, 0.92, 0.96, 1.0), metallic=0.12, roughness=0.08),
        "silver": make_mat("HammeredSilver", (0.84, 0.86, 0.88, 1.0), metallic=0.94, roughness=0.20),
        "linen": make_mat("CrispWhiteLinen", (0.94, 0.92, 0.88, 1.0), metallic=0.0, roughness=0.85),
        "leather": make_mat("BurgundyLeather", (0.18, 0.035, 0.045, 1.0), metallic=0.04, roughness=0.42),
        "carpet_tier": make_mat("TierCarpetOxblood", (0.16, 0.022, 0.032, 1.0), metallic=0.0, roughness=0.94),
        "whisky": make_mat("WhiskyAmber", (0.68, 0.28, 0.04, 1.0), metallic=0.08, roughness=0.12, emission_color=(0.85, 0.38, 0.06, 1.0), emission_strength=0.55),
        "emerald": make_mat("ChampagneEmerald", (0.06, 0.28, 0.11, 1.0), metallic=0.08, roughness=0.14, emission_color=(0.08, 0.38, 0.14, 1.0), emission_strength=0.35),
        "ruby": make_mat("LiqueurRuby", (0.55, 0.04, 0.09, 1.0), metallic=0.08, roughness=0.14, emission_color=(0.72, 0.06, 0.12, 1.0), emission_strength=0.45),
    }


def add_ottoman(prefix, x, y, m):
    """Iconic Yakuza 0 Club Sunshine red velvet square footstool/ottoman."""
    add_box(f"{prefix}_Base", (x, y, 0.07), (0.50, 0.50, 0.14), m["mahogany"], bevel=0.015)
    add_box(f"{prefix}_Kick", (x, y, 0.025), (0.52, 0.52, 0.04), m["brass"], bevel=0.008)
    add_box(f"{prefix}_Cushion", (x, y, 0.28), (0.54, 0.54, 0.30), m["cushion"], bevel=0.075)


def add_tiffany_pedestal(prefix, x, y, m):
    add_box(f"{prefix}_Base", (x, y, 0.48), (0.34, 0.34, 0.96), m["stone"], bevel=0.02)
    add_box(f"{prefix}_Cap", (x, y, 0.98), (0.40, 0.40, 0.08), m["mahogany"], bevel=0.015)
    add_cyl(f"{prefix}_Collar", (x, y, 1.05), 0.10, 0.06, m["brass"])
    add_sphere(f"{prefix}_Orb", (x, y, 1.22), 0.17, m["tiffany"], segs=24, rings=16)


def build_yakuza_booth_sofa_glb():
    """Center U-shaped Club Sunshine velvet booth + stained-glass divider + Tiffany orb lamp + 2 red velvet ottomans."""
    clear_scene()
    m = get_common_mats()

    add_box("BoothPlinth", (0, -0.58, 0.08), (3.35, 1.90, 0.16), m["mahogany"], bevel=0.02)
    add_box("BrassKick", (0, -0.58, 0.025), (3.39, 1.94, 0.05), m["brass"], bevel=0.01)

    for i, x in enumerate([-0.96, 0.0, 0.96]):
        add_box(f"SeatBack_{i}", (x, -0.84, 0.30), (0.94, 0.80, 0.28), m["cushion"], bevel=0.09)
    add_box("SeatLeft", (-1.26, -0.04, 0.30), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09)
    add_box("SeatRight", (1.26, -0.04, 0.30), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09)

    for r in range(-3, 4):
        add_box(f"BackRib_{r+3}", (r * 0.45, -1.28, 0.68), (0.43, 0.28, 0.74), m["velvet"], rot=(0.12, 0, 0), bevel=0.075)
    add_box("BackWoodRail", (0, -1.42, 0.98), (3.44, 0.14, 0.42), m["mahogany"], bevel=0.025)
    add_box("BackBrassTrim", (0, -1.42, 1.21), (3.48, 0.16, 0.05), m["brass"], bevel=0.015)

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

    add_tiffany_pedestal("LampPedestal", 1.68, 0.56, m)
    add_ottoman("OttomanL", -0.58, 1.18, m)
    add_ottoman("OttomanR", 0.58, 1.18, m)

    out_path = os.path.join(FURN_DIR, "Booth_Sofa.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa.glb ->", out_path)


def build_yakuza_corner_booth_glb():
    """Curved Corner VIP Banquette (sweeping 150-deg arc for outer booths 1,3,4,6 & 7,9,10,12)."""
    clear_scene()
    m = get_common_mats()

    num_seg = 9
    radius_seat = 1.18
    radius_back = 1.54
    for i in range(num_seg):
        frac = i / (num_seg - 1)
        ang = math.radians(-165.0 + frac * 150.0)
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

    add_cyl("CurvePlinth", (0, -0.35, 0.08), 1.65, 0.16, m["mahogany"], verts=32)
    add_cyl("CurveBrassKick", (0, -0.35, 0.025), 1.68, 0.05, m["brass"], verts=32)
    add_tiffany_pedestal("CornerLampR", 1.68, 0.52, m)
    add_ottoman("CornerOttomanL", -0.56, 1.15, m)
    add_ottoman("CornerOttomanR", 0.56, 1.15, m)

    out_path = os.path.join(FURN_DIR, "Booth_Sofa_Corner.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa_Corner.glb ->", out_path)


def build_yakuza_booth_table_glb():
    """Speckled-granite square cocktail table + brass pedestal + leather menu + crystal ashtray + RESERVED card + table lamp."""
    clear_scene()
    m = get_common_mats()

    add_cyl("TableFoot", (0, 0.22, 0.03), 0.42, 0.06, m["mahogany"], verts=28)
    add_cyl("TableFootBrass", (0, 0.22, 0.065), 0.36, 0.025, m["brass"], verts=28)
    add_cyl("TableColumn", (0, 0.22, 0.34), 0.10, 0.56, m["mahogany"], verts=20)
    add_cyl("TableCollar", (0, 0.22, 0.60), 0.16, 0.05, m["brass"], verts=20)

    add_box("TableTopWoodRim", (0, 0.22, 0.65), (1.62, 0.94, 0.065), m["mahogany"], bevel=0.018)
    add_box("TableTopStone", (0, 0.22, 0.688), (1.52, 0.84, 0.025), m["granite"], bevel=0.008)
    add_box("TableBrassEdge", (0, 0.22, 0.648), (1.64, 0.96, 0.018), m["brass"], bevel=0.005)

    # Micro-storytelling baseline dressing: burgundy leather drink menu + gold crest
    add_box("MenuStand", (-0.56, 0.32, 0.78), (0.035, 0.17, 0.18), m["leather"], rot=(0, 0.18, 0.25), bevel=0.004)
    add_box("MenuGoldCrest", (-0.54, 0.32, 0.79), (0.01, 0.07, 0.07), m["brass"], rot=(0, 0.18, 0.25), bevel=0.002)
    # Cut-crystal square ashtray with brass rim
    add_box("CrystalAshtray", (-0.28, 0.46, 0.715), (0.12, 0.12, 0.032), m["crystal"], bevel=0.006)
    add_box("AshtrayBrassRim", (-0.28, 0.46, 0.732), (0.124, 0.124, 0.006), m["brass"], bevel=0.002)
    # Small brass RESERVED tent plaque
    add_box("ReservedTentA", (0.28, 0.44, 0.728), (0.11, 0.012, 0.06), m["brass"], rot=(0.35, 0, -0.15), bevel=0.002)
    add_box("ReservedTentB", (0.28, 0.47, 0.728), (0.11, 0.012, 0.06), m["brass"], rot=(-0.35, 0, -0.15), bevel=0.002)
    # Compact brass table lamp with glowing warm shade
    add_cyl("LampBase", (0.58, 0.22, 0.71), 0.075, 0.02, m["brass"], verts=18)
    add_cyl("LampStem", (0.58, 0.22, 0.79), 0.026, 0.15, m["brass"], verts=16)
    add_cyl("LampShade", (0.58, 0.22, 0.90), 0.105, 0.11, m["warm_led"], verts=20)

    out_path = os.path.join(FURN_DIR, "Booth_Table.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Table.glb ->", out_path)


def build_champagne_service_set_glb():
    """Active bottle-service setup: hammered silver ice bucket, emerald champagne bottle, 2 whisky tumblers, 2 flutes, oshibori towel tray."""
    clear_scene()
    m = get_common_mats()

    # Folded white linen napkin + hammered silver ice bucket + angled emerald champagne bottle
    add_box("ServiceNapkin", (-0.22, 0.0, 0.008), (0.34, 0.34, 0.012), m["linen"], rot=(0, 0, 0.18), bevel=0.004)
    add_cyl("IceBucket", (-0.22, 0.0, 0.13), 0.13, 0.24, m["silver"], verts=24)
    add_cyl("IceBucketRim", (-0.22, 0.0, 0.25), 0.138, 0.018, m["brass"], verts=24)
    add_cyl("ChampagneBody", (-0.20, 0.02, 0.26), 0.048, 0.24, m["emerald"], rot=(0.24, 0.15, 0), verts=20)
    add_cyl("ChampagneNeck", (-0.17, 0.06, 0.40), 0.020, 0.13, m["brass"], rot=(0.24, 0.15, 0), verts=16)

    # 2 Crystal Whisky Rocks Tumblers with amber whisky
    for gx, gy in [(0.16, 0.12), (0.36, -0.06)]:
        add_cyl(f"Tumbler_{gx}", (gx, gy, 0.055), 0.042, 0.10, m["crystal"], verts=18)
        add_cyl(f"WhiskyFill_{gx}", (gx, gy, 0.042), 0.036, 0.055, m["whisky"], verts=16)

    # 2 Tall Champagne Flutes for Hostess / Ladies' Glass
    for fx, fy in [(0.14, -0.14), (0.30, 0.16)]:
        add_cyl(f"FluteBase_{fx}", (fx, fy, 0.008), 0.032, 0.012, m["crystal"], verts=16)
        add_cyl(f"FluteStem_{fx}", (fx, fy, 0.065), 0.008, 0.105, m["crystal"], verts=12)
        add_cyl(f"FluteBowl_{fx}", (fx, fy, 0.155), 0.028, 0.10, m["crystal"], verts=18)

    # Rolled white Oshibori hot towel on dark-lacquer bamboo tray
    add_box("OshiboriTray", (-0.02, 0.22, 0.012), (0.20, 0.10, 0.018), m["mahogany"], bevel=0.004)
    add_cyl("OshiboriTowel", (-0.02, 0.22, 0.036), 0.024, 0.15, m["linen"], rot=(0, math.pi * 0.5, 0), verts=16)

    out_path = os.path.join(FURN_DIR, "Champagne_Set.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Champagne_Set.glb ->", out_path)


def build_hero_bar_and_backbar_glb():
    """Definitive Yakuza 0 Hero Bar Counter (7.6m) + Illuminated 3-Tier Back Bar + Arched Smoked Mirrors + 45 Bottles + Hanging Stemware Canopy."""
    clear_scene()
    m = get_common_mats()

    # Coordinate convention: Blender -Y = Unity +Z (toward Back Wall), Blender +Y = Unity -Z (toward Guests)
    # 1. BAR COUNTER (centered at y = 0.0, length 7.60m, height 1.08m)
    add_box("BarCarcass", (0, 0.0, 0.52), (7.50, 0.72, 1.04), m["mahogany"], bevel=0.015)
    # 45-degree / return wings at West & East ends
    add_box("BarReturnW", (-3.55, -0.58, 0.52), (0.44, 0.92, 1.04), m["mahogany"], bevel=0.015)
    add_box("BarReturnE", (3.55, -0.58, 0.52), (0.44, 0.92, 1.04), m["mahogany"], bevel=0.015)

    # Nero Marquina Veined Marble Bar Top Slab + Padded Oxblood Leather Arm Bolster + Brass Inlay
    add_box("BarMarbleTop", (0, 0.04, 1.06), (7.68, 0.90, 0.05), m["nero"], bevel=0.015)
    add_box("BarMarbleReturnW", (-3.55, -0.58, 1.06), (0.60, 0.96, 0.05), m["nero"], bevel=0.015)
    add_box("BarMarbleReturnE", (3.55, -0.58, 1.06), (0.60, 0.96, 0.05), m["nero"], bevel=0.015)
    add_box("BarLeatherBolster", (0, 0.47, 1.065), (7.72, 0.12, 0.065), m["leather"], bevel=0.025)
    add_box("BarBrassInlay", (0, 0.36, 1.088), (7.54, 0.014, 0.006), m["brass"], bevel=0.002)

    # 5 Recessed Mahogany Apron Coffers with Tufted Burgundy Velvet + Fluted Pilasters
    for ci in range(5):
        cx = -2.84 + ci * 1.42
        add_box(f"BarApronVelvet_{ci}", (cx, 0.37, 0.56), (1.18, 0.06, 0.68), m["velvet"], bevel=0.025)
        add_box(f"BarApronTrim_{ci}", (cx, 0.38, 0.56), (1.24, 0.03, 0.74), m["brass"], bevel=0.008)
        # Decorative upholstery brass studs
        for sx in [-0.36, 0.0, 0.36]:
            for sz in [0.38, 0.56, 0.74]:
                add_sphere(f"BarStud_{ci}_{sx}_{sz}", (cx + sx, 0.405, sz), 0.014, m["brass"], segs=8, rings=6)
    for pi in range(6):
        px = -3.55 + pi * 1.42
        add_box(f"BarPilaster_{pi}", (px, 0.38, 0.54), (0.16, 0.10, 0.96), m["mahogany"], bevel=0.015)
        add_box(f"BarPilasterCap_{pi}", (px, 0.40, 0.96), (0.20, 0.12, 0.06), m["brass"], bevel=0.008)

    # Concealed Under-Counter Warm 2700K LED Cove Wash
    add_box("BarUnderLED", (0, 0.40, 1.01), (7.40, 0.04, 0.025), m["warm_led"], bevel=0.004)

    # Brass Toe Kickplate & Solid 4.2cm Cylindrical Brass Foot Rail on Curved Brackets
    add_box("BarBrassKick", (0, 0.37, 0.07), (7.52, 0.04, 0.12), m["brass"], bevel=0.005)
    add_cyl("BarFootRail", (0, 0.56, 0.18), 0.024, 7.60, m["brass"], rot=(0, math.pi * 0.5, 0), verts=18)
    for bi in range(7):
        bx = -3.30 + bi * 1.10
        add_box(f"FootBracketH_{bi}", (bx, 0.46, 0.18), (0.04, 0.20, 0.04), m["brass"], bevel=0.006)
        add_cyl(f"FootBracketV_{bi}", (bx, 0.56, 0.09), 0.022, 0.18, m["brass"], verts=12)

    # West Return Service Pass-Through Props (Ice Bucket, Cocktail Shaker, Oshibori Tray)
    add_cyl("PassIceBucket", (-3.52, -0.35, 1.20), 0.12, 0.22, m["silver"], verts=20)
    add_cyl("PassShaker", (-3.25, -0.10, 1.19), 0.045, 0.20, m["silver"], verts=18)
    add_box("PassTowelTray", (-3.52, -0.72, 1.10), (0.24, 0.14, 0.02), m["mahogany"], bevel=0.004)
    add_cyl("PassTowel1", (-3.52, -0.75, 1.13), 0.024, 0.16, m["linen"], rot=(0, math.pi * 0.5, 0), verts=14)
    add_cyl("PassTowel2", (-3.52, -0.69, 1.13), 0.024, 0.16, m["linen"], rot=(0, math.pi * 0.5, 0), verts=14)

    # 2. BACK BAR ARCHITECTURE (y = -1.55m -> 1.15m clear bartender aisle behind counter)
    by = -1.55
    # Lower Mahogany Credenza + Tinted Glass Bottle Chillers
    add_box("BackBarCredenza", (0, by, 0.48), (7.80, 0.58, 0.96), m["mahogany"], bevel=0.018)
    add_box("BackBarCounterSlab", (0, by + 0.02, 0.98), (7.88, 0.64, 0.045), m["nero"], bevel=0.012)
    for chill_x in [-2.45, 2.45]:
        add_box(f"ChillerDoor_{chill_x}", (chill_x, by + 0.29, 0.48), (1.35, 0.04, 0.68), m["cool_chill"], bevel=0.008)
        add_box(f"ChillerFrame_{chill_x}", (chill_x, by + 0.30, 0.48), (1.42, 0.03, 0.74), m["brass"], bevel=0.006)

    # 3 Tall Arched Smoked-Bronze Beveled Mirrors + Fluted Mahogany Columns + Crown Cornice
    add_box("BackBarWallBacking", (0, by - 0.22, 2.55), (7.85, 0.16, 3.25), m["mahogany"], bevel=0.02)
    add_box("BackBarTopCornice", (0, by - 0.06, 4.18), (8.05, 0.52, 0.28), m["mahogany"], bevel=0.025)
    add_box("BackBarCorniceBrass", (0, by + 0.20, 4.06), (8.08, 0.06, 0.08), m["brass"], bevel=0.01)

    for mi, mx in enumerate([-2.45, 0.0, 2.45]):
        add_box(f"SmokedMirror_{mi}", (mx, by - 0.10, 2.42), (2.05, 0.05, 2.68), m["mirror"], bevel=0.012)
        add_box(f"MirrorBrassFrame_{mi}", (mx, by - 0.12, 2.42), (2.16, 0.04, 2.78), m["brass"], bevel=0.01)
    for cx in [-3.68, -1.22, 1.22, 3.68]:
        add_box(f"BackColumn_{cx}", (cx, by + 0.02, 2.52), (0.28, 0.36, 3.12), m["mahogany"], bevel=0.02)
        add_box(f"BackColumnCap_{cx}", (cx, by + 0.04, 3.98), (0.36, 0.42, 0.14), m["brass"], bevel=0.015)

    # 3-Tier Illuminated Amber-Glass Liquor Risers + 45 Sculpted Prestige & VIP Keep Bottles
    bottle_mats = [m["whisky"], m["emerald"], m["ruby"], m["whisky"], m["brass"]]
    for tier_idx, tz in enumerate([1.14, 1.62, 2.10, 2.58]):
        add_box(f"BottleShelfWood_{tier_idx}", (0, by + 0.06, tz - 0.025), (7.20, 0.28, 0.03), m["mahogany"], bevel=0.005)
        add_box(f"BottleShelfLED_{tier_idx}", (0, by + 0.06, tz - 0.004), (7.10, 0.20, 0.012), m["warm_led"], bevel=0.002)
        # Place rows of bottles across all 3 mirror bays
        for bi in range(-11, 12):
            bx = bi * 0.29
            if abs(abs(bx) - 1.22) < 0.20:
                continue  # clear vertical mahogany columns
            bmat = m["brass"] if (abs(bx) < 0.65 and tier_idx >= 2) else bottle_mats[(bi + tier_idx) % len(bottle_mats)]
            bh = 0.26 if (abs(bx) < 0.65) else 0.22
            br = 0.042 if (abs(bx) < 0.65) else 0.036
            add_cyl(f"Bottle_{tier_idx}_{bi}", (bx, by + 0.08, tz + bh * 0.5), br, bh, bmat, verts=12)
            add_cyl(f"BottleNeck_{tier_idx}_{bi}", (bx, by + 0.08, tz + bh + 0.045), 0.014, 0.09, m["brass"] if (bi % 2 == 0) else bmat, verts=10)
            # Authentic Japanese Cabaret VIP Keep-Bottle white paper neck tag on outer bays
            if abs(bx) > 1.45 and (bi + tier_idx) % 2 == 0:
                add_box(f"KeepTag_{tier_idx}_{bi}", (bx, by + 0.12, tz + bh - 0.02), (0.045, 0.012, 0.065), m["linen"], bevel=0.002)

    # 3. SUSPENDED OVERHEAD BRASS GLASSWARE CANOPY (z = 2.95m overhanging bar counter)
    add_box("GlassCanopySoffit", (0, -0.05, 3.18), (7.60, 0.96, 0.18), m["mahogany"], bevel=0.02)
    add_box("GlassCanopyBrassRim", (0, -0.05, 3.08), (7.66, 1.00, 0.05), m["brass"], bevel=0.01)
    for rx in [-3.2, -1.0, 1.0, 3.2]:
        add_cyl(f"CanopyHanger_{rx}", (rx, -0.05, 3.85), 0.03, 1.20, m["brass"], verts=14)
    # Inverted Brass Stemware Racks & Hanging Champagne Flutes + Pin-Spot LEDs
    for gx in [-2.6, -1.4, -0.2, 1.0, 2.2]:
        add_box(f"StemRack_{gx}", (gx, 0.05, 2.96), (0.95, 0.42, 0.022), m["brass"], bevel=0.004)
        add_cyl(f"CanopyPinSpot_{gx}", (gx, 0.25, 3.05), 0.045, 0.02, m["warm_led"], verts=14)
        for fi in range(-2, 3):
            fx = gx + fi * 0.17
            add_cyl(f"HangFlute_{gx}_{fi}", (fx, 0.05, 2.84), 0.026, 0.16, m["crystal"], verts=12)

    out_path = os.path.join(FURN_DIR, "Bar_Counter.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Hero Bar_Counter.glb ->", out_path)


def build_hero_bar_stool_glb():
    """Cast-brass tulip base + circular footrest + plush oxblood velvet seat + bentwood half-back bar stool."""
    clear_scene()
    m = get_common_mats()

    add_cyl("StoolBase", (0, 0, 0.02), 0.21, 0.04, m["brass"], verts=24)
    add_cyl("StoolColumn", (0, 0, 0.39), 0.036, 0.72, m["brass"], verts=18)
    # Circular footrest ring (8 brass segments around radius 0.19m at z = 0.30m)
    for si in range(12):
        ang = (si / 12.0) * math.pi * 2.0
        add_box(f"FootRing_{si}", (math.cos(ang) * 0.19, math.sin(ang) * 0.19, 0.30), (0.024, 0.11, 0.024), m["brass"], rot=(0, 0, ang), bevel=0.005)
    for sp in [0.0, math.pi * 0.5, math.pi, math.pi * 1.5]:
        add_box(f"FootSpoke_{sp}", (math.cos(sp) * 0.095, math.sin(sp) * 0.095, 0.30), (0.19, 0.02, 0.02), m["brass"], rot=(0, 0, sp), bevel=0.004)

    # Plush oxblood velvet cushion + brass piping + curved mahogany & velvet half-back
    add_cyl("StoolSeatTrim", (0, 0, 0.74), 0.22, 0.03, m["brass"], verts=24)
    add_cyl("StoolSeatCushion", (0, 0, 0.79), 0.215, 0.09, m["cushion"], verts=24)
    # Half-back on +Y (guest rear)
    add_box("StoolBackWood", (0, 0.19, 0.96), (0.36, 0.05, 0.26), m["mahogany"], rot=(-0.12, 0, 0), bevel=0.015)
    add_box("StoolBackVelvet", (0, 0.16, 0.96), (0.32, 0.04, 0.22), m["velvet"], rot=(-0.12, 0, 0), bevel=0.012)
    add_box("StoolBackBrass", (0, 0.19, 1.09), (0.37, 0.06, 0.025), m["brass"], rot=(-0.12, 0, 0), bevel=0.006)

    out_path = os.path.join(FURN_DIR, "Bar_Stool.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Hero Bar_Stool.glb ->", out_path)


def build_club_sunshine_interior_glb():
    """Arched damask alcoves, brass sconces, +0.16m elevated back tier + 2-step lit risers, Grand Entrance + Host Podium, and Backstage Service Door."""
    clear_scene()
    m = get_common_mats()
    damask = make_mat("DamaskRedGold", (0.36, 0.08, 0.06, 1.0), metallic=0.22, roughness=0.48)
    velvet_rope = make_mat("VelvetRopeRed", (0.45, 0.02, 0.05, 1.0), metallic=0.05, roughness=0.72)

    # 1. Back Wall Architectural Molding + Arched Damask Alcoves (Unity z = +5.9 -> Blender y = -5.9)
    for idx, px in enumerate([-6.0, -3.6, -1.2, 1.2, 3.6, 6.0, 8.8, 11.2, 13.6, 16.0, 18.4]):
        add_box(f"DamaskFrame_{idx}", (px, -5.85, 3.25), (1.76, 0.10, 3.70), m["brass"], bevel=0.02)
        add_box(f"DamaskInset_{idx}", (px, -5.80, 3.25), (1.56, 0.08, 3.45), damask, bevel=0.01)
        for lz in [2.3, 3.25, 4.2]:
            add_box(f"AlcoveDiamond_{idx}_{lz}", (px, -5.74, lz), (0.42, 0.04, 0.42), m["brass"], rot=(0, math.pi * 0.25, 0), bevel=0.005)
        add_box(f"Pilaster_{idx}", (px + 1.2, -5.82, 3.1), (0.42, 0.28, 6.2), m["mahogany"], bevel=0.025)
        add_box(f"PilasterCap_{idx}", (px + 1.2, -5.78, 5.75), (0.52, 0.34, 0.26), m["brass"], bevel=0.02)
        add_box(f"PilasterBase_{idx}", (px + 1.2, -5.78, 0.35), (0.50, 0.32, 0.70), m["mahogany"], bevel=0.02)
        add_cyl(f"SconceMount_{idx}", (px + 1.2, -5.64, 3.55), 0.09, 0.26, m["brass"])
        add_cyl(f"SconceShade_{idx}", (px + 1.2, -5.56, 3.82), 0.14, 0.28, m["warm_led"])

    add_box("CrownMoldingWood", (6.0, -5.78, 6.15), (34.0, 0.38, 0.48), m["mahogany"], bevel=0.03)
    add_box("CrownMoldingBrass", (6.0, -5.64, 5.92), (34.0, 0.14, 0.10), m["brass"], bevel=0.015)

    # 2. +0.16m ELEVATED BACK BOOTH & BAR TIER PLATFORM + 2-STEP WARM-LIT RISER
    # Spans Unity z = +0.55m to +6.2m (Blender y = -0.55 to -6.2) across both wings
    add_box("BackTierPlatform", (6.0, -3.40, 0.08), (33.5, 5.70, 0.16), m["carpet_tier"], bevel=0.01)
    # 2-Step Mahogany Riser + Brushed Brass Step Nosing along z = +0.55m (Blender y = -0.55)
    add_box("TierStepLower", (6.0, -0.38, 0.04), (33.5, 0.36, 0.08), m["mahogany"], bevel=0.01)
    add_box("TierStepNosingTop", (6.0, -0.55, 0.162), (33.5, 0.06, 0.018), m["brass"], bevel=0.004)
    add_box("TierStepNosingLow", (6.0, -0.20, 0.082), (33.5, 0.06, 0.018), m["brass"], bevel=0.004)
    # Glowing 2700K Warm Step-Riser LED pin-lights across all booth alleys
    for wing_x in [-5.75, -1.92, 1.92, 5.75, 12.58, 16.42]:
        for lx_off in [-0.30, 0.0, 0.30]:
            add_cyl(f"StepLEDTop_{wing_x}_{lx_off}", (wing_x + lx_off, -0.52, 0.125), 0.028, 0.025, m["warm_led"], rot=(math.pi * 0.5, 0, 0), verts=12)
            add_cyl(f"StepLEDLow_{wing_x}_{lx_off}", (wing_x + lx_off, -0.18, 0.045), 0.028, 0.025, m["warm_led"], rot=(math.pi * 0.5, 0, 0), verts=12)

    # 3. GRAND CLUB ENTRANCE (West Wall x = -7.95, Unity z = +1.0 -> Blender y = -1.0) + HOST RECEPTION PODIUM
    ex, ey = -7.95, -1.00
    add_box("EntranceFrameL", (ex, ey - 1.18, 2.05), (0.36, 0.32, 4.10), m["mahogany"], bevel=0.025)
    add_box("EntranceFrameR", (ex, ey + 1.18, 2.05), (0.36, 0.32, 4.10), m["mahogany"], bevel=0.025)
    add_box("EntranceHeader", (ex, ey, 4.15), (0.42, 2.75, 0.38), m["mahogany"], bevel=0.025)
    add_box("EntranceHeaderBrass", (ex + 0.18, ey, 4.02), (0.10, 2.65, 0.12), m["brass"], bevel=0.012)
    add_box("EntranceTransom", (ex + 0.04, ey, 3.62), (0.12, 2.05, 0.62), m["warm_led"], bevel=0.01)
    add_box("EntranceDoorL", (ex - 0.02, ey - 0.52, 1.62), (0.14, 1.00, 3.18), m["mahogany"], bevel=0.02)
    add_box("EntranceDoorR", (ex - 0.02, ey + 0.52, 1.62), (0.14, 1.00, 3.18), m["mahogany"], bevel=0.02)
    add_box("DoorBrassTrimL", (ex + 0.06, ey - 0.52, 2.10), (0.04, 0.72, 1.45), m["brass"], bevel=0.008)
    add_box("DoorBrassTrimR", (ex + 0.06, ey + 0.52, 2.10), (0.04, 0.72, 1.45), m["brass"], bevel=0.008)
    add_cyl("DoorHandleL", (ex + 0.12, ey - 0.12, 1.35), 0.028, 0.62, m["brass"], verts=16)
    add_cyl("DoorHandleR", (ex + 0.12, ey + 0.12, 1.35), 0.028, 0.62, m["brass"], verts=16)
    add_box("DoorKickL", (ex + 0.06, ey - 0.52, 0.18), (0.04, 0.96, 0.32), m["brass"], bevel=0.006)
    add_box("DoorKickR", (ex + 0.06, ey + 0.52, 0.18), (0.04, 0.96, 0.32), m["brass"], bevel=0.006)
    for sy in [ey - 1.42, ey + 1.42]:
        add_cyl(f"EntranceSconceM_{sy}", (ex + 0.18, sy, 2.75), 0.08, 0.24, m["brass"])
        add_cyl(f"EntranceSconceG_{sy}", (ex + 0.24, sy, 2.98), 0.13, 0.26, m["warm_led"])
    for sy in [ey - 1.15, ey + 1.15]:
        add_cyl(f"StanchionBase_{sy}", (ex + 0.95, sy, 0.03), 0.16, 0.06, m["brass"], verts=18)
        add_cyl(f"StanchionPost_{sy}", (ex + 0.95, sy, 0.50), 0.035, 0.94, m["brass"], verts=16)
        add_sphere(f"StanchionBall_{sy}", (ex + 0.95, sy, 0.99), 0.065, m["brass"], segs=14, rings=10)
        add_box(f"VelvetRope_{sy}", (ex + 0.52, sy, 0.78), (0.85, 0.05, 0.05), velvet_rope, bevel=0.01)

    # Host Reception Podium with Guest Ledger & Warm Banker's Lamp inside Entrance
    px_pod, py_pod = ex + 1.15, ey + 1.65
    add_box("HostPodiumBody", (px_pod, py_pod, 0.56), (0.62, 0.56, 1.12), m["mahogany"], bevel=0.018)
    add_box("HostPodiumTrim", (px_pod, py_pod, 1.13), (0.68, 0.62, 0.04), m["brass"], bevel=0.008)
    add_box("HostLedger", (px_pod, py_pod, 1.17), (0.36, 0.28, 0.03), m["leather"], rot=(0, 0.12, 0.25), bevel=0.005)
    add_cyl("PodiumLampStem", (px_pod - 0.18, py_pod - 0.15, 1.28), 0.02, 0.26, m["brass"], verts=12)
    add_box("PodiumBankerShade", (px_pod - 0.14, py_pod - 0.15, 1.41), (0.18, 0.10, 0.08), m["warm_led"], bevel=0.015)

    # 4. BACKSTAGE STAFF SERVICE DOOR (Back-Left Wall x = -6.8, Unity z = +5.75 -> Blender y = -5.75)
    sx_door, sy_door = -6.80, -5.72
    add_box("StaffDoorFrame", (sx_door, sy_door, 1.45), (1.32, 0.22, 2.60), m["mahogany"], bevel=0.02)
    add_box("StaffDoorLeaf", (sx_door, sy_door + 0.04, 1.40), (1.12, 0.10, 2.42), m["mahogany"], bevel=0.015)
    add_box("StaffDoorPushPlate", (sx_door + 0.34, sy_door + 0.10, 1.25), (0.14, 0.02, 0.42), m["brass"], bevel=0.004)
    add_cyl("StaffDoorPorthole", (sx_door, sy_door + 0.10, 1.92), 0.16, 0.03, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=18)

    out_path = os.path.join(ENV_DIR, "ClubInterior.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported ClubInterior.glb ->", out_path)


if __name__ == "__main__":
    build_yakuza_booth_sofa_glb()
    build_yakuza_corner_booth_glb()
    build_yakuza_booth_table_glb()
    build_champagne_service_set_glb()
    build_hero_bar_and_backbar_glb()
    build_hero_bar_stool_glb()
    build_club_sunshine_interior_glb()
