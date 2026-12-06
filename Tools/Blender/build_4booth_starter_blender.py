import math
import os
import random
import bpy
import bmesh
from mathutils import Vector
import numpy as np

OUT_DIR = r"C:\Users\erics\.gemini\antigravity\brain\aa239b22-2a7d-460e-a73d-63287a4c7942"
SCRATCH_DIR = os.path.join(OUT_DIR, "scratch")
TEX_DIR = os.path.join(SCRATCH_DIR, "textures_4booth")
os.makedirs(TEX_DIR, exist_ok=True)

BLEND_PATH = os.path.join(SCRATCH_DIR, "club_4booth_starter.blend")
GLB_PATH = os.path.join(SCRATCH_DIR, "club_4booth_starter.glb")
RENDER_PATH = os.path.join(OUT_DIR, "blender_4booth_render.png")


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
    rng = np.random.default_rng(42)

    # 1. Weathered, scuffed honey-walnut hardwood planks (1024x1024)
    w, h = 1024, 1024
    y_idx, x_idx = np.mgrid[0:h, 0:w]
    num_planks_x = 12
    plank_w = w / num_planks_x
    plank_id_x = (x_idx // plank_w).astype(int)
    stagger = ((plank_id_x % 2) * (h // 3) + (plank_id_x * 193) % h)
    plank_id_y = ((y_idx + stagger) // (h // 2)).astype(int)
    plank_seed = (plank_id_x * 37 + plank_id_y * 91) % 25
    tone_var = 0.78 + 0.34 * (plank_seed / 24.0)
    scuff = 0.04 * np.sin(x_idx * 0.03 + y_idx * 0.02) * np.cos(x_idx * 0.015 - y_idx * 0.025)

    grain = (
        np.sin((x_idx + 6.0 * np.sin(y_idx * 0.02 + plank_seed)) * 0.45) * 0.050
        + np.sin((x_idx * 1.1 + plank_seed * 3.1) * 0.18) * 0.038
        + (rng.random((h, w)) - 0.5) * 0.035
        + scuff
    )
    seam_x = ((x_idx % int(plank_w)) < 2)
    seam_y = (((y_idx + stagger) % (h // 2)) < 2)
    seam = np.where(seam_x | seam_y, 0.24, 1.0)

    r = np.clip((0.30 * tone_var + grain) * seam, 0.03, 0.85)
    g = np.clip((0.17 * tone_var + grain * 0.7) * seam, 0.02, 0.80)
    b = np.clip((0.085 * tone_var + grain * 0.4) * seam, 0.01, 0.75)
    wood_planks = save_np_image("wood_planks", np.stack([r, g, b, np.ones_like(r)], axis=-1))

    # 2. Fine honey-walnut wood for booths / bar / wainscoting (512x512)
    w2, h2 = 512, 512
    y2, x2 = np.mgrid[0:h2, 0:w2]
    wg = (
        np.sin((y2 + 4.0 * np.sin(x2 * 0.04)) * 0.55) * 0.028
        + np.sin(y2 * 0.22) * 0.018
        + (rng.random((h2, w2)) - 0.5) * 0.018
    )
    wr = np.clip(0.38 + wg, 0.08, 0.85)
    wg_c = np.clip(0.22 + wg * 0.65, 0.05, 0.75)
    wb = np.clip(0.11 + wg * 0.35, 0.03, 0.65)
    walnut_tex = save_np_image("walnut_wood", np.stack([wr, wg_c, wb, np.ones_like(wr)], axis=-1))

    # 3. Aged dusty-plum / muted mauve damask wallpaper with subtle mottling (512x512)
    u = (x2 / w2) * 2.0 * math.pi * 4.0
    v = (y2 / h2) * 2.0 * math.pi * 4.0
    ogee = np.cos(u) * np.cos(v) + 0.45 * np.cos(2 * u) * np.cos(2 * v)
    floral = np.exp(-((np.sin(u * 0.5) ** 2 + np.sin(v * 0.5) ** 2) * 3.5))
    motif = np.clip(0.5 + 0.35 * ogee + 0.25 * floral, 0.0, 1.0)
    age_blotch = 0.045 * np.sin(x2 * 0.018 + y2 * 0.012) * np.cos(x2 * 0.011 - y2 * 0.019)
    noise_d = (rng.random((h2, w2)) - 0.5) * 0.032 + age_blotch
    dr = np.clip(0.22 + 0.08 * motif + noise_d, 0.04, 0.70)
    dg = np.clip(0.11 + 0.04 * motif + noise_d * 0.6, 0.03, 0.50)
    db = np.clip(0.14 + 0.05 * motif + noise_d * 0.7, 0.04, 0.55)
    damask_tex = save_np_image("damask_plum", np.stack([dr, dg, db, np.ones_like(dr)], axis=-1))

    # 4. Deep burgundy velvet (512x512)
    weave = (np.sin(x2 * 1.4) * np.sin(y2 * 1.4)) * 0.012 + (rng.random((h2, w2)) - 0.5) * 0.028
    vr = np.clip(0.26 + weave, 0.05, 0.65)
    vg = np.clip(0.055 + weave * 0.35, 0.02, 0.30)
    vb = np.clip(0.080 + weave * 0.45, 0.02, 0.35)
    velvet_tex = save_np_image("burgundy_velvet", np.stack([vr, vg, vb, np.ones_like(vr)], axis=-1))

    # 5. Center area rug (faded dusty plum-burgundy with worn/scuffed corner patches matching starter concept!)
    margin = 22
    border = (x2 < margin) | (x2 >= w2 - margin) | (y2 < margin) | (y2 >= h2 - margin)
    inner_line = (
        ((x2 >= margin + 6) & (x2 < margin + 9))
        | ((x2 >= w2 - margin - 9) & (x2 < w2 - margin - 6))
        | ((y2 >= margin + 6) & (y2 < margin + 9))
        | ((y2 >= h2 - margin - 9) & (y2 < h2 - margin - 6))
    )
    edge_dist = np.minimum(np.minimum(x2, w2 - x2), np.minimum(y2, h2 - y2)) / float(w2)
    wear_patch = np.clip((0.18 - edge_dist) * 2.5, 0.0, 1.0) * np.clip(np.sin(x2 * 0.035) * np.cos(y2 * 0.032) + 0.35, 0.0, 1.0)
    pile = (rng.random((h2, w2)) - 0.5) * 0.038 + wear_patch * 0.09
    rr = np.where(border | inner_line, 0.18, 0.28) + pile
    rg = np.where(border | inner_line, 0.06, 0.095) + pile * 0.85
    rb = np.where(border | inner_line, 0.09, 0.13) + pile * 0.90
    rug_tex = save_np_image("burgundy_rug", np.stack([np.clip(rr, 0.03, 0.7), np.clip(rg, 0.02, 0.5), np.clip(rb, 0.03, 0.6), np.ones_like(rr)], axis=-1))

    # 6. Nero Marquina dark marble (512x512)
    vein1 = np.abs(np.sin(x2 * 0.022 + y2 * 0.018 + 2.5 * np.sin(x2 * 0.015 - y2 * 0.02)))
    vein = np.power(np.clip(1.0 - vein1 * 4.5, 0.0, 1.0), 3.0)
    mr = np.clip(0.055 + 0.44 * vein, 0.02, 0.85)
    mg = np.clip(0.055 + 0.38 * vein, 0.02, 0.80)
    mb = np.clip(0.060 + 0.26 * vein, 0.02, 0.70)
    marble_tex = save_np_image("nero_marble", np.stack([mr, mg, mb, np.ones_like(mr)], axis=-1))

    # 7. Jewel-toned Tiffany Stained-Glass Mosaic (256x256, finer cells + dark bronze lead)
    w3, h3 = 256, 256
    y3, x3 = np.mgrid[0:h3, 0:w3]
    cell = 16
    gx = (x3 // cell).astype(int)
    gy = (y3 // cell).astype(int)
    lead = ((x3 % cell) < 2) | ((y3 % cell) < 2)
    cell_hash = (gx * 13 + gy * 29 + (gx ^ gy) * 7) % 6
    palette = np.array([
        [0.95, 0.62, 0.14],  # rich amber
        [0.82, 0.16, 0.12],  # deep ruby
        [0.18, 0.58, 0.24],  # emerald green
        [0.96, 0.78, 0.28],  # warm gold
        [0.88, 0.34, 0.10],  # burnt orange
        [0.86, 0.68, 0.22],  # honey
    ])
    col = palette[cell_hash]
    col[lead] = [0.04, 0.03, 0.02]
    stained_tex = save_np_image("stained_glass", np.concatenate([col, np.ones((h3, w3, 1))], axis=-1))

    return {
        "wood_planks": wood_planks,
        "walnut": walnut_tex,
        "damask": damask_tex,
        "velvet": velvet_tex,
        "rug": rug_tex,
        "marble": marble_tex,
        "stained": stained_tex,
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


def add_cyl(name, loc, radius, depth, mat, segs=32, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cylinder_add(vertices=segs, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_cone(name, loc, r1, r2, depth, mat, segs=32, rot=(0, 0, 0), parent=None):
    bpy.ops.mesh.primitive_cone_add(vertices=segs, radius1=r1, radius2=r2, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    set_smooth(obj)
    if mat:
        obj.data.materials.append(mat)
    if parent:
        obj.parent = parent
    return obj


def add_sphere(name, loc, radius, mat, segs=32, rings=20, scale=(1, 1, 1), parent=None):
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


def build_room(mats):
    room = bpy.data.objects.new("Room_Starter", None)
    bpy.context.collection.objects.link(room)

    # Wood plank floor extended forward so camera sees generous hardwood foreground
    add_box("Floor_WoodPlanks", (0.0, -2.0, -0.05), (14.4, 15.6, 0.10), mats["wood_planks"], bevel=0.0, parent=room)

    # Center dusty-plum rectangular area rug sized cleanly under Option A 3.25m booths
    add_box("AreaRug_Burgundy", (0.0, -0.35, 0.006), (8.80, 6.20, 0.012), mats["rug"], bevel=0.004, parent=room, uv_01=True)

    # Ceiling
    add_box("Ceiling_Dark", (0.0, -2.0, 4.75), (14.6, 15.8, 0.12), mats["ceiling"], bevel=0.0, parent=room)

    # Back wall (Y = +4.95)
    add_box("Wall_Back_Damask", (0.0, 4.95, 2.38), (13.4, 0.12, 4.76), mats["damask_back"], bevel=0.0, parent=room)
    # Left wall (X = -6.20)
    add_box("Wall_Left_Damask", (-6.20, -2.0, 2.38), (0.12, 15.0, 4.76), mats["damask_side"], bevel=0.0, parent=room)
    # Right wall (X = +6.20)
    add_box("Wall_Right_Damask", (6.20, -2.0, 2.38), (0.12, 15.0, 4.76), mats["damask_side"], bevel=0.0, parent=room)

    # Wainscoting (height 1.18m) with recessed vertical panels + chair rail + baseboard
    def build_wainscot_wall(prefix, start_pt, end_pt, normal_dir, num_panels, rot_z):
        length = (Vector(end_pt) - Vector(start_pt)).length
        mid = (Vector(start_pt) + Vector(end_pt)) * 0.5
        n = Vector(normal_dir)
        add_box(f"{prefix}_Back", (mid.x + n.x * 0.03, mid.y + n.y * 0.03, 0.59), (length, 0.05, 1.18), mats["walnut_dark"], bevel=0.005, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Base", (mid.x + n.x * 0.055, mid.y + n.y * 0.055, 0.07), (length, 0.06, 0.14), mats["walnut"], bevel=0.008, rot=(0, 0, rot_z), parent=room)
        add_box(f"{prefix}_Rail", (mid.x + n.x * 0.065, mid.y + n.y * 0.065, 1.20), (length, 0.08, 0.07), mats["walnut"], bevel=0.010, rot=(0, 0, rot_z), parent=room)
        step = length / num_panels
        tangent = (Vector(end_pt) - Vector(start_pt)).normalized()
        for i in range(num_panels + 1):
            p = Vector(start_pt) + tangent * (i * step)
            add_box(f"{prefix}_Stile_{i}", (p.x + n.x * 0.055, p.y + n.y * 0.055, 0.62), (0.09, 0.04, 0.96), mats["walnut"], bevel=0.006, rot=(0, 0, rot_z), parent=room)

    build_wainscot_wall("Wainscot_Left", (-6.14, -8.4), (-6.14, 4.88), (1, 0, 0), 17, math.pi / 2)
    build_wainscot_wall("Wainscot_BackL", (-6.10, 4.89), (-1.45, 4.89), (0, -1, 0), 7, 0.0)
    build_wainscot_wall("Wainscot_BackR", (3.65, 4.89), (6.10, 4.89), (0, -1, 0), 4, 0.0)
    build_wainscot_wall("Wainscot_Right", (6.14, 4.88), (6.14, -8.4), (-1, 0, 0), 17, -math.pi / 2)

    # Back-right Staff Door (porthole) — leaf placed cleanly in front of wall/frame (no z-fighting!)
    sd_x, sd_y = 4.95, 4.85
    add_box("StaffDoor_JambL", (sd_x - 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_JambR", (sd_x + 0.45, sd_y - 0.02, 1.15), (0.08, 0.10, 2.30), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Header", (sd_x, sd_y - 0.02, 2.26), (0.98, 0.10, 0.09), mats["walnut"], bevel=0.008, parent=room)
    add_box("StaffDoor_Leaf", (sd_x, sd_y - 0.01, 1.12), (0.82, 0.06, 2.20), mats["walnut"], bevel=0.008, parent=room)
    add_cyl("StaffDoor_PortholeRim", (sd_x, sd_y - 0.05, 1.52), 0.13, 0.04, mats["brass"], segs=24, rot=(math.pi / 2, 0, 0), parent=room)
    add_cyl("StaffDoor_PortholeGlass", (sd_x, sd_y - 0.055, 1.52), 0.10, 0.04, mats["glass_dark"], segs=24, rot=(math.pi / 2, 0, 0), parent=room)

    # Right wall Double Entrance Doors + Hostess Podium (with recessed door panel molding!)
    dd_x, dd_y = 6.08, -0.55
    add_box("EntranceDoor_JambL", (dd_x - 0.02, dd_y - 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_JambR", (dd_x - 0.02, dd_y + 0.88, 1.32), (0.12, 0.10, 2.64), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_Header", (dd_x - 0.02, dd_y, 2.60), (0.12, 1.86, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafL", (dd_x - 0.01, dd_y - 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    add_box("EntranceDoor_LeafR", (dd_x - 0.01, dd_y + 0.42, 1.28), (0.06, 0.78, 2.50), mats["walnut_dark"], bevel=0.01, parent=room)
    for dy_off in (-0.42, 0.42):
        add_box(f"EntranceDoor_PanelTop_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 1.78), (0.03, 0.56, 0.92), mats["walnut"], bevel=0.006, parent=room)
        add_box(f"EntranceDoor_PanelBot_{dy_off}", (dd_x - 0.045, dd_y + dy_off, 0.68), (0.03, 0.56, 0.82), mats["walnut"], bevel=0.006, parent=room)
    add_cyl("EntranceDoor_HandleL", (dd_x - 0.07, dd_y - 0.08, 1.12), 0.020, 0.58, mats["brass"], parent=room)
    add_cyl("EntranceDoor_HandleR", (dd_x - 0.07, dd_y + 0.08, 1.12), 0.020, 0.58, mats["brass"], parent=room)

    # Hostess Podium in front of right wall (with recessed panel molding)
    pod_x, pod_y = 5.58, -1.95
    add_box("HostessPodium_Base", (pod_x, pod_y, 0.05), (0.64, 0.58, 0.10), mats["walnut"], bevel=0.01, parent=room)
    add_box("HostessPodium_Body", (pod_x, pod_y, 0.56), (0.56, 0.50, 0.94), mats["walnut"], bevel=0.012, parent=room)
    add_box("HostessPodium_Panel", (pod_x - 0.27, pod_y, 0.56), (0.03, 0.34, 0.68), mats["walnut_dark"], bevel=0.006, parent=room)
    add_box("HostessPodium_Top", (pod_x, pod_y, 1.06), (0.62, 0.56, 0.06), mats["walnut"], bevel=0.012, parent=room)

    # Wall Sconces (3 Left all visible in frame, 1 Back-Left above piano, 1 Right)
    sconce_specs = [
        ((-5.08, -1.6, 2.05), (0, 0, -math.pi / 2), (1, 0, 0)),
        ((-5.08, 0.6, 2.05), (0, 0, -math.pi / 2), (1, 0, 0)),
        ((-5.08, 2.7, 2.05), (0, 0, -math.pi / 2), (1, 0, 0)),
        ((-2.25, 4.38, 2.15), (0, 0, math.pi), (0, -1, 0)),
        ((5.08, 0.95, 2.05), (0, 0, math.pi / 2), (-1, 0, 0)),
    ]
    for idx, (pos, rot, nrm) in enumerate(sconce_specs):
        px, py, pz = pos
        nx, ny, nz = nrm
        add_cyl(f"Sconce_{idx}_Plate", (px, py, pz), 0.075, 0.03, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cyl(f"Sconce_{idx}_Arm", (px + nx * 0.09, py + ny * 0.09, pz - 0.02), 0.014, 0.16, mats["brass"], rot=(math.pi / 2, 0, rot[2]), parent=room)
        add_cone(f"Sconce_{idx}_Shade", (px + nx * 0.14, py + ny * 0.14, pz + 0.08), 0.055, 0.095, 0.19, mats["sconce_glow"], segs=24, parent=room)
        lt_data = bpy.data.lights.new(f"SconceLight_{idx}", type='POINT')
        lt_data.energy = 48.0
        lt_data.color = (1.0, 0.74, 0.42)
        lt_data.shadow_soft_size = 0.22
        lt_obj = bpy.data.objects.new(f"SconceLight_{idx}", lt_data)
        lt_obj.location = (px + nx * 0.24, py + ny * 0.24, pz + 0.12)
        lt_obj.parent = room
        bpy.context.collection.objects.link(lt_obj)

    return room


def build_pendants(mats):
    grp = bpy.data.objects.new("Ceiling_Pendants", None)
    bpy.context.collection.objects.link(grp)
    # 9 smooth brushed-brass dome pendant lights higher up in frame matching concept
    pendant_coords = [
        (-4.3, -1.8, 3.55), (-3.8, 1.5, 3.58),
        (-1.7, -1.7, 3.52), (-1.2, 1.4, 3.55),
        (0.6, -1.7, 3.52),  (1.15, 1.4, 3.55),
        (2.8, -1.7, 3.52),  (3.25, 1.4, 3.55),
        (4.5, -1.4, 3.55),
    ]
    for i, (px, py, pz) in enumerate(pendant_coords):
        rod_len = 4.45 - pz
        add_cyl(f"Pendant_{i}_Rod", (px, py, pz + rod_len * 0.5), 0.013, rod_len, mats["brass_dark"], segs=12, parent=grp)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=48, ring_count=20, radius=0.25, location=(px, py, pz))
        dome = bpy.context.active_object
        dome.name = f"Pendant_{i}_Dome"
        bm = bmesh.new()
        bm.from_mesh(dome.data)
        for v in list(bm.verts):
            if v.co.z < -0.02:
                bm.verts.remove(v)
        bm.to_mesh(dome.data)
        bm.free()
        dome.scale = (1.0, 1.0, 0.78)
        set_smooth(dome)
        dome.data.materials.append(mats["brass"])
        dome.parent = grp

        add_sphere(f"Pendant_{i}_Bulb", (px, py, pz - 0.02), 0.062, mats["sconce_glow"], segs=20, rings=14, parent=grp)
        lt_data = bpy.data.lights.new(f"PendantLight_{i}", type='POINT')
        lt_data.energy = 58.0
        lt_data.color = (1.0, 0.78, 0.48)
        lt_data.shadow_soft_size = 0.42
        lt_obj = bpy.data.objects.new(f"PendantLight_{i}", lt_data)
        lt_obj.location = (px, py, pz - 0.12)
        lt_obj.parent = grp
        bpy.context.collection.objects.link(lt_obj)


def build_upright_piano(mats):
    p = bpy.data.objects.new("Upright_Piano", None)
    bpy.context.collection.objects.link(p)
    p.location = (-4.85, 3.25, 0.0)
    p.rotation_euler = (0.0, 0.0, math.radians(-42.0))

    add_box("Piano_Body", (0.0, 0.12, 0.65), (1.44, 0.40, 1.30), mats["walnut"], bevel=0.015, parent=p)
    add_box("Piano_TopCap", (0.0, 0.12, 1.32), (1.50, 0.46, 0.06), mats["walnut"], bevel=0.012, parent=p)
    add_box("Piano_Keybed", (0.0, -0.14, 0.72), (1.44, 0.34, 0.08), mats["walnut"], bevel=0.01, parent=p)
    add_box("Piano_CheekL", (-0.68, -0.14, 0.80), (0.08, 0.34, 0.16), mats["walnut"], bevel=0.008, parent=p)
    add_box("Piano_CheekR", (0.68, -0.14, 0.80), (0.08, 0.34, 0.16), mats["walnut"], bevel=0.008, parent=p)
    add_box("Piano_LegL", (-0.62, -0.22, 0.35), (0.09, 0.10, 0.70), mats["walnut"], bevel=0.008, parent=p)
    add_box("Piano_LegR", (0.62, -0.22, 0.35), (0.09, 0.10, 0.70), mats["walnut"], bevel=0.008, parent=p)
    add_box("Piano_WhiteKeys", (0.0, -0.18, 0.77), (1.26, 0.22, 0.03), mats["ivory"], bevel=0.002, parent=p)
    for k in range(28):
        if k % 7 in (2, 6):
            continue
        kx = -0.58 + k * 0.043
        add_box(f"Piano_BlackKey_{k}", (kx, -0.14, 0.795), (0.022, 0.13, 0.025), mats["ebony"], bevel=0.002, parent=p)
    add_box("Piano_SheetMusic", (0.0, -0.02, 1.02), (0.38, 0.02, 0.24), mats["ivory"], bevel=0.002, rot=(math.radians(-16), 0, 0), parent=p)
    add_box("Piano_BenchTop", (0.0, -0.68, 0.47), (0.78, 0.34, 0.06), mats["walnut"], bevel=0.01, parent=p)
    for lx in (-0.32, 0.32):
        for ly in (-0.80, -0.56):
            add_box(f"Piano_BenchLeg_{lx}_{ly}", (lx, ly, 0.22), (0.055, 0.055, 0.44), mats["walnut"], bevel=0.006, parent=p)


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
    segs = 14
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
    add_cyl(f"{name}_Foil", (loc[0], loc[1], loc[2] + height * 0.90), radius * 0.41, height * 0.21, foil_mat, segs=12, parent=parent)
    add_cyl(f"{name}_Label", (loc[0], loc[1], loc[2] + height * 0.34), radius * 1.03, height * 0.28, label_mat, segs=14, parent=parent)
    return obj


def build_starter_bar(mats):
    bar = bpy.data.objects.new("Starter_Bar", None)
    bpy.context.collection.objects.link(bar)
    bx, by = 1.15, 4.35

    add_box("BackBar_Base", (bx, by + 0.30, 0.48), (4.65, 0.50, 0.96), mats["walnut"], bevel=0.012, parent=bar)
    add_box("BackBar_Back", (bx, by + 0.50, 1.85), (4.65, 0.08, 1.95), mats["walnut_dark"], bevel=0.008, parent=bar)
    add_box("BackBar_Crown", (bx, by + 0.28, 2.88), (4.85, 0.56, 0.16), mats["walnut"], bevel=0.015, parent=bar)
    for i, px in enumerate((-2.25, -0.75, 0.75, 2.25)):
        add_box(f"BackBar_Pilaster_{i}", (bx + px, by + 0.22, 1.88), (0.16, 0.36, 1.96), mats["walnut"], bevel=0.01, parent=bar)

    rng = random.Random(101)
    bottle_mats = [mats["bottle_amber"], mats["bottle_green"], mats["bottle_ruby"], mats["bottle_clear"]]
    for bay in range(3):
        cx = bx + (-1.50 + bay * 1.50)
        add_box(f"BackBar_Glow_{bay}", (cx, by + 0.44, 1.82), (1.30, 0.03, 1.65), mats["bar_backlight"], bevel=0.0, parent=bar)
        add_box(f"BackBar_CorbelL_{bay}", (cx - 0.56, by + 0.30, 2.58), (0.18, 0.24, 0.14), mats["walnut"], bevel=0.01, parent=bar)
        add_box(f"BackBar_CorbelR_{bay}", (cx + 0.56, by + 0.30, 2.58), (0.18, 0.24, 0.14), mats["walnut"], bevel=0.01, parent=bar)
        for sh in range(3):
            sz = 1.24 + sh * 0.46
            add_box(f"BackBar_Shelf_{bay}_{sh}", (cx, by + 0.32, sz), (1.32, 0.28, 0.04), mats["walnut"], bevel=0.006, parent=bar)
            for b in range(7):
                bot_x = cx - 0.54 + b * 0.18 + rng.uniform(-0.02, 0.02)
                bm_mat = bottle_mats[(bay * 7 + sh * 3 + b) % len(bottle_mats)]
                bh = rng.uniform(0.24, 0.34)
                brad = rng.uniform(0.032, 0.042)
                style = (bay + sh + b) % 4
                foil = mats["brass"] if (b % 2 == 0) else mats["velvet"]
                add_realistic_bottle(f"Bottle_{bay}_{sh}_{b}", (bot_x, by + 0.29, sz + 0.02), bh, brad, bm_mat, foil, mats["ivory"], style, bar)

    blt = bpy.data.lights.new("BackBar_AreaLight", type='AREA')
    blt.energy = 45.0
    blt.color = (1.0, 0.72, 0.34)
    blt.shape = 'RECTANGLE'
    blt.size = 4.0
    blt.size_y = 1.4
    blt_obj = bpy.data.objects.new("BackBar_AreaLight", blt)
    blt_obj.location = (bx, by + 0.15, 1.85)
    blt_obj.rotation_euler = (math.radians(90), 0, 0)
    blt_obj.parent = bar
    bpy.context.collection.objects.link(blt_obj)

    fy = by - 0.85
    add_box("FrontBar_Body", (bx, fy, 0.50), (4.60, 0.56, 1.00), mats["walnut"], bevel=0.014, parent=bar)
    add_box("FrontBar_Top", (bx, fy, 1.03), (4.76, 0.70, 0.07), mats["walnut"], bevel=0.012, parent=bar)
    add_box("FrontBar_FootRail", (bx, fy - 0.36, 0.10), (4.40, 0.05, 0.05), mats["brass"], bevel=0.01, parent=bar)
    for p_i in range(4):
        px = bx - 1.65 + p_i * 1.10
        add_box(f"FrontBar_Panel_{p_i}", (px, fy - 0.28, 0.52), (0.88, 0.04, 0.68), mats["walnut_dark"], bevel=0.008, parent=bar)
    add_box("Bar_Register", (bx - 1.95, fy, 1.15), (0.32, 0.28, 0.20), mats["brass_dark"], bevel=0.01, parent=bar)
    add_cyl("Bar_TapPost", (bx + 0.65, fy + 0.10, 1.18), 0.022, 0.24, mats["brass"], segs=16, parent=bar)

    for s_i, sx in enumerate((-1.45, -0.48, 0.48, 1.45)):
        st_x = bx + sx
        st_y = fy - 0.64
        add_cyl(f"BarStool_{s_i}_Base", (st_x, st_y, 0.02), 0.18, 0.04, mats["brass"], segs=24, parent=bar)
        add_cyl(f"BarStool_{s_i}_Stem", (st_x, st_y, 0.36), 0.032, 0.66, mats["brass"], segs=16, parent=bar)
        add_cyl(f"BarStool_{s_i}_Seat", (st_x, st_y, 0.72), 0.19, 0.10, mats["velvet"], segs=28, parent=bar)


def build_booth(idx, loc, has_ottomans, mats):
    b = bpy.data.objects.new(f"Booth_{idx}", None)
    bpy.context.collection.objects.link(b)
    b.location = loc

    bw = 3.25
    bd = 2.25
    add_box(f"Booth_{idx}_Plinth", (0.0, 0.0, 0.05), (bw + 0.08, bd + 0.06, 0.10), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_BackWall", (0.0, bd * 0.5 - 0.07, 0.56), (bw, 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_BackTopRail", (0.0, bd * 0.5 - 0.07, 1.06), (bw + 0.04, 0.18, 0.07), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideL", (-bw * 0.5 + 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideLTop", (-bw * 0.5 + 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideR", (bw * 0.5 - 0.07, -0.05, 0.56), (0.14, bd - 0.14, 0.96), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_SideRTop", (bw * 0.5 - 0.07, -0.08, 1.06), (0.18, bd - 0.20, 0.07), mats["walnut"], bevel=0.012, parent=b)
    for s_side in (-1, 1):
        ox_s = s_side * (bw * 0.5 + 0.005)
        for st_y in (-0.36, 0.22):
            add_box(f"Booth_{idx}_OuterStile_{s_side}_{st_y}", (ox_s, st_y, 0.56), (0.025, 0.06, 0.88), mats["walnut"], bevel=0.004, parent=b)

    add_box(f"Booth_{idx}_SeatBack", (0.0, bd * 0.5 - 0.40, 0.28), (bw - 0.30, 0.56, 0.24), mats["velvet"], bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatL", (-bw * 0.5 + 0.40, -0.20, 0.28), (0.52, bd - 0.56, 0.24), mats["velvet"], bevel=0.035, parent=b)
    add_box(f"Booth_{idx}_SeatR", (bw * 0.5 - 0.40, -0.20, 0.28), (0.52, bd - 0.56, 0.24), mats["velvet"], bevel=0.035, parent=b)

    num_back_ribs = 9
    rib_w = (bw - 0.34) / num_back_ribs
    for r_i in range(num_back_ribs):
        rx = -(bw - 0.34) * 0.5 + (r_i + 0.5) * rib_w
        add_box(f"Booth_{idx}_BackRib_{r_i}", (rx, bd * 0.5 - 0.22, 0.68), (rib_w - 0.025, 0.18, 0.58), mats["velvet"], bevel=0.035, parent=b)
    for side_sign, side_name in ((-1, "L"), (1, "R")):
        sx = side_sign * (bw * 0.5 - 0.22)
        for s_i in range(4):
            sy = bd * 0.5 - 0.56 - s_i * 0.38
            add_box(f"Booth_{idx}_SideRib_{side_name}_{s_i}", (sx, sy, 0.68), (0.18, 0.35, 0.58), mats["velvet"], bevel=0.035, parent=b)

    ty = -0.22
    add_box(f"Booth_{idx}_TableTop", (0.0, ty, 0.68), (1.28, 0.78, 0.045), mats["marble"], bevel=0.01, parent=b)
    add_box(f"Booth_{idx}_TableApron", (0.0, ty, 0.645), (1.30, 0.80, 0.035), mats["walnut"], bevel=0.008, parent=b)
    add_cyl(f"Booth_{idx}_TableCol", (0.0, ty, 0.36), 0.075, 0.56, mats["walnut"], segs=24, parent=b)
    add_cyl(f"Booth_{idx}_TableColRing", (0.0, ty, 0.36), 0.095, 0.04, mats["brass"], segs=24, parent=b)
    add_cyl(f"Booth_{idx}_TableFoot", (0.0, ty, 0.12), 0.24, 0.05, mats["brass_dark"], segs=28, parent=b)

    # Small warm table lamp + glasses + plates + candle
    add_cyl(f"Booth_{idx}_LampBase", (-0.42, ty + 0.16, 0.73), 0.045, 0.05, mats["brass"], segs=20, parent=b)
    add_cone(f"Booth_{idx}_LampShade", (-0.42, ty + 0.16, 0.83), 0.085, 0.060, 0.11, mats["lamp_amber"], segs=24, parent=b)
    tlt = bpy.data.lights.new(f"Booth_{idx}_TableLight", type='POINT')
    tlt.energy = 14.0
    tlt.color = (1.0, 0.76, 0.40)
    tlt.shadow_soft_size = 0.15
    tlt_obj = bpy.data.objects.new(f"Booth_{idx}_TableLight", tlt)
    tlt_obj.location = (-0.42, ty + 0.16, 0.86)
    tlt_obj.parent = b
    bpy.context.collection.objects.link(tlt_obj)

    for g_i, (gx, gy) in enumerate(((-0.14, ty + 0.08), (0.08, ty - 0.12), (0.28, ty + 0.14))):
        add_cyl(f"Booth_{idx}_GlassFoot_{g_i}", (gx, gy, 0.705), 0.022, 0.008, mats["bottle_clear"], segs=12, parent=b)
        add_cyl(f"Booth_{idx}_GlassStem_{g_i}", (gx, gy, 0.74), 0.005, 0.065, mats["bottle_clear"], segs=8, parent=b)
        add_cone(f"Booth_{idx}_GlassBowl_{g_i}", (gx, gy, 0.795), 0.010, 0.024, 0.055, mats["bottle_clear"], segs=14, parent=b)
    for p_i, (px_t, py_t) in enumerate(((-0.08, ty - 0.14), (0.18, ty + 0.06))):
        add_cyl(f"Booth_{idx}_Plate_{p_i}", (px_t, py_t, 0.71), 0.075, 0.012, mats["ivory"], segs=20, parent=b)
    add_cyl(f"Booth_{idx}_IceBucket", (0.36, ty - 0.06, 0.76), 0.052, 0.11, mats["brass"], segs=20, parent=b)

    # Square Fluted Walnut Pillar + Tiffany Stained-Glass Globe Lamp cleanly outside booth plinth
    px, py = -bw * 0.5 - 0.25, -bd * 0.5 + 0.16
    add_box(f"Booth_{idx}_PillarBase", (px, py, 0.05), (0.42, 0.42, 0.10), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCol", (px, py, 0.56), (0.32, 0.32, 0.92), mats["walnut"], bevel=0.012, parent=b)
    add_box(f"Booth_{idx}_PillarCap", (px, py, 1.05), (0.40, 0.40, 0.07), mats["walnut"], bevel=0.012, parent=b)
    add_cyl(f"Booth_{idx}_GlobeCollar", (px, py, 1.11), 0.08, 0.05, mats["brass"], segs=20, parent=b)
    add_sphere(f"Booth_{idx}_StainedGlobe", (px, py, 1.29), 0.18, mats["stained_glass"], segs=32, rings=20, parent=b)
    plt = bpy.data.lights.new(f"Booth_{idx}_GlobeLight", type='POINT')
    plt.energy = 20.0
    plt.color = (1.0, 0.74, 0.40)
    plt.shadow_soft_size = 0.22
    plt_obj = bpy.data.objects.new(f"Booth_{idx}_GlobeLight", plt)
    plt_obj.location = (px, py, 1.32)
    plt_obj.parent = b
    bpy.context.collection.objects.link(plt_obj)

    if has_ottomans:
        for o_i, ox in enumerate((-0.42, 0.42)):
            oy = -bd * 0.5 - 0.24
            add_box(f"Booth_{idx}_OttomanBase_{o_i}", (ox, oy, 0.06), (0.42, 0.42, 0.12), mats["walnut"], bevel=0.01, parent=b)
            add_box(f"Booth_{idx}_OttomanCushion_{o_i}", (ox, oy, 0.22), (0.44, 0.44, 0.22), mats["velvet"], bevel=0.045, parent=b)


def setup_camera_and_render():
    scene = bpy.context.scene
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 64
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.view_settings.view_transform = 'AgX'
    scene.view_settings.look = 'AgX - Medium High Contrast'
    scene.view_settings.exposure = 0.22

    world = bpy.data.worlds.new("CabaretWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs["Color"].default_value = (0.045, 0.028, 0.028, 1.0)
    bg.inputs["Strength"].default_value = 0.55

    # Pulled back & slightly wider to capture entire floor, ottomans, double doors, podium, and all sconces
    cam_data = bpy.data.cameras.new("MainCamera")
    cam_data.lens = 19.5
    cam_data.sensor_width = 36.0
    cam_obj = bpy.data.objects.new("MainCamera", cam_data)
    cam_obj.location = (0.0, -8.80, 4.25)
    direction = Vector((0.0, 0.45, 0.95)) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    bpy.context.collection.objects.link(cam_obj)
    scene.camera = cam_obj

    fill = bpy.data.lights.new("WarmRoomFill", type='AREA')
    fill.energy = 195.0
    fill.color = (1.0, 0.80, 0.60)
    fill.size = 8.0
    fill_obj = bpy.data.objects.new("WarmRoomFill", fill)
    fill_obj.location = (0.0, -3.5, 4.05)
    fill_obj.rotation_euler = (math.radians(32), 0, 0)
    bpy.context.collection.objects.link(fill_obj)


def main():
    clear_scene()
    texs = generate_textures()
    mats = {
        "wood_planks": make_mat("WoodPlanks_Mat", roughness=0.52, tex=texs["wood_planks"], tex_scale=(2.6, 2.6), bump_strength=0.22),
        "walnut": make_mat("Walnut_Mat", roughness=0.54, tex=texs["walnut"], tex_scale=(3.2, 3.2), bump_strength=0.10),
        "walnut_dark": make_mat("WalnutDark_Mat", base_color=(0.20, 0.11, 0.055, 1.0), roughness=0.58, tex=texs["walnut"], tex_scale=(2.5, 2.5), bump_strength=0.10),
        "damask_back": make_mat("DamaskBack_Mat", roughness=0.80, tex=texs["damask"], tex_scale=(4.6, 2.3), bump_strength=0.07),
        "damask_side": make_mat("DamaskSide_Mat", roughness=0.80, tex=texs["damask"], tex_scale=(4.8, 2.3), bump_strength=0.07),
        "velvet": make_mat("BurgundyVelvet_Mat", roughness=0.78, tex=texs["velvet"], tex_scale=(2.2, 2.2), bump_strength=0.10, sheen=0.65),
        "rug": make_mat("BurgundyRug_Mat", roughness=0.86, tex=texs["rug"], tex_scale=(1.0, 1.0), bump_strength=0.12),
        "marble": make_mat("NeroMarble_Mat", roughness=0.18, tex=texs["marble"], tex_scale=(1.0, 1.0), bump_strength=0.02),
        "stained_glass": make_mat("StainedGlass_Mat", roughness=0.22, tex=texs["stained"], tex_scale=(1.0, 1.0),
                                  emission_color=(1.0, 0.85, 0.65, 1.0), emission_strength=1.15),
        "brass": make_mat("BrushedBrass_Mat", base_color=(0.64, 0.45, 0.20, 1.0), roughness=0.30, metallic=0.88),
        "brass_dark": make_mat("AgedBrass_Mat", base_color=(0.40, 0.28, 0.12, 1.0), roughness=0.38, metallic=0.85),
        "sconce_glow": make_mat("SconceGlow_Mat", base_color=(1.0, 0.76, 0.36, 1.0), roughness=0.32,
                                emission_color=(1.0, 0.68, 0.26, 1.0), emission_strength=1.15),
        "lamp_amber": make_mat("LampAmber_Mat", base_color=(1.0, 0.66, 0.20, 1.0), roughness=0.32,
                               emission_color=(1.0, 0.64, 0.18, 1.0), emission_strength=1.45),
        "bar_backlight": make_mat("BarBacklight_Mat", base_color=(0.76, 0.36, 0.08, 1.0), roughness=0.45,
                                  emission_color=(0.78, 0.38, 0.08, 1.0), emission_strength=0.20),
        "ceiling": make_mat("Ceiling_Mat", base_color=(0.10, 0.06, 0.05, 1.0), roughness=0.85),
        "ivory": make_mat("PianoIvory_Mat", base_color=(0.92, 0.90, 0.84, 1.0), roughness=0.25),
        "ebony": make_mat("PianoEbony_Mat", base_color=(0.04, 0.04, 0.04, 1.0), roughness=0.30),
        "glass_dark": make_mat("GlassDark_Mat", base_color=(0.12, 0.14, 0.16, 1.0), roughness=0.12, metallic=0.2),
        "bottle_amber": make_mat("BottleAmber_Mat", base_color=(0.74, 0.34, 0.06, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_green": make_mat("BottleGreen_Mat", base_color=(0.10, 0.42, 0.14, 1.0), roughness=0.05, metallic=0.02, transmission=0.80, coat=0.75),
        "bottle_ruby": make_mat("BottleRuby_Mat", base_color=(0.68, 0.08, 0.10, 1.0), roughness=0.05, metallic=0.02, transmission=0.76, coat=0.75),
        "bottle_clear": make_mat("BottleClear_Mat", base_color=(0.84, 0.92, 0.98, 1.0), roughness=0.04, metallic=0.05, transmission=0.86, coat=0.80),
    }

    build_room(mats)
    build_pendants(mats)
    build_upright_piano(mats)
    build_starter_bar(mats)

    build_booth(1, (-2.15, -1.70, 0.0), True, mats)
    build_booth(2, (2.15, -1.70, 0.0), True, mats)
    build_booth(3, (-2.05, 1.05, 0.0), False, mats)
    build_booth(4, (2.10, 1.05, 0.0), False, mats)

    setup_camera_and_render()

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.context.scene.render.filepath = RENDER_PATH
    bpy.ops.render.render(write_still=True)
    bpy.ops.export_scene.gltf(filepath=GLB_PATH, export_format='GLB', export_texcoords=True, export_normals=True)
    print(f"DONE PASS 2: {RENDER_PATH} and {GLB_PATH}")


if __name__ == "__main__":
    main()
