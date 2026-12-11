# Character Asset Inventory — 3D Overhaul

**Audit branch:** `feature/character-overhaul`  
**Base branch:** `main`  
**Audit scope:** Repository tree, roster documentation, character source files, and relevant Unity setup code.  
**Visual status:** Not yet visually inspected in Blender/Unity. File presence and roster documentation do not prove mesh, material, rig, or animation quality.

## Executive summary

The repository already contains a substantial character library. The overhaul must be **reuse-first** and must preserve the existing roster and concept identity.

| Category | Repository evidence | Initial disposition |
|---|---|---|
| Headliner hostesses | 8 live GLBs + 8 named Blender source projects and GLB exports | Preserve and inspect; strong benchmark candidates |
| Recruit hostesses | 32 live GLBs, documented as 32 active recruits | Preserve roster; inspect by archetype and visual quality |
| Standard customers | 70 live GLBs (`Cust_00.glb`–`Cust_69.glb`) and 70 customer portraits | Preserve all 70; verify runtime index mapping and visual quality |
| Hero character models | Sakura, businessman, construction worker GLBs under `Assets/Models` | Treat as alternate/legacy candidates until dependency audit |
| Staff | Bartender, waiter, and bouncer FBX models found under `Archive/Characters/Staff`; matching texture families exist under active customer textures | Recover and evaluate before creating replacements |
| Special guest | Golden Critic model and portrait documented separately | Keep separate from standard customer roster |

**Important discrepancy:** `Docs/CUSTOMER_ROSTER_AND_SPECIAL_GUESTS.md` describes only `Cust_00`–`Cust_19` as standard customers, while the current tree contains `Cust_00`–`Cust_69` and 70 customer portraits. `Assets/Scripts/Core/GameModels.cs` defines customer archetypes numbered 0–69. The roster document should be reconciled with runtime data before any customer assets are renamed, moved, or removed.

## 1. Active hostess roster

The authoritative roster document is `Docs/HOSTESS_MASTER_ROSTER_V2.md` (v12.10). It records 40 active hostesses: 8 headliners and 32 recruits.

### 1.1 Headliners

| ID | Name | Live model | Blender source |
|---|---|---|---|
| h1 / hos_1 | Yuzuki | `Hostess_Plat_01_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess01_Yuzuki/CH_Hostess01_Yuzuki.blend` |
| h2 / hos_2 | Sakura | `Hostess_Plat_02_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess02_Sakura/CH_Hostess02_Sakura_v5.blend` |
| h3 / hos_3 | Hinata | `Hostess_Plat_03_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess03_Hinata/CH_Hostess03_Hinata.blend` |
| h4 / hos_4 | Reika | `Hostess_Plat_04_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess04_Reiko/CH_Hostess04_Reiko.blend` |
| h5 / hos_5 | Koharu | `Hostess_Plat_05_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess05_Koharu/CH_Hostess05_Koharu.blend` |
| h6 / hos_6 | Chika | `Hostess_Plat_06_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess06_Chika/CH_Hostess06_Chika.blend` |
| h7 / hos_7 | Kanae | `Hostess_Plat_07_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess07_Kanae/CH_Hostess07_Kanae.blend` |
| h8 / hos_8 | Mirai | `Hostess_Plat_08_v2.glb` | `RawAssets/HeadlinerHostesses3D/Hostess08_Mirai/CH_Hostess08_Mirai.blend` |

The source projects have corresponding GLB exports under each character's `exports/` folder.

### 1.2 Recruit hostesses

All are documented in `Docs/HOSTESS_MASTER_ROSTER_V2.md`; model files are under `Assets/Resources/HostessModels_v2/`.

| Recruit ID | Name | Model key |
|---|---|---|
| r01 | Toshiko | arch_h01_v2 |
| r02 | Mama D | arch_h02_v2 |
| r03 | Mireille | arch_h03_v2 |
| r04 | Soon-Ja | arch_h04_v2 |
| r06 | Fumiko | arch_h21_v2 |
| r07 | Clara | arch_h22_v2 |
| r08 | Mei-Ling | arch_h23_v2 |
| r09 | Ananya | arch_h24_v2 |
| r11 | Kurumi | arch_h36_v2 |
| r12 | Hanae | arch_h38_v2 |
| r14 | Rosa | arch_h37_v2 |
| r15 | Amina | arch_h39_v2 |
| r16 | Riko | arch_h06_v2 |
| r17 | Min-Ji | arch_h07_v2 |
| r18 | Linh | arch_h08_v2 |
| r19 | Pippa | arch_h09_v2 |
| r21 | Kiki | arch_h26_v2 |
| r22 | Ploy | arch_h27_v2 |
| r23 | Tasha | arch_h28_v2 |
| r24 | Yuna-Rae | arch_h29_v2 |
| r26 | Soo-Hyun | arch_h32_v2 |
| r27 | Sako | arch_h33_v2 |
| r28 | Tsubaki | arch_h31_v2 |
| r29 | Xinyi | arch_h34_v2 |
| r31 | Valentina | arch_h16_v2 |
| r32 | Reina | arch_h17_v2 |
| r33 | Isabela | arch_h18_v2 |
| r34 | Jiwon | arch_h19_v2 |
| r36 | Svetlana | arch_h11_v2 |
| r37 | Camila | arch_h12_v2 |
| r38 | Ayaka | arch_h13_v2 |
| r39 | Nadia | arch_h14_v2 |

