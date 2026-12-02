import os
import math
import numpy as np
from PIL import Image

BASE = r"C:\Users\erics\CabaretClubMobile"
PBR_DIR = os.path.join(BASE, "Assets", "Textures", "PBR")
TEX_DIR = os.path.join(BASE, "Assets", "Textures")
os.makedirs(PBR_DIR, exist_ok=True)
os.makedirs(TEX_DIR, exist_ok=True)

SZ = 512
rng = np.random.default_rng(1988)  # Yakuza 0 year seed!


def height_to_normal(h, strength=2.0):
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx = -gx
    ny = -gy
    nz = np.ones_like(h)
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
        ph1 = rng.uniform(0, 6.28)
        ph2 = rng.uniform(0, 6.28)
        n += (np.sin(xx * freq_x * k + ph1) * np.cos(yy * freq_y * k + ph2)) / k
    n = (n - n.min()) / (n.max() - n.min() + 1e-6)
    return n


def gen_velvet():
    # Deep crimson oxblood velvet (#38060B) with woven directional nap & seat compression roughness
    fine = rng.normal(0.0, 0.04, (SZ, SZ)).astype(np.float32)
    nap = smooth_noise((SZ, SZ), 3, 18) * 0.6 + smooth_noise((SZ, SZ), 9, 4) * 0.4
    h = np.clip(nap * 0.65 + fine + 0.25, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 56 + nap * 26 + fine * 18
    albedo[:, :, 1] = 6 + nap * 7 + fine * 4
    albedo[:, :, 2] = 11 + nap * 10 + fine * 6
    rough = np.clip(0.78 + nap * 0.10 + fine * 0.05, 0.72, 0.92)

    save_rgb(albedo, os.path.join(PBR_DIR, "velvet_albedo.png"))
    save_rgb(height_to_normal(h, 2.2), os.path.join(PBR_DIR, "velvet_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "velvet_rough.png"))


def gen_mahogany():
    # Dark stained ebony walnut / oiled mahogany (#1B0B06) with vertical open-pore wood grain
    y = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    warp = smooth_noise((SZ, SZ), 2, 4) * 2.4
    grain = np.sin(xx * 22.0 + warp) * 0.5 + 0.5
    pores = rng.uniform(0, 1, (SZ, SZ)).astype(np.float32)
    pores = (pores > 0.92).astype(np.float32) * 0.35
    h = np.clip(grain * 0.65 - pores + 0.3, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 24 + grain * 18 - pores * 12
    albedo[:, :, 1] = 10 + grain * 9 - pores * 6
    albedo[:, :, 2] = 6 + grain * 5 - pores * 4
    rough = np.clip(0.34 + (1.0 - grain) * 0.12 + pores * 0.18, 0.28, 0.58)

    save_rgb(albedo, os.path.join(PBR_DIR, "mahogany_albedo.png"))
    save_rgb(height_to_normal(h, 2.4), os.path.join(PBR_DIR, "mahogany_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "mahogany_rough.png"))


def gen_brushed_brass():
    # Aged brushed brass (#C89A2E) with horizontal micro-brush streaks & subtle patina (NO flat yellow!)
    row_noise = rng.normal(0.0, 0.08, (SZ, 1)).astype(np.float32)
    streaks = np.repeat(row_noise, SZ, axis=1) + rng.normal(0.0, 0.025, (SZ, SZ)).astype(np.float32)
    patina = smooth_noise((SZ, SZ), 3, 3)
    h = np.clip(0.5 + streaks * 1.4, 0, 1)

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 185 + streaks * 40 - patina * 28
    albedo[:, :, 1] = 142 + streaks * 32 - patina * 26
    albedo[:, :, 2] = 44 + streaks * 14 - patina * 14
    rough = np.clip(0.24 + patina * 0.12 + np.abs(streaks) * 0.25, 0.20, 0.42)

    save_rgb(albedo, os.path.join(PBR_DIR, "brass_albedo.png"))
    save_rgb(height_to_normal(h, 1.8), os.path.join(PBR_DIR, "brass_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "brass_rough.png"))


def gen_nero_stone():
    # Polished dark Nero/Emperador stone (#181414) with warm mineral veins & subtle glass-ring roughness
    y = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    turb = smooth_noise((SZ, SZ), 4, 4) * 3.5 + smooth_noise((SZ, SZ), 9, 9) * 1.2
    vein = np.power(np.abs(np.sin(xx * 2.0 + yy * 1.5 + turb)), 14.0)
    speck = rng.normal(0.0, 0.02, (SZ, SZ)).astype(np.float32)

    # Subtle circular cocktail glass condensation rings in roughness
    rr = np.sqrt(((xx - 2.2) ** 2 + (yy - 3.6) ** 2))
    ring = np.exp(-((rr - 0.55) ** 2) / 0.0025) * 0.08

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 28 + vein * 92 + speck * 18
    albedo[:, :, 1] = 22 + vein * 74 + speck * 14
    albedo[:, :, 2] = 20 + vein * 54 + speck * 12
    rough = np.clip(0.18 + vein * 0.08 - ring + speck * 0.4, 0.10, 0.30)
    h = np.clip(0.5 + vein * 0.25 + speck, 0, 1)

    save_rgb(albedo, os.path.join(PBR_DIR, "nero_stone_albedo.png"))
    save_rgb(height_to_normal(h, 1.2), os.path.join(PBR_DIR, "nero_stone_normal.png"))
    save_gray(rough, os.path.join(PBR_DIR, "nero_stone_rough.png"))


def gen_high_pile_carpet():
    # High-pile dark crimson diamond damask carpet (#34060A field, #200306 motif, subtle warm gold thread)
    y = np.linspace(0, 8 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 8 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    diamond = np.abs(np.sin(xx * 0.5 + yy * 0.5)) * np.abs(np.sin(xx * 0.5 - yy * 0.5))
    gold_line = (np.abs(diamond - 0.18) < 0.035).astype(np.float32)
    fiber = rng.normal(0.0, 0.06, (SZ, SZ)).astype(np.float32)
    wear = smooth_noise((SZ, SZ), 2, 2) * 0.12

    albedo = np.zeros((SZ, SZ, 3), dtype=np.float32)
    albedo[:, :, 0] = 44 + diamond * 22 + gold_line * 48 + fiber * 18 + wear * 14
    albedo[:, :, 1] = 6 + diamond * 5 + gold_line * 32 + fiber * 6
    albedo[:, :, 2] = 9 + diamond * 6 + gold_line * 8 + fiber * 6
    h = np.clip(0.5 + diamond * 0.25 + fiber * 1.6, 0, 1)

    save_rgb(albedo, os.path.join(TEX_DIR, "yakuza_carpet.png"))
    save_rgb(height_to_normal(h, 3.0), os.path.join(TEX_DIR, "carpet_normal.png"))


def gen_contact_shadow():
    # Soft radial dark-claret alpha decal for guaranteed mobile 60 FPS grounding under ottomans/tables/stools
    s = 256
    yy, xx = np.mgrid[0:s, 0:s]
    dx = (xx - s * 0.5) / (s * 0.5)
    dy = (yy - s * 0.5) / (s * 0.5)
    r = np.sqrt(dx * dx + dy * dy)
    alpha = np.clip(1.0 - r, 0.0, 1.0)
    alpha = (np.power(alpha, 1.8) * 0.54 * 255.0).astype(np.uint8)
    rgba = np.zeros((s, s, 4), dtype=np.uint8)
    rgba[:, :, 0] = 8
    rgba[:, :, 1] = 2
    rgba[:, :, 2] = 4
    rgba[:, :, 3] = alpha
    path = os.path.join(PBR_DIR, "contact_shadow.png")
    Image.fromarray(rgba, mode="RGBA").save(path)
    print("Saved", path)


if __name__ == "__main__":
    gen_velvet()
    gen_mahogany()
    gen_brushed_brass()
    gen_nero_stone()
    gen_high_pile_carpet()
    gen_contact_shadow()
