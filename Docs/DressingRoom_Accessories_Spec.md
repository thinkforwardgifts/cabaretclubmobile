# Cabaret Club Mobile — Headliner Dressing Room Accessories Specification (Sandbox)

> **Scope:** 3D Accessories-only Sandbox for the **8 Platinum Headliners** (`hos_01`–`hos_08`, `_v2` Blender GLB models).  
> **Dresses:** Preserved as each Headliner's signature `_v2` sculpted outfit (no dress swaps or color variants).  
> **Economy:** Deferred for sandbox testing (all accessories unlocked for fitting and visual sign-off).  
> **Attributes:** Every accessory defines both **Visual/Material attributes** (base GLB + per-material tint overrides) and **Look/Vibe attributes** (`Bold`, `Elegant`, `Sweet`, `Playful`).

---

## 1. Architecture & Slot Rules

Each Headliner can equip **up to 5 accessories simultaneously** in **5 independent slots**:

| Slot ID | Display Name | Attach Bone (`_v2` Rig) | Base GLB Prefix | Stackable With All Others |
| :--- | :--- | :--- | :--- | :--- |
| `Glasses` | Eyewear | `J_Bip_C_Head` | `Props3D/Prop_Glasses_*` | Yes |
| `Necklace` | Necklaces & Chokers | `J_Bip_C_Neck` | `Props3D/Prop_Necklace_*` | Yes |
| `TiaraCrown` | Tiaras & Crowns | `J_Bip_C_Head` | `Props3D/Prop_Tiara_*` | Yes |
| `Hairpin` | Hairpins & Bows | `J_Bip_C_Head` | `Props3D/Prop_Hair_*` | Yes |
| `Earrings` | Earrings | `J_Bip_C_Head` | `Props3D/Prop_Earrings_*` | Yes |

