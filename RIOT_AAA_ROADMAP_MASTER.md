# Cabaret Club Mobile — Riot Games 200-Staff AAA Studio Master Plan

**Goal:** Elevate every un-tuned or foundational gameplay, audio, narrative, economy, and customization system in `CabaretClubMobile` to **Riot Games / 2026 AAA Mobile Production** readiness.  
**Current Baseline:** Core 3D Floor, `121` Character GLBs, `11` Club Rooms, URP Shaders/VFX, Sub-Canvas UI, Procedural 2026 Animations, and `6` Bar/Cigar 3D Props are built and passing CI (`EM: 5/5`, `PM: 1/1`, `CabaretBuildGates: 0 errors`).  
**Scope of This Plan:** The 8 major pillars below cover every system that still needs full AAA studio polish.

---

## Progress Notes (Completed & Verified in Unity `6000.6.11f1`)
- **2026 Animation Suite & Dynamic Bar/Cigar Props (`100%`):** `CabaretVrmPoseDriver.cs`, `TableController.cs`, `Booth3DVisuals.cs`, and `ClubDecorManager.cs` now include `Customer_SmokeCigar` + curling `CigarSmokeWisp` particles, `6` Blender-sculpted Bar/Cigar `.glb` props (`Prop_CubanCigar`, `Prop_Bar_JunmaiSake`, `Prop_Bar_VintageWine`, `Prop_Bar_GoldTequila`, `Prop_Bar_DomChampagne`, `Prop_Bar_CloveCigars`), dynamic VIP/Wealthy booth tables, and live `BackBar_3Bay` shelf stocking (`EM: 5/5`, `PM: 1/1`, `GATE_EXIT:0`).
- **M3: Economy, `Lv.35` Cap & 10-Boss Difficulty Curve (`100%`):** Aligned `MaxLevel => 35` and progressive XP (`80 + lv*20 + lv*lv`, `~15,400 XP` to `Lv.30` by `r9`, `+2` stat & `+6` stamina 5-level milestones), eased `r1–r4` wage/rent overhead, added Bar Stock floor bonuses (`ClubStoreScreen`, `TableController`), added Pre-Shift Rival Boss Intel (`TokyoRegionsScreen`), and wired `troubleRateMult`, `patienceDrainMult`, `feverDrainOnWalkout`, and live `r10` Mizuno rotating-phase pressure (`EM: 5/5`, `PM: 1/1`).
- **M2: Makeup, Hair & Sculpted 3D Dress Studio (`100%`):** Expanded `DressingRoomScreen` to `8` tabs (`Glasses`, `Neck`, `Crown`, `Hairpin`, `Ear`, `Dress`, `Makeup`, `Hair`), sculpted `4` modular 3D Dresses (`Dress_KimonoFurisode`, `Dress_MermaidGala`, `Dress_CocktailSlit`, `Dress_PrincessBallgown`) and `2` modular 3D Hairstyles (`Hair_HighPonytail`, `Hair_ChignonBun`) in Blender 5.3, fixed `IsBackHairRenderer()` across all `8` Platinum models (`PLAT_01..08`), and wired live floor booth + radar stat updates (`EM: 5/5`, `PM: 1/1`).
- **Remaining:** M1 (Music/SFX & Tutorial Spotlight), M4 (Pillars 7–8 Full Date & Cutscene Scripts — in progress), and the `15` queued Division 1 portraits (`task-8731`).

---

## Pillar 1 — Music & Adaptive Audio Architecture (`25 Staff: Composers, Mix Engineers, Audio Programmers`)
**Target Files:** `Assets/Scripts/Audio/MusicManager.cs`, `Assets/Resources/Audio/Music/*.wav`, `Assets/Scripts/Editor/CabaretMobileAssetRules.cs`

### Current Baseline & Gaps
- `7` WAV tracks exist (`BGM_Title_Atmosphere`, `BGM_Club_Main`, `BGM_Makeover_Runway`, `BGM_Shift_FloorLoop`, `BGM_Fever_PartyTime`, `BGM_Boss_RivalBattle`, `STING_Shift_Results`), ~`30 MB` each uncompressed.
- Every shift across all `10` Tokyo regions plays the same single loop; all `10` Rival Bosses share one track; there is no dynamic ducking or intensity layering.

