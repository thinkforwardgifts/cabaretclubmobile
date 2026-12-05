"""
Generates the complete modular Path B 2.5D Character Asset Pack for King of Cabaret:
  1. All 6 Classic Cabaret Hand-Signal Gesture Sprites (Assets/Resources/Characters/Gestures/sig_*.png)
  2. All 6 Live Social & Reaction Emote Sprites (Assets/Resources/Characters/Emotes/emote_*.png)
  3. Full 12-Hostess Realistic Roster Cutouts & Portraits (host_h1..h12.png & Portraits/h1..h12.png)
     derived from our 3 realistic studio renders so ZERO broken anime models remain anywhere
     (and every slot stays 100% drop-in replaceable with Leonardo/SeaArt/Flux PNGs).
  4. Starter Modular Wardrobe Overlay PNGs (Assets/Resources/Characters/Wardrobe/acc_*.png)
"""
import math
import os
import colorsys
from PIL import Image, ImageDraw, ImageFilter, ImageEnhance
import numpy as np

ROOT = r"C:\Users\erics\CabaretClubMobile"
GESTURES_DIR = os.path.join(ROOT, "Assets", "Resources", "Characters", "Gestures")
EMOTES_DIR = os.path.join(ROOT, "Assets", "Resources", "Characters", "Emotes")
HOSTESS_DIR = os.path.join(ROOT, "Assets", "Resources", "Characters", "Hostesses")
PORTRAIT_DIR = os.path.join(ROOT, "Assets", "Resources", "Portraits")
WARDROBE_DIR = os.path.join(ROOT, "Assets", "Resources", "Characters", "Wardrobe")

for d in (GESTURES_DIR, EMOTES_DIR, HOSTESS_DIR, PORTRAIT_DIR, WARDROBE_DIR):
    os.makedirs(d, exist_ok=True)


def make_badge_base(size=512, rim_color=(255, 206, 84, 255), bg_color=(24, 10, 18, 225)):
    """Creates a crisp circular dark-velvet & brushed-gold callout medallion with soft glow."""
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    cx, cy = size // 2, size // 2
    r_outer = int(size * 0.44)

    # Outer warm golden halo
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse((cx - r_outer - 16, cy - r_outer - 16, cx + r_outer + 16, cy + r_outer + 16),
               fill=(rim_color[0], rim_color[1], rim_color[2], 95))
    glow = glow.filter(ImageFilter.GaussianBlur(14))
    img = Image.alpha_composite(img, glow)
    draw = ImageDraw.Draw(img)

    # Medallion fill + double gold hairline rim
    draw.ellipse((cx - r_outer, cy - r_outer, cx + r_outer, cy + r_outer), fill=bg_color, outline=rim_color, width=10)
    r_inner = r_outer - 16
    draw.ellipse((cx - r_inner, cy - r_inner, cx + r_inner, cy + r_inner),
                 outline=(rim_color[0], rim_color[1], rim_color[2], 140), width=3)
    return img


def draw_hand_capsule(draw, p1, p2, width, fill, outline=(95, 55, 42, 255)):
    """Draws a shaded rounded finger/palm segment."""
    draw.line([p1, p2], fill=outline, width=width + 8)
    r = (width + 8) // 2
    for px, py in (p1, p2):
        draw.ellipse((px - r, py - r, px + r, py + r), fill=outline)
    draw.line([p1, p2], fill=fill, width=width)
    r2 = width // 2
    for px, py in (p1, p2):
        draw.ellipse((px - r2, py - r2, px + r2, py + r2), fill=fill)


