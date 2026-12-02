import copy
import json
import os
import struct

BASE_VRM = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Hostesses\BaseHostess.vrm"
OUT_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Hostesses"

HOSTESS_VARIANTS = [
    {"id": "h1", "name": "Yuzuki",  "hair": [0.32, 0.18, 0.12, 1.0], "dress": [0.78, 0.08, 0.18, 1.0], "eye": [0.65, 0.35, 0.15, 1.0], "shoes": [0.55, 0.05, 0.12, 1.0]},
    {"id": "h2", "name": "Sakura",  "hair": [0.10, 0.10, 0.14, 1.0], "dress": [0.14, 0.12, 0.18, 1.0], "eye": [0.45, 0.25, 0.75, 1.0], "shoes": [0.10, 0.10, 0.12, 1.0]},
    {"id": "h3", "name": "Hinata",  "hair": [0.85, 0.62, 0.28, 1.0], "dress": [0.95, 0.20, 0.55, 1.0], "eye": [0.20, 0.75, 0.45, 1.0], "shoes": [0.90, 0.68, 0.15, 1.0]},
    {"id": "h4", "name": "Reiko",   "hair": [0.38, 0.08, 0.16, 1.0], "dress": [0.88, 0.68, 0.18, 1.0], "eye": [0.75, 0.15, 0.28, 1.0], "shoes": [0.70, 0.50, 0.12, 1.0]},
    {"id": "h5", "name": "Koharu",  "hair": [0.95, 0.65, 0.78, 1.0], "dress": [0.82, 0.62, 0.96, 1.0], "eye": [0.25, 0.70, 0.95, 1.0], "shoes": [0.95, 0.70, 0.85, 1.0]},
    {"id": "h6", "name": "Ayaka",   "hair": [0.12, 0.15, 0.28, 1.0], "dress": [0.22, 0.18, 0.58, 1.0], "eye": [0.55, 0.72, 0.90, 1.0], "shoes": [0.15, 0.14, 0.35, 1.0]},
    {"id": "h7", "name": "Natsuki", "hair": [0.68, 0.20, 0.14, 1.0], "dress": [0.88, 0.10, 0.45, 1.0], "eye": [0.90, 0.62, 0.18, 1.0], "shoes": [0.15, 0.10, 0.15, 1.0]},
    {"id": "h8", "name": "Kaguya",  "hair": [0.92, 0.90, 0.96, 1.0], "dress": [0.98, 0.94, 0.84, 1.0], "eye": [0.65, 0.35, 0.90, 1.0], "shoes": [0.92, 0.78, 0.28, 1.0]},
    {"id": "h9",  "name": "Miyu",    "hair": [0.22, 0.16, 0.14, 1.0], "dress": [0.35, 0.55, 0.78, 1.0], "eye": [0.40, 0.28, 0.20, 1.0], "shoes": [0.25, 0.35, 0.50, 1.0]},
    {"id": "h10", "name": "Rina",    "hair": [0.55, 0.25, 0.12, 1.0], "dress": [0.18, 0.52, 0.42, 1.0], "eye": [0.25, 0.65, 0.45, 1.0], "shoes": [0.12, 0.35, 0.28, 1.0]},
    {"id": "h11", "name": "Haruka",  "hair": [0.78, 0.48, 0.20, 1.0], "dress": [0.95, 0.45, 0.20, 1.0], "eye": [0.85, 0.50, 0.18, 1.0], "shoes": [0.75, 0.30, 0.12, 1.0]},
    {"id": "h12", "name": "Chihiro", "hair": [0.14, 0.12, 0.18, 1.0], "dress": [0.52, 0.18, 0.65, 1.0], "eye": [0.55, 0.35, 0.80, 1.0], "shoes": [0.35, 0.12, 0.45, 1.0]},
    {"id": "h13", "name": "Sora",    "hair": [0.25, 0.45, 0.78, 1.0], "dress": [0.20, 0.65, 0.88, 1.0], "eye": [0.30, 0.75, 0.95, 1.0], "shoes": [0.15, 0.40, 0.60, 1.0]},
    {"id": "h14", "name": "Mei",     "hair": [0.18, 0.14, 0.14, 1.0], "dress": [0.85, 0.30, 0.30, 1.0], "eye": [0.50, 0.25, 0.20, 1.0], "shoes": [0.60, 0.15, 0.15, 1.0]},
    {"id": "h15", "name": "Aoi",     "hair": [0.12, 0.20, 0.42, 1.0], "dress": [0.18, 0.32, 0.72, 1.0], "eye": [0.25, 0.55, 0.90, 1.0], "shoes": [0.10, 0.20, 0.45, 1.0]},
    {"id": "h16", "name": "Kana",    "hair": [0.65, 0.42, 0.25, 1.0], "dress": [0.92, 0.78, 0.40, 1.0], "eye": [0.55, 0.45, 0.20, 1.0], "shoes": [0.70, 0.55, 0.25, 1.0]},
    {"id": "h17", "name": "Nana",    "hair": [0.12, 0.12, 0.12, 1.0], "dress": [0.75, 0.15, 0.45, 1.0], "eye": [0.70, 0.20, 0.40, 1.0], "shoes": [0.20, 0.10, 0.15, 1.0]},
    {"id": "h18", "name": "Yuna",    "hair": [0.82, 0.70, 0.48, 1.0], "dress": [0.94, 0.85, 0.92, 1.0], "eye": [0.40, 0.70, 0.85, 1.0], "shoes": [0.80, 0.65, 0.75, 1.0]},
    {"id": "h19", "name": "Rio",     "hair": [0.45, 0.18, 0.32, 1.0], "dress": [0.62, 0.15, 0.55, 1.0], "eye": [0.75, 0.35, 0.75, 1.0], "shoes": [0.40, 0.10, 0.35, 1.0]},
    {"id": "h20", "name": "Emi",     "hair": [0.35, 0.22, 0.16, 1.0], "dress": [0.35, 0.72, 0.52, 1.0], "eye": [0.25, 0.65, 0.40, 1.0], "shoes": [0.20, 0.45, 0.32, 1.0]},
    {"id": "h21", "name": "Saki",    "hair": [0.72, 0.32, 0.22, 1.0], "dress": [0.90, 0.38, 0.25, 1.0], "eye": [0.80, 0.45, 0.20, 1.0], "shoes": [0.65, 0.25, 0.15, 1.0]},
    {"id": "h22", "name": "Momo",    "hair": [0.96, 0.72, 0.80, 1.0], "dress": [0.98, 0.60, 0.72, 1.0], "eye": [0.85, 0.40, 0.60, 1.0], "shoes": [0.85, 0.45, 0.58, 1.0]},
    {"id": "h23", "name": "Kurumi",  "hair": [0.48, 0.32, 0.20, 1.0], "dress": [0.55, 0.38, 0.22, 1.0], "eye": [0.50, 0.35, 0.20, 1.0], "shoes": [0.35, 0.22, 0.12, 1.0]},
    {"id": "h24", "name": "Akane",   "hair": [0.65, 0.10, 0.12, 1.0], "dress": [0.82, 0.08, 0.14, 1.0], "eye": [0.85, 0.20, 0.20, 1.0], "shoes": [0.50, 0.05, 0.08, 1.0]},
    {"id": "h25", "name": "Shiori",  "hair": [0.16, 0.18, 0.24, 1.0], "dress": [0.28, 0.42, 0.52, 1.0], "eye": [0.35, 0.55, 0.65, 1.0], "shoes": [0.18, 0.25, 0.32, 1.0]},
]


