import os
import numpy as np
from PIL import Image, ImageDraw

UI_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Resources\UI"
os.makedirs(UI_DIR, exist_ok=True)


def make_hairline_box(filename, size, radius, fill_rgba, border_rgba, border_w=2):
    w, h = size
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([0, 0, w - 1, h - 1], radius=radius, fill=fill_rgba, outline=border_rgba, width=border_w)
    img.save(os.path.join(UI_DIR, filename))


def make_selected_row(filename, size=(128, 64)):
    w, h = size
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        t = y / max(1, h - 1)
        # Rich Classic Cabaret magenta-crimson gradient
        arr[y, :, 0] = int(215 * (1 - t) + 135 * t)
        arr[y, :, 1] = int(24 * (1 - t) + 12 * t)
        arr[y, :, 2] = int(115 * (1 - t) + 75 * t)
        arr[y, :, 3] = 235
    img = Image.fromarray(arr, "RGBA")
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w - 1, h - 1], outline=(255, 224, 96, 255), width=2)
    img.save(os.path.join(UI_DIR, filename))


def make_sharp_gauge_track(filename, size=(64, 16)):
    w, h = size
    img = Image.new("RGBA", (w, h), (10, 6, 10, 215))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, w - 1, h - 1], outline=(195, 160, 80, 175), width=1)
    img.save(os.path.join(UI_DIR, filename))


def make_sharp_gauge_fill(filename, size=(32, 16)):
    w, h = size
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for y in range(h):
        t = y / max(1, h - 1)
        v = int(255 * (1 - t * 0.22))
        arr[y, :, :3] = v
        arr[y, :, 3] = 255
    Image.fromarray(arr, "RGBA").save(os.path.join(UI_DIR, filename))


def make_tapered_gold_rule(filename, size=(256, 6)):
    w, h = size
    arr = np.zeros((h, w, 4), dtype=np.uint8)
    for x in range(w):
        nx = abs((x / (w - 1)) * 2.0 - 1.0)  # 0 at center, 1 at ends
        a = int(np.clip((1.0 - nx ** 2.2) * 245, 0, 255))
        arr[2:4, x, 0] = 255
        arr[2:4, x, 1] = 220
        arr[2:4, x, 2] = 115
        arr[2:4, x, 3] = a
    Image.fromarray(arr, "RGBA").save(os.path.join(UI_DIR, filename))


def main():
    make_hairline_box("Studio_HairlineBox.png", (128, 128), 4, (14, 9, 13, 195), (230, 215, 180, 215), border_w=2)
    make_selected_row("Studio_SelectedRow.png", (128, 64))
    make_sharp_gauge_track("Studio_GaugeTrack.png", (64, 16))
    make_sharp_gauge_fill("Studio_GaugeFill.png", (32, 16))
    make_tapered_gold_rule("Studio_GoldRule.png", (256, 6))
    print("Generated 5 pixel-crisp Studio UI sprites in", UI_DIR)


if __name__ == "__main__":
    main()
