# CabaretClubMobile — Music Direction & *Yakuza 0* Sonic Blueprint (100% Original)

> **Goal:** Match the exact **1988 Japanese Bubble-Era Cabaret energy, instrumentation, groove, and emotional arc** of *Yakuza 0*’s Cabaret Club Czar soundtrack **using 100% original compositions** (zero copied melodies, zero sampled audio, zero copyright risk).
> **Runtime Controller:** [`MusicManager.cs`](Assets/Scripts/Audio/MusicManager.cs) (`Assets/Resources/Audio/Music/`).

---

## 1. Deep-Dive Listening Audit: *Yakuza 0* Cabaret OST vs. Our Current In-Game Music

This section documents what *Yakuza 0*’s tracks **actually sound like** instrument-by-instrument, contrasted directly against what our **current `.wav` files** in `Assets/Resources/Audio/Music/` actually sound like.

### A. What *Yakuza 0*’s Cabaret Soundtrack Actually Sounds Like

1. **Title / Lounge Theme — *"Fake Love"***
   - **True Genre & Tempo:** **112–116 BPM** glossy late-80s **Japanese City Pop / Adult Contemporary R&B-Disco** (NOT sleepy slow jazz).
   - **Intro & Texture:** Opens with shimmering **Yamaha DX7 FM bell-pad swells**, glossy **analog synth-string sweeps**, and a crisp **gated-reverb snare crack**.
   - **Drums & Bass:** Tight, punchy 1980s **drum machine pocket** (gated snare on 2 & 4, dry-punchy kick, steady 16th-note closed hi-hat) locked to a **syncopated, rubbery synth-bass / fingerstyle electric bass** that keeps your head nodding.
   - **Harmony & Leads:** Wide, expensive **major-7th / minor-9th / sus4** chords on **DX7 electric piano + warm Juno-style pads**, subtle **clean chorus rhythm guitar** chanks, and expressive **vocal-like lead hooks** (bright synth-brass / soulful sax fills answering the main melody).
   - **Emotional Feel:** Bittersweet, neon-soaked, expensive, romantic—2:00 AM Ginza skyline luxury.

2. **Makeover / Dressing Room — *"As You Like"***
   - **True Genre & Tempo:** **105–108 BPM** dreamy, sparkling **1980s Japanese Idol-Pop / Sophisti-Pop R&B** (mid-tempo sway, NOT frantic 122 BPM).
   - **Intro & Texture:** Twinkling **celesta / FM bell-tree glissando**, warm **80s orchestral synth-string swells**, and lush **plate reverb**.
   - **Drums & Bass:** Big, **pillowy-yet-punchy 80s gated snare**, crisp tambourine/shaker accents, and a **smooth, melodic gliding bassline** (fretless/synth hybrid).
   - **Harmony & Leads:** Shimmering **DX7 electric piano**, delicate **harp/bell arpeggios**, muted clean guitar picking, and soaring, romantic chorus lifts.
   - **Emotional Feel:** Glamorous, affectionate, stylish—dressing up a hostess feels like a **luxury 80s fashion montage**, not a hyperactive arcade menu.

3. **Main 3-Minute Floor Shift — *"Customer Creed"***
   - **True Genre & Tempo:** **134–138 BPM** high-octane **Japanese Jazz-Fusion / Sega AM2 Arcade Funk-Rock** (think *Casiopea* / *T-Square*).
   - **Intro & Texture:** Explosive **unison synth-brass + slap-bass stab** with a rapid **snare drum roll** and **shimmering synth riser** launching straight into the groove.
   - **Drums & Bass:** Relentless, **tight live-style fusion drums** (snappy snare, busy 16th-note hi-hats, punchy kick, crisp tom fills every 4–8 bars) + **aggressive, hyper-melodic slap bass** popping octaves and chromatic runs.
   - **Harmony & Leads:** **Punchy live brass + unison synth-brass** firing sharp, syncopated staccato horn riffs, trading phrases with **overdriven jazz-fusion electric guitar licks** and **bright acoustic/FM piano comping**.
   - **Emotional Feel:** Breathless, propulsive hustle—keeps adrenaline high across a full **3-minute shift** while juggling 6 tables, hand signals, and champagne orders.

