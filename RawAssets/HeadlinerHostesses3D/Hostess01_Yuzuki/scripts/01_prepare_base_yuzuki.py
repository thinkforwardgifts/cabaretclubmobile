import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

VRM_PATH = r"C:\Users\erics\CabaretClubMobile\RawAssets\VRoid\Backup_AvatarSample_A.vrm"
BASE_DIR = r"C:\Users\erics\.gemini\antigravity\scratch\CabaretClub3D\Hostess01_Yuzuki"


def get_or_create_collection(name):
    if name in bpy.data.collections:
        return bpy.data.collections[name]
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def link_obj_to_collection(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)


def smoothstep(edge0, edge1, x):
    if edge1 == edge0:
        return 0.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def strip_materials_from_mesh(obj, keywords):
    idx_set = {i for i, m in enumerate(obj.data.materials) if m and any(k in m.name for k in keywords)}
    if not idx_set:
        return
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.mode_set(mode="EDIT")
    bm = bmesh.from_edit_mesh(obj.data)
    to_del = [f for f in bm.faces if f.material_index in idx_set]
    bmesh.ops.delete(bm, geom=to_del, context="FACES")
    bmesh.update_edit_mesh(obj.data)
    bpy.ops.object.mode_set(mode="OBJECT")
    # Remove unused material slots
    for idx in sorted(idx_set, reverse=True):
        obj.data.materials.pop(index=idx)


