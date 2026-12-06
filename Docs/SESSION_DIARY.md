# *King of Cabaret* — Development Diary & 70-Customer Build Architecture

> **Date:** December 3, 2026 (`10:59 AM – 7:05 PM CST`)  
> **Repository:** `C:\Users\erics\CabaretClubMobile` (`origin/main`)  
> **Key Commits:** `85fdb58` *(70-customer body/outfit overhaul, gameplay & visual polish, soft trouble audio)* + this changelog entry  

---

## Part I — How All 70 Customers Were Built

All 70 playable guest archetypes (`Cust_00.glb` through `Cust_69.glb`) and their matching portraits (`cust_01.png` through `cust_70.png`) were generated offline in **Blender** using Python pipelines (`build_40_textures.py`, `customer_specs.py`, `apply_4tier_specs.py`, `build_customer_batch.py`, `make_contact_sheets.py`), then wired into Unity's runtime spawner and booth visuals.

### 1. Base Rigs & 2-Template Architecture
Instead of rigging 70 skeletons from scratch, every customer derives from one of two VRM/GLB humanoid templates:
- **`SC` Base (`RawAssets/VRoid/Backup_AvatarSample_C.vrm`):** Used for streetwear, hoodies, bomber jackets, workwear, vests, aprons, biker leather, and casual builds (with `HairBack` trimmed when swapping hair/hats and `bare_hands` optionally grafting bare hand skin from the Businessman texture while painting over dark wrist cuff lines).
- **`BM` Base (`Assets/Models/Customers/Hero_Customer_Businessman.glb`):** Used for suits, blazers, polos, bartender vests, and formalwear.
- **Mesh Trimming (`trim_and_clean_meshes`):** Strips `Accessory_Tie` polygons when `no_tie=True`, strips baked `HairBack` skull/forehead polygons whenever custom 3D hair or hats are worn, and trims lower jacket/skirt flaps below `v < 0.36` / `v < 0.355` for short workwear/polo outfits.

### 2. Custom Texture Synthesis (`build_40_textures.py`)
Each customer (`c00_<Id>` .. `c69_<Id>`) receives an individualized PNG texture set (`tops.png`, `bottoms.png`, `shoes.png`, `tie.png`, `body.png`, `face.png`, `brow.png`, `iris.png`) painted over extracted base UVs using luminescence-preserving cloth-fold shading (`get_fold` + `paint_color`):
- **6 Skin Tone Presets:** `pale`, `fair_warm`, `tan_light`, `bronze`, `olive`, `ruddy`.
- **Detail Overlays:** Custom eyebrow & iris colors, procedural anime facial hair (`light_stubble`, `heavy_stubble`, `goatee`, `chin_beard`, `mustache`), optional facial scars (`scar=True`), age lines (`age=0..2`), and irezumi-inspired forearm sleeve art (`tattoos=True`).
- **Garment Styles:** Pinstripe suits, plain suits, velvet/designer blazers, high-vis construction vests, mechanic shirts, cook aprons, utility jumpsuits, varsity hoodies, sukajan bombers, flannel hoodies, and biker moto leather with customized `top_col`, `accent_col`, `inner_col`, `bot_col`, and `shoe_col`.

### 3. The 4-Tier Physique & 8-Variation Facial Sculpt System (`build_customer_batch.py` + `apply_4tier_specs.py`)
To eliminate uniform "clone" silhouettes while keeping sleeves, lapels, waistbands, and legs cleanly fitted, `sculpt_body_physique()` shifts EditBones horizontally for wider shoulders (`arm_shift`), projects torso/arm/leg vertices onto continuous bone-chain segments (`J_Bip_*_UpperArm -> LowerArm -> Hand` and `UpperLeg -> LowerLeg -> Foot`), applies smooth hermite (`_smoothstep`) envelopes with zero pinching at shoulders/elbows/hips/knees, and adds clothing clearance (`cloth_ease`) on `Tops`, `Bottoms`, and `Accessory_Tie`:

