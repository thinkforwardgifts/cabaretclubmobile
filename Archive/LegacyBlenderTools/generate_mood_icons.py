import os
from PIL import Image, ImageDraw

ICON_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\UI\Icons"
os.makedirs(ICON_DIR, exist_ok=True)


def make_mood_face(filename, ring_col, expr):
    sz = 128
    img = Image.new("RGBA", (sz, sz), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Dark interior + bright glowing ring
    d.ellipse([10, 10, sz - 10, sz - 10], fill=(22, 16, 24, 235), outline=ring_col, width=8)
    # Eyes
    if expr == "angry":
        d.line([36, 44, 54, 54], fill=ring_col, width=7)
        d.line([92, 44, 74, 54], fill=ring_col, width=7)
        d.arc([38, 72, 90, 106], start=200, end=340, fill=ring_col, width=7)
    elif expr == "neutral":
        d.ellipse([40, 44, 52, 56], fill=ring_col)
        d.ellipse([76, 44, 88, 56], fill=ring_col)
        d.line([44, 82, 84, 82], fill=ring_col, width=7)
    elif expr == "happy":
        d.ellipse([40, 42, 52, 56], fill=ring_col)
        d.ellipse([76, 42, 88, 56], fill=ring_col)
        d.arc([36, 54, 92, 96], start=15, end=165, fill=ring_col, width=7)
    else:  # perfect (purple ecstatic smile)
        d.arc([34, 40, 56, 58], start=190, end=350, fill=ring_col, width=7)
        d.arc([72, 40, 94, 58], start=190, end=350, fill=ring_col, width=7)
        d.chord([36, 62, 92, 98], start=0, end=180, fill=ring_col)
    img.save(os.path.join(ICON_DIR, filename))


def main():
    make_mood_face("Mood_PurpleHappy.png",  (220, 75, 255, 255), "perfect")
    make_mood_face("Mood_GreenHappy.png",   (65, 235, 110, 255), "happy")
    make_mood_face("Mood_OrangeNeutral.png",(255, 165, 45, 255), "neutral")
    make_mood_face("Mood_RedAngry.png",     (255, 52, 68, 255),  "angry")
    print("Generated 4 Classic Cabaret Mood Face icons in", ICON_DIR)


if __name__ == "__main__":
    main()