4. **Showtime / Fever Mode — *"Fever ☆ Time"***
   - **True Genre & Tempo:** **136–140 BPM** massive **90s Eurodance / Hi-NRG Club Euphoria**.
   - **Drums & Bass:** Pounding **four-on-the-floor club kick**, crisp **offbeat open hi-hats**, **909-style handclaps**, and a **relentless pumping offbeat/octave synth-bass**.
   - **Harmony & Leads:** Huge **staccato rave/house piano & brassy synth stabs**, **soaring supersaw / bright FM lead arpeggios**, **white-noise sweep risers**, and glittering high-octave bell sequences.
   - **Emotional Feel:** Pure champagne-popping VIP club euphoria—an unmistakable gear-shift above the regular floor loop.

5. **Rival Boss Battle — *"Interplanetary Spark"***
   - **True Genre & Tempo:** **138–142 BPM** urgent, minor-key **Synth-Funk / Hard-Driving Disco-Rock**.
   - **Drums & Bass:** Breakneck disco-rock drums with driving 16th-note hats and **hyper-active slap bass**.
   - **Harmony & Leads:** Crunchy **overdriven funk-rock guitar riffs**, dramatic **minor-key synth-brass hits**, and **glittering arpeggiated synth leads** that scream *"final showdown."*

---

### B. Audit of Our Current In-Game Tracks (Why They Don't Work)

| Current File | What It Actually Sounds Like | Why It Misses the *Yakuza 0* Mark |
|---|---|---|
| `BGM_Title_Atmosphere.wav` | Syrupy 80s synth-bell ballad intro into **slow (~76 BPM) smooth-jazz elevator muzak** with a **cheesy MIDI-sounding alto sax** and stiff drum-machine rimshots. | Feels like a sleepy hotel lobby / wedding reception instead of glossy, rhythmic ~114 BPM 80s City Pop (*Fake Love*). |
| `BGM_Club_Main.wav` | Bright **1990s daytime TV / Weather Channel corporate smooth-jazz** brass intro into polite, bloodless fusion guitar noodling over bell-piano and shakers. | Sounds like a sterile corporate menu / Mario Kart lobby—zero 1988 Tokyo nightlife cool or warmth. |
| `BGM_Makeover_Runway.wav` | Fast (~122 BPM) **generic anime idol / mall commercial nu-disco** with choppy vocoder-like synth stabs and slap bass. | Too frantic and generic; misses the dreamy, mid-tempo (~106 BPM) 80s R&B luxury shimmer of *As You Like*. |
| `BGM_Shift_FloorLoop.wav` | Weird lo-fi marimba/steel-drum intro into **corny 70s/80s sitcom / retro arcade funk** with thin, plasticky slap bass and cheesy brass hits. | Lacks the explosive, live-feeling **136 BPM Japanese jazz-fusion + overdriven guitar + brass** drive of *Customer Creed*. |
| `BGM_Fever_PartyTime.wav` | Thin **90s mall-aerobics Eurobeat** with overly polite, plastic brass stabs and a cheesy major-key anime-opening bounce. | Needs massive, pounding **club kick + pumping octave synth-bass + euphoric rave piano/supersaw hooks** like *Fever ☆ Time*. |
| `STING_Shift_Results.wav` | Short, generic **Nintendo Wii / retro game-show** brass & chime jingle. | Needs a crisp **big-band jazz-fusion horn hit + cascading Rhodes/harp flourish** resolving on a rich **maj7** chord. |

---

## 2. Complete Tracklist & Game Mapping (What We Need)

### Core Tracks (Already Wired in `MusicManager.cs`)
1. **`BGM_Title_Atmosphere.wav`** (`MusicMood.Title`) — Title Screen
2. **`BGM_Club_Main.wav`** (`MusicMood.ClubMain`) — Pre-Shift Hub, Regions, Scout, Bar, Upgrades, Store
3. **`BGM_Makeover_Runway.wav`** (`MusicMood.Makeover`) — Hostess Dressing Room & Styling
4. **`BGM_Shift_FloorLoop.wav`** (`MusicMood.ShiftFloor`) — Standard 3-Minute Floor Shift
5. **`BGM_Fever_PartyTime.wav`** (`MusicMood.FeverParty`) — Showtime / Fever Mode
6. **`STING_Shift_Results.wav`** (`PlayResultsSting()`) — End-of-Shift Ledger (4–6 sec one-shot)

