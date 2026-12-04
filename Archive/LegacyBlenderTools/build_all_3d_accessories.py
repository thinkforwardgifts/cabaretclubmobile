"""
CabaretClubMobile — Complete 3D PBR Accessory & Club Prop Suite (Blender 5.3, 100% CC0)
RGG Studio standard procedural geometry with crisp silhouettes, smooth swept tubes,
lathed crystal/wood profiles, faceted gemstones, and clean PBR materials.

Exports 24 GLBs:
  A. Assets/Resources/Props3D/ (16 Hostess Dressing Room & Booth 3D Accessories)
  B. Assets/Models/Props/      (8 Cabaret Club, Customer & Foyer 3D Props)
"""

import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix, Euler

DIR_PROPS3D = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\Props3D"
DIR_MODELS_PROPS = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Props"
os.makedirs(DIR_PROPS3D, exist_ok=True)
os.makedirs(DIR_MODELS_PROPS, exist_ok=True)


# ---------------------------------------------------------------------------
# Core Scene, Material & Export Helpers
# ---------------------------------------------------------------------------

def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(
    name,
    color,
    roughness=0.25,
    metallic=0.0,
    alpha=1.0,
    emission=None,
    emission_strength=0.0,
    coat_weight=0.0,
):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (color[0], color[1], color[2], 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    bsdf.inputs["Metallic"].default_value = metallic
    if alpha < 1.0 and "Alpha" in bsdf.inputs:
        bsdf.inputs["Alpha"].default_value = alpha
        if hasattr(m, "blend_method"):
            m.blend_method = "BLEND"
    if emission is not None and "Emission Color" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = (emission[0], emission[1], emission[2], 1.0)
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    if coat_weight > 0.0 and "Coat Weight" in bsdf.inputs:
        bsdf.inputs["Coat Weight"].default_value = coat_weight
    return m


def finish_mesh(name, bm, mat, smooth=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    if len(me.polygons) > 0:
        me.polygons.foreach_set("use_smooth", [smooth] * len(me.polygons))
    me.update()
    obj = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def export_glb(out_dir, filename):
    path = os.path.join(out_dir, filename)
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        export_materials="EXPORT",
        export_yup=True,
    )
    size = os.path.getsize(path) if os.path.exists(path) else 0
    print(f"[EXPORT] {path} ({size:,} bytes)")
    return path


# ---------------------------------------------------------------------------
# Procedural Geometry Primitives
# ---------------------------------------------------------------------------

def _ortho_basis(tangent):
    t = tangent.normalized()
    ref = Vector((0.0, 0.0, 1.0)) if abs(t.z) < 0.92 else Vector((1.0, 0.0, 0.0))
    n = ref.cross(t).normalized()
    b = t.cross(n).normalized()
    return n, b


def add_tube(bm, points, radius, segments=10, closed=False, cap_ends=True, radius_fn=None):
    """Sweep a circular cross-section along a 3D polyline using parallel transport."""
    pts = [Vector(p) for p in points]
    n_pts = len(pts)
    if n_pts < 2:
        return

    tangents = []
    for i in range(n_pts):
        if closed:
            p_prev = pts[(i - 1) % n_pts]
            p_next = pts[(i + 1) % n_pts]
            t = p_next - p_prev
        else:
            if i == 0:
                t = pts[1] - pts[0]
            elif i == n_pts - 1:
                t = pts[-1] - pts[-2]
            else:
                t = pts[i + 1] - pts[i - 1]
        if t.length < 1e-8:
            t = Vector((0.0, 0.0, 1.0))
        tangents.append(t.normalized())

    n_vec, b_vec = _ortho_basis(tangents[0])
    rings = []
    for i, p in enumerate(pts):
        if i > 0:
            t_prev = tangents[i - 1]
            t_curr = tangents[i]
            axis = t_prev.cross(t_curr)
            if axis.length > 1e-6:
                ang = t_prev.angle(t_curr)
                rot = Matrix.Rotation(ang, 3, axis.normalized())
                n_vec = (rot @ n_vec).normalized()
                b_vec = t_curr.cross(n_vec).normalized()
        frac = i / max(1, n_pts - 1)
        r = radius_fn(frac) if radius_fn else radius
        ring = []
        for s in range(segments):
            a = 2.0 * math.pi * s / segments
            offset = (math.cos(a) * n_vec + math.sin(a) * b_vec) * r
            ring.append(bm.verts.new(p + offset))
        rings.append(ring)

    ring_count = n_pts if closed else n_pts - 1
    for i in range(ring_count):
        r0 = rings[i]
        r1 = rings[(i + 1) % n_pts]
        for s in range(segments):
            s_next = (s + 1) % segments
            try:
                bm.faces.new((r0[s], r0[s_next], r1[s_next], r1[s]))
            except ValueError:
                pass

    if not closed and cap_ends:
        try:
            bm.faces.new(list(reversed(rings[0])))
        except ValueError:
            pass
        try:
            bm.faces.new(rings[-1])
        except ValueError:
            pass


def add_ribbon(bm, points, width, thickness, up_hint=Vector((0.0, 0.0, 1.0)), closed=False):
    """Sweep a rectangular ribbon along a 3D curve (great for bands, straps, rims)."""
    pts = [Vector(p) for p in points]
    n_pts = len(pts)
    if n_pts < 2:
        return
    rings = []
    hw = width * 0.5
    ht = thickness * 0.5
    for i, p in enumerate(pts):
        if closed:
            t = pts[(i + 1) % n_pts] - pts[(i - 1) % n_pts]
        else:
            if i == 0:
                t = pts[1] - pts[0]
            elif i == n_pts - 1:
                t = pts[-1] - pts[-2]
            else:
                t = pts[i + 1] - pts[i - 1]
        t = t.normalized() if t.length > 1e-8 else Vector((1, 0, 0))
        u = up_hint.normalized()
        if abs(t.dot(u)) > 0.95:
            u = Vector((0.0, 1.0, 0.0))
        side = t.cross(u).normalized()
        up = side.cross(t).normalized()
        v0 = bm.verts.new(p + side * ht + up * hw)
        v1 = bm.verts.new(p - side * ht + up * hw)
        v2 = bm.verts.new(p - side * ht - up * hw)
        v3 = bm.verts.new(p + side * ht - up * hw)
        rings.append((v0, v1, v2, v3))

    count = n_pts if closed else n_pts - 1
    for i in range(count):
        r0 = rings[i]
        r1 = rings[(i + 1) % n_pts]
        for s in range(4):
            sn = (s + 1) % 4
            try:
                bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
            except ValueError:
                pass
    if not closed:
        try:
            bm.faces.new(list(reversed(rings[0])))
        except ValueError:
            pass
        try:
            bm.faces.new(rings[-1])
        except ValueError:
            pass


def add_lathe(bm, profile_rz, segments=24, center=Vector((0, 0, 0)), cap_bottom=True, cap_top=True, rot_euler=None):
    """Revolve a list of (radius, z) pairs around local Z, then transform to center."""
    c = Vector(center)
    rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
    rings = []
    for r, z in profile_rz:
        if r <= 1e-6:
            v = bm.verts.new(c + rot @ Vector((0.0, 0.0, z)))
            rings.append([v])
        else:
            ring = []
            for s in range(segments):
                a = 2.0 * math.pi * s / segments
                p = Vector((math.cos(a) * r, math.sin(a) * r, z))
                ring.append(bm.verts.new(c + rot @ p))
            rings.append(ring)

    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        if len(r0) == 1 and len(r1) > 1:
            for s in range(segments):
                sn = (s + 1) % segments
                try:
                    bm.faces.new((r0[0], r1[s], r1[sn]))
                except ValueError:
                    pass
        elif len(r0) > 1 and len(r1) == 1:
            for s in range(segments):
                sn = (s + 1) % segments
                try:
                    bm.faces.new((r0[s], r0[sn], r1[0]))
                except ValueError:
                    pass
        elif len(r0) > 1 and len(r1) > 1:
            for s in range(segments):
                sn = (s + 1) % segments
                try:
                    bm.faces.new((r0[s], r0[sn], r1[sn], r1[s]))
                except ValueError:
                    pass

    if cap_bottom and len(rings[0]) > 1:
        try:
            bm.faces.new(list(reversed(rings[0])))
        except ValueError:
            pass
    if cap_top and len(rings[-1]) > 1:
        try:
            bm.faces.new(rings[-1])
        except ValueError:
            pass


def add_faceted_gem(bm, center, rx, ry, rz, segments=8, rot_euler=None):
    """Create a brilliant-cut faceted gemstone (flat table, crown, girdle, pointed pavilion)."""
    c = Vector(center)
    rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)

    def mk(v):
        return bm.verts.new(c + rot @ v)

    table_r = 0.56
    z_table = rz * 0.40
    z_girdle = rz * 0.08
    z_culet = -rz * 0.68

    table_ring = []
    girdle_ring = []
    for s in range(segments):
        a = 2.0 * math.pi * s / segments
        table_ring.append(mk(Vector((math.cos(a) * rx * table_r, math.sin(a) * ry * table_r, z_table))))
        girdle_ring.append(mk(Vector((math.cos(a) * rx, math.sin(a) * ry, z_girdle))))
    culet = mk(Vector((0.0, 0.0, z_culet)))

    try:
        bm.faces.new(table_ring)
    except ValueError:
        pass
    for s in range(segments):
        sn = (s + 1) % segments
        try:
            bm.faces.new((girdle_ring[s], girdle_ring[sn], table_ring[sn], table_ring[s]))
        except ValueError:
            pass
        try:
            bm.faces.new((girdle_ring[sn], girdle_ring[s], culet))
        except ValueError:
            pass


def add_teardrop_gem(bm, center, rx, ry, h_top, h_bot, segments=10, rot_euler=None):
    """Faceted crystal pear/teardrop gemstone hanging along Z."""
    c = Vector(center)
    rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)

    def mk(v):
        return bm.verts.new(c + rot @ v)

    top_v = mk(Vector((0.0, 0.0, h_top)))
    bot_v = mk(Vector((0.0, 0.0, -h_bot)))
    levels = [
        (0.42, h_top * 0.45),
        (0.88, h_top * 0.02),
        (1.00, -h_bot * 0.35),
        (0.68, -h_bot * 0.78),
    ]
    rings = []
    for scale, z in levels:
        ring = []
        for s in range(segments):
            a = 2.0 * math.pi * s / segments
            ring.append(mk(Vector((math.cos(a) * rx * scale, math.sin(a) * ry * scale, z))))
        rings.append(ring)

    for s in range(segments):
        sn = (s + 1) % segments
        bm.faces.new((top_v, rings[0][s], rings[0][sn]))
        for li in range(len(rings) - 1):
            bm.faces.new((rings[li][s], rings[li + 1][s], rings[li + 1][sn], rings[li][sn]))
        bm.faces.new((rings[-1][s], bot_v, rings[-1][sn]))