### Studio Deliverables
1. **Horizontal & Vertical Adaptive Layering (`MusicManager.cs`):**
   - **Region-Tiered Shift Themes:** Split shift BGM into 3 distinct musical eras that rotate cleanly across the map:
     - *Bronze/Silver (`r1–r3` Kabukicho/Ikebukuro/Shibuya):* Warm analog bass + smoky alto sax (`112 BPM`).
     - *Gold/Platinum (`r4–r7` Shinbashi/Ueno/Roppongi/Akasaka):* High-energy City Pop synth-brass + slap bass (`120 BPM`).
     - *Diamond/Legend (`r8–r10` Aoyama/Ginza/Penthouse):* Luxury orchestral jazz-house + grand piano (`124 BPM`).
   - **Pre-Fever Tension Build & Beat-Synced Drop:** At `80%+` Fever gauge, layer a subtle percussion hi-hat stem; on `ActivateFever()`, crossfade cleanly into `BGM_Fever_PartyTime` with a `0.35s` riser sweep synced to `SFX_Showtime_Announcer`.
2. **Real-Time Audio Mixer Ducking:**
   - Automatic `-4.5 dB` BGM ducking when `HostessVoiceManager` plays bond/date/cutscene dialogue, and a soft low-pass filter (`1400 Hz`) when pause/checkout/hand-signal popups open.
3. **Mobile Compression & Streaming Rules (`CabaretMobileAssetRules.cs`):**
   - Enforce `AudioClipLoadType.Streaming` + `Vorbis` (`quality: 0.45f`) on all `BGM_*.wav` assets, cutting raw `~185 MB` audio footprint down to `< 22 MB` on Android/iOS.

---

## Pillar 2 — Sound Effects, Foley & Voice Mixing (`20 Staff: Foley Artists, Sound Designers`)
**Target Files:** `Assets/Scripts/Audio/ClubAudioEvents.cs`, `Assets/Scripts/Audio/HostessVoiceManager.cs`, `Assets/Resources/Audio/SFX/*.wav`

### Current Baseline & Gaps
- `24` SFX/Ambience WAVs and `772` voice clips exist, but every `PlayOneShot` plays at fixed `1.0` pitch, causing ear fatigue, and several new 2026 animations lack dedicated foley.

### Studio Deliverables
1. **Pitch & Volume Micro-Variation (`ClubAudioEvents.cs`):**
   - Route repetitive triggers (`SFX_Cash_Tick`, `SFX_UI_Click_Soft`, `SFX_Footstep_Carpet`, `SFX_Glass_Clink_Toast`) through `PlayVaried(clip, vol, pitchMin: 0.94f, pitchMax: 1.06f)` with per-clip `0.06s` cooldown gating so burst payouts never clip.
2. **New 2026 Foley Stems (5 New SFX):**
   - `SFX_Lighter_Spark_Flick.wav`: Crisp metallic Zippo flick + butane whoosh synced to `Hostess_LighterSpark` and `Customer_SmokeCigar`.
   - `SFX_Table_Slam_Heavy.wav`: Low-end mahogany thud + glassware rattle synced to `Customer_Troublemaker_TableSlam`.
   - `SFX_Hostess_LevelUp_Fanfare.wav`: Bright harp/chime chord + warm brass swell when a hostess levels up.
   - `SFX_DressingRoom_FabricSwap.wav`: Crisp silk rustle + sparkle chime when equipping dresses/makeup/accessories.
   - `SFX_BarStock_BottleClink.wav`: Glass bottle clink on marble shelf when restocking or serving VIP drinks.
3. **3D Spatialized Room Ambience:**
   - Blend `AMB_Club_RoomTone_Loop` with camera-zoom-reactive `AMB_Distant_Glassware` (louder when zoomed out over the floor, intimate when zoomed into a booth).

---

## Pillar 3 — Tutorial & First-Time User Experience (FTUE) (`20 Staff: Onboarding Designers, UI Engineers`)
**Target Files:** `Assets/Scripts/UI/TutorialShiftDirector.cs`, `Assets/Scripts/UI/ClubHubScreen.cs`

### Current Baseline & Gaps
- `TutorialShiftDirector` pauses timers and locks taps across 5 Shift 1 beats (`SeatHostess → HandSignal → ResolveTrouble → ActivateFever → Checkout`), but has **no visual spotlight/pulsing arrow** and **no post-Shift 1 Hub tutorial**.

