import math
import os
import random
import bpy
import bmesh
from mathutils import Vector
import numpy as np

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\aa239b22-2a7d-460e-a73d-63287a4c7942"
SCRATCH_DIR = os.path.join(OUT_DIR, "scratch")
TEX_DIR = os.path.join(SCRATCH_DIR, "textures_6booth")
os.makedirs(TEX_DIR, exist_ok=True)

BLEND_PATH = os.path.join(SCRATCH_DIR, "club_6booth_starter.blend")
GLB_PATH = os.path.join(SCRATCH_DIR, "club_6booth_starter.glb")
RENDER_PATH = os.path.join(OUT_DIR, "blender_6booth_starter_render.png")


def save_np_image(name, arr_rgba):
    h, w, _ = arr_rgba.shape
    img = bpy.data.images.new(name, width=w, height=h, alpha=True)
    flat = np.clip(arr_rgba, 0.0, 1.0).astype(np.float32)
    img.pixels.foreach_set(flat.ravel())
    path = os.path.join(TEX_DIR, f"{name}.png")
    img.filepath_raw = path
    img.file_format = 'PNG'
    img.save()
    img.pack()
    return img


def generate_textures():
    rng = np.random.default_rng(606)

    # 1. Deep crimson-burgundy damask oval/medallion carpet (1024x1024)
    w, h = 1024, 1024
    y_idx, x_idx = np.mgrid[0:h, 0:w]
    u = (x_idx / w) * 2.0 * math.pi * 14.0
    v = (y_idx / h) * 2.0 * math.pi * 14.0
    ring = np.abs(np.sin(u) * np.sin(v))
    oval = np.exp(-((np.cos(u) ** 2 + np.cos(v) ** 2) * 2.4))
    pile = (rng.random((h, w)) - 0.5) * 0.025
    cr = np.clip(0.14 + 0.22 * ring + 0.14 * oval + pile, 0.04, 0.62)
    cg = np.clip(0.018 + 0.028 * ring + 0.022 * oval + pile * 0.3, 0.01, 0.24)
    cb = np.clip(0.026 + 0.032 * ring + 0.026 * oval + pile * 0.3, 0.01, 0.26)
    crimson_carpet = save_np_image("crimson_carpet", np.stack([cr, cg, cb, np.ones_like(cr)], axis=-1))

    # 2. Fine dark walnut wood (512x512)
    w2, h2 = 512, 512
    y2, x2 = np.mgrid[0:h2, 0:w2]
    wg = (
        np.sin((y2 + 4.0 * np.sin(x2 * 0.04)) * 0.55) * 0.022
        + np.sin(y2 * 0.22) * 0.014
        + (rng.random((h2, w2)) - 0.5) * 0.015
    )
    wr = np.clip(0.20 + wg, 0.04, 0.55)
    wg_c = np.clip(0.10 + wg * 0.60, 0.02, 0.40)
    wb = np.clip(0.055 + wg * 0.35, 0.01, 0.30)
    walnut_tex = save_np_image("walnut_wood", np.stack([wr, wg_c, wb, np.ones_like(wr)], axis=-1))

    # 3. Cream-ivory silk wall panel with subtle weave (512x512)
    weave_w = (np.sin(x2 * 1.1) * np.sin(y2 * 1.1)) * 0.008 + (rng.random((h2, w2)) - 0.5) * 0.015
    pr = np.clip(0.84 + weave_w, 0.65, 0.96)
    pg = np.clip(0.77 + weave_w, 0.58, 0.92)
    pb = np.clip(0.64 + weave_w, 0.48, 0.85)
    cream_silk = save_np_image("cream_silk", np.stack([pr, pg, pb, np.ones_like(pr)], axis=-1))

    # 4. Deep burgundy velvet (512x512)
    weave = (np.sin(x2 * 1.4) * np.sin(y2 * 1.4)) * 0.012 + (rng.random((h2, w2)) - 0.5) * 0.025
    vr = np.clip(0.26 + weave, 0.05, 0.60)
    vg = np.clip(0.045 + weave * 0.30, 0.01, 0.25)
    vb = np.clip(0.068 + weave * 0.35, 0.02, 0.30)
    velvet_tex = save_np_image("burgundy_velvet", np.stack([vr, vg, vb, np.ones_like(vr)], axis=-1))

    # 5. Warm cream-gold circular plinth carpet (512x512)
    pile2 = (rng.random((h2, w2)) - 0.5) * 0.025
    gr = np.clip(0.56 + pile2, 0.30, 0.80)
    gg = np.clip(0.45 + pile2 * 0.8, 0.22, 0.70)
    gb = np.clip(0.25 + pile2 * 0.5, 0.12, 0.45)
    gold_carpet = save_np_image("gold_carpet", np.stack([gr, gg, gb, np.ones_like(gr)], axis=-1))

    # 6. Nero Marquina dark marble (512x512)
    vein1 = np.abs(np.sin(x2 * 0.022 + y2 * 0.018 + 2.5 * np.sin(x2 * 0.015 - y2 * 0.02)))
    vein = np.power(np.clip(1.0 - vein1 * 4.5, 0.0, 1.0), 3.0)
    mr = np.clip(0.055 + 0.44 * vein, 0.02, 0.85)
    mg = np.clip(0.055 + 0.38 * vein, 0.02, 0.80)
    mb = np.clip(0.060 + 0.26 * vein, 0.02, 0.70)
    marble_tex = save_np_image("nero_marble", np.stack([mr, mg, mb, np.ones_like(mr)], axis=-1))

    # 7. Open-cage bronze lattice over glowing amber core texture (256x256)
    w3, h3 = 256, 256
    y3, x3 = np.mgrid[0:h3, 0:w3]
    cell = 16
    lead = ((x3 % cell) < 3) | ((y3 % cell) < 3)
    col = np.zeros((h3, w3, 3))
    col[:, :] = [1.0, 0.72, 0.30]
    col[lead] = [0.08, 0.05, 0.02]
    filigree_tex = save_np_image("filigree_globe", np.concatenate([col, np.ones((h3, w3, 1))], axis=-1))

    return {
        "crimson_carpet": crimson_carpet,
        "walnut": walnut_tex,
        "cream_silk": cream_silk,
        "velvet": velvet_tex,
        "gold_carpet": gold_carpet,
        "marble": marble_tex,
        "filigree": filigree_tex,
    }


def make_mat(name, base_color=(0.5, 0.5, 0.5, 1.0), roughness=0.5, metallic=0.0,
             tex=None, tex_scale=(1.0, 1.0), emission_color=None, emission_strength=0.0,
             bump_strength=0.0, sheen=0.0, transmission=0.0, coat=0.0):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Base Color"].default_value = base_color
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if sheen > 0.0 and "Sheen Weight" in bsdf.inputs:
        bsdf.inputs["Sheen Weight"].default_value = sheen
        if "Sheen Roughness" in bsdf.inputs:
            bsdf.inputs["Sheen Roughness"].default_value = 0.35
    if transmission > 0.0 and "Transmission Weight" in bsdf.inputs:
        bsdf.inputs["Transmission Weight"].default_value = transmission
    if coat > 0.0 and "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat
    if emission_color is not None and emission_strength > 0.0:
        bsdf.inputs["Emission Color"].default_value = emission_color
        bsdf.inputs["Emission Strength"].default_value = emission_strength
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    if tex is not None:
        tex_coord = nt.nodes.new("ShaderNodeTexCoord")
        mapping = nt.nodes.new("ShaderNodeMapping")
        mapping.inputs["Scale"].default_value = (tex_scale[0], tex_scale[1], 1.0)
        img_node = nt.nodes.new("ShaderNodeTexImage")
        img_node.image = tex
        nt.links.new(tex_coord.outputs["UV"], mapping.inputs["Vector"])
        nt.links.new(mapping.outputs["Vector"], img_node.inputs["Vector"])
        nt.links.new(img_node.outputs["Color"], bsdf.inputs["Base Color"])
        if emission_color is not None and emission_strength > 0.0:
            nt.links.new(img_node.outputs["Color"], bsdf.inputs["Emission Color"])
        if bump_strength > 0.0:
            bump = nt.nodes.new("ShaderNodeBump")
            bump.inputs["Strength"].default_value = bump_strength
            bump.inputs["Distance"].default_value = 0.012
            nt.links.new(img_node.outputs["Color"], bump.inputs["Height"])
            nt.links.new(bump.outputs["Normal"], bsdf.inputs["Normal"])
    return mat


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def set_smooth(obj):
    if obj.type == 'MESH':
        for p in obj.data.polygons:
            p.use_smooth = True


