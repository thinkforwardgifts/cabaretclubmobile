# King of Cabaret — Club Expansion, Universal Add-Ons & Mobile Layout Spec

> **Core Animation & Geometry Rule:** All `Booth3D_*` units (`VelvetSofa3D` prefabs, seat anchors, colliders, and character animation rigs) stay **100% forward-facing and untouched** across every tier so zero sitting, pouring, or walking animations break.

---

## 1. Club Expansion Tiers (`4 → 6 → 8` Booths Max)

| Tier | Booth Count | Unity Grid Layout | Visual Vibe | Clean Base | Clean + All 6 Add-Ons (Master) |
| :--- | :---: | :--- | :--- | :--- | :--- |
| **Tier 1** | **4 Booths** | `2 × 2` (`2` front + `2` back) | Faded Retro Lounge (dated damask wallpaper, dim sconces, scuffed wood) | [3-Booth Base Ref](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/club_mockup_3booths_fwd_1796502063858.jpg) | [3-Booth Master Ref](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/clean_3booths_alladdons_1796505239306.jpg) |
| **Tier 2** | **6 Booths** | `3 × 2` (`2` curved left + `2×2` rectangular, back row `+0.16m`, shifted forward/right to uncover bar & close entrance gap) | Restored Classic Lounge (dark walnut wainscoting, cream/gold diamond walls, backlit bar, micro-props) | [6-Booth Base (No Upgrades)](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_velvet_crimson_6booths_base_v1_1796573044450.jpg) | [6-Booth Master (All 6 Add-Ons)](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_velvet_crimson_6booths_clean_v1_1796572784564.jpg) |
| **Tier 3 (Max)** | **8 Booths** | `4 × 2` (`cols 0..3 × rows 0..1`, tightened X-spacing to fit 1 screen) | Club Velvet / Grand Lounge (polished mahogany, brass trim rails, backlit marble bar, spotlight stage) | [8-Booth Base](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/club_mockup_8booths_fwd_1796502072175.jpg) | [8-Booth Master](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/clean_8booths_alladdons_1796505239496.jpg) |

---

## 2. Universal 6-Slot Add-On System (Purchased with **Yen** — Works on ALL Layouts)

Every add-on is anchored to a **fixed, non-overlapping slot** present in `4`, `6`, and `8` booths. Players can grind Level 1 and unlock all 6 items on the 4-booth starter, and keep them equipped as the club expands.

| Slot | Universal Anchor Zone | Purchasable Item | Gameplay Perk | Notes |
| :---: | :--- | :--- | :--- | :--- |
| **1** | **Overhead Center Hook** *(open atrium)* | **Grand Diamond Disco Orb** | `+3%` Showtime Charge | Hangs overhead; zero floor footprint, clear of the room below. |
| **2** | **Overhead Ceiling Fixtures** *(replaces base lamps)* | **Rose Crystal Chandelier** | `+4%` Slower Mood Decay | Upgrades existing ceiling fixtures so it never crowds the ceiling. |
| **3** | **Existing Bar Counter Front** | **Illuminated Koi Aquarium Bar** | `+3%` Slower Stamina Drain | Upgrades the **existing bar** with a glowing blue koi-aquarium front tank (no 2nd floor bar needed). |
| **4** | **Back-Left Round Stage Slot** | **Stage Piano** | Live Lounge Atmosphere / Tip Bonus | Grand piano & bench on a round dark-wood stage podium in the back-left corner (replaces the white display cabinet; upright piano in Tier 1). |
| **5** | **Bar-Side Pedestal** *(back-left beside bar)* | **Crystal Champagne Tower** | `+2%` Guest Spend | Dedicated back-wall pedestal clear of all booth rows and hostess paths. |
| **6** | **Right-Side Alcove Pedestal** *(back-right)* | **Imperial Orchid Display** | `+4%` Guest Spend | Tall illuminated floral urn in the right alcove—completely clear of booths. |

*(Optional Wall Crest: **Golden Crown Emblem** can mount above the back-center stage/balcony header.)*

---

## 3. Diamond Room Themes (`ClubDecorCatalog.Themes` — Purchased with **Diamonds**)

Room themes apply **on top of any tier (`3 / 6 / 8`)** and **any equipped add-ons**, re-skinning the carpet tint, wall accent lighting, and mood glow:
1. **Velvet Crimson** *(Free / Default)* — Classic warm amber & deep crimson cabaret.
   - `3`: [wider_3booth_cabaret_v3_1796510954897.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/wider_3booth_cabaret_v3_1796510954897.jpg) · `6`: [cabaret_velvet_crimson_6booths_clean_v1_1796572784564.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_velvet_crimson_6booths_clean_v1_1796572784564.jpg) · `8`: [clean_8booths_alladdons_1796505239496.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/clean_8booths_alladdons_1796505239496.jpg)
2. **Imperial Gold Lounge** *(`250` ◆)* — `+15%` Guest Spend · Warm gold carpet & gilded chandelier glow.
   - `3`: [imperial_gold_lounge_3booths_cozy_1796511064848.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/imperial_gold_lounge_3booths_cozy_1796511064848.jpg) · `6`: [cabaret_imperial_gold_lounge_6booths_v1_1796573043202.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_imperial_gold_lounge_6booths_v1_1796573043202.jpg) · `8`: [imperial_gold_lounge_8booths_1796509328948.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/imperial_gold_lounge_8booths_1796509328948.jpg)
