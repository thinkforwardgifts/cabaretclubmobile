import os
import math
import bpy
import bmesh

BASE = r"C:\Users\erics\CabaretClubMobile"
FURN_DIR = os.path.join(BASE, "Assets", "Models", "Furniture")
ENV_DIR = os.path.join(BASE, "Assets", "Models", "Environment")
PBR_DIR = os.path.join(BASE, "Assets", "Textures", "PBR")
TEX_DIR = os.path.join(BASE, "Assets", "Textures")
os.makedirs(FURN_DIR, exist_ok=True)
os.makedirs(ENV_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def box_project_uvs(obj, tile_size=1.5):
    """Assign clean world-scale box-projected UVs so large floors & curved plinths NEVER stretch textures."""
    mesh = obj.data
    if not mesh.uv_layers:
        mesh.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(mesh)
    uv_layer = bm.loops.layers.uv.verify()
    mat_w = obj.matrix_world
    for f in bm.faces:
        n = f.normal
        ax, ay, az = abs(n.x), abs(n.y), abs(n.z)
        for loop in f.loops:
            co = mat_w @ loop.vert.co
            if az >= ax and az >= ay:
                u, v = co.x / tile_size, co.y / tile_size
            elif ax >= ay:
                u, v = co.y / tile_size, co.z / tile_size
            else:
                u, v = co.x / tile_size, co.z / tile_size
            loop[uv_layer].uv = (u, v)
    bm.to_mesh(mesh)
    bm.free()


def make_mat(name, base_color, metallic=0.0, roughness=0.5, emission_color=None, emission_strength=0.0,
             albedo_tex=None, normal_tex=None, rough_tex=None, normal_strength=0.45, alpha_tex=None, emission_tex=None):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness

    if albedo_tex and os.path.exists(albedo_tex):
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(albedo_tex, check_existing=True)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
        if alpha_tex:
            nt.links.new(tex.outputs["Alpha"], bsdf.inputs["Alpha"])
        if emission_tex and emission_strength > 0.0:
            nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
            bsdf.inputs["Emission Strength"].default_value = emission_strength

    if rough_tex and os.path.exists(rough_tex):
        rtex = nt.nodes.new("ShaderNodeTexImage")
        rtex.image = bpy.data.images.load(rough_tex, check_existing=True)
        rtex.image.colorspace_settings.name = "Non-Color"
        nt.links.new(rtex.outputs["Color"], bsdf.inputs["Roughness"])

    if normal_tex and os.path.exists(normal_tex):
        ntex = nt.nodes.new("ShaderNodeTexImage")
        ntex.image = bpy.data.images.load(normal_tex, check_existing=True)
        ntex.image.colorspace_settings.name = "Non-Color"
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        nmap.inputs["Strength"].default_value = normal_strength
        nt.links.new(ntex.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], bsdf.inputs["Normal"])

    if not emission_tex and emission_color is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    return mat


