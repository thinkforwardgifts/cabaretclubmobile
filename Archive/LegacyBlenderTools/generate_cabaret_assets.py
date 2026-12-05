import os
import numpy as np
from PIL import Image, ImageDraw

BASE = r"C:\Users\erics\CabaretClubMobile"
TEX_DIR = os.path.join(BASE, "Assets", "Textures")
UI_DIR = os.path.join(BASE, "Assets", "Resources", "UI")
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(UI_DIR, exist_ok=True)


def make_cabaret_carpet(size=512):
    """Dark espresso-brown carpet with subtle warm gold/bronze diamond medallions (Classic Cabaret Club)."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32) / size
    u = np.abs(((x * 4.0) % 1.0) - 0.5)
    v = np.abs(((y * 4.0) % 1.0) - 0.5)
    diamond = np.abs((u + v) - 0.42)
    line = np.clip(1.0 - diamond * 22.0, 0.0, 1.0)
    center = np.clip(1.0 - np.sqrt((u) ** 2 + (v) ** 2) * 7.5, 0.0, 1.0) * 0.65
    pat = np.clip(line * 0.75 + center, 0.0, 1.0)

    rng = np.random.default_rng(19)
    pile = rng.normal(0, 0.03, (size, size)).astype(np.float32)

    r = np.clip(32 + pat * 58 + pile * 18, 0, 255)
    g = np.clip(20 + pat * 38 + pile * 12, 0, 255)
    b = np.clip(14 + pat * 20 + pile * 8, 0, 255)
    Image.fromarray(np.stack([r, g, b], axis=-1).astype(np.uint8), "RGB").save(os.path.join(TEX_DIR, "cabaret_carpet.png"))


def make_disco_mosaic(size=512):
    """Warm amber, gold, and ruby mosaic tile texture for the center Cabaret Club disco ball."""
    tiles = 24
    arr = np.zeros((size, size, 3), dtype=np.uint8)
    rng = np.random.default_rng(88)
    palette = [
        (235, 165, 55),
        (210, 115, 42),
        (185, 65, 38),
        (248, 210, 110),
        (145, 78, 45),
        (220, 138, 60),
    ]
    step = size // tiles
    for ty in range(tiles):
        for tx in range(tiles):
            col = palette[rng.integers(0, len(palette))]
            y0, y1 = ty * step, min(size, (ty + 1) * step)
            x0, x1 = tx * step, min(size, (tx + 1) * step)
            arr[y0:y1, x0:x1] = col
            # Dark grout border
            arr[y0:y0 + 2, x0:x1] = (28, 16, 12)
            arr[y0:y1, x0:x0 + 2] = (28, 16, 12)
    Image.fromarray(arr, "RGB").save(os.path.join(TEX_DIR, "disco_mosaic.png"))


def make_wireframe_sprite(filename, size, radius, fill_rgba, border_rgba, border_w=2, inner_border_rgba=None):
    w, h = size
    sw, sh = w * 2, h * 2
    img = Image.new("RGBA", (sw, sh), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([border_w, border_w, sw - 1 - border_w, sh - 1 - border_w], radius=radius * 2, fill=fill_rgba, outline=border_rgba, width=border_w * 2)
    if inner_border_rgba is not None:
        pad = border_w * 4
        d.rounded_rectangle([pad, pad, sw - 1 - pad, sh - 1 - pad], radius=max(2, radius * 2 - pad), outline=inner_border_rgba, width=2)
    img.resize((w, h), Image.Resampling.LANCZOS).save(os.path.join(UI_DIR, filename))


def main():
    make_cabaret_carpet()
    make_disco_mosaic()
    # Ultra-clean Classic Cabaret minimalist transparent wireframe UI frames
    make_wireframe_sprite("cabaret_Frame.png", (128, 128), 8, (14, 10, 12, 135), (235, 225, 200, 195), border_w=1)
    make_wireframe_sprite("cabaret_Bubble.png", (128, 128), 10, (18, 14, 16, 155), (240, 232, 210, 210), border_w=2, inner_border_rgba=(240, 232, 210, 85))
    make_wireframe_sprite("cabaret_BubbleGold.png", (128, 128), 10, (48, 36, 10, 185), (255, 225, 85, 255), border_w=3)
    make_wireframe_sprite("cabaret_Slot.png", (128, 128), 6, (42, 36, 40, 150), (200, 190, 175, 160), border_w=1)
    print("Generated Classic Cabaret carpet, disco ball mosaic, and minimalist wireframe UI sprites!")


if __name__ == "__main__":
    main()
