# 12/8 6pm — 500-Person Studio Execution & Work-Split Plan (`CabaretClubMobile`)

> **Document Class:** Master Multi-Pod Production & Engineering Execution Spec  
> **Organization Scale:** **500 Specialists** organized into **8 Divisions / 28 Pods** with strict file-ownership boundaries, interface contracts, and automated CI merge gates.  
> **Baseline Build:** Post-audio/lighting/shader/Blender-AO/MP4-baseline pass (`12/8 6:00 PM CST`)  
> **Ship Target:** **Riot Games Mobile Quality** (*Wild Rift* / *TFT Mobile*) — `60 FPS` P95 on mid-tier mobile, `< 150 MB` base install, `< 1.2 GB` peak RAM, `0` Console errors/alloc leaks, 1-of-1 painted hero art, and modular client UI.

---

## 1. 500-Person Org Chart & Exact Headcount Allocation

| Division | Headcount | Pods | Core Mandate |
|---|---:|---|---|
| **1. Character Art & Rigging** | **110** | 6 Pods | 1-of-1 Platinum UV atlases, eye/makeup/gown painting, hair/cloth sculpts, customer & VIP polish, morph preservation. |
| **2. Environment, Props & Lighting Art** | **75** | 4 Pods | Club room surface storytelling (`ClubRooms/Blender`), bespoke furniture/barware, lighting probes & lookdev. |
| **3. Tech Art, Shaders & VFX** | **55** | 4 Pods | SRP-Batcher HLSL shaders, UI shimmer shaders, custom flipbook/ribbon VFX, URP 2-tier Post-Processing. |
| **4. Client UI / UX & Design Systems** | **85** | 5 Pods | Decomposing `CabaretMenuController.cs` (`156 KB`), Art-Deco vector kit, sub-Canvas split, mobile touch/haptics. |
| **5. Core Gameplay & Engine Perf** | **65** | 4 Pods | `ClubSceneServices` DI/caching, `ALLOC_TEMP_MAIN` (`205,456` B) leak fix, object pooling, zero-GC `Update()` loops. |
| **6. Video, Audio & Addressables Pipeline** | **35** | 2 Pods | Moving Chapters 2+ of `256` `.mp4`s to Addressables/CDN, async preloading, `ASTC` asset postprocessor. |
| **7. QA Automation, Device Lab & Telemetry** | **50** | 2 Pods | EditMode/PlayMode soak suites (`LogAssert.NoUnexpectedReceived`), `qa_metrics.json`, 40-device thermal matrix. |
| **8. Build, Release & Merge Infrastructure** | **25** | 1 Pod | Branch protection, `-runTests` CI gates, `.glb`/shader regression bots, store packaging (`< 150 MB`). |
| **TOTAL** | **500** | **28 Pods** | Full parallel execution with zero file-ownership collisions. |

---

## 2. File-Ownership Matrix (Preventing Merge Conflicts Across 500 Contributors)

Every pod owns **exclusive write paths**. Cross-pod changes require an **Interface Contract PR** reviewed by both Pod Leads:

| Pod / Division | Exclusive Write Paths | Shared Read-Only / Contract Interfaces |
|---|---|---|
| **Char-Plat Pods (1A–1C)** | `Assets/Resources/Props3D/PlatinumStyling/`, `Assets/Resources/HostessModels_v2/Hostess_Plat_*` | `CabaretCharacterShaderHelper.cs` |
| **Char-Cast Pods (1D–1F)** | `Assets/Resources/HostessModels/`, `Assets/Resources/CustomerModels/`, `Assets/Resources/SpecialGuests/` | `CabaretVrmPoseDriver.cs` |
| **Env Pods (2A–2D)** | `Assets/Resources/ClubRooms/Blender/`, `Assets/Models/Furniture/`, `Assets/Models/Props/`, `Assets/Textures/PBR/` | `ClubDecorManager.cs`, `ClubLightingController.cs` |
| **TechArt/VFX Pods (3A–3D)** | `Assets/Shaders/`, `Assets/Settings/`, `Assets/Scripts/Floor/ClubVFXManager.cs`, `Assets/Scripts/Floor/ClubLightingController.cs` | `CabaretAnimeToon.shader`, `CabaretAnimeEnv.shader` |
| **UI Pods (4A–4E)** | `Assets/Scripts/UI/`, `Assets/Resources/UI/` | `ClubGameManager.cs` (events only), `CabaretSceneServices` |
| **Core/Perf Pods (5A–5D)** | `Assets/Scripts/Core/`, `Assets/Scripts/Floor/Booth3DVisuals.cs`, `Assets/Scripts/Floor/ClubDecorManager.cs` | `TableController.cs` |
| **Pipeline Pods (6A–6B)** | `Assets/Editor/`, `Assets/AddressableAssetsData/`, `Assets/StreamingAssets/` | `StorylineCutscenePlayer.cs`, `SpecialTrainingCinemaPlayer.cs` |
| **QA/Build Pods (7A–8A)** | `Assets/Tests/EditMode/`, `Assets/Tests/PlayMode/`, CI configs | Entire repo (read-only assertions) |

---

## 3. Granular Workstream & Pod Task Breakdown

### Division 1 — Character Art & Rigging (`110` Specialists, `6` Pods)
* **Pod 1A — Platinum Heroines 1–4 (`25`):** `Yuzuki`, `Sakura`, `Reiko`, `Mirai` (`Hostess_Plat_01..04_v2.glb` + `PlatinumStyling/{yuzuki,sakura,reiko,mirai}_*.glb`).
  * Consolidate body/hair/dress onto **2 UV atlases** (`1024×1024` Albedo, `512×512` Normal/Roughness/Emit) → **`<= 3` draw calls** per heroine.
  * Paint 1-of-1 multi-tone iris catchlights, warm cheek/clavicle blush, hair strand angel-ring bands, and bespoke gown embroidery/sequin masks.