3. **Neon Roppongi Cyber** *(`350` ◆)* — `+20%` Champagne Showtime Charge · Electric blue/magenta neon trim & club lighting.
   - `3`: [neon_roppongi_cyber_3booths_cozy_1796511044121.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/neon_roppongi_cyber_3booths_cozy_1796511044121.jpg) · `6`: [cabaret_neon_roppongi_cyber_6booths_v1_1796573051154.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_neon_roppongi_cyber_6booths_v1_1796573051154.jpg) · `8`: [neon_roppongi_cyber_8booths_1796509331012.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/neon_roppongi_cyber_8booths_1796509331012.jpg)
4. **Kyoto Sakura Blossom** *(`450` ◆)* — `+15%` Region Fans & `+15%` Slower Mood Decay · Soft sakura-pink carpet & warm blossom lighting.
   - `3`: [kyoto_sakura_blossom_3booths_cozy_1796511029809.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/kyoto_sakura_blossom_3booths_cozy_1796511029809.jpg) · `6`: [cabaret_kyoto_sakura_blossom_6booths_v1_1796573042903.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_kyoto_sakura_blossom_6booths_v1_1796573042903.jpg) · `8`: [cabaret_kyoto_sakura_blossom_8booths_1796509331221.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_kyoto_sakura_blossom_8booths_1796509331221.jpg)

---

## 4. Landscape Mobile Phone Gameplay HUD & Unity Implementation

> **Exact Reference Screenshots:** [media_1796504639059_85e95db0.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/.user_uploaded/media_1796504639059_85e95db0.jpg) · **Locked 8-Booth Normal Shift:** [phone_locked_8booths_v4_1796508040396.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/phone_locked_8booths_v4_1796508040396.jpg) · **Locked 8-Booth Boss Battle (Single-Row Top HUD):** [phone_locked_8booths_boss_singlerow.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/phone_locked_8booths_boss_singlerow.jpg)

1. **Fixed Bottom-Left / Center HUD Anchors:**
   - **Far Left:** **Slim Standby Bench** (`Standby X/8`, compact `1-column ScrollRect` in `HostessBenchUI.cs`).
   - **Bottom-Left-Center (Female Host HUD):** `Name Lv.X`, Portrait + Rank Badge, 5 colored stat bars (`HP`, `BANTER`, `ENERGY`, `ROMANCE`, `SERVICE`), and bottom trait match strip (`Bold / Elegant / Sweet / Playful`).
   - **Bottom-Center (Guest & News HUD):** **Guest Detail Card** (`Wants... / Short session / Prefers... / Table No. / Mood / ¥`) directly above the **News / Event Log**.
2. **Top HUD Bar (`ShiftHudUI.cs` + `RivalVsBarUI.cs` — Frees Up Bottom-Right Floor Space):**
   - **Top-Left:** Compact `Standby X/8` header sized to fit neatly over the narrow 1-column Standby Bench.
   - **Top-Center (Single Horizontal Row — Not Stacked):** Compact timer pill (`00:55`) placed **to the left of** the **Rival VS / Goal Bar** (*Boss Battles only*) on the same top row so nothing dips down over the stage.
   - **Top-Right:** **Compact Yen Pill (`¥420,000`)**, **Dual SHOWTIME Bar** (**Top Bar:** Showtime Duration Left · **Bottom Bar:** Charge Up `2  4  MAX` without dashes + `SHOWTIME` button), and **Settings** gear button.
3. **8-Booth `4 × 2` Spacing (`Cabaret3DSceneBuilder.cs`):**
   - Tighten X-spacing on `cols 0..3` slightly so all 8 booths fit on one landscape screen without horizontal panning, with clean room below the front row for the Female Host HUD & Guest Detail/News Log.
4. **Showtime VFX (`ClubVFXManager.cs`) & Booth HUDs (`BoothWorldHUD.cs`):**
   - Standard ceiling `feverBeamPivots` + `FeverConfettiVFX` fit cleanly over the `4 × 2` room; compact dual-box `[Booth # | Portrait | Mood]` pills across all `3 / 6 / 8` booths.
   - Connect `3 → 6 → 8` tier unlocks, **6 Universal Yen Add-Ons**, and **4 Diamond Room Themes** in `ClubOfficeScreen.cs` & `ClubDecorManager.cs`.

---

## 5. Exact Unity Rendering & Mechanics Blueprint (`3 / 6 / 8` Booths)

