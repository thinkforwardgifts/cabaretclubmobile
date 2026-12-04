import os
from PIL import Image, ImageDraw

OUT_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\UI\Icons"
os.makedirs(OUT_DIR, exist_ok=True)
S = 256  # Supersampled 2x -> downscale to 128x128 for razor-sharp AA


def save_aa(img, filename):
    out = img.resize((128, 128), Image.Resampling.LANCZOS)
    path = os.path.join(OUT_DIR, filename)
    out.save(path)
    print("Generated", path)


def make_base():
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Dark circular badge backdrop with subtle shadow so symbol pops off any 3D booth
    d.ellipse([16, 16, S - 16, S - 16], fill=(12, 6, 10, 220), outline=(255, 255, 255, 50), width=4)
    return img, d


def gen_double_circle():
    img, d = make_base()
    gold = (255, 215, 0, 255)
    d.ellipse([44, 44, S - 44, S - 44], outline=gold, width=20)
    d.ellipse([86, 86, S - 86, S - 86], outline=gold, width=18)
    save_aa(img, "Match_DoubleCircle.png")


def gen_circle():
    img, d = make_base()
    green = (56, 230, 107, 255)
    d.ellipse([52, 52, S - 52, S - 52], outline=green, width=24)
    save_aa(img, "Match_Circle.png")


def gen_triangle():
    img, d = make_base()
    orange = (255, 160, 46, 255)
    pts = [(S // 2, 48), (S - 46, S - 56), (46, S - 56)]
    d.polygon(pts, outline=orange)
    # Thick stroke triangle
    for i in range(3):
        d.line([pts[i], pts[(i + 1) % 3]], fill=orange, width=22, joint="curve")
    save_aa(img, "Match_Triangle.png")


def gen_cross():
    img, d = make_base()
    red = (255, 59, 59, 255)
    d.line([(62, 62), (S - 62, S - 62)], fill=red, width=26)
    d.line([(S - 62, 62), (62, S - 62)], fill=red, width=26)
    save_aa(img, "Match_Cross.png")


if __name__ == "__main__":
    gen_double_circle()
    gen_circle()
    gen_triangle()
    gen_cross()