The missing recruit IDs are intentional roster gaps, not missing model defects. Eight cut-hostess GLBs are present under `Archive/Cut_Hostesses_v2/`; do not restore them without checking roster and game design.

The existing final record `Docs/HOSTESS_MODELS_FINAL.md` says the v12.10 hostess batch passed its recorded Unity build gates. Treat that as historical project documentation, not a substitute for a fresh visual audit of the current checkout.

## 2. Active customer roster and model inventory

### 2.1 Live models

The repository contains all 70 files:

- `Assets/Resources/CustomerModels/Cust_00.glb`
- through `Assets/Resources/CustomerModels/Cust_69.glb`

There are also 70 corresponding portraits under `Assets/Resources/Portraits/Customers/`.

The enum `CustomerArchetype` in `Assets/Scripts/Core/GameModels.cs` defines the indexed archetypes:

| Index | Archetype | Index | Archetype |
|---:|---|---:|---|
| 00 | Student | 35 | ArtCollector |
| 01 | ConvenienceClerk | 36 | ShippingTycoon |
| 02 | BikeCourier | 37 | CabinetMinister |
| 03 | LineCook | 38 | MobUnderboss |
| 04 | FactoryWorker | 39 | JewelryMagnate |
| 05 | StreetMusician | 40 | RamenApprentice |
| 06 | JuniorApprentice | 41 | PachinkoAttendant |
| 07 | Dockhand | 42 | FishMarketWholesaler |
| 08 | NightJanitor | 43 | IndieMangaAssistant |
| 09 | ArcadeHustler | 44 | CarWashAttendant |
| 10 | ConstructionWorker | 45 | StreetFlyerGuy |
| 11 | BikerGangMember | 46 | GarbageCollector |
| 12 | Businessman | 47 | KaraokeClerk |
| 13 | AutoMechanic | 48 | PunkMessenger |
| 14 | TaxiDriver | 49 | RivalFlyerKid |
| 15 | OffDutyBartender | 50 | PaperCarrier |
| 16 | BoxingCoach | 51 | ParkingAttendant |
| 17 | TalentScout | 52 | BuskerDJ |
| 18 | Photographer | 53 | DemolitionLaborer |
| 19 | Firefighter | 54 | BookstoreClerk |
| 20 | TattooArtist | 55 | TrainConductor |
| 21 | OffDutyBouncer | 56 | LongHaulTrucker |
| 22 | Politician | 57 | DojoInstructor |
| 23 | Doctor | 58 | LocalRadioDJ |
| 24 | DefenseAttorney | 59 | BoutiqueBarber |
| 25 | RealEstateBroker | 60 | ArcadeTechnician |
| 26 | NightclubPromoter | 61 | IzakayaOwner |
| 27 | RestaurantOwner | 62 | BowlingManager |
| 28 | HighStakesGambler | 63 | FurnitureMover |
| 29 | TechFounder | 64 | BettingRegular |
| 30 | AirlinePilot | 65 | WeddingVideographer |
| 31 | ProWrestler | 66 | AutoPartsRep |
| 32 | RichKid | 67 | JazzSaxophonist |
| 33 | CorporateCEO | 68 | Veterinarian |
| 34 | FilmProducer | 69 | AmateurProGamer |

**Mapping status: CONFIRMED.** `Assets/Scripts/Floor/Booth3DVisuals.cs` loads `CustomerModels/Cust_{archIdx:00}` where `archIdx` is the `CustomerArchetype` enum value. Therefore the numbered models map directly to enum indices 0–69. The 70 customer portraits are present as well. `Docs/CUSTOMER_ROSTER_AND_SPECIAL_GUESTS.md` is stale/incomplete when it says only `Cust_00`–`Cust_19` are the standard roster. Do not rename the numbered assets.

### 2.2 Hero and legacy customer assets

