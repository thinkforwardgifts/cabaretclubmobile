"""
Generates high-detail PBR surface maps for all MPFB2 3D Characters (Hostesses, Customers, Bartender):
  - skin_hostess_albedo.png / skin_customer_albedo.png / skin_normal.png (warm organic tone + fine pores)
  - suit_wool_albedo.png / suit_pinstripe_albedo.png / suit_wool_normal.png (worsted twill & crisp pinstripes)
  - gown_satin_normal.png (fine diagonal satin/silk weave micro-normal)
"""
import math
import os
import numpy as np
from PIL import Image

ROOT = r"C:\Users\erics\CabaretClubMobile"
PBR_DIR = os.path.join(ROOT, "Assets", "Textures", "PBR")
os.makedirs(PBR_DIR, exist_ok=True)

SZ = 512
RNG = np.random.default_rng(777)


def height_to_normal(h, strength=1.8):
    gx = (np.roll(h, -1, axis=1) - np.roll(h, 1, axis=1)) * strength
    gy = (np.roll(h, -1, axis=0) - np.roll(h, 1, axis=0)) * strength
    nx, ny, nz = -gx, -gy, np.ones_like(h)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-6
    return np.stack([((nx / norm) * 0.5 + 0.5) * 255,
                     ((ny / norm) * 0.5 + 0.5) * 255,
                     ((nz / norm) * 0.5 + 0.5) * 255], axis=-1).clip(0, 255).astype(np.uint8)


def save_rgb(arr, name):
    p = os.path.join(PBR_DIR, name)
    Image.fromarray(arr.clip(0, 255).astype(np.uint8), "RGB").save(p)
    print("Saved", p)


def smooth_noise(freq=6):
    y = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    x = np.linspace(0, 2 * math.pi, SZ, endpoint=False)
    xx, yy = np.meshgrid(x, y)
    n = np.zeros((SZ, SZ), dtype=np.float32)
    for k in range(1, 4):
        n += (np.sin(xx * freq * k + RNG.uniform(0, 6.28)) * np.cos(yy * freq * k + RNG.uniform(0, 6.28))) / k
    return (n - n.min()) / (n.max() - n.min() + 1e-6)


def main():
    # 1. Organic Skin Albedo & Pore Normal (subtle warm flush + micro-pores, zero flat plastic!)
    pores = RNG.normal(0.0, 0.035, (SZ, SZ)).astype(np.float32)
    mottle = smooth_noise(4) * 0.08 - 0.04
    for name, base in (("skin_hostess_albedo.png", (226, 178, 150)), ("skin_customer_albedo.png", (208, 160, 130))):
        alb = np.zeros((SZ, SZ, 3), dtype=np.float32)
        alb[:, :, 0] = base[0] + mottle * 34 + pores * 12
        alb[:, :, 1] = base[1] + mottle * 20 + pores * 9
        alb[:, :, 2] = base[2] + mottle * 16 + pores * 8
        save_rgb(alb, name)
    save_rgb(height_to_normal(np.clip(0.5 + pores * 1.4, 0, 1), 1.2), "skin_normal.png")

    # 2. Worsted Suit Wool & Pinstripe Weave
    yy, xx = np.mgrid[0:SZ, 0:SZ].astype(np.float32)
    twill = np.sin((xx + yy) * 0.85) * 0.5 + 0.5
    fiber = RNG.normal(0.0, 0.03, (SZ, SZ)).astype(np.float32)
    wool_h = np.clip(0.5 + twill * 0.22 + fiber * 1.5, 0, 1)

    wool_alb = np.zeros((SZ, SZ, 3), dtype=np.float32)
    wool_alb[:, :, 0] = 36 + twill * 10 + fiber * 14
    wool_alb[:, :, 1] = 40 + twill * 11 + fiber * 14
    wool_alb[:, :, 2] = 52 + twill * 13 + fiber * 16
    save_rgb(wool_alb, "suit_wool_albedo.png")

    # Crisp VIP Pinstripe Suit
    stripe = ((xx % 18) < 1.6).astype(np.float32)
    pin_alb = wool_alb.copy()
    pin_alb[:, :, 0] += stripe * 34
    pin_alb[:, :, 1] += stripe * 32
    pin_alb[:, :, 2] += stripe * 28
    save_rgb(pin_alb, "suit_pinstripe_albedo.png")
    save_rgb(height_to_normal(wool_h, 2.2), "suit_wool_normal.png")

    # 3. Hostess Satin / Silk Diagonal Micro-Normal
    satin = np.sin((xx * 1.4 - yy * 0.7)) * 0.16 + RNG.normal(0.0, 0.02, (SZ, SZ)).astype(np.float32)
    save_rgb(height_to_normal(np.clip(0.5 + satin, 0, 1), 1.6), "gown_satin_normal.png")


if __name__ == "__main__":
    main()
    print("Character PBR textures complete!")