### Recommended New Tracks / Cues (To Complete the Experience)
7. **`BGM_Boss_RivalBattle.wav`** *(Recommended `MusicMood.BossBattle`)* — Plays during **District Rival Boss Battles** so Club Ember / Five Stars showdowns feel urgent and distinct from normal shifts.
8. **`BGM_Club_Main_Night.wav`** *(Optional Phase 2)* — Alternate late-game hub theme once the player unlocks higher-tier Ginza districts.
9. **`STING_Hostess_Join.wav`** *(Optional 3-sec one-shot)* — Warm, sparkly City-Pop chime + brass swell when recruiting a Platinum/Gold hostess or winning a Rival District.

---

## 3. Original Composition Blueprints & Generation Prompts (Zero Stealing)

> **Rule for Originality:** Every prompt below specifies the **exact era (1988 Tokyo Bubble Era), BPM, drum architecture, bass articulation, keyboard/guitar/brass patches, harmonic color (maj7 / m9 / 13th), and mix space**—while keeping all melodies and chord progressions **100% newly composed** and **instrumental** (using expressive alto/tenor sax, synth-brass, or Rhodes for lead hooks instead of vocals so loops stay clean during gameplay).

### Track 1 — `BGM_Title_Atmosphere.wav` *(Title Screen — "Fake Love" Energy)*
- **Target:** `114 BPM` | **Key feel:** Lush, bittersweet minor-9th / major-7th City Pop
- **Sonic Blueprint:**
  - **Intro (2–4 bars):** Shimmering DX7 FM bell-pad swell + glossy analog synth-string sweep + gated-reverb snare pickup.
  - **Drums:** Crisp 1988 LinnDrum/TR-style snare with lush gated plate reverb on 2 & 4, tight punchy kick, steady 16th-note closed hi-hat.
  - **Bass:** Syncopated, rubbery 80s analog synth-bass doubled subtly with warm fingerstyle electric bass.
  - **Keys & Guitar:** Wide DX7 electric piano + warm Juno chorus pads playing rich maj7/m9 voicings; clean chorus-drenched Stratocaster rhythm chanks.
  - **Lead Hook:** Silky, expressive **alto saxophone** (realistic breath & vibrato, NOT thin MIDI) trading phrases with bright **80s synth-brass** counter-melodies.
- **Ready-to-Use Prompt:**
  > `Original instrumental 1988 Japanese City Pop and glossy Tokyo R&B-disco track, 114 BPM, bittersweet neon-lit Ginza midnight atmosphere. Opens with shimmering DX7 FM bell-pad swells and analog synth-string sweeps into a tight 1980s drum machine groove with crisp gated-reverb snare on 2 and 4 and steady 16th-note hi-hats. Rubbery syncopated 80s synth-bass locked with warm fingerstyle electric bass, lush DX7 electric piano and Juno chorus pads playing sophisticated major-7th and minor-9th jazz-pop chords, clean chorus-treated funk rhythm guitar chanks, and an expressive realistic alto saxophone carrying a memorable soulful lead melody answered by warm synth-brass swells. High-fidelity analog studio mix, wide stereo, seamless loop, no vocals.`

---

### Track 2 — `BGM_Club_Main.wav` *(Club Hub / Office / Menus — Smooth City-Pop Groove)*
- **Target:** `102 BPM` | **Key feel:** Warm, confident, sophisticated VIP lounge
- **Sonic Blueprint:**
  - **Drums:** Crisp tight live-studio rimshot/snare pocket with subtle brush/shaker 16ths and warm kick—never stiff or robotic.
  - **Bass:** Melodic, bouncing fingerstyle electric bass (warm round low-end, tasteful octave fills).
  - **Keys & Guitar:** Warm Fender Rhodes + subtle DX7 tine sparkles playing smooth jazz-pop extensions; clean Nile-Rodgers-style muted funk guitar comping on the offbeats.
  - **Lead Hook:** Velvet **muted trumpet** or **warm tenor sax** playing restrained, classy phrases with plenty of breathing room so players can read stats and manage lineups comfortably.
