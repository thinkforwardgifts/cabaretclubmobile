# *King of Cabaret* (`CabaretClubMobile`) — Complete Project Handover & Technical Onboarding Guide

> **Audience:** Incoming engineering, technical art, and production team taking over *King of Cabaret* from scratch.  
> **Repository:** `https://github.com/thinkforwardgifts/cabaretclubmobile.git` (`main` branch)  
> **Local Workspace:** `C:\Users\erics\CabaretClubMobile`  
> **Engine & Render Pipeline:** Unity 6 + Universal Render Pipeline (URP `17.6.0`) + `com.unity.cloud.gltfast` (`6.8.0`) + `TextMeshPro`  
> **Target Platform:** Landscape Mobile (16:9 / wide mobile aspect ratios, touch + mouse input)

---

## 1. Executive Overview & Game Design

**King of Cabaret** is a 3D landscape mobile cabaret club management game directly inspired by *Yakuza 0*'s **Cabaret Club Czar**, built in a **clean modern 3D anime aesthetic** (*Persona 5* / *Catherine* mature nightlife tone — not chibi, not realistic PBR).

### Core Gameplay Loop
1. **Title Screen (`TitleScreen.unity`):** Rock-steady 3D stage showcase featuring the anime Ace Hostess (`ShowcaseHostess_1`), anime Bartender behind the Hero Bar, and clickable 3D floor plaques (`START GAME` / `CREDITS & LICENSES`) with a skippable cinematic cold open (`CinematicIntroDirector`).
2. **Club Office Hub (`ClubOfficeScreen`):** Between shifts, players manage their club:
   - **Hostess Roster & Recruitment (`RecruitRosterCatalog`):** 26 total hostesses (6 customizable **Platinum Aces** + 20 distinct recruits), each with 4 look stats (`Sexy`, `Beauty`, `Cute`, `Funny`), 4 service stats (`Talk`, `Party`, `Love`, `Skill`), stamina/fatigue, and level progression.
   - **3D Platinum Dressing Room (`DressUp3DController` + `PlatinumWardrobeCatalog`):** Backstage 3D turntable studio with 48 wardrobe items across dresses, hairstyles, makeup, tiaras, glasses, earrings, and necklaces that modify stats and persist into live 3D booths.
   - **Special Training (`SpecialTrainingManager`):** Close-up 3D date/training conversations to level up Platinum hostesses.
   - **League Progression (`ClubProgressionManager`):** 10 Cabaret Leagues culminating in Rival VS battles (`RivalVsBarUI`).
3. **Live 3-Minute Shift (`Gameplay.unity`):**
   - Guests arrive at the Grand Entrance and walk along staggered aisles into 12 velvet booths (6 booths in Left Wing, 6 expansion booths in Right Wing).
   - Players **drag-and-drop** (or tap-assign) standby hostesses from the left bench onto booths, using live 4-tier compatibility previews (`DoubleCircle` / `Circle` / `Triangle` / `Cross`).
   - **Seated Interaction:** Hostess and guest turn toward each other (`~50°` across Spine/Chest/Neck/Head), alternate talking/listening, drink, and shift posture based on live mood.
   - **Real-Time Attention Events (3-minute clock NEVER pauses):**
     - **6 *Yakuza 0* Hand Signals** (`GuestGlass`, `LadysGlass`, `Ice`, `Ashtray`, `Menu`, `Towel`): 1 tap zooms into the booth and opens the 6 options immediately; the hostess performs her signal **twice** (`1.55s` + `0.30s` beat + `1.55s` repeat) then stops (*if you miss it, you miss it*).
     - **Rowdy Troublemakers:** 2 variants (seated agitated & half-standing **Table Slam**) where the hostess physically recoils on each slam and **real Unity physics kicks the champagne bottles, glasses, and ashtray across the marble table** (auto-resetting upright once resolved via *Scold Rowdy* or *Call Security*).
     - **Checkout:** 1 tap opens *Extend Session*, *Give Gift*, *Thank You*, or *Apologize*.
     - **Fever Time:** Builds gauge from happy service; activates disco lighting, confetti bursts, cheering animations, and massive revenue multipliers.

