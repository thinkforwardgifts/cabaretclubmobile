# CabaretClubMobile — Riot-Tier Quality Master Game Plan

> **North Star:** Elevate `CabaretClubMobile` to **Riot Games (*Teamfight Tactics* / *Wild Rift* / *Persona 5*) production quality** — sculpted stylized 3D models, hand-painted/baked-AO textures, warm jewel-tone lighting, expressive character life, custom VFX & camera choreography, and bespoke art-directed mobile UI.
> **Toolchain:** Unity 6 (URP `17.6.0`), **Blender `5.3.0`** (now on Windows `PATH`), `ffmpeg`, and custom HLSL shaders.

---

## Foundation Already Completed (`v4.44+`)
- **Audio Overhaul:** 7 original *Yakuza 0*-matched BGM tracks (`-14 LUFS`, including `BossBattle`) + 17 studio-grade SFX (`MUSIC_DIRECTION.md`, `MusicManager.cs`, `ClubAudioEvents.cs`).
- **Fever Showtime Polish:** Time-frozen Renji cut-in pose (`ClubGameManager.cs`, `ShiftHudUI.cs`) + spinning disco ball & synced ceiling/floor disco lights (`ClubDecorManager.cs`, `ClubVFXManager.cs`, `DiscoCausticsDrifter.cs`).
- **URP Lighting & Shader Upgrade:** Active `PostProcessData` (`Renderer3D.asset`), runtime ACES/Bloom/Split-Toning/Vignette Volume + warm tabletop light pools + magenta/cyan jewel accents + grounded contact shadows (`ClubLightingController.cs`), and normal/emission-preserving `CabaretAnimeToon.shader` / `CabaretAnimeEnv.shader` (`CabaretCharacterShaderHelper.cs`).
- **Gameplay Juice & HUD Cleanup:** Arcing coin/heart rewards, `STREAK xN` badge, auto-fading event log (`ClubEventLogUI.cs`), and color-coded table beacons (`Booth3DVisuals.cs`).

---

## The 6-Workstream Master Plan

### Workstream A — Blender 5.3 Club Room & Hero Furniture Remaster *(Highest Visual Impact)*
**Target Assets:** `Assets/Resources/ClubRooms/Blender/*.glb`, `Assets/Models/Furniture/*.glb`, `Assets/Models/Props/*.glb`
**Legacy Reference:** `Archive/LegacyBlenderTools/build_club_sunshine_blender.py`, `generate_furniture_glb.py`

1. **Silhouette & Geometry Upgrade (Blender Python Batch):**
   - Replace sharp/boxy sofa & bar edges with **beveled, tufted leather cushions, curved brass piping, and rounded wood trim**.
   - Upgrade hero props: multi-tiered crystal chandeliers (`Chandelier.glb`), detailed labeled liquor bottles & crystal glassware (`Champagne_Set.glb`, `Prop_Cust_WhiskyGlass.glb`), and faceted mirror-tile disco ball (`Prop_DiscoBall.glb`).
2. **Baked Ambient Occlusion & Gradient Textures:**
   - Bake **Cycles Ambient Occlusion (AO)** + **vertical light-to-dark gradients** directly into every furniture & room albedo texture so crevices, booth corners, and bar undersides have rich sculptural depth instead of flat color.
   - Separate **Roughness / Metallic** maps: glossy leather (`0.55–0.70`), reflective marble (`0.75`), gleaming brass (`0.85+` metallic), and plush matte carpet (`0.15`).
3. **Acceptance Criteria:** Booths, bar, and chandeliers look handcrafted up close in booth-zoom camera without primitive boxy seams.

---

### Workstream B — Blender 5.3 Character Silhouettes & Painted Textures
**Target Assets:** `Assets/Models/Hostesses/Hero_Hostess_Sakura.glb`, `Assets/Models/Customers/*.glb`, `Assets/Resources/Props3D/PlatinumStyling/*.glb`, `Assets/Textures/PBR/*`
**Legacy Reference:** `Archive/LegacyBlenderTools/build_hero_pair.py`, `build_cabaret_roster.py`, `generate_character_pbr.py`

1. **Hair & Outfit Sculpting:**
   - Refine stiff hair caps into **layered, tapered hair strands/clumps** with clean silhouette breaks.
   - Add **tailored cloth-fold sculpting, dress pleats, lapels, cuffs, and jewelry depth** so 3D hostesses & guests match your 2D anime portraits (`Assets/Resources/Portraits/`).