- **Ready-to-Use Prompt:**
  > `Original instrumental 1988 Tokyo bubble-era City Pop and upscale Ginza VIP lounge groove, 102 BPM, classy, confident, and stylish without any cheesy smooth-jazz sax clichés. Tight live studio drums with crisp rimshot snare, subtle shaker 16th-notes, and warm kick; melodic bouncy fingerstyle electric bassline; warm Fender Rhodes electric piano playing rich major-7th and minor-9th chords; clean muted funk rhythm guitar comping; and tasteful restrained muted trumpet and warm analog synth-pad fills. Expensive late-night Tokyo hotel lounge vibe, warm analog tape saturation, zero ear fatigue for long menu sessions, seamless loop, no vocals.`

---

### Track 3 — `BGM_Makeover_Runway.wav` *(Dressing Room — "As You Like" Energy)*
- **Target:** `106 BPM` | **Key feel:** Dreamy, sparkling, romantic 80s glam
- **Sonic Blueprint:**
  - **Intro:** Twinkling celesta / FM bell-tree cascade + warm 80s synth-string swell.
  - **Drums:** Big, pillowy-yet-punchy **80s gated-reverb snare**, crisp tambourine & light claps, steady mid-tempo bounce.
  - **Bass:** Warm, melodic gliding fretless/synth hybrid bassline.
  - **Keys & Guitar:** Shimmering DX7 electric piano, delicate harp/bell arpeggios, sparkling clean arpeggiated guitar, and lush sweeping synth strings in the chorus.
  - **Lead Hook:** Bright, joyful **bell-synth + warm sax/flute** duet hook that feels glamorous, flirty, and fashion-forward.
- **Ready-to-Use Prompt:**
  > `Original instrumental 1988 Japanese Idol-Pop and dreamy 80s sophisti-pop R&B ballad-groove for a luxury cabaret dressing room, 106 BPM. Opens with sparkling celesta bell-tree glissando and warm analog string swells. Big pillowy 80s gated-reverb snare, crisp tambourine accents, smooth gliding melodic fretless-and-synth bassline, shimmering DX7 electric piano, delicate harp arpeggios, clean chorus-treated guitar picking, and lush sweeping 80s strings. Bright glamorous bell-synth and warm expressive sax-flute melody evoking a romantic 1980s Tokyo fashion montage. Lush plate reverb, polished vintage studio mix, seamless loop, no vocals.`

---

### Track 4 — `BGM_Shift_FloorLoop.wav` *(3-Minute Shift Floor — "Customer Creed" Energy)*
- **Target:** `136 BPM` | **Key feel:** Propulsive, joyful, high-stakes Japanese Jazz-Fusion
- **Sonic Blueprint:**
  - **Intro:** Explosive unison **brass + slap-bass hit** with a crisp snare roll launch.
  - **Drums:** Energetic, tight **live Japanese jazz-fusion drums**—snappy acoustic snare, driving 16th-note hi-hats, punchy kick, dynamic tom fills every 8 bars.
  - **Bass:** Aggressive, hyper-melodic **slap & pop electric bass** with crisp octave leaps and chromatic turnarounds.
  - **Harmony & Leads:** Punchy **live horn section + bright synth-brass** playing sharp syncopated stabs, trading exhilarating lead phrases with **overdriven jazz-fusion electric guitar** (Casiopea / T-Square style) and bright acoustic/FM piano chord stabs.
  - **Arrangement:** Clear A/B/C sections across 64 bars so a full **3-minute shift** feels exhilarating from start to finish without monotonous 4-bar repetition.
- **Ready-to-Use Prompt:**
  > `Original instrumental 1980s Japanese Jazz-Fusion and Sega arcade funk-rock inspired by Casiopea and T-Square, 136 BPM, urgent high-energy bustling luxury nightclub floor atmosphere. Explosive brass and slap-bass intro hit with snare roll, launching into tight live fusion drums with snappy acoustic snare, relentless 16th-note hi-hats, and crisp tom fills. Aggressive melodic slap-and-pop electric bassline, bright acoustic and DX7 electric piano chord comping, punchy live brass horn section and synth-brass staccato riffs trading high-energy lead hooks with overdriven jazz-fusion electric guitar licks. Propulsive, thrilling, clean punchy studio mix with zero harshness, multi-section arrangement for a 3-minute gameplay loop, seamless loop, no vocals.`

---

