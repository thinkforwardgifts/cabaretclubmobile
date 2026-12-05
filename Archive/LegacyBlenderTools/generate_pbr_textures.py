import os
import math
import numpy as np
from PIL import Image, ImageDraw

BASE = r"C:\Users\erics\CabaretClubMobile"
PBR_DIR = os.path.join(BASE, "Assets", "Textures", "PBR")
TEX_DIR = os.path.join(BASE, "Assets", "Textures")
os.makedirs(PBR_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)

SZ = 512
rng = np.random.default_rng(1988)


def height_to_normal(h, strength=2.0):
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -gx, -gy, np.ones_like(h)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    r = ((nx / norm) * 0.5 + 0.5) * 255.0
    g = ((ny / norm) * 0.5 + 0.5) * 255.0
    b = ((nz / norm) * 0.5 + 0.5) * 255.0
    return np.stack([r, g, b], axis=-1).clip(0, 255).astype(np.uint8)


def save_rgb(arr, path):
    Image.fromarray(arr.clip(0, 255).astype(np.uint8), mode="RGB").save(path)
    print("Saved", path)


def save_gray(arr, path):
    Image.fromarray((arr.clip(0, 1) * 255.0).astype(np.uint8), mode="L").save(path)
    print("Saved", path)


def smooth_noise(shape, freq_x=8, freq_y=8):
    y = np.linspace(0, 2 * math.pi, shape[0], endpoint=False)
    x = np.linspace(0, 2 * math.pi, shape[1], endpoint=False)
    xx, yy = np.meshgrid(x, y)
    n = np.zeros(shape, dtype=np.float32)
    for k in range(1, 5):
        ph1, ph2 = rng.uniform(0, 6.28), rng.uniform(0, 6.28)
        n += (np.sin(xx * freq_x * k + ph1) * np.cos(yy * freq_y * k + ph2)) / k
    return (n - n.min()) / (n.max() - n.min() + 1e-6)