def adjust_vrm_material_tint(mat, tint_rgb, roughness=0.55, specular=0.25):
    """
    Preserve the VRM base texture (or add a Multiply tint node) and convert
    to a clean Principled BSDF that responds naturally to cabaret lighting.
    """
    if not mat or not mat.use_nodes:
        return
    nt = mat.node_tree
    tex_node = next((n for n in nt.nodes if n.type == "TEX_IMAGE"), None)
    out_node = next((n for n in nt.nodes if n.type == "OUTPUT_MATERIAL"), None)
    if not out_node:
        out_node = nt.nodes.new("ShaderNodeOutputMaterial")

    # Clear other nodes except tex_node and out_node
    for n in list(nt.nodes):
        if n not in (tex_node, out_node):
            nt.nodes.remove(n)

    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])

    if tex_node:
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        mix.blend_type = "MULTIPLY"
        mix.inputs["Factor"].default_value = 1.0
        mix.inputs["B"].default_value = (*tint_rgb, 1.0)
        nt.links.new(tex_node.outputs["Color"], mix.inputs["A"])
        nt.links.new(mix.outputs["Result"], bsdf.inputs["Base Color"])
        # Preserve alpha cutout/transparency if the VRM texture has alpha
        if any(k in mat.name for k in ("EyeHighlight", "EyeExtra", "FaceBrow", "FaceEyelash", "FaceEyeline", "FaceMouth")):
            nt.links.new(tex_node.outputs["Alpha"], bsdf.inputs["Alpha"])
    else:
        bsdf.inputs["Base Color"].default_value = (*tint_rgb, 1.0)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=VRM_PATH)

    # Remove helper empties/icospheres from VRM
    for name in ("Icosphere", "Hairs", "secondary"):
        obj = bpy.data.objects.get(name)
        if obj:
            bpy.data.objects.remove(obj, do_unlink=True)

    arm = bpy.data.objects["Armature"]
    body = bpy.data.objects["Body"]
    face = bpy.data.objects["Face"]
    hair_orig = bpy.data.objects.get("Hair001")

    # Strip default VRM Tops, Bottoms, Shoes from Body
    strip_materials_from_mesh(body, ("Tops", "Bottoms", "Shoes"))

    # Remove original Hair001 (we will build Yuzuki's exact long wavy hair cleanly)
    if hair_orig:
        bpy.data.objects.remove(hair_orig, do_unlink=True)

    # Rotate Armature 180 deg around Z so character faces -Y (Blender forward)
    # and lift Z so bare feet sit at Z ~ 0.055m (inside 6.5cm heels whose sole is at Z=0.0)
    arm.rotation_mode = 'XYZ'
    arm.rotation_euler = (0.0, 0.0, math.pi)
    bpy.context.view_layer.update()
    min_z = min((body.matrix_world @ v.co).z for v in body.data.vertices)
    z_shift = 0.055 - min_z
    arm.location = (0.0, 0.0, z_shift)
    bpy.context.view_layer.update()

    # Clear parent keeping world transform, apply transforms on all 3, then re-parent to Armature
    for obj in (body, face):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
        obj.select_set(False)

    for obj in (arm, body, face):
        bpy.context.view_layer.objects.active = obj
        obj.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        obj.select_set(False)

    for obj in (body, face):
        obj.parent = arm
        obj.matrix_parent_inverse = arm.matrix_world.inverted()

    # Subtle Yuzuki proportion sculpt on Body (gentle hourglass, graceful bust)
    for v in body.data.vertices:
        x, y, z = v.co.x, v.co.y, v.co.z
        # Waist slimming around Z=1.00..1.10
        w_waist = math.exp(-((z - 1.03) / 0.055) ** 2)
        if w_waist > 0.01 and abs(x) < 0.16:
            v.co.x *= (1.0 - 0.07 * w_waist)
            v.co.y *= (1.0 - 0.05 * w_waist)
        # Subtle bust contour around Z=1.14..1.25 (facing -Y)
        if 1.10 <= z <= 1.28 and abs(x) < 0.15 and y < 0.02:
            wz = math.exp(-((z - 1.185) / 0.048) ** 2)
            wx = math.exp(-((abs(x) - 0.055) / 0.045) ** 2)
            wy = smoothstep(0.01, -0.04, y)
            v.co.y -= 0.014 * wz * wx * wy

    # Organize into modular collections & strict naming
    col_body = get_or_create_collection("Body")
    col_head = get_or_create_collection("Head_Face")
    get_or_create_collection("Hair")
    get_or_create_collection("Outfit")
    get_or_create_collection("Shoes")
    get_or_create_collection("Accessories")

    arm.name = "CH_Hostess01_Yuzuki_Armature"
    body.name = "CH_Hostess01_Yuzuki_Body"
    face.name = "CH_Hostess01_Yuzuki_Head_Face"

    link_obj_to_collection(arm, col_body)
    link_obj_to_collection(body, col_body)
    link_obj_to_collection(face, col_head)

    # Customize VRM materials for Yuzuki (warm fair skin, chestnut-hazel eyes, dark brown lashes/brows)
    for mat in bpy.data.materials:
        if "Body_00_SKIN" in mat.name or "Face_00_SKIN" in mat.name:
            adjust_vrm_material_tint(mat, (1.0, 0.94, 0.90), roughness=0.46, specular=0.28)
        elif "EyeIris" in mat.name:
            # Warm chestnut-hazel anime iris matching Yuzuki reference
            adjust_vrm_material_tint(mat, (0.72, 0.42, 0.28), roughness=0.20, specular=0.55)
        elif "EyeWhite" in mat.name:
            adjust_vrm_material_tint(mat, (0.98, 0.97, 0.96), roughness=0.25, specular=0.45)
        elif "EyeHighlight" in mat.name:
            adjust_vrm_material_tint(mat, (1.0, 1.0, 1.0), roughness=0.05, specular=1.0)
        elif "EyeExtra" in mat.name:
            adjust_vrm_material_tint(mat, (0.28, 0.14, 0.10), roughness=0.35, specular=0.30)
        elif "FaceBrow" in mat.name or "FaceEyelash" in mat.name or "FaceEyeline" in mat.name:
            adjust_vrm_material_tint(mat, (0.36, 0.20, 0.14), roughness=0.42, specular=0.20)
        elif "FaceMouth" in mat.name:
            adjust_vrm_material_tint(mat, (0.95, 0.72, 0.68), roughness=0.38, specular=0.30)

    # Save WIP blend
    blend_path = os.path.join(BASE_DIR, "Hostess01_Yuzuki_WIP.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)

    # Print exact bounding box & polycount
    total_tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in (body, face))
    print(f"Prepared base Yuzuki. Body+Face tris: {total_tris}")
    print("Face Y min/max:", min(v.co.y for v in face.data.vertices), max(v.co.y for v in face.data.vertices))
    print("Body Z min/max:", min(v.co.z for v in body.data.vertices), max(v.co.z for v in body.data.vertices))
    print("Face Z min/max:", min(v.co.z for v in face.data.vertices), max(v.co.z for v in face.data.vertices))
    for label, z0, z1 in [("Foot", 0.05, 0.12), ("Hip", 0.85, 0.90), ("Waist", 1.00, 1.05), ("Underbust", 1.11, 1.14), ("Bust", 1.16, 1.21)]:
        vs = [v.co for v in body.data.vertices if z0 <= v.co.z <= z1 and abs(v.co.x) < 0.18]
        if vs:
            print(f"{label} (Z {z0}-{z1}): X=[{min(p.x for p in vs):.3f}, {max(p.x for p in vs):.3f}] Y=[{min(p.y for p in vs):.3f}, {max(p.y for p in vs):.3f}]")


if __name__ == "__main__":
    main()
