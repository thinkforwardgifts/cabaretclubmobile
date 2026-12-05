# Legacy – Realistic Branch Archive Record
**Project:** *King of Cabaret* (`CabaretClubMobile`)  
**Archive Date:** 2026-12-02  
**Status:** **LOCKED & PRESERVED (Nothing Deleted)**  

---

## 1. Git Recovery Anchors (100% Recoverable)

All realistic / cabaret-inspired work is permanently preserved in Git and on disk. No systems, environments, scripts, or models have been deleted.

| Recovery Anchor | Git Ref / Commit | Contents Preserved |
| :--- | :--- | :--- |
| **Legacy Realistic Branch** | `legacy-realistic-branch` (`cb7fc70`) | Complete playable realistic/cabaret-style build: full club environment, 12 booths, Hero Bar, Trophy Case, Champagne Tower, Platinum 3D Dressing Room, lighting, audio, UI, and AAA-reconstructed MPFB2 Hero Pair |
| **Immutable Archive Tag** | `v0-legacy-realistic-archive` (`cb7fc70`) | Permanent tagged snapshot of `legacy-realistic-branch` pushed to `origin` |
| **Full 26-Character Realistic Roster** | `088e25d` | 20 Male Customers + 6 Platinum Hostesses (MPFB2 realistic builds) |
| **Local Disk Character Archive** | `Archive/Characters/Customers/` (40 files) & `Archive/Characters/Hostesses/` (20 files) | All extra realistic FBX & `.meta` files safely stored outside active scene build |

**One-Command Recovery:**
```bash
git checkout legacy-realistic-branch
# or restore from immutable tag:
git checkout v0-legacy-realistic-archive
```

---

## 2. Preserved Project Inventory

### A. Scenes (`Assets/Scenes/`)
- `TitleScreen.unity` — Title showcase scene with `TitleDecorRoot`, red carpet aisle, gold stage, and `ShowcaseHostess_1`.
- `Gameplay.unity` — Main cabaret floor (12 booths, Hero Bar, Foyer, Champagne Tower, Trophy Case, Backstage Platinum Dressing Room).
- `SampleScene.unity` — Default Unity reference scene.

### B. Environment, Layout & Props (`Assets/Models/`)
- **Environment (2):** Club floor/wall shell + `DressUp_Studio.glb` (Backstage Platinum 3D Dressing Room with turntable podium, Hollywood vanity mirror, wardrobe rack, velvet curtains).
- **Furniture (9):** `Booth_Sofa.glb`, `Booth_Sofa_Corner.glb`, `Booth_Table.glb`, `Booth_Table_VIP.glb`, `Booth_Table_Mid.glb`, `Champagne_Set.glb`, Hero Bar counter & stools.
- **Props (15) & Accessories (`Assets/Resources/Props3D/`):** `Prop_ChampagneTower.glb`, `Prop_TrophyCase.glb`, `Prop_DiscoBall.glb`, `Prop_Floor_MenuStand.glb`, `Prop_Foyer_CoatRack.glb`, `Prop_GiftBox.glb`, `Prop_Cust_Cigar.glb`, `Prop_Cust_Watch.glb`, `Prop_Cust_WhiskyGlass.glb`, `Prop_HandSignal_Menu.glb`, `Prop_HandSignal_Towel.glb`, plus 15 Platinum Dressing Room accessories (earrings, glasses, hairpins, necklaces, tiaras).
- **Layout Preserved:** 12 booth placements, carpeted main aisle, booth sofa/table coordinates, foyer entry waypoints, Hero Bar, Trophy Case, Champagne Tower, and backstage studio at `(-13.5, 0, 3.0)`.

### C. Legacy Realistic Characters & Staff
- **Active Legacy Staff (FBX):** `Bartender_MPFB.fbx`, `Waiter_MPFB.fbx`, `Bouncer_MPFB.fbx` (retained until Step 2/4 staff conversion).
- **Archived Realistic Cast:** `Hero_Hostess_Sakura.fbx`, `Hero_Customer_Businessman.fbx`, plus 20 Customers and 10 Hostesses in `Archive/Characters/`.
- **Legacy Realistic Documentation:** `Docs/BLENDER_CHARACTER_CHECKLIST_Classic Cabaret.md`, `Docs/GRANDMASTER_CHARACTER_RECONSTRUCTION_DIRECTIVE.md`.

### D. Lighting, Materials & Shaders
- Warm cabaret three-point booth lighting, stage footlights, disco caustics (`DiscoCausticsDrifter.cs`), vanity mirror lights (`DressUpVanityWarm`, `DressUpRimBack`, `DressUpKeyLight`).
- PBR floor/wall/booth textures (`cabaret_carpet`, `carpet_normal`, `marble_normal`, `velvet_normal`, `wood_normal`, `Assets/Textures/PBR/`).
- Foundation URP cel-shader already in place: `Assets/Shaders/CabaretAnimeToon.shader`.

### E. Gameplay Systems, Cameras, Audio & UI (100% Intact & Unbroken)
- **Core Loop (`Assets/Scripts/Core/`):** `ClubGameManager`, `ClubProgressionManager`, `GameModels`, `ProgressionModels`, `PortraitCache`, `RecruitRosterCatalog` (26 hostesses).
- **Floor & Cameras (`Assets/Scripts/Floor/`):** `Club3DCameraController`, `FloorScrollController`, `Training3DCameraController`, `TableController`, `Booth3DVisuals`, `Booth3DClickHandler`, `ClubNPCMover`, `CustomerCharacterAnimator`, `ClubLightingController`, `ClubVFXManager`, `StageHostessIdle`, `CabaretVrmPoseDriver`.
- **Customization & Training (`Assets/Scripts/Customization/`, `Hostesses/`):** `DressUp3DController`, `DressUp3DCameraController`, `PlatinumWardrobeCatalog`, `SpecialTrainingManager`.
- **UI Suite (`Assets/Scripts/UI/` — 20 scripts):** `TitleScreenUI`, `ClubOfficeScreen`, `ShiftHudUI`, `CabaretFullUIManager`, `BoothWorldHUD`, `TableUI`, `HandSignalPopupUI`, `CheckoutPopupUI`, `HostessBenchUI`, `HostessDragDropController`, `HostessRosterPanelUI`, `RivalVsBarUI`, `ClubEventLogUI`, `PauseMenuUI`, `OpeningShiftCutscene`, `CinematicIntroDirector`, `FirstShiftTutorial`, `GameplayTutorialUI`, `MobileSafeAreaAndQuality`, `StudioButtonPolish`, `WorldButton3D`.
- **Audio & Monetization (`Audio/`, `Monetization/`):** `MusicManager`, `ClubAudioEvents`, `HostessVoiceManager`, `AdAndIapManager`, `ClubTierConfig`.
- **Editor Pipeline (`Assets/Editor/`):** `Cabaret3DSceneBuilder.cs`, `CabaretAnimatorSetup.cs`, `CabaretBuildTools.cs`.
