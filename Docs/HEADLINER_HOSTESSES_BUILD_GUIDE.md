# Platinum Headliner Hostesses — Detailed Build Architecture & Rebuild Playbook

This document captures the exact Blender 3D construction pipeline used for the 8 Platinum Headliner Hostesses (`Hostess_Plat_01`–`08`, source in `RawAssets/HeadlinerHostesses3D/`) and adapts it into a **reusable rebuild playbook** for bringing all Regular Hostesses (`Hostess_Arch_01_v2`–`08_v2`, `arch_h01_v2`–`39_v2`) and Customers (`Cust_00`–`Cust_69`) up to Platinum standard without breaking `CabaretVrmPoseDriver.cs` or existing animations.

---

## 1. Source Base & Rig Rules
Every Headliner starts from `RawAssets/VRoid/Backup_AvatarSample_A.vrm` via `prepare_vroid_base(...)` in [hostess_aaa_common.py](file:///C:/Users/erics/CabaretClubMobile/RawAssets/HeadlinerHostesses3D/scripts/hostess_aaa_common.py):

1. **Strip VRoid Defaults:**
   - Remove auxiliary objects (`Icosphere`, `Hairs`, `secondary`, `Hair001`).
   - Delete faces on `Body` belonging to default VRoid clothes (`Tops`, `Bottoms`, `Shoes`), keeping only `Body_00_SKIN`, then run `bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.003)`.
2. **Ground Origin & Scale:**
   - Normalize `Armature` scale/rotation (`transform_apply(location=True, rotation=True, scale=True)`).
   - Place the lowest `Body` vertex at `Z = 0.058 m` when wearing `5.8 cm` stiletto heels (so shoes touch `Z = 0.000`).
3. **CRITICAL DIFFERENCE — Bind Pose for Regular Hostesses & Customers:**
   - The Headliner scripts bake a `58°` A-pose into the rest pose (`bpy.ops.pose.armature_apply`), which works for Headliners that have baked portraits/models.
   - **For all `Hostess_Arch_*_v2`, `arch_h*_v2`, and `Cust_*` GLBs:** **NEVER bake A-pose into the rest pose.** `CabaretVrmPoseDriver.cs` expects `Quaternion.identity` T-pose bind transforms on `J_Bip_L_UpperArm` and `J_Bip_R_UpperArm` (`Quaternion.Angle(localRotation, Quaternion.identity) <= 25f`) and exact VRoid 103-bone naming/hierarchy.

---

## 2. Anatomical Body Proportions & Sculpting
The Platinum benchmark (`Hostess_Plat_01_v2.glb`, `H = 1.545 m`) has natural anatomical proportions:
- **Hips (`0.52 H`):** `26.0 cm` W × `13.1 cm` D
- **Waist (`0.64 H`):** `19.3 cm` W × `13.6 cm` D
- **Bust (`0.73 H`):** `26.8 cm` W × `17.5 cm` D
- **Shoulders (`0.80 H`):** `25.0 cm` W × `12.3 cm` D

In `prepare_vroid_base`:
- **Bust & Cleavage:** Gaussian push around `Z = 1.158 * z_scale`, `|X| ≈ 0.041`, `bust_boost = 0.026`, `cleave_depth = 0.015`.
- **Waist:** Smooth sine-wave taper across `Z ∈ [0.84, 1.03] * z_scale` (`waist_tuck = 0.07`).
- **Foot Tucking:** Measures left/right foot X-centers (`foot_centers["L"]`, `foot_centers["R"]`) and scales bare foot vertices (`Z < 0.105`) inward (`0.72× X`, `0.82× Y`, `0.78× Z` around `Z = 0.058`) so zero foot skin pokes through heels.

### Rebuild Rule for Regular Hostesses
All 8 regular archetypes (`Arch_01`–`08`) had their inner `Body` pinched (`7.8–13.0 cm` body waist). Every rebuild must first restore `Body` torso/hips/waist/bust to Platinum-matched proportions scaled by `H / 1.545`, smooth upper-chest skin normals (`bmesh.ops.smooth_vert`), and align any pinched arm vertices onto the `J_Bip_L/R_UpperArm → LowerArm → Hand` bone centerline.

---

## 3. The Platinum Shrinkwrap Garment Pipeline (Core Technique)
Instead of building stiff free-floating cylinders or cutting rectangular holes in coarse grids (which create corner poles, shoulder pillows, and creases), Headliner garments (e.g. [build_chika_aaa.py](file:///C:/Users/erics/CabaretClubMobile/RawAssets/HeadlinerHostesses3D/Hostess06_Chika/scripts/build_chika_aaa.py)) are **Shrinkwrap-fitted directly onto a clean anatomical target**:

### Step A: Extract Clean Target (`make_torso_target`)
```python
# Duplicate Body (or Body + inner Dress), strip modifiers/shape keys,
# and delete hands/lower legs (or arms when building a sleeveless bodice)
# so Shrinkwrap only projects onto the smooth anatomical surface.
```
- For **sleeveless dresses/gowns:** Strip arms (`|X| > 0.148` or `Z > 1.08 & |X| > 0.108`) and lower legs (`Z < 0.78`).
- For **cardigans/jackets/sleeved tops:** Keep torso + shoulders + arms (`Body` + fitted inner dress), and **tuck covered deltoid/arm skin inward by `3–4 mm`** so skin can never poke through during `68°` arm lowering or `+45°` arm raising.

### Step B: Build High-Res Single-Piece Quad Cage & Shrinkwrap
1. Build a smooth, high-density quad cage (`48–64` radial segments, `18–28` vertical rings) around the target with `0.002–0.004 m` clearance.
2. Apply `SHRINKWRAP` (`wrap_method = 'NEAREST_SURFACEPOINT'`, `wrap_mode = 'OUTSIDE_SURFACE'`, `offset = 0.0025`–`0.0045`) onto the clean target mesh so the garment hugs collarbones, bust, waist, and shoulders like tailored fabric with **zero** lumps or pillows.
3. Smooth interior/border vertices (`bmesh.ops.smooth_vert` on `is_boundary` loops) so necklines, plackets, and hems are razor-smooth curves.
4. For sleeved garments (cardigans/jackets/kimonos): keep torso and sleeves as **one continuous manifold mesh**, apply `SHRINKWRAP` onto the combined torso+arm target, then run `bmesh.ops.smooth_vert` on the shoulder transition so there are zero creases.
5. Add subtle thickness (`SOLIDIFY`, `thickness = 0.0010–0.0018`, `offset = 1.0`, `use_rim = True`) and smooth shading (`p.use_smooth = True`).

### Step C: Weight Transfer & Bind (`transfer_weights_and_bind`)
```python
def transfer_weights_and_bind(obj, src_body, arm):
    obj.parent = arm
    for vg in src_body.vertex_groups:
        if vg.name not in obj.vertex_groups:
            obj.vertex_groups.new(name=vg.name)
    dt = obj.modifiers.new("TransferWeights", "DATA_TRANSFER")
    dt.object = src_body
    dt.use_vert_data = True
    dt.data_types_verts = {"VGROUP_WEIGHTS"}
    dt.vert_mapping = "POLYINTERP_NEAREST"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=dt.name)
    amod = obj.modifiers.new("Armature", "ARMATURE")
    amod.object = arm
```
- **Front Placket / Collar Lock:** On open cardigans/jackets, lock front placket vertices (`|X| < 0.075`) to `J_Bip_C_UpperChest`/`Chest` so `UpperArm` never pulls lapels sideways when arms lower.

---

## 4. Hair, Shoes & Accessories
- **Hair (`build_hair_from_strands`):** `30`-segment UV-mapped scalp cap (`cap_z_min = 1.39..1.616`) + 7-point crescent-bevel `NURBS` strands (`HairCrescentProf`), joined and weighted `1.0` to `J_Bip_C_Head`.
- **Shoes (`build_fitted_heels`):** Pointed-toe stiletto pumps + `5.8 cm` heel posts centered on `foot_centers`, weight-transferred from `Body`.
- **Accessories (Necklaces/Brooches):** Seated `2–3 mm` proud of the Shrinkwrapped bodice/skin surface and weighted to `UpperChest`/`Neck`/`Shoulders` so they never bury or float.

---

## 5. Materials, Textures & Mobile Compatibility
- **Preserve Existing Slots on Rebuilds:** Keep existing material names, UVs (`UVMap`), normal maps (`stylized_satin_normal`, `stylized_hair_sheen`), and vertex color attributes (`Color`) so `CabaretMobileAssetRules.cs` (ASTC `6x6`, `1024` max size) and `CabaretAnimeToon.shader` continue working identically.
- **Headliner Shader Reference:**
  - Skin: `Principled BSDF`, `Roughness = 0.48`, `Specular = 0.32`, `Subsurface Weight = 0.14` (`Scale = 0.014`), `ShaderNodeAmbientOcclusion` (`Distance = 0.035`).
  - Eyes: `EyeIris` (`Roughness = 0.35`, `Emission = 0.18`), `EyeWhite` (`Emission = 0.20`), `EyeHighlight` (`Roughness = 0.05`, `Emission = 0.85`, alpha).
  - Hybrid Cel-PBR (`build_yuzuki_v2.py`): `Principled BSDF` → `ShaderNodeShaderToRGB` → 2-stop `ValToRGB` + `LayerWeight` rim + backface-culled `SOLIDIFY` ink outline (`0.0018`).

---

## 6. Studio QA & Export Checklist (Every Rebuild)
1. **Backup First:** Copy untouched `.glb` to `Archive/Backups_PreRiotPolish/` before any edit.
2. **Reset Pose Before Export:** Confirm all pose bones are `Quaternion(1,0,0,0)` (T-pose bind pose), `Armature` `scale=(1,1,1)`, and `loc=(0,0,0)`.
3. **Export:** `bpy.ops.export_scene.gltf(..., export_format='GLB', export_texcoords=True, export_normals=True, export_materials='EXPORT', export_skins=True, export_morph=True, export_animations=False)`.
4. **Multi-Pose Visual QA (`512×512`, `#0B0B0E`):**
   - T-pose Front, 3/4, Side
   - Relaxed-Arm Portrait (`68°` lowered arms)
   - Stress Poses: Raised Arms (`+45°`), Forward Reach (`+65°`)
   - Side-by-side comparison against `Hostess_Plat_01_v2` for proportions, shoulder slope, garment smoothness, and skin parity.