| Body Tier (Total: 70) | Variant (`build`) | Sh. Width (`sh_x`) | Chest (`ch_y`) | Arm / Forearm (`arm_r` / `forearm_r`) | Waist / Belly (`waist` / `belly`) | Thigh / Calf (`thigh` / `calf`) | Height Scale (`z_scale`) |
|---|---|---|---|---|---|---|---|
| **Tier 1: Meek** (10) | `meek_wiry` | `-0.04` | `-0.03` | `-0.04` / `-0.04` | `-0.05` / `0.000` | `-0.04` / `-0.04` | `0.99` |
| **Tier 1: Meek** | `meek_slim` | `0.00` | `0.00` | `0.00` / `0.00` | `0.00` / `0.000` | `0.00` / `0.00` | `1.00` |
| **Tier 2: Regular** (28) | `reg_trim` | `+0.12` | `+0.16` | `+0.18` / `+0.15` | `+0.08` / `+0.005` | `+0.18` / `+0.15` | `1.00` |
| **Tier 2: Regular** | `reg_broad` | `+0.18` | `+0.24` | `+0.25` / `+0.21` | `+0.15` / `+0.010` | `+0.24` / `+0.20` | `1.01` |
| **Tier 3: Super Strong** (15) | `strong_athlete` | `+0.30` | `+0.38` | `+0.40` / `+0.34` | `+0.06` / `+0.005` | `+0.32` / `+0.26` | `1.03` |
| **Tier 3: Super Strong** | `strong_brawler` | `+0.42` | `+0.52` | `+0.52` / `+0.44` | `+0.14` / `+0.012` | `+0.42` / `+0.34` | `1.04` |
| **Tier 4: Super Heavy Stocky** (17) | `heavy_paunch` | `+0.26` | `+0.44` | `+0.40` / `+0.34` | `+0.52` / `+0.068` | `+0.64` / `+0.54` | `0.90` |
| **Tier 4: Super Heavy Stocky** | `heavy_strongman` | `+0.44` | `+0.56` | `+0.56` / `+0.48` | `+0.48` / `+0.064` | `+0.70` / `+0.58` | `0.91` |

- **8 Facial Sculpts (`FACE_PARAMS` on `Face.Basis` shape key):** `youthful`, `average`, `sharp`, `broad`, `chubby`, `square_jaw`, `heavy_jaw`, and `gaunt` adjust `cheek_w`, `jaw_w`, `chin_len`, `chin_fwd`, and `brow_fwd` proportionally with `z_scale` (`head_stretch = 0.68 + 0.32 * z_scale`).

### 4. Hairstyles, Props & Unity Runtime Integration
- **Rigidly Bone-Bound 3D Props (`Assets/Resources/Props3D/Customers/`):**
  - 5 custom hairstyles (`Prop_Hair_CrewBuzz.glb`, `MessyPart`, `Pompadour`, `SlickBack`, `Spiky`), auto-tucked to `CrewBuzz` flattened (`0.88` crown scale) whenever wearing full headwear so hair never pokes through hats.
  - 7 headgear & neck props (`Prop_Cust_Bandana.glb`, `Beanie`, `Cap`, `HardHat`, `PeakedCap`, `GoldPin`, `NeckTowel`, `SilkScarf`) plus 3 shared eyewear props (`Prop_Glasses_Classic.glb`, `Round`, `VIPShades`) positioned dynamically relative to `head_stretch` and chest depth.
- **GLB Export & Automated Portrait Renders:** Each build exports `Assets/Resources/CustomerModels/Cust_00..69.glb` (preserving morphs + armature skin weights) and renders an EEVEE `384x384` headshot at `Assets/Resources/Portraits/Customers/cust_01..70.png` (plus 9 QA contact sheets verified visually before approval).
- **Runtime Loading:** `GameModels.cs` (`CustomerData.AllOccupations`, 70 archetypes across `Poor`, `Average`, `Wealthy`, `MegaRich`) maps directly to `Booth3DVisuals.SelectCustomerMoverForCustomer()`, which loads `Resources/CustomerModels/Cust_{archIdx:00}` lazily per booth and applies `CabaretCharacterShaderHelper.ApplyAnimeToonShader()`.

---

## Part II — Chronological Session Diary (Dec 3, 2026)

### 10:59 AM – 11:40 AM CST | Handover Baseline, Seating Rules & 3D Portrait Overhaul
- **Seating & Signal Rules:** Fixed booth gating so hostesses only sit after a customer is seated; restricted help hand signals to 1 per base session (`1–2` when extended based on time), standardized session durations, and weighted guest mood drops + signal timeout penalties cleanly.
- **Pure-Unity 3D Anime Portraits:** Added `CabaretPortraitStudioGenerator.cs` to purge legacy corrupted `.jpg` portraits and render crisp 3D VRoid bust portraits directly with `CabaretAnimeToon`.