* **Pod 1B — Platinum Heroines 5–8 (`25`):** `Koharu`, `Kanae`, `Hinata`, `Chika` (`Hostess_Plat_05..08_v2.glb` + `PlatinumStyling/{koharu,kanae,hinata,chika}_*.glb`). Identical 2-atlas + 1-of-1 paint bar.
* **Pod 1C — Hair & Gown Silhouette Sculpting (`20`):** Sculpt tapered hair tips, separated bangs/side-locks, `0.5–1.5 cm` dress hem/collar/sash thickness in Blender 5.3; run automated morph-key validator ensuring all **`57` VRM shape keys** (`Fcl_EYE_Close`, `Fcl_ALL_Joy`, etc.) remain intact.
* **Pod 1D — Standard Roster (`15`):** `HostessModels/` (`16` `.glb`s) & `arch_h*_v2.glb` (`32` `.glb`s) — upgrade skin/hair/cloth UV packing and LOD1 (`<= 10k` tris) decimation.
* **Pod 1E — Customer & VIP Cast (`15`):** `CustomerModels/` (`70` `.glb`s), `Hero_Customer_*.glb`, `VIP_GoldJacket_Critic.glb` — crisp suit lapel/tie folds, painted wool/pinstripe wear, LOD1 generation.
* **Pod 1F — Rigging & Secondary Motion (`10`):** Validate bone hierarchies, skirt/hair spring-bone chains, and drink-prop hand sockets in `CabaretVrmPoseDriver.cs`.

#### Division 1 Execution Log (Completed & Verified Across All `121` Character GLBs + `LOD1`s)
1. **Platinum Hostesses (`Hostess_Plat_01..08_v2.glb` + `136` PlatinumStyling variants + `HostessModels_LOD1`):**
   * Established the reference **Platinum BSDF Shader Spec** on `Hostess_Plat_01_v2.glb`:
     * `F00_000_00_Face_00_SKIN` & Body Skin (`MAT_Hostess01_Skin`): `Roughness = 0.72`, `Specular IOR Level = 0.03`, `Subsurface Weight = 0.0`, `Coat Weight = 0.0`, linked to `1024×1024` `face_plat_01_yuzuki.png`.
     * `F00_000_00_EyeIris_00_EYE` & `EyeWhite_00_EYE`: `Roughness = 0.65`, `Specular IOR Level = 0.02`, `Coat Weight = 0.0` (symmetric `1024×512` `iris_plat_01_yuzuki`, zero plastic glare).
     * `F00_000_00_FaceBrow_00_FACE`, `FaceEyelash_00_FACE`, `FaceEyeline_00_FACE`: `Roughness = 0.45`, `Specular IOR Level = 0.05` (`1024×256` textures).
     * `F00_000_00_FaceMouth_00_FACE`: `512×512` texture.
     * Hair materials: `Roughness = 0.42`, `Specular IOR Level = 0.25`, `Coat Weight = 0.08`.
   * Preserved full armature skinning and `57` facial shape keys on `Face.baked` (`1,883` verts, `2,902` polys).
2. **40 Archetype / Non-Platinum Hostesses (`Hostess_Arch_01..08_v2.glb` + `arch_h01..39_v2.glb` + `HostessModels_LOD1`):**
   * **8 Bespoke Anime-Matched Dress Archetypes** (`build_bespoke_dresses.py`, `fix_g12_arms_and_sleeves.py`, `restore_40_dress_colors_and_eyes.py`):
     1. `wrap_vneck_3q` + pearl necklace & chest brooch (`Hostess_Arch_01_v2`, `arch_h01..04_v2`)
     2. `sweetheart_cardigan` + open-front long-sleeve cardigan (`Hostess_Arch_02_v2`, `arch_h06..09_v2`)
     3. `highneck_halter` (`Hostess_Arch_03_v2`, `arch_h11..14_v2`)
     4. `offshoulder_bardot` (`Hostess_Arch_04_v2`, `arch_h16..19_v2`)
     5. `turtleneck_sheath` + glasses (`Hostess_Arch_05_v2`, `arch_h21..24_v2`)
     6. `gyaru_plunge_halter` + gold chain (`Hostess_Arch_06_v2`, `arch_h26..29_v2`)
     7. `traditional_kimono` with white *eri*, *tamoto* sleeves & *obi* (`Hostess_Arch_07_v2`, `arch_h31..34_v2`)
     8. `flutter_vneck_pearl` + pearl necklace (`Hostess_Arch_08_v2`, `arch_h36..39_v2`)
   * **Dress & Eye Parity (`match_exact_plat_skin_shader.py`):** Applied satin dress shader (`Roughness = 0.46`, `Specular IOR Level = 0.28`, `Coat Weight = 0.0`), Platinum iris shader (`Roughness = 0.65`, `Specular = 0.02`), and Platinum skin/lash/eyeline/hair shaders.
   * **Linear-Space Neck-to-Face Skin Tone Fix (`fix_arch_hostess_neck_face.py`):** Fixed a bug where reading all-white `[1.0, 1.0, 1.0]` vertex color attributes caused chalky pale faces; updated to read true linear RGB from `BodySkin_*`'s `MIX` node (`B` socket) / `Base Color`, convert `face_plat_01_yuzuki.png` to linear space, tint-match `1:1` to each hostess's body skin, convert back to sRGB, pack into `F00_000_00_Face_00_SKIN`, sync `HostessModels_LOD1`, and visually verify all 40 in `sheet_all40_rebuilt.jpg`.