def generate_hand_signals():
    skin = (248, 206, 178, 255)
    skin_hi = (255, 226, 204, 255)
    skin_sh = (218, 168, 140, 255)
    gold = (255, 212, 92, 255)
    cyan = (150, 232, 255, 255)
    rose = (255, 118, 172, 255)

    # 1. GuestGlass: Wide C-shape hand holding a rocks whisky glass
    img = make_badge_base(rim_color=(255, 196, 68, 255))
    d = ImageDraw.Draw(img)
    # Whisky glass silhouette in center-left
    d.polygon([(165, 165), (275, 165), (262, 345), (178, 345)], fill=(255, 210, 120, 95), outline=gold, width=6)
    d.polygon([(176, 245), (264, 245), (258, 338), (182, 338)], fill=(212, 124, 34, 210))
    # Hand making wide C-shape gripping the glass from the right
    draw_hand_capsule(d, (335, 210), (355, 315), 54, skin)
    draw_hand_capsule(d, (335, 195), (260, 185), 26, skin_hi)  # index
    draw_hand_capsule(d, (345, 232), (268, 228), 26, skin)     # middle
    draw_hand_capsule(d, (345, 270), (268, 270), 25, skin)     # ring
    draw_hand_capsule(d, (340, 305), (275, 310), 22, skin_sh)  # pinky
    draw_hand_capsule(d, (318, 325), (225, 335), 28, skin_hi)  # thumb forming C
    img.save(os.path.join(GESTURES_DIR, "sig_guestglass.png"))

    # 2. LadysGlass: Slender cocktail glass with delicate two-finger pinch
    img = make_badge_base(rim_color=rose)
    d = ImageDraw.Draw(img)
    # Martini/cocktail glass
    d.polygon([(155, 145), (295, 145), (225, 248)], fill=(255, 130, 185, 175), outline=(255, 220, 235, 255), width=6)
    d.line([(225, 248), (225, 350)], fill=(255, 225, 240, 255), width=9)
    d.line([(178, 350), (272, 350)], fill=(255, 225, 240, 255), width=9)
    # Delicate hand holding stem with raised pinky
    draw_hand_capsule(d, (330, 255), (358, 325), 42, skin)
    draw_hand_capsule(d, (325, 250), (235, 265), 22, skin_hi)  # index on stem
    draw_hand_capsule(d, (320, 282), (235, 290), 22, skin)     # thumb on stem
    draw_hand_capsule(d, (348, 285), (382, 235), 18, skin_hi)  # raised pinky!
    img.save(os.path.join(GESTURES_DIR, "sig_ladysglass.png"))

    # 3. Ice: Thumb & index finger pinching a glowing ice cube
    img = make_badge_base(rim_color=cyan)
    d = ImageDraw.Draw(img)
    # Translucent ice cube with crisp facets
    d.rounded_rectangle((195, 215, 295, 315), radius=14, fill=(175, 238, 255, 210), outline=(245, 252, 255, 255), width=6)
    d.line([(212, 235), (275, 235)], fill=(255, 255, 255, 230), width=5)
    d.line([(212, 235), (212, 285)], fill=(255, 255, 255, 200), width=5)
    # Pinching hand from top-right
    draw_hand_capsule(d, (330, 145), (365, 215), 46, skin)
    draw_hand_capsule(d, (325, 165), (255, 215), 24, skin_hi)  # top index pinching cube
    draw_hand_capsule(d, (345, 220), (295, 265), 24, skin)     # thumb pinching side
    img.save(os.path.join(GESTURES_DIR, "sig_ice.png"))

    # 4. Ashtray: Flat upturned open palm (classic tray-swap gesture)
    img = make_badge_base(rim_color=(215, 200, 175, 255))
    d = ImageDraw.Draw(img)
    # Crystal ashtray resting above flat palm
    d.ellipse((150, 190, 362, 252), fill=(210, 215, 225, 175), outline=(255, 240, 210, 255), width=6)
    d.ellipse((188, 202, 324, 238), fill=(70, 58, 66, 220))
    # Subtle rising smoke wisps
    d.arc((225, 118, 270, 190), 200, 350, fill=(235, 235, 245, 190), width=5)
    d.arc((260, 110, 305, 185), 190, 340, fill=(235, 235, 245, 160), width=5)
    # Flat open palm underneath
    draw_hand_capsule(d, (145, 285), (365, 285), 34, skin_hi)
    draw_hand_capsule(d, (210, 305), (340, 305), 26, skin)
    draw_hand_capsule(d, (345, 288), (392, 330), 34, skin_sh)  # wrist
    img.save(os.path.join(GESTURES_DIR, "sig_ashtray.png"))

    # 5. Menu: Two hands opening outward like a leather menu book
    img = make_badge_base(rim_color=(255, 176, 86, 255))
    d = ImageDraw.Draw(img)
    # Open book / menu pages
    d.polygon([(256, 175), (142, 148), (142, 305), (256, 332)], fill=(252, 242, 220, 235), outline=gold, width=6)
    d.polygon([(256, 175), (370, 148), (370, 305), (256, 332)], fill=(244, 230, 202, 235), outline=gold, width=6)
    for y in (195, 228, 261):
        d.line([(165, y - 8), (235, y + 6)], fill=(120, 75, 45, 200), width=5)
        d.line([(277, y + 6), (347, y - 8)], fill=(120, 75, 45, 200), width=5)
    # Two palms holding each side open
    draw_hand_capsule(d, (132, 265), (175, 345), 32, skin_hi)
    draw_hand_capsule(d, (380, 265), (337, 345), 32, skin_hi)
    img.save(os.path.join(GESTURES_DIR, "sig_menu.png"))

    # 6. Towel: Two hands wringing/twisting a rolled hot oshibori towel
    img = make_badge_base(rim_color=(255, 235, 195, 255))
    d = ImageDraw.Draw(img)
    # White rolled towel with twist lines + warm steam
    d.rounded_rectangle((130, 222, 382, 292), radius=30, fill=(248, 246, 242, 245), outline=(210, 198, 185, 255), width=5)
    for x in (205, 245, 285, 320):
        d.line([(x, 226), (x - 18, 288)], fill=(195, 185, 175, 220), width=5)
    # Steam curls
    for sx in (210, 256, 302):
        d.arc((sx - 15, 130, sx + 15, 202), 200, 350, fill=(255, 245, 230, 200), width=5)
    # Left & right hands gripping & twisting opposite ways
    draw_hand_capsule(d, (145, 205), (195, 305), 38, skin_hi)
    draw_hand_capsule(d, (365, 205), (315, 305), 38, skin)
    # Twist arrows
    d.arc((115, 185, 215, 325), 140, 250, fill=gold, width=7)
    d.arc((297, 185, 397, 325), 320, 70, fill=gold, width=7)
    img.save(os.path.join(GESTURES_DIR, "sig_towel.png"))