### A. Camera & Zero-Breakage Booth Grid (`Cabaret3DSceneBuilder.cs`)
- **Camera:** `Main Camera` (`FOV 45°`, `Rotation (42°, 0°, 0°)`), centered cleanly (`x = 0`, `y ≈ 11–12`, `z ≈ -10.5..-11.5`) so all active booths (`4`, `6`, or `8`) fit on one landscape screen with a clean bottom margin for the **Female Host HUD** & **Guest Detail / News Log**—no horizontal panning needed.
- **Booth Orientation & Animations:** Every `Booth3D_*` (`VelvetSofa3D` prefab + `BoxCollider` + `TableController` + `Booth3DClickHandler`) remains **100% untouched** (`SeatedPartnerFacingRot = 180° ± 28°` in `ClubNPCMover.cs`, local `entryPocket` hostess step-in, and East foyer customer walk behind `RowDividerWood`).
- **Per-Tier Active Booths & Room Shell:**
  - **Tier 1 — 4 Booths (Faded Retro Lounge):** `4` active `Booth3D_*` slots (`2 × 2`: `2` front + `2` raised back) in the **cozy starter room**: **upright piano** tucked beside the back-left booth (NO grand piano spotlight stage yet), **champagne tower** back-center, **cozy bar** back-right, dome pendant light, faded burgundy damask walls, worn wood floor, and dim amber sconces. Add-ons scale down cozily on Tier 1 and blossom into the full spotlight grand-piano stage + Koi bar in Tiers 2 & 3 (`6` & `8`).
  - **Tier 2 — 6 Booths (Restored Classic Lounge):** `6` active `Booth3D_*` slots (`3 × 2` grid: `cols 0..2`, `row 0` elevated `+0.16m` at `z = 2.35f`, `row 1` at `z = -1.85f`), dark walnut wainscoting, charcoal damask walls, herringbone floor, backlit bar, velvet-curtained doorway.
  - **Tier 3 — 8 Booths Max (Club Velvet):** All `8` `Booth3D_*` slots active (`4 × 2` grid: `mainColsX = { -6.75f, -2.25f, 2.25f, 6.75f }`, tightened slightly if needed so all 4 columns frame cleanly), polished mahogany walls, brass booth rails, Tiffany pendant lamps, marble bar, spotlight stage.

### B. Universal 6-Slot Add-On Anchors (`ClubDecorManager.cs`)
- **Overhead Center (`x = 0, y = 3.85, z = 0.15`):** `Grand Diamond Disco Orb`
- **Overhead Ceiling Fixtures:** `Rose Crystal Chandelier` (upgrades default ceiling fixtures)
- **Existing Bar Front (`z ≈ 4.35`, back-left):** `Illuminated Koi Aquarium Bar` (glowing cyan koi-tank front panel built into the bar counter)
- **Back-Center Stage (`x = 0, z ≈ 4.35`):** `Stage Piano`
- **Bar-Side Pedestal (back-left beside bar):** `Crystal Champagne Tower`
- **Right-Side Alcove Pedestal (back-right):** `Imperial Orchid Display`

### C. Preserved Showtime Pulse & VFX Mechanics (`ShiftHudUI.cs` + `ClubVFXManager.cs`)
- **UI Pulse & Glint (`ShiftHudUI.cs`):** Keep `feverBarGlintRt` (`FeverBarGlint` sweeping across the fill), `feverBtnGlintRt` (button sheen), `feverBurstHaloImg` / `feverBurstHaloRt` (expanding ready/active halo around the `SHOWTIME` button), `feverEdgeTopImg` / `feverEdgeBotImg` (`EnsureFeverEdgeGlow()` screen-edge glow), and `feverSlashBanner` / `feverActiveBanner`.
- **Dual Bar Labels:** Top bar = **Showtime Duration Left** (`feverBar`); bottom bar = **Charge Up** (`feverSubBar`) with clean **`2  4  MAX`** ticks (no dashes).
- **3D Room VFX (`ClubVFXManager.cs`):** Keep `feverBeamPivots` (`DignifiedFeverSpotCone` spotlights), `FeverConfettiVFX`, and `feverGoldOrbs` sweeping over the `4 × 2` floor.

### D. Exact Qualitative HUD & 32-State Animation Verification
1. **Showtime & Top HUD Qualitative Details (`ShiftHudUI.cs`):**
   - `feverBar`: `TierTick1` (`0.333f`), `TierTick2` (`0.666f`), `RectMask2D`, sweeping `FeverBarGlint` `(1f, 0.98f, 0.84f, 0.65f)`.
   - `FeverMagentaSubBar` (`feverSubBar`): `UI/Studio_GaugeTrack` + `UI/Studio_GaugeFill`, 3 segments (`2  4  MAX`), paired with `-4°` slanted `FeverLvBadge` (`UI/Cabaret_AlertPill`, `(0.18f, 0.17f, 0.24f, 0.96f)`).
   - **HUD Relocation Note:** `ShiftHudUI.cs` lines `242–318` currently anchor `feverBar`, `FeverLvBadge`, and `FeverMagentaSubBar` down at `y = -8.81..-8.01` (bottom-right). When we implement in Unity, moving those anchors into the **Top-Right HUD** (and removing `"Time Left"` text on the compact clock pill, keeping `Standby X/8` over the left column, and keeping **Female Host HUD** + **Guest Detail & News Log** at bottom-left/center) preserves 100% of the sprites, glint, halo, and edge-glow mechanics.
   - **Female Host HUD (`HostessBenchUI.cs`):** 5 bars (`HP`, `BANTER`, `ENERGY`, `ROMANCE`, `SERVICE`) + bottom compatibility strip (`Bold`, `Elegant`, `Sweet`, `Playful` with `★ / ● / ◆ / ×` & Match Rings).