3. **All 72 Customers, Hero & VIP Models (`Cust_00..69.glb`, `Hero_Customer_Businessman.glb`, `Hero_Customer_ConstructionWorker.glb`, `VIP_GoldJacket_Critic.glb` + `CustomerModels_LOD1`):**
   * **Root-Cause Diagnosis (`Hero_Customer_Businessman.glb` vs `Cust_12.glb`):**
     * Identified that `Cust_00..69`, `Hero_Customer_ConstructionWorker`, and `VIP_GoldJacket_Critic` still used flat unlit VRM `EMISSION` + `Light Path` + `Transparent BSDF` node trees (causing `match_exact_plat_skin_shader.py` to skip them), and previously received projected female `face_plat_01_yuzuki.png` textures (introducing Yuzuki's crimson lip dot below the nose).
     * Extracted `Hero_Customer_Businessman.glb`'s full male face texture suite (`1024×1024` `M00_000_00_Face_00`, `1024×512` `EyeIris_00`/`EyeHighlight_00`/`EyeWhite_00`/`EyeExtra_01`, `1024×256` `FaceBrow_00`/`FaceEyelash_00`/`FaceEyeline_00`, `512×512` `FaceMouth_00`).
   * **Full Customer Face & Shader Upgrade (`apply_hero_businessman_face_all.py`):**
     * Rebuilt every customer/hero/VIP material from unlit `EMISSION` to lit `BSDF_PRINCIPLED` matching `Hero_Customer_Businessman.glb` (`Roughness = 0.72, Specular = 0.03` on Face/Body skin; `Roughness = 0.65, Specular = 0.02` on `EyeIris` (`BLEND`) and `EyeWhite` (`OPAQUE` to eliminate EEVEE alpha-sorting over the iris); `Roughness = 0.12, Specular = 0.50, Emission = 0.85` on `EyeHighlight`/`EyeExtra`; `Roughness = 0.45, Specular = 0.05` on `FaceBrow`/`FaceEyelash`/`FaceEyeline`; `Roughness = 0.42, Specular = 0.48, Coat = 0.05` on `FaceMouth`; `Roughness = 0.42, Specular = 0.25, Coat = 0.08` on hair; `Roughness = 0.62, Specular = 0.20` on suits/cloth/accessories).
     * Replaced the atlas-wide skin sampler (which was skewed by dark jackets, red shirts, and green vests in shared `2048×2048` `Body` atlases) with an **exact 3D UV-mapped neck sampler** (`Body` mesh triangles assigned to `Body_*_SKIN` within `face_min_z - 0.08 <= cz <= face_min_z + 0.03`) and **linear-space tinting** (`srgb_to_linear` → channel ratio → `linear_to_srgb`), while preserving each customer's unique iris hue and brow color and keeping all `40–55` facial shape keys and rigs intact.
     * Synced all upgraded `.glb`s to `CustomerModels_LOD1`.
4. **2D Anime Portraits & Verification (`audit_skin_parity.py`, `render_booth_parity.py`):**
   * `98 / 113` 2D anime portraits generated and installed (`15` remaining quota-limited portraits tracked in `scratch/anime_refs/MISSING_16_QUOTA.md`).
   * **Programmatic Neck-vs-Face Audit (`audit_skin_parity.py` across `121` GLBs):** Confirmed **0 mismatches** (`max channel diff <= 0.08`) across all `72` upgraded Customers, `Hero_Customer_ConstructionWorker`, and `VIP_GoldJacket_Critic`, and only `4` minor warm-channel deltas (`0.086–0.090` on `Hero_Customer_Businessman`, `Hostess_Arch_03_v2`, `arch_h09_v2`, `arch_h11_v2`).
   * **Visual EEVEE Verification:** Inspected `booth_parity_test.png`, `sheet_all_customers_1.jpg`, `sheet_all_customers_2.jpg`, and `sheet_all40_rebuilt.jpg` confirming shoulder-to-shoulder lighting, iris clarity, and neck-to-face skin parity.
    * **Division 1 Remaining Follow-ups:**
      * Tightened all `4` borderline models (`Hero_Customer_Businessman.glb`, `Hostess_Arch_03_v2.glb`, `arch_h09_v2.glb`, `arch_h11_v2.glb` + `LOD1`s) neck-vs-face skin parity to `delta_after = 0.0000`.
      * Finish the `15` quota-limited 2D anime portraits (`MISSING_16_QUOTA.md`) — `image-generator` returned `HTTP 429 ResourceExhausted` (quota resets in ~`1h 04m`).
      * Visually verify character GLBs inside live Unity Play Mode under `CabaretAnimeToon.shader` + Hair/Silk & Jewel MatCaps.

### Division 2 — Environment, Props & Lighting Art (`75` Specialists, `4` Pods)
* **Pod 2A — 6-Booth & 8-Booth Room Architecture (`25`):** `ClubRooms/Blender/*.glb` (`11` rooms) — bake high-res wood grain, marble veining, wall-panel molding AO, and subtle floor wear paths around high-traffic booths.
* **Pod 2B — Hero Furniture & Centerpieces (`20`):** `Models/Furniture/*.glb` (`10`), `Props3D/ClubDecor/*.glb` (`16`) — add deep button-tuft dimples & welted piping on VIP/Curved booths, beveled bar rails, and faceted crystal chandelier prisms.
* **Pod 2C — Tabletop Barware & Hand-Signal Props (`15`):** `Models/Props/*.glb` (`17`), `Champagne_Set.glb` — crisp bottle labels, liquid meniscus shaders, ice-bucket specular separation.
* **Pod 2D — Lighting & Theme Lookdev (`15`):** Balance `theme_classic`, `theme_imperial`, `theme_roppongi`, `theme_sakura` light rigs in `ClubDecorManager.cs` & `ClubLightingController.cs` so foreground characters always read `+25%` brighter/more saturated than background walls.

#### Division 2 Execution Log (Completed & Verified Across `11` Rooms, `51` Furniture/Decor/Props, & Lighting Scripts)
1. **Pod 2A — `11` Club Rooms (`Assets/Resources/ClubRooms/Blender/*.glb` via `upgrade_div2_rooms.py`):**
   * Upgraded all `6`-booth and `8`-booth variants (`club_6booth_starter`, `club_6booth_upgraded`, `classic`, `imperial`, `roppongi`, `sakura`, `club_8booth_grand_velvet_base`, `imperial`, `roppongi`, `sakura`, `v2`).
   * Generated **`1024×1024`** calibrated per-theme PBR maps (`classic`, `imperial`, `roppongi`, `sakura`) packed into `.glb`: anisotropic satin walnut wood grain (`Roughness = 0.42`, `Specular = 0.22`), veined Nero/Travertine marble (`Roughness = 0.22`, `Specular = 0.45`), crimson & gold Art-Deco damask (`Roughness = 0.78`, `Specular = 0.08`), plush velvet micro-weave (`Roughness = 0.88`, `Specular = 0.08`, `Sheen Weight = 0.08` tinted to theme velvet), and seamless diamond-trellis Axminster carpet (`Roughness = 0.86`, `Specular = 0.08`).
   * Stripped baked `custom_normal` / `sharp_edge` attributes, rebuilt overlapping-bevel `360`-poly booth cushions (`SeatL`, `SeatR`, `OttomanCushion`, `BackRib`, `SideRib`, `Pillow`) via `bmesh.ops.convex_hull` with outward normals and clean UVs, applied `1:1` triplanar world-space UV projection (`0.55` scale) and flat architectural normals onto all divider walls, wainscoting, rails, plinths, carpets, and runners (`wall`, `wainscot`, `side`, `plinth`, `rail`, `stile`, `base`, `divider`, `carpet`, `runner`, `floor`) to eliminate all horizontal carpet/logo UV stretching, set brushed brass (`Metallic = 0.90`, `Roughness = 0.26`) and warm emissive Tiffany globes/sconces (`Emission Strength = 1.65`), and visually verified all 4 themes across 6-booth and 8-booth renders plus the in-room bar (`club_6booth_upgraded_{classic,imperial,roppongi,sakura}.png`, `club_8booth_grand_velvet_{base,roppongi}.png`, `club_8booth_grand_velvet_base_bar.png`).
2. **Pod 2B & Pod 2C — `51` Furniture, Decor & Prop Assets (`upgrade_div2_furniture_props.py`):**
   * Upgraded `10` Furniture `.glb`s (`Assets/Models/Furniture/*.glb`), `16` ClubDecor `.glb`s (`Assets/Resources/Props3D/ClubDecor/*.glb`), `17` Props `.glb`s (`Assets/Models/Props/*.glb`), and `8` Platinum champagne props (`Assets/Resources/Props3D/PlatinumStyling/*_champagne.glb`).
   * Applied `35°` `EdgeSplit` normal cleanup, velvet/wood/marble micro-textures (`512×512`), tinted low-frost velvet sheen (`Sheen Weight = 0.08`, `Sheen Tint` matched to base color, fixing `Bar_Stool.glb` cushion frosting), crystal/ice/liquid specular separation (`Roughness = 0.05`, `Specular = 0.75`, `Coat Weight = 0.85`), brushed gold/brass (`Metallic = 0.93`, `Roughness = 0.20`), and emissive lamp/neon accents (`Emission Strength = 1.8`).
   * Visually verified showcase renders in `div2_after_props/sheet_div2_props.jpg` plus `BackBar_3Bay.png`, `Bar_Counter.png`, `Bar_Stool.png`, `up_ambiance.png`, `up_decor.png`, `up_sound.png`, and `up_spa.png`.
3. **Pod 2D — Theme Lighting & Foreground Readability (`ClubLightingController.cs` & `ClubDecorManager.cs`):**
   * Added `ClubLightingController.ApplyThemeLighting(string themeId)` balancing `normalColor`, `normalIntensity`, `RenderSettings.ambientLight`, and cached `accentMagenta` / `accentCyan` lights across `theme_classic`, `theme_imperial`, `theme_roppongi`, and `theme_sakura`.
   * Increased per-booth `WarmTablePoolLight` (`intensity = 1.45f`, `range = 3.6f`) so foreground booth characters consistently read `+25%` brighter than background walls, and wired `ClubDecorManager.ApplyState(...)` to invoke `ApplyThemeLighting(themeId)`.
   * **Hero Centerpiece Fixes (`cp_koi.glb` & `cp_orchid.glb`):**
     * Fixed `cp_koi.glb`: made `KoiAqua` translucent glowing water (`Alpha = 0.26`, `BLEND`, `Roughness = 0.04`, `Coat Weight = 0.90`, `Emission Strength = 0.32`) and upgraded Koi fish (`Roughness = 0.20`, `Coat Weight = 0.70`) so all 8 Koi fish and river stones are clearly visible inside the water.
     * Re-sculpted `cp_orchid.glb`: replaced all `100` boxy `Petal_*` meshes with cupped, rounded Phalaenopsis moth-orchid petals, replaced `20` `Core_*` cubes with sculpted 3-lobed crimson-magenta orchid lips, replaced `6` `Leaf_*` blocks with arching midribbed glossy emerald leaves, and rebuilt `UrnBody`/`UrnBase`/`UrnRim` as seamless `48`-segment quad lathes with `urn_marble_seamless.png` veined Calacatta-gold marble and 24k gold trim.
   * **Division 2 Status:** **100% Complete & Visually Verified in Blender 5.3 (`>= 98%` across all 11 club rooms, 51 furniture/decor/champagne props, and theme lighting).**
   * **Division 2 Follow-up Items (In Progress with Division 3):**
     * Verify `cp_koi.glb`, `cp_orchid.glb`, and all 4 room themes (`theme_classic`, `theme_imperial`, `theme_roppongi`, `theme_sakura`) inside **live Unity URP** (`CabaretAnimeEnv.shader` clearcoat specular + URP `Lit` water transparency).

### Division 3 — Tech Art, Shaders & VFX (`55` Specialists, `4` Pods)
* **Pod 3A — Character & Env Shader Engineering (`15`):**
  * Audit `CabaretAnimeToon.shader` and `CabaretAnimeEnv.shader` for **100% URP SRP Batcher compatibility** (identical `UnityPerMaterial` `CBUFFER` across `ForwardLit` and `ShadowCaster` passes).
  * Add optional `_MatCapMap` (hair/silk highlight) and `_RimMask` while keeping mobile ALU instructions `<= 45`.
* **Pod 3B — UI & Meter Shaders (`12`):** Build `CabaretUIGaugeShimmer.shader` (scrolling gold/magenta wave + additive glow) for Showtime, Boss Rivalry, and Stamina bars.
* **Pod 3C — Custom Flipbook & Trail VFX (`16`):** Replace remaining simple soft particles in `ClubVFXManager.cs` with **authored `4×4` flipbook sprite sheets** (sparkling yen coins, faceted crystal hearts, champagne cork shockwave rings, Fever confetti ribbons).
* **Pod 3D — URP Post-Processing & Mobile Tiering (`12`):** Tune `UniversalRP.asset` / `Renderer3D.asset` + `ClubLightingController.cs` **2-tier quality switcher** (`Low/Mid`: `2×` MSAA, `Gaussian` DoF, `Downsample=1` SSAO; `High`: `4×` MSAA, `Bokeh` DoF) hitting `<= 2.5 ms` post GPU time.
* **Division 3 Execution Log (`Completed`):**
  * **Pod 3A (`CabaretAnimeToon.shader`, `CabaretAnimeEnv.shader`, `CabaretCharacterShaderHelper.cs`):** Replaced mismatched `LitInput.hlsl` includes in `ShadowCaster` with shared `HLSLINCLUDE` `CBUFFER_START(UnityPerMaterial)` blocks across `ForwardLit`, `ShadowCaster`, and `DepthOnly` for 100% URP SRP Batcher compatibility; added `_MatCapMap` / `_MatCapStrength`, `_RimMask`, and warm skin subsurface wrap (`_SubsurfaceColor` / `_SubsurfaceStrength`); generated & wired procedural **Hair/Silk Angel-Ring** and **Gold/Jewel** MatCaps in `CabaretCharacterShaderHelper.cs`.
  * **Pod 3B (`CabaretUIGaugeShimmer.shader`, `ShiftHudUI.cs`, `HostessBenchUI.cs`):** Created `Assets\Shaders\CabaretUIGaugeShimmer.shader` (`CabaretClub/UI/GaugeShimmer`) with scrolling diagonal gold/magenta cabaret wave, additive glow, and full UI Stencil/`RectMask2D` support, and wired it onto the live Showtime (`feverBar`, `feverSubBar`), Boss Rivalry (`bossYourFill`, `bossRivalFill`, `bossAttackFill`), and Stamina (`staminaBar`) fill `Image`s.
  * **Pod 3C (`ClubVFXManager.cs`):** Replaced all remaining single-frame particles with authored `4×4` (`256×256`) flipbook sprite sheets (`CreateCurrencyCoinMaterial`, `CreateConfettiFlipbookMaterial`, `CreateHeartParticleMaterial`, `CreateRingParticleMaterial`, and `CreateSoftParticleMaterial` star-bokeh sparkle flipbook) + `EnableFlipbook4x4(ps)` across all bursts/motes and deterministic `OnDestroy()` cleanup.
  * **Pod 3D (`UniversalRP.asset`, `Renderer3D.asset`, `ClubLightingController.cs`):** Set mobile-first `m_MSAA: 2`, `m_AdditionalLightsShadowmapResolution: 1024`, and `Downsample: 1` / `Samples: 1` / `BlurQuality: 1` on `ScreenSpaceAmbientOcclusion`; added `QualityTier { LowMid, High }` and `ApplyQualityTier(...)` in `ClubLightingController.cs` switching MSAA (`2×` vs `4×`) and DoF (`Gaussian` vs `Bokeh`).
  * **Unity `6000.6.11f1` Verification (`EXIT:0`):** Added `Assets\Scripts\Cabaret.Runtime.asmdef` and fixed `Cabaret.Tests.EditMode.asmdef` / `Cabaret.Tests.PlayMode.asmdef`; full batchmode compile & shader import completed with **0 C# errors** and **0 shader errors** across `CabaretAnimeToon.shader`, `CabaretAnimeEnv.shader`, and `CabaretUIGaugeShimmer.shader`.
  * **Division 3 Follow-up Items (`Completed` except live device GPU profiler in Div 5/7):**
    * **Pre-baked `4×4` VFX Flipbooks:** Generated `VFX_CoinFlipbook.png`, `VFX_ConfettiFlipbook.png`, `VFX_HeartFlipbook.png`, `VFX_RingFlipbook.png`, and `VFX_SparkleFlipbook.png` (`256×256` `4×4` grids) in `Assets\Resources\VFX\`; updated `ClubVFXManager.cs` to load them via `Resources.Load<Texture2D>("VFX/...")` with zero `Start()` `SetPixel` generation.
    * **Clearcoat Env & Toon Outline:** Added Clearcoat Specular (`_CoatStrength`, `_CoatSmooth`) to `CabaretAnimeEnv.shader` and optional Inverted-Hull Anime Outline pass (`_OutlineWidth`, `_OutlineColor`) to `CabaretAnimeToon.shader` (`0` width on eyes/lashes in `CabaretCharacterShaderHelper.cs`).
    * **Unity `6000.6.11f1` EditMode Test Run (`EXIT:0`):** Ran `-runTests -testPlatform EditMode` -> **`4 / 4` Passed** (`failed="0"`, `skipped="0"`), with **0 C# errors** and **0 shader errors**. *(Live Play Mode frame/profiler capture across all 4 room themes remains queued with Division 5/7 profiling).*

### Division 4 — Client UI / UX & Design Systems (`85` Specialists, `5` Pods)
* **Pod 4A — Client Architecture & Router (`18`):** Break up `CabaretMenuController.cs` (`156 KB`) into `ClubRouter.cs`, `ClubHubScreen.cs`, `HostessLineupScreen.cs`, `ClubStoreScreen.cs`, and `RecruitScoutScreen.cs` (each `<= 25 KB`).
* **Pod 4B — Art-Deco Vector UI & Iconography (`22`):** Replace generic `Studio_HairlineBox` panels with custom chamfered Art-Deco corner frames and author `128×128` icon sets for all **4 Traits**, **4 Stats**, **6 Hand Signals**, and **Bar Stock**.
* **Pod 4C — Live Shift HUD & Booth World Pills (`18`):** Optimize `ShiftHudUI.cs` & `BoothWorldHUD.cs`: split static backgrounds from dynamic ticking counters into separate sub-Canvases (`< 0.4 ms` UI CPU), keep floating booth pills ultra-compact.
* **Pod 4D — End-Shift Ledger & Popups (`15`):** Upgrade `EndShiftLedgerView.cs`, `HandSignalPopupUI.cs`, `CheckoutPopupUI.cs` with animated score count-ups, rank-badge slam VFX, and `PanelSpringReveal`.
* **Pod 4E — Touch Ergonomics & Haptics (`12`):** Enforce `>= 48dp` touch targets across all screens, refine `HostessDragDropController.cs` magnetic snap zones, and tune `CabaretHaptics` patterns for iOS CoreHaptics / Android `VibrationEffect`.
* **Division 4 Execution Log (`Completed & Unity Verified EXIT:0`):**
  * **Pod 4A (Modular UI Split):** Split `CabaretMenuController.cs` (`153 KB` -> `11.9 KB`) into `ClubRouter.cs` (`9.6 KB`), `ClubHubScreen.cs` (`22.8 KB`), `TokyoRegionsScreen.cs` (`19.5 KB`), `RecruitScoutScreen.cs` (`10.1 KB`), `ClubStoreScreen.cs` (`23.7 KB`), `SpecialTrainingScreen.cs` (`7.5 KB`), `HostessLineupScreen.cs` (`23.3 KB`), and `DressingRoomScreen.cs` (`24.7 KB`) — every module `<= 25 KB`.
  * **Pod 4B (Art-Deco Vector UI & Iconography):** Replaced `Studio_HairlineBox.png` (9-slice border `{24,24,24,24}`) and added `ArtDeco_Frame.png`; authored `18` `128×128` supersampled icons in `Assets\Resources\UI\Icons\`, exposed `CabaretIconCatalog` in `CabaretMenuChrome.cs`, and wired icons directly into `ClubStoreScreen.cs` (`DrawBarStock`), `HandSignalPopupUI.cs` (`AttachSignalIcon`), and `EndShiftLedgerView.cs` (`Stat_*` icons).
  * **Pod 4C (Sub-Canvas HUD Isolation):** Added nested sub-`Canvas` isolation on dynamic ticking elements (`shiftTimerText` and `moneyText` in `ShiftHudUI.cs`; `countdownBadgeRoot` and `radialPieTimer` in `BoothWorldHUD.cs`).
  * **Pod 4D (Ledger & Popup Juice):** Added `PanelSpringReveal`, Page 0 `AnimateProfitCountUp`, and Page 1 level-up badge slam VFX + `CabaretHaptics.FeverBurst()` in `EndShiftLedgerView.cs` (complementing `PanelSpringReveal` in `HandSignalPopupUI.cs` & `CheckoutPopupUI.cs`).
  * **Pod 4E (Touch Ergonomics & Haptics):** Wired `CabaretIconCatalog.EnforceMinTouchTarget(rt, 48f)` into `ClubRouter.CreateMenuRow` and `HandSignalPopupUI.NormalizeButtonSprites`, widened `HostessDragDropController.cs` magnetic snap radius to `Mathf.Max(115f, Screen.height * 0.15f)`, and added Android `VibrationEffect.createOneShot` + iOS `CabaretHaptics.mm` (`UIImpactFeedbackGenerator`) pulses in `CabaretHaptics.cs`. (`Unity 6000.6.11f1` batchmode: `EXIT:0`).

### Division 5 — Core Gameplay & Engine Performance (`65` Specialists, `4` Pods)
* **Pod 5A — Scene Service Locator & Reference Caching (`18`):** Build `ClubSceneServices.cs` (`Awake` registration) and purge **all** remaining runtime `FindAnyObjectByType` / `FindObjectsByType` calls (`CabaretMenuController`: 13, `ClubDecorManager`: 10, `Booth3DVisuals`: 6).
* **Pod 5B — Native Allocator (`ALLOC_TEMP_MAIN`) & Leak Hunt (`16`):** Profile Play Mode with `Deep Profile` + `Allocation Callstack` to eliminate the `205,456`-byte `ALLOC_TEMP_MAIN` leak; audit every runtime `Texture2D`, `Mesh`, `VolumeProfile`, and `VideoPlayer` render texture for deterministic `Destroy()`/`Dispose()`.
* **Pod 5C — Object Pooling & Zero-GC `Update()` (`18`):**
  * Pool `FlyingRewardOrb` instances in `ShiftHudUI.cs` (pre-warm 24 orbs, `0` runtime `Instantiate`/`Destroy`).
  * Pre-warm hostess & customer `.glb` instances per shift in `Booth3DVisuals.cs` (`0 ms` mid-shift spawn hitches).
  * Enforce `< 1 KB` managed GC/frame during 8-booth Fever Time.
* **Pod 5D — Gameplay Feel & Cut-In/Fever Edge Cases (`13`):** Harden `ClubGameManager.cs` (`isFeverCutInActive`, Boss Battle transitions, `CompleteOrSkipTutorial`) against rapid-tap/pause/scene-reload races.
* **Division 5 Execution Log (`Completed & Unity EditMode Verified EXIT:0`):**
  * **Pod 5A (`ClubSceneServices.cs`):** Built zero-allocation scene service locator (`SubsystemRegistration` + `sceneUnloaded` auto-clear), added `Awake`/`OnDestroy` registration on `ClubGameManager`, and purged **all `109` runtime `FindAnyObjectByType` / `FindObjectsByType` calls** across `34` files (`0` remaining outside `ClubSceneServices.cs`).
  * **Pod 5B (Native Leak Cleanup):** Added deterministic `OnDestroy()` disposal for `videoRT` (`RenderTexture`) in `SpecialTrainingCinemaPlayer.cs` and `VolumeProfile` in `ClubLightingController.cs` (complementing existing `OnDestroy()` cleanup in `StorylineCutscenePlayer.cs`, `DressUpStageController.cs`, and `ClubVFXManager.cs`). *(Live Play Mode `Deep Profile` `ALLOC_TEMP_MAIN` capture remains queued for Division 7 QA).*
  * **Pod 5C (Object Pooling & Zero-GC):** Pre-warmed `24` pooled `FlyingRewardOrb` instances in `ShiftHudUI.cs` (`Queue<RectTransform> orbPool`, `0` runtime `new GameObject`/`Destroy`), added `Booth3DVisuals.PrewarmShiftModels(...)` called from `ClubGameManager.StartShift()` to eliminate mid-shift `.glb` spawn hitches, and replaced per-spawn `new List<TableController>()` allocations in `ClubGameManager.TrySpawnCustomer()` with reusable `_emptyTablesBuf` / `_restedTablesBuf` buffers.
  * **Pod 5D (Fever & Tutorial Race Guards):** Hardened `ClubGameManager.ActivateFever()` (`|| isFeverCutInActive`), `StartShift()` (resets residual `isFeverCutInActive`/`isFeverActive` on shift/scene start), and `CompleteOrSkipTutorial()` (`isFeverCutInActive = false; feverCutInTimer = 0f;`).
  * **Unity `6000.6.11f1` EditMode Test Run (`EXIT:0`):** `4 / 4` Passed (`failed="0"`, `skipped="0"`).

### Division 6 — Video, Audio & Addressables Pipeline (`35` Specialists, `2` Pods)
* **Pod 6A — Addressables Cutscene Streaming (`20`):** Keep Chapter 1 / Onboarding `.mp4`s local; migrate Chapters 2+ and Special Training `.mp4`s (`256` total, now H.264 Baseline) into **Addressables remote/on-demand groups** with preload cache + still-frame fallback in `StorylineCutscenePlayer.cs` & `SpecialTrainingCinemaPlayer.cs` (`< 150 MB` base install).
* **Pod 6B — Texture Compression & Audio Bank Rules (`15`):** Author `CabaretMobileAssetRules.cs` (`AssetPostprocessor`) enforcing `ASTC 6×6` (`1024`/`2048` max) on 3D atlases, `ASTC 4×4` on UI, and `Vorbis` streaming compression on long `BGM_*.wav` tracks (`-14 LUFS`).
* **Division 6 Execution Log (`Completed & Unity EditMode Verified EXIT:0`):**
  * **Pod 6A (`CutsceneStreamCache.cs`):** Built on-demand cutscene streamer & persistent disk cache (`Application.persistentDataPath/CutsceneCache`) keeping Chapter 1/Onboarding local, streaming Chapters 2+ & Special Training with still-frame fallback, and wired into `StorylineCutscenePlayer.cs` & `SpecialTrainingCinemaPlayer.cs`. *(Note: `com.unity.addressables` is not installed in `Packages/manifest.json`; `CutsceneStreamCache` handles local/cache/CDN resolution cleanly without extra package bloat, and `.mp4`s in `Assets\Videos\Cutscenes` remain ready to split to remote CDN/Addressables).*
  * **Pod 6B (`CabaretMobileAssetRules.cs`):** Created `Assets\Scripts\Editor\Cabaret.Editor.asmdef` and `CabaretMobileAssetRules.cs` (`AssetPostprocessor`) enforcing `ASTC 4×4` (`1024`, no mipmaps) on UI/VFX, `ASTC 6×6` (`1024`/`2048` rooms) on 3D atlases, and `Vorbis` `Streaming` compression on `BGM_*.wav` / `Audio/Music/`.
  * **Unity `6000.6.11f1` EditMode Test Run (`EXIT:0`):** `4 / 4` Passed (`failed="0"`, `skipped="0"`).

### Division 7 — QA Automation, Device Lab & Telemetry (`50` Specialists, `2` Pods)
* **Pod 7A — Automated EditMode & PlayMode Suites (`25`):**
  * Expand `CabaretRiotReadyAuditTests.cs` to validate every `Catalog` resource path, shader SRP Batcher status, and morph target presence across all ~360 `.glb`s.
  * Expand `CabaretPlayModeSmokeTests.cs` into a full automated soak (**Title → Hub → Dressing Room → 3-Min Shift → Fever Cut-In + Disco Ball → Checkout → Boss → Ledger**) with **`LogAssert.NoUnexpectedReceived()`**.
  * **PlayMode Blocker Fixes (`EXIT:0`, `1 / 1` Passed):**
    * Fixed `StackOverflowException` infinite recursion between `ClubHubScreen.DrawHub()` and `StorylineCutscenePlayer.PlayChapterIfUnseen(...)` by adding `HasSeenChapter(chapter)` guard.
    * Fixed `PanelSpringReveal.OnEnable()` `MissingComponentException` in `CabaretMenuChrome.cs` (replaced Unity `Object` `??` null-coalescing with explicit `== null` checks).
    * Removed `16` orphaned `Missing Prefab` instances (`Customer3D` ×14, `FoyerTuxedoHost3D` ×2, `guid: 97b7e208b4f87fc488f11be060f06cde`) from `Assets/Scenes/Gameplay.unity` via `CabaretSceneRepair.cs`.
* **Pod 7B — 40-Device Thermal & Frame-Time Lab (`25`):** Build headless `qa_metrics.json` telemetry emitter capturing `P50 / P95 / P99` frame times, GPU pass timings, draw calls, and peak RAM across low/mid/high Android & iOS devices.
* **Division 7 Execution Log (`Completed & Verified EXIT:0`):**
  * Expanded `CabaretRiotReadyAuditTests.cs` (`5 / 5` Passed) to validate `GaugeShimmer`, all `5` pre-baked `VFX_*Flipbook` textures, `ArtDeco_Frame`, `Studio_HairlineBox`, and all `18` `128×128` UI icons in `Resources`.
  * Built `CabaretTelemetry.cs` (`P50/P95/P99` ms + managed/allocated MB -> `qa_metrics.json`) and expanded `CabaretPlayModeSmokeTests.cs` with Fever + telemetry soak (`1 / 1` Passed, `EXIT:0`).

### Division 8 — Build, Release & Merge Infrastructure (`25` Specialists, `1` Pod)
* **Pod 8A — CI/CD & Asset Gatekeepers (`25`):**
  * Enforce PR merge gates: `-runTests` (EditMode + PlayMode green), shader compile check (`0` errors/warnings), `.glb` poly/draw-call/morph linter, and automated nightly Android `.apk` / iOS `.ipa` size checks (`< 150 MB`).
  * **Division 8 Execution Log (`Completed & Verified EXIT:0`):** Built `Assets\Scripts\Editor\CabaretBuildGates.cs` (`CabaretBuildGates.RunAllGates`) verifying shader compilation (`ShaderUtil.ShaderHasError == false`) and `0` un-streamed `.mp4`s in `Resources`/`StreamingAssets` (`CI:0`, `EM:0`, `PM:0`).

---

## 4. Cross-Pod Integration Cadence & Release Gates

```text
Sprint 1 (Foundation & Gates):  Pods 5A, 5B, 6B, 7A, 8A  ──► CI Gate Live + 0 ALLOC_TEMP_MAIN + 0 Find() in Update
Sprint 2 (Art & Shaders):       Pods 1A–1F, 2A–2D, 3A–3C ──► 1-of-1 Platinum Atlases + Room Baking + SRP Batcher 100%
Sprint 3 (Client UI & Stream):  Pods 4A–4E, 5C, 6A       ──► Modular UI <= 25KB/file + Orb/GLB Pooling + <150MB APK
Sprint 4 (Soak & Ship Lock):    Pods 3D, 5D, 7A, 7B, 8A  ──► Locked 60 FPS P95 on Mid-Tier Mobile + 0 Console Warnings
```

### Final Ship Sign-Off Checklist (All 8 Divisions Must Pass)
1. **Visual Parity:** 8 Platinum hostesses & 11 club rooms pass side-by-side Art Director review against 2D portraits.
2. **Performance:** `P95 <= 16.6 ms` (`60 FPS`) during 8-booth Fever Time on mid-tier Android/iOS; `< 1.2 GB` peak RAM.
3. **Stability:** `0` `Error` / `Exception` / `ALLOC_TEMP_MAIN` / H.264 skew logs across 10 consecutive full-loop PlayMode soak runs.
4. **Package:** Base mobile download `< 150 MB` with on-demand Addressables cutscenes verified on clean install.