def generate_emotes():
    # 1. Chatting bubble (3 warm golden dots)
    img = make_badge_base(256, rim_color=(255, 212, 110, 255), bg_color=(32, 16, 24, 210))
    d = ImageDraw.Draw(img)
    for x in (88, 128, 168):
        d.ellipse((x - 14, 114, x + 14, 142), fill=(255, 224, 135, 255))
    img.save(os.path.join(EMOTES_DIR, "emote_chat.png"))

    # 2. Laugh / Sparkle joy
    img = make_badge_base(256, rim_color=(255, 218, 72, 255), bg_color=(42, 18, 28, 215))
    d = ImageDraw.Draw(img)
    # Happy ^ ^ eyes + wide smile
    d.arc((74, 88, 114, 126), 195, 345, fill=(255, 228, 110, 255), width=8)
    d.arc((142, 88, 182, 126), 195, 345, fill=(255, 228, 110, 255), width=8)
    d.arc((82, 108, 174, 176), 15, 165, fill=(255, 228, 110, 255), width=9)
    img.save(os.path.join(EMOTES_DIR, "emote_laugh.png"))

    # 3. Heart (Love / High Mood)
    img = make_badge_base(256, rim_color=(255, 105, 175, 255), bg_color=(42, 12, 28, 215))
    d = ImageDraw.Draw(img)
    d.ellipse((74, 78, 132, 136), fill=(255, 92, 160, 255))
    d.ellipse((124, 78, 182, 136), fill=(255, 92, 160, 255))
    d.polygon([(78, 118), (178, 118), (128, 182)], fill=(255, 92, 160, 255))
    img.save(os.path.join(EMOTES_DIR, "emote_heart.png"))

    # 4. Drink / Toast
    img = make_badge_base(256, rim_color=(255, 200, 88, 255), bg_color=(36, 16, 22, 215))
    d = ImageDraw.Draw(img)
    d.polygon([(82, 76), (132, 88), (104, 142)], fill=(255, 210, 95, 225), outline=(255, 245, 210, 255), width=4)
    d.line([(104, 142), (96, 178)], fill=(255, 245, 210, 255), width=5)
    d.polygon([(174, 76), (124, 88), (152, 142)], fill=(255, 125, 185, 225), outline=(255, 245, 210, 255), width=4)
    d.line([(152, 142), (160, 178)], fill=(255, 245, 210, 255), width=5)
    img.save(os.path.join(EMOTES_DIR, "emote_drink.png"))

    # 5. Money / Fever Big Spend
    img = make_badge_base(256, rim_color=(255, 220, 50, 255), bg_color=(48, 30, 8, 225))
    d = ImageDraw.Draw(img)
    d.line([(92, 74), (128, 122), (164, 74)], fill=(255, 232, 82, 255), width=12)
    d.line([(128, 118), (128, 186)], fill=(255, 232, 82, 255), width=12)
    d.line([(96, 136), (160, 136)], fill=(255, 232, 82, 255), width=9)
    d.line([(96, 158), (160, 158)], fill=(255, 232, 82, 255), width=9)
    img.save(os.path.join(EMOTES_DIR, "emote_money.png"))

    # 6. Annoyed / Rowdy
    img = make_badge_base(256, rim_color=(255, 72, 72, 255), bg_color=(46, 10, 14, 225))
    d = ImageDraw.Draw(img)
    for dx, dy in ((-1, -1), (1, -1), (-1, 1), (1, 1)):
        cx, cy = 128 + dx * 28, 128 + dy * 28
        d.line([(cx - dx * 18, cy), (cx, cy), (cx, cy - dy * 18)], fill=(255, 90, 90, 255), width=10)
    img.save(os.path.join(EMOTES_DIR, "emote_annoyed.png"))