2. **Full 32-State Animation Compatibility (`CabaretVrmPoseDriver.cs`):**
   - All `32` `CabaretAnimStateName` states (`Idle_Stand`, `Idle_Seated`, `Walk_Approach`, `Walk_Hostess`, `Conversation_Talk`, `Conversation_Listen`, `Customer_Drink`, `Hostess_Attend_Pour`, `Hostess_Attend_Toast`, `Customer_Happy_Turn`, `Customer_Unhappy_TurnAway`, `Customer_Troublemaker_Agitated`, `Customer_Troublemaker_TableSlam`, `Hostess_Recoil_Rowdy`, `Hostess_Signal_GuestGlass/LadysGlass/Ice/Ashtray/Menu/Towel/GeneralAssist`, `Hostess_Bow_StepBack`, `Hostess_Checkout_Polite`, `Hostess_Distressed_CoverFace`, `Hostess_Trouble_DefensiveStand`, `Customer_Trouble_ConfrontStand`, `Customer_Wait_Impatient`, `React_Positive`, `React_Negative`, `Customer_Wave_Attention`, `Fever_Cheer`, `Customer_Toast`) drive local VRM bone chains + face blendshapes (`_wBlink`, `_wJoy`, `_wFun`, `_wAngry`, `_wSorrow`, `_wSurprised`, `_wMouthA/I/O`) with `vrmFacingOffsetYaw = 180f` and `seatedHipDrop` (`-0.38f` hostess / `-0.48f` customer).
   - Because every booth in `3`, `6`, and `8` remains **forward-facing (`180°`)** on the exact `VelvetSofa3D` prefab, **all 32 animation states fit and work identically with zero changes**.

---

## 6. Phased Rollout Roadmap *(One Layout at a Time)* & Studio Methodology

### Execution Order *(Approve Each Screenshot Before Advancing)*
1. **Step 1 — Existing `v12-05` 6-Booth HUD *(Done & Verified in `qa_6booth_hud_boss.png`)*:**
   - Locked rounded Top Bar (`Standby X / 8`, `00:55` clock, Boss VS Bar with centered 2D anime Renji & Boss sprites, `[ ¥ ] 420,000`, Settings Gear `⚙`, Top-Right Dual `SHOWTIME` with spaced `2  4  MAX`).
2. **Step 6A — Subtle "Little Things" & Clean 6 Add-Ons on Existing 6-Booth:**
   - Keep `v12-05` 6-Booth lighting, walls, Tiffany orbs, and booth geometry intact; add ONLY the lacquer Oshibori tray, warm frosted Votive Candle, Curved-Corner Velvet Throw Pillows, Bar Shakers/Tins/Glassware Racks, and non-overlapping 6 Yen Add-Ons (`cp_disco`, `cp_chandelier`, `cp_koi` in bar front, `cp_piano`, `cp_champagne`, `cp_orchid`). Capture & approve Unity screenshot.
3. **Step 6B — Live 3D Preview Shop (`ClubOfficeScreen.cs`) on 6-Booth:**
   - Wire `[Club Tier 3/6/8] | [6 Add-Ons (¥)] | [4 Room Themes (◆)]` so scrolling previews live on the 3D floor and commits only on **Buy & Equip / Equip**.
4. **Step 2 — `8`-Booth (`4 × 2`) Expansion:**
   - Expand cleanly to all `Booth3D_1..8` (`mainColsX` tuned for 1 screen, East foyer pushed clear of `Booth 4` & `Booth 8`). Capture & approve Unity screenshot.
5. **Step 3 — `4`-Booth Cozy Starter (`Tier 1`) & All 4 Diamond Themes:**
   - Build cozy upright-piano Tier 1 (`4` booths, `2 × 2`) + apply all 4 Diamond Themes (`Velvet Crimson`, `Imperial Gold Lounge`, `Neon Roppongi Cyber`, `Kyoto Sakura Blossom`) cleanly across `4 / 6 / 8`. Capture & approve Unity screenshots.

---