---

## 2. Quick-Start Onboarding (First 5 Minutes)

1. **Clone & Open in Unity 6:** Open `C:\Users\erics\CabaretClubMobile` in Unity 6 (URP 17.6). No external plugins (no Blender, no UniVRM) are required — all packages resolve from `Packages/manifest.json`.
2. **Build Both Scenes Procedurally:**
   - In the Unity top menu bar, click:  
     **`CabaretClub → Build Separate Scenes (TitleScreen + Gameplay)`**
   - This runs `Assets/Editor/Cabaret3DSceneBuilder.cs`, which procedurally constructs `Assets/Scenes/TitleScreen.unity` and `Assets/Scenes/Gameplay.unity`, applies our anime shaders (`CabaretAnimeToon` + `CabaretAnimeEnv`), wires every UI reference, and registers both scenes in Build Settings.
3. **Hit Play:** Press Play in `TitleScreen.unity` (or open `Gameplay.unity` directly to test shifts). Console should show **`0` errors, `0` warnings**.

> **Important Workflow Rule:** Because `Cabaret3DSceneBuilder.cs` is the single source of truth for scene assembly, **always make permanent layout, lighting, UI, or prefab wiring changes inside `Cabaret3DSceneBuilder.cs`**, not by hand-editing `.unity` scene files (which get overwritten on rebuild).

---

## 3. Repository & Codebase Architecture

```text
CabaretClubMobile/
├── Assets/
│   ├── Editor/                         # Procedural scene & build automation
│   │   ├── Cabaret3DSceneBuilder.cs    # Master scene builder (room, 12 booths, UI, shaders, lighting)
│   │   ├── CabaretAnimatorSetup.cs     # Active character model paths & AnimatorController generator
│   │   └── CabaretBuildTools.cs        # Mobile build helper utilities
│   ├── Models/
│   │   ├── Customers/                  # Hero_Customer_Businessman.glb (VRoid anime male base)
│   │   ├── Hostesses/                  # Hero_Hostess_Sakura.glb (VRoid anime female base)
│   │   ├── Environment/                # Club shell & DressUp_Studio.glb
│   │   ├── Furniture/                  # Booth sofas, VIP tables, Hero Bar, Champagne sets (.glb)
│   │   └── Props/                      # Trophy case, Champagne tower, Disco ball, Menu stand, etc.
│   ├── Resources/
│   │   ├── Audio/                      # Original procedural BGM & SFX clips
│   │   ├── Data/                       # hostesses.json roster definitions
│   │   ├── Portraits/                  # Hostess & guest UI portraits
│   │   ├── Props3D/                    # 15 sculpted 3D Dressing Room accessories (.glb)
│   │   └── UI/                         # Studio hairline frames, icons, mood faces, match badges
│   ├── Scenes/                         # Generated TitleScreen.unity & Gameplay.unity
│   ├── Shaders/
│   │   ├── CabaretAnimeToon.shader     # Character URP soft cel-shader (skin, eyes, hair, outfits)
│   │   └── CabaretAnimeEnv.shader      # Environment URP cel-shader (booths, marble, gold, carpet)
│   └── Scripts/
│       ├── Core/                       # GameManager, Progression, SaveData, Roster, PortraitCache
│       ├── Floor/                      # Tables, BoothVisuals, NPCMover, VrmPoseDriver, Cameras, VFX
│       ├── UI/                         # HUD, BoothWorldHUD, DragDrop, Popups, Office, Title, Cutscenes
│       ├── Customization/              # DressUp3DController, DressUp3DCamera, PlatinumWardrobeCatalog
│       ├── Hostesses/                  # SpecialTrainingManager
│       ├── Audio/                      # MusicManager, ClubAudioEvents, HostessVoiceManager
│       └── Monetization/               # AdAndIapManager, ClubTierConfig
├── Docs/                               # Permanent studio specs, archive records & handover docs
├── RawAssets/VRoid/                    # Source .vrm files & Pixiv official base backups (untracked/local)
└── Archive/                            # Preserved legacy realistic/Blender assets (never deleted)
```

