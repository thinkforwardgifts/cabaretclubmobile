import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def get_or_create_collection(name, parent=None):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    if parent is None:
        bpy.context.scene.collection.children.link(col)
    else:
        parent.children.link(col)
    return col


def link_obj_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def set_smooth_shading(obj):
    if obj.type != 'MESH':
        return
    for poly in obj.data.polygons:
        poly.use_smooth = True


def apply_all_transforms(obj):
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    obj.select_set(False)


def make_simple_mat(name, color, roughness=0.5, metallic=0.0, alpha=1.0, specular=0.5):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = nt.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color[:3], 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Alpha" in bsdf.inputs:
            bsdf.inputs["Alpha"].default_value = alpha
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = specular
    return mat


def create_ring_verts(bm, center, rx, ry, segments=24, tilt_x=0.0, front_push=0.0, back_push=0.0):
    """Create a ring of vertices in XY plane around center, facing -Y as front."""
    verts = []
    rot = Matrix.Rotation(tilt_x, 3, 'X')
    for i in range(segments):
        ang = (2.0 * math.pi * i) / segments
        # Start at -Y (front center) and go counter-clockwise
        x = math.sin(ang) * rx
        y = -math.cos(ang) * ry
        if y < 0:
            y -= front_push * (-y / max(ry, 1e-5))
        else:
            y += back_push * (y / max(ry, 1e-5))
        p = Vector(center) + rot @ Vector((x, y, 0.0))
        verts.append(bm.verts.new(p))
    return verts


def bridge_rings(bm, ring_a, ring_b):
    n = len(ring_a)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((ring_a[i], ring_a[j], ring_b[j], ring_b[i]))