### The 6-Layer Procedural URP Methodology
Every club tier (`3 → 6 → 8`) is constructed cleanly in C# (`Cabaret3DSceneBuilder.cs`) using six decoupled layers so **decor, themes, and booth expansions never break animations or HUD**:
1. **Layer 1 — Room Shell & Architecture:** Walls, wainscoting, coffered ceiling, back-left bar counter, spotlight stage podium (`TitleStage` / `StageValance`), and floor slabs built with `CreateTexturedBox` / `CreateCylinder`.
2. **Layer 2 — PBR Materials & Diamond Themes (`Assets/Textures/PBR/` + `ClubDecorCatalog.Themes`):** `mahogany_*`, `velvet_*`, `brass_*`, `nero_stone_*`, `tiffany_mosaic.png`, and `ClubCarpetFloor.mat` swapped/tinted cleanly per tier and active Diamond Theme (`Velvet Crimson`, `Imperial Gold Lounge`, `Neon Roppongi Cyber`, `Kyoto Sakura Blossom`).
3. **Layer 3 — Zero-Breakage Forward Booth Grid & 32-State VRM Animations:** `Booth3D_1..8` (`VelvetSofa3D` prefab + `BoxCollider` + `TableController` + `Booth3DClickHandler`) kept **100% forward-facing (`180°`)** with `SeatedPartnerFacingRot = 180° ± 28°`, preserving all 32 `CabaretAnimStateName` states in `CabaretVrmPoseDriver.cs` and `ClubNPCMover.cs`.
4. **Layer 4 — 6 Universal Anchored Yen Add-Ons & Lived-In Micro-Props (`ClubDecorManager.cs` + `Cabaret3DSceneBuilder.cs`):** Six non-overlapping world-space slots (`cp_disco`, `cp_chandelier`, `cp_koi` integrated into the bar counter front, `cp_piano` on stage, `cp_champagne` bar-side pedestal, `cp_orchid` right-alcove pedestal) shared across `3`, `6`, and `8` booths, plus zero-collision tabletop/booth/bar micro-props (lacquer Oshibori tray, warm frosted votive candle, theme-matched booth divider pillar lamps, curved-corner velvet throw pillows, and cocktail shakers/mixing tins/glassware racks/garnish tray/multi-tier bottle display on the bar).
5. **Layer 5 — Dynamic Lighting & 3D Showtime VFX (`ClubLightingController.cs` + `ClubVFXManager.cs`):** Tier-matched wall sconces, stage pink spots, `feverBeamPivots` (`DignifiedFeverSpotCone`), `FeverConfettiVFX`, and `feverGoldOrbs`.
6. **Layer 6 — Locked Landscape Mobile HUD & Preserved Showtime Pulse (`ShiftHudUI.cs`, `HostessBenchUI.cs`, `BoothWorldHUD.cs`, `RivalVsBarUI.cs`):** Slim left Standby Bench, pinned bottom-left Female Host HUD + bottom-center Guest Detail & News Log, single-row Top HUD (`Standby X/8`, `[00:55]`, `YOU vs RIVAL BOSS` on Boss Battles only, compact Yen pill, Settings gear, and Top-Right 2-bar `2  4  MAX` SHOWTIME widget with all glint/halo/edge-glow mechanics).

---

### Master Studio Build Prompt (Copy-Paste Ready)

