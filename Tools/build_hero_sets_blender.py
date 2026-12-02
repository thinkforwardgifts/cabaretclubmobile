import os
import math
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

BASE = r"C:\Users\erics\CabaretClubMobile"
ENV_DIR = os.path.join(BASE, "Assets", "Models", "Environment")
FURN_DIR = os.path.join(BASE, "Assets", "Models", "Furniture")
PROPS_DIR = os.path.join(BASE, "Assets", "Models", "Props")
PBR_DIR = os.path.join(BASE, "Assets", "Textures", "PBR")

os.makedirs(ENV_DIR, exist_ok=True)
os.makedirs(FURN_DIR, exist_ok=True)
os.makedirs(PROPS_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def box_project_uvs(obj, tile_size=1.2):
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


def make_mat(
    name,
    base_color,
    metallic=0.0,
    roughness=0.5,
    emission_color=None,
    emission_strength=0.0,
    albedo_tex=None,
    normal_tex=None,
    rough_tex=None,
    normal_strength=0.45,
    alpha=1.0,
    coat_weight=0.0,
):
    mat = bpy.data.materials.new(name=name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    if "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
    if coat_weight > 0.0 and "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat_weight

    if albedo_tex and os.path.exists(albedo_tex):
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(albedo_tex, check_existing=True)
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])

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

    if emission_color is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength

    return mat


def get_mats():
    p = lambda f: os.path.join(PBR_DIR, f)
    return {
        "mahogany": make_mat(
            "OiledMahogany", (0.10, 0.032, 0.020, 1.0), metallic=0.02, roughness=0.38,
            albedo_tex=p("mahogany_albedo.png"),
            normal_tex=p("mahogany_normal.png"),
            rough_tex=p("mahogany_rough.png"),
            normal_strength=0.40,
            coat_weight=0.25,
        ),
        "brass": make_mat(
            "BrushedAgedBrass", (0.72, 0.56, 0.22, 1.0), metallic=0.90, roughness=0.30,
            albedo_tex=p("brass_albedo.png"),
            normal_tex=p("brass_normal.png"),
            rough_tex=p("brass_rough.png"),
            normal_strength=0.30,
        ),
        "gold": make_mat(
            "PolishedChampagneGold", (0.88, 0.70, 0.24, 1.0), metallic=0.96, roughness=0.16,
            normal_tex=p("brass_normal.png"), normal_strength=0.12, coat_weight=0.35,
        ),
        "velvet": make_mat(
            "CrimsonVelvet", (0.26, 0.025, 0.045, 1.0), metallic=0.0, roughness=0.86,
            albedo_tex=p("velvet_albedo.png"),
            normal_tex=p("velvet_normal.png"),
            rough_tex=p("velvet_rough.png"),
            normal_strength=0.50,
        ),
        "velvet_deep": make_mat(
            "DeepBurgundyVelvet", (0.18, 0.018, 0.036, 1.0), metallic=0.0, roughness=0.88,
            normal_tex=p("velvet_normal.png"),
            rough_tex=p("velvet_rough.png"),
            normal_strength=0.52,
        ),
        "rug_damask": make_mat(
            "DamaskRugCrimson", (0.22, 0.022, 0.038, 1.0), metallic=0.0, roughness=0.90,
            albedo_tex=p("velvet_albedo.png"),
            normal_tex=p("velvet_normal.png"),
            rough_tex=p("carpet_rough.png"),
            normal_strength=0.42,
        ),
        "nero": make_mat(
            "NeroMarble", (0.04, 0.04, 0.045, 1.0), metallic=0.05, roughness=0.18,
            albedo_tex=p("nero_stone_albedo.png"),
            normal_tex=p("nero_stone_normal.png"),
            rough_tex=p("nero_stone_rough.png"),
            normal_strength=0.25,
            coat_weight=0.55,
        ),
        "mirror": make_mat(
            "SilverMirror", (0.94, 0.96, 0.98, 1.0), metallic=0.99, roughness=0.02, coat_weight=0.6,
        ),
        "dark_core": make_mat(
            "MatteCharcoalCore", (0.025, 0.025, 0.03, 1.0), metallic=0.10, roughness=0.85,
        ),
        "crystal": make_mat(
            "FacetedCrystal", (0.94, 0.96, 1.0, 1.0), metallic=0.12, roughness=0.04,
            emission_color=(1.0, 0.94, 0.82, 1.0), emission_strength=0.12,
            alpha=0.76, coat_weight=1.0,
        ),
        "glass_panel": make_mat(
            "CabinetGlass", (0.88, 0.94, 0.98, 1.0), metallic=0.05, roughness=0.05,
            alpha=0.26, coat_weight=0.9,
        ),
        "glass_shelf": make_mat(
            "CabinetGlassShelf", (0.86, 0.95, 0.96, 1.0), metallic=0.08, roughness=0.06,
            emission_color=(1.0, 0.82, 0.48, 1.0), emission_strength=0.08,
            alpha=0.42, coat_weight=0.85,
        ),
        "warm_bulb": make_mat(
            "WarmTungstenBulb", (1.0, 0.95, 0.82, 1.0), metallic=0.0, roughness=0.15,
            emission_color=(1.0, 0.83, 0.48, 1.0), emission_strength=5.2,
        ),
        "amber_glow": make_mat(
            "AmberBacklight", (1.0, 0.86, 0.54, 1.0), metallic=0.0, roughness=0.25,
            emission_color=(1.0, 0.72, 0.28, 1.0), emission_strength=3.0,
        ),
        "frosted_shade": make_mat(
            "FrostedWarmShade", (1.0, 0.92, 0.78, 1.0), metallic=0.0, roughness=0.35,
            emission_color=(1.0, 0.80, 0.46, 1.0), emission_strength=2.2, alpha=0.88,
        ),
        "candle": make_mat(
            "IvoryCandleWax", (0.95, 0.90, 0.80, 1.0), metallic=0.0, roughness=0.42,
        ),
        "satin_gold": make_mat(
            "SatinGoldRibbon", (0.86, 0.68, 0.24, 1.0), metallic=0.42, roughness=0.24,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.28, coat_weight=0.4,
        ),
        "perfume_rose": make_mat(
            "PerfumeRoseCrystal", (0.92, 0.42, 0.56, 1.0), metallic=0.08, roughness=0.06,
            alpha=0.72, coat_weight=0.9,
        ),
        "perfume_amber": make_mat(
            "PerfumeAmberCrystal", (0.92, 0.64, 0.22, 1.0), metallic=0.08, roughness=0.06,
            alpha=0.74, coat_weight=0.9,
        ),
        "lipstick_red": make_mat(
            "LipstickCrimson", (0.68, 0.04, 0.08, 1.0), metallic=0.05, roughness=0.22, coat_weight=0.7,
        ),
        "gown_sapphire": make_mat(
            "SilkGownSapphire", (0.04, 0.14, 0.48, 1.0), metallic=0.18, roughness=0.28,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.35, coat_weight=0.45,
        ),
        "gown_scarlet": make_mat(
            "SilkGownScarlet", (0.58, 0.03, 0.06, 1.0), metallic=0.16, roughness=0.28,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.35, coat_weight=0.45,
        ),
        "gown_gold": make_mat(
            "SilkGownGold", (0.78, 0.58, 0.20, 1.0), metallic=0.38, roughness=0.24,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.35, coat_weight=0.50,
        ),
        "gown_emerald": make_mat(
            "SilkGownEmerald", (0.03, 0.34, 0.18, 1.0), metallic=0.18, roughness=0.28,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.35, coat_weight=0.45,
        ),
        "gown_violet": make_mat(
            "SilkGownViolet", (0.28, 0.06, 0.44, 1.0), metallic=0.18, roughness=0.28,
            normal_tex=p("gown_satin_normal.png"), normal_strength=0.35, coat_weight=0.45,
        ),
    }


def add_bevel_and_smooth(obj, width=0.012, segments=2):
    if width > 0:
        bev = obj.modifiers.new("Bevel", "BEVEL")
        bev.width = width
        bev.segments = segments
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def add_box(name, loc, dim, mat, rot=(0, 0, 0), bevel=0.008, uv_tile=1.0):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = dim
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    if uv_tile > 0:
        box_project_uvs(obj, tile_size=uv_tile)
    if bevel > 0:
        add_bevel_and_smooth(obj, width=bevel, segments=2)
    else:
        bpy.ops.object.shade_smooth()
    return obj