### Key Runtime Scripts & Responsibilities

| System | Script(s) | Responsibility |
| :--- | :--- | :--- |
| **Core Loop** | `ClubGameManager.cs`, `TableController.cs`, `ClubProgressionManager.cs` | 3-minute shift clock, guest spawning, mood/stamina math, revenue/tips, Fever gauge, 10-league progression & PlayerPrefs save. |
| **3D Anime Rig & Animation** | `CabaretVrmPoseDriver.cs` | Pure-Unity procedural Humanoid animator for any VRoid `.glb`. Handles walking (ankle roll, hip shift, counter-twist), seated partner-facing conversation (`~50°` turn + alternating talk/listen), drinking, 2-pass *Yakuza 0* hand signals, happy/unhappy/troublemaker states, table-slam, and hostess recoil. |
| **Booth Visuals & Physics** | `Booth3DVisuals.cs`, `ClubNPCMover.cs`, `CustomerCharacterAnimator.cs` | Drives guest walk-in/walk-out along staggered lanes, material tinting per hostess/guest via `MaterialPropertyBlock`, glasses attachment, booth lamp states, and live `Rigidbody` tabletop scatter + auto-reset during rowdy events. |
| **Cameras (Strict Ownership)** | `Club3DCameraController.cs`, `DressUp3DCameraController.cs`, `Training3DCameraController.cs` | **Only one camera controller may write to `Main Camera` at a time.** `DressUp` and `Training` strictly early-return when inactive; `CinematicIntroDirector` and `OpeningShiftCutscene` disable `Club3DCameraController` while playing. |
| **Input & Drag-and-Drop** | `HostessDragDropController.cs`, `BenchSlotDragHandler.cs`, `BoothHudDragHandler.cs`, `BoothWorldHUD.cs`, `Booth3DClickHandler.cs` | Dragging hostesses between Standby Bench and booths, plus 1-tap booth zoom directly into `HandSignalPopupUI` or `CheckoutPopupUI`. |
| **3D Dressing Room** | `DressUp3DController.cs`, `PlatinumWardrobeCatalog.cs` | 48-item catalog; tints VRoid dress/hair/makeup sub-materials and mounts sculpted 3D Tiaras, Glasses, Earrings, and Necklaces onto `J_Bip_C_Head` / `J_Bip_C_UpperChest`. |

---

## 4. 3D Art, Character & Shader Pipeline

### How Characters Enter Unity (Zero Blender)
1. Create or export a character as `.vrm` from **VRoid Studio**.
2. Rename `.vrm` → `.glb` and drop into `Assets/Models/Hostesses/` or `Assets/Models/Customers/`.
3. Unity's built-in `com.unity.cloud.gltfast` imports it natively as a `GameObject` prefab with all textures and `J_Bip_*` bones.
4. `Cabaret3DSceneBuilder.ApplyAnimeToonShader()` automatically converts all VRM materials to `CabaretClub/URP/AnimeToon` with alpha-cutout (`_Cutoff = 0.35`) on eyelashes, eyebrows, eye highlights, hair, and lace.
5. `CabaretVrmPoseDriver` automatically resolves all `J_Bip_*` bones (and flips VRM 0.0 `-Z` facing `180°` around Y on `J_Bip_C_Hips`), so **every new VRoid character inherits the entire animation set with zero manual retargeting**.

### Licensing Notes for the Team
- Current benchmark `.glb` models (`白ドレス` & `LINKED suit`) are commercial-use allowed from VRoid Hub, **but** `白ドレス` disallows alterations/redistribution.
- **For Step 8 Full Roster Expansion (26 hostesses / 20 customers):** Derive all cast variants from **Pixiv's Official VRoid Studio Built-In Feminine & Masculine Base Templates** (backed up in `RawAssets/VRoid/Backup_AvatarSample_A.vrm` & `Backup_AvatarSample_C.vrm`), which Pixiv licenses royalty-free for commercial games with unlimited edits and no credit required.