```text
ROLE & QUALITY BAR:
You are a team of principal studio game designers and senior Unity 6 URP graphics & UI engineers building King of Cabaret (C:\Users\erics\CabaretClubMobile). Everything you build must be studio-grade, visually cohesive, cleanly modular, and one-shot production quality—no placeholder boxes, no lazy UV stretching, no overlapping HUD panels, and zero broken character animations.

MANDATORY PRE-BUILD STEP (ASK QUESTIONS FIRST):
Before writing any code, inspect the existing Unity scripts and visual master references listed below. If anything in the visual design is ambiguous—such as camera framing margins for 3/6/8 booths, procedural geometry proportions, or PBR shader/material tiling—STOP and ask the user concise, specific questions first.

DESIGN-FIRST SCOPE (ECONOMY & PERKS DEFERRED):
- Standby roster cap is LOCKED at 8 (Standby X/8).
- Focus 100% on visual design, 3D club architecture/decor, animations, and HUD layout now. Economy balancing and Stage Piano / decor perks will be finalized in a separate later pass.

VISUAL MASTER REFERENCES (MUST MATCH):
- Tier 1 Base & Master (3 Booths): clean_3booths_alladdons_1796505239306.jpg / club_mockup_3booths_fwd_1796502063858.jpg
- Tier 2 Base & Master (6 Booths): clean_6booths_alladdons_1796505237203.jpg / club_mockup_6booths_textonly_1796502371860.jpg
- Tier 3 Base & Master (8 Booths Max): clean_8booths_alladdons_1796505239496.jpg / club_mockup_8booths_fwd_1796502072175.jpg
- Locked Landscape HUD & Top Bar Reference: phone_locked_8booths_v4_1796508040396.jpg (Normal) & phone_locked_8booths_boss_singlerow.jpg (Boss Battle) & media_1796504639059_85e95db0.jpg (exact Female Host HUD + Guest Detail + News Log + Dual-Box BoothHUD styling)

BUILD USING THE 6-LAYER PROCEDURAL URP METHODOLOGY:

LAYER 1 & 2 — 3 -> 6 -> 8 ROOM ARCHITECTURE & PBR MATERIALS (Cabaret3DSceneBuilder.cs, ClubTierConfig.cs):
- PROGRESSION & PERSISTENT CLUB SIZE RULE:
  * Level 1 = 4 booths (Tier 1 Faded Retro Lounge).
  * Levels 2–6 = 6 booths (Tier 2 Restored Classic Lounge).
  * Levels 7–10 = 8 booths max (Tier 3 Club Velvet).
  * AUTOMATIC & PERSISTENT UNLOCK: Advancing to Level 2 (6 booths) and Level 7 (8 booths) unlocks the larger club size AUTOMATICALLY—and once unlocked, it is PERMANENT (revisiting earlier levels like Level 1 keeps your highest unlocked booth count, e.g., replay Level 1 with 8 booths).
- Frame Main Camera (FOV 45°, Rotation (42°, 0°, 0°), centered on x = 0) so 4, 6, and 8 booths each fit cleanly on a single landscape phone screen with NO horizontal panning and a clean lower margin clear of the bottom HUD.
- Tier 1 (4 Booths — Faded Retro Lounge): 4 active booths (2 × 2: 2 front + 2 raised back) — cozy intimate starter lounge with an UPRIGHT PIANO beside the back-left booth (NO glamorous grand-piano spotlight stage yet), champagne tower back-center, cozy bar back-right, dome pendant light, faded burgundy damask walls, scuffed wood floor, and dim amber sconces. (Upgrading to Tier 2/3 renovates into the grand-piano spotlight stage & Koi bar lounge.)
- Tier 2 (6 Booths — Restored Classic Lounge): 6 active booths (3x2 grid: cols 0..2 x rows 0..1, back row +0.16m at z=2.35f, front row at z=-1.85f), dark walnut wainscoting, charcoal damask walls, herringbone floor, backlit bar, velvet-curtained doorway.
- Tier 3 (8 Booths Max — Club Velvet): All 8 booths (4x2 grid: mainColsX = {-6.75f, -2.25f, 2.25f, 6.75f} tuned cleanly so all 4 columns fit on one screen), polished mahogany walls, brass booth rails, Tiffany pendant lamps, marble bar, spotlight stage.
- Preserve all 4 Diamond Room Themes in ClubDecorCatalog.Themes (Velvet Crimson 0, Imperial Gold Lounge 250, Neon Roppongi Cyber 350, Kyoto Sakura Blossom 450) using Assets/Textures/PBR/* materials cleanly across all 3 tiers.

LAYER 3 — ZERO-BREAKAGE BOOTHS, LIVING STAFF & 32-STATE ANIMATIONS (CabaretVrmPoseDriver.cs, ClubNPCMover.cs, TableController.cs):
- HARD CAP = 8 BOOTHS MAX: Remove all legacy 9-12 booth & ClubWing.Right panning code from TableController.cs, ClubTierConfig.cs, and Cabaret3DSceneBuilder.cs. Booth3D_1..8 is the hard maximum everywhere.
- PRESERVE LIVING 3D STAFF: Keep HeroBartender3D (mpfbBartenderPrefab + BartenderController) standing and animated behind the back-left bar counter across all 3 / 6 / 8 layouts (visible cleanly above the cp_koi aquarium front), plus the Tuxedo Floor Host & Entrance Security in the East foyer.
- HARD CONSTRAINT: Do NOT modify VelvetSofa3D prefabs, local seat anchors, BoxColliders, SeatedPartnerFacingRot (180° ± 28°), local entryPocket hostess step-in, East foyer customer walk behind RowDividerWood, or any of the 32 CabaretAnimStateName states and VRM face blendshapes. Every booth remains 100% forward-facing (180°).

CLUB OFFICE / DECOR SHOP LIVE 3D PREVIEW (ClubOfficeScreen.cs):
- Build a 3-tab modal in ClubOfficeScreen.cs: [Club Tier 3/6/8] | [6 Add-Ons] | [4 Room Themes].
- LIVE 3D PREVIEW BEHAVIOR: Opening the modal shows the player's currently equipped room; scrolling/selecting any Tier, Add-On, or Theme temporarily previews that change live on the 3D club floor right behind the UI, and ONLY commits/persists permanently when the player clicks Buy & Equip / Equip (reverting cleanly to equipped state on Close/Cancel).

LAYER 4 — 6 UNIVERSAL YEN ADD-ONS & LOCKED "LITTLE THINGS" (ClubDecorManager.cs & Cabaret3DSceneBuilder.cs — Work Across 3, 6 & 8):
- Replace the old floor-blocking layout with these 6 non-overlapping anchored add-ons:
  1) cp_disco: Grand Diamond Disco Orb (+3% Showtime Charge) at ceiling center (x=0, y=3.85, z=0.15).
  2) cp_chandelier: Rose Crystal Chandelier (+4% Slower Mood Decay) upgrading/replacing default ceiling fixtures overhead.
  3) cp_koi: Illuminated Koi Aquarium Bar (+3% Slower Stamina Drain) integrated into the EXISTING back-left bar counter front face (illuminated cyan glass tank + drifting koi silhouettes, NOT a separate mini-bar).
  4) cp_piano: Stage Piano (procedural grand piano + bench) on the spotlighted back-center stage (replacing cp_vip_statue).
  5) cp_champagne: Crystal Champagne Tower (+2% Guest Spend) on a dedicated bar-side pedestal (back-left beside bar).
  6) cp_orchid: Imperial Orchid Display (+4% Guest Spend) in a tall illuminated urn on a dedicated back-right alcove pedestal.
- LOCKED "LITTLE THINGS" PROPS FOR 6 & 8 BOOTHS (NO extra wall posters/frames, NO mic stand, NO palms, NO extra foyer ropes/signage):
  * Booth Tables (keep existing TableLamp + BoothTablePoolLight, IceBucket, ChampagneBottle, Flutes, CrystalAshtray, Coasters) + ADD:
    1) Small lacquer Oshibori (hot towel) tray.
    2) Warm frosted Votive Candle opposite the table lamp.
  * Booth Sofas: Accent Velvet Throw Pillows tucked neatly in the curved inner corners (strictly clear of SeatedPartnerFacingRot hip anchors).
  * Booth Divider Pillar Lamps: Keep BOTH each table's warm lamp AND sleek theme-matched pillar lamps on the booth divider posts.
  * Bar Counter & Shelf: Cocktail shakers, mixing tins, glassware racks, garnish tray, and glowing multi-tier bottle display.
  * THEME-MORPHED MICRO-PROPS (adapt automatically with Diamond Room Theme):
    - Velvet Crimson: Brass/lacquer oshibori trays, warm frosted amber votives, Tiffany mosaic pillar orbs, crimson/gold throw pillows.
    - Imperial Gold Lounge: Gilded brass oshibori trays & coasters, crystal votives, gilded crystal pillar lamps, champagne-gold/cream throw pillows.
    - Neon Roppongi Cyber: Matte-black oshibori trays, glowing cyan/magenta neon coasters, frosted acrylic LED table/pillar lamps, dark charcoal/electric-violet throw pillows.
    - Kyoto Sakura Blossom: Hinoki wood oshibori trays, warm rose-amber votives, rose-gold sakura pillar lamps, blush-sakura/plum throw pillows.

LAYER 5 — LIGHTING & SHOWTIME 3D VFX (ClubLightingController.cs, ClubVFXManager.cs):
- Preserve feverBeamPivots (DignifiedFeverSpotCone spotlights), FeverConfettiVFX, and feverGoldOrbs cleanly across the 3 / 6 / 8 booth floors.

LAYER 6 — LOCKED LANDSCAPE HUD & PRESERVED SHOWTIME PULSE (ShiftHudUI.cs, HostessBenchUI.cs, BoothWorldHUD.cs, RivalVsBarUI.cs):
- Top-Left: Compact "Standby X/8" header fitted cleanly over the slim 1-column ScrollRect Standby Bench (HostessBenchUI.cs).
- Top-Center (Single Horizontal Row — NO vertical stacking): Compact timer pill ("00:55", NO "Time Left" text) placed to the LEFT of the Rival VS / Boss Goal Bar (visible on Boss Battles ONLY; hidden on normal shifts).
- Top-Right: Compact Yen pill ("¥420,000"), Settings gear button, and Dual SHOWTIME Bar relocated from y=-8.81..-8.01 up into Top-Right:
  * Top bar (feverBar): Showtime Duration Left (3 segments, TierTick1 0.333f, TierTick2 0.666f, FeverBarGlint sweeping sheen).
  * Bottom bar (feverSubBar / FeverMagentaSubBar): Charge Up with clean "2  4  MAX" ticks (NO dashes), -4° slanted FeverLvBadge (Cabaret_AlertPill), and SHOWTIME trigger button.
  * PRESERVE ALL SHOWTIME PULSE MECHANICS: feverBarGlintRt, feverBtnGlintRt, feverBurstHaloRt halo pulse, EnsureFeverEdgeGlow(), feverSlashBanner, feverActiveBanner.
- Bottom-Left-Center (Keep As Is): Female Host HUD (Name Lv.X, Portrait, Rank, HP/BANTER/ENERGY/ROMANCE/SERVICE bars, Bold/Elegant/Sweet/Playful trait match strip).
- Bottom-Center (Keep As Is): Guest Detail Card directly above the News / Event Log.
- Bottom-Right: Completely open (no HUD).
- Over Booths: Compact dual-box BoothWorldHUD pills ([Booth # | Portrait | Mood] + BANTER/ENERGY/ROMANCE/SERVICE or Check please! tags) across all 3 / 6 / 8 booths.
```