def add_bevel_and_smooth(obj, width=0.018, segments=2):
    bev = obj.modifiers.new("Bevel", "BEVEL")
    bev.width = width
    bev.segments = segments
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def add_box(name, loc, dim, mat, rot=(0, 0, 0), bevel=0.014, world_uv_tile=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (dim[0], dim[1], dim[2])
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    if world_uv_tile > 0.0:
        box_project_uvs(obj, tile_size=world_uv_tile)
    if bevel > 0:
        add_bevel_and_smooth(obj, width=bevel, segments=2)
    return obj


def add_cyl(name, loc, radius, depth, mat, rot=(0, 0, 0), verts=24, world_uv_tile=0.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    if world_uv_tile > 0.0:
        box_project_uvs(obj, tile_size=world_uv_tile)
    bpy.ops.object.shade_smooth()
    return obj


def add_sphere(name, loc, radius, mat, segs=22, rings=14):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def add_contact_shadow(name, x, y, radius_x, radius_y, mat):
    bpy.ops.mesh.primitive_plane_add(size=1.0, location=(x, y, 0.006))
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = (radius_x * 2.0, radius_y * 2.0, 1.0)
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    return obj


def get_common_mats():
    return {
        "velvet": make_mat(
            "OxbloodVelvet", (0.25, 0.03, 0.05, 1.0), metallic=0.0, roughness=0.88,
            albedo_tex=os.path.join(PBR_DIR, "velvet_albedo.png"),
            normal_tex=os.path.join(PBR_DIR, "velvet_normal.png"),
            rough_tex=os.path.join(PBR_DIR, "velvet_rough.png"), normal_strength=0.45
        ),
        "cushion": make_mat(
            "OxbloodCushion", (0.30, 0.04, 0.06, 1.0), metallic=0.0, roughness=0.84,
            albedo_tex=os.path.join(PBR_DIR, "velvet_albedo.png"),
            normal_tex=os.path.join(PBR_DIR, "velvet_normal.png"),
            rough_tex=os.path.join(PBR_DIR, "velvet_rough.png"), normal_strength=0.40
        ),
        "mahogany": make_mat(
            "OiledMahogany", (0.10, 0.036, 0.022, 1.0), metallic=0.02, roughness=0.42,
            albedo_tex=os.path.join(PBR_DIR, "mahogany_albedo.png"),
            normal_tex=os.path.join(PBR_DIR, "mahogany_normal.png"),
            rough_tex=os.path.join(PBR_DIR, "mahogany_rough.png"), normal_strength=0.40
        ),
        "shadow_reveal": make_mat("ShadowReveal", (0.015, 0.008, 0.008, 1.0), metallic=0.0, roughness=0.95),
        "brass": make_mat(
            "BrushedAgedBrass", (0.62, 0.48, 0.17, 1.0), metallic=0.88, roughness=0.35,
            albedo_tex=os.path.join(PBR_DIR, "brass_albedo.png"),
            normal_tex=os.path.join(PBR_DIR, "brass_normal.png"),
            rough_tex=os.path.join(PBR_DIR, "brass_rough.png"), normal_strength=0.25
        ),
        "stone": make_mat("TravertineStone", (0.22, 0.16, 0.13, 1.0), metallic=0.03, roughness=0.56),
        "nero": make_mat(
            "NeroMarquinaMarble", (0.09, 0.08, 0.08, 1.0), metallic=0.06, roughness=0.18,
            albedo_tex=os.path.join(PBR_DIR, "nero_stone_albedo.png"),
            normal_tex=os.path.join(PBR_DIR, "nero_stone_normal.png"),
            rough_tex=os.path.join(PBR_DIR, "nero_stone_rough.png"), normal_strength=0.16
        ),
        "mirror": make_mat("SmokedBronzeMirror", (0.18, 0.13, 0.09, 1.0), metallic=0.86, roughness=0.10),
        "amber": make_mat("StainedAmber", (0.90, 0.46, 0.10, 1.0), metallic=0.08, roughness=0.20, emission_color=(1.0, 0.54, 0.14, 1.0), emission_strength=0.85),
        "teal": make_mat("StainedTeal", (0.12, 0.56, 0.50, 1.0), metallic=0.08, roughness=0.20, emission_color=(0.16, 0.64, 0.56, 1.0), emission_strength=0.65),
        "tiffany": make_mat(
            "TiffanyMosaicOrb", (1.0, 0.80, 0.40, 1.0), metallic=0.05, roughness=0.22,
            albedo_tex=os.path.join(PBR_DIR, "tiffany_mosaic.png"), emission_tex=True, emission_strength=1.35
        ),
        "exit_jp": make_mat(
            "JapaneseExitSign", (0.1, 0.8, 0.3, 1.0), metallic=0.0, roughness=0.25,
            albedo_tex=os.path.join(PBR_DIR, "exit_sign_jp.png"), emission_tex=True, emission_strength=1.6
        ),
        "warm_led": make_mat("WarmLED2700K", (1.0, 0.82, 0.44, 1.0), metallic=0.02, roughness=0.18, emission_color=(1.0, 0.80, 0.40, 1.0), emission_strength=2.2),
        "cool_chill": make_mat("ChillerGlow", (0.82, 0.90, 1.0, 1.0), metallic=0.05, roughness=0.20, emission_color=(0.75, 0.86, 1.0, 1.0), emission_strength=0.95),
        "crystal": make_mat("CutCrystal", (0.86, 0.90, 0.94, 1.0), metallic=0.12, roughness=0.08),
        "silver": make_mat("HammeredSilver", (0.82, 0.84, 0.86, 1.0), metallic=0.94, roughness=0.22),
        "linen": make_mat("CrispWhiteLinen", (0.92, 0.90, 0.86, 1.0), metallic=0.0, roughness=0.88),
        "leather": make_mat("BurgundyLeather", (0.18, 0.035, 0.045, 1.0), metallic=0.04, roughness=0.45),
        "carpet_tier": make_mat(
            "TierCarpetOxblood", (0.28, 0.04, 0.06, 1.0), metallic=0.0, roughness=0.95,
            albedo_tex=os.path.join(TEX_DIR, "cabaret_carpet.png"),
            normal_tex=os.path.join(TEX_DIR, "carpet_normal.png"), normal_strength=0.65
        ),
        "whisky": make_mat("WhiskyAmber", (0.68, 0.28, 0.04, 1.0), metallic=0.08, roughness=0.12, emission_color=(0.82, 0.36, 0.05, 1.0), emission_strength=0.45),
        "emerald": make_mat("ChampagneEmerald", (0.06, 0.28, 0.11, 1.0), metallic=0.08, roughness=0.14, emission_color=(0.08, 0.36, 0.14, 1.0), emission_strength=0.30),
        "ruby": make_mat("LiqueurRuby", (0.55, 0.04, 0.09, 1.0), metallic=0.08, roughness=0.14, emission_color=(0.68, 0.06, 0.12, 1.0), emission_strength=0.40),
        "palm_leaf": make_mat("ParlorPalmLeaf", (0.05, 0.17, 0.06, 1.0), metallic=0.0, roughness=0.48),
        "rose_petal": make_mat("CrimsonRose", (0.65, 0.04, 0.08, 1.0), metallic=0.0, roughness=0.55),
        "white_rose": make_mat("WhiteRose", (0.94, 0.90, 0.84, 1.0), metallic=0.0, roughness=0.55),
        "porcelain": make_mat("PorcelainDish", (0.90, 0.88, 0.84, 1.0), metallic=0.02, roughness=0.18),
        "lemon": make_mat("LemonWedge", (0.92, 0.78, 0.14, 1.0), metallic=0.0, roughness=0.45),
        "ice": make_mat("FrostedIceCube", (0.88, 0.94, 0.98, 1.0), metallic=0.05, roughness=0.14, emission_color=(0.78, 0.88, 0.96, 1.0), emission_strength=0.18),
        "champagne_gold": make_mat("ChampagneGold", (0.94, 0.82, 0.42, 1.0), metallic=0.06, roughness=0.10, emission_color=(0.96, 0.84, 0.45, 1.0), emission_strength=0.35),
        "cove_amber": make_mat("BacklitAmberCove", (1.0, 0.62, 0.18, 1.0), metallic=0.0, roughness=0.22, emission_color=(1.0, 0.58, 0.16, 1.0), emission_strength=1.85),
        "cig_filter": make_mat("CigaretteFilter", (0.76, 0.48, 0.20, 1.0), metallic=0.0, roughness=0.72),
        "snack_choc": make_mat("DarkChocolate", (0.14, 0.05, 0.03, 1.0), metallic=0.02, roughness=0.32),
        "snack_cheese": make_mat("AgedCheese", (0.92, 0.76, 0.34, 1.0), metallic=0.0, roughness=0.50),
        "contact_shadow": make_mat(
            "ContactShadowMat", (0.02, 0.005, 0.01, 1.0), metallic=0.0, roughness=1.0,
            albedo_tex=os.path.join(PBR_DIR, "contact_shadow.png"), alpha_tex=True
        ),
    }


def add_ottoman(prefix, x, y, m):
    add_contact_shadow(f"{prefix}_Shadow", x, y, 0.36, 0.36, m["contact_shadow"])
    for fx in [-0.18, 0.18]:
        for fy in [-0.18, 0.18]:
            add_cyl(f"{prefix}_Foot_{fx}_{fy}", (x + fx, y + fy, 0.02), 0.032, 0.04, m["mahogany"], verts=12)
    add_box(f"{prefix}_Base", (x, y, 0.09), (0.50, 0.50, 0.10), m["mahogany"], bevel=0.015)
    add_box(f"{prefix}_Kick", (x, y, 0.052), (0.52, 0.52, 0.032), m["brass"], bevel=0.006)
    add_box(f"{prefix}_Cushion", (x, y, 0.29), (0.54, 0.54, 0.30), m["cushion"], bevel=0.075, world_uv_tile=0.8)


def add_tiffany_pedestal(prefix, x, y, m):
    add_contact_shadow(f"{prefix}_Shadow", x, y, 0.30, 0.30, m["contact_shadow"])
    add_box(f"{prefix}_Reveal", (x, y, 0.015), (0.31, 0.31, 0.03), m["shadow_reveal"], bevel=0.004)
    add_box(f"{prefix}_Kick", (x, y, 0.055), (0.36, 0.36, 0.05), m["brass"], bevel=0.008)
    add_box(f"{prefix}_Base", (x, y, 0.50), (0.34, 0.34, 0.88), m["stone"], bevel=0.02)
    add_box(f"{prefix}_Cap", (x, y, 0.98), (0.40, 0.40, 0.08), m["mahogany"], bevel=0.015)
    add_cyl(f"{prefix}_Collar", (x, y, 1.05), 0.10, 0.06, m["brass"])
    add_sphere(f"{prefix}_Orb", (x, y, 1.22), 0.17, m["tiffany"], segs=24, rings=16)


def add_palm_planter(prefix, x, y, m):
    add_contact_shadow(f"{prefix}_Shadow", x, y, 0.44, 0.44, m["contact_shadow"])
    add_box(f"{prefix}_Reveal", (x, y, 0.015), (0.50, 0.50, 0.03), m["shadow_reveal"], bevel=0.004)
    add_box(f"{prefix}_Body", (x, y, 0.25), (0.56, 0.56, 0.44), m["mahogany"], bevel=0.018)
    add_box(f"{prefix}_BrassBase", (x, y, 0.06), (0.58, 0.58, 0.05), m["brass"], bevel=0.008)
    add_box(f"{prefix}_BrassRim", (x, y, 0.47), (0.60, 0.60, 0.04), m["brass"], bevel=0.008)
    for fi in range(7):
        ang = (fi / 7.0) * math.pi * 2.0 + 0.3
        add_box(f"{prefix}_Frond_{fi}", (x + math.cos(ang) * 0.16, y + math.sin(ang) * 0.16, 0.64), (0.09, 0.36, 0.022), m["palm_leaf"], rot=(0.55, 0.12, ang - math.pi * 0.5), bevel=0.005)
    for fi in range(4):
        ang = (fi / 4.0) * math.pi * 2.0
        add_box(f"{prefix}_TopFrond_{fi}", (x + math.cos(ang) * 0.08, y + math.sin(ang) * 0.08, 0.72), (0.07, 0.26, 0.018), m["palm_leaf"], rot=(0.35, 0.08, ang - math.pi * 0.5), bevel=0.004)


def build_cabaret_booth_sofa_glb():
    clear_scene()
    m = get_common_mats()

    add_contact_shadow("BoothBaseShadow", 0, -0.58, 1.92, 1.18, m["contact_shadow"])
    add_box("BoothShadowReveal", (0, -0.58, 0.012), (3.26, 1.82, 0.025), m["shadow_reveal"], bevel=0.004)
    add_box("BrassKick", (0, -0.58, 0.048), (3.44, 1.98, 0.048), m["brass"], bevel=0.008)
    add_box("BoothPlinthMolding", (0, -0.58, 0.088), (3.42, 1.96, 0.036), m["mahogany"], bevel=0.014)
    add_box("BoothPlinth", (0, -0.58, 0.142), (3.36, 1.90, 0.086), m["mahogany"], bevel=0.018)
    add_box("BoothPlinthBrassBead", (0, -0.58, 0.188), (3.39, 1.93, 0.018), m["brass"], bevel=0.005)

    for i, x in enumerate([-0.96, 0.0, 0.96]):
        add_box(f"SeatBack_{i}", (x, -0.84, 0.31), (0.94, 0.80, 0.28), m["cushion"], bevel=0.09, world_uv_tile=1.0)
    add_box("SeatLeft", (-1.26, -0.04, 0.31), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09, world_uv_tile=1.0)
    add_box("SeatRight", (1.26, -0.04, 0.31), (0.76, 0.90, 0.28), m["cushion"], bevel=0.09, world_uv_tile=1.0)

    for r in range(-3, 4):
        add_box(f"BackRib_{r+3}", (r * 0.45, -1.28, 0.68), (0.43, 0.28, 0.74), m["velvet"], rot=(0.12, 0, 0), bevel=0.075, world_uv_tile=1.0)
    add_box("BackWoodRail", (0, -1.42, 0.98), (3.44, 0.14, 0.42), m["mahogany"], bevel=0.022)
    add_box("BackBrassTrim", (0, -1.42, 1.21), (3.48, 0.16, 0.05), m["brass"], bevel=0.012)

    for d in range(-4, 5):
        mat_d = m["amber"] if (d % 2 == 0) else m["teal"]
        add_box(f"StainedBack_{d+4}", (d * 0.34, -1.40, 1.07), (0.19, 0.10, 0.19), mat_d, rot=(0, math.pi * 0.25, 0), bevel=0.008)

    for side, sx in [("L", -1.52), ("R", 1.52)]:
        add_box(f"SideBack_{side}", (sx, -0.45, 0.62), (0.28, 1.72, 0.64), m["velvet"], bevel=0.07, world_uv_tile=1.0)
        add_box(f"SideDividerWood_{side}", (sx * 1.10, -0.45, 0.68), (0.14, 1.88, 0.92), m["mahogany"], bevel=0.02)
        out_x = sx * 1.10 + (-0.075 if side == "L" else 0.075)
        add_box(f"WainscotTrim_{side}", (out_x, -0.45, 0.52), (0.025, 1.48, 0.46), m["brass"], bevel=0.005)
        add_box(f"WainscotInset_{side}", (out_x, -0.45, 0.52), (0.032, 1.38, 0.38), m["mahogany"], bevel=0.006)
        add_box(f"SideDividerBrass_{side}", (sx * 1.10, -0.45, 1.16), (0.16, 1.92, 0.05), m["brass"], bevel=0.012)
        for sd in range(-2, 3):
            mat_s = m["amber"] if (sd % 2 == 0) else m["teal"]
            add_box(f"StainedSide_{side}_{sd+2}", (sx * 1.10, -0.45 + sd * 0.32, 0.99), (0.10, 0.18, 0.18), mat_s, rot=(math.pi * 0.25, 0, 0), bevel=0.006)

    add_tiffany_pedestal("LampPedestal", 1.68, 0.56, m)
    add_ottoman("OttomanL", -0.58, 1.18, m)
    add_ottoman("OttomanR", 0.58, 1.18, m)

    out_path = os.path.join(FURN_DIR, "Booth_Sofa.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa.glb ->", out_path)


def build_cabaret_corner_booth_glb():
    """Curved Corner VIP Banquette with TILED CRIMSON CARPET floor (kills shiny wood disc!) + aged brass curb."""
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
        add_box(f"CurveSeat_{i}", (sx, sy, 0.31), (0.58, 0.78, 0.28), m["cushion"], rot=(0, 0, rot_z), bevel=0.085, world_uv_tile=1.0)

        bx = math.cos(ang) * radius_back
        by = math.sin(ang) * radius_back * 0.82 - 0.18
        add_box(f"CurveBack_{i}", (bx, by, 0.68), (0.56, 0.28, 0.74), m["velvet"], rot=(0.10, 0, rot_z), bevel=0.075, world_uv_tile=1.0)
        add_box(f"CurveWood_{i}", (bx * 1.07, by * 1.06 - 0.03, 0.88), (0.60, 0.12, 0.58), m["mahogany"], rot=(0, 0, rot_z), bevel=0.02)
        add_box(f"CurveBrass_{i}", (bx * 1.07, by * 1.06 - 0.03, 1.18), (0.62, 0.14, 0.05), m["brass"], rot=(0, 0, rot_z), bevel=0.012)
        mat_d = m["amber"] if (i % 2 == 0) else m["teal"]
        add_box(f"CurveGlass_{i}", (bx * 1.07, by * 1.05 - 0.02, 1.03), (0.19, 0.10, 0.19), mat_d, rot=(0, math.pi * 0.25, rot_z), bevel=0.008)

    # Tiled crimson carpet curved plinth (world UV projected — ZERO shiny radial wood disc!) + stepped beveled plinth molding & aged-brass curb
    add_contact_shadow("CurveBaseShadow", 0, -0.35, 1.92, 1.92, m["contact_shadow"])
    add_cyl("CurveReveal", (0, -0.35, 0.012), 1.60, 0.025, m["shadow_reveal"], verts=32)
    add_cyl("CurveBrassKick", (0, -0.35, 0.044), 1.71, 0.040, m["brass"], verts=32)
    add_cyl("CurvePlinthMolding", (0, -0.35, 0.076), 1.69, 0.032, m["mahogany"], verts=32)
    add_cyl("CurveCarpetPlinth", (0, -0.35, 0.122), 1.65, 0.078, m["carpet_tier"], verts=32, world_uv_tile=1.5)
    add_cyl("CurveBrassBead", (0, -0.35, 0.163), 1.665, 0.016, m["brass"], verts=32)
    add_tiffany_pedestal("CornerLampR", 1.68, 0.52, m)
    add_ottoman("CornerOttomanL", -0.56, 1.15, m)
    add_ottoman("CornerOttomanR", 0.56, 1.15, m)

    out_path = os.path.join(FURN_DIR, "Booth_Sofa_Corner.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Booth_Sofa_Corner.glb ->", out_path)


def add_brass_coaster(prefix, x, y, z0, m, radius=0.054):
    """Turned brushed-brass drink coaster with raised lip & dark velvet/leather center pad."""
    add_cyl(f"{prefix}_Outer", (x, y, z0 + 0.004), radius, 0.008, m["brass"], verts=20)
    add_cyl(f"{prefix}_Pad", (x, y, z0 + 0.007), radius * 0.82, 0.004, m["leather"], verts=18)


def add_whisky_decanter(prefix, x, y, z0, m, rot_z=0.12):
    """Heavy faceted crystal Hibiki-style whisky decanter filled with glowing amber whisky + brass collar & crystal stopper."""
    add_brass_coaster(f"{prefix}_Coaster", x, y, z0, m, radius=0.068)
    # Heavy faceted square-cut crystal base & body
    add_box(f"{prefix}_Base", (x, y, z0 + 0.022), (0.098, 0.098, 0.028), m["crystal"], rot=(0, 0, rot_z), bevel=0.008)
    add_box(f"{prefix}_Body", (x, y, z0 + 0.098), (0.094, 0.094, 0.132), m["crystal"], rot=(0, 0, rot_z), bevel=0.014)
    # Rich amber whisky fill inside
    add_box(f"{prefix}_AmberFill", (x, y, z0 + 0.080), (0.080, 0.080, 0.096), m["whisky"], rot=(0, 0, rot_z), bevel=0.010)
    # Brass shoulder nameplate + neck collar + faceted crystal stopper
    add_cyl(f"{prefix}_Neck", (x, y, z0 + 0.184), 0.022, 0.044, m["crystal"], verts=14)
    add_cyl(f"{prefix}_BrassCollar", (x, y, z0 + 0.172), 0.026, 0.012, m["brass"], verts=16)
    add_box(f"{prefix}_Stopper", (x, y, z0 + 0.222), (0.036, 0.036, 0.036), m["crystal"], rot=(0.35, 0.35, rot_z), bevel=0.006)


def add_rocks_tumbler(prefix, x, y, z0, m, filled=True, rot_z=0.2):
    """Cut-crystal whisky rocks tumbler on a brushed brass coaster with amber fill & tilted frosted ice cubes."""
    add_brass_coaster(f"{prefix}_Coaster", x, y, z0, m, radius=0.056)
    add_cyl(f"{prefix}_Base", (x, y, z0 + 0.016), 0.039, 0.016, m["crystal"], verts=16)
    add_cyl(f"{prefix}_Glass", (x, y, z0 + 0.056), 0.041, 0.092, m["crystal"], verts=16)
    if filled:
        add_cyl(f"{prefix}_Whisky", (x, y, z0 + 0.046), 0.035, 0.056, m["whisky"], verts=14)
        # Two crisp tilted ice cubes catching the overhead warm light
        add_box(f"{prefix}_IceA", (x - 0.011, y + 0.008, z0 + 0.068), (0.024, 0.024, 0.024), m["ice"], rot=(0.32, 0.24, rot_z), bevel=0.004)
        add_box(f"{prefix}_IceB", (x + 0.012, y - 0.009, z0 + 0.062), (0.022, 0.022, 0.022), m["ice"], rot=(-0.22, 0.38, rot_z + 0.8), bevel=0.004)


def add_champagne_flute(prefix, x, y, z0, m, filled=True):
    """Tall unmistakable champagne flute on a brushed brass coaster with sparkling pale-gold champagne."""
    add_brass_coaster(f"{prefix}_Coaster", x, y, z0, m, radius=0.044)
    add_cyl(f"{prefix}_Foot", (x, y, z0 + 0.012), 0.030, 0.008, m["crystal"], verts=16)
    add_cyl(f"{prefix}_Stem", (x, y, z0 + 0.068), 0.006, 0.108, m["crystal"], verts=12)
    add_cyl(f"{prefix}_Bowl", (x, y, z0 + 0.172), 0.026, 0.118, m["crystal"], verts=18)
    if filled:
        add_cyl(f"{prefix}_Champagne", (x, y, z0 + 0.164), 0.021, 0.088, m["champagne_gold"], verts=16)


def add_folded_leather_menu(prefix, x, y, z0, m, rot_z=0.18, standing=True):
    """Burgundy leather Cabaret Club drink menu — either standing A-frame tent or angled folded folio with brass crest & corners."""
    if standing:
        # Standing tented A-frame leather menu
        add_box(f"{prefix}_PanelA", (x - 0.024, y, z0 + 0.095), (0.012, 0.17, 0.19), m["leather"], rot=(0, 0.16, rot_z), bevel=0.003)
        add_box(f"{prefix}_PanelB", (x + 0.024, y, z0 + 0.095), (0.012, 0.17, 0.19), m["leather"], rot=(0, -0.16, rot_z), bevel=0.003)
        add_box(f"{prefix}_BrassSpine", (x, y, z0 + 0.188), (0.018, 0.174, 0.014), m["brass"], rot=(0, 0, rot_z), bevel=0.003)
        add_box(f"{prefix}_BrassCrest", (x + 0.034, y, z0 + 0.105), (0.008, 0.068, 0.068), m["brass"], rot=(0, -0.16, rot_z), bevel=0.002)
        add_box(f"{prefix}_Pages", (x, y, z0 + 0.086), (0.026, 0.155, 0.165), m["linen"], rot=(0, 0, rot_z), bevel=0.002)
    else:
        # Folded leather folio resting flat on the marble table with cream inner pages & brass corner protectors
        add_box(f"{prefix}_BottomCover", (x, y, z0 + 0.007), (0.16, 0.22, 0.010), m["leather"], rot=(0, 0, rot_z), bevel=0.003)
        add_box(f"{prefix}_Pages", (x, y, z0 + 0.014), (0.148, 0.208, 0.008), m["linen"], rot=(0, 0, rot_z), bevel=0.002)
        add_box(f"{prefix}_TopCover", (x, y, z0 + 0.021), (0.16, 0.22, 0.009), m["leather"], rot=(0, -0.04, rot_z), bevel=0.003)
        add_box(f"{prefix}_BrassCrest", (x, y, z0 + 0.027), (0.056, 0.056, 0.004), m["brass"], rot=(0, -0.04, rot_z + math.pi * 0.25), bevel=0.001)
        add_box(f"{prefix}_BrassSpine", (x - math.cos(rot_z) * 0.076, y - math.sin(rot_z) * 0.076, z0 + 0.015), (0.014, 0.222, 0.022), m["brass"], rot=(0, 0, rot_z), bevel=0.002)


def add_crystal_ashtray(prefix, x, y, z0, m, rot_z=0.14, with_cig=True):
    """Heavy cut-crystal square ashtray with recessed dark well, brushed brass rim & rested cigarette."""
    add_box(f"{prefix}_Body", (x, y, z0 + 0.018), (0.125, 0.125, 0.034), m["crystal"], rot=(0, 0, rot_z), bevel=0.007)
    add_box(f"{prefix}_Well", (x, y, z0 + 0.030), (0.082, 0.082, 0.012), m["shadow_reveal"], rot=(0, 0, rot_z), bevel=0.002)
    add_box(f"{prefix}_BrassRim", (x, y, z0 + 0.036), (0.128, 0.128, 0.006), m["brass"], rot=(0, 0, rot_z), bevel=0.002)
    if with_cig:
        add_cyl(f"{prefix}_CigPaper", (x + 0.015, y + 0.006, z0 + 0.042), 0.005, 0.062, m["linen"], rot=(0, math.pi * 0.5, rot_z + 0.42), verts=10)
        add_cyl(f"{prefix}_CigFilter", (x + 0.042, y + 0.020, z0 + 0.042), 0.0052, 0.024, m["cig_filter"], rot=(0, math.pi * 0.5, rot_z + 0.42), verts=10)


def add_metallic_lighter(prefix, x, y, z0, m, rot_z=0.38, gold=False):
    """Zippo/Dupont-style flip-top metallic lighter with beveled cap & hinge seam."""
    lmat = m["brass"] if gold else m["silver"]
    trim = m["silver"] if gold else m["brass"]
    add_box(f"{prefix}_Body", (x, y, z0 + 0.010), (0.042, 0.060, 0.018), lmat, rot=(0, 0, rot_z), bevel=0.004)
    add_box(f"{prefix}_Seam", (x, y, z0 + 0.011), (0.044, 0.006, 0.019), trim, rot=(0, 0, rot_z), bevel=0.001)


def add_snack_plate(prefix, x, y, z0, m, variant="chocs"):
    """Porcelain bar-snack plate with brushed-brass rim & high-contrast luxury club bar snacks."""
    radius = 0.095 if variant == "vip" else 0.084
    add_cyl(f"{prefix}_Dish", (x, y, z0 + 0.012), radius, 0.020, m["porcelain"], verts=22)
    add_cyl(f"{prefix}_BrassRim", (x, y, z0 + 0.022), radius + 0.003, 0.005, m["brass"], verts=22)
    if variant == "chocs":
        for i, (ox, oy) in enumerate([(-0.028, 0.018), (0.026, 0.020), (0.0, -0.026), (-0.022, -0.016), (0.024, -0.012)]):
            smat = m["snack_choc"] if (i % 2 == 0) else m["snack_cheese"]
            add_box(f"{prefix}_Bite_{i}", (x + ox, y + oy, z0 + 0.029), (0.024, 0.022, 0.016), smat, rot=(0, 0, i * 0.6), bevel=0.004)
    elif variant == "fruit":
        for i, (ox, oy) in enumerate([(-0.026, 0.018), (0.028, 0.014), (0.002, -0.024), (-0.024, -0.018)]):
            smat = m["lemon"] if (i % 2 == 0) else m["snack_cheese"]
            add_sphere(f"{prefix}_Fruit_{i}", (x + ox, y + oy, z0 + 0.030), 0.018, smat, segs=10, rings=8)
        add_box(f"{prefix}_ChocCenter", (x, y + 0.004, z0 + 0.030), (0.028, 0.022, 0.016), m["snack_choc"], rot=(0, 0, 0.4), bevel=0.004)
    else:
        # VIP assortment platter: truffles, cheese cubes, citrus garnish
        for i, (ox, oy) in enumerate([(-0.036, 0.022), (0.034, 0.024), (-0.032, -0.024), (0.032, -0.022), (0.0, 0.034), (0.0, -0.030), (0.0, 0.0)]):
            smat = m["snack_choc"] if (i % 3 == 0) else (m["snack_cheese"] if (i % 3 == 1) else m["lemon"])
            add_box(f"{prefix}_VIPBite_{i}", (x + ox, y + oy, z0 + 0.030), (0.024, 0.024, 0.017), smat, rot=(0, 0, i * 0.55), bevel=0.005)


def add_folded_linen_napkin(prefix, x, y, z0, m, rot_z=0.22, with_ring=False):
    """Crisp double-folded white linen napkin with optional brushed-brass napkin ring."""
    add_box(f"{prefix}_Bottom", (x, y, z0 + 0.005), (0.145, 0.145, 0.007), m["linen"], rot=(0, 0, rot_z), bevel=0.002)
    add_box(f"{prefix}_TopFold", (x + 0.004, y + 0.004, z0 + 0.010), (0.128, 0.128, 0.006), m["linen"], rot=(0, 0, rot_z + 0.06), bevel=0.002)
    if with_ring:
        add_cyl(f"{prefix}_Ring", (x, y, z0 + 0.017), 0.018, 0.036, m["brass"], rot=(0, math.pi * 0.5, rot_z), verts=14)


def build_cabaret_booth_table_variant(filename, variant="center"):
    """Dense, lived-in Classic Cabaret Club tabletop: amber whisky decanter, crystal rocks tumblers with ice, tall champagne flutes, brass coasters under every glass, folded leather menu, crystal ashtray, metallic lighter, snack plate & folded linen napkins — distinct asymmetric layout per variant!"""
    clear_scene()
    m = get_common_mats()

    add_contact_shadow("TableShadow", 0, 0.22, 0.56, 0.56, m["contact_shadow"])
    add_cyl("TableFoot", (0, 0.22, 0.025), 0.44, 0.05, m["mahogany"], verts=28)
    add_cyl("TableFootBell", (0, 0.22, 0.075), 0.34, 0.06, m["brass"], verts=28)
    add_cyl("TableColumn", (0, 0.22, 0.36), 0.10, 0.54, m["mahogany"], verts=20)
    add_cyl("TableMidRing", (0, 0.22, 0.34), 0.135, 0.04, m["brass"], verts=20)
    add_cyl("TableCollar", (0, 0.22, 0.60), 0.17, 0.05, m["brass"], verts=20)

    add_box("TableUnderApron", (0, 0.22, 0.635), (1.58, 0.90, 0.045), m["mahogany"], bevel=0.015)
    add_box("TableBrassEdge", (0, 0.22, 0.662), (1.64, 0.96, 0.018), m["brass"], bevel=0.005)
    add_box("TableTopStone", (0, 0.22, 0.684), (1.56, 0.88, 0.028), m["nero"], bevel=0.008, world_uv_tile=1.4)

    z0 = 0.698  # Top surface of Nero Marquina marble slab

    # DISTINCT ASYMMETRIC Classic Cabaret LAYOUTS PER TABLE VARIANT
    if variant == "vip":
        # High-Roller VIP Booth: Whisky decanter + 3 rocks tumblers with ice + 3 tall champagne flutes + VIP snack platter + crimson rose + gold lighter + bill tray
        add_whisky_decanter("VIPDecanter", -0.22, 0.34, z0, m, rot_z=0.18)
        add_rocks_tumbler("VIPTumblerL", -0.42, 0.04, z0, m, filled=True, rot_z=0.25)
        add_rocks_tumbler("VIPTumblerC", -0.04, 0.02, z0, m, filled=True, rot_z=-0.35)
        add_rocks_tumbler("VIPTumblerR", 0.26, 0.06, z0, m, filled=True, rot_z=0.55)
        add_champagne_flute("VIPFluteA", 0.06, 0.38, z0, m, filled=True)
        add_champagne_flute("VIPFluteB", 0.19, 0.46, z0, m, filled=True)
        add_champagne_flute("VIPFluteC", 0.27, 0.30, z0, m, filled=True)

        add_folded_leather_menu("VIPMenu", -0.58, 0.36, z0, m, rot_z=-0.20, standing=True)
        add_crystal_ashtray("VIPAshtray", -0.34, 0.50, z0, m, rot_z=0.12, with_cig=True)
        add_metallic_lighter("VIPLighter", -0.19, 0.52, z0, m, rot_z=0.42, gold=True)
        add_snack_plate("VIPSnacks", -0.07, 0.20, z0, m, variant="vip")
        add_folded_linen_napkin("VIPNapkinL", -0.23, 0.02, z0, m, rot_z=0.15, with_ring=True)
        add_folded_linen_napkin("VIPNapkinR", 0.42, 0.06, z0, m, rot_z=-0.22, with_ring=True)

        # VIP Signature storytelling props: crimson rose bud vase, cigarette pack, brass bill tray
        add_cyl("BudVase", (0.41, 0.42, z0 + 0.072), 0.028, 0.14, m["crystal"], verts=16)
        add_cyl("RoseStem", (0.41, 0.42, z0 + 0.142), 0.005, 0.18, m["palm_leaf"], rot=(0.08, 0.05, 0), verts=8)
        add_sphere("RoseBloom", (0.42, 0.42, z0 + 0.232), 0.032, m["rose_petal"], segs=12, rings=8)
        add_box("CigPack", (-0.45, 0.44, z0 + 0.012), (0.056, 0.088, 0.022), m["linen"], rot=(0, 0, -0.28), bevel=0.003)
        add_box("BillTray", (-0.52, 0.17, z0 + 0.007), (0.16, 0.09, 0.012), m["brass"], rot=(0, 0, -0.14), bevel=0.003)

    elif variant == "mid":
        # Lively Mid-Row Hostess Conversation Table: Right-offset decanter, 2 rocks tumblers with ice, 2 flutes, flat-folded leather menu folio, fruit & cheese plate, white rose
        add_whisky_decanter("MidDecanter", 0.16, 0.36, z0, m, rot_z=-0.22)
        add_rocks_tumbler("MidTumblerL", -0.26, 0.06, z0, m, filled=True, rot_z=0.40)
        add_rocks_tumbler("MidTumblerR", 0.30, 0.08, z0, m, filled=True, rot_z=-0.18)
        add_champagne_flute("MidFluteA", -0.08, 0.34, z0, m, filled=True)
        add_champagne_flute("MidFluteB", 0.04, 0.46, z0, m, filled=True)

        add_folded_leather_menu("MidMenu", -0.52, 0.28, z0, m, rot_z=0.14, standing=False)
        add_crystal_ashtray("MidAshtray", 0.29, 0.49, z0, m, rot_z=-0.18, with_cig=True)
        add_metallic_lighter("MidLighter", 0.41, 0.44, z0, m, rot_z=-0.52, gold=True)
        add_snack_plate("MidSnacks", -0.13, 0.18, z0, m, variant="fruit")
        add_folded_linen_napkin("MidNapkinL", -0.44, 0.03, z0, m, rot_z=0.28, with_ring=False)
        add_folded_linen_napkin("MidNapkinR", 0.13, 0.04, z0, m, rot_z=-0.16, with_ring=False)

        # Mid-Row storytelling props: white-rose crystal bud vase + sleek car key fob
        add_cyl("BudVaseW", (-0.34, 0.44, z0 + 0.072), 0.028, 0.14, m["crystal"], verts=16)
        add_cyl("RoseStemW", (-0.34, 0.44, z0 + 0.142), 0.005, 0.18, m["palm_leaf"], rot=(-0.06, 0.05, 0), verts=8)
        add_sphere("WhiteRoseBloom", (-0.35, 0.44, z0 + 0.232), 0.032, m["white_rose"], segs=12, rings=8)
        add_box("KeyFob", (-0.58, 0.06, z0 + 0.008), (0.036, 0.064, 0.014), m["shadow_reveal"], rot=(0, 0, 0.65), bevel=0.004)

    else:
        # Center Club Table: Left-offset decanter, 2 rocks tumblers with ice, 2 tall champagne flutes, standing leather menu, silver Zippo lighter, chocolate & cheese snack plate, RESERVED tent, phone & wallet
        add_whisky_decanter("CenterDecanter", -0.14, 0.34, z0, m, rot_z=0.10)
        add_rocks_tumbler("CenterTumblerL", -0.35, 0.04, z0, m, filled=True, rot_z=0.15)
        add_rocks_tumbler("CenterTumblerR", 0.15, 0.03, z0, m, filled=True, rot_z=-0.45)
        add_champagne_flute("CenterFluteA", -0.01, 0.45, z0, m, filled=True)
        add_champagne_flute("CenterFluteB", 0.27, 0.38, z0, m, filled=True)

        add_folded_leather_menu("CenterMenu", -0.56, 0.34, z0, m, rot_z=0.22, standing=True)
        add_crystal_ashtray("CenterAshtray", -0.28, 0.49, z0, m, rot_z=0.16, with_cig=True)
        add_metallic_lighter("CenterLighter", -0.14, 0.50, z0, m, rot_z=0.35, gold=False)
        add_snack_plate("CenterSnacks", 0.05, 0.20, z0, m, variant="chocs")
        add_folded_linen_napkin("CenterNapkinL", -0.53, 0.04, z0, m, rot_z=0.18, with_ring=False)
        add_folded_linen_napkin("CenterNapkinR", 0.34, 0.06, z0, m, rot_z=-0.24, with_ring=True)

        # Center Booth storytelling props: Brass RESERVED tent + guest smartphone + leather wallet
        add_box("ReservedTentA", (0.42, 0.47, z0 + 0.030), (0.11, 0.012, 0.06), m["brass"], rot=(0.35, 0, -0.15), bevel=0.002)
        add_box("ReservedTentB", (0.42, 0.50, z0 + 0.030), (0.11, 0.012, 0.06), m["brass"], rot=(-0.35, 0, -0.15), bevel=0.002)
        add_box("GuestPhone", (0.44, 0.24, z0 + 0.006), (0.072, 0.142, 0.010), m["shadow_reveal"], rot=(0, 0, -0.22), bevel=0.002)
        add_box("LeatherWallet", (-0.46, 0.18, z0 + 0.010), (0.11, 0.088, 0.018), m["leather"], rot=(0, 0, 0.18), bevel=0.004)

    # Layered Brass Table Lamp with top brass finial cap
    add_cyl("LampBase", (0.61, 0.22, z0 + 0.014), 0.078, 0.024, m["brass"], verts=18)
    add_cyl("LampStem", (0.61, 0.22, z0 + 0.092), 0.024, 0.15, m["brass"], verts=16)
    add_cyl("LampShade", (0.61, 0.22, z0 + 0.202), 0.105, 0.11, m["warm_led"], verts=20)
    add_cyl("LampTopRim", (0.61, 0.22, z0 + 0.258), 0.108, 0.012, m["brass"], verts=20)
    add_sphere("LampFinial", (0.61, 0.22, z0 + 0.274), 0.016, m["brass"], segs=12, rings=8)

    out_path = os.path.join(FURN_DIR, filename)
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print(f"Exported {filename} ->", out_path)


def build_champagne_service_set_glb():
    clear_scene()
    m = get_common_mats()

    add_box("ServiceNapkin", (-0.22, 0.0, 0.008), (0.34, 0.34, 0.012), m["linen"], rot=(0, 0, 0.18), bevel=0.004)
    add_cyl("IceBucket", (-0.22, 0.0, 0.13), 0.13, 0.24, m["silver"], verts=24)
    add_cyl("IceBucketRim", (-0.22, 0.0, 0.25), 0.138, 0.018, m["brass"], verts=24)
    add_cyl("ChampagneBody", (-0.20, 0.02, 0.26), 0.048, 0.24, m["emerald"], rot=(0.24, 0.15, 0), verts=20)
    add_cyl("ChampagneNeck", (-0.17, 0.06, 0.40), 0.020, 0.13, m["brass"], rot=(0.24, 0.15, 0), verts=16)

    for fx, fy in [(0.14, -0.14), (0.30, 0.16)]:
        add_cyl(f"FluteBase_{fx}", (fx, fy, 0.008), 0.032, 0.012, m["crystal"], verts=16)
        add_cyl(f"FluteStem_{fx}", (fx, fy, 0.065), 0.008, 0.105, m["crystal"], verts=12)
        add_cyl(f"FluteBowl_{fx}", (fx, fy, 0.155), 0.028, 0.10, m["crystal"], verts=18)

    add_box("OshiboriTray", (-0.02, 0.22, 0.012), (0.20, 0.10, 0.018), m["mahogany"], bevel=0.004)
    add_cyl("OshiboriTowel", (-0.02, 0.22, 0.036), 0.024, 0.15, m["linen"], rot=(0, math.pi * 0.5, 0), verts=16)

    out_path = os.path.join(FURN_DIR, "Champagne_Set.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Champagne_Set.glb ->", out_path)


def build_hero_bar_and_backbar_glb():
    clear_scene()
    m = get_common_mats()

    add_box("BarCarcass", (0, 0.0, 0.52), (7.50, 0.72, 1.04), m["mahogany"], bevel=0.015)
    add_box("BarReturnW", (-3.55, -0.58, 0.52), (0.44, 0.92, 1.04), m["mahogany"], bevel=0.015)
    add_box("BarReturnE", (3.55, -0.58, 0.52), (0.44, 0.92, 1.04), m["mahogany"], bevel=0.015)

    add_box("BarMarbleTop", (0, 0.04, 1.06), (7.68, 0.90, 0.05), m["nero"], bevel=0.015, world_uv_tile=1.4)
    add_box("BarMarbleReturnW", (-3.55, -0.58, 1.06), (0.60, 0.96, 0.05), m["nero"], bevel=0.015, world_uv_tile=1.4)
    add_box("BarMarbleReturnE", (3.55, -0.58, 1.06), (0.60, 0.96, 0.05), m["nero"], bevel=0.015, world_uv_tile=1.4)
    add_box("BarLeatherBolster", (0, 0.47, 1.065), (7.72, 0.12, 0.065), m["leather"], bevel=0.025)
    add_box("BarBrassInlay", (0, 0.36, 1.088), (7.54, 0.014, 0.006), m["brass"], bevel=0.002)

    # Crisp beveled mahogany front coffer panels with gleaming brass bead inlay across all 5 bays
    for ci in range(5):
        cx = -2.84 + ci * 1.42
        # Outer beveled mahogany coffer surround
        add_box(f"BarCofferOuter_{ci}", (cx, 0.365, 0.56), (1.24, 0.055, 0.76), m["mahogany"], bevel=0.020)
        # Outer brass bead inlay framing the coffer
        add_box(f"BarCofferBrassOuter_{ci}", (cx, 0.392, 0.56), (1.16, 0.020, 0.68), m["brass"], bevel=0.006)
        # Recessed dark reveal inside the outer brass bead
        add_box(f"BarCofferReveal_{ci}", (cx, 0.396, 0.56), (1.10, 0.018, 0.62), m["shadow_reveal"], bevel=0.004)
        # Raised inner beveled mahogany coffer panel
        add_box(f"BarCofferInner_{ci}", (cx, 0.402, 0.56), (1.00, 0.036, 0.52), m["mahogany"], bevel=0.018)
        # Inner hairline brass bead inlay + 4 brass corner rosette studs
        add_box(f"BarCofferBrassInner_{ci}", (cx, 0.418, 0.56), (0.86, 0.010, 0.38), m["brass"], bevel=0.003)
        add_box(f"BarCofferCenterField_{ci}", (cx, 0.420, 0.56), (0.82, 0.012, 0.34), m["mahogany"], bevel=0.008)
        for rx_off in [-0.46, 0.46]:
            for rz_off in [-0.23, 0.23]:
                add_sphere(f"BarCofferRosette_{ci}_{rx_off}_{rz_off}", (cx + rx_off, 0.416, 0.56 + rz_off), 0.015, m["brass"], segs=10, rings=6)
        # Under-bar brass purse hooks
        add_cyl(f"PurseHook_{ci}", (cx, 0.45, 0.94), 0.012, 0.06, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=10)
    # Matching beveled mahogany coffer panels + brass bead inlay on West & East bar return sides
    for side_tag, sx, nx in [("W", -3.77, -1.0), ("E", 3.77, 1.0)]:
        add_box(f"BarReturnCoffer_{side_tag}", (sx, -0.56, 0.56), (0.045, 0.72, 0.72), m["mahogany"], bevel=0.016)
        add_box(f"BarReturnBrass_{side_tag}", (sx + nx * 0.022, -0.56, 0.56), (0.018, 0.62, 0.62), m["brass"], bevel=0.005)
        add_box(f"BarReturnInner_{side_tag}", (sx + nx * 0.028, -0.56, 0.56), (0.022, 0.54, 0.54), m["mahogany"], bevel=0.014)
    for pi in range(6):
        px = -3.55 + pi * 1.42
        add_box(f"BarPilaster_{pi}", (px, 0.38, 0.54), (0.16, 0.10, 0.96), m["mahogany"], bevel=0.015)
        add_box(f"BarPilasterFlute_{pi}", (px, 0.432, 0.54), (0.04, 0.016, 0.72), m["brass"], bevel=0.004)
        add_box(f"BarPilasterCap_{pi}", (px, 0.40, 0.96), (0.20, 0.12, 0.06), m["brass"], bevel=0.008)
        add_box(f"BarPilasterBase_{pi}", (px, 0.40, 0.11), (0.19, 0.12, 0.06), m["brass"], bevel=0.006)

    add_box("BarUnderLED", (0, 0.41, 1.01), (7.44, 0.04, 0.025), m["warm_led"], bevel=0.004)
    add_box("BarBrassKick", (0, 0.37, 0.07), (7.56, 0.04, 0.12), m["brass"], bevel=0.005)
    # Gleaming brushed-brass footrail running the full length of the bar base with ball finials, collars & floor flanges
    add_cyl("BarFootRail", (0, 0.58, 0.19), 0.028, 7.72, m["brass"], rot=(0, math.pi * 0.5, 0), verts=20)
    for end_x in [-3.86, 3.86]:
        add_cyl(f"FootRailCollar_{end_x}", (end_x, 0.58, 0.19), 0.036, 0.03, m["brass"], rot=(0, math.pi * 0.5, 0), verts=16)
        add_sphere(f"FootRailFinial_{end_x}", (end_x + (-0.032 if end_x < 0 else 0.032), 0.58, 0.19), 0.038, m["brass"], segs=14, rings=10)
    for bi in range(7):
        bx = -3.30 + bi * 1.10
        add_cyl(f"FootBracketH_{bi}", (bx, 0.48, 0.19), 0.018, 0.22, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=14)
        add_cyl(f"FootBracketWallPlate_{bi}", (bx, 0.39, 0.19), 0.042, 0.016, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=16)
        add_cyl(f"FootBracketV_{bi}", (bx, 0.58, 0.095), 0.020, 0.19, m["brass"], verts=14)
        add_cyl(f"FootBracketFloorFlange_{bi}", (bx, 0.58, 0.012), 0.052, 0.022, m["brass"], verts=18)
        add_sphere(f"FootBracketJoint_{bi}", (bx, 0.58, 0.19), 0.034, m["brass"], segs=12, rings=8)

    # Bar Top Hero Props: Draft-beer tap tower, cocktail shaker & jigger station, ice well, lemon dish, spare glasses, vintage brass register
    bar_z0 = 1.085
    add_cyl("DraftTapPost", (-1.15, -0.05, 1.24), 0.042, 0.30, m["brass"], verts=16)
    add_cyl("DraftTapHead", (-1.15, 0.02, 1.36), 0.022, 0.14, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=12)
    add_cyl("DraftTapHandle", (-1.15, 0.06, 1.44), 0.014, 0.12, m["mahogany"], rot=(-0.25, 0, 0), verts=10)
    add_cyl("LemonDish", (-0.65, 0.02, 1.11), 0.085, 0.03, m["porcelain"], verts=18)
    for li in range(3):
        add_sphere(f"Lemon_{li}", (-0.68 + li * 0.03, 0.02, 1.135), 0.022, m["lemon"], segs=8, rings=6)

    # Hero Cocktail Shaker & Jigger Station centered on the main bar counter
    add_box("CocktailMat", (0.18, 0.04, bar_z0 + 0.005), (0.64, 0.30, 0.010), m["shadow_reveal"], bevel=0.003)
    # Multi-piece brushed silver cobbler cocktail shaker
    add_cyl("HeroShakerBase", (-0.02, 0.02, bar_z0 + 0.095), 0.044, 0.17, m["silver"], verts=20)
    add_cyl("HeroShakerShoulder", (-0.02, 0.02, bar_z0 + 0.192), 0.036, 0.032, m["silver"], verts=20)
    add_cyl("HeroShakerBrassBand", (-0.02, 0.02, bar_z0 + 0.178), 0.046, 0.010, m["brass"], verts=20)
    add_cyl("HeroShakerCap", (-0.02, 0.02, bar_z0 + 0.222), 0.022, 0.032, m["silver"], verts=16)
    # Hourglass double-sided Japanese cocktail jigger (silver cups + brass waist band)
    add_cyl("HeroJiggerBottom", (0.12, 0.08, bar_z0 + 0.026), 0.022, 0.044, m["silver"], verts=16)
    add_cyl("HeroJiggerWaist", (0.12, 0.08, bar_z0 + 0.052), 0.012, 0.014, m["brass"], verts=16)
    add_cyl("HeroJiggerTop", (0.12, 0.08, bar_z0 + 0.084), 0.026, 0.054, m["silver"], verts=16)
    # Crystal mixing glass with ice cubes & brass bar spoon + poured whisky rocks glass
    add_cyl("MixGlass", (0.26, -0.01, bar_z0 + 0.072), 0.046, 0.135, m["crystal"], verts=18)
    add_box("MixIceA", (0.25, 0.0, bar_z0 + 0.092), (0.026, 0.026, 0.026), m["ice"], rot=(0.3, 0.4, 0.2), bevel=0.004)
    add_box("MixIceB", (0.27, -0.02, bar_z0 + 0.112), (0.024, 0.024, 0.024), m["ice"], rot=(-0.2, 0.3, 0.7), bevel=0.004)
    add_cyl("BarSpoon", (0.28, -0.02, bar_z0 + 0.145), 0.004, 0.24, m["brass"], rot=(0.18, -0.14, 0), verts=10)
    add_rocks_tumbler("BarServedDrink", 0.41, 0.08, bar_z0, m, filled=True, rot_z=0.3)

    add_cyl("PassIceBucket", (-3.52, -0.35, 1.20), 0.12, 0.22, m["silver"], verts=20)
    add_cyl("PassShaker", (-3.25, -0.10, 1.19), 0.045, 0.20, m["silver"], verts=18)
    add_cyl("PassShakerCap", (-3.25, -0.10, 1.305), 0.022, 0.032, m["brass"], verts=16)
    add_box("BarSpillMat", (1.65, 0.05, 1.092), (0.58, 0.28, 0.01), m["shadow_reveal"], bevel=0.003)
    for gi in range(4):
        add_cyl(f"BarGlass_{gi}", (1.46 + gi * 0.12, 0.05, 1.145), 0.038, 0.095, m["crystal"], verts=14)
    add_box("VintageRegisterBase", (3.35, -0.15, 1.16), (0.38, 0.34, 0.14), m["brass"], bevel=0.01)
    add_box("VintageRegisterTop", (3.35, -0.22, 1.28), (0.32, 0.20, 0.16), m["brass"], bevel=0.01)

    # BACK BAR
    by = -1.55
    add_box("BackBarCredenza", (0, by, 0.48), (7.80, 0.58, 0.96), m["mahogany"], bevel=0.018)
    add_box("BackBarCounterSlab", (0, by + 0.02, 0.98), (7.88, 0.64, 0.045), m["nero"], bevel=0.012, world_uv_tile=1.4)
    for chill_x in [-2.45, 2.45]:
        add_box(f"ChillerDoor_{chill_x}", (chill_x, by + 0.29, 0.48), (1.35, 0.04, 0.68), m["cool_chill"], bevel=0.008)
        add_box(f"ChillerFrame_{chill_x}", (chill_x, by + 0.30, 0.48), (1.42, 0.03, 0.74), m["brass"], bevel=0.006)

    add_box("BackBarWallBacking", (0, by - 0.22, 2.55), (7.85, 0.16, 3.25), m["mahogany"], bevel=0.02)
    add_box("BackBarTopCornice", (0, by - 0.06, 4.18), (8.05, 0.52, 0.28), m["mahogany"], bevel=0.025)
    add_box("BackBarCorniceBrass", (0, by + 0.20, 4.06), (8.08, 0.06, 0.08), m["brass"], bevel=0.01)

    for mi, mx in enumerate([-2.45, 0.0, 2.45]):
        add_box(f"SmokedMirror_{mi}", (mx, by - 0.10, 2.42), (2.05, 0.05, 2.68), m["mirror"], bevel=0.012)
        add_box(f"MirrorBrassFrame_{mi}", (mx, by - 0.12, 2.42), (2.16, 0.04, 2.78), m["brass"], bevel=0.01)
    for cx in [-3.68, -1.22, 1.22, 3.68]:
        add_box(f"BackColumn_{cx}", (cx, by + 0.02, 2.52), (0.28, 0.36, 3.12), m["mahogany"], bevel=0.02)
        add_box(f"BackColumnCap_{cx}", (cx, by + 0.04, 3.98), (0.36, 0.42, 0.14), m["brass"], bevel=0.015)

    bottle_mats = [m["whisky"], m["emerald"], m["ruby"], m["whisky"], m["brass"]]
    for tier_idx, tz in enumerate([1.14, 1.62, 2.10, 2.58]):
        add_box(f"BottleShelfWood_{tier_idx}", (0, by + 0.06, tz - 0.025), (7.20, 0.28, 0.036), m["mahogany"], bevel=0.005)
        add_box(f"BottleShelfBrassLip_{tier_idx}", (0, by + 0.20, tz - 0.025), (7.22, 0.014, 0.032), m["brass"], bevel=0.003)
        add_box(f"BottleShelfLED_{tier_idx}", (0, by + 0.06, tz - 0.004), (7.10, 0.20, 0.012), m["warm_led"], bevel=0.002)
        for bi in range(-11, 12):
            bx = bi * 0.29
            if abs(abs(bx) - 1.22) < 0.20:
                continue
            bmat = m["brass"] if (abs(bx) < 0.65 and tier_idx >= 2) else bottle_mats[(bi + tier_idx) % len(bottle_mats)]
            bh = 0.26 if (abs(bx) < 0.65) else 0.22
            br = 0.042 if (abs(bx) < 0.65) else 0.036
            add_cyl(f"Bottle_{tier_idx}_{bi}", (bx, by + 0.08, tz + bh * 0.5), br, bh, bmat, verts=12)
            add_cyl(f"BottleNeck_{tier_idx}_{bi}", (bx, by + 0.08, tz + bh + 0.045), 0.014, 0.09, m["brass"] if (bi % 2 == 0) else bmat, verts=10)
            # Engraved bottle-keep brass nameplates mounted along the backlit shelf fascia + VIP bottle neck plaques
            if (bi + tier_idx) % 2 == 0:
                add_box(f"ShelfNameplate_{tier_idx}_{bi}", (bx, by + 0.212, tz - 0.024), (0.14, 0.010, 0.030), m["brass"], bevel=0.002)
                add_box(f"ShelfNameplateInset_{tier_idx}_{bi}", (bx, by + 0.216, tz - 0.024), (0.11, 0.006, 0.016), m["shadow_reveal"], bevel=0.001)
            if abs(bx) > 1.45 and (bi + tier_idx) % 2 == 0:
                add_box(f"KeepTagBrass_{tier_idx}_{bi}", (bx, by + 0.125, tz + bh - 0.015), (0.048, 0.010, 0.062), m["brass"], bevel=0.002)
                add_box(f"KeepTagLabel_{tier_idx}_{bi}", (bx, by + 0.130, tz + bh - 0.015), (0.036, 0.006, 0.046), m["linen"], bevel=0.001)

    add_box("GlassCanopySoffit", (0, -0.05, 3.18), (7.60, 0.96, 0.18), m["mahogany"], bevel=0.02)
    add_box("GlassCanopyBrassRim", (0, -0.05, 3.08), (7.66, 1.00, 0.05), m["brass"], bevel=0.01)
    for rx in [-3.2, -1.0, 1.0, 3.2]:
        add_cyl(f"CanopyHanger_{rx}", (rx, -0.05, 3.85), 0.03, 1.20, m["brass"], verts=14)
    for gx in [-2.6, -1.4, -0.2, 1.0, 2.2]:
        add_box(f"StemRack_{gx}", (gx, 0.05, 2.96), (0.95, 0.42, 0.022), m["brass"], bevel=0.004)
        add_cyl(f"CanopyPinSpot_{gx}", (gx, 0.25, 3.05), 0.045, 0.02, m["warm_led"], verts=14)
        for fi in range(-2, 3):
            add_cyl(f"HangFlute_{gx}_{fi}", (gx + fi * 0.17, 0.05, 2.84), 0.026, 0.16, m["crystal"], verts=12)

    out_path = os.path.join(FURN_DIR, "Bar_Counter.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Hero Bar_Counter.glb ->", out_path)


def build_hero_bar_stool_glb():
    clear_scene()
    m = get_common_mats()

    add_contact_shadow("StoolShadow", 0, 0, 0.28, 0.28, m["contact_shadow"])
    add_cyl("StoolBase", (0, 0, 0.02), 0.21, 0.04, m["brass"], verts=24)
    add_cyl("StoolColumn", (0, 0, 0.39), 0.036, 0.72, m["brass"], verts=18)
    for si in range(12):
        ang = (si / 12.0) * math.pi * 2.0
        add_box(f"FootRing_{si}", (math.cos(ang) * 0.19, math.sin(ang) * 0.19, 0.30), (0.024, 0.11, 0.024), m["brass"], rot=(0, 0, ang), bevel=0.005)
    for sp in [0.0, math.pi * 0.5, math.pi, math.pi * 1.5]:
        add_box(f"FootSpoke_{sp}", (math.cos(sp) * 0.095, math.sin(sp) * 0.095, 0.30), (0.19, 0.02, 0.02), m["brass"], rot=(0, 0, sp), bevel=0.004)

    add_cyl("StoolSeatTrim", (0, 0, 0.74), 0.22, 0.03, m["brass"], verts=24)
    add_cyl("StoolSeatCushion", (0, 0, 0.79), 0.215, 0.09, m["cushion"], verts=24)
    add_box("StoolBackWood", (0, 0.19, 0.96), (0.36, 0.05, 0.26), m["mahogany"], rot=(-0.12, 0, 0), bevel=0.015)
    add_box("StoolBackVelvet", (0, 0.16, 0.96), (0.32, 0.04, 0.22), m["velvet"], rot=(-0.12, 0, 0), bevel=0.012)
    add_box("StoolBackBrass", (0, 0.19, 1.09), (0.37, 0.06, 0.025), m["brass"], rot=(-0.12, 0, 0), bevel=0.006)

    out_path = os.path.join(FURN_DIR, "Bar_Stool.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported Hero Bar_Stool.glb ->", out_path)


def add_velvet_stanchion_pair(prefix, x1, y1, x2, y2, m, velvet_rope_mat):
    """Two heavy brushed-brass stanchions connected by a sculpted draped crimson velvet rope."""
    for idx, (sx, sy) in enumerate([(x1, y1), (x2, y2)]):
        add_contact_shadow(f"{prefix}_Sh_{idx}", sx, sy, 0.22, 0.22, m["contact_shadow"])
        add_cyl(f"{prefix}_Base_{idx}", (sx, sy, 0.025), 0.155, 0.045, m["brass"], verts=20)
        add_cyl(f"{prefix}_Bell_{idx}", (sx, sy, 0.068), 0.115, 0.045, m["brass"], verts=20)
        add_cyl(f"{prefix}_Post_{idx}", (sx, sy, 0.49), 0.028, 0.86, m["brass"], verts=16)
        add_cyl(f"{prefix}_Collar_{idx}", (sx, sy, 0.90), 0.046, 0.045, m["brass"], verts=16)
        add_sphere(f"{prefix}_Ball_{idx}", (sx, sy, 0.965), 0.058, m["brass"], segs=16, rings=10)
    # 5-segment draped catenary velvet rope
    segs = 5
    dx, dy = x2 - x1, y2 - y1
    seg_len = math.hypot(dx, dy) / segs
    ang_z = math.atan2(dy, dx)
    for si in range(segs):
        t0 = si / segs
        t1 = (si + 1) / segs
        tm = 0.5 * (t0 + t1)
        sag0 = -0.18 * (1.0 - (2.0 * t0 - 1.0) ** 2)
        sag1 = -0.18 * (1.0 - (2.0 * t1 - 1.0) ** 2)
        sagm = -0.18 * (1.0 - (2.0 * tm - 1.0) ** 2)
        pitch = math.atan2(sag1 - sag0, seg_len)
        rx = x1 + dx * tm
        ry = y1 + dy * tm
        rz = 0.87 + sagm
        add_cyl(f"{prefix}_Rope_{si}", (rx, ry, rz), 0.022, seg_len * 1.06, velvet_rope_mat,
                rot=(0.0, math.pi * 0.5 - pitch, ang_z), verts=12)


def add_champagne_bucket_stand(prefix, x, y, m):
    """Sleek tall brass-and-mahogany tableside champagne bucket stand with ice bucket, bottle & draped linen towel."""
    add_contact_shadow(f"{prefix}_Sh", x, y, 0.30, 0.30, m["contact_shadow"])
    add_cyl(f"{prefix}_Base", (x, y, 0.025), 0.22, 0.045, m["brass"], verts=22)
    add_cyl(f"{prefix}_BaseStep", (x, y, 0.065), 0.14, 0.04, m["mahogany"], verts=20)
    add_cyl(f"{prefix}_Stem", (x, y, 0.42), 0.026, 0.68, m["brass"], verts=16)
    add_cyl(f"{prefix}_MidKnop", (x, y, 0.44), 0.052, 0.07, m["brass"], verts=16)
    add_cyl(f"{prefix}_Ring", (x, y, 0.78), 0.145, 0.032, m["brass"], verts=22)
    add_cyl(f"{prefix}_Bucket", (x, y, 0.84), 0.125, 0.24, m["silver"], verts=22)
    add_cyl(f"{prefix}_BucketRim", (x, y, 0.96), 0.134, 0.018, m["brass"], verts=22)
    add_cyl(f"{prefix}_Bottle", (x + 0.02, y + 0.01, 1.00), 0.044, 0.24, m["emerald"], rot=(0.20, 0.14, 0), verts=18)
    add_cyl(f"{prefix}_BottleNeck", (x + 0.045, y + 0.04, 1.13), 0.018, 0.11, m["brass"], rot=(0.20, 0.14, 0), verts=14)
    # Draped crisp white sommelier towel
    add_box(f"{prefix}_Towel", (x - 0.135, y, 0.80), (0.028, 0.14, 0.28), m["linen"], rot=(0, 0.08, 0), bevel=0.006)


def add_framed_club_art(prefix, x, y, z, w, h, m, canvas_mat, rot_z=0.0):
    """Stepped gold-brass framed vintage club wall art with an overhead brass picture-light bar."""
    # Offset local normal (+Y when rot_z=0, +X when rot_z=-pi/2)
    nx, ny = -math.sin(rot_z), math.cos(rot_z)
    add_box(f"{prefix}_OuterFrame", (x, y, z), (w + 0.14, 0.06, h + 0.14), m["mahogany"], rot=(0, 0, rot_z), bevel=0.012)
    add_box(f"{prefix}_BrassFrame", (x + nx * 0.02, y + ny * 0.02, z), (w + 0.06, 0.05, h + 0.06), m["brass"], rot=(0, 0, rot_z), bevel=0.008)
    add_box(f"{prefix}_Canvas", (x + nx * 0.04, y + ny * 0.04, z), (w - 0.04, 0.03, h - 0.04), canvas_mat, rot=(0, 0, rot_z), bevel=0.003)
    # Subtle Art-Deco brass diamond inlay inside canvas
    add_box(f"{prefix}_DecoMotif", (x + nx * 0.055, y + ny * 0.055, z), (min(w, h) * 0.34, 0.015, min(w, h) * 0.34), m["brass"], rot=(0, math.pi * 0.25, rot_z), bevel=0.003)
    # Overhead brass picture-light bar
    add_box(f"{prefix}_PicLightArm", (x + nx * 0.10, y + ny * 0.10, z + h * 0.5 + 0.12), (0.04, 0.18, 0.03), m["brass"], rot=(0, 0, rot_z), bevel=0.004)
    add_box(f"{prefix}_PicLightBar", (x + nx * 0.18, y + ny * 0.18, z + h * 0.5 + 0.11), (w * 0.55, 0.045, 0.038), m["brass"], rot=(0, 0, rot_z), bevel=0.006)
    add_box(f"{prefix}_PicLightGlow", (x + nx * 0.18, y + ny * 0.18, z + h * 0.5 + 0.088), (w * 0.48, 0.028, 0.014), m["warm_led"], rot=(0, 0, rot_z), bevel=0.002)


def add_wall_sconce(prefix, x, y, z, m, rot_z=0.0):
    """Sculpted twin-arm warm brass wall sconce with glowing frosted glass shades."""
    nx, ny = -math.sin(rot_z), math.cos(rot_z)
    tx, ty = math.cos(rot_z), math.sin(rot_z)
    add_box(f"{prefix}_Backplate", (x + nx * 0.04, y + ny * 0.04, z), (0.16, 0.05, 0.34), m["brass"], rot=(0, 0, rot_z), bevel=0.01)
    add_cyl(f"{prefix}_Hub", (x + nx * 0.09, y + ny * 0.09, z - 0.02), 0.045, 0.10, m["brass"], rot=(math.pi * 0.5, 0, rot_z), verts=14)
    for side, sgn in [("L", -1.0), ("R", 1.0)]:
        ax = x + nx * 0.15 + tx * (0.14 * sgn)
        ay = y + ny * 0.15 + ty * (0.14 * sgn)
        add_box(f"{prefix}_Arm_{side}", (x + nx * 0.12 + tx * (0.07 * sgn), y + ny * 0.12 + ty * (0.07 * sgn), z + 0.04),
                (0.16, 0.025, 0.025), m["brass"], rot=(0, 0, rot_z), bevel=0.004)
        add_cyl(f"{prefix}_Cup_{side}", (ax, ay, z + 0.09), 0.052, 0.04, m["brass"], verts=14)
        add_cyl(f"{prefix}_Shade_{side}", (ax, ay, z + 0.22), 0.082, 0.22, m["warm_led"], verts=16)
        add_cyl(f"{prefix}_TopRing_{side}", (ax, ay, z + 0.335), 0.085, 0.016, m["brass"], verts=16)


def add_brass_floor_medallion(prefix, x, y, z0, m, rug_border, scale=1.0):
    """Ornate Art-Deco brushed-brass floor runner medallion: outer brass ring, rotated diamond inlay, oxblood inset, starburst crossbars & center rosette."""
    s = scale
    add_cyl(f"{prefix}_OuterRing", (x, y, z0 + 0.004), 0.28 * s, 0.007, m["brass"], verts=24)
    add_cyl(f"{prefix}_OuterField", (x, y, z0 + 0.006), 0.23 * s, 0.005, rug_border, verts=24)
    add_box(f"{prefix}_DiamondOuter", (x, y, z0 + 0.007), (0.31 * s, 0.31 * s, 0.006), m["brass"], rot=(0, 0, math.pi * 0.25), bevel=0.002)
    add_box(f"{prefix}_DiamondInset", (x, y, z0 + 0.009), (0.22 * s, 0.22 * s, 0.005), rug_border, rot=(0, 0, math.pi * 0.25), bevel=0.001)
    add_box(f"{prefix}_StarX", (x, y, z0 + 0.010), (0.36 * s, 0.028 * s, 0.005), m["brass"], bevel=0.001)
    add_box(f"{prefix}_StarY", (x, y, z0 + 0.010), (0.028 * s, 0.36 * s, 0.005), m["brass"], bevel=0.001)
    add_cyl(f"{prefix}_CenterBoss", (x, y, z0 + 0.011), 0.068 * s, 0.007, m["brass"], verts=16)


def build_club_sunshine_interior_glb():
    """Full world-UV crimson damask carpet (back tier + 100% foreground walkway), ornate brass floor runner medallions in widened side walkways (x = ±2.5), richer wainscot & stepped crown moldings, warm backlit amber wall coves, fluted mahogany pilasters, twin-arm brass sconces, foyer drapes, stanchions, champagne stands, and vintage framed club art."""
    clear_scene()
    m = get_common_mats()
    damask = make_mat("DamaskRedGold", (0.30, 0.055, 0.048, 1.0), metallic=0.16, roughness=0.55)
    velvet_rope = make_mat("VelvetRopeRed", (0.42, 0.02, 0.04, 1.0), metallic=0.05, roughness=0.78)
    rug_border = make_mat("RugBorderOxblood", (0.16, 0.02, 0.03, 1.0), metallic=0.02, roughness=0.92)
    vintage_art = make_mat("VintageArtGold", (0.22, 0.08, 0.05, 1.0), metallic=0.20, roughness=0.45)

    # Continuous Back-Wall Mahogany Wainscoting + Stepped Chair-Rail Crown + Lower Warm Amber Cove Wash
    add_box("BackWallWainscot", (6.0, -5.84, 0.64), (34.0, 0.14, 1.04), m["mahogany"], bevel=0.014)
    add_box("BackWallChairRail", (6.0, -5.76, 1.18), (34.0, 0.22, 0.09), m["mahogany"], bevel=0.018)
    add_box("BackWallDadoBrass", (6.0, -5.66, 1.19), (34.0, 0.05, 0.045), m["brass"], bevel=0.006)
    add_box("BackWallLowerAmberCove", (6.0, -5.73, 1.11), (33.6, 0.04, 0.032), m["cove_amber"], bevel=0.003)

    for idx, px in enumerate([-6.0, -3.6, -1.2, 1.2, 3.6, 6.0, 8.8, 11.2, 13.6, 16.0, 18.4]):
        # Recessed warm backlit amber wall cove framing every damask bay
        add_box(f"AlcoveBacklight_{idx}", (px, -5.89, 3.25), (1.94, 0.04, 3.88), m["cove_amber"], bevel=0.004)
        add_box(f"DamaskFrame_{idx}", (px, -5.84, 3.25), (1.76, 0.10, 3.70), m["brass"], bevel=0.02)
        add_box(f"DamaskInset_{idx}", (px, -5.79, 3.25), (1.56, 0.08, 3.45), damask, bevel=0.01)
        # Beveled wainscot coffer panel with brass bead frame below each damask alcove
        add_box(f"BackWainscotBrass_{idx}", (px, -5.76, 0.65), (1.56, 0.03, 0.66), m["brass"], bevel=0.005)
        add_box(f"BackWainscotPanel_{idx}", (px, -5.75, 0.65), (1.44, 0.04, 0.54), m["mahogany"], bevel=0.012)
        for lz in [2.3, 3.25, 4.2]:
            add_box(f"AlcoveDiamond_{idx}_{lz}", (px, -5.73, lz), (0.42, 0.04, 0.42), m["brass"], rot=(0, math.pi * 0.25, 0), bevel=0.005)
        # Sculpted fluted mahogany wall pilaster with stepped plinth base, brass collar & capital
        pil_x = px + 1.2
        add_box(f"Pilaster_{idx}", (pil_x, -5.82, 3.1), (0.44, 0.30, 6.2), m["mahogany"], bevel=0.025)
        for fl in [-0.11, 0.0, 0.11]:
            add_box(f"PilasterFlute_{idx}_{fl}", (pil_x + fl, -5.66, 3.1), (0.045, 0.04, 4.55), m["shadow_reveal"], bevel=0.006)
        add_box(f"PilasterCap_{idx}", (pil_x, -5.76, 5.75), (0.56, 0.38, 0.26), m["brass"], bevel=0.02)
        add_box(f"PilasterMidRing_{idx}", (pil_x, -5.76, 1.18), (0.54, 0.36, 0.09), m["brass"], bevel=0.01)
        add_box(f"PilasterBase_{idx}", (pil_x, -5.76, 0.48), (0.54, 0.36, 0.92), m["mahogany"], bevel=0.02)
        add_box(f"PilasterBaseBrass_{idx}", (pil_x, -5.75, 0.19), (0.56, 0.38, 0.06), m["brass"], bevel=0.008)
        # Sculpted twin-arm warm brass wall sconce with glowing glass shades
        add_wall_sconce(f"BackSconce_{idx}", pil_x, -5.66, 3.55, m, rot_z=0.0)

    # LEFT WALL ARCHITECTURAL PILASTERS, RICHER WAINSCOT COFFERS, CROWN MOLDING, AMBER COVE, SCONCES & FRAMED CLUB ART (x = -8.20)
    add_box("LeftWallWainscot", (-8.18, 0.80, 0.56), (0.14, 13.6, 1.12), m["mahogany"], bevel=0.015)
    add_box("LeftWallChairRail", (-8.12, 0.80, 1.16), (0.22, 13.6, 0.09), m["mahogany"], bevel=0.018)
    add_box("LeftWallDadoBrass", (-8.04, 0.80, 1.18), (0.06, 13.6, 0.045), m["brass"], bevel=0.006)
    add_box("LeftWallLowerAmberCove", (-8.09, 0.80, 1.09), (0.04, 13.2, 0.032), m["cove_amber"], bevel=0.003)
    add_box("LeftWallBaseBrass", (-8.12, 0.80, 0.05), (0.12, 13.6, 0.09), m["brass"], bevel=0.006)
    for lw_y in [-3.60, 1.70, 3.80]:
        add_box(f"LeftWainscotBrass_{lw_y}", (-8.10, lw_y, 0.58), (0.03, 1.48, 0.66), m["brass"], bevel=0.005)
        add_box(f"LeftWainscotPanel_{lw_y}", (-8.09, lw_y, 0.58), (0.04, 1.36, 0.54), m["mahogany"], bevel=0.012)
    for lidx, ly in enumerate([-4.6, -2.6, 0.65, 2.75, 4.85]):
        add_box(f"LeftPilaster_{lidx}", (-8.14, ly, 3.05), (0.28, 0.42, 6.10), m["mahogany"], bevel=0.022)
        add_box(f"LeftPilasterBase_{lidx}", (-8.10, ly, 0.46), (0.34, 0.50, 0.90), m["mahogany"], bevel=0.018)
        add_box(f"LeftPilasterCap_{lidx}", (-8.10, ly, 5.65), (0.36, 0.52, 0.24), m["brass"], bevel=0.016)
        add_box(f"LeftPilasterRing_{lidx}", (-8.10, ly, 1.16), (0.35, 0.50, 0.08), m["brass"], bevel=0.008)
        add_wall_sconce(f"LeftSconce_{lidx}", -7.99, ly, 3.35, m, rot_z=-math.pi * 0.5)
    # Framed vintage club wall art with picture lights & warm backlit amber cove halo along the Left Wall foreground
    add_box("LeftArtCoveA", (-8.18, 1.70, 2.48), (0.03, 1.44, 1.74), m["cove_amber"], bevel=0.003)
    add_box("LeftArtCoveB", (-8.18, 3.80, 2.48), (0.03, 1.44, 1.74), m["cove_amber"], bevel=0.003)
    add_framed_club_art("VintageArtForeA", -8.14, 1.70, 2.48, 1.18, 1.48, m, vintage_art, rot_z=-math.pi * 0.5)
    add_framed_club_art("VintageArtForeB", -8.14, 3.80, 2.48, 1.18, 1.48, m, damask, rot_z=-math.pi * 0.5)

    # RICHER MULTI-STEPPED CROWN MOLDINGS & WARM BACKLIT AMBER CEILING COVES (Back Wall + Left Wall)
    add_box("CrownBedMoldBack", (6.0, -5.76, 5.26), (34.0, 0.34, 0.16), m["mahogany"], bevel=0.022)
    add_box("CrownMoldingWood", (6.0, -5.74, 5.52), (34.0, 0.46, 0.38), m["mahogany"], bevel=0.030)
    add_box("CrownMoldingBrass", (6.0, -5.56, 5.32), (34.0, 0.14, 0.09), m["brass"], bevel=0.015)
    add_box("CrownTopBrassFillet", (6.0, -5.52, 5.68), (34.0, 0.08, 0.05), m["brass"], bevel=0.008)
    # Backlit warm amber ceiling-cove trough tucked beneath the back-wall cornice
    add_box("BackAmberCoveValance", (6.0, -5.46, 5.06), (34.0, 0.10, 0.14), m["mahogany"], bevel=0.014)
    add_box("BackAmberCoveBrassLip", (6.0, -5.41, 5.00), (34.0, 0.04, 0.03), m["brass"], bevel=0.005)
    add_box("BackAmberCoveGlow", (6.0, -5.56, 5.12), (33.8, 0.14, 0.06), m["cove_amber"], bevel=0.004)

    # Left-Wall Matching Multi-Stepped Crown Molding & Warm Backlit Amber Ceiling Cove
    add_box("LeftCrownBedMold", (-8.12, 0.80, 5.26), (0.34, 13.8, 0.16), m["mahogany"], bevel=0.022)
    add_box("LeftCrownWood", (-8.08, 0.80, 5.52), (0.46, 13.8, 0.38), m["mahogany"], bevel=0.030)
    add_box("LeftCrownBrass", (-7.92, 0.80, 5.32), (0.14, 13.8, 0.09), m["brass"], bevel=0.015)
    add_box("LeftAmberCoveValance", (-7.84, 0.80, 5.06), (0.10, 13.6, 0.14), m["mahogany"], bevel=0.014)
    add_box("LeftAmberCoveGlow", (-7.94, 0.80, 5.12), (0.14, 13.4, 0.06), m["cove_amber"], bevel=0.004)

    # +0.16m ELEVATED BACK TIER with WORLD-SCALE BOX-PROJECTED CARPET UVs (1.5m/tile — ZERO stretching!)
    add_box("BackTierPlatform", (6.0, -3.40, 0.08), (33.5, 5.70, 0.16), m["carpet_tier"], bevel=0.01, world_uv_tile=1.5)
    add_box("TierStepLower", (6.0, -0.38, 0.04), (33.5, 0.36, 0.08), m["mahogany"], bevel=0.01)
    add_box("TierStepNosingTop", (6.0, -0.55, 0.164), (33.5, 0.065, 0.018), m["brass"], bevel=0.004)
    add_box("TierStepNosingLow", (6.0, -0.20, 0.084), (33.5, 0.065, 0.018), m["brass"], bevel=0.004)
    for wing_x in [-5.0, -2.5, 0.0, 2.5, 5.0, 12.58, 16.42]:
        for lx_off in [-0.30, 0.0, 0.30]:
            add_cyl(f"StepLEDTop_{wing_x}_{lx_off}", (wing_x + lx_off, -0.52, 0.125), 0.028, 0.025, m["warm_led"], rot=(math.pi * 0.5, 0, 0), verts=12)
            add_cyl(f"StepLEDLow_{wing_x}_{lx_off}", (wing_x + lx_off, -0.18, 0.045), 0.028, 0.025, m["warm_led"], rot=(math.pi * 0.5, 0, 0), verts=12)

    # 100% FOREGROUND HIGH-PILE CRIMSON DAMASK CARPET FLOOR (matches BackTierPlatform 1.5m world-scale UV tiling seamlessly!)
    # Top surface sits cleanly at z = +0.003 (above Unity cabaretDiamondFloor at 0.000, below contact shadows at 0.006/0.012 & brass inlays at 0.014)
    add_box("ForegroundCarpetFloor", (6.0, 4.78, -0.007), (33.5, 10.0, 0.020), m["carpet_tier"], bevel=0.0, world_uv_tile=1.5)

    # GRAND CLUB ENTRANCE + PLEATED VELVET FOYER DRAPES + COAT RACK + HOST PODIUM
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
    # Heavy pleated crimson velvet foyer drapes flanking entrance
    for dside, dy in [("N", ey - 1.50), ("S", ey + 1.50)]:
        for pf in range(3):
            add_cyl(f"FoyerDrape_{dside}_{pf}", (ex + 0.22, dy + (pf - 1) * 0.14, 2.05), 0.11, 3.90, m["velvet"], verts=14)
        add_cyl(f"DrapeTie_{dside}", (ex + 0.28, dy, 1.35), 0.14, 0.05, m["brass"], verts=14)
    for sy in [ey - 1.15, ey + 1.15]:
        add_cyl(f"StanchionBase_{sy}", (ex + 0.95, sy, 0.03), 0.16, 0.06, m["brass"], verts=18)
        add_cyl(f"StanchionPost_{sy}", (ex + 0.95, sy, 0.50), 0.035, 0.94, m["brass"], verts=16)
        add_sphere(f"StanchionBall_{sy}", (ex + 0.95, sy, 0.99), 0.065, m["brass"], segs=14, rings=10)
        add_box(f"VelvetRope_{sy}", (ex + 0.52, sy, 0.78), (0.85, 0.05, 0.05), velvet_rope, bevel=0.01)

    # Decorative Entrance Welcome Rug with brushed-brass trim framing the Grand Entrance threshold
    add_box("FoyerRugBorder", (ex + 1.25, ey, 0.007), (1.95, 2.55, 0.006), rug_border, bevel=0.002)
    add_box("FoyerRugBrassOuter", (ex + 1.25, ey, 0.009), (2.02, 2.62, 0.004), m["brass"], bevel=0.001)
    add_box("FoyerRugCenter", (ex + 1.25, ey, 0.011), (1.62, 2.22, 0.005), m["carpet_tier"], bevel=0.001, world_uv_tile=1.5)

    # Standing Brass Coat Rack inside Foyer
    add_cyl("CoatRackBase", (ex + 0.85, ey - 1.95, 0.03), 0.22, 0.05, m["brass"], verts=18)
    add_cyl("CoatRackPole", (ex + 0.85, ey - 1.95, 0.92), 0.025, 1.78, m["brass"], verts=14)
    for hi in range(4):
        ha = hi * math.pi * 0.5
        add_cyl(f"CoatHook_{hi}", (ex + 0.85 + math.cos(ha) * 0.10, ey - 1.95 + math.sin(ha) * 0.10, 1.74), 0.012, 0.20, m["brass"], rot=(0.6, 0, ha), verts=10)

    px_pod, py_pod = ex + 1.15, ey + 1.65
    add_contact_shadow("HostPodiumShadow", px_pod, py_pod, 0.44, 0.40, m["contact_shadow"])
    add_box("HostPodiumBody", (px_pod, py_pod, 0.56), (0.62, 0.56, 1.12), m["mahogany"], bevel=0.018)
    add_box("HostPodiumKick", (px_pod, py_pod, 0.05), (0.66, 0.60, 0.08), m["brass"], bevel=0.006)
    add_box("HostPodiumTrim", (px_pod, py_pod, 1.13), (0.68, 0.62, 0.04), m["brass"], bevel=0.008)
    add_box("HostLedger", (px_pod, py_pod, 1.17), (0.36, 0.28, 0.03), m["leather"], rot=(0, 0.12, 0.25), bevel=0.005)
    add_cyl("PodiumLampStem", (px_pod - 0.18, py_pod - 0.15, 1.28), 0.02, 0.26, m["brass"], verts=12)
    add_box("PodiumBankerShade", (px_pod - 0.14, py_pod - 0.15, 1.41), (0.18, 0.10, 0.08), m["warm_led"], bevel=0.015)

    # 4 LOW WALNUT & BRASS PARLOR-PALM PLANTERS + FOREGROUND CHAMPAGNE STANDS + VELVET-ROPE STANCHIONS
    add_palm_planter("PlanterForeR", -6.15, 3.45, m)  # Foreground left (clear of Booth 4 & runner)
    add_palm_planter("PlanterForeL", 6.20, 3.55, m)   # Foreground right (clear of Booth 6 & runner)
    add_palm_planter("PlanterEntN", -6.85, -2.55, m)
    add_palm_planter("PlanterMidL", 6.55, -0.55, m)

    # Foreground Foyer Champagne Display Stand (fills lower-left space between Host Podium & Planter!)
    add_contact_shadow("ChampStandShadow", -6.45, 1.85, 0.44, 0.44, m["contact_shadow"])
    add_cyl("ChampStandBase", (-6.45, 1.85, 0.04), 0.34, 0.08, m["mahogany"], verts=24)
    add_cyl("ChampStandKick", (-6.45, 1.85, 0.09), 0.31, 0.03, m["brass"], verts=24)
    add_cyl("ChampStandCol", (-6.45, 1.85, 0.46), 0.14, 0.80, m["mahogany"], verts=20)
    add_cyl("ChampStandColRing", (-6.45, 1.85, 0.46), 0.165, 0.04, m["brass"], verts=20)
    add_cyl("ChampStandRim", (-6.45, 1.85, 0.88), 0.36, 0.05, m["brass"], verts=24)
    add_cyl("ChampStandTop", (-6.45, 1.85, 0.91), 0.33, 0.03, m["nero"], verts=24)
    add_cyl("ChampStandBucket", (-6.45, 1.85, 1.05), 0.14, 0.24, m["silver"], verts=20)
    add_cyl("ChampStandBucketRim", (-6.45, 1.85, 1.17), 0.148, 0.018, m["brass"], verts=20)
    add_cyl("ChampStandBottleA", (-6.42, 1.88, 1.20), 0.045, 0.24, m["emerald"], rot=(0.18, 0.12, 0), verts=16)
    add_cyl("ChampStandBottleB", (-6.50, 1.82, 1.20), 0.045, 0.24, m["brass"], rot=(-0.15, -0.10, 0), verts=16)
    add_box("ChampStandTowel", (-6.28, 1.85, 1.00), (0.03, 0.16, 0.26), m["linen"], rot=(0, -0.10, 0), bevel=0.005)

    # Second Foreground Tableside Brass Champagne Bucket Stand (right aisle near Booth 6 & Service Credenza)
    add_champagne_bucket_stand("ForeChampStandR", 6.18, 2.48, m)

    # Draped Velvet-Rope Brass Stanchions framing the foreground foyer entry & right VIP walkway
    add_velvet_stanchion_pair("ForeStanchionL", -5.85, 2.55, -5.85, 4.35, m, velvet_rope)
    add_velvet_stanchion_pair("ForeStanchionR", 5.85, 4.35, 7.15, 4.35, m, velvet_rope)

    # FOREGROUND ARCHITECTURAL BRUSHED-BRASS BORDERED CARPET RUNNER & DECORATIVE RUG BORDER
    # Cleanly positioned at Blender y = 3.15..4.35 (Unity z = -3.15..-4.35, 20cm clear of front-row ottomans!)
    ry_n, ry_s = 3.15, 4.35
    rx_mid, r_len = 0.0, 11.4
    # Outer dark-oxblood woven rug border bands between double brass pinstripe inlays
    add_box("ForeRunnerBorderN", (rx_mid, ry_n + 0.08, 0.007), (r_len, 0.16, 0.005), rug_border, bevel=0.001)
    add_box("ForeRunnerBorderS", (rx_mid, ry_s - 0.08, 0.007), (r_len, 0.16, 0.005), rug_border, bevel=0.001)
    # Crisp brushed-brass outer & inner double inlay runner strips
    add_box("ForeRunnerBrassOuterN", (rx_mid, ry_n, 0.010), (r_len + 0.10, 0.055, 0.009), m["brass"], bevel=0.002)
    add_box("ForeRunnerBrassInnerN", (rx_mid, ry_n + 0.16, 0.010), (r_len - 0.16, 0.026, 0.008), m["brass"], bevel=0.002)
    add_box("ForeRunnerBrassOuterS", (rx_mid, ry_s, 0.010), (r_len + 0.10, 0.055, 0.009), m["brass"], bevel=0.002)
    add_box("ForeRunnerBrassInnerS", (rx_mid, ry_s - 0.16, 0.010), (r_len - 0.16, 0.026, 0.008), m["brass"], bevel=0.002)
    # End-cap brass crossbars & corner brass diamond medallions
    for ex_end in [rx_mid - r_len * 0.5, rx_mid + r_len * 0.5]:
        add_box(f"ForeRunnerEnd_{ex_end}", (ex_end, 0.5 * (ry_n + ry_s), 0.010), (0.055, ry_s - ry_n + 0.055, 0.009), m["brass"], bevel=0.002)
        for ey_end in [ry_n + 0.08, ry_s - 0.08]:
            add_box(f"ForeRunnerMedallion_{ex_end}_{ey_end}", (ex_end + (-0.12 if ex_end > 0 else 0.12), ey_end, 0.011),
                    (0.11, 0.11, 0.008), m["brass"], rot=(0, 0, math.pi * 0.25), bevel=0.002)
    # Center aisle ornate Art-Deco brass floor medallions along the foreground runner centerline (aligned with widened booth grid x = -5.0, 0.0, +5.0 & side walkways x = ±2.5)
    for mx in [-5.0, -2.5, 0.0, 2.5, 5.0]:
        add_brass_floor_medallion(f"ForeRunnerMed_{mx}", mx, 0.5 * (ry_n + ry_s), 0.005, m, rug_border, scale=1.05)

    # WIDENED SIDE WALKWAY BRASS-BORDERED RUNNERS & ORNATE BRASS MEDALLIONS (x = -2.5 and x = +2.5 between booths!)
    for wx in [-2.5, 2.5]:
        # Foreground side walkway runner (Blender y = +0.05..+3.12, sitting cleanly on ForegroundCarpetFloor z = 0.003)
        fy_mid, fy_len = 1.58, 3.06
        add_box(f"SideWalkForeBorderL_{wx}", (wx - 0.36, fy_mid, 0.007), (0.12, fy_len, 0.005), rug_border, bevel=0.001)
        add_box(f"SideWalkForeBorderR_{wx}", (wx + 0.36, fy_mid, 0.007), (0.12, fy_len, 0.005), rug_border, bevel=0.001)
        add_box(f"SideWalkForeBrassOutL_{wx}", (wx - 0.43, fy_mid, 0.010), (0.042, fy_len + 0.06, 0.008), m["brass"], bevel=0.002)
        add_box(f"SideWalkForeBrassInL_{wx}", (wx - 0.30, fy_mid, 0.010), (0.022, fy_len - 0.06, 0.007), m["brass"], bevel=0.002)
        add_box(f"SideWalkForeBrassOutR_{wx}", (wx + 0.43, fy_mid, 0.010), (0.042, fy_len + 0.06, 0.008), m["brass"], bevel=0.002)
        add_box(f"SideWalkForeBrassInR_{wx}", (wx + 0.30, fy_mid, 0.010), (0.022, fy_len - 0.06, 0.007), m["brass"], bevel=0.002)
        add_box(f"SideWalkForeCapN_{wx}", (wx, 0.05, 0.010), (0.90, 0.042, 0.008), m["brass"], bevel=0.002)
        for med_y in [0.92, 2.24]:
            add_brass_floor_medallion(f"SideWalkForeMed_{wx}_{med_y}", wx, med_y, 0.005, m, rug_border, scale=0.92)

        # Back-tier side walkway runner (Blender y = -4.90..-0.64, sitting cleanly on BackTierPlatform top z = 0.160)
        by_mid, by_len = -2.77, 4.24
        bz0 = 0.160
        add_box(f"SideWalkBackBorderL_{wx}", (wx - 0.36, by_mid, bz0 + 0.004), (0.12, by_len, 0.005), rug_border, bevel=0.001)
        add_box(f"SideWalkBackBorderR_{wx}", (wx + 0.36, by_mid, bz0 + 0.004), (0.12, by_len, 0.005), rug_border, bevel=0.001)
        add_box(f"SideWalkBackBrassOutL_{wx}", (wx - 0.43, by_mid, bz0 + 0.007), (0.042, by_len + 0.06, 0.008), m["brass"], bevel=0.002)
        add_box(f"SideWalkBackBrassInL_{wx}", (wx - 0.30, by_mid, bz0 + 0.007), (0.022, by_len - 0.06, 0.007), m["brass"], bevel=0.002)
        add_box(f"SideWalkBackBrassOutR_{wx}", (wx + 0.43, by_mid, bz0 + 0.007), (0.042, by_len + 0.06, 0.008), m["brass"], bevel=0.002)
        add_box(f"SideWalkBackBrassInR_{wx}", (wx + 0.30, by_mid, bz0 + 0.007), (0.022, by_len - 0.06, 0.007), m["brass"], bevel=0.002)
        add_box(f"SideWalkBackCapN_{wx}", (wx, -4.90, bz0 + 0.007), (0.90, 0.042, 0.008), m["brass"], bevel=0.002)
        add_box(f"SideWalkBackCapS_{wx}", (wx, -0.65, bz0 + 0.007), (0.90, 0.042, 0.008), m["brass"], bevel=0.002)
        for med_y in [-3.75, -1.78]:
            add_brass_floor_medallion(f"SideWalkBackMed_{wx}_{med_y}", wx, med_y, bz0 + 0.002, m, rug_border, scale=0.92)

    # Side-Aisle Mahogany Service Credenza (spare ice bucket & folded linen)
    add_contact_shadow("ServiceCredenzaShadow", 6.55, 1.45, 0.44, 0.78, m["contact_shadow"])
    add_box("ServiceCredenza", (6.55, 1.45, 0.44), (0.62, 1.35, 0.88), m["mahogany"], bevel=0.016)
    add_box("ServiceCredenzaKick", (6.55, 1.45, 0.045), (0.65, 1.38, 0.07), m["brass"], bevel=0.005)
    add_box("ServiceCredenzaTop", (6.55, 1.45, 0.89), (0.66, 1.40, 0.04), m["nero"], bevel=0.008, world_uv_tile=1.4)
    add_cyl("CredenzaIceBucket", (6.55, 1.15, 1.02), 0.11, 0.22, m["silver"], verts=18)
    add_box("CredenzaNapkinStack", (6.55, 1.72, 0.95), (0.24, 0.24, 0.08), m["linen"], bevel=0.006)

    # BACKSTAGE STAFF SERVICE DOOR + GLOWING GREEN JAPANESE EXIT SIGN (非常口)
    sx_door, sy_door = -6.80, -5.72
    add_box("StaffDoorFrame", (sx_door, sy_door, 1.45), (1.32, 0.22, 2.60), m["mahogany"], bevel=0.02)
    add_box("StaffDoorLeaf", (sx_door, sy_door + 0.04, 1.40), (1.12, 0.10, 2.42), m["mahogany"], bevel=0.015)
    add_box("StaffDoorPushPlate", (sx_door + 0.34, sy_door + 0.10, 1.25), (0.14, 0.02, 0.42), m["brass"], bevel=0.004)
    add_cyl("StaffDoorPorthole", (sx_door, sy_door + 0.10, 1.92), 0.16, 0.03, m["brass"], rot=(math.pi * 0.5, 0, 0), verts=18)
    add_box("JapaneseExitSignBox", (sx_door, sy_door + 0.08, 2.98), (0.58, 0.08, 0.28), m["exit_jp"], bevel=0.005)

    out_path = os.path.join(ENV_DIR, "ClubInterior.glb")
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    print("Exported ClubInterior.glb ->", out_path)


if __name__ == "__main__":
    build_cabaret_booth_sofa_glb()
    build_cabaret_corner_booth_glb()
    build_cabaret_booth_table_variant("Booth_Table.glb", variant="center")
    build_cabaret_booth_table_variant("Booth_Table_VIP.glb", variant="vip")
    build_cabaret_booth_table_variant("Booth_Table_Mid.glb", variant="mid")
    build_champagne_service_set_glb()
    build_hero_bar_and_backbar_glb()
    build_hero_bar_stool_glb()
    build_club_sunshine_interior_glb()