def add_box(name, loc, size, mat, bevel=0.012, rot=(0, 0, 0), parent=None, uv_01=False):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    if bevel > 0.0:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', clamp_overlap=True)
    uv_layer = bm.loops.layers.uv.verify()
    sx = max(size[0], 1e-4)
    sy = max(size[1], 1e-4)
    sz = max(size[2], 1e-4)
    for f in bm.faces:
        n = f.normal
        for loop in f.loops:
            co = loop.vert.co
            if uv_01:
                if abs(n.z) > 0.6:
                    loop[uv_layer].uv = (co.x / sx + 0.5, co.y / sy + 0.5)
                elif abs(n.x) > 0.6:
                    loop[uv_layer].uv = (co.y / sy + 0.5, co.z / sz + 0.5)
                else:
                    loop[uv_layer].uv = (co.x / sx + 0.5, co.z / sz + 0.5)
            else:
                if abs(n.z) > 0.6:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.y * 0.6 + 0.5)
                elif abs(n.x) > 0.6:
                    loop[uv_layer].uv = (co.y * 0.6 + 0.5, co.z * 0.6 + 0.5)
                else:
                    loop[uv_layer].uv = (co.x * 0.6 + 0.5, co.z * 0.6 + 0.5)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    obj.rotation_euler = rot
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    bpy.context.collection.objects.link(obj)
    return obj