def read_glb(path):
    with open(path, "rb") as f:
        magic, version, length = struct.unpack("<III", f.read(12))
        assert magic == 0x46546C67, "Not a valid GLB/VRM file"
        json_len, json_type = struct.unpack("<II", f.read(8))
        gltf = json.loads(f.read(json_len).decode("utf-8"))
        bin_chunk = f.read()
    return version, gltf, bin_chunk


def write_glb(path, version, gltf, bin_chunk):
    json_bytes = json.dumps(gltf, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    pad = (4 - (len(json_bytes) % 4)) % 4
    json_bytes += b" " * pad
    total_len = 12 + 8 + len(json_bytes) + len(bin_chunk)
    with open(path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, version, total_len))
        f.write(struct.pack("<II", len(json_bytes), 0x4E4F534A))
        f.write(json_bytes)
        f.write(bin_chunk)


def tint_material(mat, rgba):
    pbr = mat.setdefault("pbrMetallicRoughness", {})
    pbr["baseColorFactor"] = rgba
    mtoon = mat.get("extensions", {}).get("VRMC_materials_mtoon")
    if mtoon is not None:
        mtoon["shadeColorFactor"] = [round(c * 0.72, 3) for c in rgba[:3]]


def main():
    version, base_gltf, bin_chunk = read_glb(BASE_VRM)
    for v in HOSTESS_VARIANTS:
        g = copy.deepcopy(base_gltf)
        vrm = g.get("extensions", {}).get("VRMC_vrm", {})
        if "meta" in vrm:
            vrm["meta"]["name"] = v["name"]

        for mat in g.get("materials", []):
            name = mat.get("name", "")
            if "HAIR" in name:
                tint_material(mat, v["hair"])
            elif "Onepiece" in name or "Tops" in name:
                tint_material(mat, v["dress"])
            elif "Shoes" in name:
                tint_material(mat, v["shoes"])
            elif "EyeIris" in name:
                tint_material(mat, v["eye"])

        glb_out = os.path.join(OUT_DIR, f"Hostess_{v['id']}.glb")
        write_glb(glb_out, version, g, bin_chunk)
        print(f"Generated {v['name']} -> Hostess_{v['id']}.glb")


if __name__ == "__main__":
    main()
