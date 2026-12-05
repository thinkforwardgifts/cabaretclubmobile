"""
Creates clean seated 2.5D customer cutouts (Assets/Resources/Characters/Customers/cust_01.png .. cust_20.png)
from our 8 photorealistic Classic Cabaret customer renders (Assets/Resources/Portraits/Customers/cust_01..08.png)
plus 12 subtle suit-tone variants for archetypes 9..20 so EVERY guest in EVERY booth has a real face,
hair, suit, tie, and warm club lighting — zero grey mannequins!
"""
import os
import colorsys
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance

ROOT = r"C:\Users\erics\CabaretClubMobile"
SRC_DIR = os.path.join(ROOT, "Assets", "Resources", "Portraits", "Customers")
DST_DIR = os.path.join(ROOT, "Assets", "Resources", "Characters", "Customers")
os.makedirs(DST_DIR, exist_ok=True)


def extract_seated_customer(src_path, out_size=768, suit_hue_shift=0.0, flip_x=False, warmth=1.0):
    im = Image.open(src_path).convert("RGBA")
    if flip_x:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    im = im.resize((out_size, out_size), Image.LANCZOS)
    arr = np.array(im, dtype=np.float32)
    h, w, _ = arr.shape

    # Sample background color from top-left and top-right corners (club bokeh behind head)
    corner_tl = arr[:48, :48, :3].reshape(-1, 3)
    corner_tr = arr[:48, -48:, :3].reshape(-1, 3)
    bg_samples = np.concatenate([corner_tl, corner_tr], axis=0)
    bg_mean = np.median(bg_samples, axis=0)

    # Color distance from corner bokeh backdrop
    dist = np.linalg.norm(arr[:, :, :3] - bg_mean[None, None, :], axis=2)

    # Anatomical seated bust/torso prior:
    # Head centered around (0.50, 0.28), shoulders widening smoothly from y=0.45 down to y=0.98
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    yn = yy / h
    xn = xx / w

    # Head ellipse
    head_d = ((xn - 0.50) / 0.23) ** 2 + ((yn - 0.30) / 0.24) ** 2
    # Shoulders / suited torso dome (wide at bottom, smoothly tapering up)
    torso_w = np.clip(0.24 + (yn - 0.42) * 0.65, 0.22, 0.44)
    torso_d = np.where(yn >= 0.42, ((xn - 0.50) / torso_w) ** 2, 99.0)

    # Combine anatomical silhouette with background-color separation so hair & dark suits stay crisp
    in_head = head_d <= 1.05
    in_torso = (yn >= 0.44) & (torso_d <= 1.02)
    # Soft outer halo where color clearly differs from bokeh corners
    near_silhouette = (head_d <= 1.45) | ((yn >= 0.40) & (torso_d <= 1.25))
    fg_color = dist > 38.0

    mask = np.where(in_head | in_torso, 1.0, np.where(near_silhouette & fg_color, 0.85, 0.0))

    # Feather edges cleanly (no boxy rectangle ever!) and fade very top corners
    mask_img = Image.fromarray((mask * 255).astype(np.uint8), "L")
    mask_img = mask_img.filter(ImageFilter.GaussianBlur(radius=9))
    mask_arr = np.array(mask_img, dtype=np.float32) / 255.0

    # Gently taper the outer left/right/top edges to 0 so it sits seamlessly inside the velvet booth
    edge_x = np.clip(np.minimum(xn, 1.0 - xn) / 0.08, 0.0, 1.0)
    edge_top = np.clip(yn / 0.05, 0.0, 1.0)
    edge_bot = np.clip((1.0 - yn) / 0.04, 0.0, 1.0)
    alpha = np.clip(mask_arr * edge_x * edge_top * edge_bot, 0.0, 1.0)

    # Subtle suit/jacket tint variation for archetypes 9..20 (preserve skin tones!)
    rgb = arr[:, :, :3].copy()
    if abs(suit_hue_shift) > 0.001:
        r, g, b = rgb[:, :, 0] / 255.0, rgb[:, :, 1] / 255.0, rgb[:, :, 2] / 255.0
        is_lower = yn > 0.48
        is_skin = (r > 0.42) & (g > 0.25) & (b > 0.15) & (r > g) & (g > b)
        suit_px = is_lower & (~is_skin) & (alpha > 0.1)
        ys_i, xs_i = np.where(suit_px)
        for y, x in zip(ys_i, xs_i):
            hh, ss, vv = colorsys.rgb_to_hsv(r[y, x], g[y, x], b[y, x])
            hh = (hh + suit_hue_shift) % 1.0
            nr, ng, nb = colorsys.hsv_to_rgb(hh, min(1.0, ss * 1.15), vv)
            rgb[y, x, 0] = nr * 255.0
            rgb[y, x, 1] = ng * 255.0
            rgb[y, x, 2] = nb * 255.0

    # Warm club rim polish
    if abs(warmth - 1.0) > 0.01:
        rgb[:, :, 0] = np.clip(rgb[:, :, 0] * warmth, 0, 255)
        rgb[:, :, 2] = np.clip(rgb[:, :, 2] / warmth, 0, 255)

    out = np.zeros((h, w, 4), dtype=np.uint8)
    out[:, :, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    out[:, :, 3] = np.clip(alpha * 255.0, 0, 255).astype(np.uint8)
    return Image.fromarray(out, "RGBA")


def main():
    # Base 8 unique photorealistic Classic Cabaret customers
    for i in range(1, 9):
        src = os.path.join(SRC_DIR, f"cust_{i:02d}.png")
        if not os.path.exists(src):
            print(f"Missing {src}")
            continue
        cut = extract_seated_customer(src)
        dst = os.path.join(DST_DIR, f"cust_{i:02d}.png")
        cut.save(dst)
        print(f"Saved realistic customer cutout: cust_{i:02d}.png")

    # Archetypes 9..20: flipped + distinct suit-hue/warmth variants from our 8 photorealistic bases
    variants = [
        (9,  1, 0.08, True,  1.04),
        (10, 2, 0.18, True,  0.97),
        (11, 3, 0.35, True,  1.05),
        (12, 4, 0.55, True,  1.02),
        (13, 5, 0.12, True,  0.96),
        (14, 6, 0.42, True,  1.05),
        (15, 7, 0.65, True,  1.03),
        (16, 8, 0.25, True,  1.04),
        (17, 3, 0.72, False, 1.06),
        (18, 4, 0.85, False, 1.03),
        (19, 7, 0.14, True,  1.05),
        (20, 2, 0.50, True,  1.04),
    ]
    for idx, base_i, hshift, fx, warm in variants:
        src = os.path.join(SRC_DIR, f"cust_{base_i:02d}.png")
        if not os.path.exists(src):
            continue
        cut = extract_seated_customer(src, suit_hue_shift=hshift, flip_x=fx, warmth=warm)
        dst = os.path.join(DST_DIR, f"cust_{idx:02d}.png")
        cut.save(dst)
        print(f"Saved realistic customer cutout variant: cust_{idx:02d}.png")


if __name__ == "__main__":
    main()
    print("All 20 realistic Path B customer cutouts ready!")
