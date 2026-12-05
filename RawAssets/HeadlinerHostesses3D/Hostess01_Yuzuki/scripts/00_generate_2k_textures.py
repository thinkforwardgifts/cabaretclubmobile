import math
import os
from PIL import Image, ImageDraw

BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"
TEX_DIR = os.path.join(BASE_DIR, "textures")


def generate_2k_textures():
    """Author 2K BaseColor, Roughness, Metallic, Normal, AO, and Alpha maps."""
    # --- A. Body Texture Set (2048x2048) ---
    body_dir = os.path.join(TEX_DIR, "Body")
    os.makedirs(body_dir, exist_ok=True)
    bc_body = Image.new("RGB", (2048, 2048), (246, 215, 195))
    draw = ImageDraw.Draw(bc_body)
    for y in range(0, 2048, 4):
        shade = int(4 * math.sin(y / 2048.0 * math.pi))
        draw.line([(0, y), (2047, y)], fill=(246 - shade, 213 - shade, 193 - shade), width=4)
    bc_body.save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_BaseColor.png"))

    Image.new("L", (2048, 2048), 118).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Roughness.png"))
    Image.new("L", (2048, 2048), 0).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_Normal.png"))
    Image.new("L", (2048, 2048), 245).save(os.path.join(body_dir, "CH_Hostess01_Yuzuki_Body_AO.png"))

    # --- B. Head_Hair Texture Set (2048x2048) ---
    hh_dir = os.path.join(TEX_DIR, "Head_Hair")
    os.makedirs(hh_dir, exist_ok=True)

    bc_hair = Image.new("RGB", (2048, 2048), (106, 66, 46))
    px_h = bc_hair.load()
    rough_hair = Image.new("L", (2048, 2048), 90)
    px_r = rough_hair.load()
    ao_hair = Image.new("L", (2048, 2048), 230)
    px_ao = ao_hair.load()

    for x in range(2048):
        streak = math.sin(x * 0.085) * 0.5 + math.sin(x * 0.23) * 0.3 + math.cos(x * 0.51) * 0.2
        for y in range(0, 2048, 4):
            t = y / 2047.0
            r_base = 68 + 56 * (t ** 0.75) + 14 * streak
            g_base = 38 + 38 * (t ** 0.75) + 9 * streak
            b_base = 24 + 28 * (t ** 0.75) + 6 * streak
            ring = math.exp(-((t - 0.30) / 0.06) ** 2) * (0.65 + 0.35 * streak)
            r = int(max(0, min(255, r_base + 42 * ring)))
            g = int(max(0, min(255, g_base + 30 * ring)))
            b = int(max(0, min(255, b_base + 22 * ring)))
            rv = int(max(45, min(145, 92 - 28 * ring + 14 * streak)))
            aov = int(max(140, min(255, 185 + 65 * t + 12 * streak)))
            for dy in range(4):
                if y + dy < 2048:
                    px_h[x, y + dy] = (r, g, b)
                    px_r[x, y + dy] = rv
                    px_ao[x, y + dy] = aov

    bc_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_BaseColor.png"))
    rough_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Roughness.png"))
    Image.new("L", (2048, 2048), 0).save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_Normal.png"))
    ao_hair.save(os.path.join(hh_dir, "CH_Hostess01_Yuzuki_Hair_AO.png"))

    # --- C. Outfit_Shoes Texture Set (2048x2048) ---
    out_dir = os.path.join(TEX_DIR, "Outfit_Shoes")
    os.makedirs(out_dir, exist_ok=True)

    bc_satin = Image.new("RGB", (2048, 2048), (235, 205, 186))
    px_s = bc_satin.load()
    rough_satin = Image.new("L", (2048, 2048), 72)
    px_sr = rough_satin.load()
    for y in range(0, 2048, 2):
        t = y / 2047.0
        grad = 1.0 - 0.06 * t
        for x in range(0, 2048, 2):
            weave = math.sin(x * 0.4) * math.cos(y * 0.4) * 3.0
            r = int(max(0, min(255, 236 * grad + weave)))
            g = int(max(0, min(255, 204 * grad + weave)))
            b = int(max(0, min(255, 185 * grad + weave)))
            rv = int(max(45, min(110, 72 + weave * 2.5)))
            for dy in range(2):
                for dx in range(2):
                    px_s[x + dx, y + dy] = (r, g, b)
                    px_sr[x + dx, y + dy] = rv

    bc_satin.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_BaseColor.png"))
    rough_satin.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Roughness.png"))
    Image.new("L", (2048, 2048), 10).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Metallic.png"))
    Image.new("RGB", (2048, 2048), (128, 128, 255)).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_Normal.png"))
    Image.new("L", (2048, 2048), 240).save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Outfit_AO.png"))

    alpha_tulle = Image.new("L", (2048, 2048), 130)
    px_a = alpha_tulle.load()
    for y in range(0, 2048, 2):
        t = y / 2047.0
        base_a = 150 - 35 * t
        for x in range(0, 2048, 2):
            mesh_pat = 14 * math.sin(x * 0.9) * math.sin(y * 0.9)
            a = int(max(85, min(185, base_a + mesh_pat)))
            for dy in range(2):
                for dx in range(2):
                    px_a[x + dx, y + dy] = a
    alpha_tulle.save(os.path.join(out_dir, "CH_Hostess01_Yuzuki_Tulle_Alpha.png"))
    print("Generated 2K PBR texture maps in", TEX_DIR)


if __name__ == "__main__":
    generate_2k_textures()
