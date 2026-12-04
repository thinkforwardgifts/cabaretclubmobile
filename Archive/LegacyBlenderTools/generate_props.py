import json
import math
import os
import struct

OUT_DIR = r"C:\Users\erics\CabaretClubMobile\Assets\Models\Props"
os.makedirs(OUT_DIR, exist_ok=True)


def make_box_mesh(sx, sy, sz, ox=0.0, oy=0.0, oz=0.0):
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    verts = [
        (-hx + ox, -hy + oy,  hz + oz), ( hx + ox, -hy + oy,  hz + oz),
        ( hx + ox,  hy + oy,  hz + oz), (-hx + ox,  hy + oy,  hz + oz),
        (-hx + ox, -hy + oy, -hz + oz), ( hx + ox, -hy + oy, -hz + oz),
        ( hx + ox,  hy + oy, -hz + oz), (-hx + ox,  hy + oy, -hz + oz),
    ]
    tris = [
        0,1,2, 0,2,3,  5,4,7, 5,7,6,  4,0,3, 4,3,7,
        1,5,6, 1,6,2,  3,2,6, 3,6,7,  4,5,1, 4,1,0
    ]
    return verts, tris


def merge_parts(parts):
    all_v, all_i = [], []
    for v, i in parts:
        off = len(all_v)
        all_v.extend(v)
        all_i.extend([idx + off for idx in i])
    return all_v, all_i


def write_prop_glb(filename, parts, rgba):
    verts, indices = merge_parts(parts)
    v_bytes = b"".join(struct.pack("<fff", *v) for v in verts)
    i_bytes = b"".join(struct.pack("<H", idx) for idx in indices)
    if len(i_bytes) % 4:
        i_bytes += b"\x00" * (4 - len(i_bytes) % 4)
    bin_chunk = v_bytes + i_bytes

    xs = [v[0] for v in verts]
    ys = [v[1] for v in verts]
    zs = [v[2] for v in verts]

    gltf = {
        "asset": {"version": "2.0", "generator": "KingOfCabaretPropGen"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"mesh": 0, "name": filename.replace(".glb", "")}],
        "meshes": [{"primitives": [{"attributes": {"POSITION": 0}, "indices": 1, "material": 0}]}],
        "materials": [{"pbrMetallicRoughness": {"baseColorFactor": rgba, "metallicFactor": 0.7, "roughnessFactor": 0.25}}],
        "buffers": [{"byteLength": len(bin_chunk)}],
        "bufferViews": [
            {"buffer": 0, "byteOffset": 0, "byteLength": len(v_bytes), "target": 34962},
            {"buffer": 0, "byteOffset": len(v_bytes), "byteLength": len(indices) * 2, "target": 34963},
        ],
        "accessors": [
            {"bufferView": 0, "componentType": 5126, "count": len(verts), "type": "VEC3",
             "min": [min(xs), min(ys), min(zs)], "max": [max(xs), max(ys), max(zs)]},
            {"bufferView": 1, "componentType": 5123, "count": len(indices), "type": "SCALAR"},
        ],
    }
    json_bytes = json.dumps(gltf, separators=(",", ":")).encode("utf-8")
    json_bytes += b" " * ((4 - len(json_bytes) % 4) % 4)
    total = 12 + 8 + len(json_bytes) + 8 + len(bin_chunk)
    with open(os.path.join(OUT_DIR, filename), "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(json_bytes), 0x4E4F534A))
        f.write(json_bytes)
        f.write(struct.pack("<II", len(bin_chunk), 0x004E4942))
        f.write(bin_chunk)
    print(f"Generated {filename}")


# 1. Golden Tiara
write_prop_glb("Prop_Tiara.glb", [
    make_box_mesh(0.18, 0.025, 0.14, 0, 0, 0),
    make_box_mesh(0.03, 0.06, 0.02, 0, 0.04, 0.06),
    make_box_mesh(0.025, 0.04, 0.02, -0.05, 0.03, 0.05),
    make_box_mesh(0.025, 0.04, 0.02,  0.05, 0.03, 0.05),
], [1.0, 0.84, 0.15, 1.0])

# 2. Chic Glasses
write_prop_glb("Prop_Glasses.glb", [
    make_box_mesh(0.05, 0.03, 0.015, -0.035, 0, 0.08),
    make_box_mesh(0.05, 0.03, 0.015,  0.035, 0, 0.08),
    make_box_mesh(0.03, 0.008, 0.01,  0.0,   0.005, 0.08),
], [0.15, 0.12, 0.18, 1.0])

# 3. Pearl Necklace
write_prop_glb("Prop_Necklace.glb", [
    make_box_mesh(0.025, 0.025, 0.025, math.sin(a) * 0.075, -0.02, math.cos(a) * 0.075)
    for a in [i * (2 * math.pi / 10) for i in range(10)]
], [0.98, 0.95, 0.90, 1.0])

# 4. Gold Bracelet
write_prop_glb("Prop_Bracelet.glb", [
    make_box_mesh(0.018, 0.02, 0.018, math.sin(a) * 0.045, 0, math.cos(a) * 0.045)
    for a in [i * (2 * math.pi / 8) for i in range(8)]
], [1.0, 0.80, 0.18, 1.0])
