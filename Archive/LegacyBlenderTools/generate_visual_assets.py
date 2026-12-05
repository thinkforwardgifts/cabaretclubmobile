import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

BASE = r"C:\Users\erics\CabaretClubMobile"
TEX_DIR = os.path.join(BASE, "Assets", "Textures")
UI_DIR = os.path.join(BASE, "Assets", "Resources", "UI")
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(UI_DIR, exist_ok=True)


def height_to_normal(height: np.ndarray, strength: float = 3.0) -> Image.Image:
    dy, dx = np.gradient(height.astype(np.float32))
    nx = -dx * strength
    ny = -dy * strength
    nz = np.ones_like(height, dtype=np.float32)
    norm = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-8
    r = np.clip((nx / norm * 0.5 + 0.5) * 255, 0, 255).astype(np.uint8)
    g = np.clip((ny / norm * 0.5 + 0.5) * 255, 0, 255).astype(np.uint8)
    b = np.clip((nz / norm * 0.5 + 0.5) * 255, 0, 255).astype(np.uint8)
    return Image.fromarray(np.stack([r, g, b], axis=-1), "RGB")


def make_marble_textures(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Multi-octave turbulence for marble veins
    n = np.zeros((size, size), dtype=np.float32)
    rng = np.random.default_rng(42)
    for freq, amp in [(2, 1.0), (4, 0.5), (8, 0.25), (16, 0.125), (32, 0.06)]:
        ph1, ph2 = rng.uniform(0, 2 * np.pi, 2)
        n += amp * np.sin(2 * np.pi * freq * x + ph1 + 1.5 * np.sin(2 * np.pi * freq * y + ph2))
    veins = np.abs(np.sin(2 * np.pi * (x * 2.0 + y * 1.5) + n * 1.4))
    vein_mask = np.clip(1.0 - veins, 0.0, 1.0) ** 6.0

    # Rich royal-plum marble with bright champagne gold veins
    r = np.clip(52 + vein_mask * 190, 0, 255)
    g = np.clip(24 + vein_mask * 155, 0, 255)
    b = np.clip(74 + vein_mask * 65, 0, 255)

    # Subtle tile grout lines (2x2 tiles)
    gx = (np.mod(x * 2.0, 1.0) < 0.008) | (np.mod(y * 2.0, 1.0) < 0.008)
    r[gx] *= 0.4
    g[gx] *= 0.4
    b[gx] *= 0.4

    albedo = Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB")
    albedo.save(os.path.join(TEX_DIR, "marble_albedo.png"))

    h = np.where(gx, 0.0, 0.8) + vein_mask * 0.15
    height_to_normal(h, 4.0).save(os.path.join(TEX_DIR, "marble_normal.png"))


def make_velvet_textures(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Diamond tufting pattern
    u = (x * 6.0 + y * 6.0) % 1.0 - 0.5
    v = (x * 6.0 - y * 6.0) % 1.0 - 0.5
    dist = np.sqrt(u * u + v * v)
    puff = np.clip(1.0 - (dist / 0.52) ** 2, 0.0, 1.0) ** 0.65
    # Button dimple at diamond corners
    dimple = np.exp(-((np.abs(u) - 0.5) ** 2 + (np.abs(v) - 0.5) ** 2) * 35.0)
    h = puff - dimple * 0.35

    rng = np.random.default_rng(7)
    micro = rng.normal(0, 0.03, (size, size)).astype(np.float32)
    h = h + micro

    # Rich crimson velvet shading
    shade = 0.55 + 0.45 * puff
    r = np.clip(138 * shade, 0, 255)
    g = np.clip(12 * shade, 0, 255)
    b = np.clip(54 * shade, 0, 255)
    Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB").save(os.path.join(TEX_DIR, "velvet_albedo.png"))
    height_to_normal(h, 6.0).save(os.path.join(TEX_DIR, "velvet_normal.png"))


def make_carpet_textures(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    # Ornate repeating diamond + medallion pattern
    p1 = np.cos(2 * np.pi * x * 6.0) * np.cos(2 * np.pi * y * 6.0)
    p2 = np.sin(2 * np.pi * (x + y) * 12.0) * 0.3
    gold_trim = np.clip((p1 + p2 - 0.65) * 4.0, 0.0, 1.0)
    rng = np.random.default_rng(11)
    pile = rng.normal(0, 0.06, (size, size)).astype(np.float32)

    r = np.clip(110 + gold_trim * 95 + pile * 30, 0, 255)
    g = np.clip(16 + gold_trim * 75 + pile * 12, 0, 255)
    b = np.clip(42 + gold_trim * 18 + pile * 18, 0, 255)
    Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB").save(os.path.join(TEX_DIR, "carpet_albedo.png"))
    height_to_normal(pile + gold_trim * 0.2, 3.0).save(os.path.join(TEX_DIR, "carpet_normal.png"))


def make_wood_textures(size=512):
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    grain = np.sin(2 * np.pi * (x * 18.0 + 0.25 * np.sin(2 * np.pi * y * 3.0))) * 0.5 + 0.5
    plank = (np.mod(x * 4.0, 1.0) < 0.015)
    r = np.clip(38 + grain * 26, 0, 255)
    g = np.clip(14 + grain * 10, 0, 255)
    b = np.clip(20 + grain * 12, 0, 255)
    r[plank] *= 0.35
    g[plank] *= 0.35
    b[plank] *= 0.35
    Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB").save(os.path.join(TEX_DIR, "wood_albedo.png"))
    h = grain * 0.2 - np.where(plank, 0.5, 0.0)
    height_to_normal(h, 4.0).save(os.path.join(TEX_DIR, "wood_normal.png"))


def make_rounded_ui(filename, size, radius, top_col, bot_col, border_col, border_w=3):
    w, h = size
    # Supersample 2x for crisp anti-aliased edges
    sw, sh = w * 2, h * 2
    sr = radius * 2
    sbw = border_w * 2

    img = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    # Vertical gradient fill
    grad = Image.new("RGBA", (sw, sh))
    g_arr = np.zeros((sh, sw, 4), dtype=np.uint8)
    for y in range(sh):
        t = y / max(1, sh - 1)
        for c in range(4):
            g_arr[y, :, c] = int(top_col[c] * (1 - t) + bot_col[c] * t)
    # Subtle top glass specular highlight
    spec_h = max(1, sh // 4)
    for y in range(spec_h):
        s = (1.0 - y / spec_h) * 28
        g_arr[y, :, :3] = np.clip(g_arr[y, :, :3].astype(np.int32) + int(s), 0, 255)
    grad = Image.fromarray(g_arr, "RGBA")

    mask = Image.new("L", (sw, sh), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle([0, 0, sw - 1, sh - 1], radius=sr, fill=255)
    img.paste(grad, (0, 0), mask)

    if border_col is not None and sbw > 0:
        b_layer = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
        bd = ImageDraw.Draw(b_layer)
        bd.rounded_rectangle([sbw // 2, sbw // 2, sw - 1 - sbw // 2, sh - 1 - sbw // 2], radius=max(2, sr - sbw // 2), outline=border_col, width=sbw)
        img = Image.alpha_composite(img, b_layer)

    out = img.resize((w, h), Image.Resampling.LANCZOS)
    out.save(os.path.join(UI_DIR, filename))


def main():
    make_marble_textures()
    make_velvet_textures()
    make_carpet_textures()
    make_wood_textures()

    # Studio cabaret-style 256x256 9-slice UI sprites (thick metallic gold frames + deep crimson velvet)
    make_rounded_ui("Panel_Glass.png", (256, 256), 28, (30, 10, 18, 240), (14, 5, 10, 246), (255, 215, 64, 245), border_w=5)
    make_rounded_ui("Card_Velvet.png", (256, 256), 24, (118, 14, 38, 242), (52, 6, 18, 246), (255, 215, 64, 235), border_w=4)
    make_rounded_ui("Btn_NeonPink.png", (256, 128), 22, (255, 45, 95, 255), (168, 12, 48, 255), (255, 215, 85, 255), border_w=4)
    make_rounded_ui("Btn_Gold.png", (256, 128), 22, (255, 224, 96, 255), (195, 132, 16, 255), (255, 248, 195, 255), border_w=4)
    make_rounded_ui("Btn_DarkGlass.png", (256, 128), 22, (48, 18, 30, 242), (22, 8, 14, 248), (218, 170, 52, 215), border_w=3)
    make_rounded_ui("Bar_Track.png", (64, 32), 14, (12, 5, 10, 245), (22, 10, 16, 245), (195, 148, 45, 160), border_w=2)
    make_rounded_ui("Bar_Fill.png", (64, 32), 14, (255, 255, 255, 255), (220, 220, 228, 255), None, border_w=0)
    make_rounded_ui("Badge_Circle.png", (64, 64), 31, (255, 45, 85, 255), (175, 12, 42, 255), (255, 215, 80, 255), border_w=3)
    print("Generated PBR textures and 9-slice UI sprites!")


if __name__ == "__main__":
    main()
