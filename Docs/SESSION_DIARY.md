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

### 11:40 AM – 12:35 PM CST | Authentic *Yakuza 0* UI Overhaul & Interaction Fixes
- **Typography & Borders (`YakuzaUITheme.cs`):** Stripped heavy white panels and legacy fonts; built `YakuzaCleanSans_SDF` and `YakuzaFlareStat_SDF` (wide stat tags `TALK / PARTY / LOVE / SKILL`, gold gradient currency/titles, compact `168x88` booth bubbles, magenta hover/selected rows).
- **1-Tap Auto-Popup & HUD Polish:** Added `IPointerClickHandler` on `BoothWorldHUD` and instant pointer-down triggers on `BoothHudDragHandler` so Help/Trouble/Checkout booths open their menu on the very first click; fixed stuck camera lock after checkout, hid `Standby X / Y` while zoomed in, added the Olive-Gold Guest Preference Card, Outcome Toast Banners, and 2-tier Checkout flow (`Extend session?` 1-shot gamble + Tier-2 send-off).

### 12:40 PM – 1:40 PM CST | Fever Decoupling, Economics & End-of-Shift Ledger
- **Fever Decoupling & Styled Gauge:** Stopped Fever from overriding normal booth conversation animations; switched booths in Fever to swirling currency particle systems + golden Fever crest button, starburst halo, glint sweep, and slanted `FEVER TIME!!` slash banner.
- **Yakuza 0 Economics & Trouble Tuning:** Wired real cash deductions on gifts/apology gifts (`SpendShiftExpense` + expense categories), adjusted Trouble cooldown/cap behavior, and implemented instant dual-hostess booth rotation with pink hearts burst.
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
