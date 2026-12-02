import os
import numpy as np
from PIL import Image

BRAIN = r"C:\Users\erics\.gemini\antigravity\brain\0b04c689-d81f-4b04-ba1d-72f2ff9caea6"
BASE = r"C:\Users\erics\CabaretClubMobile"
HOST_CHAR_DIR = os.path.join(BASE, "Assets", "Resources", "Characters", "Hostesses")
CUST_CHAR_DIR = os.path.join(BASE, "Assets", "Resources", "Characters", "Customers")
PORT_DIR = os.path.join(BASE, "Assets", "Resources", "Portraits")
os.makedirs(HOST_CHAR_DIR, exist_ok=True)
os.makedirs(CUST_CHAR_DIR, exist_ok=True)


def chroma_cutout_green(src_path, dst_sprite_path, dst_portrait_path=None):
    img = Image.open(src_path).convert("RGBA")
    arr = np.array(img, dtype=np.float32)
    r, g, b = arr[:, :, 0], arr[:, :, 1], arr[:, :, 2]

    # Green dominance metric (works cleanly on #00FF00 studio chroma with soft edge feathering + green despill)
    max_rb = np.maximum(r, b)
    green_excess = g - max_rb
    # Soft matte: fully transparent where green_excess > 45, fully opaque where < 16
    alpha = np.clip(1.0 - (green_excess - 16.0) / 30.0, 0.0, 1.0)
    # Despill green fringe on semi-transparent edge pixels
    spill = np.maximum(0.0, g - max_rb)
    g_clean = g - spill * np.clip((1.0 - alpha) * 1.2 + 0.35, 0.0, 1.0)

    out = np.stack([r, g_clean, b, alpha * 255.0], axis=-1).clip(0, 255).astype(np.uint8)
    cut = Image.fromarray(out, mode="RGBA")
    # Crop tight around non-transparent pixels while keeping clean bottom grounding
    bbox = cut.getbbox()
    if bbox:
        cut = cut.crop(bbox)
    cut.thumbnail((512, 512), Image.Resampling.LANCZOS)
    cut.save(dst_sprite_path)
    print("Cut out 2.5D character sprite ->", dst_sprite_path)

    # Also save matching realistic 256x256 portrait (top bust crop on warm dark club backdrop)
    if dst_portrait_path:
        w, h = cut.size
        crop_h = int(min(h, w * 0.92))
        bust = cut.crop((0, 0, w, crop_h))
        bg = Image.new("RGBA", (256, 256), (32, 10, 16, 255))
        bust.thumbnail((248, 248), Image.Resampling.LANCZOS)
        ox = (256 - bust.width) // 2
        oy = 256 - bust.height
        bg.alpha_composite(bust, (ox, oy))
        bg.save(dst_portrait_path)
        print("Saved realistic portrait ->", dst_portrait_path)


if __name__ == "__main__":
    host_map = [
        ("sakura_cabaret_hostess_render_1796244093288.jpg", "host_h1.png", "h1.png"),
        ("reiko_hostess_chroma_render_1796244097563.jpg",   "host_h5.png", "h5.png"),
        ("kaguya_hostess_chroma_green_1796244098174.jpg",   "host_h8.png", "h8.png"),
    ]
    for src_name, sp_name, port_name in host_map:
        src = os.path.join(BRAIN, src_name)
        if os.path.exists(src):
            chroma_cutout_green(src, os.path.join(HOST_CHAR_DIR, sp_name), os.path.join(PORT_DIR, port_name))