### 11:40 AM – 12:35 PM CST | Authentic *Classic Cabaret* UI Overhaul & Interaction Fixes
- **Typography & Borders (`cabaretUITheme.cs`):** Stripped heavy white panels and legacy fonts; built `cabaretCleanSans_SDF` and `cabaretFlareStat_SDF` (wide stat tags `TALK / PARTY / LOVE / SKILL`, gold gradient currency/titles, compact `168x88` booth bubbles, magenta hover/selected rows).
- **1-Tap Auto-Popup & HUD Polish:** Added `IPointerClickHandler` on `BoothWorldHUD` and instant pointer-down triggers on `BoothHudDragHandler` so Help/Trouble/Checkout booths open their menu on the very first click; fixed stuck camera lock after checkout, hid `Standby X / Y` while zoomed in, added the Olive-Gold Guest Preference Card, Outcome Toast Banners, and 2-tier Checkout flow (`Extend session?` 1-shot gamble + Tier-2 send-off).

### 12:40 PM – 1:40 PM CST | Fever Decoupling, Economics & End-of-Shift Ledger
- **Fever Decoupling & Styled Gauge:** Stopped Fever from overriding normal booth conversation animations; switched booths in Fever to swirling currency particle systems + golden Fever crest button, starburst halo, glint sweep, and slanted `FEVER TIME!!` slash banner.
- **Classic Cabaret Economics & Trouble Tuning:** Wired real cash deductions on gifts/apology gifts (`SpendShiftExpense` + expense categories), adjusted Trouble cooldown/cap behavior, and implemented instant dual-hostess booth rotation with pink hearts burst.
- **Two-Page End-of-Shift Menu (`EndShiftLedgerView.cs`):** Built Page 0 (*Business Results*: Guests, Cover Charge, Food/Drink Sales, Girls' Gifts, Guest Gifts, Staff Costs, Club Rent, F&B Cost, Net Profit + optional Rival comparison) and Page 1 (*Stable Upgrades & Cast Sales*: ranked cast rows with `Lv.up!` badges and 5-bar stat growth profiles).

### 1:10 PM – 2:35 PM CST | Animation Exploration, Mixamo Removal & Prop Hosting
- **Mixamo Trial & Clean Removal:** Tested Mixamo-based walking/sitting clips against VRoid rigs, reviewed gameplay QA captures, judged the Mixamo skinning unnatural, removed Mixamo controllers cleanly, and backed up the clean pose baseline into `Archive/VrmPoseBaseline_20261203/`.
- **Refined Procedural Booth Life:** Kept walk-in guests tucked behind the right-hand mahogany/gold bannister before cleanly seating at booths; added held 3D props (`WhiskyGlass` attached to customer right hand + tabletop coaster hide/show, hostess wine flute & champagne pour sync, and wristwatch checks), fixed the outstretched arm pose, extended Help signal timer tolerance, and wired hover stats preview on the Standby bench.

### 2:35 PM – 6:25 PM CST | Expanding Customers from 20 -> 40 -> 70 Across 4 Body Tiers
- **40 -> 70 Occupation Roster (`GameModels.cs`):** Expanded guest archetypes to 70 distinct occupations (10 Starter `Poor`, 12 `Average`, 10 `Wealthy`, 8 `MegaRich`, plus 15 extra `Poor` and 15 extra `Average` regulars so lower/mid tiers dominate floor traffic dynamically by League vibe priorities).
- **Blender Prototype -> Full Pipeline (`Cust_00..69`):** Built and visually inspected the Construction Worker prototype (`construction_worker_preview.png`), diagnosed backward glasses & UV/hair bleed, fixed eyewear orientation (`rot_z = pi`) and `HairBack` trimming, then engineered the 4-tier physique & facial sculpt pipeline.
- **Anatomical Feedback Loops:** Iterated on arm-to-forearm tapering (`strong_brawler` / `strong_athlete`), added dedicated thigh & calf scaling for heavy tiers (`heavy_paunch` / `heavy_strongman`), made Super Heavy tiers shorter and stocky (`z_scale = 0.90 / 0.91`), verified nude base tiers (`render_nude_tiers.py`), and then refit every outfit, collar, tie, scarf, hair cap, and accessory to fit all 70 bodies cleanly across `preview_sheet_1..9.png`.

### 6:35 PM – 7:05 PM CST | Screenshot Fixes, Soft Trouble Siren & GitHub Sync
1. **Dignified Fever Spotlights (`ClubVFXManager.cs`, `ClubLightingController.cs`, `Cabaret3DSceneBuilder.cs`):** Replaced the 2 spinning opaque polygonal magenta/cyan cylinder rods with 3 ceiling-mounted sweeping cabaret Spotlights paired with smooth 48-segment gradient cones and a soft champagne-gold / amber-rose cosine breathing wash.
2. **Compact Menu Hand Signal (`CabaretVrmPoseDriver.cs`):** Tucked upper arms/elbows cleanly at the hostess's sides in `Hostess_Signal_Menu` so hands & wrists open the booklet menu rather than swinging elbows wide.
3. **Top-Right Booth Pixelation (`Renderer3D.asset`, `UniversalRP.asset`, `Cabaret3DSceneBuilder.cs`):** Eliminated blue-noise SSAO speckling (`Intensity: 3, Samples: 1 -> Intensity: 0.75, Samples: 2, BlurQuality: 2` Kawase blur), set native `m_RenderScale: 1`, refined shadow bias (`1.25 / 1.4`), staggered corner-booth `CurveWood / CurveBrass / CurveGlass` trim segments, and softened `ChandelierHazeHalo` alpha.
4. **Hard Shift Closing at `00:00` (`ClubGameManager.cs`, `ClubNPCMover.cs`, `Booth3DVisuals.cs`, `ShiftHudUI.cs`):** Cancelled Fever immediately at `00:00`, froze all spend/checkouts/extensions, locked click/drag popups, zoomed out cleanly, and had both hostesses and guests bow and leave (`BowAndLeaveClosing` for `2.15s`) before opening Business Results.
5. **Centered Non-Boss Business Results (`ClubGameManager.cs`, `EndShiftLedgerView.cs`, `RivalVsBarUI.cs`):** Fixed Unity-serialized empty `RivalLeagueData` falsely triggering the Boss/Rival split screen (`IsValidRival` check + `[NonSerialized]`), cleanly hiding the Boss card and centering `ClubLedgerCard` (`0.20..0.80` anchors).
6. **Softer Trouble-Only Audio (`SFX_Trouble_Alert_Soft.wav`, `ClubAudioEvents.cs`, `HandSignalPopupUI.cs`):** Generated a warm muted low-mid alert chime (`330 Hz -> 277 Hz -> 330 Hz`) triggered strictly for Trouble/Rowdy alerts and Trouble booth zoom-ins (leaving normal `"Help please!"` signals untouched).
7. **GitHub Push (`origin/main`):** Committed all models, portraits, scripts, scenes, audio, textures, and documentation (`85fdb58`), followed by adding this chronological diary (`Docs/SESSION_DIARY.md`).

---

## Part III — Chronological Session Diary (Dec 4, 2026)

### Morning – Midday CST | 3D Platinum Props, Club Upgrades, UI Polish & Portrait Pipeline
- **3D Styling & Club Decor Exports:**
  - Exported 136 `.glb` assets to `Assets/Resources/Props3D/PlatinumStyling/` covering all 8 Platinum hostesses (`{girl}_{default,velvet,sakura,sequin,champagne,pastel,crimson}`) and 10 modular accessories, verified via Blender export and 4×4 preview sheets.
  - Built and exported 12 `.glb` club assets to `Assets/Resources/Props3D/ClubDecor/` (`up_decor`, `up_ambiance`, `up_sound`, `up_spa`, `cp_champagne`, `cp_disco`, `cp_koi`, `cp_vip_statue`, `cp_chandelier`, `cp_orchid`, `booth_vip_bucket`, `booth_vip_crest`).
  - Updated `ClubDecorManager.cs` for mobile performance (`LightRenderMode.ForceVertex`, `LightShadows.None`, shared `MaterialPropertyBlock`, `ApplyPreview`, `GetPreviewFocusWorldPos`, `DecorPreviewRing`) and `Club3DCameraController.cs` (static overview + `SetMenuPreviewFocus`).
- **UI Alignment, Currency & Shortfall Messaging:**
  - Centered action/tab/back buttons in `CabaretMenuController.cs`, vertically centered slider rows in `SettingsMenuUI.cs`, fixed `Mathf.CeilToInt` cast in `CabaretMenuController.cs`, standardized `◆`/`DIA` labels to `Diamonds`, and added `"Need X more"` shortfall prompts across `CabaretMenuController.cs`, `StylingSuiteCatalog.cs`, `DevQADrawerUI.cs`, and `MidShiftRestockPopupUI.cs`.
- **Static Portrait Cache Fix (`PortraitCache.cs`):**
  - Added `Resources.LoadAll<Sprite>` fallback in `PortraitCache.cs` to handle `spriteMode: 2` `.meta` files so `hos_01`–`hos_08` resolve cleanly to `plat_01`–`plat_08`.

### 1:30 PM – 2:00 PM CST | Dressing Room Removal & Archiving
- **Removed Dressing Room / Styling Suite from Game:**
  - Initially renamed the room to **Accessory Room** without dress editing, then removed the Dressing Room feature from the game altogether per user request.
  - Archived `DressUp3DCameraController.cs`, `DressUp3DController.cs`, `HostessStylingOverlayUI.cs`, and `StylingItem3DSpinner.cs` (with `.meta` files) to `Archive/DressingRoom/`.
  - Removed `MakeoverPicker` / `MakeoverRoom` states and hub menu entry from `CabaretMenuController.cs`, `OpenDressUp()` and `dressUpCamera` references from `CabaretFullUIManager.cs`, `HostessStylingOverlayUI.Apply(...)` calls from `CabaretMenuChrome.cs` and `BoothWorldHUD.cs`, `OpenDressUp()` call from `HostessRosterPanelUI.cs`, and comment reference in `Training3DCameraController.cs` (while keeping `DressUp3DSlot` in `PlatinumWardrobeCatalog.cs` so existing data compiles cleanly).

### 1:35 PM – 2:24 PM CST | Headliner Portraits (`plat_01`–`plat_08`), Skin Matching & Yuzuki Cel-Shaded 3D Rebuild
- **Face-to-Body Skin Tone Fix (`render_all_8_plat_uniform.py`):**
  - Identified that `tmp_glam_v18_1..8.blend` had overly bright `BodySkin_*` color ramps (and mismatched tan/light tones on `plat_06` and `plat_08`).
  - Added per-girl `Face_00_SKIN` texture sampling (`sRGB -> linear`) and matched `plat_08`'s tinted face shader `(0.687, 0.421, 0.231)`, achieving pixel-accurate cheek/neck/chest continuity across all 8 portraits (e.g., Yuzuki `(244, 218, 189)` and Mirai `(215, 172, 131)`).
- **Smooth Quad-Loop Bodices (`build_headliner_smooth_portraits.py`):**
  - Replaced sawtooth triangle-deleted `extract_fitted_garment` edges with BVH-raycast quad-loop bodices (`build_smooth_bodice` + `Subsurf` + `Solidify`) for clean, smooth necklines.
- **Anime Reference Sheet & Quota Pause:**
  - Located existing anime archives (`Prototype/assets/portraits/h1.jpg`–`h8.jpg` and `platinum_8_anime_verified.png`).
  - Attempted to generate a clean accessory-free `master_anime_headliners.png` from `platinum_8_anime_verified.png` via `image-generator`, which hit `RESOURCE_EXHAUSTED` (HTTP 429, resetting ~3:40 PM CST).
- **One-by-One Blender Upgrade — #1 Yuzuki (`build_yuzuki_anime_3d.py`):**
  - Rebuilt `plat_01.png` (without tiara or choker) using 2-tone anime cel-shading (`make_cel_mat`) + inverted-hull `Solidify` ink outlines (`make_outline_mat`), an overlapping diagonal wrap-front sweetheart bodice with sculpted pleats, a visible pleated bronze-champagne waist sash outside the bodice radius, flared pleated A-line skirt, tapered flat-ribbon wavy hair strands, and amber-gold tinted eyes.
  - **Next Up (after ~3:40 PM CST reset):** Generate the clean accessory-free `master_anime_headliners.png` once `image-generator` is back online, then continue one-by-one from `plat_02` (Sakura) through `plat_08` (Mirai).

### Evening – 8:06 PM CST | All 8 Headliner Hostess 3D Models (Blender 5.3 -> GitHub)
- **Full 8-Character 3D Roster (`RawAssets/HeadlinerHostesses3D/`):** Built and visually verified all 8 headliner hostesses one-by-one in Blender 5.3 off `RawAssets/VRoid/Backup_AvatarSample_A.vrm` using `scripts/hostess_aaa_common.py`, exporting rigged `.blend` + `.glb` assets and 5-angle `AgX` studio renders (`cabaret_front`, `cabaret_face_closeup`, `cabaret_bodice_closeup`, `cabaret_34`, `cabaret_back`) for each character:
  1. **Yuzuki (`Hostess01_Yuzuki`):** `CH_Hostess01_Yuzuki.blend` / `.glb` (`27,620` tris)
  2. **Sakura (`Hostess02_Sakura`):** `CH_Hostess02_Sakura_v5.blend` / `.glb` (`24,490` tris)
  3. **Hinata (`Hostess03_Hinata`):** `CH_Hostess03_Hinata.blend` / `.glb` (`32,962` tris)
  4. **Reiko (`Hostess04_Reiko`):** `CH_Hostess04_Reiko.blend` / `.glb` (`32,431` tris)
  5. **Koharu (`Hostess05_Koharu`):** `CH_Hostess05_Koharu.blend` / `.glb` (`31,346` tris)
  6. **Chika (`Hostess06_Chika`):** `CH_Hostess06_Chika.blend` / `.glb` (`22,070` tris)
  7. **Kanae (`Hostess07_Kanae`):** `CH_Hostess07_Kanae.blend` / `.glb` (`24,414` tris)
  8. **Mirai (`Hostess08_Mirai`):** `CH_Hostess08_Mirai.blend` / `.glb` (`20,876` tris — hot-pink strapless bodycon mini dress, bronze-tan skin, platinum-silver collarbone bob with blunt bangs, icy-blue eyes, silver ankle-strap pumps; fur boa and neck scarf removed per user direction for a clean silhouette)
- **GitHub Sync (`origin/main`):** Saved all 88 final production files (`.blend`, `.glb`, build scripts, and renders) into `RawAssets/HeadlinerHostesses3D/`, committed (`5524e2d`), and pushed to `https://github.com/thinkforwardgifts/cabaretclubmobile.git`.

---

## Part IV — Legacy Archive & Cleanup (Dec 4–5, 2026)

### Pre-Cleanup Snapshot (`archive-12-4`)
- Tagged commit `2d6fd07` on `origin/main` as **`archive-12-4`** before removing any legacy files, preserving the full pre-cleanup project state in Git history.

### Legacy Removal: Groups 1, 2 & 4
1. **Group 1 — Dead / Unreferenced Scripts (Archived to `Archive/LegacyScripts/`):**
   - Moved `FirstShiftTutorial.cs`, `TableUI.cs`, `WorldButton3D.cs`, and `SpecialTrainingManager.cs` (with `.meta` files) out of `Assets/Scripts/`.
   - Removed unused fields/wiring from `CabaretFullUIManager.cs`, `BoothWorldHUD.cs`, `TitleScreenUI.cs`, and `Cabaret3DSceneBuilder.cs` (including the unused `Create3DPlaque` helper).
2. **Group 2 — Legacy Dress-Up / Styling System (Archived to `Archive/DressingRoom/` & `Archive/PlatinumWardrobe/Portraits/`):**
   - Moved `StylingSuiteCatalog.cs` and `StylingSuite3DApplier.cs` (with `.meta` files) to `Archive/DressingRoom/`.
   - Removed `StylingSuiteCatalog` preview calls from `CabaretMenuChrome.cs` and `StylingSuite3DApplier.ClearInShiftStyling` calls from `Booth3DVisuals.cs`.
   - Moved 80 `plat_*_sty_*` / `plat_*_ov_sty_*` portrait overlay PNGs (+ 80 `.meta` files) from `Assets/Resources/Portraits/` to `Archive/PlatinumWardrobe/Portraits/`.
3. **Group 4 — Duplicate 3D Hostess Models (Archived to `Archive/LegacyHostessBases/Models_Hostesses_20261204/`):**
   - Moved the 16 duplicate/older `Hostess_Arch_01..08.glb` & `Hostess_Plat_01..08.glb` files (+ `.meta` files, 32 files total) out of `Assets/Models/Hostesses/`, keeping `Assets/Resources/HostessModels/` as the single runtime source.
   - Retained `Hero_Hostess_Sakura.glb` in `Assets/Models/Hostesses/` because `Gameplay.unity` and `TitleScreen.unity` still serialize `Hostess3D_h*` prefab instances against its sub-asset `fileID`s.
   - Updated `CabaretAnimatorSetup.cs` and `CabaretPortraitStudioGenerator.cs` to reference `Assets/Resources/HostessModels/Hostess_Plat_01.glb`.
- **Retained:** Group 3 monetization/tier stubs (`AdAndIapManager.cs`, `ClubTierConfig.cs`) remain in place for now.

---

## Part V — Chronological Session Diary (Dec 5, 2026 | `12/5 v2`)

### 3D Roster Uniformity, 40 Non-Platinum Portraits & Runtime Skin Sync
- **Uniform 3D Skin, Hair & Accessories (`#1–#40`):**
  - Fixed Blender shader issues across all 40 non-platinum hostesses (`Face_00_SKIN` using `EMISSION` instead of `Principled BSDF`, `ClassicBlackToon` ColorRamp stop stuck at blue-slate, `FlashyPlatToon` typo `TwinPlatToon`, and per-archetype `FACE_LIN_MAP` for `f_01..f_08`), plus `#36` inner hair cap, `#37` fair skin, and `#40` glasses.
  - Updated Unity runtime scripts (`RecruitRosterCatalog.cs`, `ClubNPCMover.cs`, `Booth3DVisuals.cs`) to apply `fixedSkinColor` to both `bodyskin` and `face_00_skin` for the 14 tanned/dark recruits, and updated `#23 Mei-Ling` to a crimson-red tailored sheath (`new Color(0.58f, 0.08f, 0.14f)`).
- **All 40 Non-Platinum 2D Portraits (`arch_h01`–`arch_h40`):**
  - Updated `#2`, `#3`, `#4`, `#5` (glasses removed on `#2`/`#4`/`#5`, platinum hair on `#3`), `#23` (crimson dress), restored `#29` black dress, applied uniform Bronze/Silver/Gold tier backgrounds matching `RecruitTier`, and centered all 40 (`512x512`) in `Assets/Resources/Portraits/` and `Assets/Resources/Portraits/Hostesses/`.
- **Platinum Headliner Portraits (`h1`–`h8`):**
  - Placed all 8 headliner portraits on a uniform `#923086` Platinum background in `Assets/Resources/Portraits/` and `Assets/Resources/Portraits/Headliners/` (left separate to finish individual centering/hair/ponytail fixes on 12/6).

### VOICEVOX Japanese Voiceover Pipeline (97 Cutscenes + 288 Dates) & 4-Table Starter Update
- **Local VOICEVOX (`0.26.3`, CPU) Setup:**
  - Installed `HiroshibaKazuyuki.VOICEVOX.CPU` and ran the local headless engine on `127.0.0.1:50021` for all Japanese dubbing (replacing `GoogleTranslator`/`MyMemoryTranslator`).
- **97 Storyline Cutscenes Dubbed (`Assets/Audio/Voices/Cutscenes/`):**
  - Re-dubbed all 97 cutscene clips with **Renji** (`青山龍星 しっとり`, id `84`), Narrator (id `13`), 10 distinct Bosses, and 8 feminine Headliner voices (`Yuzuki=15`, `Sakura=80`, `Hinata=8`, `Reiko=17`, `Koharu=0`, `Chika=102`, `Kanae=14`, `Mirai=10`).
  - Updated Chapter 1 `"3 booths"` -> `"4 tables"` (`"Four tables is plenty. Let's open tonight."`) in `storyline.md`, `Assets/Resources/Data/storyline_dialogue.json` (`C01_S08_L2.mp3`), and re-dubbed `C01_S08_L2.mp3`.
- **288 Headliner Date Clips Dubbed (`Assets/Audio/Voices/Dates/`):**
  - Saved natural Japanese `jaText` for all 288 Date lines into `Assets/Resources/Data/headliner_dates_dialogue.json` and synthesized all 288 `.mp3` clips (`D01_B1.mp3` – `D24` clips) via VOICEVOX.
  - Updated `storyline.md`, `headliner_dates.md` (exact VOICEVOX speaker IDs & speed scales), and `club_expansion_and_decor_plan.md` (`Tier 1 = 4 Booths`, `4 -> 6 -> 8` max).
- **GitHub Save (`12/5 v2`):**
  - Committed and pushed `main` (`0a73dd6`) to `https://github.com/thinkforwardgifts/cabaretclubmobile.git`, and logged the **12/6 To-Do List** (Headliner `h1–h8` portrait sprites, Club Expansion implementation, and updating C# + starter layout for 4 tables instead of 3).