### Coordinate & Rig Baseline (Verified from `_v2` GLBs)
All 8 Headliner models in `Assets/Resources/HostessModels_v2/` share identical VRM/Bip bone naming:
- `Hostess_Plat_01_v2.glb` (**Yuzuki**): `HeadY = 1.4021m`, `NeckY = 1.3326m`, `UpperChestY = 1.2298m`
- `Hostess_Plat_02_v2.glb` (**Sakura**): `HeadY = 1.4186m`, `NeckY = 1.3484m`, `UpperChestY = 1.2446m` *(+1.65 cm taller than Yuzuki; bone-parenting automatically compensates)*
- `Hostess_Plat_03_v2.glb` (**Hinata**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`
- `Hostess_Plat_04_v2.glb` (**Reiko**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`
- `Hostess_Plat_05_v2.glb` (**Koharu**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`
- `Hostess_Plat_06_v2.glb` (**Chika**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`
- `Hostess_Plat_07_v2.glb` (**Kanae**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`
- `Hostess_Plat_08_v2.glb` (**Mirai**): `HeadY = 1.4051m`, `NeckY = 1.3356m`, `UpperChestY = 1.2328m`

---

## 2. Master Accessory Catalog (30 Items Across 5 Slots)

### Slot 1: Glasses (`Glasses`)
Base GLB bounds are centered around `X ∈ [-0.061, +0.061]`, `Y ∈ [-0.028, +0.024]`, `Z ∈ [-0.134, +0.005]` (bridge near `Z = 0`, temples extending `-Z`).

| ID | Name | Base GLB | Material / Tint Overrides | Look / Vibe Attributes (Zero-Sum) | Aesthetic Archetype |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `acc_glass_classic` | Classic Silver Wireframe | `Prop_Glasses_Classic` | Default (`Mat_ClassicWire`: Silver, `Mat_ClassicLens`: Clear, `Mat_AcetateTip`: Tortoise) | `Elegant +1`, `Sweet +1`, `Bold -1`, `Playful -1` | Intellectual Chic |
| `acc_glass_round` | Rose-Gold Round Glasses | `Prop_Glasses_Round` | Default (`Mat_RoseGold`: Rose Gold, `Mat_RoundLens`: Clear, `Mat_BurgundyTip`: Burgundy) | `Sweet +2`, `Playful +1`, `Bold -2`, `Elegant -1` | Soft Bookish |
| `acc_glass_cateye_gold` | Noir Gold Cat-Eye | `Prop_Glasses_CatEye` | Default (`Mat_CatEyeGold`: Gold, `Mat_CatEyeGem`: Ruby, `Mat_CatEyeLens`: Warm Amber) | `Bold +2`, `Elegant +1`, `Sweet -2`, `Playful -1` | Ginza Femme Fatale |
| `acc_glass_cateye_sakura` | Sakura Rose Cat-Eye | `Prop_Glasses_CatEye` | `Mat_CatEyeGold -> #E8A89A`, `Mat_CatEyeGem -> #FF85B3`, `Mat_CatEyeLens -> #FFF0F5 (a=0.25)` | `Sweet +2`, `Elegant +1`, `Bold -1`, `Playful -2` | Pastel Glam |
| `acc_glass_vip_noir` | VIP Onyx Shades | `Prop_Glasses_VIPShades` | Default (`Mat_VIPAcetate`: Onyx, `Mat_VIPGoldAccent`: Gold, `Mat_VIPDarkLens`: Smoke) | `Bold +2`, `Playful +1`, `Sweet -2`, `Elegant -1` | Celebrity VIP |
| `acc_glass_vip_champagne` | Champagne Platinum Shades | `Prop_Glasses_VIPShades` | `Mat_VIPAcetate -> #E6DEC8`, `Mat_VIPGoldAccent -> #D8E2EC`, `Mat_VIPDarkLens -> #B88B4A (a=0.55)` | `Elegant +2`, `Bold +1`, `Sweet -1`, `Playful -2` | High-Roller Lounge |

---

### Slot 2: Necklaces (`Necklace`)
Base GLB bounds are centered around `X ∈ [-0.080, +0.080]`, `Y ∈ [-0.070, +0.014]`, `Z ∈ [-0.072, +0.087]` around `J_Bip_C_Neck`.

| ID | Name | Base GLB | Material / Tint Overrides | Look / Vibe Attributes (Zero-Sum) | Aesthetic Archetype |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `acc_neck_pearl` | Akoya Pearl Collar | `Prop_Necklace_Pearl` | Default (`Mat_CollarPearl`: Ivory Pearl, `Mat_ClaspGold`: Gold) | `Elegant +2`, `Sweet +1`, `Bold -1`, `Playful -2` | Classic Lady |
| `acc_neck_tennis` | Platinum Diamond Tennis | `Prop_Necklace_Tennis` | Default (`Mat_TennisDiamond`: Diamond, `Mat_TennisPlatinum`: Platinum) | `Elegant +2`, `Bold +1`, `Sweet -2`, `Playful -1` | Diamond Sparkle |
| `acc_neck_pendant_ruby` | Ruby Heart Gold Pendant | `Prop_Necklace_Pendant` | Default (`Mat_HeartGem`: Ruby, `Mat_ChainGold`: Gold) | `Sweet +2`, `Bold +1`, `Elegant -2`, `Playful -1` | Romantic Date |
| `acc_neck_pendant_emerald` | Emerald Heart White-Gold | `Prop_Necklace_Pendant` | `Mat_HeartGem -> #1CA664`, `Mat_ChainGold -> #DCE4EC` | `Elegant +2`, `Sweet +1`, `Bold -2`, `Playful -1` | Jewel Tone |
| `acc_neck_choker_ruby` | Crimson Velvet Choker | `Prop_Necklace_Choker` | Default (`Mat_BlackVelvet`: Black, `Mat_ChokerGold`: Gold, `Mat_ChokerRuby`: Ruby) | `Bold +2`, `Playful +1`, `Sweet -2`, `Elegant -1` | Midnight Allure |
| `acc_neck_choker_sapphire` | Midnight Sapphire Choker | `Prop_Necklace_Choker` | `Mat_BlackVelvet -> #121B3A`, `Mat_ChokerGold -> #DCE4EC`, `Mat_ChokerRuby -> #2D7BFF` | `Bold +1`, `Elegant +2`, `Sweet -1`, `Playful -2` | Velvet Royalty |

---

### Slot 3: Tiaras & Crowns (`TiaraCrown`)
Base GLB bounds: `Prop_Tiara_Floral` (`X ±0.080, Y 0..0.059, Z 0..0.080`), `Prop_Tiara_Crown` (`X ±0.063, Y 0..0.073, Z ±0.063`).

| ID | Name | Base GLB | Material / Tint Overrides | Look / Vibe Attributes (Zero-Sum) | Aesthetic Archetype |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `acc_tiara_diamond` | Platinum Diamond Diadem | `Prop_Tiara_Floral` | `Mat_TiaraRoseGold -> #DCE4EC`, `Mat_TiaraMorganite -> #F0F6FF`, `Mat_TiaraPearl -> #FFFFFF` | `Elegant +3`, `Sweet +1`, `Bold -2`, `Playful -2` | No.1 Headliner |
| `acc_tiara_rosegold` | Rose-Gold Pearl & Morganite Diadem | `Prop_Tiara_Floral` | Default (`Mat_TiaraRoseGold`: Rose Gold, `Mat_TiaraMorganite`: Pink Morganite, `Mat_TiaraPearl`: Pearl) | `Sweet +2`, `Elegant +2`, `Bold -2`, `Playful -2` | Princess Blush |
| `acc_crown_imperial` | Imperial Ruby Gold Crown | `Prop_Tiara_Crown` | Default (`Mat_CrownGold`: Gold, `Mat_CrownDiamond`: Diamond, `Mat_CrownRuby`: Ruby) | `Bold +2`, `Elegant +2`, `Sweet -2`, `Playful -2` | Club Empress |
| `acc_crown_emerald` | Sovereign Emerald Crown | `Prop_Tiara_Crown` | `Mat_CrownGold -> #E2EAF2` (Platinum), `Mat_CrownDiamond -> #6BFFBA`, `Mat_CrownRuby -> #149E5A` | `Elegant +2`, `Bold +1`, `Playful +1`, `Sweet -4` | Emerald Queen |
| `acc_crown_onyx` | Midnight Amethyst Crown | `Prop_Tiara_Crown` | `Mat_CrownGold -> #2A2C34`, `Mat_CrownDiamond -> #C8A2FF`, `Mat_CrownRuby -> #8A2BE2` | `Bold +3`, `Playful +1`, `Sweet -2`, `Elegant -2` | After-Hours Diva |

---

### Slot 4: Hairpins & Bows (`Hairpin`)
Base GLB bounds: `Prop_Hair_RosePin` (`~8cm`), `Prop_Hair_Butterfly` (`~7cm`), `Prop_Hair_Bow` (`~7cm`). Mounted on temple/crown side of `J_Bip_C_Head`.

| ID | Name | Base GLB | Material / Tint Overrides | Look / Vibe Attributes (Zero-Sum) | Aesthetic Archetype |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `acc_hair_rose_crimson` | Crimson Velvet Rose Pin | `Prop_Hair_RosePin` | Default (`Mat_VelvetRose`: Crimson, `Mat_ClipGold`: Gold, `Mat_RoseLeaf`: Deep Green) | `Bold +2`, `Elegant +1`, `Sweet -1`, `Playful -2` | Passion Bloom |
| `acc_hair_rose_sakura` | Blush Sakura Rose Pin | `Prop_Hair_RosePin` | `Mat_VelvetRose -> #FF9EC0`, `Mat_ClipGold -> #E8A89A`, `Mat_RoseLeaf -> #78A88A` | `Sweet +3`, `Bold -2`, `Playful -1` | Spring Blossom |
| `acc_hair_butterfly_aqua` | Crystal Aqua Butterfly | `Prop_Hair_Butterfly` | Default (`Mat_ButterflyGem`: Aqua, `Mat_ButterflyGold`: Gold, `Mat_CrystalWing`: Ice Blue) | `Sweet +2`, `Playful +1`, `Bold -2`, `Elegant -1` | Iridescent Flutter |
| `acc_hair_butterfly_violet` | Amethyst Silver Butterfly | `Prop_Hair_Butterfly` | `Mat_ButterflyGem -> #B66DFF`, `Mat_ButterflyGold -> #DCE4EC`, `Mat_CrystalWing -> #DFC8FF` | `Playful +2`, `Elegant +1`, `Sweet -2`, `Bold -1` | Neon Butterfly |
| `acc_hair_bow_crimson` | Crimson Velvet Ribbon Bow | `Prop_Hair_Bow` | Default (`Mat_BowRibbon`: Crimson, `Mat_BowGold`: Gold, `Mat_BowGem`: Pearl) | `Elegant +2`, `Sweet +1`, `Bold -1`, `Playful -2` | Classic Cabaret |
| `acc_hair_bow_sapphire` | Midnight Sapphire Bow | `Prop_Hair_Bow` | `Mat_BowRibbon -> #1D3B7A`, `Mat_BowGold -> #DCE4EC`, `Mat_BowGem -> #88B8FF` | `Elegant +2`, `Bold +1`, `Sweet -2`, `Playful -1` | Starlight Night |

---

### Slot 5: Earrings (`Earrings`)
Base GLB bounds span `X ∈ [-0.091, +0.091]` (`Prop_Earrings_*` already include symmetric left + right ear meshes).

| ID | Name | Base GLB | Material / Tint Overrides | Look / Vibe Attributes (Zero-Sum) | Aesthetic Archetype |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `acc_ear_drops_diamond` | Platinum Diamond Drops | `Prop_Earrings_Drops` | Default (`Mat_Diamond`: Diamond, `Mat_Platinum`: Platinum) | `Elegant +2`, `Bold +1`, `Sweet -1`, `Playful -2` | Red Carpet |
| `acc_ear_drops_ruby` | Gold & Ruby Drops | `Prop_Earrings_Drops` | `Mat_Diamond -> #D1193E`, `Mat_Platinum -> #E8C05A` | `Bold +2`, `Elegant +1`, `Sweet -2`, `Playful -1` | Crimson Spark |
| `acc_ear_hoops_gold` | Brushed Gold Crystal Hoops | `Prop_Earrings_Hoops` | Default (`Mat_BrushedGold`: Gold, `Mat_HoopCrystal`: Crystal) | `Playful +2`, `Bold +1`, `Elegant -2`, `Sweet -1` | Shibuya Glam |
| `acc_ear_hoops_silver` | White-Gold Ice Hoops | `Prop_Earrings_Hoops` | `Mat_BrushedGold -> #E2E8F0`, `Mat_HoopCrystal -> #CFE8FF` | `Playful +1`, `Bold +2`, `Sweet -2`, `Elegant -1` | Club Platinum |
| `acc_ear_studs_pearl` | Akoya Pearl Gold Studs | `Prop_Earrings_Studs` | Default (`Mat_StudGold`: Gold, `Mat_LuminousPearl`: Pearl) | `Sweet +2`, `Elegant +1`, `Bold -2`, `Playful -1` | Timeless Stud |
| `acc_ear_studs_onyx` | Onyx & Gold Studs | `Prop_Earrings_Studs` | `Mat_StudGold -> #E8C05A`, `Mat_LuminousPearl -> #1A1C22` | `Bold +2`, `Playful +1`, `Sweet -2`, `Elegant -1` | Sleek Minimal |
| `acc_ear_drops_blush` | Rose-Gold Morganite Drops | `Prop_Earrings_Drops` | `Mat_Diamond -> #FFACC7`, `Mat_Platinum -> #E8A89A` | `Sweet +2`, `Elegant +1`, `Bold -2`, `Playful -1` | Rose Whisper |

---

## 3. Attribute Combination Balance Summary

| Look Stat | Primary Driving Items |
| :--- | :--- |
| **Bold** | Noir Gold Cat-Eye, VIP Onyx Shades, Crimson Velvet Choker, Imperial Ruby Crown, Midnight Amethyst Crown, Crimson Rose Pin, Gold & Ruby Drops, Onyx Studs |
| **Elegant** | Classic Silver Wireframe, Champagne Shades, Akoya Pearl Collar, Platinum Tennis, Emerald Pendant, Platinum Diamond Tiara, Pearl Comb, Sapphire Comb, Diamond Drops |
| **Sweet** | Rose-Gold Round Glasses, Sakura Cat-Eye, Ruby Heart Pendant, Rose-Gold Tiara, Blush Sakura Rose Pin, Aqua Butterfly, Pearl Studs, Rose-Gold Drops |
| **Playful** | Rose-Gold Round Glasses, VIP Onyx Shades, Crimson Choker, Amethyst Butterfly, Aqua Butterfly, Gold Hoops, Silver Hoops, Onyx Studs |

---

## 4. Per-Headliner Fitment & Approval Tracker

Each Headliner uses a baseline per-slot offset relative to `J_Bip_C_Head` / `J_Bip_C_Neck`, plus per-girl overrides where hair volume or dress neckline requires adjustment.

| ID | Name | Model GLB | Hairstyle & Neckline Watch-Outs | Status |
| :--- | :--- | :--- | :--- | :--- |
| `hos_01` | **Yuzuki** | `Hostess_Plat_01_v2.glb` | Added matching `Hair_CapFace` + `Hair_CapBody` in GLB to fill temple scalp gap; all 16 shapes verified. | Visually Verified |
| `hos_02` | **Sakura** | `Hostess_Plat_02_v2.glb` | Taller rig (`+1.65cm`); added `Hair_CapFace` + `Hair_CapBody` in GLB; all 16 shapes verified. | Visually Verified |
| `hos_03` | **Hinata** | `Hostess_Plat_03_v2.glb` | Mini-dress + ponytail; all 16 shapes & 3-way Crown tints verified. | Visually Verified |
| `hos_04` | **Reiko** | `Hostess_Plat_04_v2.glb` | Overrides: `TiaraCrown Y=0.176`, `Crown Y=0.208`, `Hairpin X=0.098–0.100`; Choker clears halter strap. | Visually Verified |
| `hos_05` | **Koharu** | `Hostess_Plat_05_v2.glb` | Twintails + layered bodice; all 16 shapes verified with default offsets. | Visually Verified |
| `hos_06` | **Chika** | `Hostess_Plat_06_v2.glb` | Wide bob: `Hairpin X=0.095` (`Bow X=0.098`); Diadem & Crown verified. | Visually Verified |
| `hos_07` | **Kanae** | `Hostess_Plat_07_v2.glb` | Updo shows hairpins & drops clearly; Heart Pendant clears chest brooch. | Visually Verified |
| `hos_08` | **Mirai** | `Hostess_Plat_08_v2.glb` | Wide bob: `Hairpin X=0.095` (`Bow X=0.098`); all 16 shapes verified. | Visually Verified |

---

## 5. Zero-Sum Trait Math & Dressing Room System Architecture

### Zero-Sum Trait Rule (Verified Across All 17,000+ Combinations)
- **Constraint:** Every accessory in `AccessoryCatalog.cs` has `boldDelta + elegantDelta + sweetDelta + playfulDelta == 0` (`+2 / +1 / -2 / -1` or `+3 / +1 / -2 / -2` or `+2 / +1 / +1 / -4`).
- **Mathematical Guarantee:** Verified via `check_traits.py` across all 5-slot combinations:
  - `Max min-trait across all 5-slot combos: 0`
  - `Combos where ALL 4 traits >= +1: 0`
  - Players can specialize a Headliner into 1–2 strengths (up to `+8..+10` raw delta = `+24..+30` Look points in `GameModels.HostessData.GetEffectiveLookAppeal`), **but can never boost all 4 traits simultaneously**.
- **Look Formula (`Assets/Scripts/Core/GameModels.cs`):**
  - `GetEffectiveLookAppeal(trait) = Clamp(stats.GetAppeal(trait) + GetAccessoryLookDelta(trait) * 3, 0, cap)`
  - `HostessData` persists all 5 slots (`equippedGlassesId`, `equippedNecklaceId`, `equippedTiaraId`, `equippedHairpinId`, `equippedEarringsId`).

### Runtime Files & Scene Integration
- **Catalog & Applier:**
  - `Assets/Scripts/Core/AccessoryCatalog.cs` — 30 accessories across 5 stackable slots with material tint overrides and zero-sum Look deltas.
  - `Assets/Scripts/Core/Accessory3DApplier.cs` — attaches GLBs onto `J_Bip_C_Head` and `J_Bip_C_Neck`, applies `MaterialPropertyBlock` tints, and resolves `HeadlinerGlbOverrides` -> `HeadlinerOverrides` -> `GlbOverrides` -> `DefaultSlotOffsets`.
- **Dressing Room 3D Studio & Hub UI:**
  - `Assets/Resources/DressingRoom/DressUp_Studio.glb` — isolated 3D turntable stage at `(0, -60, 0)`.
  - `Assets/Scripts/UI/DressUpStageController.cs` — renders the selected `_v2` Headliner + equipped accessories into a `960x1120` `RenderTexture`, supporting 360° drag rotation (`DressUpDragRotator`) and `Closeup / Full Body` camera toggle.
  - `Assets/Scripts/UI/CabaretMenuController.cs` — `"DRESSING ROOM"` Hub entry (`ScreenState.DressingRoom`, `DrawDressingRoom()`) with Headliner switcher, 5 slot tabs, item list with zero-sum Vibe badges, live 3D studio stage, and real-time Look & Trait Trade-off readout.
- **In-Shift Floor Sync:**
  - `Assets/Scripts/Floor/Booth3DVisuals.cs` — calls `Accessory3DApplier.ApplyAll(chosen.gameObject, hostess.id, hostess.GetEquippedAccessoryIds())` whenever a Headliner is seated at a club booth.

---

## 6. Yen Economy & Shared Multi-Copy Inventory

- **No Club-Upgrade Gate:** Dressing Room is unlocked from the start; accessories are priced cleanly in Yen (`¥25,000`–`¥120,000`) to fit mid/late shift earnings without requiring all Club Upgrades.
- **Price Tiers (`AccessoryCatalog.yenCost`):**
  - **Hairpins & Bows:** `¥25,000` (Rose Pins) · `¥35,000` (Butterflies) · `¥45,000` (Ribbon Bows)
  - **Glasses:** `¥30,000` (Classic / Round) · `¥50,000` (Cat-Eye) · `¥70,000` (VIP Shades)
  - **Earrings:** `¥28,000` (Studs) · `¥40,000` (Hoops) · `¥55,000` (Drops)
  - **Necklaces:** `¥40,000` (Pearl / Ruby Pendant) · `¥55,000` (Emerald Pendant / Crimson Choker) · `¥75,000` (Sapphire Choker / Platinum Tennis)
  - **Diadems & Crowns:** `¥80,000` (Diadems) · `¥100,000` (Imperial / Emerald Crowns) · `¥120,000` (Midnight Amethyst Crown)
- **Shared Ownership + Multi-Copy (`x2`, `x3`):**
  - Persisted in `ClubProgressionManager.ownedAccessories` (`AccessoryStockEntry { id, count }`) and `HostessSaveState` (`equippedGlassesId..equippedEarringsId`).
  - Buying 1 copy (`x1`) allows any Headliner to wear it, **one girl at a time**; if another Headliner is wearing all owned copies, the UI displays `[IN USE: <Name>]` and blocks equipping until unequipped or another copy (`+1 ¥...`) is purchased.
  - Buying multiple copies displays **`x2`**, **`x3`**, etc. and tracks free vs. in-use copies (`[FREE 1/2]`).
  - Players can unequip anytime by clicking the `[ON]` item row, **`None (Unequip Slot)`**, or **`Clear All`**.
- **Custom Blended GLB Assets Added/Updated:**
  - `Assets/Resources/Props3D/Prop_Hair_Bow.glb` — sculpted satin ribbon bow with gold center clasp & pearl gem (replaces `Prop_Hair_Comb`).
  - `Assets/Resources/Props3D/Prop_Tiara_Floral.glb` — double-halo pearl & morganite diadem (used for both Platinum & Rose-Gold Diadems).
  - `Assets/Resources/HostessModels_v2/Hostess_Plat_01_v2.glb` (`Yuzuki`) & `Hostess_Plat_02_v2.glb` (`Sakura`) — added matching `Hair_CapFace` + `Hair_CapBody` scalp coverage.