---

## 7. Approved 6-Booth 2D Anime Visual Set & Detailed Unity Change List

### A. Complete 1:1 Visual Reference Progression (6-Booth Club)
1. **Existing Unshifted 6-Booth (Before Spacing Fix):** [cabaret_6booth_anime_bg_v2_1796570789223.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_6booth_anime_bg_v2_1796570789223.jpg) *(matches `qa_6booth_hud_normal.png`; back-row booths cover the barstools/lower bar front and leave extra empty carpet near the right entrance).*
2. **New Spaced 6-Booth Base (No Upgrades):** [cabaret_velvet_crimson_6booths_base_v1_1796573044450.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_velvet_crimson_6booths_base_v1_1796573044450.jpg) *(same exact aligned layout, zero Yen add-ons, zero new micro-props).*
3. **Velvet Crimson — All 6 Yen Add-Ons & Micro-Props (Default Theme):** [cabaret_velvet_crimson_6booths_clean_v1_1796572784564.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_velvet_crimson_6booths_clean_v1_1796572784564.jpg)
4. **Imperial Gold Lounge (`250` ◆):** [cabaret_imperial_gold_lounge_6booths_v1_1796573043202.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_imperial_gold_lounge_6booths_v1_1796573043202.jpg)
5. **Neon Roppongi Cyber (`350` ◆):** [cabaret_neon_roppongi_cyber_6booths_v1_1796573051154.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_neon_roppongi_cyber_6booths_v1_1796573051154.jpg)
6. **Kyoto Sakura Blossom (`450` ◆):** [cabaret_kyoto_sakura_blossom_6booths_v1_1796573042903.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_kyoto_sakura_blossom_6booths_v1_1796573042903.jpg)

---

### B. Detailed List of Unity Changes (`Existing Unshifted 6-Booth` → `New Spaced Base` → `Upgraded 6-Booth`)