def build_body(col_body):
    """
    Build CH_Hostess01_Yuzuki_Body:
    All-quad stylized female body in A-pose, Z=0 at shoe sole, facing -Y.
    Includes torso, legs, arms, and articulated 5-finger hands.
    """
    bm = bmesh.new()
    segs = 24

    # Torso profile from pelvis/crotch to neck base
    # (z, y_offset, rx, ry, tilt_x, front_push, back_push)
    torso_profile = [
        (0.790,  0.005, 0.068, 0.068, 0.00, 0.000, 0.000),  # lower pelvis / hip transition
        (0.835,  0.008, 0.128, 0.090, 0.00, 0.002, 0.012),  # hip / glute fullness
        (0.880,  0.005, 0.132, 0.088, 0.00, 0.002, 0.010),  # iliac crest / hip joint loop
        (0.935,  0.002, 0.110, 0.075, 0.00, 0.000, 0.004),  # lower waist
        (0.995,  0.000, 0.092, 0.066, 0.00, 0.000, 0.002),  # natural waist (slim)
        (1.055,  0.002, 0.100, 0.072, 0.00, 0.002, 0.002),  # ribcage lower
        (1.115,  0.002, 0.112, 0.078, 0.00, 0.004, 0.002),  # underbust
        (1.165, -0.002, 0.122, 0.088, 0.00, 0.022, 0.002),  # bust peak
        (1.215,  0.000, 0.118, 0.080, 0.00, 0.012, 0.000),  # upper bust
        (1.270,  0.002, 0.122, 0.070, 0.00, 0.002, 0.000),  # chest / axillary line
        (1.320,  0.005, 0.110, 0.060, 0.00, 0.000, 0.000),  # shoulder / clavicle base
        (1.355,  0.005, 0.056, 0.048, 0.00, 0.000, 0.000),  # neck base
        (1.390,  0.003, 0.044, 0.042, 0.00, 0.000, 0.000),  # mid neck
        (1.425,  0.000, 0.043, 0.043, 0.00, 0.000, 0.000),  # top neck (matches head)
    ]

    torso_rings = []
    for z, y_off, rx, ry, tilt, fp, bp in torso_profile:
        r = create_ring_verts(bm, (0.0, y_off, z), rx, ry, segs, tilt, fp, bp)
        torso_rings.append(r)

    for i in range(len(torso_rings) - 1):
        bridge_rings(bm, torso_rings[i], torso_rings[i + 1])

    # Cap bottom pelvis cleanly with quads (grid fill style)
    bot_ring = torso_rings[0]
    c_bot = bm.verts.new((0.0, 0.005, 0.772))
    for i in range(0, segs, 2):
        i1 = (i + 1) % segs
        i2 = (i + 2) % segs
        bm.faces.new((bot_ring[i2], bot_ring[i1], bot_ring[i], c_bot))

    # Sculpt subtle bust cleavage & sternum contour on the bust rings (indices 6, 7, 8)
    for r_idx, depth in [(6, 0.006), (7, 0.014), (8, 0.007)]:
        ring = torso_rings[r_idx]
        # index 0 is center front (-Y); indices 1,2 and segs-1,segs-2 are left/right breast mounds
        ring[0].co.y += depth * 0.9  # indent sternum slightly
        for idx in (2, 3, segs - 2, segs - 3):
            ring[idx].co.y -= depth * 1.15  # push breast mounds forward

    # Build Left & Right Legs (all-quad, proper knee/ankle joint loops)
    leg_segs = 16
    # (z, x_center, y_center, rx, ry)
    leg_profile = [
        (0.815, 0.068,  0.005, 0.064, 0.068),  # upper thigh root (tucked cleanly into pelvis)
        (0.750, 0.068,  0.004, 0.062, 0.064),  # upper thigh
        (0.620, 0.064,  0.002, 0.052, 0.054),  # mid thigh
        (0.495, 0.060,  0.000, 0.042, 0.044),  # above knee (loop 1)
        (0.455, 0.058, -0.003, 0.039, 0.042),  # knee center (loop 2)
        (0.415, 0.057,  0.002, 0.038, 0.041),  # below knee (loop 3)
        (0.320, 0.055,  0.006, 0.041, 0.044),  # upper calf
        (0.220, 0.053,  0.005, 0.033, 0.036),  # lower calf
        (0.145, 0.052,  0.002, 0.026, 0.028),  # above ankle (loop 1)
        (0.115, 0.052,  0.002, 0.025, 0.027),  # ankle center (loop 2)
        (0.082, 0.052, -0.015, 0.024, 0.036),  # instep
        (0.040, 0.052, -0.048, 0.025, 0.045),  # forefoot inside pump
        (0.014, 0.052, -0.075, 0.018, 0.028),  # toe cap
    ]

    for side in (-1.0, 1.0):
        l_rings = []
        for z, xc, yc, rx, ry in leg_profile:
            r = create_ring_verts(bm, (side * xc, yc, z), rx, ry, leg_segs)
            l_rings.append(r)
        for i in range(len(l_rings) - 1):
            bridge_rings(bm, l_rings[i], l_rings[i + 1])
        # Quad cap top & toe
        top_r = l_rings[0]
        c_top = bm.verts.new((side * 0.068, 0.005, 0.830))
        for i in range(0, leg_segs, 2):
            bm.faces.new((top_r[i], top_r[(i + 1) % leg_segs], top_r[(i + 2) % leg_segs], c_top))
        toe_r = l_rings[-1]
        c_toe = bm.verts.new((side * 0.052, -0.105, 0.012))
        for i in range(0, leg_segs, 2):
            bm.faces.new((toe_r[(i + 2) % leg_segs], toe_r[(i + 1) % leg_segs], toe_r[i], c_toe))

    # Build Left & Right Arms + Hands (A-pose ~32 deg down, palms slightly inward/forward)
    arm_segs = 14
    # Path points along right arm (+X), mirrored for -X
    # (pos_vec, rx, ry)
    arm_stations = [
        (Vector((0.112,  0.005, 1.318)), 0.044, 0.044),  # shoulder root (tucked into torso)
        (Vector((0.150,  0.006, 1.310)), 0.042, 0.042),  # deltoid outer (loop 1)
        (Vector((0.185,  0.003, 1.285)), 0.037, 0.038),  # deltoid lower (loop 2)
        (Vector((0.265, -0.002, 1.220)), 0.033, 0.034),  # mid upper arm
        (Vector((0.325, -0.005, 1.170)), 0.029, 0.030),  # above elbow (loop 1)
        (Vector((0.348, -0.006, 1.150)), 0.028, 0.029),  # elbow center (loop 2)
        (Vector((0.372, -0.010, 1.130)), 0.029, 0.030),  # below elbow (loop 3)
        (Vector((0.435, -0.022, 1.070)), 0.026, 0.028),  # mid forearm
        (Vector((0.488, -0.032, 1.015)), 0.021, 0.023),  # above wrist (loop 1)
        (Vector((0.506, -0.036, 0.996)), 0.020, 0.022),  # wrist (loop 2)
        (Vector((0.528, -0.040, 0.968)), 0.018, 0.030),  # palm base
        (Vector((0.552, -0.044, 0.938)), 0.015, 0.032),  # mid palm
        (Vector((0.568, -0.046, 0.916)), 0.012, 0.028),  # knuckles
    ]

    for side in (1.0, -1.0):
        a_rings = []
        for idx, (pos, rx, ry) in enumerate(arm_stations):
            p = Vector((side * pos.x, pos.y, pos.z))
            if idx < len(arm_stations) - 1:
                nxt = arm_stations[idx + 1][0]
                tangent = Vector((side * (nxt.x - pos.x), nxt.y - pos.y, nxt.z - pos.z)).normalized()
            else:
                prv = arm_stations[idx - 1][0]
                tangent = Vector((side * (pos.x - prv.x), pos.y - prv.y, pos.z - prv.z)).normalized()

            # Construct local frame where local Z = tangent, local X = palm thickness, local Y = palm width
            up_ref = Vector((0.0, 1.0, 0.0))
            local_x = up_ref.cross(tangent).normalized()
            local_y = tangent.cross(local_x).normalized()

            ring = []
            for k in range(arm_segs):
                ang = (2.0 * math.pi * k) / arm_segs
                offset = local_x * (math.cos(ang) * rx) + local_y * (math.sin(ang) * ry)
                ring.append(bm.verts.new(p + offset))
            a_rings.append(ring)

        for i in range(len(a_rings) - 1):
            if side > 0:
                bridge_rings(bm, a_rings[i], a_rings[i + 1])
            else:
                bridge_rings(bm, a_rings[i + 1], a_rings[i])

        # Cap shoulder root
        s_ring = a_rings[0]
        c_sh = bm.verts.new((side * 0.095, 0.005, 1.320))
        for k in range(0, arm_segs, 2):
            k1, k2 = (k + 1) % arm_segs, (k + 2) % arm_segs
            if side > 0:
                bm.faces.new((s_ring[k2], s_ring[k1], s_ring[k], c_sh))
            else:
                bm.faces.new((s_ring[k], s_ring[k1], s_ring[k2], c_sh))

        # Cap knuckles
        k_ring = a_rings[-1]
        c_kn = bm.verts.new((side * 0.576, -0.047, 0.908))
        for k in range(0, arm_segs, 2):
            k1, k2 = (k + 1) % arm_segs, (k + 2) % arm_segs
            if side > 0:
                bm.faces.new((k_ring[k], k_ring[k1], k_ring[k2], c_kn))
            else:
                bm.faces.new((k_ring[k2], k_ring[k1], k_ring[k], c_kn))

        # Add 5 clean quad fingers (thumb + 4 fingers)
        # (base_pos, tip_pos, radius)
        fingers = [
            (Vector((side * 0.532, -0.058, 0.955)), Vector((side * 0.536, -0.075, 0.918)), 0.0065),  # thumb
            (Vector((side * 0.562, -0.058, 0.916)), Vector((side * 0.585, -0.068, 0.870)), 0.0052),  # index
            (Vector((side * 0.568, -0.049, 0.913)), Vector((side * 0.594, -0.056, 0.862)), 0.0054),  # middle
            (Vector((side * 0.567, -0.040, 0.915)), Vector((side * 0.591, -0.045, 0.868)), 0.0050),  # ring
            (Vector((side * 0.563, -0.032, 0.920)), Vector((side * 0.582, -0.035, 0.880)), 0.0044),  # pinky
        ]
        f_segs = 8
        for f_base, f_tip, f_rad in fingers:
            f_dir = (f_tip - f_base).normalized()
            up_r = Vector((0.0, 0.0, 1.0)) if abs(f_dir.z) < 0.9 else Vector((1.0, 0.0, 0.0))
            fx = up_r.cross(f_dir).normalized()
            fy = f_dir.cross(fx).normalized()
            f_rings = []
            for t, rad_scale in [(0.0, 1.05), (0.38, 0.92), (0.72, 0.82), (0.96, 0.65)]:
                fp = f_base.lerp(f_tip, t)
                fr = []
                for m in range(f_segs):
                    ang = (2.0 * math.pi * m) / f_segs
                    fr.append(bm.verts.new(fp + fx * (math.cos(ang) * f_rad * rad_scale) + fy * (math.sin(ang) * f_rad * rad_scale)))
                f_rings.append(fr)
            for i in range(len(f_rings) - 1):
                bridge_rings(bm, f_rings[i], f_rings[i + 1])
            # Quad cap base and tip
            c_fb = bm.verts.new(f_base - f_dir * 0.004)
            c_ft = bm.verts.new(f_tip + f_dir * 0.003)
            for m in range(0, f_segs, 2):
                m1, m2 = (m + 1) % f_segs, (m + 2) % f_segs
                bm.faces.new((f_rings[0][m2], f_rings[0][m1], f_rings[0][m], c_fb))
                bm.faces.new((f_rings[-1][m], f_rings[-1][m1], f_rings[-1][m2], c_ft))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Body_Mesh")
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Body", mesh)
    link_obj_to_collection(obj, col_body)
    set_smooth_shading(obj)

    sub = obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    skin_mat = make_simple_mat("MAT_Hostess01_Skin", (0.95, 0.78, 0.69), roughness=0.48, specular=0.35)
    obj.data.materials.append(skin_mat)
    return obj