def gen_velvet():
    # Deep matte wine-crimson velvet (#42080E) with nap & compression creases (Roughness 0.82-0.92, ZERO plastic shine!)
    fine = rng.normal(0.0, 0.04, (SZ, SZ)).astype(np.float32)
    nap = smooth_noise((SZ, SZ), 3, 18) * 0.55 + smooth_noise((SZ, SZ), 8, 5) * 0.45
    crease = smooth_noise((SZ, SZ), 2, 2)
    h = np.clip(nap * 0.60 + crease * 0.25 + fine + 0.15, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 64 + nap * 24 - crease * 14 + fine * 14
    albedo[:, :, 1] = 8 + nap * 6 + fine * 4
    albedo[:, :, 2] = 14 + nap * 9 + fine * 5
    rough = np.clip(0.83 + nap * 0.08 + fine * 0.04, 0.80, 0.94)

    save_rgb(albedo, os.path.join(PBR_DIR, "velvet_albedo.png"))
    save_rgb(height_to_normal(h, 2.4), os.path.join(PBR_DIR, "velvet_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "velvet_rough.png"))


def gen_mahogany():
    y = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    warp = smooth_noise((SZ, SZ), 2, 4) * 2.2
    grain = np.sin(xx * 20.0 + warp) * 0.5 + 0.5
    pores = (rng.uniform(0, 1, (SZ, SZ)) > 0.92).astype(np.float32) * 0.35
    h = np.clip(grain * 0.60 - pores + 0.3, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 26 + grain * 18 - pores * 12
    albedo[:, :, 1] = 11 + grain * 9 - pores * 6
    albedo[:, :, 2] = 7 + grain * 5 - pores * 4
    rough = np.clip(0.38 + (1.0 - grain) * 0.12 + pores * 0.16, 0.34, 0.58)

    save_rgb(albedo, os.path.join(PBR_DIR, "mahogany_albedo.png"))
    save_rgb(height_to_normal(h, 2.0), os.path.join(PBR_DIR, "mahogany_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "mahogany_rough.png"))


def gen_brushed_brass():
    # Muted aged brushed brass (#9E7A2C) with fine horizontal grain, bright edge wear & oxidized crevices (Roughness 0.24-0.46)
    row_noise = rng.normal(0.0, 0.075, (SZ, 1)).astype(np.float32)
    streaks = np.repeat(row_noise, SZ, axis=1) + rng.normal(0.0, 0.024, (SZ, SZ)).astype(np.float32)
    patina = smooth_noise((SZ, SZ), 3, 3)
    edge_band = (np.abs(np.linspace(-1, 1, SZ))[:, None] > 0.86).astype(np.float32)
    h = np.clip(0.5 + streaks * 1.5 - patina * 0.15, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 156 + streaks * 34 - patina * 40 + edge_band * 22
    albedo[:, :, 1] = 120 + streaks * 26 - patina * 34 + edge_band * 18
    albedo[:, :, 2] = 42 + streaks * 12 - patina * 16 + edge_band * 8
    rough = np.clip(0.30 + patina * 0.16 + np.abs(streaks) * 0.22 - edge_band * 0.08, 0.22, 0.48)

    save_rgb(albedo, os.path.join(PBR_DIR, "brass_albedo.png"))
    save_rgb(height_to_normal(h, 1.9), os.path.join(PBR_DIR, "brass_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "brass_rough.png"))


def gen_nero_stone():
    y = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    turb = smooth_noise((SZ, SZ), 4, 4) * 3.5 + smooth_noise((SZ, SZ), 9, 9) * 1.2
    vein = np.power(np.abs(np.sin(xx * 2.0 + yy * 1.5 + turb)), 16.0)
    speck = rng.normal(0.0, 0.018, (SZ, SZ)).astype(np.float32)
    rr = np.sqrt(((xx - 2.2) ** 2 + (yy - 3.6) ** 2))
    ring = np.exp(-((rr - 0.55) ** 2) / 0.0025) * 0.08

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 24 + vein * 82 + speck * 16
    albedo[:, :, 1] = 20 + vein * 66 + speck * 12
    albedo[:, :, 2] = 18 + vein * 48 + speck * 10
    rough = np.clip(0.18 + vein * 0.08 - ring + speck * 0.35, 0.12, 0.30)
    h = np.clip(0.5 + vein * 0.22 + speck, 0, 1)

    save_rgb(albedo, os.path.join(PBR_DIR, "nero_stone_albedo.png"))
    save_rgb(height_to_normal(h, 1.1), os.path.join(PBR_DIR, "nero_stone_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "nero_stone_rough.png"))


def gen_high_pile_carpet():
    # Shipping Classic Cabaret high-pile tufted damask carpet with visible loop weave, nap variation, & walk-path matting
    y = np.linspace(0, 6 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 6 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    diamond = np.abs(np.sin(xx * 0.5 + yy * 0.5)) * np.abs(np.sin(xx * 0.5 - yy * 0.5))
    gold_border = (np.abs(diamond - 0.22) < 0.042).astype(np.float32)
    medallion = (diamond > 0.58).astype(np.float32)

    # Multi-frequency tufted loop pile + subtle directional brushing + organic dye variation
    tuft_x = np.sin(np.linspace(0, 128 * math.pi, SZ, endpoint=False))[None, :]
    tuft_y = np.sin(np.linspace(0, 128 * math.pi, SZ, endpoint=False))[:, None]
    loop_weave = (tuft_x * tuft_y) * 0.045
    fiber = rng.normal(0.0, 0.075, (SZ, SZ)).astype(np.float32) + loop_weave
    dye_var = smooth_noise((SZ, SZ), 2, 3) * 0.12 - 0.06
    walk_wear = smooth_noise((SZ, SZ), 1, 4) * 0.14  # subtle matted traffic lane wear

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 68 + diamond * 30 + gold_border * 60 + medallion * 20 + fiber * 24 + dye_var * 32 - walk_wear * 18
    albedo[:, :, 1] = 10 + diamond * 6 + gold_border * 44 + medallion * 4 + fiber * 8 + dye_var * 8
    albedo[:, :, 2] = 15 + diamond * 8 + gold_border * 13 + medallion * 5 + fiber * 8 + dye_var * 10
    h = np.clip(0.5 + diamond * 0.28 + gold_border * 0.20 + fiber * 2.2 - walk_wear * 0.35, 0, 1)
    rough = np.clip(0.86 + walk_wear * 0.07 + fiber * 0.06, 0.84, 0.96)

    save_rgb(albedo, os.path.join(TEX_DIR, "cabaret_carpet.png"))
    save_rgb(height_to_normal(h, 3.8), os.path.join(TEX_DIR, "carpet_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "carpet_rough.png"))


def gen_tiffany_mosaic():
    # Multi-color leaded Tiffany stained-glass mosaic (amber, ruby, emerald, honey-gold + dark bronze lead cames)
    img = Image.new("RGB", (SZ, SZ), (28, 18, 12))
    d = ImageDraw.Draw(img)
    palette = [
        (242, 162, 42),  # Warm amber
        (215, 72, 34),   # Ruby orange
        (248, 206, 86),  # Honey gold
        (46, 156, 112),  # Emerald accent
        (195, 42, 58),   # Deep ruby
        (236, 134, 36),  # Sunset amber
    ]
    rows, cols = 12, 16
    cw, ch = SZ // cols, SZ // rows
    for r in range(rows):
        for c in range(cols):
            x0, y0 = c * cw, r * ch
            col = palette[(r * 3 + c * 5) % len(palette)]
            # Brighter band near equator of the orb
            eq = 1.0 - abs(r - rows * 0.5) / (rows * 0.6)
            col = tuple(int(min(255, chv * (0.72 + 0.35 * eq))) for chv in col)
            d.rectangle([x0 + 2, y0 + 2, x0 + cw - 2, y0 + ch - 2], fill=col, outline=(24, 16, 10), width=3)
    path = os.path.join(PBR_DIR, "tiffany_mosaic.png")
    img.save(path)
    print("Saved", path)


def gen_disco_caustics():
    # Drifting Classic Cabaret warm amber/gold/ruby bokeh light speckles on transparent RGBA for carpet projection
    rgba = np.zeros((SZ, SZ, 4), dtype=np.float32)
    yy, xx = np.mgrid[0:SZ, 0:SZ]
    colors = [(255, 195, 85), (255, 120, 75), (255, 225, 140), (245, 75, 115)]
    for _ in range(72):
        cx = rng.uniform(24, SZ - 24)
        cy = rng.uniform(24, SZ - 24)
        rad = rng.uniform(6.0, 18.0)
        col = colors[int(rng.integers(0, len(colors)))]
        dist = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
        glow = np.clip(1.0 - dist / rad, 0.0, 1.0)
        glow = np.power(glow, 2.2) * rng.uniform(0.35, 0.72)
        for ch in range(3):
            rgba[:, :, ch] = np.maximum(rgba[:, :, ch], glow * col[ch])
        rgba[:, :, 3] = np.clip(rgba[:, :, 3] + glow * 255.0, 0, 255)
    path = os.path.join(TEX_DIR, "disco_caustics.png")
    Image.fromarray(rgba.clip(0, 255).astype(np.uint8), mode="RGBA").save(path)
    print("Saved", path)


def gen_japanese_exit_sign():
    # Iconic glowing green Japanese emergency exit sign (running person silhouette)
    img = Image.new("RGB", (256, 128), (18, 165, 76))
    d = ImageDraw.Draw(img)
    d.rectangle([6, 6, 250, 122], outline=(235, 255, 240), width=6)
    # Stylized white running-man pictogram + doorway arrow
    d.rectangle([24, 22, 120, 106], fill=(235, 255, 240))
    d.ellipse([58, 30, 78, 50], fill=(18, 165, 76))
    d.polygon([(62, 52), (82, 56), (92, 82), (76, 86), (66, 70), (50, 96), (40, 92), (54, 62)], fill=(18, 165, 76))
    # Bold right arrow
    d.polygon([(145, 52), (195, 52), (195, 34), (234, 64), (195, 94), (195, 76), (145, 76)], fill=(235, 255, 240))
    path = os.path.join(PBR_DIR, "exit_sign_jp.png")
    img.save(path)
    print("Saved", path)


def gen_contact_shadow():
    s = 256
    yy, xx = np.mgrid[0:s, 0:s]
    dx = (xx - s * 0.5) / (s * 0.5)
    dy = (yy - s * 0.5) / (s * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    alpha = np.clip(1.0 - r, 0.0, 1.0)
    alpha = (np.power(alpha, 1.7) * 0.64 * 255.0).astype(np.uint8)
    rgba = np.zeros((s, s, 4), dtype=np.uint8)
    rgba[:, :, 0], rgba[:, :, 1], rgba[:, :, 2], rgba[:, :, 3] = 8, 2, 4, alpha
    path = os.path.join(PBR_DIR, "contact_shadow.png")
    Image.fromarray(rgba, mode="RGBA").save(path)
    print("Saved", path)


if __name__ == "__main__":
    gen_velvet()
    gen_mahogany()
    gen_brushed_brass()
    gen_nero_stone()
    gen_high_pile_carpet()
    gen_tiffany_mosaic()
    gen_disco_caustics()
    gen_japanese_exit_sign()
    gen_contact_shadow()