### Track 5 — `BGM_Fever_PartyTime.wav` *(Showtime / Fever — "Fever ☆ Time" Energy)*
- **Target:** `138 BPM` | **Key feel:** Peak champagne-popping 90s Eurodance / Hi-NRG euphoria
- **Sonic Blueprint:**
  - **Drums:** Pounding **four-on-the-floor club kick**, crisp **offbeat open hi-hats**, bright **909 claps**, and tambourine shimmer.
  - **Bass:** Relentless **pumping offbeat & octave 90s Eurodance synth-bass**.
  - **Synths & Leads:** Massive **staccato rave/house piano chords**, **bright brassy synth-fanfare stabs**, **soaring euphoric supersaw / FM arpeggio lead**, and sweeping white-noise risers on turnarounds.
- **Ready-to-Use Prompt:**
  > `Original instrumental 1990s Japanese Eurodance and Hi-NRG club anthem, 138 BPM, explosive champagne-popping VIP party euphoria. Pounding four-on-the-floor club kick drum, crisp offbeat open hi-hats, punchy 909 handclaps, and a relentless pumping octave synth-bassline. Bright staccato 90s house piano chords, massive celebratory synth-brass fanfare stabs, soaring euphoric supersaw and FM bell arpeggio lead hooks, and exciting white-noise sweep risers. Huge wide club-ready stereo mix, instant adrenaline burst, seamless high-energy loop, no vocals.`

---

### Track 6 — `BGM_Boss_RivalBattle.wav` *(Rival Boss Battle — "Interplanetary Spark" Energy)*
- **Target:** `140 BPM` | **Key feel:** Urgent, minor-key, competitive Synth-Funk / Disco-Rock
- **Sonic Blueprint:**
  - **Drums & Bass:** Breakneck disco-rock drums with driving 16th-note hi-hats and **ferocious slap bass**.
  - **Guitars & Synths:** Crunchy **overdriven funk-rock electric guitar** riffs, dramatic **minor-key synth-brass hits**, and **glittering fast synth arpeggios** that create high-stakes rivalry tension.
- **Ready-to-Use Prompt:**
  > `Original instrumental high-stakes Japanese arcade synth-funk and minor-key disco-rock boss battle theme, 140 BPM. Driving breakneck disco-rock drums with relentless 16th-note hi-hats, ferocious hyper-active slap electric bass, crunchy overdriven funk-rock rhythm guitar riffs, dramatic minor-key brass and synth-brass stabs, and glittering fast analog synth arpeggios. Competitive, urgent, stylish late-80s Tokyo showdown energy, punchy wide studio mix, seamless loop, no vocals.`

---

### Track 7 — `STING_Shift_Results.wav` *(End-of-Shift Victory Sting)*
- **Target:** `132 BPM` | **Duration:** `4–5 seconds` one-shot
- **Ready-to-Use Prompt:**
  > `Short 4-second instrumental 1980s Japanese jazz-fusion victory fanfare stinger, 132 BPM. Crisp punchy live brass horn section chord hit, rapid slap-bass pickup, sparkling ascending Rhodes piano and chime glissando, and warm major-9th champagne lounge chord resolution with clean natural tail fade, no vocals.`

---

## 4. Technical & Integration Rules

1. **Format & Paths:** Export `44.1 kHz`, `16-bit` stereo `.wav` directly to `Assets/Resources/Audio/Music/` with exact filenames matching [`MusicManager.cs`](Assets/Scripts/Audio/MusicManager.cs).
2. **Seamless Loop Prep:** Trim leading/trailing silence to `0` samples on exact bar boundaries (wrap reverb tails into bar 1) so 3-minute shifts never hiccup.
3. **Loudness Matching:** Normalize all `BGM_*` tracks to **`-14 LUFS`** integrated (`-1.0 dBTP` ceiling) so crossfades between `ClubMain` → `ShiftFloor` → `FeverParty` feel smooth while leaving clear headroom for voice lines, cash-register SFX, and hand-signal chimes.
4. **Next Code Hookup (when ready):** Add `BossBattle` to `MusicMood` in [`MusicManager.cs`](Assets/Scripts/Audio/MusicManager.cs) so Rival Club battles automatically trigger `BGM_Boss_RivalBattle.wav`.

---

## 5. Sound Effects (SFX) Audit & *Yakuza 0*-Matched Redesign

Right now, most files in `Assets/Resources/Audio/SFX/` sound like **dry 1990s General MIDI chimes, 8-bit square-wave buzzers, or piercing supermarket cash registers**—which clashes badly with a sleek 1988 Tokyo nightlife aesthetic.