def add_cyl(name, loc, radius, depth, mat, rot=(0, 0, 0), verts=28, uv_tile=1.0, smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    if uv_tile > 0:
        box_project_uvs(obj, tile_size=uv_tile)
    if smooth:
        bpy.ops.object.shade_smooth()
    return obj


def add_cone(name, loc, r1, r2, depth, mat, rot=(0, 0, 0), verts=24, smooth=True):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    if smooth:
        bpy.ops.object.shade_smooth()
    return obj


def add_sphere(name, loc, radius, mat, segs=20, rings=12, scale=(1, 1, 1), smooth=True):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    if scale != (1, 1, 1):
        obj.scale = scale
        bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    if smooth:
        bpy.ops.object.shade_smooth()
    return obj


def add_torus(name, loc, major_r, minor_r, mat, rot=(0, 0, 0), maj_seg=36, min_seg=12):
    bpy.ops.mesh.primitive_torus_add(
        location=loc,
        rotation=rot,
        major_radius=major_r,
        minor_radius=minor_r,
        major_segments=maj_seg,
        minor_segments=min_seg,
    )
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    bpy.ops.object.shade_smooth()
    return obj


def make_bmesh_obj(name, bm, mat, smooth=True, uv_tile=1.0):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.normal_update()
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    if uv_tile > 0:
        box_project_uvs(obj, tile_size=uv_tile)
    bpy.context.view_layer.objects.active = obj
    if smooth:
        for p in mesh.polygons:
            p.use_smooth = True
    return obj


def add_lathe_profile(name, loc, profile_rz, mat, segs=28, rot=(0, 0, 0), smooth=True, uv_tile=0.8):
    """Build a revolved surface around Z from list of (radius, z) tuples."""
    bm = bmesh.new()
    rings = []
    for r, z in profile_rz:
        ring = []
        rr = max(r, 0.0005)
        for i in range(segs):
            ang = 2.0 * math.pi * i / segs
            v = bm.verts.new((rr * math.cos(ang), rr * math.sin(ang), z))
            ring.append(v)
        rings.append(ring)
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        for i in range(segs):
            ni = (i + 1) % segs
            bm.faces.new((r0[i], r0[ni], r1[ni], r1[i]))
    # Cap bottom & top
    bm.faces.new(list(reversed(rings[0])))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    obj = make_bmesh_obj(name, bm, mat, smooth=smooth, uv_tile=uv_tile)
    obj.location = loc
    obj.rotation_euler = rot
    return obj


def add_tube_along_points(name, points, radius_fn, mat, segs=10, smooth=True, cap=True):
    """Sweep a circular cross-section along a 3D polyline."""
    bm = bmesh.new()
    rings = []
    n_pts = len(points)
    prev_up = Vector((0, 0, 1))
    for idx, pt in enumerate(points):
        p = Vector(pt)
        if idx == 0:
            tangent = (Vector(points[1]) - p).normalized()
        elif idx == n_pts - 1:
            tangent = (p - Vector(points[-2])).normalized()
        else:
            tangent = (Vector(points[idx + 1]) - Vector(points[idx - 1])).normalized()
        if tangent.length < 1e-6:
            tangent = Vector((0, 0, 1))
        if abs(tangent.dot(prev_up)) > 0.95:
            prev_up = Vector((1, 0, 0)) if abs(tangent.x) < 0.8 else Vector((0, 1, 0))
        side = tangent.cross(prev_up).normalized()
        up = side.cross(tangent).normalized()
        prev_up = up
        t = idx / max(1, n_pts - 1)
        rad = radius_fn(t) if callable(radius_fn) else radius_fn
        ring = []
        for s in range(segs):
            ang = 2.0 * math.pi * s / segs
            offset = (side * math.cos(ang) + up * math.sin(ang)) * rad
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)
    for k in range(len(rings) - 1):
        r0, r1 = rings[k], rings[k + 1]
        for s in range(segs):
            ns = (s + 1) % segs
            bm.faces.new((r0[s], r0[ns], r1[ns], r1[s]))
    if cap and len(rings) >= 2:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_bmesh_obj(name, bm, mat, smooth=smooth, uv_tile=0.6)


def export_glb(out_path):
    bpy.ops.export_scene.gltf(filepath=out_path, export_format="GLB", export_apply=True)
    size = os.path.getsize(out_path) if os.path.exists(out_path) else 0
    print(f"[EXPORTED] {out_path} ({size:,} bytes)")


# ==============================================================================
# 1. DRESSUP_STUDIO.GLB — Luxury Backstage Platinum Dressing Room Studio
# ==============================================================================
def build_sculpted_gown(name, loc, yaw, mat_gown, mat_gold, length_scale=1.0, sway=0.0):
    """Build a sculpted hanging silk evening gown on a brass hanger."""
    # Brass hanger hook & triangular bar
    cx, cy, top_z = loc
    rot_m = Matrix.Rotation(yaw, 4, "Z")

    def xf(pt):
        return Vector((cx, cy, top_z)) + (rot_m @ Vector(pt))

    # Hanger hook
    hook_pts = [
        xf((0, 0, 0.085)),
        xf((0, 0.015, 0.075)),
        xf((0, 0.015, 0.048)),
        xf((0, 0, 0.032)),
        xf((0, 0, 0.0)),
    ]
    add_tube_along_points(f"{name}_Hook", hook_pts, 0.0045, mat_gold, segs=8)

    # Hanger shoulders
    sh_pts = [
        xf((-0.19, 0.0, -0.055)),
        xf((-0.10, 0.0, -0.015)),
        xf((0.0, 0.0, 0.0)),
        xf((0.10, 0.0, -0.015)),
        xf((0.19, 0.0, -0.055)),
    ]
    add_tube_along_points(f"{name}_Hanger", sh_pts, 0.006, mat_gold, segs=8)

    # Sculpted pleated silk gown mesh (from shoulders z=-0.05 down to hem z=-1.34)
    bm = bmesh.new()
    n_z = 22
    n_seg = 32
    rings = []
    gown_len = 1.28 * length_scale
    for iz in range(n_z):
        t = iz / (n_z - 1)  # 0 at shoulders, 1 at hem
        z = -0.05 - t * gown_len
        # Silhouette: shoulder width -> fitted waist at t=0.28 -> flowing A-line flare at hem
        if t < 0.28:
            u = t / 0.28
            rx = 0.165 - 0.055 * math.sin(u * math.pi * 0.5)
            ry = 0.048 + 0.018 * math.sin(u * math.pi)
        else:
            u = (t - 0.28) / 0.72
            rx = 0.110 + 0.175 * (u ** 1.15)
            ry = 0.058 + 0.115 * (u ** 1.2)
        pleat_amp = 0.004 + 0.024 * (max(0.0, t - 0.22) ** 1.2)
        ring = []
        for s in range(n_seg):
            ang = 2.0 * math.pi * s / n_seg
            pleat = 1.0 + pleat_amp * math.sin(ang * 8.0 + t * 1.4) / max(rx, 0.08)
            lx = rx * math.cos(ang) * pleat + sway * (t ** 1.8)
            ly = ry * math.sin(ang) * pleat
            p = xf((lx, ly, z))
            ring.append(bm.verts.new(p))
        rings.append(ring)

    for k in range(n_z - 1):
        r0, r1 = rings[k], rings[k + 1]
        for s in range(n_seg):
            ns = (s + 1) % n_seg
            bm.faces.new((r0[s], r0[ns], r1[ns], r1[s]))
    bm.faces.new(rings[0])
    bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    make_bmesh_obj(f"{name}_Silk", bm, mat_gown, smooth=True, uv_tile=0.7)

    # Gold satin waist sash band
    waist_z = top_z - 0.05 - 0.28 * gown_len
    add_torus(f"{name}_Sash", (cx, cy, waist_z), 0.112, 0.011, mat_gold, rot=(0, 0, yaw), maj_seg=28, min_seg=10)


def build_wall_sconce(name, loc, yaw, m):
    cx, cy, cz = loc
    rot_m = Matrix.Rotation(yaw, 4, "Z")

    def xf(pt):
        return Vector((cx, cy, cz)) + (rot_m @ Vector(pt))

    # Ornate brass backplate medallion
    add_cyl(f"{name}_Backplate", xf((0, 0.02, 0)), 0.085, 0.028, m["brass"], rot=(math.pi * 0.5, 0, yaw), verts=24)
    add_cyl(f"{name}_BackRim", xf((0, 0.032, 0)), 0.068, 0.016, m["gold"], rot=(math.pi * 0.5, 0, yaw), verts=24)

    # Twin curved sconce arms + frosted shades + warm bulbs
    for side in (-1, 1):
        sx = side * 0.115
        arm_pts = [
            xf((0, 0.035, -0.01)),
            xf((sx * 0.45, 0.12, -0.055)),
            xf((sx * 0.85, 0.16, -0.02)),
            xf((sx, 0.165, 0.045)),
        ]
        add_tube_along_points(f"{name}_Arm_{side}", arm_pts, 0.0085, m["brass"], segs=10)
        cup_pos = xf((sx, 0.165, 0.058))
        add_cyl(f"{name}_Cup_{side}", cup_pos, 0.028, 0.024, m["gold"], verts=18)
        shade_pos = xf((sx, 0.165, 0.125))
        add_cone(f"{name}_Shade_{side}", shade_pos, 0.036, 0.062, 0.125, m["frosted_shade"], verts=20)
        bulb_pos = xf((sx, 0.165, 0.115))
        add_sphere(f"{name}_Bulb_{side}", bulb_pos, 0.026, m["warm_bulb"], segs=14, rings=10, scale=(1, 1, 1.3))