def build_head_and_face(col_head):
    """
    Build CH_Hostess01_Yuzuki_Head_Face with anime-stylized facial structure,
    plus Eyes_Iris, Eyes_Cornea, Eyelashes, and Eyebrows.
    """
    bm = bmesh.new()
    segs = 32

    # Head/Cranium loft from neck top (Z=1.425) to crown (Z=1.640)
    # (z, y_center, rx, ry)
    head_profile = [
        (1.422,  0.000, 0.043, 0.043),  # neck join
        (1.434, -0.012, 0.048, 0.056),  # under-chin / jawline start
        (1.450, -0.015, 0.058, 0.068),  # chin / lower jaw
        (1.472, -0.012, 0.066, 0.075),  # mouth / lower cheek
        (1.500, -0.008, 0.071, 0.080),  # mid cheek / nose level
        (1.528, -0.004, 0.072, 0.083),  # eye / temple level
        (1.558,  0.000, 0.072, 0.084),  # brow / forehead
        (1.590,  0.004, 0.068, 0.081),  # upper forehead
        (1.618,  0.006, 0.054, 0.066),  # upper cranium
        (1.635,  0.006, 0.032, 0.040),  # crown ring
    ]

    h_rings = []
    for z, yc, rx, ry in head_profile:
        r = create_ring_verts(bm, (0.0, yc, z), rx, ry, segs)
        h_rings.append(r)

    for i in range(len(h_rings) - 1):
        bridge_rings(bm, h_rings[i], h_rings[i + 1])

    # Quad cap crown
    top_r = h_rings[-1]
    c_crown = bm.verts.new((0.0, 0.006, 1.642))
    for i in range(0, segs, 2):
        bm.faces.new((top_r[i], top_r[(i + 1) % segs], top_r[(i + 2) % segs], c_crown))

    # Quad cap neck bottom
    bot_r = h_rings[0]
    c_neck = bm.verts.new((0.0, 0.000, 1.418))
    for i in range(0, segs, 2):
        bm.faces.new((bot_r[(i + 2) % segs], bot_r[(i + 1) % segs], bot_r[i], c_neck))

    # Sculpt delicate anime facial features on the front vertices (ang near 0 -> y < 0)
    for v in bm.verts:
        x, y, z = v.co.x, v.co.y, v.co.z
        if y < -0.02:
            # Gentle V-taper for anime chin & jaw
            if 1.430 <= z <= 1.462:
                chin_factor = math.exp(-((x / 0.035) ** 2)) * (1.0 - (z - 1.430) / 0.040)
                v.co.y -= 0.010 * max(0.0, chin_factor)
                if abs(x) > 0.025 and z < 1.475:
                    v.co.x *= 0.90  # taper jaw inward

            # Subtle cute anime nose ridge
            if 1.478 <= z <= 1.520 and abs(x) < 0.015:
                nose_w = math.exp(-((x / 0.008) ** 2)) * math.exp(-(((z - 1.494) / 0.014) ** 2))
                v.co.y -= 0.013 * nose_w

            # Slight eye socket recess for clean anime eye placement
            for ex in (-0.030, 0.030):
                d_eye = math.sqrt(((x - ex) / 0.017) ** 2 + ((z - 1.522) / 0.013) ** 2)
                if d_eye < 1.0:
                    v.co.y += 0.006 * (1.0 - d_eye * d_eye)

            # Subtle lip curve
            if 1.456 <= z <= 1.470 and abs(x) < 0.018:
                lip_w = math.exp(-((x / 0.011) ** 2)) * math.exp(-(((z - 1.463) / 0.005) ** 2))
                v.co.y -= 0.003 * lip_w

    # Add delicate anime ears
    for side in (-1.0, 1.0):
        ear_bm = bmesh.new()
        bmesh.ops.create_uvsphere(ear_bm, u_segments=10, v_segments=8, radius=0.015)
        for ev in ear_bm.verts:
            ev.co.x *= 0.42
            ev.co.y *= 0.85
            ev.co.z *= 1.45
            ev.co = Euler((0.0, side * 0.25, side * -0.30), 'XYZ').to_matrix() @ ev.co
            ev.co += Vector((side * 0.070, 0.004, 1.505))
        # Transfer into main bm
        v_map = {}
        for ev in ear_bm.verts:
            v_map[ev] = bm.verts.new(ev.co)
        for ef in ear_bm.faces:
            bm.faces.new([v_map[v] for v in ef.verts])
        ear_bm.free()

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    head_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Head_Face_Mesh")
    bm.to_mesh(head_mesh)
    bm.free()

    head_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Head_Face", head_mesh)
    link_obj_to_collection(head_obj, col_head)
    set_smooth_shading(head_obj)
    sub = head_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    skin_mat = make_simple_mat("MAT_Hostess01_Skin", (0.95, 0.78, 0.69), roughness=0.48, specular=0.35)
    head_obj.data.materials.append(skin_mat)

    # --- Eyes (Iris + Sclera) ---
    bm_eye = bmesh.new()
    for side in (-1.0, 1.0):
        # Slightly curved almond-oval anime eye surface
        cx, cy, cz = side * 0.030, -0.075, 1.522
        rings = []
        for r_idx, (rad_frac, y_off) in enumerate([(0.0, 0.002), (0.35, 0.0015), (0.68, 0.0005), (1.0, -0.002)]):
            if r_idx == 0:
                c_v = bm_eye.verts.new((cx, cy + y_off, cz))
                rings.append([c_v])
            else:
                ring = []
                for k in range(16):
                    ang = (2.0 * math.pi * k) / 16
                    ex = cx + math.cos(ang) * 0.0155 * rad_frac
                    ez = cz + math.sin(ang) * 0.0125 * rad_frac
                    ey = cy + y_off + 0.004 * (rad_frac ** 2)
                    ring.append(bm_eye.verts.new((ex, ey, ez)))
                rings.append(ring)
        # Connect center fan (quads via pairs) & outer rings
        c_v = rings[0][0]
        for k in range(0, 16, 2):
            k1, k2 = (k + 1) % 16, (k + 2) % 16
            bm_eye.faces.new((c_v, rings[1][k], rings[1][k1], rings[1][k2]))
        for r_i in range(1, len(rings) - 1):
            bridge_rings(bm_eye, rings[r_i], rings[r_i + 1])

    bmesh.ops.recalc_face_normals(bm_eye, faces=bm_eye.faces)
    eye_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Eyes_Iris_Mesh")
    bm_eye.to_mesh(eye_mesh)
    bm_eye.free()

    eye_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Eyes_Iris", eye_mesh)
    link_obj_to_collection(eye_obj, col_head)
    set_smooth_shading(eye_obj)
    iris_mat = make_simple_mat("MAT_Hostess01_Eye_Iris", (0.42, 0.23, 0.16), roughness=0.25, specular=0.6)
    eye_obj.data.materials.append(iris_mat)

    # --- Cornea Specular Dome ---
    bm_cor = bmesh.new()
    for side in (-1.0, 1.0):
        cx, cy, cz = side * 0.030, -0.0765, 1.522
        rings = []
        for r_idx, (rad_frac, y_off) in enumerate([(0.0, -0.0025), (0.45, -0.0018), (0.85, 0.0), (1.0, 0.002)]):
            if r_idx == 0:
                rings.append([bm_cor.verts.new((cx, cy + y_off, cz))])
            else:
                ring = []
                for k in range(16):
                    ang = (2.0 * math.pi * k) / 16
                    ex = cx + math.cos(ang) * 0.0158 * rad_frac
                    ez = cz + math.sin(ang) * 0.0128 * rad_frac
                    ey = cy + y_off + 0.003 * (rad_frac ** 2)
                    ring.append(bm_cor.verts.new((ex, ey, ez)))
                rings.append(ring)
        c_v = rings[0][0]
        for k in range(0, 16, 2):
            k1, k2 = (k + 1) % 16, (k + 2) % 16
            bm_cor.faces.new((c_v, rings[1][k], rings[1][k1], rings[1][k2]))
        for r_i in range(1, len(rings) - 1):
            bridge_rings(bm_cor, rings[r_i], rings[r_i + 1])

    bmesh.ops.recalc_face_normals(bm_cor, faces=bm_cor.faces)
    cor_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Eyes_Cornea_Mesh")
    bm_cor.to_mesh(cor_mesh)
    bm_cor.free()

    cor_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Eyes_Cornea", cor_mesh)
    link_obj_to_collection(cor_obj, col_head)
    set_smooth_shading(cor_obj)
    cor_mat = make_simple_mat("MAT_Hostess01_Eye_Cornea", (1.0, 1.0, 1.0), roughness=0.03, alpha=0.14, specular=1.0)
    cor_obj.data.materials.append(cor_mat)

    # --- Eyelashes ---
    bm_lash = bmesh.new()
    for side in (-1.0, 1.0):
        cx, cy, cz = side * 0.030, -0.078, 1.523
        pts = 10
        row_in, row_out = [], []
        for i in range(pts):
            t = i / (pts - 1)
            ang = math.pi * (0.05 + 0.90 * t)  # upper arch
            # slightly wider outer flick
            flick = 0.0028 if (side > 0 and t < 0.25) or (side < 0 and t > 0.75) else 0.0
            lx = cx + math.cos(ang) * (0.017 + flick)
            lz = cz + math.sin(ang) * 0.0135
            ly = cy + 0.004 * (math.cos(ang) ** 2)
            row_in.append(bm_lash.verts.new((lx, ly + 0.002, lz - 0.0012)))
            row_out.append(bm_lash.verts.new((lx, ly - 0.0025, lz + 0.0018)))
        for i in range(pts - 1):
            bm_lash.faces.new((row_in[i], row_in[i + 1], row_out[i + 1], row_out[i]))

    bmesh.ops.recalc_face_normals(bm_lash, faces=bm_lash.faces)
    lash_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Eyelashes_Mesh")
    bm_lash.to_mesh(lash_mesh)
    bm_lash.free()

    lash_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Eyelashes", lash_mesh)
    link_obj_to_collection(lash_obj, col_head)
    set_smooth_shading(lash_obj)
    sol_l = lash_obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol_l.thickness = 0.0012
    lash_mat = make_simple_mat("MAT_Hostess01_Lash_Brow", (0.18, 0.09, 0.06), roughness=0.45)
    lash_obj.data.materials.append(lash_mat)

    # --- Eyebrows ---
    bm_brow = bmesh.new()
    for side in (-1.0, 1.0):
        cx, cy, cz = side * 0.030, -0.079, 1.545
        pts = 8
        row_b, row_t = [], []
        for i in range(pts):
            t = i / (pts - 1)
            bx = cx + side * (-0.014 + 0.030 * t)
            bz = cz + 0.0035 * math.sin(math.pi * t) - 0.002 * t
            by = cy + 0.007 * (t ** 2)
            thick = 0.0016 * (1.0 - 0.45 * t)
            row_b.append(bm_brow.verts.new((bx, by, bz - thick)))
            row_t.append(bm_brow.verts.new((bx, by, bz + thick)))
        for i in range(pts - 1):
            if side > 0:
                bm_brow.faces.new((row_b[i], row_b[i + 1], row_t[i + 1], row_t[i]))
            else:
                bm_brow.faces.new((row_b[i + 1], row_b[i], row_t[i], row_t[i + 1]))

    bmesh.ops.recalc_face_normals(bm_brow, faces=bm_brow.faces)
    brow_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Eyebrows_Mesh")
    bm_brow.to_mesh(brow_mesh)
    bm_brow.free()

    brow_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Eyebrows", brow_mesh)
    link_obj_to_collection(brow_obj, col_head)
    set_smooth_shading(brow_obj)
    sol_b = brow_obj.modifiers.new("Solidify", 'SOLIDIFY')
    sol_b.thickness = 0.001
    brow_obj.data.materials.append(lash_mat)

    return head_obj, eye_obj, cor_obj, lash_obj, brow_obj