### Git Archive & Recovery
- The pre-anime realistic / Yakuza-inspired build is permanently preserved on Git branch **`legacy-realistic-branch`** and immutable tag **`v0-legacy-realistic-archive`** (`cb7fc70`), plus local `Archive/`. Nothing has been deleted.

---

## 5. Critical Engineering Rules ("Do Not Break These")

1. **One `MonoBehaviour` per `.cs` file (matching filename):** Unity's scene serializer drops component references for extra `MonoBehaviour` classes hidden inside another script file (already learned the hard way and split into `BenchSlotDragHandler.cs` and `BoothHudDragHandler.cs`).
2. **Never enable `LightShadows` on point lights:** 4+ point lights × 6 cubemap faces = 24+ shadow maps, which overflows URP's `2048x2048` shadow atlas and causes severe frame jitter. Keep shadows strictly on the **1 main directional light**.
3. **Never touch `Main Camera` in an inactive controller's `Update`/`LateUpdate`:** Always early-return (`if (!inMode) return;`) to prevent 60Hz camera tug-of-war.
4. **Never set `Time.timeScale = 0f` during booth popups:** Help, Trouble, and Checkout run live against the 3-minute shift clock so animations and tabletop physics stay alive. Only `PauseMenuUI` freezes `Time.timeScale`.
5. **Keep transparent objects (`DiscoCaustics`, `BoothContactShadow`, particles, glass) excluded from `ApplyAnimeEnvironmentPass`:** Converting transparent planes to opaque `AnimeEnv` creates solid sheets across the floor.
6. **Never install `com.vrmc.gltf` alongside `com.unity.cloud.gltfast`:** Both register `.glb` ScriptedImporters and collide.
7. **Never run `Unity.exe -batchmode` while the Unity Editor is open** on the same workspace.

---

## 6. Current State & Recommended Next Priorities for the Incoming Team

### What Is Complete & Verified
- Full playable loop (`TitleScreen` → `ClubOffice` → 3-minute `Gameplay` shifts → `Dressing Room` → `Special Training` → `Results` → `Progression Save`).
- Pure-Unity 3D Anime pipeline (`glTFast` + `CabaretAnimeToon` + `CabaretAnimeEnv`) with 0 errors, 0 warnings.
- Full conversational animation set, natural walking, staggered guest lanes, 2-pass *Yakuza 0* hand signals, rowdy table-slam + hostess recoil + live Unity physics tabletop scatter, 1-tap booth popups, and unified *Yakuza 0* typography.

### Recommended Next Milestones
1. **UI Portrait & Frame Polish (Step 6):** Capture matching 3D anime portraits for all hostesses & guests from the new VRoid bases so the left standby bench, booth cards, and checkout popups match the 3D anime characters 1:1.
2. **Full Cast Expansion (Step 8):** Duplicate Pixiv's official VRoid Studio Feminine & Masculine base templates into distinct silhouettes (hairstyles, evening gowns, suits, VIP looks, dedicated Bartender/Waiter/Bouncer outfits) and drop them into `Assets/Models/` as `.glb` files.
3. **VRM Facial Expressions (Optional Polish):** Wire `SkinnedMeshRenderer.SetBlendShapeWeight()` on `Face` meshes inside `CabaretVrmPoseDriver` so characters blink naturally, smile during Happy/Fever, and frown/grimace during Unhappy/Rowdy events.
4. **Mobile QA & Release Prep:** Test touch gestures (drag-and-drop, pinch-zoom, 1-tap booth entry) on physical Android/iOS devices, configure ASTC texture compression (`Max Size = 1024`) on `.glb` textures, and set `PlatinumWardrobeCatalog.FreeTestMode = false` for production economy balancing.