### Studio Deliverables
1. **Animated Visual Spotlight & Target Arrow:**
   - Dim non-target UI/booths (`alpha 0.45`) during each tutorial beat and project a pulsing gold reticle + bouncing finger/arrow directly over the target Booth, Bench Hostess card, Hand Signal answer, and `FEVER` button.
   - Add **fail-safe micro-tooltips** (e.g., if the player taps the wrong hostess trait, show a gentle 1-line hint: *"Try a hostess with higher Talk for this Executive!"*).
2. **3-Step Post-Shift 1 Hub Onboarding (`ClubHubScreen.cs`):**
   - Immediately after Shift 1 ends, guide the player through 3 quick interactive taps:
     1. **Level Up / Recover** a tired cast member in `HostessLineup`.
     2. **Unlock & Stock `Junmai Sake`** in `BarStock` (showing it appear on `BackBar_3Bay`).
     3. **Scout & Challenge Kabukicho Rival (`r1`)** on the Tokyo Map.

---

## Pillar 4 — Economy, Leveling, Yen & Bar Margin Tuning (`25 Staff: Systems Designers, Data Analysts`)
**Target Files:** `Assets/Scripts/Core/ClubProgressionManager.cs`, `Assets/Scripts/Floor/TableController.cs`, `Assets/Scripts/UI/ClubStoreScreen.cs`

### Current Baseline & Gaps
- Early/late Yen sinks, hostess XP curves, and Bar wholesale-to-retail margins haven't been tuned as a unified 10-region economy.

### Studio Deliverables
1. **10-Region Yen & Sink Curve Rebalance:**
   - **Early Game (`r1–r3`):** Ensure Shift 1–3 net profits reliably fund `sake` (`¥30,000`), first `SpecialTraining` session, and `decor` Lv.1–2 without dead-end bankruptcy or forced grinding.
   - **Mid/Late Game (`r4–r10`):** Scale `decor`, `ambiance`, `sound`, and `spa` upgrade costs exponentially (`Lv.1–10`) alongside `MegaRich` / `VIP` champagne bonuses (`¥120,000+`) so Ginza Penthouse (`r10`) remains a meaningful strategic economy test.
2. **Hostess XP, Stat Growth & Fatigue Curve:**
   - Smooth XP curve from `Lv.1 → Lv.50` so Platinum headliners and recruited Archetype hostesses gain clear milestone spikes every 5 levels (`+Trait Rank`, `+Max Stamina`, `+Skill Charge`).
   - Add **Live Level-Up Celebration** (`SFX_Hostess_LevelUp_Fanfare` + stat delta popups in `EndShiftLedgerView`) so every level feels tangible.
3. **Bar Stock Risk-Reward Loop:**
   - Give each stocked item (`sake`, `wine`, `tequila`, `champagne`, `clove`, `cuban`) a visible **Mood Boost + Tip Multiplier** in `ClubStoreScreen` (e.g., *Cuban Cigars: +25% VIP Patience & +¥40,000 sell price*) so restocking feels tactical, not just a tax.

---

## Pillar 5 — Boss Fights & Difficulty Curve (`r1–r10`) (`25 Staff: Combat/Encounter Designers, Gameplay Programmers`)
**Target Files:** `Assets/Scripts/Core/ClubGameManager.cs`, `Assets/Scripts/Core/ClubProgressionManager.cs`, `Assets/Scripts/UI/RivalVsBarUI.cs`, `Assets/Scripts/Floor/TableController.cs`

### Current Baseline & Gaps
- Rival leagues `r1–r10` exist (`Taro` → `Mizuno`) with `RivalVsBarUI` and `r4`/`r8` double-signal rush, but most bosses play nearly identically.