### A. Current SFX Audit (What We Have vs. What *Yakuza 0* Does)

| Current SFX File | What It Currently Sounds Like | What *Yakuza 0* Cabaret Club Does Instead |
|---|---|---|
| `SFX_UI_Click_Soft.wav` | 8-bit NES-style low sine "bloop". | **Crisp, glassy arcade snap** (tight filtered click + subtle warm air tail). |
| `SFX_UI_Confirm_Gold.wav` | Dry General MIDI vibraphone/electric piano 3-note arpeggio. | **Glossy luxury chime** (crystal/vibraphone + warm studio plate reverb). |
| `SFX_Guest_Arrive_Chime.wav` | Loud, dry 1998 Windows-style MIDI marimba arpeggio. | **Warm concierge table chime / soft brass-bell ding** with polite room depth. |
| `SFX_Hostess_Assign_Confirm.wav` | Two dry synth-bell notes ("ding-dong"). | **Silky swoosh + warm tactile lock-in chime** + subtle leather/fabric seat settle. |
| `SFX_Match_Positive_Sting.wav` | Dry MIDI harpsichord/bell arpeggio. | **Sparkling crystal harp/chime flourish** (bright `maj9` shimmer, rewarding & classy). |
| `SFX_Match_Negative_Tone.wav` | Harsh, buzzy 8-bit square-wave game-show buzzer. | **Soft, low muted wood/bass "dull thud"** (clear feedback without feeling like an Atari error). |
| `SFX_Cash_Checkout_Register.wav` | Piercing high-pitched 1990s grocery store *ka-ching!* bell. | **Crisp yen-bill flutter + warm gold-coin cascade + rich mechanical drawer thud**. |
| `SFX_Fever_Activate_Burst.wav` | Cheesy MIDI organ/synth-brass major chord swell. | **Champagne cork *POP!* + sparkling fizz + sweeping disco-synth riser** into the Fever beat. |
| `SFX_Fever_Gauge_Tick.wav` | Dry high MIDI bell ping. | **Rising glassy synth-sparkle tick** (clean, non-fatiguing). |
| `SFX_Trouble_Alert_Soft.wav` | Muffled low thud/pop. | **Urgent muted glass-slam / low warning pulse** so rowdy tables stand out cleanly. |
| `SFX_Timer_Warning_Pulse.wav` | Dry MIDI double-bell ping. | **Tight, subtle studio-clock / rim-tick pulse** for the final 10–15 seconds. |
| `SFX_Showtime_Announcer.wav` | Japanese *"ショータイム! レッツゴー!"* voice clip (good energy, slightly abrupt tail). | Keep/polish with **clean club-PA reverb & punchy EQ** so it sits over the Fever burst. |

### B. Recommended New SFX Cues (for Hand Signals, Upgrades & Dressing Room)
Wired into [`ClubAudioEvents.cs`](Assets/Scripts/Audio/ClubAudioEvents.cs):
1. **`SFX_HandSignal_Prompt.wav`** — Crisp **finger-snap / subtle glass tap** when a table flashes a hand signal (distinct from guest arrival).
2. **`SFX_HandSignal_Success.wav`** — Quick **tactile foley + ascending arcade sparkle chime** (ice clink / champagne pour / lighter snap) so nailing hand signals feels snappy and addictive.
3. **`SFX_Champagne_Pop.wav`** — Dedicated **cork pop + effervescent fizz** for VIP Champagne Time / Gift events.
4. **`SFX_Makeover_Equip.wav`** — Chic **fabric swish + jewel/crystal sparkle** when swapping dresses, hair, and accessories in the Dressing Room.
5. **`SFX_HP_Recover_Rest.wav`** — Warm **soothing chime + soft sigh/sparkle** when a hostess rests on standby or recovers HP.

### C. SFX Mixing Rules
* **Zero Dry General MIDI:** Every tonal UI/gameplay chime should have subtle **warm studio plate reverb (`0.3–0.6s`)** and gentle **high-end roll-off above `10 kHz`** so repeated 3-minute shift triggers never pierce the player's ears.
* **Loudness:** Keep UI/gameplay SFX around **`-16` to `-12 LUFS`** short-term so they cut cleanly over `-14 LUFS` BGM without clipping.