def add_box(bm, center, sx, sy, sz, rot_euler=None):
    res = bmesh.ops.create_cube(bm, size=1.0)
    rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
    c = Vector(center)
    for v in res["verts"]:
        p = Vector((v.co.x * sx, v.co.y * sy, v.co.z * sz))
        v.co = c + rot @ p


def add_sphere(bm, center, rx, ry=None, rz=None, u_seg=14, v_seg=10, rot_euler=None):
    if ry is None:
        ry = rx
    if rz is None:
        rz = rx
    res = bmesh.ops.create_uvsphere(bm, u_segments=u_seg, v_segments=v_seg, radius=1.0)
    rot = Euler(rot_euler, "XYZ").to_matrix() if rot_euler else Matrix.Identity(3)
    c = Vector(center)
    for v in res["verts"]:
        p = Vector((v.co.x * rx, v.co.y * ry, v.co.z * rz))
        v.co = c + rot @ p


def add_lens_from_2d(bm, pts_xz, thickness=0.0018, y_center=0.0, curve_bulge=0.0022):
    """Build a slightly convex 3D lens from a closed 2D (x, z) contour."""
    cx = sum(p[0] for p in pts_xz) / len(pts_xz)
    cz = sum(p[1] for p in pts_xz) / len(pts_xz)
    ht = thickness * 0.5
    front_c = bm.verts.new(Vector((cx, y_center - ht - curve_bulge, cz)))
    back_c = bm.verts.new(Vector((cx, y_center + ht - curve_bulge * 0.4, cz)))
    front_ring = []
    back_ring = []
    for x, z in pts_xz:
        front_ring.append(bm.verts.new(Vector((x, y_center - ht, z))))
        back_ring.append(bm.verts.new(Vector((x, y_center + ht, z))))
    n = len(pts_xz)
    for i in range(n):
        inext = (i + 1) % n
        bm.faces.new((front_c, front_ring[inext], front_ring[i]))
        bm.faces.new((back_c, back_ring[i], back_ring[inext]))
        bm.faces.new((front_ring[i], front_ring[inext], back_ring[inext], back_ring[i]))


# ===========================================================================
# GROUP A: Assets/Resources/Props3D/ (16 Hostess 3D Accessories)
# ===========================================================================