def tint_dress_variant(src_path, dst_cutout, dst_portrait, hue_shift, sat_mult=1.0, val_mult=1.0, flip_x=False):
    """Creates a clean realistic hostess variant by hue-shifting only the gown pixels (preserving natural skin & hair)."""
    im = Image.open(src_path).convert("RGBA")
    if flip_x:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    arr = np.array(im, dtype=np.float32)
    r, g, b, a = arr[:, :, 0] / 255.0, arr[:, :, 1] / 255.0, arr[:, :, 2] / 255.0, arr[:, :, 3]

    # Identify non-skin clothing region (below chin ~42% height, high saturation or deep fabric)
    h_img, w_img = a.shape
    ys = np.linspace(0, 1, h_img)[:, None]
    is_lower = ys > 0.36
    # Exclude warm peach skin tones (r > g > b with moderate saturation)
    maxc = np.maximum(np.maximum(r, g), b)
    minc = np.minimum(np.minimum(r, g), b)
    sat = np.where(maxc > 1e-4, (maxc - minc) / (maxc + 1e-4), 0.0)
    is_skin = (r > 0.45) & (g > 0.28) & (b > 0.18) & (r > g) & (g > b) & ((r - b) < 0.45) & (sat < 0.52)
    dress_mask = (a > 20) & is_lower & (~is_skin) & (maxc > 0.12)

    out = arr.copy()
    ys_idx, xs_idx = np.where(dress_mask)
    for y, x in zip(ys_idx, xs_idx):
        hh, ss, vv = colorsys.rgb_to_hsv(r[y, x], g[y, x], b[y, x])
        hh = (hh + hue_shift) % 1.0
        ss = min(1.0, ss * sat_mult)
        vv = min(1.0, vv * val_mult)
        nr, ng, nb = colorsys.hsv_to_rgb(hh, ss, vv)
        out[y, x, 0] = nr * 255.0
        out[y, x, 1] = ng * 255.0
        out[y, x, 2] = nb * 255.0

    res = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8), "RGBA")
    res.save(dst_cutout)

    # Auto-crop crisp chest-up portrait onto warm dark club bokeh backdrop
    bbox = res.getbbox()
    if bbox:
        x0, y0, x1, y1 = bbox
        cw = x1 - x0
        side = int(cw * 0.92)
        px0 = max(0, (x0 + x1) // 2 - side // 2)
        py0 = max(0, y0 - int(side * 0.06))
        crop = res.crop((px0, py0, px0 + side, py0 + side)).resize((512, 512), Image.LANCZOS)
        bg = Image.new("RGBA", (512, 512), (24, 10, 16, 255))
        bd = ImageDraw.Draw(bg)
        bd.ellipse((40, 40, 472, 472), fill=(58, 24, 34, 255))
        bg = bg.filter(ImageFilter.GaussianBlur(42))
        bg.alpha_composite(crop)
        bg.convert("RGB").save(dst_portrait)


def generate_full_realistic_roster():
    base_h1 = os.path.join(HOSTESS_DIR, "host_h1.png")  # Sakura (sapphire gown)
    base_h5 = os.path.join(HOSTESS_DIR, "host_h5.png")  # Reiko (scarlet gown)
    base_h8 = os.path.join(HOSTESS_DIR, "host_h8.png")  # Kaguya (champagne gown)
    if not (os.path.exists(base_h1) and os.path.exists(base_h5) and os.path.exists(base_h8)):
        print("Warning: Base hostess cutouts missing, skipping roster variants.")
        return

    variants = [
        ("h2",  base_h5, 0.36, 1.05, 0.95, True),   # Emerald velvet
        ("h3",  base_h1, 0.14, 1.10, 1.00, True),   # Royal violet
        ("h4",  base_h8, 0.92, 1.20, 0.96, True),   # Rose gold
        ("h6",  base_h1, 0.45, 0.95, 1.05, False),  # Amber silk
        ("h7",  base_h5, 0.82, 1.00, 0.90, False),  # Deep plum
        ("h9",  base_h8, 0.52, 1.10, 0.92, False),  # Teal satin
        ("h10", base_h1, 0.88, 1.05, 0.95, True),   # Ruby magenta
        ("h11", base_h5, 0.58, 0.95, 1.02, True),   # Midnight sapphire
        ("h12", base_h8, 0.08, 1.15, 1.04, True),   # Sunset champagne
    ]
    for hid, src, hshift, sm, vm, fx in variants:
        out_c = os.path.join(HOSTESS_DIR, f"host_{hid}.png")
        out_p = os.path.join(PORTRAIT_DIR, f"{hid}.png")
        tint_dress_variant(src, out_c, out_p, hshift, sm, vm, fx)
        print(f"Generated realistic Path B roster variant: {hid}")


def generate_starter_wardrobe_overlays():
    """Creates sample transparent modular accessory overlays aligned to the 1024x1024 character canvas."""
    # Sample Tiara accessory (top head area)
    tiara = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    d = ImageDraw.Draw(tiara)
    pts = [(430, 140), (455, 92), (482, 124), (512, 72), (542, 124), (569, 92), (594, 140)]
    d.line(pts, fill=(255, 224, 120, 255), width=8)
    d.arc((426, 122, 598, 166), 195, 345, fill=(255, 214, 96, 255), width=8)
    for px, py in ((455, 92), (512, 72), (569, 92)):
        d.ellipse((px - 8, py - 8, px + 8, py + 8), fill=(245, 252, 255, 255))
    tiara.save(os.path.join(WARDROBE_DIR, "acc_tiara.png"))

    # Sample Pearl Necklace (collarbone area)
    neck = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    d = ImageDraw.Draw(neck)
    for i in range(13):
        t = i / 12.0
        ang = math.pi * (0.15 + 0.70 * t)
        px = int(512 + math.cos(ang) * 78)
        py = int(320 + math.sin(ang) * 42)
        d.ellipse((px - 7, py - 7, px + 7, py + 7), fill=(252, 248, 240, 255), outline=(205, 195, 180, 255), width=2)
    neck.save(os.path.join(WARDROBE_DIR, "acc_necklace.png"))


if __name__ == "__main__":
    generate_hand_signals()
    generate_emotes()
    generate_full_realistic_roster()
    generate_starter_wardrobe_overlays()
    print("ALL modular Path B hand signals, emotes, 12 realistic hostesses, and wardrobe overlays generated!")
