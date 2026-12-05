# *King of Cabaret* (`CabaretClubMobile`) — Complete Project Handover, Status & Scope

> **Audience:** Incoming engineering, art, animation, and design team taking over *King of Cabaret*.  
> **Repository:** `C:\Users\erics\CabaretClubMobile` (`main` branch)  
> **Engine & Render Pipeline:** Unity 6 + URP (`17.6.0`) + `com.unity.cloud.gltfast` (`6.8.0`) + `TextMeshPro` — **100% Pure Unity, Zero Blender Required**

---

## 1. Project Vision & Quick-Start

**King of Cabaret** is a landscape mobile/PC 3D cabaret club management game modeled on *Classic Cabaret*'s **Cabaret Club Czar**, executed in a **clean modern 3D anime aesthetic** (*Persona 5* / *Catherine* mature nightlife tone).

### First 2 Minutes in Unity
1. Open `C:\Users\erics\CabaretClubMobile` in Unity 6.
2. Run **`CabaretClub → Build Separate Scenes (TitleScreen + Gameplay)`** (rebuilds `TitleScreen.unity` and `Gameplay.unity` procedurally from `Assets/Editor/Cabaret3DSceneBuilder.cs` with `0` errors).
3. Hit **Play**. Press **`K`** (or `F12`) at any time in Play Mode to snap a Game View QA screenshot into `QACaptures/` via `Assets/Editor/CabaretQACapture.cs`.

---

## 2. Completed Work Summary (Current Build State)

### Character Rigging, Animations & Proportions
- **Upgraded Procedural VRoid Driver (`Assets/Scripts/Floor/CabaretVrmPoseDriver.cs`):**
  - Full clavicle coupling (`J_Bip_L/R_Shoulder`), wrists (`J_Bip_L/R_Hand`), and 10 finger bones per hand with 7 finger-pose presets (`Relaxed`, `Fist`, `OpenFlat`, `CupGrip`, `PinchC`, `FluteDelicate`, `TwoFingerTap`).
  - Mathematically FK-verified against the raw `.glb` bone axes: fixed VRM `-X` forward spine/head pitch, finger curl polarity, `_hips.localPosition` parent-space offsets, wrist supination for `Menu` & `Ashtray`, `Fever_Cheer` & `GuestGlass` arm height, and automatic thigh-length `_autoSeatedHipDrop`.
  - Live VRM Face blendshape controller matching `Face.M_F00_000_00_Fcl_*` morph targets (natural auto-blink, `Joy`/`Fun`/`Angry`/`Sorrow`/`Surprised`, talking lip-flap `A`/`I`/`O`).
  - True `78°–82°` eye-to-eye partner facing (`28°` inward seated root in `ClubNPCMover.cs` + `50°–54°` spine/chest/neck/head turn), zero-slide speed-integrated walking, hostess brisk aisle step-in & polite hospitality bow on exit.
  - Full *Classic Cabaret* pose set: relaxed lap hand rest, hostess hand-over-mouth laugh, delighted clasped-hands reaction, distressed face-cover, checkout polite clasp, customer draped-arm sofa lounge, hunched impatient wait + wristwatch check, arms-crossed unhappy slouch, standing Trouble confrontation (even booths) + Table-Slam/hostess recoil/physics glass scatter (odd booths), hostess pour/toast attendance, and a real 2-part whisky glass parented to `J_Bip_R_Hand` during `Customer_Drink`.
  - Calibrated adult proportions: Hostess `1.70 m` (`1.16×`), Customer `1.80 m` (`1.02×`, ±5% per archetype), Bartender/Waiter `1.80 m`, Bouncer `1.90 m`.
  - Zero-GC Animator hash caching and live `ReactPos`/`ReactNeg`/`Wave` trigger forwarding.

### Environment Shading & Flicker Elimination
- Eliminated middle-booth black/white triangle Z-fighting (`StainedBack_*` / `StainedSide_*` offsets on `Booth_Sofa.glb`) and curved cushion Z-fighting (`3 mm` alternating stagger on `CurveSeat_*` in `Booth_Sofa_Corner.glb`).
- Tightened point-light ranges below URP's 8-light per-object cap, raised `BoothContactShadow` (`y = 0.022 m`), dialed down Title Screen `ShowcaseLight` / `StageOverheadSpot`, added `VFACE` normal flipping and smooth zero-popping light attenuation in `CabaretAnimeToon.shader` and `CabaretAnimeEnv.shader`, and purged orphaned UniVRM folders from `Assets/Models/`.