def build_dressup_studio_glb():
    clear_scene()
    m = get_mats()

    # Floor sits at z = -0.08 so the circular podium top is cleanly at z = 0.00
    # (Hostess stands at (0,0,0) facing Unity -Z == Blender +Y!)
    floor_z = -0.08

    # 1. Studio Floor Base & Ornate Crimson Damask Floor Rug
    add_cyl("StudioFloorBase", (0, -0.35, floor_z - 0.025), 3.35, 0.05, m["nero"], verts=48, uv_tile=1.4)
    add_cyl("DamaskRugBase", (0, -0.10, floor_z + 0.006), 2.18, 0.012, m["rug_damask"], verts=56, uv_tile=1.2)
    add_torus("DamaskRugOuterBrass", (0, -0.10, floor_z + 0.013), 2.12, 0.012, m["brass"], maj_seg=64, min_seg=10)
    add_torus("DamaskRugInnerGold", (0, -0.10, floor_z + 0.013), 1.94, 0.008, m["gold"], maj_seg=64, min_seg=10)
    add_torus("DamaskRugMedallionRing", (0, -0.10, floor_z + 0.013), 1.48, 0.007, m["brass"], maj_seg=56, min_seg=10)

    # 2. Circular Stepped Mahogany & Brushed-Brass Turntable Podium (radius 1.15m, height 0.08m, top at z=0.0)
    add_cyl("PodiumLowerMahogany", (0, 0, floor_z + 0.022), 1.15, 0.044, m["mahogany"], verts=64, uv_tile=1.0)
    add_torus("PodiumLowerBrassRim", (0, 0, floor_z + 0.044), 1.145, 0.010, m["brass"], maj_seg=64, min_seg=10)
    # Recessed warm amber LED cove ring
    add_torus("PodiumGlowCove", (0, 0, floor_z + 0.048), 1.075, 0.008, m["amber_glow"], maj_seg=64, min_seg=8)
    # Upper mahogany turntable drum
    add_cyl("PodiumUpperMahogany", (0, 0, floor_z + 0.060), 1.05, 0.036, m["mahogany"], verts=64, uv_tile=1.0)
    # Flush recessed brushed-brass rim ring around velvet top
    add_torus("PodiumTopBrassRing", (0, 0, -0.004), 1.025, 0.014, m["brass"], maj_seg=64, min_seg=12)
    add_torus("PodiumInnerGoldInlay", (0, 0, -0.002), 0.94, 0.005, m["gold"], maj_seg=64, min_seg=8)
    # Dark crimson velvet top disc (top surface right at z = 0.000)
    add_cyl("PodiumVelvetTop", (0, 0, -0.005), 0.995, 0.010, m["velvet"], verts=64, uv_tile=0.9)

    # 3. Curved Pleated Crimson Velvet Backdrop Curtain Wall
    # Behind hostess at Unity z=+1.35..+2.05 => Blender y=-1.35..-2.05
    # Wraps in a lush 178-degree semicircular arc behind (0,0) so camera from +Y sees lush pleated curtains
    curtain_r = 2.05
    curtain_center_y = -0.15  # so at angle=-pi/2 (back center), y = -0.15 - 2.05 = -2.20; let's keep center_y = +0.55 so back center is at y = -1.50!
    curtain_center_y = 0.55
    curtain_h = 3.05
    bm = bmesh.new()
    n_u = 144  # high resolution for crisp sinusoidal pleats
    n_v = 18
    ang_start = -math.pi * 0.98
    ang_end = -math.pi * 0.02
    rings = []
    for iv in range(n_v):
        tv = iv / (n_v - 1)
        z = floor_z + 0.01 + tv * curtain_h
        # Subtle puddle flare at bottom + slight tension gather near top
        puddle = 0.055 * ((1.0 - tv) ** 3.0)
        pleat_depth = 0.078 * (0.72 + 0.28 * math.sin(tv * math.pi * 0.85))
        ring = []
        for iu in range(n_u):
            tu = iu / (n_u - 1)
            ang = ang_start + tu * (ang_end - ang_start)
            pleat = math.sin(tu * 28.0 * 2.0 * math.pi)
            r = curtain_r - puddle + pleat_depth * pleat
            x = r * math.cos(ang)
            y = curtain_center_y + r * math.sin(ang)
            ring.append(bm.verts.new((x, y, z)))
        rings.append(ring)
    for k in range(n_v - 1):
        r0, r1 = rings[k], rings[k + 1]
        for iu in range(n_u - 1):
            bm.faces.new((r0[iu], r0[iu + 1], r1[iu + 1], r1[iu]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    curtain_obj = make_bmesh_obj("VelvetBackdropCurtain", bm, m["velvet"], smooth=True, uv_tile=1.1)
    # Give curtain thickness with Solidify so it never looks paper-thin from any angle
    sol = curtain_obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.025

    # Curved Mahogany & Brass Valance Cornice Header + Recessed Warm Uplight Strip
    val_pts = []
    glow_pts = []
    wain_pts = []
    for i in range(49):
        tu = i / 48.0
        ang = ang_start + tu * (ang_end - ang_start)
        r_val = curtain_r - 0.06
        val_pts.append((r_val * math.cos(ang), curtain_center_y + r_val * math.sin(ang), floor_z + curtain_h + 0.04))
        glow_pts.append(((r_val - 0.04) * math.cos(ang), curtain_center_y + (r_val - 0.04) * math.sin(ang), floor_z + curtain_h - 0.02))
        r_wain = curtain_r + 0.14
        wain_pts.append((r_wain * math.cos(ang), curtain_center_y + r_wain * math.sin(ang), floor_z + 0.18))
    add_tube_along_points("CurtainValanceMahogany", val_pts, 0.085, m["mahogany"], segs=12)
    add_tube_along_points("CurtainValanceBrassTrim", [(p[0], p[1], p[2] - 0.06) for p in val_pts], 0.024, m["brass"], segs=10)
    add_tube_along_points("CurtainHeaderGlow", glow_pts, 0.016, m["amber_glow"], segs=8)
    add_tube_along_points("BackdropBaseboard", wain_pts, 0.16, m["mahogany"], segs=8)

    # Flanking Mahogany Pilaster Columns & Twin Warm Brass Wall Sconces
    for side in (-1, 1):
        px = side * 1.96
        py = -0.58
        yaw_in = side * (-0.52)
        add_box(f"StudioPilaster_{side}", (px, py, floor_z + 1.56), (0.24, 0.24, 3.12), m["mahogany"], rot=(0, 0, yaw_in), bevel=0.014)
        add_box(f"StudioPilasterBrassCap_{side}", (px, py, floor_z + 3.04), (0.29, 0.29, 0.09), m["brass"], rot=(0, 0, yaw_in), bevel=0.008)
        add_box(f"StudioPilasterBrassBase_{side}", (px, py, floor_z + 0.09), (0.29, 0.29, 0.18), m["brass"], rot=(0, 0, yaw_in), bevel=0.008)
        # Sconce mounted on inward-facing side of pilaster
        sconce_x = px - side * 0.11
        sconce_y = py + 0.12
        build_wall_sconce(f"StudioWallSconce_{side}", (sconce_x, sconce_y, floor_z + 2.02), -side * 0.45, m)

    # 4. Illuminated Hollywood-Bulb Vanity Mirror Station (Right-Back: x=+1.38, y=-0.95, angled toward center)
    vx, vy = 1.36, -0.92
    vyaw = -0.58  # angled nicely toward hostess & front camera
    vrot = Matrix.Rotation(vyaw, 4, "Z")

    def vxf(pt):
        return Vector((vx, vy, floor_z)) + (vrot @ Vector(pt))

    # Stepped mahogany vanity counter (width 1.12m, depth 0.46m, height 0.78m)
    add_box("VanityBodyUpper", vxf((0, 0, 0.65)), (1.10, 0.44, 0.22), m["mahogany"], rot=(0, 0, vyaw), bevel=0.010)
    add_box("VanityMarbleTop", vxf((0, 0, 0.775)), (1.16, 0.49, 0.036), m["nero"], rot=(0, 0, vyaw), bevel=0.008)
    add_box("VanityBrassLip", vxf((0, 0, 0.752)), (1.14, 0.47, 0.014), m["brass"], rot=(0, 0, vyaw), bevel=0.003)

    # 3 recessed drawer fronts with brass handles
    for di, dx in enumerate((-0.34, 0.0, 0.34)):
        add_box(f"VanityDrawer_{di}", vxf((dx, 0.222, 0.65)), (0.30, 0.022, 0.15), m["mahogany"], rot=(0, 0, vyaw), bevel=0.004)
        add_cyl(f"VanityPull_{di}", vxf((dx, 0.245, 0.65)), 0.014, 0.024, m["gold"], rot=(math.pi * 0.5, 0, vyaw), verts=14)

    # 4 tapered mahogany legs with brass ferrules
    for lx in (-0.49, 0.49):
        for ly in (-0.17, 0.17):
            add_cone(f"VanityLeg_{lx}_{ly}", vxf((lx, ly, 0.28)), 0.020, 0.034, 0.56, m["mahogany"], verts=16)
            add_cyl(f"VanityFerrule_{lx}_{ly}", vxf((lx, ly, 0.04)), 0.023, 0.08, m["brass"], verts=16)

    # Beveled Mirror Frame + Reflective Silver Mirror + 14 Glowing Warm Hollywood Bulbs
    mirror_z = 1.24
    add_box("VanityMirrorFrame", vxf((0, -0.17, mirror_z)), (1.04, 0.065, 0.88), m["mahogany"], rot=(0, 0, vyaw), bevel=0.012)
    add_box("VanityMirrorBrassBezel", vxf((0, -0.145, mirror_z)), (0.94, 0.032, 0.78), m["brass"], rot=(0, 0, vyaw), bevel=0.006)
    add_box("VanityMirrorGlass", vxf((0, -0.132, mirror_z)), (0.86, 0.012, 0.70), m["mirror"], rot=(0, 0, vyaw), bevel=0.002)

    # Exactly 14 Hollywood bulbs: 4 left + 6 top + 4 right
    bulb_coords = []
    for bz in (0.90, 1.11, 1.32, 1.53):
        bulb_coords.append((-0.47, -0.125, bz))
        bulb_coords.append((0.47, -0.125, bz))
    for bx in (-0.35, -0.21, -0.07, 0.07, 0.21, 0.35):
        bulb_coords.append((bx, -0.125, 1.62))
    for bi, bpt in enumerate(bulb_coords):
        add_cyl(f"VanitySocket_{bi}", vxf((bpt[0], bpt[1] - 0.01, bpt[2])), 0.018, 0.022, m["brass"], rot=(math.pi * 0.5, 0, vyaw), verts=14)
        add_sphere(f"VanityBulb_{bi}", vxf((bpt[0], bpt[1] + 0.018, bpt[2])), 0.026, m["warm_bulb"], segs=14, rings=10)

    # Crystal perfume bottles, lipstick tubes, jewelry tray on vanity tabletop
    table_z = 0.793
    add_box("VanityJewelryTray", vxf((0.02, 0.05, table_z + 0.008)), (0.28, 0.16, 0.016), m["gold"], rot=(0, 0, vyaw + 0.06), bevel=0.004)
    # Perfume bottles (3)
    perfumes = [
        (-0.34, 0.02, 0.095, 0.036, m["perfume_rose"]),
        (-0.24, -0.02, 0.115, 0.030, m["perfume_amber"]),
        (-0.15, 0.04, 0.085, 0.032, m["crystal"]),
    ]
    for pi, (px, py, ph, pr, pmat) in enumerate(perfumes):
        add_cyl(f"PerfumeBottle_{pi}", vxf((px, py, table_z + ph * 0.5)), pr, ph, pmat, verts=8, smooth=False)
        add_cyl(f"PerfumeNeck_{pi}", vxf((px, py, table_z + ph + 0.014)), pr * 0.38, 0.028, m["gold"], verts=14)
        add_sphere(f"PerfumeStopper_{pi}", vxf((px, py, table_z + ph + 0.038)), pr * 0.45, m["crystal"], segs=10, rings=8, smooth=False)

    # Lipstick tubes (3, one open with crimson lipstick bullet)
    for li, (lx, ly, is_open) in enumerate(((0.26, 0.06, False), (0.31, 0.08, True), (0.36, 0.04, False))):
        add_cyl(f"LipstickTube_{li}", vxf((lx, ly, table_z + 0.036)), 0.011, 0.072, m["gold"], verts=16)
        if is_open:
            add_cone(f"LipstickBullet_{li}", vxf((lx, ly, table_z + 0.086)), 0.0085, 0.004, 0.032, m["lipstick_red"], verts=14)

    # Tufted crimson velvet vanity stool tucked in front of vanity
    stool_c = vxf((0.02, 0.46, 0.0))
    add_cyl("VanityStoolCushion", (stool_c.x, stool_c.y, floor_z + 0.44), 0.21, 0.11, m["velvet"], verts=28, uv_tile=0.7)
    add_torus("VanityStoolBrassTrim", (stool_c.x, stool_c.y, floor_z + 0.39), 0.205, 0.012, m["brass"], maj_seg=32, min_seg=10)
    for ang_deg in (45, 135, 225, 315):
        a = math.radians(ang_deg) + vyaw
        lx = stool_c.x + 0.145 * math.cos(a)
        ly = stool_c.y + 0.145 * math.sin(a)
        add_cone(f"StoolLeg_{ang_deg}", (lx, ly, floor_z + 0.195), 0.015, 0.024, 0.39, m["mahogany"], verts=14)
        add_cyl(f"StoolFerrule_{ang_deg}", (lx, ly, floor_z + 0.03), 0.017, 0.06, m["brass"], verts=14)

    # 5. Brushed-Brass Wardrobe Clothing Rack + 5 Sculpted Silk Evening Gowns (Left-Back: x=-1.36, y=-0.92)
    rx, ry = -1.36, -0.92
    ryaw = 0.58
    rrot = Matrix.Rotation(ryaw, 4, "Z")

    def rxf(pt):
        return Vector((rx, ry, floor_z)) + (rrot @ Vector(pt))

    # Weighted mahogany plinth base & brass rails
    add_box("RackPlinthBase", rxf((0, 0, 0.035)), (1.28, 0.44, 0.07), m["mahogany"], rot=(0, 0, ryaw), bevel=0.010)
    add_box("RackPlinthBrassRim", rxf((0, 0, 0.072)), (1.24, 0.40, 0.014), m["brass"], rot=(0, 0, ryaw), bevel=0.004)
    # Vertical brushed-brass uprights & arched top crossbar
    rack_h = 1.78
    for sx in (-0.56, 0.56):
        add_cyl(f"RackPost_{sx}", rxf((sx, 0, 0.07 + rack_h * 0.5)), 0.018, rack_h, m["brass"], verts=18)
        add_cyl(f"RackPostCollar_{sx}", rxf((sx, 0, 0.11)), 0.032, 0.055, m["gold"], verts=18)
        add_sphere(f"RackFinial_{sx}", rxf((sx, 0, 0.07 + rack_h + 0.035)), 0.032, m["gold"], segs=16, rings=12)
    add_cyl("RackTopBar", rxf((0, 0, 0.07 + rack_h)), 0.016, 1.18, m["brass"], rot=(0, math.pi * 0.5, ryaw), verts=18)
    add_cyl("RackLowerTieBar", rxf((0, 0, 0.22)), 0.011, 1.12, m["brass"], rot=(0, math.pi * 0.5, ryaw), verts=14)

    # 5 Sculpted Hanging Silk Evening Gowns (Sapphire, Scarlet, Gold, Emerald, Violet)
    gown_specs = [
        ("Sapphire", -0.40, m["gown_sapphire"], 1.00, -0.015),
        ("Scarlet",  -0.20, m["gown_scarlet"],  0.96,  0.010),
        ("Gold",      0.00, m["gown_gold"],     1.02, -0.008),
        ("Emerald",   0.20, m["gown_emerald"],  0.97,  0.012),
        ("Violet",    0.40, m["gown_violet"],   1.01, -0.010),
    ]
    for gname, gx, gmat, gscale, gsway in gown_specs:
        # Angle each gown slightly so the broad front pleats catch the camera beautifully
        g_loc = rxf((gx, 0.0, 0.07 + rack_h - 0.085))
        build_sculpted_gown(
            f"Gown_{gname}",
            (g_loc.x, g_loc.y, g_loc.z),
            ryaw + 0.35,
            gmat,
            m["gold"],
            length_scale=gscale,
            sway=gsway,
        )

    export_glb(os.path.join(ENV_DIR, "DressUp_Studio.glb"))


# ==============================================================================
# 2. CHANDELIER.GLB — Hero Multi-Tier Crystal Prism Chandelier (~1.8m dia, ~1.1m drop)
# ==============================================================================
def add_crystal_prism(name, loc, length, radius, mat):
    """Faceted 8-sided diamond-cut crystal drop prism."""
    profile = [
        (0.001, 0.0),
        (radius * 0.65, -length * 0.18),
        (radius, -length * 0.58),
        (radius * 0.55, -length * 0.85),
        (0.001, -length),
    ]
    return add_lathe_profile(name, loc, profile, mat, segs=8, smooth=False, uv_tile=0.4)


def add_crystal_bead_swag(name, p0, p1, sag, n_beads, mat_crystal, mat_brass):
    """Catenary chain of faceted crystal beads between p0 and p1."""
    v0, v1 = Vector(p0), Vector(p1)
    bm = bmesh.new()
    for i in range(1, n_beads):
        t = i / n_beads
        pos = v0.lerp(v1, t)
        pos.z -= sag * 4.0 * t * (1.0 - t)
        r = 0.013 + 0.006 * math.sin(t * math.pi)
        # Octahedral crystal bead
        ret = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=r, matrix=Matrix.Translation(pos))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    make_bmesh_obj(name, bm, mat_crystal, smooth=False, uv_tile=0.4)


def build_chandelier_glb():
    clear_scene()
    m = get_mats()

    # Origin (0,0,0) = top ceiling canopy, hanging downward in -Z (Unity -Y)
    # 1. Brushed-Brass Ceiling Rose Canopy (z = 0.00 to -0.075)
    canopy_profile = [
        (0.16, 0.00),
        (0.16, -0.018),
        (0.12, -0.036),
        (0.065, -0.058),
        (0.032, -0.078),
        (0.015, -0.095),
    ]
    add_lathe_profile("ChandelierCeilingRose", (0, 0, 0), canopy_profile, m["brass"], segs=32)

    # 2. Twisted Brass Suspension Chain (z = -0.09 to -0.34)
    for ci in range(7):
        cz = -0.105 - ci * 0.035
        rot = (math.pi * 0.5, 0, (ci % 2) * math.pi * 0.5)
        add_torus(f"ChainLink_{ci}", (0, 0, cz), 0.022, 0.0055, m["brass"], rot=rot, maj_seg=16, min_seg=8)

    # 3. Central Turned Brass & Crystal Baluster Column (z = -0.33 to -0.96)
    stem_profile = [
        (0.025, -0.33),
        (0.055, -0.36),
        (0.032, -0.40),
        (0.075, -0.46),
        (0.095, -0.52),  # Upper tier hub
        (0.068, -0.57),
        (0.034, -0.63),
        (0.048, -0.68),
        (0.115, -0.76),  # Lower tier hub
        (0.125, -0.81),
        (0.088, -0.87),
        (0.052, -0.92),
        (0.028, -0.96),
    ]
    add_lathe_profile("ChandelierCentralStem", (0, 0, 0), stem_profile, m["brass"], segs=32)
    # Crystal decorative urn orbs on central column
    add_sphere("ChandelierUpperCrystalOrb", (0, 0, -0.44), 0.068, m["crystal"], segs=16, rings=10, scale=(1, 1, 0.85), smooth=False)
    add_sphere("ChandelierMidCrystalOrb", (0, 0, -0.66), 0.078, m["crystal"], segs=16, rings=10, scale=(1, 1, 1.15), smooth=False)

    # Decorative filigree brass rings for both tiers
    add_torus("ChandelierOuterRing", (0, 0, -0.78), 0.62, 0.011, m["gold"], maj_seg=48, min_seg=10)
    add_torus("ChandelierInnerRing", (0, 0, -0.53), 0.34, 0.009, m["gold"], maj_seg=36, min_seg=10)

    # 4. Two Concentric Scrolled Brass Tiers (12 outer arms @ r=0.86m, 6 inner arms @ r=0.47m)
    outer_tips = []
    inner_tips = []

    def build_tier(tier_name, n_arms, hub_z, tip_r, tip_z, sag_z, phase=0.0):
        tips = []
        for i in range(n_arms):
            ang = phase + 2.0 * math.pi * i / n_arms
            ca, sa = math.cos(ang), math.sin(ang)
            # S-scrolled curve from central hub outward, dipping down, curving up to candle cup
            arm_pts = []
            for k in range(13):
                t = k / 12.0
                r = 0.08 + (tip_r - 0.08) * (t ** 0.92)
                # Graceful S-scroll dip
                z = hub_z * (1.0 - t) + tip_z * t - sag_z * math.sin(t * math.pi) + 0.035 * math.sin(t * 2.0 * math.pi)
                arm_pts.append((r * ca, r * sa, z))
            add_tube_along_points(
                f"{tier_name}_Arm_{i}",
                arm_pts,
                lambda t: 0.013 * (1.0 - 0.35 * t),
                m["brass"],
                segs=10,
            )
            tx, ty, tz = tip_r * ca, tip_r * sa, tip_z
            tips.append(Vector((tx, ty, tz)))

            # Faceted crystal bobeche saucer
            bob_prof = [
                (0.018, tz - 0.012),
                (0.062, tz + 0.006),
                (0.068, tz + 0.016),
                (0.045, tz + 0.012),
                (0.018, tz + 0.010),
            ]
            add_lathe_profile(f"{tier_name}_Bobeche_{i}", (tx, ty, 0), bob_prof, m["crystal"], segs=12, smooth=False)

            # 3 hanging crystal prism drops around each bobeche
            for pd in range(3):
                pa = ang + pd * (2.0 * math.pi / 3.0)
                px = tx + 0.056 * math.cos(pa)
                py = ty + 0.056 * math.sin(pa)
                add_crystal_prism(f"{tier_name}_Drop_{i}_{pd}", (px, py, tz - 0.002), 0.082, 0.013, m["crystal"])

            # Brass candle cup + ivory candle sleeve + glowing teardrop flame bulb
            add_cyl(f"{tier_name}_Cup_{i}", (tx, ty, tz + 0.022), 0.022, 0.026, m["gold"], verts=16)
            add_cyl(f"{tier_name}_Candle_{i}", (tx, ty, tz + 0.078), 0.014, 0.095, m["candle"], verts=14)
            add_sphere(
                f"{tier_name}_Flame_{i}",
                (tx, ty, tz + 0.148),
                0.019,
                m["warm_bulb"],
                segs=12,
                rings=10,
                scale=(0.82, 0.82, 1.55),
            )
        return tips

    outer_tips = build_tier("Outer", 12, hub_z=-0.78, tip_r=0.86, tip_z=-0.72, sag_z=0.14, phase=0.0)
    inner_tips = build_tier("Inner", 6, hub_z=-0.51, tip_r=0.47, tip_z=-0.46, sag_z=0.09, phase=math.pi / 6.0)

    # 5. Hanging Crystal Bead Swags
    # Outer ring swags (12)
    for i in range(12):
        p0 = outer_tips[i] + Vector((0, 0, -0.01))
        p1 = outer_tips[(i + 1) % 12] + Vector((0, 0, -0.01))
        add_crystal_bead_swag(f"OuterSwag_{i}", p0, p1, sag=0.13, n_beads=9, mat_crystal=m["crystal"], mat_brass=m["brass"])

    # Upper crown swags from top hub (z=-0.35) to 6 inner arms
    for i in range(6):
        ang = math.pi / 6.0 + 2.0 * math.pi * i / 6.0
        p0 = Vector((0.055 * math.cos(ang), 0.055 * math.sin(ang), -0.35))
        p1 = inner_tips[i] + Vector((0, 0, -0.005))
        add_crystal_bead_swag(f"CrownSwag_{i}", p0, p1, sag=0.09, n_beads=8, mat_crystal=m["crystal"], mat_brass=m["brass"])

    # Diagonal swags from inner arms down to outer arms (6 pairs)
    for i in range(6):
        p0 = inner_tips[i] + Vector((0, 0, -0.015))
        p1 = outer_tips[(i * 2) % 12] + Vector((0, 0, -0.015))
        p2 = outer_tips[(i * 2 + 1) % 12] + Vector((0, 0, -0.015))
        add_crystal_bead_swag(f"MidSwagA_{i}", p0, p1, sag=0.11, n_beads=9, mat_crystal=m["crystal"], mat_brass=m["brass"])
        add_crystal_bead_swag(f"MidSwagB_{i}", p0, p2, sag=0.11, n_beads=9, mat_crystal=m["crystal"], mat_brass=m["brass"])

    # Lower basket swags from outer arms inward to bottom finial collar
    for i in range(12):
        ang = 2.0 * math.pi * i / 12.0
        p0 = outer_tips[i] + Vector((0, 0, -0.02))
        p1 = Vector((0.05 * math.cos(ang), 0.05 * math.sin(ang), -0.94))
        add_crystal_bead_swag(f"BasketSwag_{i}", p0, p1, sag=0.12, n_beads=10, mat_crystal=m["crystal"], mat_brass=m["brass"])

    # 6. Large Faceted Bottom Crystal Finial (z = -0.95 to -1.14)
    add_cyl("FinialBrassCap", (0, 0, -0.955), 0.036, 0.024, m["gold"], verts=18)
    add_crystal_prism("BottomCrystalFinial", (0, 0, -0.962), 0.175, 0.068, m["crystal"])

    export_glb(os.path.join(FURN_DIR, "Chandelier.glb"))


# ==============================================================================
# 3. PROP_DISCOBALL.GLB — Real Faceted Mirror-Tile 3D Disco Ball (r = 0.55m)
# ==============================================================================
def build_disco_ball_glb():
    clear_scene()
    m = get_mats()

    R = 0.55
    # 1. Dark Matte Core Sphere (grout backdrop behind mirror tiles)
    add_sphere("DiscoCoreSphere", (0, 0, 0), R - 0.012, m["dark_core"], segs=32, rings=20)

    # 2. 12 Latitude Rings x 24 Longitude Segments of Individually Beveled/Slightly Tilted Silver-Mirror Square Tiles
    n_lat = 12
    n_lon = 24
    bm = bmesh.new()

    lat_min = -math.radians(78.0)
    lat_max = math.radians(78.0)
    d_lat = (lat_max - lat_min) / n_lat
    d_lon = (2.0 * math.pi) / n_lon

    for ilat in range(n_lat):
        phi = lat_min + (ilat + 0.5) * d_lat
        cphi = math.cos(phi)
        sphi = math.sin(phi)
        # Tile height along latitude, width along longitude scaled by cos(phi)
        tile_h = R * d_lat * 0.88
        tile_w = max(0.022, R * cphi * d_lon * 0.88)
        tile_thick = 0.011
        bevel_inset = 0.0035

        for ilon in range(n_lon):
            theta = (ilon + 0.5 * (ilat % 2)) * d_lon
            normal = Vector((cphi * math.cos(theta), cphi * math.sin(theta), sphi)).normalized()
            east = Vector((-math.sin(theta), math.cos(theta), 0.0)).normalized()
            north = normal.cross(east).normalized()

            # Deterministic subtle micro-tilt (±1.8 deg) for authentic disco sparkle glints
            hash_val = math.sin(ilat * 19.37 + ilon * 47.13)
            tilt_e = hash_val * 0.032
            tilt_n = math.cos(ilat * 31.11 + ilon * 13.7) * 0.032
            n_tilted = (normal + east * tilt_e + north * tilt_n).normalized()
            e_tilted = (east - n_tilted * east.dot(n_tilted)).normalized()
            no_tilted = n_tilted.cross(e_tilted).normalized()

            center = normal * (R - 0.004)
            hw, hh = tile_w * 0.5, tile_h * 0.5
            hw_top, hh_top = max(0.005, hw - bevel_inset), max(0.005, hh - bevel_inset)

            # Back 4 verts (embedded in core) + front 4 slightly beveled verts
            b_corners = [
                center - e_tilted * hw - no_tilted * hh,
                center + e_tilted * hw - no_tilted * hh,
                center + e_tilted * hw + no_tilted * hh,
                center - e_tilted * hw + no_tilted * hh,
            ]
            f_corners = [
                center + n_tilted * tile_thick - e_tilted * hw_top - no_tilted * hh_top,
                center + n_tilted * tile_thick + e_tilted * hw_top - no_tilted * hh_top,
                center + n_tilted * tile_thick + e_tilted * hw_top + no_tilted * hh_top,
                center + n_tilted * tile_thick - e_tilted * hw_top + no_tilted * hh_top,
            ]
            bv = [bm.verts.new(p) for p in b_corners]
            fv = [bm.verts.new(p) for p in f_corners]
            # Front mirror face + 4 beveled side chamfers
            bm.faces.new((fv[0], fv[1], fv[2], fv[3]))
            for k in range(4):
                nk = (k + 1) % 4
                bm.faces.new((bv[k], bv[nk], fv[nk], fv[k]))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    make_bmesh_obj("DiscoMirrorTiles", bm, m["mirror"], smooth=False, uv_tile=0.5)

    # 3. Polar Brushed-Brass Caps + Suspension Rod & Ceiling Motor Cylinder at Top
    add_cyl("DiscoBottomPoleCap", (0, 0, -R + 0.015), 0.115, 0.022, m["brass"], verts=24)
    add_cyl("DiscoTopPoleCap", (0, 0, R - 0.012), 0.12, 0.028, m["brass"], verts=24)
    add_torus("DiscoTopEyeRing", (0, 0, R + 0.025), 0.028, 0.007, m["gold"], rot=(math.pi * 0.5, 0, 0), maj_seg=20, min_seg=8)
    # Vertical suspension shaft
    add_cyl("DiscoSuspensionRod", (0, 0, R + 0.145), 0.018, 0.24, m["brass"], verts=20)
    # Brushed-brass ceiling motor housing cylinder
    add_cyl("DiscoMotorBody", (0, 0, R + 0.31), 0.125, 0.13, m["brass"], verts=32)
    add_torus("DiscoMotorTrimRing", (0, 0, R + 0.255), 0.126, 0.009, m["gold"], maj_seg=32, min_seg=10)
    add_cyl("DiscoMotorMountPlate", (0, 0, R + 0.382), 0.165, 0.022, m["brass"], verts=32)

    export_glb(os.path.join(PROPS_DIR, "Prop_DiscoBall.glb"))


# ==============================================================================
# 4. PROP_TROPHYCASE.GLB — Illuminated Mahogany & Brushed-Brass Trophy Cabinet
# ==============================================================================
def build_trophy_chalice(name, loc, scale, m):
    """Sculpted golden championship chalice with twin scrolled handles on mahogany plinth."""
    cx, cy, cz = loc
    s = scale
    # Stepped mahogany plinth + brass plaque
    add_box(f"{name}_Plinth", (cx, cy, cz + 0.032 * s), (0.14 * s, 0.14 * s, 0.064 * s), m["mahogany"], bevel=0.004 * s)
    add_box(f"{name}_Plaque", (cx, cy + 0.071 * s, cz + 0.032 * s), (0.085 * s, 0.006 * s, 0.034 * s), m["gold"], bevel=0.001)

    # Lathe-turned gold chalice body
    chalice_prof = [
        (0.052 * s, 0.064 * s),
        (0.056 * s, 0.076 * s),
        (0.024 * s, 0.095 * s),
        (0.016 * s, 0.135 * s),
        (0.026 * s, 0.160 * s),
        (0.018 * s, 0.180 * s),
        (0.055 * s, 0.215 * s),
        (0.082 * s, 0.275 * s),
        (0.092 * s, 0.335 * s),
        (0.084 * s, 0.340 * s),
        (0.068 * s, 0.275 * s),
        (0.010 * s, 0.215 * s),
    ]
    add_lathe_profile(f"{name}_Cup", (cx, cy, cz), chalice_prof, m["gold"], segs=24)

    # Twin scrolled handles
    for side in (-1, 1):
        h_pts = [
            (cx + side * 0.084 * s, cy, cz + 0.315 * s),
            (cx + side * 0.132 * s, cy, cz + 0.310 * s),
            (cx + side * 0.138 * s, cy, cz + 0.255 * s),
            (cx + side * 0.105 * s, cy, cz + 0.215 * s),
            (cx + side * 0.048 * s, cy, cz + 0.205 * s),
        ]
        add_tube_along_points(f"{name}_Handle_{side}", h_pts, 0.0085 * s, m["gold"], segs=8)


def build_league_crown(name, loc, scale, m):
    """Sculpted golden Cabaret League Crown on a velvet cushion riser."""
    cx, cy, cz = loc
    s = scale
    # Velvet cushion riser
    add_cyl(f"{name}_RiserBase", (cx, cy, cz + 0.022 * s), 0.125 * s, 0.044 * s, m["mahogany"], verts=24)
    add_sphere(f"{name}_VelvetCushion", (cx, cy, cz + 0.056 * s), 0.105 * s, m["velvet"], segs=20, rings=12, scale=(1, 1, 0.42))

    # Crown base circlet
    crown_z = cz + 0.075 * s
    add_torus(f"{name}_BandLower", (cx, cy, crown_z), 0.092 * s, 0.012 * s, m["gold"], maj_seg=32, min_seg=10)
    add_cyl(f"{name}_BandWall", (cx, cy, crown_z + 0.026 * s), 0.092 * s, 0.045 * s, m["gold"], verts=28)
    add_torus(f"{name}_BandUpper", (cx, cy, crown_z + 0.048 * s), 0.095 * s, 0.009 * s, m["gold"], maj_seg=32, min_seg=10)
    # Inner velvet cap liner
    add_sphere(f"{name}_CapLiner", (cx, cy, crown_z + 0.055 * s), 0.084 * s, m["velvet_deep"], segs=18, rings=10, scale=(1, 1, 0.72))

    # 8 golden spires with sparkling crystal finial pearls
    for i in range(8):
        ang = 2.0 * math.pi * i / 8.0
        sx = cx + 0.094 * s * math.cos(ang)
        sy = cy + 0.094 * s * math.sin(ang)
        spire_h = (0.082 if i % 2 == 0 else 0.058) * s
        add_cone(f"{name}_Spire_{i}", (sx, sy, crown_z + 0.048 * s + spire_h * 0.5), 0.022 * s, 0.005 * s, spire_h, m["gold"], verts=8, smooth=False)
        add_sphere(f"{name}_Pearl_{i}", (sx, sy, crown_z + 0.052 * s + spire_h), 0.013 * s, m["crystal"], segs=10, rings=8, smooth=False)

    # Top royal finial orb
    add_sphere(f"{name}_TopOrb", (cx, cy, crown_z + 0.132 * s), 0.022 * s, m["gold"], segs=14, rings=10)


def build_starburst_trophy(name, loc, scale, m):
    """Sleek Art-Deco golden starburst column trophy."""
    cx, cy, cz = loc
    s = scale
    add_box(f"{name}_Plinth", (cx, cy, cz + 0.032 * s), (0.11 * s, 0.11 * s, 0.064 * s), m["nero"], bevel=0.004 * s)
    add_cone(f"{name}_Column", (cx, cy, cz + 0.165 * s), 0.036 * s, 0.016 * s, 0.21 * s, m["gold"], verts=12, smooth=False)
    add_torus(f"{name}_Halo", (cx, cy, cz + 0.295 * s), 0.068 * s, 0.009 * s, m["gold"], rot=(math.pi * 0.5, 0, 0), maj_seg=24, min_seg=8)
    add_sphere(f"{name}_StarCore", (cx, cy, cz + 0.295 * s), 0.032 * s, m["crystal"], segs=10, rings=8, smooth=False)


def build_trophy_case_glb():
    clear_scene()
    m = get_mats()

    # ~1.30m wide, 2.00m tall, 0.55m deep, resting on floor z = 0.0, front facing +Y (Unity -Z)
    W, D, H = 1.30, 0.55, 2.00
    base_h = 0.52

    # 1. Stepped Mahogany Base Cabinet with Brass Trim
    add_box("TrophyKickPlinth", (0, 0, 0.04), (W + 0.04, D + 0.04, 0.08), m["mahogany"], bevel=0.006)
    add_box("TrophyKickBrass", (0, 0, 0.082), (W + 0.05, D + 0.05, 0.016), m["brass"], bevel=0.003)
    add_box("TrophyBaseCabinet", (0, 0, 0.295), (W, D, 0.41), m["mahogany"], bevel=0.010)
    add_box("TrophyBaseLedge", (0, 0, base_h), (W + 0.05, D + 0.05, 0.044), m["mahogany"], bevel=0.008)
    add_box("TrophyBaseBrassTrim", (0, 0, base_h - 0.026), (W + 0.03, D + 0.03, 0.014), m["brass"], bevel=0.003)

    # Twin recessed base doors with brass frames & ring pulls
    for side in (-1, 1):
        dx = side * 0.30
        add_box(f"BaseDoorPanel_{side}", (dx, D * 0.5 + 0.008, 0.295), (0.54, 0.022, 0.32), m["mahogany"], bevel=0.004)
        add_box(f"BaseDoorBrass_{side}", (dx, D * 0.5 + 0.016, 0.295), (0.48, 0.012, 0.26), m["brass"], bevel=0.002)
        add_box(f"BaseDoorInset_{side}", (dx, D * 0.5 + 0.020, 0.295), (0.44, 0.012, 0.22), m["mahogany"], bevel=0.003)
        add_torus(f"BaseDoorHandle_{side}", (side * 0.08, D * 0.5 + 0.034, 0.31), 0.022, 0.005, m["gold"], rot=(math.pi * 0.5, 0, 0), maj_seg=18, min_seg=8)

    # 2. Upper Showcase Frame, Corner Pilasters, Velvet Back Panel & Crown Cornice
    case_bot = base_h + 0.022
    case_top = H - 0.12
    case_h = case_top - case_bot
    case_mid_z = (case_bot + case_top) * 0.5

    # Back structural panel + plush crimson velvet interior lining
    add_box("TrophyBackWall", (0, -D * 0.5 + 0.025, case_mid_z), (W, 0.05, case_h), m["mahogany"], bevel=0.006)
    add_box("TrophyVelvetBacking", (0, -D * 0.5 + 0.056, case_mid_z), (W - 0.14, 0.016, case_h - 0.04), m["velvet"], bevel=0.002)

    # 4 corner mahogany & brass pilasters
    for sx in (-1, 1):
        for sy in (-1, 1):
            px = sx * (W * 0.5 - 0.045)
            py = sy * (D * 0.5 - 0.045)
            add_box(f"CasePilaster_{sx}_{sy}", (px, py, case_mid_z), (0.09, 0.09, case_h), m["mahogany"], bevel=0.008)
            add_box(f"CasePilasterBrass_{sx}_{sy}", (px, py + sy * 0.046, case_mid_z), (0.026, 0.010, case_h - 0.06), m["brass"], bevel=0.002)

    # Warm backlit amber LED strips tucked inside front pilasters & top soffit
    for sx in (-1, 1):
        add_box(f"CaseLEDStrip_{sx}", (sx * (W * 0.5 - 0.095), D * 0.5 - 0.085, case_mid_z), (0.018, 0.018, case_h - 0.08), m["amber_glow"], bevel=0.002)
    add_box("CaseTopBacklight", (0, 0.0, case_top - 0.014), (W - 0.22, D - 0.22, 0.024), m["amber_glow"], bevel=0.004)

    # Stepped Crown Cornice Molding (z = 1.88..2.00)
    add_box("TrophyCrownLower", (0, 0, H - 0.095), (W + 0.04, D + 0.04, 0.06), m["mahogany"], bevel=0.008)
    add_box("TrophyCrownBrassFrieze", (0, 0, H - 0.062), (W + 0.06, D + 0.06, 0.018), m["brass"], bevel=0.004)
    add_box("TrophyCrownTop", (0, 0, H - 0.028), (W + 0.10, D + 0.10, 0.056), m["mahogany"], bevel=0.010)
    add_box("TrophyHeaderPlaque", (0, D * 0.5 + 0.032, H - 0.092), (0.42, 0.012, 0.044), m["gold"], bevel=0.003)

    # 3. Three Glass Shelves with Brass Support Pins
    shelf_zs = (0.90, 1.24, 1.56)
    for si, sz in enumerate(shelf_zs):
        add_box(f"GlassShelf_{si}", (0, 0.01, sz), (W - 0.18, D - 0.14, 0.014), m["glass_shelf"], bevel=0.002)
        for sx in (-1, 1):
            for sy in (-0.14, 0.14):
                add_cyl(f"ShelfPin_{si}_{sx}_{sy}", (sx * (W * 0.5 - 0.095), sy, sz - 0.012), 0.009, 0.018, m["brass"], verts=10)

    # 4. Sculpted Golden League Crowns & Championship Chalice Trophies Inside
    # Bottom deck (z = case_bot = 0.542): Grand Center Championship Chalice + side accent cups
    build_trophy_chalice("GrandChampChalice", (0.0, -0.01, case_bot), scale=0.95, m=m)
    build_starburst_trophy("SideStarTrophyL", (-0.38, 0.0, case_bot), scale=0.90, m=m)
    build_starburst_trophy("SideStarTrophyR", (0.38, 0.0, case_bot), scale=0.90, m=m)

    # Shelf 1 (z = 0.907): Hero Golden Cabaret League Crown
    build_league_crown("HeroLeagueCrown", (0.0, 0.0, shelf_zs[0] + 0.007), scale=1.12, m=m)

    # Shelf 2 (z = 1.247): Twin Golden Championship Chalices
    build_trophy_chalice("LeagueChaliceL", (-0.28, 0.0, shelf_zs[1] + 0.007), scale=0.78, m=m)
    build_trophy_chalice("LeagueChaliceR", (0.28, 0.0, shelf_zs[1] + 0.007), scale=0.78, m=m)

    # Shelf 3 (z = 1.567): Supreme Platinum League Crown
    build_league_crown("SupremeCrownTop", (0.0, 0.0, shelf_zs[2] + 0.007), scale=1.00, m=m)

    # 5. Translucent Glass Enclosure Panels (Front Double Doors + Left/Right Side Glass)
    # Center brass mullion stile & door handles
    add_box("FrontGlassMullion", (0, D * 0.5 - 0.025, case_mid_z), (0.028, 0.024, case_h - 0.04), m["brass"], bevel=0.003)
    for side in (-1, 1):
        add_box(f"FrontGlassDoor_{side}", (side * 0.285, D * 0.5 - 0.028, case_mid_z), (0.54, 0.010, case_h - 0.06), m["glass_panel"], bevel=0.001)
        add_cyl(f"GlassDoorHandle_{side}", (side * 0.045, D * 0.5 - 0.002, 1.18), 0.008, 0.14, m["gold"], verts=12)
        add_box(f"SideGlassPanel_{side}", (side * (W * 0.5 - 0.032), 0.0, case_mid_z), (0.010, D - 0.16, case_h - 0.06), m["glass_panel"], bevel=0.001)

    export_glb(os.path.join(PROPS_DIR, "Prop_TrophyCase.glb"))


# ==============================================================================
# 5. PROP_GIFTBOX.GLB — Luxury Burgundy-Velvet Gift Box with Satin Gold Ribbon & Bow
# ==============================================================================
def add_sculpted_bow_loop(name, origin, yaw, length, height, width, tilt_up, mat):
    """Build a sculpted satin ribbon bow loop using a smooth parametric bmesh ribbon strip."""
    bm = bmesh.new()
    n_u = 28
    rot_m = Matrix.Rotation(yaw, 4, "Z")
    thick = 0.0035
    rings = []
    for i in range(n_u):
        t = i / (n_u - 1)  # 0..1 around loop from knot -> out -> arch -> back to knot
        ang = t * 2.0 * math.pi
        # Tear-drop / ribbon-loop curve in local XZ
        r_out = length * (0.5 - 0.5 * math.cos(ang))
        z_arch = height * math.sin(ang * 0.5) * (0.45 + 0.55 * math.sin(ang * 0.5)) + r_out * tilt_up
        # Pinch ribbon width tight at the knot (t=0,1), full & plush at outer bend (t=0.5)
        w = width * (0.28 + 0.72 * math.sin(t * math.pi))
        c = Vector((r_out, 0.0, z_arch))
        # Local normal for slight thickness
        # Tangent approx
        t_next = min(1.0, t + 0.02)
        ang2 = t_next * 2.0 * math.pi
        c2 = Vector((
            length * (0.5 - 0.5 * math.cos(ang2)),
            0.0,
            height * math.sin(ang2 * 0.5) * (0.45 + 0.55 * math.sin(ang2 * 0.5)) + length * (0.5 - 0.5 * math.cos(ang2)) * tilt_up,
        ))
        tang = (c2 - c)
        if tang.length < 1e-6:
            tang = Vector((1, 0, 0))
        else:
            tang.normalize()
        side = Vector((0, 1, 0))
        nrm = side.cross(tang).normalized()
        # 4-vertex thin rectangular cross-section
        pts_local = [
            c - side * (w * 0.5) - nrm * (thick * 0.5),
            c + side * (w * 0.5) - nrm * (thick * 0.5),
            c + side * (w * 0.5) + nrm * (thick * 0.5),
            c - side * (w * 0.5) + nrm * (thick * 0.5),
        ]
        ring = [bm.verts.new(Vector(origin) + (rot_m @ p)) for p in pts_local]
        rings.append(ring)

    for k in range(n_u - 1):
        r0, r1 = rings[k], rings[k + 1]
        for s in range(4):
            ns = (s + 1) % 4
            bm.faces.new((r0[s], r0[ns], r1[ns], r1[s]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_bmesh_obj(name, bm, mat, smooth=True, uv_tile=0.35)


def add_bow_tail(name, origin, yaw, length, width, mat):
    """Draped satin ribbon tail with swallowtail V-notch."""
    bm = bmesh.new()
    rot_m = Matrix.Rotation(yaw, 4, "Z")
    n_u = 14
    thick = 0.003
    rings = []
    for i in range(n_u):
        t = i / (n_u - 1)
        x = t * length
        y = 0.012 * math.sin(t * math.pi * 1.5)
        z = 0.010 * math.sin(t * math.pi) - 0.014 * (t ** 2)
        w = width * (0.45 + 0.55 * t)
        c = Vector((x, y, z))
        pts = [
            c + Vector((0, -w * 0.5, -thick * 0.5)),
            c + Vector((0,  w * 0.5, -thick * 0.5)),
            c + Vector((0,  w * 0.5,  thick * 0.5)),
            c + Vector((0, -w * 0.5,  thick * 0.5)),
        ]
        rings.append([bm.verts.new(Vector(origin) + (rot_m @ p)) for p in pts])
    for k in range(n_u - 1):
        r0, r1 = rings[k], rings[k + 1]
        for s in range(4):
            ns = (s + 1) % 4
            bm.faces.new((r0[s], r0[ns], r1[ns], r1[s]))
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return make_bmesh_obj(name, bm, mat, smooth=True, uv_tile=0.35)


def build_gift_box_glb():
    clear_scene()
    m = get_mats()

    # 0.28m luxury square burgundy-velvet gift box resting cleanly on z = 0.0
    box_w = 0.28
    body_h = 0.215
    lid_w = 0.294
    lid_h = 0.056
    lid_top = body_h + 0.045  # 0.260m total box height

    # 1. Burgundy-Velvet Box Body & Overhanging Lid
    add_box("GiftBoxBody", (0, 0, body_h * 0.5), (box_w, box_w, body_h), m["velvet_deep"], bevel=0.008, uv_tile=0.5)
    add_box("GiftBoxLid", (0, 0, lid_top - lid_h * 0.5), (lid_w, lid_w, lid_h), m["velvet"], bevel=0.008, uv_tile=0.5)
    # Subtle recessed gold-foil rim line beneath lid overhang
    add_box("GiftBoxGoldRim", (0, 0, lid_top - lid_h - 0.003), (box_w + 0.006, box_w + 0.006, 0.006), m["gold"], bevel=0.001)

    # 2. Crossed Satin Gold Ribbons wrapping body & lid cleanly
    rib_w = 0.038
    rib_t = 0.005
    # Body wrap bands (X and Y axes)
    add_box("RibbonBodyX", (0, 0, body_h * 0.5), (box_w + rib_t * 2, rib_w, body_h + 0.002), m["satin_gold"], bevel=0.002, uv_tile=0.4)
    add_box("RibbonBodyY", (0, 0, body_h * 0.5), (rib_w, box_w + rib_t * 2, body_h + 0.002), m["satin_gold"], bevel=0.002, uv_tile=0.4)
    # Lid wrap bands (slightly wider to hug overhanging lid)
    add_box("RibbonLidX", (0, 0, lid_top - lid_h * 0.5 + 0.002), (lid_w + rib_t * 2, rib_w, lid_h + 0.006), m["satin_gold"], bevel=0.002, uv_tile=0.4)
    add_box("RibbonLidY", (0, 0, lid_top - lid_h * 0.5 + 0.002), (rib_w, lid_w + rib_t * 2, lid_h + 0.006), m["satin_gold"], bevel=0.002, uv_tile=0.4)

    # 3. Multi-Loop Sculpted Satin Gold Top Bow
    bow_origin = (0.0, 0.0, lid_top + 0.007)
    # Central pinched knot cushion
    add_sphere("BowCenterKnot", (0, 0, lid_top + 0.018), 0.024, m["satin_gold"], segs=18, rings=12, scale=(1.15, 0.92, 0.78))

    # 4 lush primary outer loops
    for i, ang_deg in enumerate((22, 112, 202, 292)):
        add_sculpted_bow_loop(
            f"BowOuterLoop_{i}",
            bow_origin,
            math.radians(ang_deg),
            length=0.095,
            height=0.056,
            width=0.036,
            tilt_up=0.08,
            mat=m["satin_gold"],
        )

    # 4 layered upper inner loops for rich couture fullness
    for i, ang_deg in enumerate((67, 157, 247, 337)):
        add_sculpted_bow_loop(
            f"BowInnerLoop_{i}",
            (0.0, 0.0, lid_top + 0.016),
            math.radians(ang_deg),
            length=0.068,
            height=0.058,
            width=0.028,
            tilt_up=0.22,
            mat=m["satin_gold"],
        )

    # 2 gracefully draped satin ribbon tails
    add_bow_tail("BowTail_1", (0.0, 0.0, lid_top + 0.008), math.radians(-38), length=0.125, width=0.032, mat=m["satin_gold"])
    add_bow_tail("BowTail_2", (0.0, 0.0, lid_top + 0.008), math.radians(-128), length=0.118, width=0.032, mat=m["satin_gold"])

    export_glb(os.path.join(PROPS_DIR, "Prop_GiftBox.glb"))


if __name__ == "__main__":
    build_dressup_studio_glb()
    build_chandelier_glb()
    build_disco_ball_glb()
    build_trophy_case_glb()
    build_gift_box_glb()
    print("=== ALL 5 HERO SETS EXPORTED SUCCESSFULLY ===")