def add_cyl(name, loc, radius, depth, mat, segs=24, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, loc, r1, r2, depth, mat, segs=20, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_sphere(name, loc, radius, mat, segs=24, rings=14, scale=(1, 1, 1), parent=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=radius, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_curved_arc_wall(name, r_in, r_out, z_bot, z_top, segs, mat, parent):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    rings = []
    for s in range(segs + 1):
        ang = math.radians(4.0 + s * (172.0 / segs))
        ca, sa = math.cos(ang), math.sin(ang)
        rings.append((
            bm.verts.new((ca * r_in, sa * r_in, z_bot)),
            bm.verts.new((ca * r_out, sa * r_out, z_bot)),
            bm.verts.new((ca * r_out, sa * r_out, z_top)),
            bm.verts.new((ca * r_in, sa * r_in, z_top)),
        ))
    for s in range(segs):
        a, b = rings[s], rings[s + 1]
        bm.faces.new((a[0], a[1], b[1], b[0]))
        bm.faces.new((a[1], a[2], b[2], b[1]))
        bm.faces.new((a[2], a[3], b[3], b[2]))
        bm.faces.new((a[3], a[0], b[0], b[3]))
    bm.faces.new((rings[0][0], rings[0][3], rings[0][2], rings[0][1]))
    bm.faces.new((rings[-1][0], rings[-1][1], rings[-1][2], rings[-1][3]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    uv_layer = bm.loops.layers.uv.verify()
    for f in bm.faces:
        for loop in f.loops:
            co = loop.vert.co
            loop[uv_layer].uv = (co.x * 0.5 + 0.5, co.z * 0.5 + 0.5)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    bpy.context.collection.objects.link(obj)
    return obj


def add_throw_pillow(name, loc, rot, mat, trim_mat, parent):
    """Puffed square throw pillow leaning upright in booth corner."""
    add_box(name, loc, (0.34, 0.12, 0.34), mat, bevel=0.042, rot=rot, parent=parent)
    add_box(f"{name}_Piping", loc, (0.355, 0.04, 0.355), trim_mat, bevel=0.015, rot=rot, parent=parent)


def build_room(mats):
    room = bpy.data.objects.new("Room_6Booth_Classic", None)
    bpy.context.collection.objects.link(room)

    # Expansive 6-booth room extending left (-12.50 to +7.60 = 20.1m wide) so the left side never boxes in the camera!
    add_box("Floor_CrimsonCarpet", (-2.45, -2.0, -0.05), (21.0, 15.6, 0.10), mats["crimson_carpet"], bevel=0.0, parent=room)

    # Foreground Runner along bottom aisle (cream-gold rails + crimson center + 5 detailed compass medallions)
    ry = -3.45
    add_box("Runner_CreamBorderTop", (-2.45, ry + 0.44, 0.008), (20.2, 0.11, 0.012), mats["travertine"], bevel=0.003, parent=room)
    add_box("Runner_CreamBorderBot", (-2.45, ry - 0.44, 0.008), (20.2, 0.11, 0.012), mats["travertine"], bevel=0.003, parent=room)
    add_box("Runner_GoldLineTop", (-2.45, ry + 0.37, 0.009), (20.2, 0.025, 0.012), mats["brass"], bevel=0.0, parent=room)
    add_box("Runner_GoldLineBot", (-2.45, ry - 0.37, 0.009), (20.2, 0.025, 0.012), mats["brass"], bevel=0.0, parent=room)
    for mx in (-8.4, -5.6, -2.8, 0.0, 2.8, 5.6):
        add_cyl(f"Runner_MedallionOuter_{mx}", (mx, ry, 0.009), 0.26, 0.012, mats["travertine"], segs=24, parent=room)
        add_cyl(f"Runner_MedallionRing_{mx}", (mx, ry, 0.010), 0.20, 0.012, mats["crimson_carpet"], segs=20, parent=room)
        add_box(f"Runner_MedallionStar_{mx}", (mx, ry, 0.012), (0.19, 0.19, 0.012), mats["brass"], bevel=0.002, rot=(0, 0, math.radians(45)), parent=room)

    # Middle raised mezzanine platform for back row (z = 0.28m) — continuous crimson carpet in front aisle (no brown plank!)
    add_box("BackTier_Platform", (-2.45, 2.35, 0.14), (20.2, 5.20, 0.28), mats["crimson_carpet"], bevel=0.006, parent=room)
    add_box("BackTier_StepNosing", (-2.45, -0.26, 0.275), (20.2, 0.08, 0.03), mats["brass"], bevel=0.004, parent=room)
    add_box("BackTier_StepRiser", (-2.45, -0.25, 0.14), (20.2, 0.05, 0.26), mats["walnut"], bevel=0.004, parent=room)

    # Ceiling
    add_box("Ceiling_Dark", (-2.45, -2.0, 4.75), (21.2, 15.8, 0.12), mats["ceiling"], bevel=0.0, parent=room)

    # Walls: Back wall continues far left (-12.50) like concept & polygonal so left side looks open & expansive!
    add_box("Wall_Back_Base", (-2.45, 4.78, 2.38), (20.6, 0.12, 4.76), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Left_Base", (-12.50, -2.0, 2.38), (0.12, 15.2, 4.76), mats["walnut_dark"], bevel=0.0, parent=room)
    add_box("Wall_Right_Base", (7.60, -2.0, 2.38), (0.12, 15.2, 4.76), mats["walnut_dark"], bevel=0.0, parent=room)

    # Wainscoting (lower 1.18m)
    def build_wainscot_wall(prefix, start_pt, end_pt, normal_dir, num_panels, rot_z):
        length = (Vector(end_pt) - Vector(start_pt)).length
        mid = (Vector(start_pt) + Vector(end_pt)) * 0.5
        n = Vector(normal_dir)
        add_box(f"{prefix}_Back", (mid.x + n.x * 0.03, mid.y + n.y * 0.03, 0.59), (length, 0.05, 1.18), mats["walnut_dark"], bevel=0.005, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Base", (mid.x + n.x * 0.055, mid.y + n.y * 0.055, 0.07), (length, 0.06, 0.14), mats["walnut"], bevel=0.008, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Rail", (mid.x + n.x * 0.065, mid.y + n.y * 0.065, 1.18), (length, 0.08, 0.07), mats["brass_dark"], bevel=0.008, rot=(0, 0, rot_z), parent=room)
        step = length / num_panels
        tangent = (Vector(end_pt) - Vector(start_pt)).normalized()
        for i in range(num_panels + 1):
            p = Vector(start_pt) + tangent * (i * step)
            add_box(f"{prefix}_Stile_{i}", (p.x + n.x * 0.055, p.y + n.y * 0.055, 0.62), (0.09, 0.04, 0.96), mats["walnut"], bevel=0.006, rot=(0, 0, rot_z), parent=room)

    build_wainscot_wall("Wainscot_Left", (-12.44, -8.2), (-12.44, 4.72), (1, 0, 0), 17, math.pi / 2)
    build_wainscot_wall("Wainscot_BackL", (-12.40, 4.72), (-1.90, 4.72), (0, -1, 0), 14, 0.0)
    build_wainscot_wall("Wainscot_BackR", (3.55, 4.72), (7.55, 4.72), (0, -1, 0), 6, 0.0)
    build_wainscot_wall("Wainscot_Right", (7.54, 4.72), (7.54, -8.2), (-1, 0, 0), 17, -math.pi / 2)

    # Cream-ivory silk panels + gold frames + 3 vertical gold diamonds extending seamlessly along the back wall!
    for pi, px in enumerate((-10.95, -8.55, -6.15, -3.75)):
        add_box(f"BackPanel_Cream_{pi}", (px, 4.71, 2.95), (1.72, 0.04, 3.15), mats["cream_silk"], bevel=0.006, parent=room)
        add_box(f"BackPanel_Frame_{pi}", (px, 4.695, 2.95), (1.54, 0.02, 2.95), mats["brass"], bevel=0.004, parent=room)
        add_box(f"BackPanel_Inner_{pi}", (px, 4.685, 2.95), (1.46, 0.02, 2.86), mats["cream_silk"], bevel=0.004, parent=room)
        for dz in (2.10, 2.95, 3.80):
            add_box(f"BackPanel_Diamond_{pi}_{dz}", (px, 4.67, dz), (0.36, 0.02, 0.36), mats["brass"], bevel=0.004, rot=(0, math.radians(45), 0), parent=room)

    # Dark fluted pilasters with crisp vertical gold inlay strips
    for px in (-9.75, -7.35, -4.95, -2.52, 3.55, 7.25):
        add_box(f"Pilaster_Back_{px}", (px, 4.66, 2.95), (0.36, 0.14, 3.35), mats["walnut_dark"], bevel=0.01, parent=room)
        add_box(f"Pilaster_GoldL_{px}", (px - 0.11, 4.585, 2.95), (0.025, 0.02, 3.15), mats["brass"], bevel=0.0, parent=room)
        add_box(f"Pilaster_GoldR_{px}", (px + 0.11, 4.585, 2.95), (0.025, 0.02, 3.15), mats["brass"], bevel=0.0, parent=room)

    # Back-left Illuminated Cream/Gold Display Curio Cabinet on raised back tier (z = 0.28m)
    cx, cy, cz_b = -3.45, 4.30, 0.28
    add_box("Curio_Top", (cx, cy, cz_b + 2.40), (1.14, 0.54, 0.08), mats["travertine"], bevel=0.01, parent=room)
    add_box("Curio_Bot", (cx, cy, cz_b + 0.10), (1.14, 0.54, 0.14), mats["travertine"], bevel=0.01, parent=room)
    add_box("Curio_SideL", (cx - 0.52, cy, cz_b + 1.25), (0.08, 0.50, 2.24), mats["travertine"], bevel=0.008, parent=room)
    add_box("Curio_SideR", (cx + 0.52, cy, cz_b + 1.25), (0.08, 0.50, 2.24), mats["travertine"], bevel=0.008, parent=room)
    add_box("Curio_MullionC", (cx, cy - 0.24, cz_b + 1.25), (0.04, 0.04, 2.18), mats["travertine"], bevel=0.004, parent=room)
    add_box("Curio_GlowBack", (cx, cy + 0.20, cz_b + 1.25), (0.96, 0.04, 2.16), mats["curio_glow"], bevel=0.0, parent=room)
    for sz in (0.65, 1.15, 1.65, 2.08):
        add_box(f"Curio_Shelf_{sz}", (cx, cy, cz_b + sz), (0.94, 0.36, 0.025), mats["brass"], bevel=0.004, parent=room)
        add_cyl(f"Curio_TrophyL_{sz}", (cx - 0.24, cy, cz_b + sz + 0.10), 0.055, 0.18, mats["brass"], segs=12, parent=room)
        add_cyl(f"Curio_TrophyR_{sz}", (cx + 0.24, cy, cz_b + sz + 0.10), 0.055, 0.18, mats["brass"], segs=12, parent=room)

    # Subtle cream frame above right porthole door matching concept art
    add_box("BackPanel_RightDoorFrame", (5.05, 4.71, 3.65), (1.75, 0.04, 1.85), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("BackPanel_RightDoorTrim", (5.05, 4.695, 3.65), (1.58, 0.02, 1.68), mats["brass"], bevel=0.004, parent=room)
    add_box("BackPanel_RightDoorInner", (5.05, 4.685, 3.65), (1.50, 0.02, 1.60), mats["cream_silk"], bevel=0.004, parent=room)

    # Back-right Staff Door (porthole)
    sd_x, sd_y = 4.95, 4.68
    add_box("StaffDoor_JambL", (sd_x - 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_JambR", (sd_x + 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Header", (sd_x, sd_y - 0.02, 2.26), (0.98, 0.10, 0.09), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Leaf", (sd_x, sd_y - 0.01, 1.12), (0.82, 0.06, 2.20), mats["walnut_dark"], bevel=0.008, parent=room)
    add_cyl("StaffDoor_PortholeRim", (sd_x, sd_y - 0.05, 1.52), 0.13, 0.04, mats["brass"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("StaffDoor_PortholeGlass", (sd_x, sd_y - 0.055, 1.52), 0.10, 0.04, mats["glass_dark"], segs=20, rot=(math.pi / 2, 0, 0), parent=room)

    # Low Walnut & Gold Divider Half-Wall (cleanly connects Booth_2 to Foyer walkway!)
    add_box("DividerWall_Right", (5.15, -0.42, 0.44), (2.40, 0.14, 0.88), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerCap_Right", (5.15, -0.42, 0.90), (2.44, 0.18, 0.06), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerTrim_Right", (5.15, -0.49, 0.84), (2.40, 0.02, 0.03), mats["brass"], bevel=0.0, parent=room)
    add_box("DividerWall_Left", (-4.40, -0.42, 0.44), (3.40, 0.14, 0.88), mats["walnut"], bevel=0.01, parent=room)
    add_box("DividerCap_Left", (-4.40, -0.42, 0.90), (3.44, 0.18, 0.06), mats["walnut"], bevel=0.01, parent=room)

    # Right-Side Foyer: Cream-framed Entrance Doors, Framed Crimson Drape, Hostess Podium, Stanchions, 4-Hook Coat Rack & Orchid Floral
    dd_x, dd_y = 7.42, -0.35
    add_box("Foyer_WallCream", (7.48, dd_y, 2.90), (0.04, 2.20, 2.95), mats["cream_silk"], bevel=0.006, parent=room)
    add_box("Foyer_WallFrame", (7.46, dd_y, 2.90), (0.02, 2.02, 2.75), mats["brass"], bevel=0.004, parent=room)
    add_box("Foyer_WallInner", (7.45, dd_y, 2.90), (0.02, 1.92, 2.66), mats["cream_silk"], bevel=0.004, parent=room)
    add_box("EntranceDoor_JambL", (dd_x - 0.02, dd_y - 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_JambR", (dd_x - 0.02, dd_y + 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_Header", (dd_x - 0.02, dd_y, 2.60), (0.12, 1.86, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafL", (dd_x - 0.01, dd_y - 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafR", (dd_x - 0.01, dd_y + 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    for dy_off in (-0.42, 0.42):
        add_box(f"EntranceDoor_PanelTop_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 1.78), (0.03, 0.56, 0.92), mats["brass_dark"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBot_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 0.68), (0.03, 0.56, 0.82), mats["brass_dark"], bevel=0.006, parent=room)
    add_cyl("EntranceDoor_HandleL", (dd_x - 0.07, dd_y - 0.08, 1.12), 0.020, 0.58, mats["brass"], segs=12, parent=room)
    add_cyl("EntranceDoor_HandleR", (dd_x - 0.07, dd_y + 0.08, 1.12), 0.020, 0.58, mats["brass"], segs=12, parent=room)
    add_cyl("Entrance_Curtain", (dd_x - 0.09, dd_y + 0.88, 1.32), 0.11, 2.56, mats["velvet"], segs=14, parent=room)
    add_box("Entrance_CurtainRod", (dd_x - 0.09, dd_y, 2.62), (0.06, 1.98, 0.05), mats["brass"], bevel=0.006, parent=room)

    # Foyer Hostess Podium (with warm desk lamp), Velvet Stanchions, 4-Hook Coat Rack & Sculpted Floral Planter
    pod_x, pod_y = 6.65, -1.65
    add_box("HostessPodium_Base", (pod_x, pod_y, 0.05), (0.64, 0.58, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("HostessPodium_Body", (pod_x, pod_y, 0.56), (0.56, 0.50, 0.94), mats["walnut"], bevel=0.012, parent=room)
    add_box("HostessPodium_Top", (pod_x, pod_y, 1.06), (0.62, 0.56, 0.06), mats["travertine"], bevel=0.012, parent=room)
    add_box("HostessPodium_Book", (pod_x - 0.06, pod_y, 1.11), (0.30, 0.22, 0.03), mats["ivory"], bevel=0.003, parent=room)
    add_cyl("HostessPodium_LampBase", (pod_x + 0.16, pod_y + 0.14, 1.11), 0.04, 0.04, mats["brass"], segs=12, parent=room)
    add_cone("HostessPodium_LampShade", (pod_x + 0.16, pod_y + 0.14, 1.20), 0.075, 0.05, 0.09, mats["lamp_amber"], segs=14, parent=room)

    for si, (sx, sy) in enumerate(((6.75, -2.55), (5.95, -2.55))):
        add_cyl(f"Stanchion_Base_{si}", (sx, sy, 0.025), 0.15, 0.05, mats["brass"], segs=16, parent=room)
        add_cyl(f"Stanchion_Post_{si}", (sx, sy, 0.48), 0.025, 0.88, mats["brass"], segs=12, parent=room)
        add_sphere(f"Stanchion_Ball_{si}", (sx, sy, 0.94), 0.045, mats["brass"], segs=12, rings=8, parent=room)
    add_cyl("Stanchion_Rope", (6.35, -2.55, 0.78), 0.022, 0.80, mats["velvet"], segs=10, rot=(0, math.pi / 2, 0), parent=room)

    # 4-Hook Brass Coat Rack & Sculpted Foyer Floral Planter in back-right alcove (on +0.28m back tier)
    add_cyl("CoatRack_Base", (6.20, 1.10, 0.31), 0.22, 0.06, mats["brass_dark"], segs=14, parent=room)
    add_cyl("CoatRack_Pole", (6.20, 1.10, 1.18), 0.026, 1.72, mats["brass"], segs=10, parent=room)
    for h_i in range(4):
        hang = h_i * (math.pi * 0.5)
        add_cyl(f"CoatRack_Hook_{h_i}", (6.20 + math.cos(hang) * 0.10, 1.10 + math.sin(hang) * 0.10, 1.98), 0.012, 0.18, mats["brass"], segs=8, rot=(math.sin(hang) * 0.6, -math.cos(hang) * 0.6, 0), parent=room)
    add_box("Foyer_FloralBox", (5.55, 1.35, 0.54), (0.44, 0.44, 0.52), mats["walnut"], bevel=0.01, parent=room)
    add_box("Foyer_FloralTrim", (5.55, 1.35, 0.81), (0.46, 0.46, 0.04), mats["brass"], bevel=0.005, parent=room)
    for fp_i in range(5):
        fang = fp_i * (2 * math.pi / 5)
        add_sphere(f"Foyer_FloralPetal_{fp_i}", (5.55 + math.cos(fang) * 0.11, 1.35 + math.sin(fang) * 0.11, 0.94), 0.08, mats["ivory"], segs=10, rings=6, scale=(1.2, 0.8, 0.5), parent=room)
    add_sphere("Foyer_FloralCore", (5.55, 1.35, 0.94), 0.05, mats["lamp_amber"], segs=8, rings=6, parent=room)

    # Warm Foyer Fill Light so right entrance & podium are clearly visible!
    flt = bpy.data.lights.new("Foyer_WarmLight", type='POINT')
    flt.energy = 140.0
    flt.color = (1.0, 0.82, 0.58)
    flt.shadow_soft_size = 0.50
    flt_obj = bpy.data.objects.new("Foyer_WarmLight", flt)
    flt_obj.location = (6.35, -0.80, 3.05)
    flt_obj.parent = room
    bpy.context.collection.objects.link(flt_obj)

    # Wall Sconces centered on pilasters (Back-Left extended + Back + Right)
    sconce_specs = [
        ((-9.75, 4.58, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-7.35, 4.58, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-4.95, 4.58, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-2.52, 4.58, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((-0.20, 4.58, 3.45), (0, 0, math.pi), (0, -1, 0)),
        ((2.20, 4.58, 3.45), (0, 0, math.pi), (0, -1, 0)),
        ((4.95, 4.58, 2.85), (0, 0, math.pi), (0, -1, 0)),
        ((7.42, 1.35, 2.75), (0, 0, math.pi / 2), (-1, 0, 0)),
    ]
    for idx, (pos, rot, nrm) in enumerate(sconce_specs):
        px, py, pz = pos
        nx, ny, nz = nrm
        add_cyl(f"Sconce_{idx}_Plate", (px, py, pz), 0.075, 0.03, mats["brass"], segs=16, rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cyl(f"Sconce_{idx}_Arm", (px + nx * 0.08, py + ny * 0.08, pz + 0.01), 0.014, 0.14, mats["brass"], segs=10, rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cone(f"Sconce_{idx}_Shade", (px + nx * 0.15, py + ny * 0.15, pz + 0.10), 0.055, 0.090, 0.18, mats["sconce_glow"], segs=18, parent=room)
        lt_data = bpy.data.lights.new(f"SconceLight_{idx}", type='POINT')
        lt_data.energy = 38.0
        lt_data.color = (1.0, 0.76, 0.44)
        lt_data.shadow_soft_size = 0.22
        lt_obj = bpy.data.objects.new(f"SconceLight_{idx}", lt_data)
        lt_obj.location = (px + nx * 0.24, py + ny * 0.24, pz + 0.14)
        lt_obj.parent = room
        bpy.context.collection.objects.link(lt_obj)

    return room


def build_chandeliers(mats):
    grp = bpy.data.objects.new("Ceiling_Chandeliers", None)
    bpy.context.collection.objects.link(grp)
    # 4 Ornate Tiered Crystal Chandeliers across the upper ceiling (matching 6-booth concept art!)
    for i, (cx, cy, cz) in enumerate(((-4.75, 1.85, 3.85), (-1.75, 1.85, 3.85), (1.35, 1.85, 3.85), (4.35, 1.85, 3.85))):
        sc = 1.02
        add_cyl(f"Chand_{i}_Stem", (cx, cy, cz + 0.45), 0.022, 0.90, mats["brass"], segs=10, parent=grp)
        add_cyl(f"Chand_{i}_Ring1", (cx, cy, cz + 0.02), 0.56 * sc, 0.035, mats["brass"], segs=20, parent=grp)
        add_cyl(f"Chand_{i}_Ring2", (cx, cy, cz - 0.20), 0.36 * sc, 0.035, mats["brass"], segs=16, parent=grp)
        for c_i in range(10):
            ang = c_i * (2 * math.pi / 10)
            ca, sa = math.cos(ang), math.sin(ang)
            add_box(f"Chand_{i}_Arm_{c_i}", (cx + ca * 0.30 * sc, cy + sa * 0.30 * sc, cz + 0.02), (0.52 * sc, 0.018, 0.022), mats["brass"], bevel=0.002, rot=(0, 0, ang), parent=grp)
            add_sphere(f"Chand_{i}_Bulb_{c_i}", (cx + ca * 0.54 * sc, cy + sa * 0.54 * sc, cz + 0.10), 0.038 * sc, mats["sconce_glow"], segs=10, rings=6, parent=grp)
            add_cone(f"Chand_{i}_Drop_{c_i}", (cx + ca * 0.50 * sc, cy + sa * 0.50 * sc, cz - 0.12), 0.026 * sc, 0.004, 0.22 * sc, mats["crystal_glass"], segs=6, rot=(math.pi, 0, 0), parent=grp)
        add_cone(f"Chand_{i}_Finial", (cx, cy, cz - 0.44), 0.05 * sc, 0.005, 0.16 * sc, mats["crystal_glass"], segs=8, rot=(math.pi, 0, 0), parent=grp)
        add_sphere(f"Chand_{i}_CoreGlow", (cx, cy, cz - 0.10), 0.12 * sc, mats["crystal_glow"], segs=12, rings=8, scale=(1.2, 1.2, 0.8), parent=grp)
        lt = bpy.data.lights.new(f"ChandLight_{i}", type='POINT')
        lt.energy = 85.0
        lt.color = (1.0, 0.80, 0.52)
        lt.shadow_soft_size = 0.55
        lt_obj = bpy.data.objects.new(f"ChandLight_{i}", lt)
        lt_obj.location = (cx, cy, cz - 0.15)
        lt_obj.parent = grp
        bpy.context.collection.objects.link(lt_obj)


def add_realistic_bottle(name, loc, height, radius, glass_mat, foil_mat, label_mat, style, parent):
    mesh = bpy.data.meshes.new(name)
    bm = bmesh.new()
    if style == 0:
        profile = [(0.0, radius*0.95), (0.58, radius), (0.68, radius*0.86), (0.76, radius*0.42), (0.94, radius*0.36), (0.97, radius*0.44), (1.0, radius*0.38)]
    elif style == 1:
        profile = [(0.0, radius*0.85), (0.25, radius*1.12), (0.52, radius*1.08), (0.68, radius*0.60), (0.88, radius*0.35), (0.96, radius*0.45), (1.0, radius*0.38)]
    elif style == 2:
        profile = [(0.0, radius*0.96), (0.42, radius*1.02), (0.66, radius*0.72), (0.86, radius*0.36), (0.96, radius*0.44), (1.0, radius*0.38)]
    else:
        profile = [(0.0, radius*1.04), (0.54, radius*1.06), (0.63, radius*0.92), (0.72, radius*0.40), (0.94, radius*0.38), (1.0, radius*0.44)]
    segs = 12
    rings = []
    for t_z, r_cur in profile:
        z_cur = t_z * height
        rings.append([bm.verts.new((math.cos(i * 2 * math.pi / segs) * r_cur, math.sin(i * 2 * math.pi / segs) * r_cur, z_cur)) for i in range(segs)])
    for ri in range(len(rings) - 1):
        r0, r1 = rings[ri], rings[ri + 1]
        for s in range(segs):
            sn = (s + 1) % segs
            bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
    bm.faces.new(rings[0][::-1])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    obj.location = loc
    set_smooth(obj)
    obj.data.materials.append(glass_mat)
    obj.parent = parent
    bpy.context.collection.objects.link(obj)
    add_cyl(f"{name}_Foil", (loc[0], loc[1], loc[2] + height * 0.90), radius * 0.41, height * 0.21, foil_mat, segs=10, parent=parent)
    add_cyl(f"{name}_Label", (loc[0], loc[1], loc[2] + height * 0.34), radius * 1.03, height * 0.28, label_mat, segs=12, parent=parent)
    return obj


def build_classic_bar(mats):
    bar = bpy.data.objects.new("Classic_Bar", None)
    bpy.context.collection.objects.link(bar)
    bx, by, bz = 0.85, 4.18, 0.64

    # Raised Bar Dais (+0.36m above the +0.28m back tier) so front bar, stools & future koi tank show clearly above row 2!
    add_box("BarDais_Platform", (bx, by - 0.55, 0.46), (5.80, 2.50, 0.36), mats["walnut_dark"], bevel=0.01, parent=bar)
    add_box("BarDais_StepNosing", (bx, by - 1.80, 0.63), (5.84, 0.06, 0.03), mats["brass"], bevel=0.004, parent=bar)

    add_box("BackBar_Base", (bx, by + 0.30, bz + 0.48), (5.20, 0.50, 0.96), mats["walnut"], bevel=0.012, parent=bar)
    add_box("BackBar_Back", (bx, by + 0.50, bz + 2.30), (5.20, 0.08, 2.85), mats["walnut_dark"], bevel=0.008, parent=bar)
    add_box("BackBar_MidCanopy", (bx, by + 0.26, bz + 2.95), (5.45, 0.60, 0.16), mats["walnut"], bevel=0.015, parent=bar)
    add_box("BackBar_TopCrown", (bx, by + 0.34, bz + 3.85), (5.35, 0.46, 0.14), mats["walnut"], bevel=0.015, parent=bar)
    for i, px in enumerate((-2.52, -0.84, 0.84, 2.52)):
        add_box(f"BackBar_Pilaster_{i}", (bx + px, by + 0.22, bz + 2.35), (0.18, 0.38, 2.90), mats["walnut"], bevel=0.01, parent=bar)

    rng = random.Random(606)
    bottle_mats = [mats["bottle_amber"], mats["bottle_green"], mats["bottle_ruby"], mats["bottle_clear"]]
    for bay in range(3):
        cx = bx + (-1.68 + bay * 1.68)
        add_box(f"BackBar_Glow_{bay}", (cx, by + 0.44, bz + 1.88), (1.46, 0.03, 1.78), mats["bar_backlight"], bevel=0.0, parent=bar)
        add_box(f"BackBar_UpperGlow_{bay}", (cx, by + 0.44, bz + 3.40), (1.46, 0.03, 0.72), mats["bar_backlight"], bevel=0.0, parent=bar)
        for sh in range(3):
            sz = bz + 1.24 + sh * 0.48
            add_box(f"BackBar_Shelf_{bay}_{sh}", (cx, by + 0.32, sz), (1.48, 0.28, 0.04), mats["walnut"], bevel=0.006, parent=bar)
            for b in range(7):
                bot_x = cx - 0.60 + b * 0.20 + rng.uniform(-0.02, 0.02)
                bm_mat = bottle_mats[(bay * 7 + sh * 3 + b) % len(bottle_mats)]
                bh = rng.uniform(0.24, 0.34)
                brad = rng.uniform(0.032, 0.042)
                style = (bay + sh + b) % 4
                foil = mats["brass"] if (b % 2 == 0) else mats["velvet"]
                add_realistic_bottle(f"Bottle_{bay}_{sh}_{b}", (bot_x, by + 0.29, sz + 0.02), bh, brad, bm_mat, foil, mats["ivory"], style, bar)

    blt = bpy.data.lights.new("BackBar_AreaLight", type='AREA')
    blt.energy = 60.0
    blt.color = (1.0, 0.72, 0.34)
    blt.shape = 'RECTANGLE'
    blt.size = 4.6
    blt.size_y = 1.6
    blt_obj = bpy.data.objects.new("BackBar_AreaLight", blt)
    blt_obj.location = (bx, by + 0.15, bz + 1.90)
    blt_obj.rotation_euler = (math.radians(90), 0, 0)
    blt_obj.parent = bar
    bpy.context.collection.objects.link(blt_obj)

    fy = by - 0.88
    add_box("FrontBar_Body", (bx, fy, bz + 0.50), (5.20, 0.56, 1.00), mats["walnut"], bevel=0.014, parent=bar)
    add_box("FrontBar_Top", (bx, fy, bz + 1.03), (5.38, 0.70, 0.07), mats["travertine"], bevel=0.012, parent=bar)
    add_box("FrontBar_FootRail", (bx, fy - 0.36, bz + 0.10), (4.95, 0.05, 0.05), mats["brass"], bevel=0.01, parent=bar)
    for p_i in range(4):
        px = bx - 1.85 + p_i * 1.24
        add_box(f"FrontBar_Panel_{p_i}", (px, fy - 0.28, bz + 0.52), (0.98, 0.04, 0.68), mats["travertine"], bevel=0.008, parent=bar)
        add_box(f"FrontBar_PanelIn_{p_i}", (px, fy - 0.295, bz + 0.52), (0.86, 0.03, 0.56), mats["walnut_dark"], bevel=0.006, parent=bar)

    # Bar counter props (cocktail shakers, beer tap tower & hanging stemware rack) matching concept art!
    for sh_i, sx in enumerate((-2.15, -1.95, -1.75)):
        add_cone(f"Bar_Shaker_{sh_i}", (bx + sx, fy + 0.06, bz + 1.16), 0.042, 0.025, 0.18, mats["brass"], segs=12, parent=bar)
    add_cyl("Bar_TapBase", (bx + 1.35, fy + 0.10, bz + 1.22), 0.04, 0.30, mats["brass"], segs=12, parent=bar)
    add_box("Bar_TapCross", (bx + 1.35, fy + 0.10, bz + 1.36), (0.28, 0.05, 0.05), mats["brass"], bevel=0.006, parent=bar)
    for gi in range(6):
        gx = bx - 1.40 + gi * 0.56
        add_cone(f"Bar_HangGlass_{gi}", (gx, by + 0.06, bz + 2.74), 0.035, 0.006, 0.10, mats["bottle_clear"], segs=10, parent=bar)

    for s_i, sx in enumerate((-1.85, -0.62, 0.62, 1.85)):
        st_x = bx + sx
        st_y = fy - 0.60
        add_cyl(f"BarStool_{s_i}_Base", (st_x, st_y, bz + 0.02), 0.18, 0.04, mats["brass"], segs=20, parent=bar)
        add_cyl(f"BarStool_{s_i}_Stem", (st_x, st_y, bz + 0.38), 0.032, 0.70, mats["brass"], segs=14, parent=bar)
        add_cyl(f"BarStool_{s_i}_Seat", (st_x, st_y, bz + 0.76), 0.19, 0.10, mats["velvet"], segs=20, parent=bar)


def build_curved_booth(idx, loc, rot_z_deg, mats):
    """Wide sweeping semi-circular curved booth with smooth arc cushions, rectangular marble table & filigree pillar lamp."""
    b = bpy.data.objects.new(f"CurvedBooth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc
    b.rotation_euler = (0.0, 0.0, math.radians(rot_z_deg))

    add_cyl(f"CurvedBooth_{idx}_PlinthRim", (0.0, 0.0, 0.04), 1.72, 0.08, mats["walnut"], segs=40, parent=b)
    add_cyl(f"CurvedBooth_{idx}_PlinthCarpet", (0.0, 0.0, 0.05), 1.66, 0.08, mats["gold_carpet"], segs=40, parent=b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_Shell", 1.32, 1.48, 0.08, 1.08, 32, mats["walnut"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_TopRail", 1.30, 1.50, 1.08, 1.15, 32, mats["walnut"], b)
    # Smooth continuous curved velvet seat bench & upper backrest inside the shell!
    add_curved_arc_wall(f"CurvedBooth_{idx}_SeatArc", 0.78, 1.31, 0.12, 0.38, 28, mats["velvet"], b)
    add_curved_arc_wall(f"CurvedBooth_{idx}_BackArc", 1.10, 1.31, 0.38, 0.96, 28, mats["velvet"], b)

    # Gold/cream diamond frieze along upper inner curved shell
    for d_i in range(11):
        ang = math.radians(14 + d_i * (152.0 / 10.0))
        rot_z = ang - math.pi * 0.5
        add_box(f"CurvedBooth_{idx}_Diamond_{d_i}", (math.cos(ang) * 1.31, math.sin(ang) * 1.31, 1.02), (0.13, 0.025, 0.13), mats["travertine"], bevel=0.003, rot=(0, math.radians(45), rot_z), parent=b)

    # Subtle vertical tufting seams along the curved backrest
    for s in range(13):
        ang = math.radians(12 + s * (156.0 / 12.0))
        rot_z = ang - math.pi * 0.5
        add_box(f"CurvedBooth_{idx}_TuftRib_{s}", (math.cos(ang) * 1.09, math.sin(ang) * 1.09, 0.67), (0.22, 0.05, 0.54), mats["velvet"], bevel=0.02, rot=(0, 0, rot_z), parent=b)

    # Upright tailored square corner throw pillows
    add_throw_pillow(f"CurvedBooth_{idx}_PillowL", (-0.82, 0.58, 0.58), (math.radians(-14), 0, math.radians(-38)), mats["velvet"], mats["brass"], b)
    add_throw_pillow(f"CurvedBooth_{idx}_PillowR", (0.82, 0.58, 0.58), (math.radians(-14), 0, math.radians(38)), mats["velvet"], mats["brass"], b)

    ty = 0.04
    add_box(f"CurvedBooth_{idx}_TableTop", (0.0, ty, 0.68), (1.16, 0.70, 0.045), mats["marble"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_TableApron", (0.0, ty, 0.645), (1.18, 0.72, 0.035), mats["brass_dark"], bevel=0.008, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableCol", (0.0, ty, 0.36), 0.075, 0.56, mats["walnut"], segs=20, parent=b)
    add_cyl(f"CurvedBooth_{idx}_TableFoot", (0.0, ty, 0.12), 0.24, 0.05, mats["brass_dark"], segs=24, parent=b)

    add_cyl(f"CurvedBooth_{idx}_LampBase", (-0.24, ty + 0.12, 0.73), 0.044, 0.05, mats["brass"], segs=16, parent=b)
    add_cone(f"CurvedBooth_{idx}_LampShade", (-0.24, ty + 0.12, 0.83), 0.084, 0.058, 0.11, mats["lamp_amber"], segs=18, parent=b)
    for g_i, (gx, gy) in enumerate(((-0.04, ty - 0.10), (0.14, ty + 0.08), (0.28, ty - 0.12))):
        add_cyl(f"CurvedBooth_{idx}_GlassFoot_{g_i}", (gx, gy, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=10, parent=b)
        add_cyl(f"CurvedBooth_{idx}_GlassStem_{g_i}", (gx, gy, 0.74), 0.005, 0.065, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"CurvedBooth_{idx}_GlassBowl_{g_i}", (gx, gy, 0.795), 0.010, 0.024, 0.055, mats["bottle_clear"], segs=12, parent=b)
    for p_i, (px_t, py_t) in enumerate(((-0.14, ty - 0.14), (0.12, ty - 0.12))):
        add_cyl(f"CurvedBooth_{idx}_Plate_{p_i}", (px_t, py_t, 0.71), 0.072, 0.012, mats["ivory"], segs=16, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBucket", (0.36, ty + 0.08, 0.76), 0.052, 0.11, mats["brass"], segs=16, parent=b)
    add_cyl(f"CurvedBooth_{idx}_IceBottle", (0.36, ty + 0.08, 0.85), 0.018, 0.09, mats["bottle_green"], segs=10, parent=b)

    # Cream pillar + warm filigree globe with dark walnut plinth collar, seated cleanly outside circular plinth rim!
    px, py = -1.78, -0.58
    add_box(f"CurvedBooth_{idx}_PillarPlinth", (px, py, 0.04), (0.46, 0.46, 0.08), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarBase", (px, py, 0.11), (0.38, 0.38, 0.08), mats["travertine"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarCol", (px, py, 0.60), (0.28, 0.28, 0.90), mats["travertine"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_PillarCap", (px, py, 1.08), (0.36, 0.36, 0.07), mats["travertine"], bevel=0.01, parent=b)
    add_cyl(f"CurvedBooth_{idx}_GlobeCollar", (px, py, 1.14), 0.075, 0.05, mats["brass"], segs=16, parent=b)
    add_sphere(f"CurvedBooth_{idx}_Globe", (px, py, 1.31), 0.17, mats["filigree_globe"], segs=24, rings=14, parent=b)
    add_cyl(f"CurvedBooth_{idx}_GlobeBand", (px, py, 1.31), 0.174, 0.018, mats["brass"], segs=24, parent=b)
    add_cone(f"CurvedBooth_{idx}_GlobeFinial", (px, py, 1.50), 0.025, 0.004, 0.06, mats["brass"], segs=12, parent=b)

    # Single front ottoman
    add_box(f"CurvedBooth_{idx}_OttomanBase", (-0.15, -0.96, 0.09), (0.44, 0.44, 0.12), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"CurvedBooth_{idx}_OttomanCushion", (-0.15, -0.96, 0.25), (0.46, 0.46, 0.22), mats["velvet"], bevel=0.045, parent=b)


def build_straight_booth(idx, loc, has_ottomans, mats):
    b = bpy.data.objects.new(f"Booth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc

    bw = 2.66
    bd = 1.76
    add_box(f"Booth_{idx}_Plinth", (0.0, 0.0, 0.05), (bw + 0.08, bd + 0.06, 0.10), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_FloorCarpet", (0.0, -0.08, 0.105), (bw - 0.18, bd - 0.20, 0.02), mats["gold_carpet"], bevel=0.004, parent=b)
    add_box(f"Booth_{idx}_BackWall", (0.0, bd * 0.5 - 0.07, 0.62), (bw, 0.14, 1.08), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_BackTopRail", (0.0, bd * 0.5 - 0.07, 1.18), (bw + 0.04, 0.18, 0.07), mats["walnut"], bevel=0.012, parent=b)
    # Gold/cream diamond frieze exposed above velvet ribs!
    for d_i in range(7):
        dx = -bw * 0.5 + 0.26 + d_i * ((bw - 0.52) / 6.0)
        add_box(f"Booth_{idx}_Diamond_{d_i}", (dx, bd * 0.5 - 0.145, 1.05), (0.14, 0.025, 0.14), mats["travertine"], bevel=0.003, rot=(0, math.radians(45), 0), parent=b)

    add_box(f"Booth_{idx}_SideL", (-bw * 0.5 + 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideLTop", (-bw * 0.5 + 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideR", (bw * 0.5 - 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideRTop", (bw * 0.5 - 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)

    add_box(f"Booth_{idx}_SeatBack", (0.0, bd * 0.5 - 0.34, 0.28), (bw - 0.30, 0.48, 0.24), mats["velvet"], bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatL", (-bw * 0.5 + 0.36, -0.18, 0.28), (0.46, bd - 0.52, 0.24), mats["velvet"], bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatR", (bw * 0.5 - 0.36, -0.18, 0.28), (0.46, bd - 0.52, 0.24), mats["velvet"], bevel=0.035, parent=b)

    num_back_ribs = 7
    rib_w = (bw - 0.34) / num_back_ribs
    for r_i in range(num_back_ribs):
        rx = -(bw - 0.34) * 0.5 + (r_i + 0.5) * rib_w
        add_box(f"Booth_{idx}_BackRib_{r_i}", (rx, bd * 0.5 - 0.22, 0.66), (rib_w - 0.025, 0.18, 0.56), mats["velvet"], bevel=0.035, parent=b)
    for side_sign, side_name in ((-1, "L"), (1, "R")):
        sx = side_sign * (bw * 0.5 - 0.22)
        for s_i in range(3):
            sy = bd * 0.5 - 0.54 - s_i * 0.38
            add_box(f"Booth_{idx}_SideRib_{side_name}_{s_i}", (sx, sy, 0.66), (0.18, 0.35, 0.56), mats["velvet"], bevel=0.035, parent=b)

    # Upright tailored square throw pillows with gold piping in corners!
    add_throw_pillow(f"Booth_{idx}_PillowL", (-0.82, 0.36, 0.58), (math.radians(-14), 0, math.radians(-26)), mats["velvet"], mats["brass"], b)
    add_throw_pillow(f"Booth_{idx}_PillowR", (0.82, 0.36, 0.58), (math.radians(-14), 0, math.radians(26)), mats["velvet"], mats["brass"], b)

    ty = -0.14
    add_box(f"Booth_{idx}_TableTop", (0.0, ty, 0.68), (1.16, 0.70, 0.045), mats["marble"], bevel=0.01, parent=b)
    add_box(f"Booth_{idx}_TableApron", (0.0, ty, 0.645), (1.18, 0.72, 0.035), mats["brass_dark"], bevel=0.008, parent=b)
    add_cyl(f"Booth_{idx}_TableCol", (0.0, ty, 0.36), 0.075, 0.56, mats["walnut"], segs=20, parent=b)
    add_cyl(f"Booth_{idx}_TableFoot", (0.0, ty, 0.12), 0.24, 0.05, mats["brass_dark"], segs=24, parent=b)

    add_cyl(f"Booth_{idx}_LampBase", (0.0, ty + 0.08, 0.73), 0.045, 0.05, mats["brass"], segs=16, parent=b)
    add_cone(f"Booth_{idx}_LampShade", (0.0, ty + 0.08, 0.83), 0.085, 0.060, 0.11, mats["lamp_amber"], segs=18, parent=b)
    tlt = bpy.data.lights.new(f"Booth_{idx}_TableLight", type='POINT')
    tlt.energy = 24.0
    tlt.color = (1.0, 0.74, 0.36)
    tlt.shadow_soft_size = 0.15
    tlt_obj = bpy.data.objects.new(f"Booth_{idx}_TableLight", tlt)
    tlt_obj.location = (0.0, ty + 0.08, 0.86)
    tlt_obj.parent = b
    bpy.context.collection.objects.link(tlt_obj)

    for g_i, (gx, gy) in enumerate(((-0.28, ty - 0.06), (0.20, ty - 0.08), (0.30, ty + 0.10))):
        add_cyl(f"Booth_{idx}_GlassFoot_{g_i}", (gx, gy, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=10, parent=b)
        add_cyl(f"Booth_{idx}_GlassStem_{g_i}", (gx, gy, 0.74), 0.005, 0.065, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"Booth_{idx}_GlassBowl_{g_i}", (gx, gy, 0.795), 0.010, 0.024, 0.055, mats["bottle_clear"], segs=12, parent=b)
    for p_i, (px_t, py_t) in enumerate(((-0.18, ty - 0.14), (0.14, ty - 0.12))):
        add_cyl(f"Booth_{idx}_Plate_{p_i}", (px_t, py_t, 0.71), 0.075, 0.012, mats["ivory"], segs=16, parent=b)
    add_box(f"Booth_{idx}_MenuTray", (-0.36, ty - 0.14, 0.715), (0.16, 0.12, 0.02), mats["walnut_dark"], bevel=0.003, parent=b)
    add_cyl(f"Booth_{idx}_IceBucket", (-0.34, ty + 0.12, 0.76), 0.052, 0.11, mats["brass"], segs=16, parent=b)
    add_cyl(f"Booth_{idx}_IceBottle", (-0.34, ty + 0.12, 0.85), 0.018, 0.09, mats["bottle_green"], segs=10, parent=b)

    # Cream Travertine Pillar + Warm Filigree Globe Lamp cleanly outside booth plinth (zero clipping!)
    px, py = -bw * 0.5 - 0.25, -bd * 0.5 + 0.16
    add_box(f"Booth_{idx}_PillarPlinth", (px, py, 0.04), (0.46, 0.46, 0.08), mats["walnut"], bevel=0.01, parent=b)
    add_box(f"Booth_{idx}_PillarBase", (px, py, 0.11), (0.38, 0.38, 0.08), mats["travertine"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCol", (px, py, 0.60), (0.28, 0.28, 0.90), mats["travertine"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCap", (px, py, 1.08), (0.36, 0.36, 0.07), mats["travertine"], bevel=0.012, parent=b)
    add_cyl(f"Booth_{idx}_GlobeCollar", (px, py, 1.14), 0.075, 0.05, mats["brass"], segs=16, parent=b)
    add_sphere(f"Booth_{idx}_FiligreeGlobe", (px, py, 1.31), 0.17, mats["filigree_globe"], segs=24, rings=14, parent=b)
    add_cyl(f"Booth_{idx}_GlobeBand", (px, py, 1.31), 0.174, 0.018, mats["brass"], segs=24, parent=b)
    add_cone(f"Booth_{idx}_GlobeFinial", (px, py, 1.50), 0.025, 0.004, 0.06, mats["brass"], segs=12, parent=b)
    plt = bpy.data.lights.new(f"Booth_{idx}_GlobeLight", type='POINT')
    plt.energy = 18.0
    plt.color = (1.0, 0.76, 0.44)
    plt.shadow_soft_size = 0.22
    plt_obj = bpy.data.objects.new(f"Booth_{idx}_GlobeLight", plt)
    plt_obj.location = (px, py, 1.32)
    plt_obj.parent = b
    bpy.context.collection.objects.link(plt_obj)

    if has_ottomans:
        for o_i, ox in enumerate((-0.44, 0.44)):
            oy = -bd * 0.5 - 0.24
            add_box(f"Booth_{idx}_OttomanBase_{o_i}", (ox, oy, 0.06), (0.42, 0.42, 0.12), mats["walnut"], bevel=0.01, parent=b)
            add_box(f"Booth_{idx}_OttomanCushion_{o_i}", (ox, oy, 0.22), (0.44, 0.44, 0.22), mats["velvet"], bevel=0.045, parent=b)


def setup_camera_and_render():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 56
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.view_settings.exposure = 0.25

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.045, 0.028, 0.028, 1.0)
    bg.inputs["Strength"].default_value = 0.55

    cam_data = bpy.data.cameras.new("MainCamera")
    cam_data.lens = 19.8
    cam_data.sensor_width = 36.0
    cam_obj = bpy.data.objects.new("MainCamera", cam_data)
    cam_obj.location = (0.10, -8.45, 4.18)
    direction = Vector((0.10, 0.45, 0.95)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    fill = bpy.data.lights.new("WarmRoomFill", type='AREA')
    fill.energy = 380.0
    fill.color = (1.0, 0.84, 0.66)
    fill.size = 9.5
    fill_obj = bpy.data.objects.new("WarmRoomFill", fill)
    fill_obj.location = (-0.25, -3.5, 4.25)
    fill_obj.rotation_euler = (math.radians(32), 0, 0)
    bpy.context.collection.objects.link(fill_obj)


def main():
    clear_scene()
    texs = generate_textures()
    mats = {
        "crimson_carpet": make_mat("CrimsonCarpet_Mat", roughness=0.88, tex=texs["crimson_carpet"], tex_scale=(4.0, 4.0), bump_strength=0.12),
        "walnut": make_mat("Walnut_Mat", roughness=0.38, tex=texs["walnut"], tex_scale=(3.2, 3.2), bump_strength=0.06),
        "walnut_dark": make_mat("WalnutDark_Mat", base_color=(0.14, 0.07, 0.04, 1.0), roughness=0.44, tex=texs["walnut"], tex_scale=(2.5, 2.5), bump_strength=0.06),
        "cream_silk": make_mat("CreamSilk_Mat", roughness=0.72, tex=texs["cream_silk"], tex_scale=(2.0, 2.0), bump_strength=0.03),
        "travertine": make_mat("CreamTravertine_Mat", base_color=(0.82, 0.76, 0.65, 1.0), roughness=0.40),
        "velvet": make_mat("BurgundyVelvet_Mat", roughness=0.72, tex=texs["velvet"], tex_scale=(2.2, 2.2), bump_strength=0.08, sheen=0.70),
        "gold_carpet": make_mat("GoldCarpet_Mat", roughness=0.85, tex=texs["gold_carpet"], tex_scale=(1.5, 1.5), bump_strength=0.10),
        "marble": make_mat("NeroMarble_Mat", roughness=0.18, tex=texs["marble"], tex_scale=(1.0, 1.0), bump_strength=0.02),
        "filigree_globe": make_mat("FiligreeGlobe_Mat", roughness=0.28, tex=texs["filigree"], tex_scale=(1.0, 1.0),
                                   emission_color=(1.0, 0.72, 0.30, 1.0), emission_strength=1.55),
        "brass": make_mat("BrushedBrass_Mat", base_color=(0.72, 0.54, 0.24, 1.0), roughness=0.28, metallic=0.88),
        "brass_dark": make_mat("AgedBrass_Mat", base_color=(0.45, 0.32, 0.14, 1.0), roughness=0.36, metallic=0.85),
        "sconce_glow": make_mat("SconceGlow_Mat", base_color=(1.0, 0.78, 0.38, 1.0), roughness=0.30,
                                emission_color=(1.0, 0.70, 0.28, 1.0), emission_strength=1.20),
        "lamp_amber": make_mat("LampAmber_Mat", base_color=(1.0, 0.68, 0.22, 1.0), roughness=0.30,
                               emission_color=(1.0, 0.64, 0.18, 1.0), emission_strength=1.80),
        "curio_glow": make_mat("CurioGlow_Mat", base_color=(1.0, 0.88, 0.62, 1.0), roughness=0.40,
                               emission_color=(1.0, 0.84, 0.52, 1.0), emission_strength=1.35),
        "bar_backlight": make_mat("BarBacklight_Mat", base_color=(0.86, 0.46, 0.10, 1.0), roughness=0.45,
                                  emission_color=(0.88, 0.48, 0.10, 1.0), emission_strength=0.32),
        "ceiling": make_mat("Ceiling_Mat", base_color=(0.09, 0.05, 0.04, 1.0), roughness=0.85),
        "ivory": make_mat("Ivory_Mat", base_color=(0.92, 0.90, 0.84, 1.0), roughness=0.25),
        "glass_dark": make_mat("GlassDark_Mat", base_color=(0.12, 0.14, 0.16, 1.0), roughness=0.12, metallic=0.2),
        "glass_clear": make_mat("GlassClear_Mat", base_color=(0.90, 0.95, 0.98, 1.0), roughness=0.05, transmission=0.85),
        "crystal_glass": make_mat("CrystalGlass_Mat", base_color=(0.96, 0.94, 0.88, 1.0), roughness=0.06, transmission=0.85, coat=0.75),
        "crystal_glow": make_mat("CrystalGlow_Mat", base_color=(1.0, 0.86, 0.56, 1.0), roughness=0.25,
                                 emission_color=(1.0, 0.84, 0.50, 1.0), emission_strength=1.80),
        "bottle_amber": make_mat("BottleAmber_Mat", base_color=(0.74, 0.34, 0.06, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_green": make_mat("BottleGreen_Mat", base_color=(0.10, 0.42, 0.14, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_ruby": make_mat("BottleRuby_Mat", base_color=(0.68, 0.08, 0.10, 1.0), roughness=0.05, metallic=0.02, transmission=0.76, coat=0.75),
        "bottle_clear": make_mat("BottleClear_Mat", base_color=(0.84, 0.92, 0.98, 1.0), roughness=0.04, metallic=0.05, transmission=0.86, coat=0.80),
    }

    build_room(mats)
    build_chandeliers(mats)
    build_classic_bar(mats)

    # 2 Curved Left Booths: 100% straight facing the gamer (-Y, rot = 0 deg)!
    build_curved_booth(1, (-5.45, -1.65, 0.0), 0.0, mats)
    build_curved_booth(2, (-5.20, 0.95, 0.28), 0.0, mats)

    # 4 Straight Booths (2x2 grid): back row raised +0.28m so completely visible above front row!
    build_straight_booth(1, (-1.05, -1.55, 0.0), True, mats)
    build_straight_booth(2, (2.60, -1.55, 0.0), True, mats)
    build_straight_booth(3, (-0.95, 0.85, 0.28), False, mats)
    build_straight_booth(4, (2.60, 0.85, 0.28), False, mats)

    setup_camera_and_render()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.context.scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format='GLB', export_texcoords=True, export_normals=True)
    print(f"DONE 6-BOOTH CONCEPT MATCH: {RENDER_PATH} and {GLB_PATH}")


if __name__ == "__main__":
    main()