def build_shoes(col_shoes):
    """
    Build CH_Hostess01_Yuzuki_Shoes:
    Classic champagne-blush pointed-toe pumps, Z=0.0 at sole bottom.
    """
    bm = bmesh.new()
    segs = 16

    for side in (-1.0, 1.0):
        xc = side * 0.052
        # Pump upper shell from heel cup to pointed toe
        # (y_center, z_center, rx, rz)
        shoe_profile = [
            ( 0.028, 0.088, 0.025, 0.024),  # heel collar back
            ( 0.005, 0.078, 0.028, 0.024),  # heel cup
            (-0.025, 0.054, 0.029, 0.020),  # arch / low-cut vamp
            (-0.058, 0.028, 0.030, 0.017),  # ball of foot
            (-0.092, 0.016, 0.023, 0.013),  # toe taper
            (-0.122, 0.010, 0.010, 0.008),  # pointed toe tip
        ]
        s_rings = []
        for yc, zc, rx, rz in shoe_profile:
            ring = []
            for k in range(segs):
                ang = (2.0 * math.pi * k) / segs
                px = xc + math.cos(ang) * rx
                pz = zc + math.sin(ang) * rz
                ring.append(bm.verts.new((px, yc, pz)))
            s_rings.append(ring)

        for i in range(len(s_rings) - 1):
            bridge_rings(bm, s_rings[i], s_rings[i + 1])

        # Cap back & pointed toe tip with quads
        c_back = bm.verts.new((xc, 0.035, 0.088))
        c_tip = bm.verts.new((xc, -0.130, 0.009))
        for k in range(0, segs, 2):
            k1, k2 = (k + 1) % segs, (k + 2) % segs
            bm.faces.new((s_rings[0][k2], s_rings[0][k1], s_rings[0][k], c_back))
            bm.faces.new((s_rings[-1][k], s_rings[-1][k1], s_rings[-1][k2], c_tip))

        # Stiletto heel post from heel cup (Z=0.064) down to Z=0.000
        h_segs = 8
        heel_profile = [
            (0.022, 0.066, 0.010, 0.011),
            (0.024, 0.035, 0.006, 0.007),
            (0.025, 0.000, 0.005, 0.006),
        ]
        h_rings = []
        for yc, zc, rx, ry in heel_profile:
            h_rings.append(create_ring_verts(bm, (xc, yc, zc), rx, ry, h_segs))
        for i in range(len(h_rings) - 1):
            bridge_rings(bm, h_rings[i], h_rings[i + 1])
        c_hb = bm.verts.new((xc, 0.025, 0.000))
        c_ht = bm.verts.new((xc, 0.022, 0.070))
        for k in range(0, h_segs, 2):
            k1, k2 = (k + 1) % h_segs, (k + 2) % h_segs
            bm.faces.new((h_rings[-1][k2], h_rings[-1][k1], h_rings[-1][k], c_hb))
            bm.faces.new((h_rings[0][k], h_rings[0][k1], h_rings[0][k2], c_ht))

    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    shoe_mesh = bpy.data.meshes.new("CH_Hostess01_Yuzuki_Shoes_Mesh")
    bm.to_mesh(shoe_mesh)
    bm.free()

    shoe_obj = bpy.data.objects.new("CH_Hostess01_Yuzuki_Shoes", shoe_mesh)
    link_obj_to_collection(shoe_obj, col_shoes)
    set_smooth_shading(shoe_obj)
    sub = shoe_obj.modifiers.new("Subsurf", 'SUBSURF')
    sub.levels = 1
    sub.render_levels = 1

    shoe_mat = make_simple_mat("MAT_Hostess01_Shoes", (0.86, 0.72, 0.65), roughness=0.28, specular=0.65)
    shoe_obj.data.materials.append(shoe_mat)
    return shoe_obj


def main():
    clear_scene()
    col_body = get_or_create_collection("Body")
    col_head = get_or_create_collection("Head_Face")
    get_or_create_collection("Hair")
    get_or_create_collection("Outfit")
    col_shoes = get_or_create_collection("Shoes")
    get_or_create_collection("Accessories")

    build_body(col_body)
    build_head_and_face(col_head)
    build_shoes(col_shoes)

    # Save step 1 .blend
    blend_path = os.path.join(BASE_DIR, "Hostess01_Yuzuki_WIP.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print(f"Saved {blend_path}")


if __name__ == "__main__":
    main()