Additional active-path hero GLBs:

- `Assets/Models/Customers/Hero_Customer_Businessman.glb`
- `Assets/Models/Customers/Hero_Customer_ConstructionWorker.glb`

The archived FBX customer library includes 20 named variants (YoungSalaryman, OverworkedClerk, SalesRep, MiddleManager, NightShiftForeman, TechFounder, JuniorBanker, DrunkRegular, FlashySpender, NightlifePlayboy, SeniorAttorney, RecordProducer, DoctorSurgeon, BoutiqueOwner, DistinguishedVIP, SyndicateBoss, WhiteDinnerVIP, OldMoneyPatriarch, ForeignExecutive, OilBaronVIP) plus the hero businessman. These are reference/recovery candidates; they are not assumed to be live dependencies.

## 3. Staff and special guest assets

### Staff

The following role-specific FBX models are found in `Archive/Characters/Staff/`:

- `Bartender_MPFB.fbx`
- `Waiter_MPFB.fbx`
- `Bouncer_MPFB.fbx`

Matching texture families for bartender, waiter, and bouncer exist under `Assets/Models/Customers/Textures/`. The active staff model paths and prefab dependencies still need to be verified. The current editor setup points bartender, waiter, and bouncer to the same businessman GLB; this is a known assignment defect to fix only after the role-specific assets are validated.

### Special guest

`Docs/CUSTOMER_ROSTER_AND_SPECIAL_GUESTS.md` documents the Golden Critic as a separate special guest with its own model and portrait. Keep special guests outside the standard 70-customer index unless the runtime architecture explicitly says otherwise.

## 4. Known technical issues to address

1. **Stale hostess path:** `Assets/Editor/CabaretAnimatorSetup.cs` references `Assets/Resources/HostessModels/Hostess_Plat_01.glb`, while the documented active path is `Assets/Resources/HostessModels_v2/Hostess_Plat_01_v2.glb`.
2. **Staff reuse:** The same businessman GLB is assigned to bartender, waiter, and bouncer in that editor setup.
3. **Destructive controller generation:** The setup methods delete and recreate Animator Controller assets. Do not run them against production controllers until their behavior and clip bindings are corrected and backed up.
4. **Procedural animation ownership:** Review `CabaretVrmPoseDriver` and `CustomerCharacterAnimator` together. The latter avoids applying its secondary rotations when the VRM pose driver is present; preserve this single-owner principle or replace it with an explicit blending contract.
5. **Texture path rule:** `CabaretMobileAssetRules.cs` tests for `/Assets/Models/` in an asset path that normally begins with `Assets/`; verify the intended 3D texture rule actually matches. Its existing `HostessModels` and `CustomerModels` path checks may already cover the resource folders.

## 5. Benchmark recommendation

Do not select a benchmark by filename alone. First render and inspect candidates in the actual project style.

**Recommended first comparison set:**
- Hostess: Sakura (`hos_2`, `Hostess_Plat_02_v2.glb`) and Yuzuki (`hos_1`, `Hostess_Plat_01_v2.glb`), using their existing Blender source projects.
- Customer: sample several contrasting archetypes from the live 70-model library (e.g. Student, Businessman, ConstructionWorker, and CorporateCEO) after verifying the model-to-index loader mapping.
- Staff: inspect the archived role-specific FBX models and their matching textures before deciding whether to convert/refine or rebuild them.

The first production benchmark should be the best candidate after a six-view visual inspection, not automatically Sakura.

## 6. Visual and technical audit still required

Repository metadata alone cannot establish whether a model is visually good, has clean topology, correct skin weights, or deforms properly. For each selected candidate, perform:

- 2D portrait vs 3D render comparison.
- Front, three-quarter, side, and relaxed portrait renders.
- Raised-arm and forward-reach deformation tests.
- Rig hierarchy and bind-pose validation.
- Material/texture and glTF export checks.
- Unity prefab, Avatar, and runtime animation checks.
- Mobile memory, draw-call, and frame-time measurements.

Follow the project standard in `.agents/rules/character_model_quality.md` and the roster records, but report actual test results rather than assuming a previous pass still applies.

## 7. Safe implementation sequence

1. Finish the loader/dependency audit for all 70 customer indices and the 40-hostess roster.
2. Generate contact sheets for the 8 headliners, 32 recruits, and representative customer archetypes.
3. Select benchmark candidates based on concept fidelity and rig health.
4. Validate the animation pipeline on one hostess and one customer.
5. Recover and validate dedicated staff models.
6. Only then start mesh/material/rig refinement and incremental prefab replacement.

**No production character assets, runtime mappings, or existing controllers were changed as part of this inventory commit.**
