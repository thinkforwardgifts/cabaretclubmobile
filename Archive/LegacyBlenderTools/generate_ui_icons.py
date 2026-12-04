import os
import math
from PIL import Image, ImageDraw

ICON_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\UI\Icons"
os.makedirs(ICON_DIR, exist_ok=True)

GOLD = (255, 215, 75, 255)
GOLD_DARK = (205, 145, 25, 255)
PINK = (255, 65, 155, 255)
CYAN = (0, 235, 255, 255)
WHITE = (245, 248, 255, 255)
ICE = (165, 235, 255, 255)


def new_canvas():
    return Image.new("RGBA", (256, 256), (0, 0, 0, 0))


def save_icon(img, name):
    out = img.resize((128, 128), Image.Resampling.LANCZOS)
    out.save(os.path.join(ICON_DIR, name))


def make_champagne():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    # Bottle body
    d.rounded_rectangle([96, 100, 160, 228], radius=18, fill=(35, 130, 60, 255), outline=GOLD, width=6)
    # Neck
    d.rectangle([114, 42, 142, 108], fill=GOLD, outline=GOLD_DARK, width=3)
    # Label
    d.rounded_rectangle([104, 138, 152, 184], radius=6, fill=GOLD)
    # Sparkles
    for cx, cy in [(68, 66), (186, 84), (176, 44)]:
        d.line([cx - 12, cy, cx + 12, cy], fill=WHITE, width=4)
        d.line([cx, cy - 12, cx, cy + 12], fill=WHITE, width=4)
    save_icon(img, "Icon_Champagne.png")


def make_cocktail():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    # Martini/Coupe glass
    d.polygon([(58, 64), (198, 64), (128, 142)], fill=PINK, outline=WHITE, width=6)
    d.line([128, 142, 128, 214], fill=WHITE, width=8)
    d.rounded_rectangle([86, 210, 170, 224], radius=6, fill=WHITE)
    # Garnish lemon
    d.ellipse([164, 42, 204, 82], fill=GOLD, outline=GOLD_DARK, width=4)
    save_icon(img, "Icon_Cocktail.png")


def make_ice():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([54, 92, 142, 180], radius=16, fill=ICE, outline=WHITE, width=6)
    d.rounded_rectangle([112, 62, 200, 150], radius=16, fill=(115, 210, 255, 225), outline=WHITE, width=6)
    d.line([74, 112, 110, 112], fill=WHITE, width=5)
    d.line([132, 82, 168, 82], fill=WHITE, width=5)
    save_icon(img, "Icon_Ice.png")


def make_cigar():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    # Ashtray / Cigar
    d.ellipse([44, 146, 212, 212], fill=(65, 50, 85, 255), outline=GOLD, width=6)
    d.line([64, 152, 188, 92], fill=(155, 90, 45, 255), width=26)
    d.ellipse([174, 78, 200, 104], fill=(255, 110, 40, 255))
    # Smoke curl
    d.arc([168, 28, 212, 78], start=180, end=360, fill=(220, 230, 255, 180), width=5)
    save_icon(img, "Icon_Cigar.png")


def make_menu():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([60, 42, 196, 214], radius=14, fill=(75, 18, 48, 255), outline=GOLD, width=7)
    d.line([88, 92, 168, 92], fill=GOLD, width=7)
    d.line([88, 128, 168, 128], fill=WHITE, width=6)
    d.line([88, 162, 148, 162], fill=WHITE, width=6)
    save_icon(img, "Icon_Menu.png")


def make_towel():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([54, 76, 202, 180], radius=24, fill=WHITE, outline=CYAN, width=7)
    d.line([78, 112, 178, 112], fill=CYAN, width=6)
    d.line([78, 144, 178, 144], fill=CYAN, width=6)
    save_icon(img, "Icon_Towel.png")


def make_crown():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    pts = [(42, 186), (48, 86), (92, 130), (128, 62), (164, 130), (208, 86), (214, 186)]
    d.polygon(pts, fill=GOLD, outline=WHITE, width=6)
    d.rounded_rectangle([42, 184, 214, 210], radius=8, fill=GOLD_DARK, outline=WHITE, width=5)
    for cx, cy in [(48, 82), (128, 58), (208, 82)]:
        d.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], fill=PINK, outline=WHITE, width=3)
    save_icon(img, "Icon_Crown.png")


def make_heart():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    d.ellipse([44, 58, 134, 148], fill=PINK)
    d.ellipse([122, 58, 212, 148], fill=PINK)
    d.polygon([(49, 120), (207, 120), (128, 216)], fill=PINK)
    save_icon(img, "Icon_Heart.png")


def make_dress():
    img = new_canvas()
    d = ImageDraw.Draw(img)
    # Dress silhouette
    d.polygon([(92, 48), (164, 48), (150, 114), (200, 212), (56, 212), (106, 114)], fill=PINK, outline=GOLD, width=6)
    d.line([104, 114, 152, 114], fill=GOLD, width=6)
    save_icon(img, "Icon_Dress.png")


def main():
    make_champagne()
    make_cocktail()
    make_ice()
    make_cigar()
    make_menu()
    make_towel()
    make_crown()
    make_heart()
    make_dress()
    print("Generated 9 studio UI icons in", ICON_DIR)


if __name__ == "__main__":
    main()