### Studio Deliverables
1. **10 Distinct Rival Boss Mechanics (`activeRivalGimmick`):**
   - `r1 Kabukicho (Taro)`: Rookie Trouble Surge (2 guaranteed rowdy guests to test conflict resolution).
   - `r2 Ikebukuro (Kenji)`: Fast-Drink Rush (higher drink order frequency, lower patience window).
   - `r3 Shibuya (Kuroki)`: Trendsetter Critics (heavy penalty on mismatched hostess dress/traits).
   - `r4 Shinbashi`: Double-Signal Rush (back-to-back hand signals on VIP tables).
   - `r5 Ueno (Kanzaki)`: Group Party Wave (high stamina drain across all booths simultaneously).
   - `r6 Roppongi (Ren)`: High-Roller Showcase (MegaRich guests demanding `Champagne` & `Cuban` stock).
   - `r7 Akasaka (Saeki)`: Executive Scrutiny (faster mood decay if signals take `> 6s`).
   - `r8 Aoyama (Ryota)`: Fever Pressure (rival club steals Fever momentum if any guest walks out unhappy).
   - `r9 Ginza (Daigo)`: Triple-VIP Crunch (concurrent VIP + Golden Critic + Double-Signal pressure).
   - `r10 Penthouse Final (Mizuno)`: **Grand Prix Medley** (alternating phases across the shift with dramatic boss taunts & `RivalVsBarUI` clashes).
2. **Pre-Shift Boss Scouting Card:**
   - Before starting a Boss Battle, show a 3-bullet **"Rival Intel"** card (*Boss Gimmick*, *Recommended Hostess Traits*, *Recommended Bar Stock*) so defeats feel fair and strategic.

---

## Pillar 6 — Makeup & Dressing Room Expansion (Including Platinum Dress Swaps!) (`35 Staff: 3D Character Artists, Tech Artists, UI Designers`)
**Target Files:** `Assets/Scripts/UI/DressingRoomScreen.cs`, `Assets/Scripts/UI/DressUpStageController.cs`, `Assets/Scripts/Core/HostessData.cs`, `Assets/Scripts/Floor/Booth3DVisuals.cs`

### Current Baseline & Gaps
- `DressingRoomScreen.cs` currently only swaps **5 accessory slots** (`Glasses`, `Neck`, `Crown`, `Hairpin`, `Ear`).
- **Missing:** Players **cannot change Platinum hostesses' dresses, hairstyles, or makeup**, and cannot see custom looks carry over seamlessly onto the 3D cabaret floor!

### Studio Deliverables
1. **Platinum & Headliner Dress / Gown Swap System (`DressSlot`):**
   - Add a **`Dress / Gown`** tab to `DressingRoomScreen.cs` alongside `Glasses`, `Neck`, `Crown`, `Hairpin`, `Ear`, `Hair`, and `Makeup`.
   - **6+ Unlockable Dress Silhouettes & Luxury Colorways per Platinum Girl:**
     - *Signature Canon Gown* (default)
     - *Midnight Velvet Slit Dress* (Obsidian & Gold)
     - *Crimson Satin Cocktail Dress* (Ruby & Pearl)
     - *Ginza White Pearl Gala* (Champagne Ivory & Sequins)
     - *Modern Kimono-Fusion Furisode* (Sakura & Indigo)
     - *Royal Emerald Evening Gown* (VIP Unlock)
   - **3D Pipeline (`DressUpStageController` + `Booth3DVisuals`):** Author modular dress mesh/material variants in Blender 5.3 matching the exact VRoid armature, save to `Assets/Resources/Dresses/` or per-hostess material presets, and apply the equipped `equippedDressId` **both on the Dressing Room turntable AND live on the cabaret floor booths**!
2. **Makeup Studio (`Lipstick`, `Eyeshadow`, `Blush & Shimmer`):**
   - Live shader/material tinting (`CabaretAnimeToon.shader` / face texture overlay) for:
     - *Lipstick:* Classic Rose, Crimson Velvet, Coral Gloss, Plum Wine, Nude Pearl.
     - *Eyeshadow & Liner:* Smoky Charcoal, Gold Shimmer, Sakura Pink, Midnight Blue.
     - *Cheek Blush & Highlighter:* Soft Peach, Rosy Flush, Champagne Glow.
3. **Hairstyle & Hair Color Variants (`HairSlot`):**
   - Updo Chignon, Side-Swept Waves, Sleek High Ponytail, Twin-Braid Crown — with optional dye highlights (Platinum Blonde, Cherry Wine, Midnight Violet, Chestnut).
4. **Live Stat & Trait Synergy:**
   - Every Dress, Makeup, and Hairstyle combination updates `Gorgeous / Cute / Sexy / Elegant` tags in real time on the Dressing Room radar chart and grants bonus match scores with matching customers on the floor.

---

