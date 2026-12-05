import math
import os
from PIL import Image, ImageFilter

TEX_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess02_Sakura\textures\Outfit_Shoes"
os.makedirs(TEX_DIR, exist_ok=True)


def paint_sakura_gown_textures():
    """
    Paint 2048x2048 BaseColor, Metallic, Roughness, and Normal maps for Sakura's
    midnight-navy mermaid gown with sparkling silver-beaded sweetheart neckline,
    curved princess-seam piping, and floor-hem trim.
    UV: U=0.0/1.0 is front center (-Y), V=1.0 is top sweetheart rim, V=0.0 is floor hem.
    """
    W, H = 2048, 2048
    bc = Image.new("RGB", (W, H), (26, 34, 68))
    met = Image.new("L", (W, H), 0)
    rgh = Image.new("L", (W, H), 76)

    px_bc = bc.load()
    px_met = met.load()
    px_rgh = rgh.load()

    for y in range(H):
        v = 1.0 - (y / (H - 1))  # 1 at top sweetheart rim, 0 at floor hem
        # Princess seam U-offset curves in at waist (v~0.79), out at hip (v~0.64), in at knee (v~0.42), wide at hem (v=0.0)
        if v >= 0.78:
            u_seam = 0.088 + 0.025 * ((v - 0.78) / 0.22)
        elif v >= 0.62:
            t = (v - 0.62) / 0.16
            u_seam = 0.115 - 0.027 * math.sin(t * math.pi * 0.5)
        elif v >= 0.38:
            t = (v - 0.38) / 0.24
            u_seam = 0.095 + 0.020 * math.sin(t * math.pi * 0.5)
        else:
            t = (0.38 - v) / 0.38
            u_seam = 0.095 + 0.055 * (t ** 1.3)

        for x in range(W):
            u = x / (W - 1)
            du = u if u <= 0.5 else u - 1.0  # [-0.5, +0.5], front center is 0

            # Base midnight-navy satin with subtle vertical & hip-drape shading
            drape = 6.0 * math.sin((v * 22.0 + abs(du) * 18.0)) * math.exp(-((v - 0.68) / 0.12) ** 2) * math.exp(-(du / 0.12) ** 2)
            pleat = 8.0 * math.cos(du * 64.0) * max(0.0, (0.42 - v) / 0.42)
            r = int(max(0, min(255, 25 + drape * 0.7 + pleat * 0.6)))
            g = int(max(0, min(255, 33 + drape * 0.8 + pleat * 0.7)))
            b = int(max(0, min(255, 68 + drape * 1.1 + pleat * 1.0)))
            m_val = 0
            r_val = 76

            # 1. Silver-beaded Sweetheart Neckline Trim (top 2.4% of V)
            is_top_trim = v >= 0.974
            # 2. Silver-beaded Floor Hem Trim (bottom 2.4% of V)
            is_hem_trim = v <= 0.024
            # 3. Left & Right Vertical Princess-Seam Silver Piping
            d_seam = abs(abs(du) - u_seam)
            is_seam_trim = (d_seam < 0.011) and (abs(du) < 0.22)

            if is_top_trim or is_hem_trim or is_seam_trim:
                # Sparkling beaded sequin texture
                sparkle = ((math.sin(x * 0.95) * math.cos(y * 0.95)) * 0.5 + 0.5)
                bead = 175 + int(70 * sparkle)
                r, g, b = bead, min(255, bead + 6), min(255, bead + 16)
                m_val = 230
                r_val = int(42 + 38 * (1.0 - sparkle))
            elif d_seam < 0.014 and abs(du) < 0.22:
                # Dark edge pip around silver trim for crisp definition
                r, g, b = 12, 16, 34

            px_bc[x, y] = (r, g, b)
            px_met[x, y] = m_val
            px_rgh[x, y] = r_val

    bc.save(os.path.join(TEX_DIR, "CH_Hostess02_Sakura_Gown_BaseColor.png"))
    met.save(os.path.join(TEX_DIR, "CH_Hostess02_Sakura_Gown_Metallic.png"))
    rgh.save(os.path.join(TEX_DIR, "CH_Hostess02_Sakura_Gown_Roughness.png"))
    print("Saved Sakura 2K gown textures in", TEX_DIR)


if __name__ == "__main__":
    paint_sakura_gown_textures()
