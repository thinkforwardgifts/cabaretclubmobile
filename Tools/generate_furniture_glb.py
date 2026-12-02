import os
import numpy as np
import trimesh
from trimesh.visual.material import PBRMaterial

OUT_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Furniture"
os.makedirs(OUT_DIR, exist_ok=True)


def pbr_mat(name, base_color, metallic=0.0, roughness=0.5, emissive=None):
    kw = dict(
        name=name,
        baseColorFactor=base_color,
        metallicFactor=float(metallic),
        roughnessFactor=float(roughness),
    )
    if emissive is not None:
        kw["emissiveFactor"] = emissive
    return PBRMaterial(**kw)


def add_mesh(scene, mesh, name, material, pos=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    m = mesh.copy()
    m.visual = trimesh.visual.TextureVisuals(material=material)
    T = trimesh.transformations.compose_matrix(scale=scale, angles=rot, translate=pos)
    m.apply_transform(T)
    scene.add_geometry(m, node_name=name, geom_name=name)


def rounded_box(extents, radius=0.06, sections=8):
    """Create a smooth beveled box using Minkowski-like capsule/cylinder/box blend via subdivided box."""
    # Use a 2-subdivision box and clamp/smooth corners for clean beveled edges
    sx, sy, sz = extents
    box = trimesh.creation.box(extents=[sx, sy, sz])
    # Subdivide twice and slightly round vertices toward an ellipsoid blend for soft cushion look
    sub = box.subdivide().subdivide()
    v = sub.vertices.copy()
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    r = min(radius, hx * 0.45, hy * 0.45, hz * 0.45)
    # Clamp to inner box and push out by radius
    inner = np.clip(v, [-hx + r, -hy + r, -hz + r], [hx - r, hy - r, hz - r])
    diff = v - inner
    norm = np.linalg.norm(diff, axis=1, keepdims=True)
    mask = (norm[:, 0] > 1e-6)
    v[mask] = inner[mask] + diff[mask] / norm[mask] * r
    sub.vertices = v
    return sub


def lathe_profile(profile_rz, sections=28):
    """Revolve a 2D (radius, y) profile around Y axis."""
    return trimesh.creation.revolve(profile_rz, sections=sections)


def build_booth_sofa():
    scene = trimesh.Scene()
    velvet = pbr_mat("Velvet", [150, 14, 58, 255], metallic=0.05, roughness=0.72)
    velvet_dark = pbr_mat("VelvetDark", [95, 8, 38, 255], metallic=0.05, roughness=0.78)
    gold = pbr_mat("Gold", [235, 190, 65, 255], metallic=0.92, roughness=0.22)
    wood = pbr_mat("Mahogany", [42, 16, 22, 255], metallic=0.1, roughness=0.35)

    # Plinth base + gold kickplate
    add_mesh(scene, rounded_box((3.3, 0.16, 1.85), 0.04), "PlinthBase", wood, pos=(0, 0.08, 0.58))
    add_mesh(scene, rounded_box((3.34, 0.05, 1.89), 0.02), "GoldKickplate", gold, pos=(0, 0.03, 0.58))

    # Seat cushions (3 plush cushions along back + 2 side cushions)
    for i, x in enumerate([-0.92, 0.0, 0.92]):
        add_mesh(scene, rounded_box((0.90, 0.24, 0.78), 0.08), f"SeatBack_{i}", velvet, pos=(x, 0.28, 0.85))
    add_mesh(scene, rounded_box((0.72, 0.24, 0.86), 0.08), "SeatLeft", velvet, pos=(-1.24, 0.28, 0.05))
    add_mesh(scene, rounded_box((0.72, 0.24, 0.86), 0.08), "SeatRight", velvet, pos=(1.24, 0.28, 0.05))

    # Plush backrest (angled slightly back) + gold top rail
    add_mesh(scene, rounded_box((3.26, 0.74, 0.30), 0.10), "Backrest", velvet_dark, pos=(0, 0.68, 1.32), rot=(-0.12, 0, 0))
    add_mesh(scene, rounded_box((3.32, 0.06, 0.14), 0.025), "BackGoldTrim", gold, pos=(0, 1.04, 1.37), rot=(-0.12, 0, 0))

    # Side backrests / armrests
    for side, sx in [("Left", -1.46), ("Right", 1.46)]:
        add_mesh(scene, rounded_box((0.32, 0.62, 1.72), 0.09), f"Arm_{side}", velvet_dark, pos=(sx, 0.58, 0.45))
        add_mesh(scene, rounded_box((0.12, 0.05, 1.66), 0.02), f"ArmGold_{side}", gold, pos=(sx, 0.89, 0.45))

    scene.export(os.path.join(OUT_DIR, "Booth_Sofa.glb"))


def build_booth_table():
    scene = trimesh.Scene()
    glass = pbr_mat("SmokedGlass", [22, 26, 44, 225], metallic=0.15, roughness=0.08)
    gold = pbr_mat("Gold", [235, 190, 65, 255], metallic=0.92, roughness=0.22)
    chrome = pbr_mat("Chrome", [210, 215, 225, 255], metallic=0.95, roughness=0.15)
    lamp_glow = pbr_mat("LampGlow", [255, 215, 110, 255], metallic=0.1, roughness=0.2, emissive=[1.0, 0.78, 0.28])

    # Sculpted pedestal base
    pedestal = lathe_profile([(0.0, 0.0), (0.38, 0.0), (0.36, 0.05), (0.12, 0.12), (0.09, 0.60), (0.28, 0.64), (0.0, 0.64)])
    add_mesh(scene, pedestal, "PedestalLeft", chrome, pos=(-0.45, 0, -0.25))
    add_mesh(scene, pedestal, "PedestalRight", chrome, pos=(0.45, 0, -0.25))

    # Rounded smoked glass tabletop + gold bezel rim
    add_mesh(scene, rounded_box((2.05, 0.06, 1.08), 0.03), "GlassTop", glass, pos=(0, 0.68, -0.25))
    add_mesh(scene, rounded_box((2.10, 0.035, 1.13), 0.018), "GoldRim", gold, pos=(0, 0.66, -0.25))

    # Art-deco table lamp on corner
    lamp_base = lathe_profile([(0, 0), (0.12, 0), (0.10, 0.03), (0.035, 0.06), (0.03, 0.22), (0.06, 0.24), (0, 0.24)])
    add_mesh(scene, lamp_base, "LampBase", gold, pos=(0.76, 0.71, -0.25))
    shade = lathe_profile([(0, 0.22), (0.15, 0.22), (0.11, 0.38), (0.0, 0.38)])
    add_mesh(scene, shade, "LampShade", lamp_glow, pos=(0.76, 0.71, -0.25))

    scene.export(os.path.join(OUT_DIR, "Booth_Table.glb"))


def build_champagne_set():
    scene = trimesh.Scene()
    silver = pbr_mat("Silver", [220, 225, 235, 255], metallic=0.95, roughness=0.14)
    bottle_glass = pbr_mat("ChampagneGreen", [20, 95, 38, 255], metallic=0.1, roughness=0.12)
    gold = pbr_mat("GoldFoil", [245, 200, 65, 255], metallic=0.9, roughness=0.2)
    crystal = pbr_mat("Crystal", [235, 245, 255, 210], metallic=0.1, roughness=0.05)
    wine = pbr_mat("RoseWine", [255, 95, 155, 230], metallic=0.05, roughness=0.1, emissive=[0.25, 0.04, 0.12])

    # Ice Bucket
    bucket = lathe_profile([(0, 0), (0.12, 0), (0.16, 0.22), (0.17, 0.24), (0.145, 0.24), (0.11, 0.03), (0, 0.03)])
    add_mesh(scene, bucket, "IceBucket", silver, pos=(-0.32, 0, 0))

    # Champagne Bottle tilted inside bucket
    bottle = lathe_profile([(0, 0), (0.055, 0), (0.055, 0.16), (0.022, 0.24), (0.018, 0.32), (0.022, 0.33), (0, 0.33)])
    add_mesh(scene, bottle, "ChampagneBottle", bottle_glass, pos=(-0.30, 0.05, 0), rot=(0.15, 0, -0.18))
    foil = lathe_profile([(0, 0.23), (0.023, 0.23), (0.019, 0.335), (0, 0.335)])
    add_mesh(scene, foil, "BottleFoil", gold, pos=(-0.30, 0.05, 0), rot=(0.15, 0, -0.18))

    # Two stemmed champagne flutes
    flute = lathe_profile([(0, 0), (0.042, 0), (0.008, 0.012), (0.007, 0.10), (0.035, 0.13), (0.038, 0.21), (0.034, 0.21), (0.031, 0.135), (0, 0.135)])
    add_mesh(scene, flute, "GuestGlass", crystal, pos=(0.04, 0, -0.12))
    add_mesh(scene, flute, "HostessGlass", crystal, pos=(0.30, 0, -0.12))
    liquid = lathe_profile([(0, 0.135), (0.030, 0.135), (0.032, 0.185), (0, 0.185)])
    add_mesh(scene, liquid, "HostessWine", wine, pos=(0.30, 0, -0.12))

    # Crystal Ashtray
    ashtray = lathe_profile([(0, 0), (0.09, 0), (0.095, 0.04), (0.075, 0.04), (0.07, 0.015), (0, 0.015)])
    add_mesh(scene, ashtray, "Ashtray", crystal, pos=(-0.68, 0, -0.10))

    scene.export(os.path.join(OUT_DIR, "Champagne_Set.glb"))


def build_bar_counter():
    scene = trimesh.Scene()
    wood = pbr_mat("Mahogany", [42, 16, 22, 255], metallic=0.1, roughness=0.35)
    marble = pbr_mat("MarbleTop", [225, 215, 200, 255], metallic=0.15, roughness=0.12)
    gold = pbr_mat("Gold", [235, 190, 65, 255], metallic=0.92, roughness=0.22)
    velvet = pbr_mat("VelvetFront", [130, 12, 50, 255], metallic=0.05, roughness=0.7)
    neon = pbr_mat("NeonCyan", [0, 235, 255, 255], metallic=0.0, roughness=0.2, emissive=[0.0, 0.9, 1.0])

    # Main counter body + padded leather front panels
    add_mesh(scene, rounded_box((11.0, 1.05, 1.15), 0.05), "BarBody", wood, pos=(0, 0.525, 0))
    for i in range(-2, 3):
        add_mesh(scene, rounded_box((1.9, 0.72, 0.08), 0.04), f"BarPad_{i}", velvet, pos=(i * 2.1, 0.54, -0.58))
    add_mesh(scene, rounded_box((11.4, 0.12, 1.45), 0.04), "BarMarbleTop", marble, pos=(0, 1.10, -0.05))
    add_mesh(scene, rounded_box((11.44, 0.04, 1.49), 0.015), "BarGoldTrim", gold, pos=(0, 1.03, -0.05))
    add_mesh(scene, rounded_box((11.1, 0.04, 0.05), 0.015), "BarNeonUnder", neon, pos=(0, 0.98, -0.62))

    # Brass Footrail
    rail = trimesh.creation.cylinder(radius=0.035, height=10.8, sections=16)
    add_mesh(scene, rail, "FootRail", gold, pos=(0, 0.16, -0.78), rot=(0, 0, np.pi * 0.5))

    scene.export(os.path.join(OUT_DIR, "Bar_Counter.glb"))


def build_bar_stool():
    scene = trimesh.Scene()
    chrome = pbr_mat("Chrome", [215, 220, 230, 255], metallic=0.95, roughness=0.14)
    velvet = pbr_mat("Velvet", [155, 16, 62, 255], metallic=0.05, roughness=0.68)
    gold = pbr_mat("Gold", [235, 190, 65, 255], metallic=0.92, roughness=0.22)

    pedestal = lathe_profile([(0, 0), (0.24, 0), (0.22, 0.04), (0.045, 0.08), (0.04, 0.68), (0, 0.68)])
    add_mesh(scene, pedestal, "Pedestal", chrome)
    footring = trimesh.creation.torus(major_radius=0.18, minor_radius=0.018, major_sections=24, minor_sections=10)
    add_mesh(scene, footring, "FootRing", gold, pos=(0, 0.28, 0), rot=(np.pi * 0.5, 0, 0))
    cushion = lathe_profile([(0, 0.68), (0.24, 0.68), (0.26, 0.74), (0.24, 0.80), (0, 0.80)])
    add_mesh(scene, cushion, "Cushion", velvet)
    add_mesh(scene, rounded_box((0.36, 0.24, 0.08), 0.04), "Backrest", velvet, pos=(0, 0.92, 0.20))

    scene.export(os.path.join(OUT_DIR, "Bar_Stool.glb"))


def build_chandelier():
    scene = trimesh.Scene()
    gold = pbr_mat("Gold", [240, 195, 70, 255], metallic=0.95, roughness=0.18)
    crystal = pbr_mat("CrystalGlow", [235, 248, 255, 240], metallic=0.1, roughness=0.06, emissive=[0.85, 0.92, 1.0])
    warm_glow = pbr_mat("WarmRing", [255, 215, 110, 255], metallic=0.2, roughness=0.2, emissive=[1.0, 0.82, 0.35])

    # Outer & inner gold rings
    outer = trimesh.creation.torus(major_radius=1.45, minor_radius=0.07, major_sections=36, minor_sections=12)
    add_mesh(scene, outer, "OuterRing", gold, pos=(0, 0, 0), rot=(np.pi * 0.5, 0, 0))
    inner = trimesh.creation.torus(major_radius=0.82, minor_radius=0.055, major_sections=32, minor_sections=12)
    add_mesh(scene, inner, "InnerRing", warm_glow, pos=(0, -0.35, 0), rot=(np.pi * 0.5, 0, 0))

    # Hanging crystal prisms around outer ring
    prism = trimesh.creation.cone(radius=0.045, height=0.34, sections=6)
    for i in range(18):
        ang = i * (2 * np.pi / 18)
        add_mesh(scene, prism, f"CrystalOut_{i}", crystal, pos=(np.cos(ang) * 1.45, -0.22, np.sin(ang) * 1.45), rot=(np.pi, 0, 0))
    for i in range(10):
        ang = i * (2 * np.pi / 10)
        add_mesh(scene, prism, f"CrystalIn_{i}", crystal, pos=(np.cos(ang) * 0.82, -0.56, np.sin(ang) * 0.82), rot=(np.pi, 0, 0))

    scene.export(os.path.join(OUT_DIR, "Chandelier.glb"))


def main():
    build_booth_sofa()
    build_booth_table()
    build_champagne_set()
    build_bar_counter()
    build_bar_stool()
    build_chandelier()
    print("Generated 6 sculpted 3D furniture GLBs in", OUT_DIR)


if __name__ == "__main__":
    main()