## Pillar 7 — Hostess Date Storylines & Bond Arcs (`25 Staff: Narrative Designers, Dialogue Writers, Voice Directors`)
**Target Files:** `Assets/Audio/Dates/`, `Assets/Scripts/UI/SpecialTrainingScreen.cs`, `Assets/Scripts/Core/ClubProgressionManager.cs`

### Current Baseline & Gaps
- `Bond_hos_*` and `ST*` audio files exist (`772` voice clips), and `SpecialTrainingScreen` handles training/dates, **but** the narrative arcs, branching dialogue choices, and post-date emotional payoffs need full Riot-level character depth.

### Studio Deliverables
1. **3-Chapter Personal Date Arcs for All 8 Platinum Headliners:**
   - **Chapter 1 (Lv.10 Bond — *After-Hours Coffee / Walk*):** Casual off-duty side, revealing why she works at the club and her personal dream.
   - **Chapter 2 (Lv.20 Bond — *Personal Crisis / Crossroads*):** A rival poacher, family pressure, or self-doubt — player chooses from 3 nuanced dialogue responses (`Empathetic`, `Playful`, `Ambitious`) with unique voiced reactions.
   - **Chapter 3 (Lv.30 Bond — *Roofline / Private Toast Finale*):** Unlocks her **Signature Platinum Gown** (`DressingRoom`), permanent `+15% Fever Aura`, and a heartfelt voiced CG/cutscene finale.
2. **Archetype Hostess Mini-Dates:**
   - Quick 4-line voiced café/ramen-stand dates for recruited Archetype girls (`arch_h01..33`) that build loyalty and grant small permanent stat boosts.

---

## Pillar 8 — Main Story & Rival Boss Cutscenes (`25 Staff: Cinematics Directors, Storyboard Artists, Localization`)
**Target Files:** `Assets/Scripts/UI/StorylineCutscenePlayer.cs`, `Assets/Scripts/UI/OpeningShiftCutscene.cs`, `Assets/Audio/Cutscenes/`

### Current Baseline & Gaps
- `RivalLeagueData` has 1-sentence `storyIntro` and `storyVictory` strings, and `StorylineCutscenePlayer` / `CutsceneStreamCache` plays chapter videos, **but** the dramatic pacing, rival banter, and mid-campaign stakes can be elevated into a cohesive Tokyo nightlife saga.

### Studio Deliverables
1. **Act I–III Overarching Campaign Narrative (`10` Chapters, `r1–r10`):**
   - **Act I (`r1–r3` — *Backstreet Survival*):** Rebuilding a struggling Shinjuku club from debt while winning over your first loyal regulars and confronting small-time turf rivals.
   - **Act II (`r4–r7` — *The Neon Circuit*):** Corporate sabotage, VIP critic scandals, rival clubs poaching staff, and earning respect across Shinbashi, Roppongi, and Akasaka.
   - **Act III (`r8–r10` — *Crown of Ginza*):** High-stakes media spotlight, betrayals resolved, all 8 Platinum headliners united, and the final showdown against **Mizuno** atop Ginza Penthouse.
2. **Dynamic Pre-Boss & Post-Boss Confrontation Beats:**
   - Animated 2D/3D split-screen **Rival Face-Off** (`VS` banner + voiced taunt) before every Boss Shift, and a **Victory Champagne Toast** aftermath card showing your conquered district turning gold on the Tokyo Map.
3. **Cutscene Skip, Replay Gallery & Subtitle Polish:**
   - Crisp `Skip` button, chapter replay gallery from the Office/Hub, and studio-formatted subtitles timed cleanly to voice lines.

---

## Summary Execution Order (Recommended Milestones)
| Milestone | Focus | Key Impact |
|---|---|---|
| **M1: Audio & Onboarding** | Music ducking/Vorbis + 5 new Foley SFX + Tutorial Spotlight | Immediate AAA game feel & retention |
| **M2: Platinum Dressing Room** | Dress/Gown swaps (Platinum + Headliners) + Makeup + Hair slots | Huge player expression & monetization/progression hook |
| **M3: Economy & Bosses** | 10-region Yen/XP balance + 10 distinct Rival Boss mechanics | Deep strategic replayability through Ginza `r10` |
| **M4: Dates & Cutscenes** | 3-chapter Platinum Date arcs + Act I–III Boss confrontations | Emotional attachment & Riot-grade polish |