### *Classic Cabaret* Core Loop, VFX & Typography
- **Authentic *Classic Cabaret* Booth-Zoom Clock Rule & 1-Click Auto-Popup:** `Time.timeScale` stays `1.0` so 3D character animations, blendshapes, and physics play smoothly at 60fps, while the 3-minute shift clock and background booth timers pause cleanly while zoomed into a booth popup; tapping a Help/Trouble/Checkout booth opens the options menu automatically on the first tap.
- **4-Choice Randomized Signals, Bonus Cash & Timeout:** 1 correct + 3 decoy buttons; correct answers award `¥8k–¥45k` bonus cash + `+20` Mood + `+10` HP + Pink Hearts; wrong answers deduct `-18` Mood / `-10` HP; `14s` timeout expires with penalty.
- **Exhaustion, Fatigue & 3-Tier Fever:** Mega-Rich/Long `1.25×` HP drain; `0%` HP Burnout tanks guest mood (`-5.5/s`); angry walk-outs deduct `-12 Fans`; `Lv.1/2/3` Fever targets `2 / 4 / all` active tables with active HP heal; between-shift hostess fatigue (`KOC_Fatigue_<id>`) sets next-shift starting HP (`100% / 85% / 65%`); per-hostess & club sales milestones roll into `ClubEventLogUI.cs`.
- **4-Choice Trouble & 1-Shot Extend / Tier-2 Checkout:** Trouble (`Scold girl / Give apology gift / Protect girl / Send guest home`); Checkout Tier 1 `Extend session?` is a true 1-shot gamble (declining ends checkout immediately at `1.0×` with no second pick); Tier 2 Send-Off (`Give expensive gift / Gracious send off / Give girl a reward / Praise girl`) triggers only after an extended session.
- **VFX & Typography:** Floating Pink Hearts (`♥`) + concentric pink target ring (`◎`), Fever Gold Marquee shimmer + rising golden bokeh orbs, crimson distress burst, sleek Regular-weight TMP typography (`0.00` dilate, `0.032` hairline outline, `14/17/20/38` scale), compact `168×88` booth bubbles, magenta-fuchsia menu highlights, gold `¥` badge, Olive-Gold Guest Preference Preview on floor & checkout, and centered Toast Banners.

---

## 3. Screenshot & Reference Capture Locations

- **Unity Play-Mode QA Captures:** `C:\Users\erics\CabaretClubMobile\QACaptures\` (`qa_20261203_094009.png` – `qa_20261203_094035.png`, plus any new `K`-key captures).
- **Extracted *Classic Cabaret* Reference Frames (122 frames + 6 contact sheets):**
  - `C:\Users\erics\.gemini\antigravity\brain\66577d6d-22ed-49ba-9a81-fdc7980ff3c8\scratch\cabaret_frames\` (`1:24:45–1:27:50`, 62 frames + `sheet_1..3.jpg`)
  - `C:\Users\erics\.gemini\antigravity\brain\66577d6d-22ed-49ba-9a81-fdc7980ff3c8\scratch\cabaret_frames_2\` (`1:36:39–1:39:39`, 60 frames + `sheet_1..3.jpg`)
- **Design & Animation Specs:** `C:\Users\erics\.gemini\antigravity\brain\66577d6d-22ed-49ba-9a81-fdc7980ff3c8\` (`senior_game_designer_directive.md`, `character_and_animation_production_bible.md`, `Classic Cabaret_reference_parity_spec.md`).

---

## 4. Remaining Scope (Next Milestones)

1. **Live Visual QA Verification:** Rebuild scenes in Unity, press Play, and snap `K` captures to verify zero cushion/diamond flicker, crisp typography, Pink Hearts VFX, and natural poses.
2. **Step 6 — 3D Anime UI Portraits:** Render 1:1 3D anime portraits from the locked VRoid bases for `Assets/Resources/Portraits/`.
3. **Step 8 — Full Cast Expansion:** Derive all 26 hostesses and 20 customer archetypes strictly from Pixiv's royalty-free `RawAssets/VRoid/Backup_AvatarSample_A.vrm` & `Backup_AvatarSample_C.vrm` (never alter/redistribute `Hero_Hostess_Sakura.glb`).
4. **Rival Club Boss Sabotage Attacks:** Add periodic boss sabotage events during League VS battles.
5. **Mobile Release Prep:** Android/iOS touch QA, ASTC texture compression (`Max Size = 1024`), and disabling `PlatinumWardrobeCatalog.FreeTestMode`.

---

## 5. Non-Negotiable Engineering Guardrails
1. Always edit `Cabaret3DSceneBuilder.cs` for scene/UI/lighting changes.
2. One `MonoBehaviour` per `.cs` file matching its exact filename.
3. No point-light shadows (`LightShadows.None`); directional light only.
4. Single-owner camera control (`if (!inMode) return;`).
5. Never set `Time.timeScale = 0f` during booth popups (only `PauseMenuUI` pauses time).
6. Never install `com.vrmc.gltf` alongside `com.unity.cloud.gltfast`.
7. Never run `Unity.exe -batchmode` while Unity Editor is open.