1. **Spatial & Camera Framing Changes (`Cabaret3DSceneBuilder.cs`):**
   - **Shift 6-Booth Cluster Slightly Forward (`-Z`) & Right (`+X`):** Move the 6 booths (`2` curved left + `2×2` rectangular + front ottomans) slightly forward toward the foreground runner and slightly right (`+X`) so:
     - A clean walkway opens between the back-row booths and the barstools, **uncovering the entire bar counter front and barstools** (essential so `cp_koi` is never blocked).
     - The empty carpet gap between the right-side booths and the East reception/front door tightens cleanly, while giving the front-left curved booth more breathing room inside the left frame.
   - **Keep Foreground Runner & Booth Prefabs Intact:** Align the foreground gold-medallion runner (`Z`) cleanly below the front ottomans without clipping, and keep all `Booth3D_1..6` (`VelvetSofa3D` prefabs, seat anchors, colliders, and `180°` forward orientation) 100% unchanged.

2. **Base-to-Upgraded Architectural & Add-On Swaps (`ClubDecorManager.cs` + `Cabaret3DSceneBuilder.cs`):**
   - **`cp_disco` (Grand Diamond Disco Orb):** Mount at overhead ceiling center `(x = 0, y = 3.85, z = 0.15)` with warm faceted specular/emissive glow; hidden in Base state.
   - **`cp_chandelier` (Rose Crystal Chandeliers):** Swap/tint the 4 ceiling crystal chandeliers from standard clear crystal (Base) to rose-crystal with warm rose-gold emission.
   - **`cp_koi` (Illuminated Koi Aquarium Bar):** Swap the classic dark-wood & brass-trimmed bar front panel (Base) for an illuminated cyan-blue glass aquarium front panel with animated/silhouetted koi fish, keeping `HeroBartender3D` and barstools cleanly visible.
   - **`cp_piano` (Stage Grand Piano):** Replace the Base back-left glowing white glass display cabinet with a raised round dark-wood stage podium + glossy black grand piano & bench tucked cleanly behind the back-left curved booth.
   - **`cp_champagne` (Crystal Champagne Tower):** Add a dedicated marble-and-brass pedestal immediately left of the bar counter (between the piano podium and bar) topped with a glowing tiered crystal champagne tower; hidden in Base state.
   - **`cp_orchid` (Imperial Orchid Display):** Add a tall luxury marble/gold urn with illuminated white orchids in the right alcove clear of the back-right booth and reception foyer; hidden in Base state.

3. **Lived-In Micro-Props ("Little Things" — Enabled Over Base):**
   - **Booth Tables:** Keep existing table lamp, ice bucket, champagne bottle, flutes, and ashtray; add **1 black-and-gold lacquer Oshibori hot-towel tray** (with rolled white towels) and **1 warm frosted votive candle** opposite the lamp.
   - **Booth Sofas:** Tuck **2 velvet accent throw pillows** into the inner corners of every booth (clear of seated hip anchors).
   - **Bar Counter:** Add **silver cocktail shakers, mixing tins, glassware racks, and citrus garnish tray** along the marble bar top.

4. **Diamond Room Theme Reskins (`ClubDecorCatalog.Themes` + `ClubLightingController.cs`):**
   - **Velvet Crimson (Free):** Deep crimson diamond carpet, burgundy velvet sofas/pillows, Tiffany mosaic corner pillar orbs, lacquer oshibori trays, warm amber votives.
   - **Imperial Gold Lounge (`250` ◆):** Champagne-gold & royal-amber carpet, gilded ivory-gold runner, gilded wall trim, cream/champagne-gold sofas & throw pillows, gilded crystal corner pillar lamps, brass oshibori trays & crystal votives.
   - **Neon Roppongi Cyber (`350` ◆):** Midnight-indigo carpet, glowing cyan/magenta runner & wall neon strips, dark-charcoal sofas with electric-violet pillows, frosted acrylic LED table lamps, glowing cyan/magenta neon pillar orbs, matte-black oshibori trays & neon coasters.
   - **Kyoto Sakura Blossom (`450` ◆):** Deep plum & sakura-blush carpet, rose-gold/cream runner, hinoki-wood & cherry-blossom wall motifs with drifting petals, blush-sakura & plum throw pillows, rose-gold sakura pillar lamps, hinoki oshibori trays & rose-amber votives.

### C. Signed-Off 6-Booth Baseline (`12/6 v3` — Verified in `qa_6booth_baseline_v5.png`)
- **Middle Hallway Runner:** Gold-trimmed `MiddleHallwayRunner` using `cabaret_carpet.png` diamond texture tinted slightly deeper (`0.68f, 0.58f, 0.62f`) extending cleanly to the East doorway (`+9.2f`), with duplicate `ClubInterior_StudioGLB` floors/rugs/plants/steps disabled.
- **Blender `BackBar_3Bay.glb` & `BartenderPatrol.cs`:** Sculpted 3-bay dark-walnut & brass back bar with 54 labeled bottles, hanging stemware racks, and animated left/right bartender patrol (`0.55f → 4.25f`).
- **Booths & Walls:** Warm antique-gold `Stained*` & `CurveGlass_*` diamonds, warm ivory pillars, de-crowded tabletops, grounded ottoman contact shadows, far-left back-wall & `LeftWall` framed diamond panels, and single `FoyerTuxedoHost3D` by the reception table (`EntranceBouncer3D` removed).


