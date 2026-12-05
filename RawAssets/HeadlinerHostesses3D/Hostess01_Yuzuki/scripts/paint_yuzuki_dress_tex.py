import math
import os
from PIL import Image, ImageDraw, ImageFilter

TEX_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki\textures\Outfit_Shoes"
os.makedirs(TEX_DIR, exist_ok=True)


def paint_bodice_texture():
    """
    Paint 2048x2048 champagne-blush surplice (cross-draped) sweetheart bodice texture.
    UV mapping on Bodice: U=0.0 is front center (-Y), U=0.25 is +X, U=0.5 is back (+Y), U=0.75 is -X.
    Wait: in build_bodice_from_body, th = 2*pi*s_i/segs, so U=0.0 and U=1.0 are front center (-Y)!
    V=1.0 is top sweetheart rim, V=0.0 is bottom waist.
    """
    W, H = 2048, 2048
    img = Image.new("RGB", (W, H), (235, 204, 186))
    px = img.load()

    for y in range(H):
        v = 1.0 - (y / (H - 1))  # 1 at top, 0 at bottom
        for x in range(W):
            u = x / (W - 1)
            # Signed front angle: 0 at front center, +0.25 at left/right side
            du = u if u <= 0.5 else u - 1.0  # [-0.5, +0.5], front is [-0.18, +0.18]
            r, g, b = 235, 204, 186

            if abs(du) < 0.22:
                # Diagonal surplice crossover lines matching 1. Yuzuki:
                # Left bust panel sweeps from upper-left down-right toward right waist
                # Right bust panel sweeps from upper-right down-left over center bust
                d1 = abs(v - (0.58 + 2.4 * du))
                d2 = abs(v - (0.52 - 2.6 * du))

                # Fine radiating pleat folds along each surplice panel
                fold1 = math.sin((v - 2.2 * du) * 52.0) * math.exp(-((du + 0.04) / 0.14) ** 2)
                fold2 = math.sin((v + 2.4 * du) * 52.0) * math.exp(-((du - 0.04) / 0.14) ** 2)

                if v > (0.52 - 2.6 * du):
                    shade = 12.0 * fold2
                else:
                    shade = 12.0 * fold1 - 7.0

                seam = math.exp(-(min(d1, d2) / 0.008) ** 2)
                underbust = math.exp(-((v - 0.28) / 0.14) ** 2) * 10.0

                delta = shade - 46.0 * seam - underbust
                r = int(max(0, min(255, r + delta)))
                g = int(max(0, min(255, g + delta * 0.90)))
                b = int(max(0, min(255, b + delta * 0.85)))

            px[x, y] = (r, g, b)

    img = img.filter(ImageFilter.GaussianBlur(radius=1.2))
    out_path = os.path.join(TEX_DIR, "CH_Hostess01_Yuzuki_Bodice_BaseColor.png")
    img.save(out_path)
    print("Saved:", out_path)


if __name__ == "__main__":
    paint_bodice_texture()