def build_earrings_drops():
    clear_scene()
    plat_mat = make_mat("Mat_Platinum", (0.92, 0.93, 0.96), roughness=0.14, metallic=0.96)
    diam_mat = make_mat("Mat_Diamond", (0.94, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_metal = bmesh.new()
    bm_gems = bmesh.new()

    for side in (-1.0, 1.0):
        sx = side * 0.084
        # Stud post & bezel
        add_lathe(bm_metal, [(0.001, 0.008), (0.001, 0.0), (0.0042, 0.0), (0.0045, -0.0022)], segments=12,
                  center=(sx, 0.0, 0.0), rot_euler=(math.pi / 2, 0, 0))
        # Top brilliant stud diamond
        add_faceted_gem(bm_gems, (sx, -0.0025, 0.0), 0.0038, 0.0038, 0.0032, segments=8, rot_euler=(math.pi / 2, 0, 0))
        # Connecting delicate drop chain/bar + mini accent bezel
        add_tube(bm_metal, [(sx, -0.001, -0.0035), (sx, -0.001, -0.0145)], radius=0.0009, segments=8)
        add_faceted_gem(bm_gems, (sx, -0.0022, -0.009), 0.0024, 0.0024, 0.0022, segments=6, rot_euler=(math.pi / 2, 0, 0))
        # Teardrop halo frame around crystal drop
        halo_pts = []
        for i in range(18):
            a = 2.0 * math.pi * i / 18
            hx = math.sin(a) * 0.0072 * (0.65 + 0.35 * (1.0 - math.cos(a)) * 0.5)
            hz = -0.0255 + math.cos(a) * 0.0115
            halo_pts.append((sx + hx, -0.0008, hz))
        add_tube(bm_metal, halo_pts, radius=0.0009, segments=8, closed=True)
        # Main faceted crystal teardrop diamond
        add_teardrop_gem(bm_gems, (sx, -0.0012, -0.0245), rx=0.0062, ry=0.0048, h_top=0.0115, h_bot=0.0115, segments=10)

    finish_mesh("Earrings_Drops_Metal", bm_metal, plat_mat, smooth=True)
    finish_mesh("Earrings_Drops_Crystal", bm_gems, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Earrings_Drops.glb")


def build_earrings_hoops():
    clear_scene()
    gold_mat = make_mat("Mat_BrushedGold", (0.95, 0.78, 0.32), roughness=0.22, metallic=0.95)
    diam_mat = make_mat("Mat_HoopCrystal", (0.96, 0.98, 1.00), roughness=0.04, metallic=0.15, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_gems = bmesh.new()

    for side in (-1.0, 1.0):
        sx = side * 0.084
        # Outer sculpted gold hoop (slightly angled so it reads from both front and side)
        r_outer = 0.0185
        cz = -0.0185
        outer_pts = []
        for i in range(28):
            a = 2.0 * math.pi * i / 28
            # Hoop plane rotated 32 deg outward so it frames face nicely
            local_y = math.sin(a) * r_outer
            local_z = math.cos(a) * r_outer
            ang_out = side * math.radians(28)
            px = sx + math.sin(ang_out) * local_y * 0.55
            py = math.cos(ang_out) * local_y
            outer_pts.append((px, py, cz + local_z))
        add_tube(bm_gold, outer_pts, radius=0.0018, segments=10, closed=True)

        # Inner chandelier crescent arc
        inner_pts = []
        for i in range(15):
            a = math.radians(115 + i * (130.0 / 14.0))
            local_y = math.sin(a) * (r_outer * 0.68)
            local_z = math.cos(a) * (r_outer * 0.68)
            ang_out = side * math.radians(28)
            px = sx + math.sin(ang_out) * local_y * 0.55
            py = math.cos(ang_out) * local_y
            inner_pts.append((px, py, cz + local_z))
        add_tube(bm_gold, inner_pts, radius=0.0011, segments=8, closed=False)

        # 3 sculpted gold chandelier drop charms hanging from bottom
        for deg, drop_len in ((-26, 0.0085), (0, 0.0125), (26, 0.0085)):
            a = math.radians(180 + deg)
            local_y = math.sin(a) * r_outer
            local_z = math.cos(a) * r_outer
            ang_out = side * math.radians(28)
            px = sx + math.sin(ang_out) * local_y * 0.55
            py = math.cos(ang_out) * local_y
            pz = cz + local_z
            add_tube(bm_gold, [(px, py, pz), (px, py, pz - drop_len * 0.45)], radius=0.0006, segments=6)
            add_lathe(
                bm_gold,
                [(0.0, 0.0), (0.0024, -drop_len * 0.45), (0.0026, -drop_len * 0.72), (0.0, -drop_len)],
                segments=10,
                center=(px, py, pz - drop_len * 0.2),
            )
        # Top hinge crystal accent
        add_faceted_gem(bm_gems, (sx, -0.002, 0.0), 0.0026, 0.0026, 0.0022, segments=6, rot_euler=(math.pi / 2, 0, 0))

    finish_mesh("Earrings_Hoops_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Earrings_Hoops_Accent", bm_gems, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Earrings_Hoops.glb")


def build_earrings_studs():
    clear_scene()
    pearl_mat = make_mat("Mat_LuminousPearl", (0.98, 0.96, 0.92), roughness=0.11, metallic=0.06, coat_weight=0.85)
    gold_mat = make_mat("Mat_StudGold", (0.95, 0.80, 0.36), roughness=0.18, metallic=0.94)

    bm_pearl = bmesh.new()
    bm_gold = bmesh.new()

    for side in (-1.0, 1.0):
        sx = side * 0.082
        # Gold backing post + lotus cup bezel
        add_lathe(
            bm_gold,
            [(0.0009, 0.009), (0.0009, 0.001), (0.0046, 0.0005), (0.0054, -0.0018), (0.0046, -0.0018)],
            segments=16,
            center=(sx, 0.0, 0.0),
            rot_euler=(math.pi / 2, 0, 0),
        )
        # Luminous pearl
        add_sphere(bm_pearl, (sx, -0.0038, 0.0), 0.0062, 0.0058, 0.0062, u_seg=18, v_seg=14)

    finish_mesh("Earrings_Studs_Pearl", bm_pearl, pearl_mat, smooth=True)
    finish_mesh("Earrings_Studs_Gold", bm_gold, gold_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Earrings_Studs.glb")


def _add_glasses_arms(bm_frame, bm_tips, x_hinge, z_hinge, arm_radius=0.0015, tip_radius=0.0024):
    """Add sleek curved temple arms extending toward +Y with ear-hook drops."""
    for side in (-1.0, 1.0):
        sx = side * x_hinge
        arm_pts = [
            (sx, 0.000, z_hinge),
            (sx + side * 0.002, 0.015, z_hinge + 0.001),
            (sx + side * 0.003, 0.055, z_hinge + 0.002),
            (sx + side * 0.002, 0.095, z_hinge + 0.001),
        ]
        add_tube(bm_frame, arm_pts, radius=arm_radius, segments=8)
        tip_pts = [
            (sx + side * 0.002, 0.094, z_hinge + 0.001),
            (sx + side * 0.001, 0.112, z_hinge - 0.004),
            (sx - side * 0.001, 0.124, z_hinge - 0.018),
            (sx - side * 0.002, 0.130, z_hinge - 0.030),
        ]
        target_bm = bm_tips if bm_tips is not None else bm_frame
        add_tube(target_bm, tip_pts, radius=tip_radius, segments=8)


def build_glasses_classic():
    clear_scene()
    wire_mat = make_mat("Mat_ClassicWire", (0.76, 0.78, 0.82), roughness=0.18, metallic=0.94)
    tip_mat = make_mat("Mat_AcetateTip", (0.12, 0.10, 0.10), roughness=0.25, metallic=0.05)
    lens_mat = make_mat("Mat_ClassicLens", (0.86, 0.93, 0.98), roughness=0.04, metallic=0.08, alpha=0.28, coat_weight=0.9)

    bm_frame = bmesh.new()
    bm_tips = bmesh.new()
    bm_lens = bmesh.new()

    for side in (-1.0, 1.0):
        cx = side * 0.031
        # Refined rectangular-oval superellipse rim
        pts_2d = []
        pts_3d = []
        n = 28
        for i in range(n):
            a = 2.0 * math.pi * i / n
            ca, sa = math.cos(a), math.sin(a)
            # Superellipse exponent 0.78 for chic classic frame
            x = cx + math.copysign(abs(ca) ** 0.78, ca) * 0.0225
            z = math.copysign(abs(sa) ** 0.78, sa) * 0.0145
            pts_2d.append((x, z))
            pts_3d.append((x, 0.0, z))
        add_tube(bm_frame, pts_3d, radius=0.0012, segments=8, closed=True)
        add_lens_from_2d(bm_lens, pts_2d, thickness=0.0014, y_center=0.0, curve_bulge=0.0018)
        # Nose pad stems
        add_tube(bm_frame, [(side * 0.010, 0.0, 0.001), (side * 0.0085, 0.006, -0.004)], radius=0.0006, segments=6)
        add_sphere(bm_lens, (side * 0.0085, 0.007, -0.005), 0.0015, 0.0022, 0.0038, u_seg=8, v_seg=6)

    # Arched nose bridge
    add_tube(
        bm_frame,
        [(-0.009, 0.0, 0.004), (-0.004, -0.002, 0.007), (0.0, -0.0025, 0.008), (0.004, -0.002, 0.007), (0.009, 0.0, 0.004)],
        radius=0.0011,
        segments=8,
    )
    _add_glasses_arms(bm_frame, bm_tips, x_hinge=0.054, z_hinge=0.004, arm_radius=0.0012, tip_radius=0.0020)

    finish_mesh("Glasses_Classic_Frame", bm_frame, wire_mat, smooth=True)
    finish_mesh("Glasses_Classic_Tips", bm_tips, tip_mat, smooth=True)
    finish_mesh("Glasses_Classic_Lenses", bm_lens, lens_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Glasses_Classic.glb")


def build_glasses_cateye():
    clear_scene()
    gold_mat = make_mat("Mat_CatEyeGold", (0.94, 0.76, 0.28), roughness=0.16, metallic=0.95)
    gem_mat = make_mat("Mat_CatEyeGem", (0.98, 0.96, 1.0), roughness=0.04, metallic=0.15, coat_weight=1.0)
    lens_mat = make_mat("Mat_CatEyeLens", (0.95, 0.85, 0.90), roughness=0.04, metallic=0.08, alpha=0.32, coat_weight=0.9)

    bm_frame = bmesh.new()
    bm_gems = bmesh.new()
    bm_lens = bmesh.new()

    for side in (-1.0, 1.0):
        cx = side * 0.031
        pts_2d = []
        pts_3d = []
        n = 32
        for i in range(n):
            a = 2.0 * math.pi * i / n
            ca, sa = math.cos(a), math.sin(a)
            rx = 0.022
            rz = 0.0155
            # Upswept cat-eye flare at upper outer corner
            outer_bias = max(0.0, ca * side)
            upper_bias = max(0.0, sa)
            flare = (outer_bias ** 1.6) * (upper_bias ** 1.1)
            x = cx + ca * rx + side * flare * 0.0095
            z = sa * rz + flare * 0.0085 - (max(0.0, -sa) * 0.0015)
            pts_2d.append((x, z))
            pts_3d.append((x, -flare * 0.002, z))

        # Sculpted varying-thickness rim (thicker on upswept brow)
        add_tube(
            bm_frame,
            pts_3d,
            radius=0.0020,
            segments=10,
            closed=True,
            radius_fn=lambda f: 0.0017 + 0.0012 * abs(math.sin(f * math.pi)),
        )
        add_lens_from_2d(bm_lens, pts_2d, thickness=0.0016, y_center=0.0, curve_bulge=0.0020)
        # Corner diamond accent at upswept wing
        add_faceted_gem(bm_gems, (cx + side * 0.026, -0.0032, 0.0145), 0.0022, 0.0022, 0.0018, segments=6, rot_euler=(math.pi / 2, 0, 0))

    # Sleek curved gold bridge
    add_tube(
        bm_frame,
        [(-0.010, 0.0, 0.004), (-0.004, -0.0025, 0.0075), (0.0, -0.003, 0.0085), (0.004, -0.0025, 0.0075), (0.010, 0.0, 0.004)],
        radius=0.0014,
        segments=8,
    )
    _add_glasses_arms(bm_frame, None, x_hinge=0.056, z_hinge=0.011, arm_radius=0.0015, tip_radius=0.0021)

    finish_mesh("Glasses_CatEye_Frame", bm_frame, gold_mat, smooth=True)
    finish_mesh("Glasses_CatEye_Gems", bm_gems, gem_mat, smooth=False)
    finish_mesh("Glasses_CatEye_Lenses", bm_lens, lens_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Glasses_CatEye.glb")


def build_glasses_round():
    clear_scene()
    rose_gold = make_mat("Mat_RoseGold", (0.94, 0.68, 0.60), roughness=0.16, metallic=0.95)
    tip_mat = make_mat("Mat_BurgundyTip", (0.38, 0.08, 0.12), roughness=0.22, metallic=0.05)
    lens_mat = make_mat("Mat_RoundLens", (0.94, 0.90, 0.86), roughness=0.04, metallic=0.08, alpha=0.28, coat_weight=0.9)

    bm_frame = bmesh.new()
    bm_tips = bmesh.new()
    bm_lens = bmesh.new()

    for side in (-1.0, 1.0):
        cx = side * 0.031
        r = 0.0215
        pts_2d = []
        pts_3d = []
        n = 32
        for i in range(n):
            a = 2.0 * math.pi * i / n
            x = cx + math.cos(a) * r
            z = math.sin(a) * r
            pts_2d.append((x, z))
            pts_3d.append((x, 0.0, z))
        add_tube(bm_frame, pts_3d, radius=0.0014, segments=8, closed=True)
        add_lens_from_2d(bm_lens, pts_2d, thickness=0.0014, y_center=0.0, curve_bulge=0.0020)

    # Double-bar designer bridge
    add_tube(bm_frame, [(-0.010, 0.0, 0.003), (0.0, -0.0025, 0.007), (0.010, 0.0, 0.003)], radius=0.0012, segments=8)
    add_tube(bm_frame, [(-0.013, 0.0, 0.016), (0.0, -0.002, 0.018), (0.013, 0.0, 0.016)], radius=0.0010, segments=8)
    _add_glasses_arms(bm_frame, bm_tips, x_hinge=0.053, z_hinge=0.003, arm_radius=0.0013, tip_radius=0.0022)

    finish_mesh("Glasses_Round_Frame", bm_frame, rose_gold, smooth=True)
    finish_mesh("Glasses_Round_Tips", bm_tips, tip_mat, smooth=True)
    finish_mesh("Glasses_Round_Lenses", bm_lens, lens_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Glasses_Round.glb")


def build_glasses_vip_shades():
    clear_scene()
    frame_mat = make_mat("Mat_VIPAcetate", (0.04, 0.04, 0.05), roughness=0.14, metallic=0.12, coat_weight=1.0)
    gold_mat = make_mat("Mat_VIPGoldAccent", (0.95, 0.78, 0.30), roughness=0.15, metallic=0.96)
    lens_mat = make_mat("Mat_VIPDarkLens", (0.06, 0.05, 0.08), roughness=0.04, metallic=0.35, alpha=0.88, coat_weight=1.0)

    bm_frame = bmesh.new()
    bm_gold = bmesh.new()
    bm_lens = bmesh.new()

    for side in (-1.0, 1.0):
        cx = side * 0.0325
        pts_2d = []
        pts_3d = []
        n = 32
        for i in range(n):
            a = 2.0 * math.pi * i / n
            ca, sa = math.cos(a), math.sin(a)
            # Bold squared wayfarer/VIP silhouette
            x = cx + math.copysign(abs(ca) ** 0.65, ca) * 0.0245
            z = math.copysign(abs(sa) ** 0.72, sa) * 0.0185
            if sa > 0:
                z += 0.002  # flatter bold browline
            y_wrap = (abs(x) ** 1.8) * 1.4
            pts_2d.append((x, z))
            pts_3d.append((x, y_wrap, z))
        add_tube(bm_frame, pts_3d, radius=0.0032, segments=10, closed=True)
        add_lens_from_2d(bm_lens, pts_2d, thickness=0.0022, y_center=0.0015, curve_bulge=0.0025)
        # Gold temple hinge plaque
        add_box(bm_gold, (side * 0.058, 0.014, 0.009), 0.0025, 0.012, 0.0035)

    # Bold sculpted bridge + gold brow bar
    add_box(bm_frame, (0.0, -0.0005, 0.009), 0.022, 0.0055, 0.0075)
    add_tube(bm_gold, [(-0.052, -0.002, 0.0205), (0.0, -0.0035, 0.0215), (0.052, -0.002, 0.0205)], radius=0.0013, segments=8)

    # Thick sculpted VIP temple arms
    for side in (-1.0, 1.0):
        sx = side * 0.0575
        arm_pts = [
            (sx, 0.004, 0.009),
            (sx + side * 0.002, 0.032, 0.009),
            (sx + side * 0.002, 0.088, 0.007),
            (sx + side * 0.001, 0.114, 0.000),
            (sx - side * 0.002, 0.130, -0.022),
        ]
        add_ribbon(bm_frame, arm_pts, width=0.0095, thickness=0.0035)

    finish_mesh("Glasses_VIP_Frame", bm_frame, frame_mat, smooth=True)
    finish_mesh("Glasses_VIP_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Glasses_VIP_Lenses", bm_lens, lens_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Glasses_VIPShades.glb")


def build_tiara_diamond():
    clear_scene()
    metal_mat = make_mat("Mat_WhiteGold", (0.94, 0.91, 0.84), roughness=0.14, metallic=0.96)
    diam_mat = make_mat("Mat_TiaraDiamond", (0.95, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_metal = bmesh.new()
    bm_gems = bmesh.new()

    r_band = 0.084
    # Double-rail arched headband
    for z_off, rad in ((0.0, 0.0022), (0.006, 0.0014)):
        pts = []
        for i in range(29):
            ang = math.radians(-74 + i * (148.0 / 28.0))
            pts.append((math.sin(ang) * r_band, -math.cos(ang) * r_band, z_off))
        add_tube(bm_metal, pts, radius=rad, segments=8)

    # Graceful Gothic-scroll arches rising toward center peak
    arch_specs = [
        (-56, -34, 0.018),
        (-36, -14, 0.028),
        (-16, 16, 0.044),
        (14, 36, 0.028),
        (34, 56, 0.018),
    ]
    for a0, a1, peak_h in arch_specs:
        pts = []
        steps = 14
        for i in range(steps + 1):
            t = i / steps
            ang = math.radians(a0 + (a1 - a0) * t)
            h = 0.005 + math.sin(t * math.pi) ** 0.85 * peak_h
            pts.append((math.sin(ang) * r_band, -math.cos(ang) * r_band, h))
        add_tube(bm_metal, pts, radius=0.0017, segments=8)

        # Gem at peak of each arch
        amid = math.radians((a0 + a1) * 0.5)
        gx, gy = math.sin(amid) * (r_band + 0.002), -math.cos(amid) * (r_band + 0.002)
        is_center = abs(a0 + a1) < 2
        if is_center:
            add_teardrop_gem(bm_gems, (gx, gy, peak_h * 0.72), 0.0062, 0.0045, 0.0095, 0.0075, segments=10)
            # Crown top accent diamond
            add_faceted_gem(bm_gems, (gx, gy, peak_h + 0.007), 0.0042, 0.0042, 0.0038, segments=8, rot_euler=(math.pi / 2, 0, -amid))
        else:
            add_faceted_gem(bm_gems, (gx, gy, peak_h * 0.78 + 0.003), 0.0045, 0.0045, 0.0038, segments=8, rot_euler=(math.pi / 2, 0, -amid))

    # Studded pavé diamonds along the lower headband
    for i in range(13):
        ang = math.radians(-60 + i * 10)
        gx, gy = math.sin(ang) * (r_band + 0.002), -math.cos(ang) * (r_band + 0.002)
        add_faceted_gem(bm_gems, (gx, gy, 0.003), 0.0026, 0.0026, 0.0022, segments=6, rot_euler=(math.pi / 2, 0, -ang))

    finish_mesh("Tiara_Diamond_Frame", bm_metal, metal_mat, smooth=True)
    finish_mesh("Tiara_Diamond_Gems", bm_gems, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Tiara_Diamond.glb")


def build_tiara_crown():
    clear_scene()
    gold_mat = make_mat("Mat_CrownGold", (0.98, 0.80, 0.24), roughness=0.15, metallic=0.96)
    ruby_mat = make_mat("Mat_CrownRuby", (0.78, 0.05, 0.14), roughness=0.05, metallic=0.10, coat_weight=1.0)
    diam_mat = make_mat("Mat_CrownDiamond", (0.96, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_ruby = bmesh.new()
    bm_diam = bmesh.new()

    r_base = 0.048
    # Ornate beaded crown base ring
    add_lathe(
        bm_gold,
        [(r_base - 0.003, 0.0), (r_base + 0.002, 0.0), (r_base + 0.003, 0.006), (r_base + 0.001, 0.015), (r_base - 0.002, 0.015), (r_base - 0.003, 0.0)],
        segments=32,
        cap_bottom=False,
        cap_top=False,
    )

    # 8 alternating tall & medium starburst spikes
    n_spikes = 8
    for i in range(n_spikes):
        ang = 2.0 * math.pi * i / n_spikes - math.pi / 2  # i=0 is front (-Y)
        is_tall = (i % 2 == 0)
        h_spike = 0.066 if is_tall else 0.044
        r_tip = r_base + (0.011 if is_tall else 0.006)
        px0, py0 = math.cos(ang) * r_base, math.sin(ang) * r_base
        px1, py1 = math.cos(ang) * r_tip, math.sin(ang) * r_tip
        add_tube(
            bm_gold,
            [(px0, py0, 0.012), (px1, py1, h_spike)],
            radius=0.0045,
            segments=8,
            radius_fn=lambda f: (0.0052 if is_tall else 0.0038) * (1.0 - 0.72 * f),
        )
        # Starburst orb/pearl finial at tip
        add_sphere(bm_gold, (px1, py1, h_spike + 0.0028), 0.0038 if is_tall else 0.0028, u_seg=10, v_seg=8)
        # Side rays for tall starbursts
        if is_tall:
            for d_ang in (-0.18, 0.18):
                a2 = ang + d_ang
                add_tube(
                    bm_gold,
                    [(px0, py0, 0.014), (math.cos(a2) * (r_base + 0.007), math.sin(a2) * (r_base + 0.007), 0.042)],
                    radius=0.0018,
                    segments=6,
                    radius_fn=lambda f: 0.0024 * (1.0 - 0.65 * f),
                )
        # Gems around the base band
        gx, gy = math.cos(ang) * (r_base + 0.003), math.sin(ang) * (r_base + 0.003)
        target_bm = bm_ruby if is_tall else bm_diam
        add_faceted_gem(target_bm, (gx, gy, 0.0085), 0.0042, 0.0042, 0.0032, segments=8, rot_euler=(math.pi / 2, 0, ang + math.pi / 2))

    # Front starburst center diamond
    add_faceted_gem(bm_diam, (0.0, -(r_base + 0.007), 0.036), 0.0050, 0.0050, 0.0038, segments=8, rot_euler=(math.pi / 2, 0, 0))

    finish_mesh("Tiara_Crown_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Tiara_Crown_Rubies", bm_ruby, ruby_mat, smooth=False)
    finish_mesh("Tiara_Crown_Diamonds", bm_diam, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Tiara_Crown.glb")


def _add_rose_petal(bm, radius_dist, height_z, angle_yaw, tilt_out, width, length, curl=0.35):
    """Build a gracefully cupped, curled sculpted rose petal."""
    u_steps = 6
    v_steps = 5
    grid = []
    rot_z = Matrix.Rotation(angle_yaw, 3, "Z")
    for iv in range(v_steps + 1):
        v = iv / v_steps  # 0 at base, 1 at outer tip
        row = []
        w_here = width * math.sin(v * math.pi * 0.85 + 0.15)
        for iu in range(u_steps + 1):
            u = (iu / u_steps) * 2.0 - 1.0  # -1 to +1
            # Cupped cross-section + outward curl near top tip
            local_x = u * w_here * 0.5
            local_y = -radius_dist - v * length * math.sin(tilt_out) - (v ** 2) * curl * length * 0.35 + (u ** 2) * w_here * 0.18
            local_z = height_z + v * length * math.cos(tilt_out) - (v ** 3) * curl * length * 0.25
            p = rot_z @ Vector((local_x, local_y, local_z))
            row.append(bm.verts.new(p))
        grid.append(row)

    for iv in range(v_steps):
        for iu in range(u_steps):
            bm.faces.new((grid[iv][iu], grid[iv][iu + 1], grid[iv + 1][iu + 1], grid[iv + 1][iu]))


def build_hair_rose_pin():
    clear_scene()
    rose_mat = make_mat("Mat_VelvetRose", (0.68, 0.04, 0.10), roughness=0.58, metallic=0.02)
    leaf_mat = make_mat("Mat_RoseLeaf", (0.07, 0.24, 0.10), roughness=0.42, metallic=0.02)
    gold_mat = make_mat("Mat_ClipGold", (0.94, 0.78, 0.30), roughness=0.18, metallic=0.94)

    bm_rose = bmesh.new()
    bm_leaf = bmesh.new()
    bm_clip = bmesh.new()

    # Rotate blossom so it faces -Y (outward from hair)
    # Build in local Z-up first, then rotate X by +90 deg so flower faces -Y
    # Inner spiral bud
    for i in range(4):
        ang = i * (2.0 * math.pi / 4.0) + 0.2
        _add_rose_petal(bm_rose, 0.003, 0.002, ang, tilt_out=0.28, width=0.014, length=0.018, curl=0.18)
    # Mid petal ring (6 petals)
    for i in range(6):
        ang = i * (2.0 * math.pi / 6.0) + 0.5
        _add_rose_petal(bm_rose, 0.007, 0.001, ang, tilt_out=0.58, width=0.022, length=0.024, curl=0.35)
    # Outer lush petal ring (8 petals)
    for i in range(8):
        ang = i * (2.0 * math.pi / 8.0)
        _add_rose_petal(bm_rose, 0.011, 0.0, ang, tilt_out=0.92, width=0.028, length=0.028, curl=0.50)

    # 3 velvet leaves peeking from behind
    for ang in (math.radians(-40), math.radians(85), math.radians(205)):
        _add_rose_petal(bm_leaf, 0.014, -0.002, ang, tilt_out=1.28, width=0.022, length=0.032, curl=0.15)

    # Rotate rose & leaves so blossom faces -Y
    rot_m = Matrix.Rotation(math.pi / 2, 4, "X")
    bmesh.ops.transform(bm_rose, matrix=rot_m, verts=bm_rose.verts)
    bmesh.ops.transform(bm_leaf, matrix=rot_m, verts=bm_leaf.verts)

    # Gold hairpin clip backing at +Y
    add_box(bm_clip, (0.0, 0.008, 0.0), 0.044, 0.003, 0.007)
    add_box(bm_clip, (0.0, 0.013, 0.0), 0.040, 0.002, 0.005)

    finish_mesh("Hair_RosePin_Bloom", bm_rose, rose_mat, smooth=True)
    finish_mesh("Hair_RosePin_Leaves", bm_leaf, leaf_mat, smooth=True)
    finish_mesh("Hair_RosePin_Clip", bm_clip, gold_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Hair_RosePin.glb")


def build_hair_butterfly():
    clear_scene()
    gold_mat = make_mat("Mat_ButterflyGold", (0.95, 0.80, 0.34), roughness=0.15, metallic=0.95)
    wing_mat = make_mat("Mat_CrystalWing", (0.78, 0.90, 1.00), roughness=0.06, metallic=0.22, alpha=0.72, coat_weight=1.0)
    gem_mat = make_mat("Mat_ButterflyGem", (0.96, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_wing = bmesh.new()
    bm_gems = bmesh.new()

    # Slender pavé butterfly body along Z
    add_lathe(
        bm_gold,
        [(0.0, -0.018), (0.0024, -0.012), (0.0032, 0.0), (0.0035, 0.010), (0.0028, 0.016), (0.0, 0.019)],
        segments=12,
    )
    for z_g in (-0.010, -0.003, 0.004, 0.011):
        add_faceted_gem(bm_gems, (0.0, -0.0032, z_g), 0.0024, 0.0024, 0.0020, segments=6, rot_euler=(math.pi / 2, 0, 0))

    # Delicate curved antennae
    for side in (-1.0, 1.0):
        add_tube(
            bm_gold,
            [(side * 0.001, -0.001, 0.016), (side * 0.006, -0.005, 0.025), (side * 0.011, -0.008, 0.031)],
            radius=0.0006,
            segments=6,
        )
        add_sphere(bm_gold, (side * 0.011, -0.008, 0.031), 0.0013, u_seg=8, v_seg=6)

    # Sculpted angled upper forewings & lower hindwings
    for side in (-1.0, 1.0):
        wing_angle = -side * math.radians(24)  # sweep forward (-Y) for 3D lift
        rot_w = Matrix.Rotation(wing_angle, 3, "Z")

        # Upper forewing outline (in local X-Z plane)
        upper_local = [
            (0.002, 0.002),
            (0.014, 0.020),
            (0.028, 0.028),
            (0.038, 0.024),
            (0.036, 0.012),
            (0.024, 0.002),
            (0.004, -0.002),
        ]
        # Lower hindwing outline
        lower_local = [
            (0.003, -0.002),
            (0.022, 0.000),
            (0.026, -0.010),
            (0.019, -0.022),
            (0.009, -0.023),
            (0.002, -0.012),
        ]

        for outline, gem_pos in (
            (upper_local, (0.022, 0.014)),
            (lower_local, (0.014, -0.012)),
        ):
            pts_3d = [rot_w @ Vector((side * x, 0.0, z)) for (x, z) in outline]
            add_tube(bm_gold, pts_3d, radius=0.0011, segments=8, closed=True)
            # Wing crystal membrane
            cx = sum(p.x for p in pts_3d) / len(pts_3d)
            cy = sum(p.y for p in pts_3d) / len(pts_3d)
            cz = sum(p.z for p in pts_3d) / len(pts_3d)
            c_front = bm_wing.verts.new(Vector((cx, cy - 0.0008, cz)))
            c_back = bm_wing.verts.new(Vector((cx, cy + 0.0008, cz)))
            ring_f = [bm_wing.verts.new(p + Vector((0, -0.0005, 0))) for p in pts_3d]
            ring_b = [bm_wing.verts.new(p + Vector((0, 0.0005, 0))) for p in pts_3d]
            n = len(pts_3d)
            for i in range(n):
                inext = (i + 1) % n
                bm_wing.faces.new((c_front, ring_f[inext], ring_f[i]))
                bm_wing.faces.new((c_back, ring_b[i], ring_b[inext]))
            # Inset crystal jewel on each wing
            gp = rot_w @ Vector((side * gem_pos[0], -0.0018, gem_pos[1]))
            add_faceted_gem(bm_gems, gp, 0.0042, 0.0042, 0.0026, segments=8, rot_euler=(math.pi / 2, 0, wing_angle))

    # Hairclip backing
    add_box(bm_gold, (0.0, 0.007, 0.0), 0.036, 0.0025, 0.006)

    finish_mesh("Hair_Butterfly_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Hair_Butterfly_Wings", bm_wing, wing_mat, smooth=True)
    finish_mesh("Hair_Butterfly_Gems", bm_gems, gem_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Hair_Butterfly.glb")


def build_hair_comb():
    clear_scene()
    gold_mat = make_mat("Mat_CombGold", (0.95, 0.80, 0.34), roughness=0.18, metallic=0.95)
    pearl_mat = make_mat("Mat_CombPearl", (0.98, 0.96, 0.92), roughness=0.10, metallic=0.06, coat_weight=0.85)
    diam_mat = make_mat("Mat_CombCrystal", (0.96, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_pearl = bmesh.new()
    bm_diam = bmesh.new()

    r_arc = 0.095
    # Curved gold comb spine
    spine_pts = []
    for i in range(19):
        ang = math.radians(-32 + i * (64.0 / 18.0))
        spine_pts.append((math.sin(ang) * r_arc, (1.0 - math.cos(ang)) * r_arc, 0.0))
    add_tube(bm_gold, spine_pts, radius=0.0020, segments=8)

    # 13 tapered comb teeth extending downward (-Z)
    for i in range(13):
        ang = math.radians(-28 + i * (56.0 / 12.0))
        px, py = math.sin(ang) * r_arc, (1.0 - math.cos(ang)) * r_arc
        add_tube(
            bm_gold,
            [(px, py, 0.0), (px, py + 0.002, -0.026)],
            radius=0.0010,
            segments=6,
            radius_fn=lambda f: 0.0012 * (1.0 - 0.65 * f),
        )

    # Arched bridal pearl & crystal vine spray above spine (+Z)
    for i in range(11):
        t = i / 10.0
        ang = math.radians(-30 + t * 60.0)
        arch_h = 0.008 + math.sin(t * math.pi) * 0.020
        px = math.sin(ang) * r_arc
        py = (1.0 - math.cos(ang)) * r_arc - 0.002
        # Delicate gold stem connecting to spine
        add_tube(bm_gold, [(px, py + 0.002, 0.0), (px, py, arch_h)], radius=0.0008, segments=6)
        # Graduated luminous pearl
        r_p = 0.0038 + math.sin(t * math.pi) * 0.0024
        add_sphere(bm_pearl, (px, py - 0.0015, arch_h), r_p, u_seg=14, v_seg=10)
        # Alternating crystal bud above/between pearls
        if i % 2 == 1:
            add_faceted_gem(bm_diam, (px, py - 0.002, arch_h + r_p + 0.0035), 0.0028, 0.0028, 0.0024, segments=6, rot_euler=(math.pi / 2, 0, -ang))

    finish_mesh("Hair_Comb_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Hair_Comb_Pearls", bm_pearl, pearl_mat, smooth=True)
    finish_mesh("Hair_Comb_Crystals", bm_diam, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Hair_Comb.glb")


def build_necklace_pearl():
    clear_scene()
    pearl_mat = make_mat("Mat_CollarPearl", (0.98, 0.96, 0.91), roughness=0.10, metallic=0.06, coat_weight=0.88)
    gold_mat = make_mat("Mat_ClaspGold", (0.95, 0.79, 0.32), roughness=0.18, metallic=0.95)

    bm_pearl = bmesh.new()
    bm_gold = bmesh.new()

    r_neck = 0.072
    n_pearls = 15
    strand_pts = []
    for i in range(n_pearls):
        t = i / (n_pearls - 1)  # 0 to 1
        ang = math.radians(-116 + t * 232.0)
        px = math.sin(ang) * r_neck
        py = -math.cos(ang) * r_neck
        # Gentle collarbone drape downward at front
        pz = -0.010 * math.cos(ang * 0.75)
        strand_pts.append((px, py, pz))
        # Slightly graduated pearl size (largest at front center)
        r_p = 0.0066 + 0.0020 * (1.0 - abs(t - 0.5) * 2.0)
        add_sphere(bm_pearl, (px, py, pz), r_p, u_seg=16, v_seg=12)

    # Inner silk/gold string + back clasp
    add_tube(bm_gold, strand_pts, radius=0.0012, segments=6)
    add_sphere(bm_gold, (0.0, r_neck * 0.96, 0.004), 0.0042, 0.0032, 0.0032, u_seg=10, v_seg=8)

    finish_mesh("Necklace_Pearl_Beads", bm_pearl, pearl_mat, smooth=True)
    finish_mesh("Necklace_Pearl_Clasp", bm_gold, gold_mat, smooth=True)
    export_glb(DIR_PROPS3D, "Prop_Necklace_Pearl.glb")


def build_necklace_tennis():
    clear_scene()
    plat_mat = make_mat("Mat_TennisPlatinum", (0.92, 0.93, 0.96), roughness=0.14, metallic=0.96)
    diam_mat = make_mat("Mat_TennisDiamond", (0.95, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_plat = bmesh.new()
    bm_gems = bmesh.new()

    r_neck = 0.076
    n_stones = 29
    pts = []
    for i in range(n_stones):
        t = i / (n_stones - 1)
        ang = math.radians(-124 + t * 248.0)
        px = math.sin(ang) * r_neck
        py = -math.cos(ang) * r_neck
        pz = -0.018 * (math.cos(ang * 0.65) ** 1.4)
        pts.append((px, py, pz))
        # Basket setting
        add_box(bm_plat, (px, py, pz), 0.0052, 0.0042, 0.0052, rot_euler=(0, 0, -ang))
        # Sparkling brilliant-cut diamond facing outward
        out_x = math.sin(ang) * 0.0024
        out_y = -math.cos(ang) * 0.0024
        r_gem = 0.0036 + 0.0010 * (1.0 - abs(t - 0.5) * 2.0)
        add_faceted_gem(bm_gems, (px + out_x, py + out_y, pz), r_gem, r_gem, 0.0028, segments=8, rot_euler=(math.pi / 2, 0, -ang))

    add_tube(bm_plat, pts, radius=0.0014, segments=6)

    finish_mesh("Necklace_Tennis_Platinum", bm_plat, plat_mat, smooth=True)
    finish_mesh("Necklace_Tennis_Diamonds", bm_gems, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Necklace_Tennis.glb")


def build_necklace_choker():
    clear_scene()
    velvet_mat = make_mat("Mat_BlackVelvet", (0.04, 0.03, 0.04), roughness=0.82, metallic=0.0)
    gold_mat = make_mat("Mat_ChokerGold", (0.95, 0.78, 0.30), roughness=0.16, metallic=0.95)
    ruby_mat = make_mat("Mat_ChokerRuby", (0.76, 0.04, 0.12), roughness=0.05, metallic=0.10, coat_weight=1.0)
    diam_mat = make_mat("Mat_ChokerAccent", (0.96, 0.98, 1.00), roughness=0.03, metallic=0.15, coat_weight=1.0)

    bm_velvet = bmesh.new()
    bm_gold = bmesh.new()
    bm_ruby = bmesh.new()
    bm_diam = bmesh.new()

    r_choker = 0.068
    pts = []
    for i in range(33):
        ang = math.radians(-142 + i * (284.0 / 32.0))
        pts.append((math.sin(ang) * r_choker, -math.cos(ang) * r_choker, 0.0))
    add_ribbon(bm_velvet, pts, width=0.0155, thickness=0.0026)

    # Ornate gold bezel oval centerpiece at front (-Y)
    bezel_pts = []
    for i in range(20):
        a = 2.0 * math.pi * i / 20
        bezel_pts.append((math.cos(a) * 0.0095, -r_choker - 0.0022, math.sin(a) * 0.0125))
    add_tube(bm_gold, bezel_pts, radius=0.0018, segments=8, closed=True)
    # Main faceted ruby centerpiece
    add_faceted_gem(bm_ruby, (0.0, -r_choker - 0.0038, 0.0), 0.0085, 0.0112, 0.0052, segments=10, rot_euler=(math.pi / 2, 0, 0))
    # Flanking diamond accents
    for side in (-1.0, 1.0):
        add_faceted_gem(bm_diam, (side * 0.014, -r_choker - 0.0018, 0.0), 0.0030, 0.0030, 0.0022, segments=6, rot_euler=(math.pi / 2, 0, 0))
    # Small ruby teardrop hanging below bezel
    add_tube(bm_gold, [(0.0, -r_choker - 0.0022, -0.0125), (0.0, -r_choker - 0.0022, -0.0175)], radius=0.0008, segments=6)
    add_teardrop_gem(bm_ruby, (0.0, -r_choker - 0.0022, -0.023), 0.0042, 0.0035, 0.006, 0.006, segments=8)

    finish_mesh("Necklace_Choker_Velvet", bm_velvet, velvet_mat, smooth=True)
    finish_mesh("Necklace_Choker_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Necklace_Choker_Ruby", bm_ruby, ruby_mat, smooth=False)
    finish_mesh("Necklace_Choker_Diamonds", bm_diam, diam_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Necklace_Choker.glb")


def build_necklace_pendant():
    clear_scene()
    gold_mat = make_mat("Mat_ChainGold", (0.96, 0.80, 0.30), roughness=0.16, metallic=0.96)
    gem_mat = make_mat("Mat_HeartGem", (0.92, 0.14, 0.36), roughness=0.05, metallic=0.12, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_gem = bmesh.new()

    # Delicate gold chain draping into a graceful V at front (-Y, -Z)
    r_neck = 0.075
    chain_pts = []
    for i in range(37):
        t = i / 36.0
        ang = math.radians(-135 + t * 270.0)
        front_factor = max(0.0, math.cos(ang)) ** 1.3
        r_here = r_neck + 0.008 * front_factor
        px = math.sin(ang) * r_here
        py = -math.cos(ang) * r_here
        pz = -0.044 * front_factor
        chain_pts.append((px, py, pz))
    add_tube(bm_gold, chain_pts, radius=0.0011, segments=8)

    # Bail loop at bottom of V
    py_pend = -(r_neck + 0.0085)
    pz_pend = -0.056
    add_tube(bm_gold, [(0.0, py_pend, -0.042), (0.0, py_pend, -0.050)], radius=0.0014, segments=8)

    # Sculpted open-heart gold frame
    heart_pts = []
    for i in range(32):
        t = 2.0 * math.pi * i / 32.0
        hx = 16.0 * (math.sin(t) ** 3) * 0.00072
        hz = (13.0 * math.cos(t) - 5.0 * math.cos(2 * t) - 2.0 * math.cos(3 * t) - math.cos(4 * t)) * 0.00072
        heart_pts.append((hx, py_pend, pz_pend + hz))
    add_tube(bm_gold, heart_pts, radius=0.0018, segments=8, closed=True)

    # Faceted rose-ruby gem nestled inside the heart
    add_faceted_gem(bm_gem, (0.0, py_pend - 0.0015, pz_pend - 0.001), 0.0072, 0.0072, 0.0045, segments=8, rot_euler=(math.pi / 2, 0, 0))

    finish_mesh("Necklace_Pendant_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Necklace_Pendant_Gem", bm_gem, gem_mat, smooth=False)
    export_glb(DIR_PROPS3D, "Prop_Necklace_Pendant.glb")


# ===========================================================================
# GROUP B: Assets/Models/Props/ (8 Cabaret Club & Customer 3D Props)
# ===========================================================================

def build_champagne_tower():
    """
    Glamorous 4-tier pyramid of 20 crystal champagne coupes (10+6+3+1)
    on a round brushed-brass mirror pedestal, ~1.15m tall, warm golden champagne fill!
    """
    clear_scene()
    brass_mat = make_mat("Mat_BrushedBrass", (0.90, 0.72, 0.28), roughness=0.20, metallic=0.95)
    mahog_mat = make_mat("Mat_PedestalMahogany", (0.20, 0.06, 0.04), roughness=0.28, metallic=0.05, coat_weight=0.6)
    mirror_mat = make_mat("Mat_MirrorTop", (0.86, 0.88, 0.92), roughness=0.02, metallic=0.98)
    crystal_mat = make_mat("Mat_CoupeCrystal", (0.94, 0.97, 1.00), roughness=0.03, metallic=0.08, alpha=0.36, coat_weight=1.0)
    champ_mat = make_mat(
        "Mat_GoldenChampagne",
        (0.98, 0.80, 0.26),
        roughness=0.08,
        metallic=0.12,
        alpha=0.86,
        emission=(0.98, 0.76, 0.20),
        emission_strength=0.35,
    )

    bm_brass = bmesh.new()
    bm_wood = bmesh.new()
    bm_mirror = bmesh.new()
    bm_glass = bmesh.new()
    bm_liquid = bmesh.new()

    # 1. Round brushed-brass & mahogany mirror pedestal (z = 0.0 to 0.62m)
    # Stepped brass base plinth
    add_lathe(
        bm_brass,
        [
            (0.0, 0.0),
            (0.30, 0.0),
            (0.30, 0.025),
            (0.27, 0.045),
            (0.24, 0.055),
            (0.14, 0.075),
            (0.11, 0.10),
        ],
        segments=36,
    )
    # Mahogany central column
    add_lathe(
        bm_wood,
        [
            (0.105, 0.10),
            (0.095, 0.22),
            (0.085, 0.44),
            (0.105, 0.54),
        ],
        segments=32,
        cap_bottom=False,
        cap_top=False,
    )
    # Decorative brass collars & upper pedestal tabletop rim
    add_lathe(
        bm_brass,
        [
            (0.095, 0.29),
            (0.112, 0.305),
            (0.112, 0.325),
            (0.092, 0.34),
        ],
        segments=32,
        cap_bottom=False,
        cap_top=False,
    )
    add_lathe(
        bm_brass,
        [
            (0.10, 0.54),
            (0.16, 0.565),
            (0.33, 0.585),
            (0.345, 0.60),
            (0.345, 0.628),
            (0.332, 0.628),
            (0.332, 0.618),
            (0.0, 0.618),
        ],
        segments=40,
        cap_bottom=False,
    )
    # Round mirror tabletop surface at z = 0.620m
    add_lathe(
        bm_mirror,
        [(0.0, 0.619), (0.330, 0.619), (0.330, 0.621), (0.0, 0.621)],
        segments=40,
    )

    # 2. 4-tier triangular pyramid of 20 crystal champagne coupes (10 + 6 + 3 + 1 = 20)
    coupe_h = 0.132
    spacing = 0.098
    base_z = 0.621

    coupe_profile = [
        (0.0, 0.0),
        (0.033, 0.0),
        (0.033, 0.004),
        (0.010, 0.008),
        (0.0048, 0.016),
        (0.0045, 0.072),
        (0.012, 0.080),
        (0.038, 0.092),
        (0.047, 0.112),
        (0.048, 0.132),
        (0.0455, 0.132),
        (0.044, 0.112),
        (0.034, 0.094),
        (0.010, 0.084),
        (0.0, 0.082),
    ]
    liquid_profile = [
        (0.0, 0.084),
        (0.032, 0.094),
        (0.042, 0.114),
        (0.0435, 0.123),
        (0.0, 0.123),
    ]

    # Triangular lattice helper: n_side = 4 (10), 3 (6), 2 (3), 1 (1)
    for tier_idx, n_side in enumerate((4, 3, 2, 1)):
        z_tier = base_z + tier_idx * coupe_h
        # Compute centroid of equilateral triangle of side (n_side - 1) * spacing
        coords = []
        for row in range(n_side):
            for col in range(n_side - row):
                x = (col + row * 0.5) * spacing
                y = row * spacing * (math.sqrt(3.0) / 2.0)
                coords.append((x, y))
        cx = sum(p[0] for p in coords) / len(coords)
        cy = sum(p[1] for p in coords) / len(coords)

        for x, y in coords:
            pos = Vector((x - cx, y - cy, z_tier))
            add_lathe(bm_glass, coupe_profile, segments=18, center=pos, cap_bottom=False, cap_top=False)
            add_lathe(bm_liquid, liquid_profile, segments=16, center=pos, cap_bottom=False, cap_top=False)

    finish_mesh("ChampagneTower_Brass", bm_brass, brass_mat, smooth=True)
    finish_mesh("ChampagneTower_Mahogany", bm_wood, mahog_mat, smooth=True)
    finish_mesh("ChampagneTower_Mirror", bm_mirror, mirror_mat, smooth=True)
    finish_mesh("ChampagneTower_Coupes", bm_glass, crystal_mat, smooth=True)
    finish_mesh("ChampagneTower_Champagne", bm_liquid, champ_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_ChampagneTower.glb")


def build_cust_whisky_glass():
    """Crystal rocks tumbler with amber whisky & tilted ice cube, ~0.09m tall."""
    clear_scene()
    crystal_mat = make_mat("Mat_RocksCrystal", (0.94, 0.97, 1.00), roughness=0.03, metallic=0.06, alpha=0.35, coat_weight=1.0)
    whisky_mat = make_mat("Mat_AmberWhisky", (0.72, 0.30, 0.04), roughness=0.06, metallic=0.05, alpha=0.84, coat_weight=0.9)
    ice_mat = make_mat("Mat_IceCube", (0.90, 0.96, 1.00), roughness=0.08, metallic=0.05, alpha=0.62, coat_weight=1.0)

    bm_glass = bmesh.new()
    bm_whisky = bmesh.new()
    bm_ice = bmesh.new()

    # Heavy-bottomed 12-facet crystal rocks tumbler (0.090m tall)
    add_lathe(
        bm_glass,
        [
            (0.0, 0.0),
            (0.035, 0.0),
            (0.0365, 0.015),
            (0.039, 0.055),
            (0.041, 0.090),
            (0.038, 0.090),
            (0.036, 0.055),
            (0.033, 0.017),
            (0.0, 0.016),
        ],
        segments=12,
        cap_bottom=False,
        cap_top=False,
    )
    # Amber whisky fill
    add_lathe(
        bm_whisky,
        [(0.0, 0.017), (0.0325, 0.017), (0.0355, 0.052), (0.0, 0.052)],
        segments=20,
        cap_bottom=False,
        cap_top=False,
    )
    # Tilted ice cube floating in whisky
    add_box(bm_ice, (0.004, -0.003, 0.044), 0.025, 0.025, 0.024, rot_euler=(0.28, -0.35, 0.42))

    finish_mesh("WhiskyGlass_Crystal", bm_glass, crystal_mat, smooth=False)
    finish_mesh("WhiskyGlass_Whisky", bm_whisky, whisky_mat, smooth=True)
    finish_mesh("WhiskyGlass_Ice", bm_ice, ice_mat, smooth=False)
    export_glb(DIR_MODELS_PROPS, "Prop_Cust_WhiskyGlass.glb")


def build_cust_watch():
    """Gold luxury wristwatch band & dial."""
    clear_scene()
    gold_mat = make_mat("Mat_WatchGold", (0.96, 0.78, 0.26), roughness=0.14, metallic=0.97)
    dial_mat = make_mat("Mat_WatchDial", (0.04, 0.07, 0.16), roughness=0.22, metallic=0.45)
    glass_mat = make_mat("Mat_WatchCrystal", (0.94, 0.98, 1.00), roughness=0.02, metallic=0.10, alpha=0.28, coat_weight=1.0)

    bm_gold = bmesh.new()
    bm_dial = bmesh.new()
    bm_glass = bmesh.new()

    # Wristwatch bracelet loop (oval around wrist in Y-Z plane, dial facing +Z at top)
    n_links = 22
    rx_band = 0.030
    rz_band = 0.024
    for i in range(n_links):
        a = 2.0 * math.pi * i / n_links
        # Leave gap at top (+Z) for the watch case
        if abs(a - math.pi / 2) < 0.58:
            continue
        px = math.cos(a) * rx_band
        pz = math.sin(a) * rz_band
        tangent_ang = a + math.pi / 2
        add_box(bm_gold, (px, 0.0, pz), 0.0085, 0.019, 0.0038, rot_euler=(0.0, -tangent_ang, 0.0))

    # Watch case & fluted bezel at top (z = +0.025)
    case_z = 0.024
    add_lathe(
        bm_gold,
        [
            (0.0, case_z - 0.003),
            (0.019, case_z - 0.003),
            (0.021, case_z),
            (0.021, case_z + 0.0055),
            (0.0195, case_z + 0.0072),
            (0.0165, case_z + 0.0072),
            (0.0165, case_z + 0.0045),
        ],
        segments=28,
        cap_bottom=False,
        cap_top=False,
    )
    # Winding crown on side
    add_lathe(
        bm_gold,
        [(0.0, 0.0), (0.0032, 0.0), (0.0032, 0.004), (0.0, 0.004)],
        segments=12,
        center=(0.0, -0.021, case_z + 0.0025),
        rot_euler=(math.pi / 2, 0, 0),
    )
    # Deep navy sunburst dial
    add_lathe(bm_dial, [(0.0, case_z + 0.0046), (0.0166, case_z + 0.0046), (0.0166, case_z + 0.0052), (0.0, case_z + 0.0052)], segments=28)
    # Gold hour & minute hands + 12 index markers
    add_box(bm_gold, (0.003, 0.002, case_z + 0.0058), 0.009, 0.0014, 0.0008, rot_euler=(0, 0, 0.55))
    add_box(bm_gold, (-0.002, 0.004, case_z + 0.0062), 0.0011, 0.013, 0.0008, rot_euler=(0, 0, -0.35))
    for h in range(12):
        ha = 2.0 * math.pi * h / 12.0
        add_box(bm_gold, (math.cos(ha) * 0.0135, math.sin(ha) * 0.0135, case_z + 0.0055), 0.0024, 0.0009, 0.0006, rot_euler=(0, 0, ha))
    # Sapphire crystal dome
    add_lathe(bm_glass, [(0.0, case_z + 0.0078), (0.011, case_z + 0.0075), (0.0168, case_z + 0.0068)], segments=24, cap_bottom=False, cap_top=False)

    finish_mesh("Watch_Gold", bm_gold, gold_mat, smooth=True)
    finish_mesh("Watch_Dial", bm_dial, dial_mat, smooth=True)
    finish_mesh("Watch_Crystal", bm_glass, glass_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_Cust_Watch.glb")


def build_cust_cigar():
    """Cuban cigar with glowing amber ember tip."""
    clear_scene()
    tobacco_mat = make_mat("Mat_CubanTobacco", (0.24, 0.11, 0.05), roughness=0.72, metallic=0.0)
    band_red = make_mat("Mat_CigarBandRed", (0.68, 0.05, 0.07), roughness=0.28, metallic=0.10)
    band_gold = make_mat("Mat_CigarBandGold", (0.95, 0.78, 0.28), roughness=0.18, metallic=0.94)
    ash_mat = make_mat("Mat_CigarAsh", (0.52, 0.50, 0.48), roughness=0.92, metallic=0.0)
    ember_mat = make_mat(
        "Mat_GlowingEmber",
        (1.0, 0.28, 0.02),
        roughness=0.60,
        metallic=0.0,
        emission=(1.0, 0.34, 0.04),
        emission_strength=4.5,
    )

    bm_body = bmesh.new()
    bm_red = bmesh.new()
    bm_gold = bmesh.new()
    bm_ash = bmesh.new()
    bm_ember = bmesh.new()

    # Align cigar along Y axis (lit glowing end toward -Y, mouth end toward +Y)
    rot_y = (math.pi / 2, 0.0, 0.0)
    # Main Maduro tobacco body (z in local lathe = -0.052 to +0.072)
    add_lathe(
        bm_body,
        [
            (0.0, -0.052),
            (0.0086, -0.052),
            (0.0094, -0.020),
            (0.0095, 0.056),
            (0.0085, 0.068),
            (0.0055, 0.072),
            (0.0, 0.073),
        ],
        segments=20,
        rot_euler=rot_y,
    )
    # Cuban crimson & gold cigar band
    add_lathe(bm_red, [(0.0098, 0.026), (0.0098, 0.042)], segments=20, cap_bottom=False, cap_top=False, rot_euler=rot_y)
    add_lathe(bm_gold, [(0.0100, 0.024), (0.0100, 0.0265)], segments=20, cap_bottom=False, cap_top=False, rot_euler=rot_y)
    add_lathe(bm_gold, [(0.0100, 0.0415), (0.0100, 0.044)], segments=20, cap_bottom=False, cap_top=False, rot_euler=rot_y)
    # Ash collar
    add_lathe(
        bm_ash,
        [(0.0088, -0.052), (0.0085, -0.062), (0.0074, -0.068)],
        segments=16,
        cap_bottom=False,
        cap_top=False,
        rot_euler=rot_y,
    )
    # Glowing amber ember tip
    add_lathe(
        bm_ember,
        [(0.0074, -0.067), (0.0060, -0.072), (0.0028, -0.075), (0.0, -0.076)],
        segments=16,
        cap_bottom=False,
        cap_top=False,
        rot_euler=rot_y,
    )

    finish_mesh("Cigar_Body", bm_body, tobacco_mat, smooth=True)
    finish_mesh("Cigar_BandRed", bm_red, band_red, smooth=True)
    finish_mesh("Cigar_BandGold", bm_gold, band_gold, smooth=True)
    finish_mesh("Cigar_Ash", bm_ash, ash_mat, smooth=False)
    finish_mesh("Cigar_Ember", bm_ember, ember_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_Cust_Cigar.glb")


def build_hand_signal_towel():
    """Neatly rolled white oshibori hot towel on small black-lacquer tray."""
    clear_scene()
    lacquer_mat = make_mat("Mat_BlackLacquer", (0.03, 0.025, 0.028), roughness=0.10, metallic=0.08, coat_weight=1.0)
    gold_mat = make_mat("Mat_TrayGoldTrim", (0.94, 0.76, 0.28), roughness=0.20, metallic=0.94)
    towel_mat = make_mat("Mat_OshiboriCotton", (0.96, 0.95, 0.92), roughness=0.88, metallic=0.0)

    bm_tray = bmesh.new()
    bm_gold = bmesh.new()
    bm_towel = bmesh.new()

    # Sleek upturned Japanese lacquer tray (0.19m x 0.085m)
    add_box(bm_tray, (0.0, 0.0, 0.004), 0.175, 0.078, 0.008)
    # Upturned raised rims on all 4 sides
    add_box(bm_tray, (0.0, 0.041, 0.011), 0.188, 0.006, 0.014, rot_euler=(0.24, 0, 0))
    add_box(bm_tray, (0.0, -0.041, 0.011), 0.188, 0.006, 0.014, rot_euler=(-0.24, 0, 0))
    add_box(bm_tray, (0.091, 0.0, 0.011), 0.006, 0.086, 0.014, rot_euler=(0, -0.24, 0))
    add_box(bm_tray, (-0.091, 0.0, 0.011), 0.006, 0.086, 0.014, rot_euler=(0, 0.24, 0))
    # Subtle gold-leaf trim line around inner tray
    add_tube(
        bm_gold,
        [(-0.080, -0.032, 0.0085), (0.080, -0.032, 0.0085), (0.080, 0.032, 0.0085), (-0.080, 0.032, 0.0085)],
        radius=0.0009,
        segments=6,
        closed=True,
    )

    # Neatly rolled white cotton oshibori towel resting on tray (aligned along X)
    towel_prof = [
        (0.0, -0.072),
        (0.014, -0.072),
        (0.020, -0.068),
        (0.0215, -0.040),
        (0.0205, -0.015),
        (0.0218, 0.015),
        (0.0212, 0.045),
        (0.020, 0.068),
        (0.014, 0.072),
        (0.0, 0.072),
    ]
    add_lathe(bm_towel, towel_prof, segments=24, center=(0.0, 0.0, 0.029), rot_euler=(0.0, math.pi / 2, 0.0))

    finish_mesh("Oshibori_Tray", bm_tray, lacquer_mat, smooth=True)
    finish_mesh("Oshibori_GoldTrim", bm_gold, gold_mat, smooth=True)
    finish_mesh("Oshibori_Towel", bm_towel, towel_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_HandSignal_Towel.glb")


def build_hand_signal_menu():
    """Open burgundy leather cabaret menu with cream pages."""
    clear_scene()
    leather_mat = make_mat("Mat_BurgundyLeather", (0.34, 0.04, 0.08), roughness=0.42, metallic=0.04, coat_weight=0.25)
    cream_mat = make_mat("Mat_MenuCreamPage", (0.96, 0.92, 0.82), roughness=0.78, metallic=0.0)
    gold_mat = make_mat("Mat_MenuBrass", (0.94, 0.76, 0.28), roughness=0.18, metallic=0.94)

    bm_leather = bmesh.new()
    bm_pages = bmesh.new()
    bm_gold = bmesh.new()

    # Open V-angle (~145 deg, so each half tilts up 17.5 deg)
    tilt = math.radians(17.5)
    half_w = 0.155
    menu_h = 0.235

    # Spine
    add_box(bm_leather, (0.0, 0.0, 0.006), 0.018, menu_h, 0.010)
    for side in (-1.0, 1.0):
        rot_y = -side * tilt
        cx = side * (half_w * 0.5 * math.cos(tilt) + 0.006)
        cz = 0.006 + half_w * 0.5 * math.sin(tilt)
        # Burgundy leather cover panel
        add_box(bm_leather, (cx, 0.0, cz), half_w, menu_h, 0.006, rot_euler=(0.0, rot_y, 0.0))
        # Cream interior page sheet resting slightly above leather
        add_box(
            bm_pages,
            (cx - side * 0.002 * math.sin(tilt), 0.0, cz + 0.0045 * math.cos(tilt)),
            half_w - 0.018,
            menu_h - 0.022,
            0.003,
            rot_euler=(0.0, rot_y, 0.0),
        )
        # Gold decorative header rule & brass corner guards
        add_box(
            bm_gold,
            (cx - side * 0.003 * math.sin(tilt), 0.072, cz + 0.0065 * math.cos(tilt)),
            half_w - 0.046,
            0.006,
            0.001,
            rot_euler=(0.0, rot_y, 0.0),
        )
        for corner_y in (-menu_h * 0.48, menu_h * 0.48):
            outer_x = side * (half_w * math.cos(tilt) + 0.004)
            outer_z = 0.006 + half_w * math.sin(tilt)
            add_box(bm_gold, (outer_x, corner_y, outer_z), 0.014, 0.014, 0.0085, rot_euler=(0.0, rot_y, 0.0))

    finish_mesh("Menu_Leather", bm_leather, leather_mat, smooth=True)
    finish_mesh("Menu_CreamPages", bm_pages, cream_mat, smooth=True)
    finish_mesh("Menu_BrassTrim", bm_gold, gold_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_HandSignal_Menu.glb")


def build_floor_menu_stand():
    """Tall brushed-brass & mahogany floor welcome menu pedestal, ~1.25m tall."""
    clear_scene()
    brass_mat = make_mat("Mat_StandBrass", (0.90, 0.72, 0.28), roughness=0.20, metallic=0.95)
    mahog_mat = make_mat("Mat_StandMahogany", (0.22, 0.06, 0.04), roughness=0.26, metallic=0.05, coat_weight=0.65)
    cream_mat = make_mat("Mat_StandMenuCard", (0.96, 0.92, 0.82), roughness=0.72, metallic=0.0)
    burgundy_mat = make_mat("Mat_StandHeader", (0.42, 0.04, 0.08), roughness=0.35, metallic=0.05)

    bm_brass = bmesh.new()
    bm_wood = bmesh.new()
    bm_card = bmesh.new()
    bm_hdr = bmesh.new()

    # Stepped circular weighted mahogany & brass base (z = 0.0 to 0.09m)
    add_lathe(
        bm_brass,
        [(0.0, 0.0), (0.22, 0.0), (0.22, 0.022), (0.19, 0.032), (0.17, 0.032)],
        segments=36,
    )
    add_lathe(
        bm_wood,
        [(0.175, 0.030), (0.165, 0.058), (0.10, 0.072), (0.045, 0.095)],
        segments=32,
        cap_bottom=False,
        cap_top=False,
    )
    # Slender vertical brass & mahogany column (z = 0.09m to 1.04m)
    add_lathe(
        bm_brass,
        [
            (0.045, 0.095),
            (0.026, 0.115),
            (0.022, 0.45),
            (0.032, 0.47),
            (0.032, 0.49),
            (0.021, 0.51),
            (0.020, 0.96),
            (0.034, 0.99),
            (0.024, 1.03),
        ],
        segments=28,
        cap_bottom=False,
    )
    # Mahogany grip sleeve on mid-column
    add_lathe(bm_wood, [(0.027, 0.52), (0.027, 0.88)], segments=24, cap_bottom=False, cap_top=False)

    # Angled mahogany & brass welcome menu lectern frame (centered at z = 1.11m, tilted 34 deg toward -Y)
    tilt = math.radians(34.0)
    l_center = Vector((0.0, -0.01, 1.11))
    rot_l = Euler((tilt, 0.0, 0.0), "XYZ").to_matrix()

    def add_lectern_box(bm_t, local_pos, sx, sy, sz):
        p = l_center + rot_l @ Vector(local_pos)
        add_box(bm_t, p, sx, sy, sz, rot_euler=(tilt, 0.0, 0.0))

    # Mahogany backing board (0.44m wide x 0.32m tall)
    add_lectern_box(bm_wood, (0.0, 0.0, 0.0), 0.44, 0.018, 0.32)
    # Brushed brass outer perimeter trim & bottom lip
    add_lectern_box(bm_brass, (0.0, -0.006, -0.155), 0.455, 0.032, 0.016)
    add_lectern_box(bm_brass, (0.0, -0.002, 0.158), 0.455, 0.024, 0.014)
    add_lectern_box(bm_brass, (-0.222, -0.002, 0.0), 0.014, 0.024, 0.32)
    add_lectern_box(bm_brass, (0.222, -0.002, 0.0), 0.014, 0.024, 0.32)
    # Cream welcome menu card + burgundy cabaret banner header
    add_lectern_box(bm_card, (0.0, -0.010, 0.0), 0.39, 0.004, 0.275)
    add_lectern_box(bm_hdr, (0.0, -0.0125, 0.095), 0.35, 0.002, 0.048)

    # Sleek brass gallery lamp arch above lectern reaching ~1.255m
    lamp_pts = [
        (-0.11, 0.08, 1.21),
        (-0.11, 0.02, 1.252),
        (0.0, -0.04, 1.258),
        (0.11, 0.02, 1.252),
        (0.11, 0.08, 1.21),
    ]
    add_tube(bm_brass, lamp_pts, radius=0.007, segments=10)

    finish_mesh("MenuStand_Brass", bm_brass, brass_mat, smooth=True)
    finish_mesh("MenuStand_Mahogany", bm_wood, mahog_mat, smooth=True)
    finish_mesh("MenuStand_Card", bm_card, cream_mat, smooth=True)
    finish_mesh("MenuStand_Header", bm_hdr, burgundy_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_Floor_MenuStand.glb")


def build_foyer_coat_rack():
    """Classic mahogany & brass cabaret standing coat rack, ~1.75m tall."""
    clear_scene()
    mahog_mat = make_mat("Mat_RackMahogany", (0.22, 0.065, 0.04), roughness=0.28, metallic=0.04, coat_weight=0.55)
    brass_mat = make_mat("Mat_RackBrass", (0.90, 0.72, 0.28), roughness=0.20, metallic=0.95)

    bm_wood = bmesh.new()
    bm_brass = bmesh.new()

    # Turned solid mahogany central post (z = 0.06m to 1.67m)
    add_lathe(
        bm_wood,
        [
            (0.0, 0.06),
            (0.052, 0.06),
            (0.060, 0.14),
            (0.048, 0.26),
            (0.036, 0.34),
            (0.032, 0.95),
            (0.042, 1.02),
            (0.030, 1.08),
            (0.026, 1.48),
            (0.038, 1.54),
            (0.034, 1.64),
            (0.018, 1.67),
        ],
        segments=28,
    )
    # Turned brass apex finial reaching 1.755m
    add_lathe(
        bm_brass,
        [
            (0.020, 1.665),
            (0.028, 1.685),
            (0.014, 1.70),
            (0.024, 1.725),
            (0.022, 1.742),
            (0.008, 1.752),
            (0.0, 1.756),
        ],
        segments=24,
        cap_bottom=False,
    )
    # Brass decorative collars along post
    for z_c, r_c in ((0.56, 0.038), (1.38, 0.034), (1.56, 0.041)):
        add_lathe(
            bm_brass,
            [(r_c - 0.004, z_c - 0.012), (r_c, z_c - 0.005), (r_c, z_c + 0.005), (r_c - 0.004, z_c + 0.012)],
            segments=24,
            cap_bottom=False,
            cap_top=False,
        )

    # 4 gracefully S-curved cabriole mahogany legs with brass cap feet
    for i in range(4):
        ang = i * (math.pi / 2.0) + math.pi / 4.0
        ca, sa = math.cos(ang), math.sin(ang)
        leg_pts = [
            (ca * 0.042, sa * 0.042, 0.22),
            (ca * 0.125, sa * 0.125, 0.16),
            (ca * 0.215, sa * 0.215, 0.085),
            (ca * 0.275, sa * 0.275, 0.022),
        ]
        add_tube(bm_wood, leg_pts, radius=0.020, segments=10, radius_fn=lambda f: 0.024 * (1.0 - 0.35 * f))
        # Brass foot cap resting at z = 0.0
        add_lathe(
            bm_brass,
            [(0.0, 0.0), (0.019, 0.0), (0.018, 0.024), (0.014, 0.032)],
            segments=12,
            center=(ca * 0.278, sa * 0.278, 0.0),
        )

    # Lower circular brass umbrella ring (z = 0.56m) + 4 spokes
    ring_pts = [(math.cos(2 * math.pi * s / 32) * 0.175, math.sin(2 * math.pi * s / 32) * 0.175, 0.56) for s in range(32)]
    add_tube(bm_brass, ring_pts, radius=0.0065, segments=8, closed=True)
    for i in range(4):
        ang = i * (math.pi / 2.0)
        add_tube(bm_brass, [(0.0, 0.0, 0.56), (math.cos(ang) * 0.175, math.sin(ang) * 0.175, 0.56)], radius=0.0055, segments=8)
    # Brass umbrella drip tray at base
    add_lathe(
        bm_brass,
        [(0.0, 0.062), (0.165, 0.062), (0.175, 0.082), (0.168, 0.082), (0.158, 0.068), (0.0, 0.068)],
        segments=32,
        cap_bottom=False,
        cap_top=False,
    )

    # 4 upper large S-curved brass coat hooks (z = 1.56m)
    for i in range(4):
        ang = i * (math.pi / 2.0)
        ca, sa = math.cos(ang), math.sin(ang)
        hook_pts = [
            (ca * 0.036, sa * 0.036, 1.55),
            (ca * 0.095, sa * 0.095, 1.52),
            (ca * 0.155, sa * 0.155, 1.56),
            (ca * 0.185, sa * 0.185, 1.635),
            (ca * 0.168, sa * 0.168, 1.668),
        ]
        add_tube(bm_brass, hook_pts, radius=0.0065, segments=8, radius_fn=lambda f: 0.0075 * (1.0 - 0.30 * f))
        add_sphere(bm_brass, (ca * 0.168, sa * 0.168, 1.672), 0.011, u_seg=10, v_seg=8)

    # 4 offset lower hat/scarf brass hooks (z = 1.38m)
    for i in range(4):
        ang = i * (math.pi / 2.0) + math.pi / 4.0
        ca, sa = math.cos(ang), math.sin(ang)
        hook_pts = [
            (ca * 0.030, sa * 0.030, 1.38),
            (ca * 0.075, sa * 0.075, 1.355),
            (ca * 0.115, sa * 0.115, 1.385),
            (ca * 0.128, sa * 0.128, 1.425),
        ]
        add_tube(bm_brass, hook_pts, radius=0.0055, segments=8)
        add_sphere(bm_brass, (ca * 0.128, sa * 0.128, 1.428), 0.0085, u_seg=10, v_seg=8)

    finish_mesh("CoatRack_Mahogany", bm_wood, mahog_mat, smooth=True)
    finish_mesh("CoatRack_Brass", bm_brass, brass_mat, smooth=True)
    export_glb(DIR_MODELS_PROPS, "Prop_Foyer_CoatRack.glb")


# ===========================================================================
# Main Entrypoint
# ===========================================================================

def main():
    builders = [
        # A. Assets/Resources/Props3D/ (16 Hostess Accessories)
        build_earrings_drops,
        build_earrings_hoops,
        build_earrings_studs,
        build_glasses_classic,
        build_glasses_cateye,
        build_glasses_round,
        build_glasses_vip_shades,
        build_tiara_diamond,
        build_tiara_crown,
        build_hair_rose_pin,
        build_hair_butterfly,
        build_hair_comb,
        build_necklace_pearl,
        build_necklace_tennis,
        build_necklace_choker,
        build_necklace_pendant,
        # B. Assets/Models/Props/ (8 Club & Customer Props)
        build_champagne_tower,
        build_cust_whisky_glass,
        build_cust_watch,
        build_cust_cigar,
        build_hand_signal_towel,
        build_hand_signal_menu,
        build_floor_menu_stand,
        build_foyer_coat_rack,
    ]
    print(f"Building {len(builders)} PBR 3D GLB props in Blender {bpy.app.version_string}...")
    for fn in builders:
        fn()
    print(f"SUCCESS: Exported all {len(builders)} 3D GLB props!")


if __name__ == "__main__":
    main()