2. **Hand-Painted / Stylized Character Textures:**
   - **Faces & Eyes:** Multi-layered painted irises with crisp specular catchlights, warm skin subsurface/cheek-blush gradients, and soft nose/chin shading.
   - **Outfits:** Baked crevice AO + top-to-bottom value gradients + sequin/silk normal detail (`gown_satin_normal.png`).
3. **Acceptance Criteria:** Side-by-side in Dressing Room and Booth Zoom, 3D hostesses feel like true 3D versions of their 2D anime portraits.

---

### Workstream C — Expressive Animation & Living Club Floor
**Target Files:** `Assets/Animations/Cabaret*.controller`, `Assets/Scripts/Floor/CabaretVrmPoseDriver.cs`, `Assets/Scripts/Floor/Booth3DVisuals.cs`

1. **Facial Life & Blendshapes:**
   - Natural randomized **eye blinking**, warm **smile/laugh** on good matches, **surprised/delighted** on gifts/champagne, and **annoyed brow** on rowdy events.
2. **Conversational & Prop Choreography:**
   - Seated hostesses & guests lean in, toast/clink glasses, pour drinks, and wave naturally—eliminating stiff mannequin loops.
3. **Secondary Motion:**
   - Subtle spring/sway on hair tails, dress hems, and accessories during walk-ins, turns, and Fever cheering.

---

### Workstream D — Custom VFX Art & Camera Choreography
**Target Files:** `Assets/Scripts/Floor/ClubVFXManager.cs`, `Assets/Scripts/Floor/Club3DCameraController.cs`, `Assets/Scripts/Floor/ClubLightingController.cs`

1. **Custom Painted VFX Sprites (Replace Soft Circles):**
   - Generate crisp **4-point anime sparkles, gold yen coins, faceted hearts, ribbon trails, and expanding shockwave rings** for Fever bursts, table payouts, and hand-signal streaks.
2. **Camera Polish & Depth of Field:**
   - Add subtle **URP Depth of Field** (softly defocusing far back-wall edges during gameplay & booth zooms) so foreground booths pop with cinematic clarity.
   - Add subtle **camera micro-punch / shake** on VIP arrivals, champagne cork pops, and Rival Boss entrances.

---

### Workstream E — Bespoke Riot-Style Mobile UI Redesign
**Target Files:** `Assets/Scripts/UI/ShiftHudUI.cs`, `Assets/Scripts/UI/BoothWorldHUD.cs`, `Assets/Scripts/UI/CabaretMenuChrome.cs`, `Assets/Resources/UI/`

1. **Custom Art-Directed Frames & Icons:**
   - Replace generic 9-slice rectangles (`Studio_HairlineBox`) with **custom-illustrated art-deco / neon cabaret frames**, chamfered metallic corners, and bespoke icons for every trait (`Bold`, `Elegant`, `Sweet`, `Playful`), hand signal, and drink.
2. **Shader-Animated Meters & Spring Motion:**
   - Add scrolling **liquid/energy shimmer** inside the Showtime and Boss Battle bars, plus **1.08× → 1.0× spring overshoot** on all popups, modals, and roster cards.
3. **Floor Readability:**
   - Keep floating table pills ultra-compact so 80%+ of the screen showcases the warm, colorful 3D club floor.

---

### Workstream F — Mobile Performance & 60 FPS Budget
**Target Files:** `Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer3D.asset`

1. **Draw-Call & Texture Optimization:**
   - Audit texture compression/mipmaps (`ASTC` on mobile, `2K` max on hero rooms, `1K` on props), enable **SRP Batcher + GPU Instancing** on booth/chair materials, and cap real-time shadow casters so mobile devices hold a locked **60 FPS** with Bloom & SSAO active.

---

## Recommended Execution Order
1. **Workstream A** (Blender Club Room & Booths — biggest immediate scene transformation)
2. **Workstream B** (Blender Hostesses & Customers — fixes character silhouettes & face/outfit quality)
3. **Workstream D** (Custom VFX Sprites + Depth of Field + Camera Polish)
4. **Workstream C** (Expressive Facial Blendshapes & Prop Animations)
5. **Workstream E** (Bespoke Riot-Style UI Frames, Icons & Spring Motion)
6. **Workstream F** (Mobile 60 FPS Profiling & Asset Compression Pass)
