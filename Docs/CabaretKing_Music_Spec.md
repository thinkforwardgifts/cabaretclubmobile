# Cabaret King — Original Soundtrack & Adaptive Audio Specification

> **Aesthetic Direction:** 100% original late-1980s / early-1990s Tokyo Bubble-Era nightlife music — blending **Ginza City-Pop**, **Glam Runway Nu-Disco**, **Upbeat Acid-Jazz / Disco-Funk**, and **Midnight Neo-Noir Lounge Jazz**.
> **Runtime Controller:** `Assets/Scripts/Audio/MusicManager.cs` (adaptive crossfading across `MusicMood` states + automatic mute during story cutscenes).

---

## 1. Track Roster & Unity Drop-In Paths

Drop generated `.wav` or `.mp3` files directly into `Assets/Resources/Audio/Music/` using the exact filenames below. `MusicManager.cs` automatically loads and crossfades between them:

| # | Track / Mood | Unity Resource Path | BPM | Genre / Vibe | Trigger in Game |
|---|---|---|---|---|---|
| 1 | **Title Screen** (`MusicMood.Title`) | `Assets/Resources/Audio/Music/BGM_Title_Atmosphere.wav` | 96 BPM | Midnight Ginza Neo-Noir Jazz / City-Pop | Main Menu (`CABARET KING` animated title card) |
| 2 | **Club Office / Menus** (`MusicMood.ClubMain`) | `Assets/Resources/Audio/Music/BGM_Club_Main.wav` | 104 BPM | Smooth VIP Lounge Jazz-Funk | Pre-Shift Hub, Lineup, Regions, Recruit, Bar Stock, Decor |
| 3 | **Dressing Room / Makeover** (`MusicMood.Makeover`) | `Assets/Resources/Audio/Music/BGM_Makeover_Runway.wav` | 122 BPM | Glamorous 80s Japanese City-Pop / Runway Nu-Disco | Automatically crossfades in when opening **Dressing Room** (falls back to `BGM_Club_Main` if file not added yet) |
| 4 | **Live Shift Floor** (`MusicMood.ShiftFloor`) | `Assets/Resources/Audio/Music/BGM_Shift_FloorLoop.wav` | 128 BPM | High-Energy Tokyo Disco-Funk / Acid-Jazz | Active shift gameplay (`ClubGameManager.isShiftRunning`) |
| 5 | **Fever / Showtime** (`MusicMood.FeverParty`) | `Assets/Resources/Audio/Music/BGM_Fever_PartyTime.wav` | 136 BPM | Peak Champagne Eurobeat / Brass Nu-Disco | Triggers immediately (`0.35s` crossfade + `1.15×` volume lift) when **FEVER** activates |
| 6 | **Shift Results Sting** (`PlayResultsSting`) | `Assets/Resources/Audio/Music/STING_Shift_Results.wav` | ~120 BPM (4s) | Brass & Chime Victory Fanfare | Plays once (`DuckAndPlaySting`) when a shift finishes |

---

## 2. Ready-to-Paste Google Lyria Prompts

Use these directly in **Google Gemini / Google Flow Music / MusicFX / Vertex AI (Lyria 3 / 3 Pro)** — all instrumental, seamless-loop friendly, 44.1 kHz stereo, and 100% original:

### Track 1 — `BGM_Title_Atmosphere` (Title Screen)
> `Instrumental 1989 Tokyo midnight luxury lounge jazz and cinematic city-pop, 96 BPM, warm Fender Rhodes electric piano chords, silky expressive tenor saxophone lead melody, smooth fretless bassline, light brushed snare and crisp hi-hats, shimmering golden synth pads evoking a high-rise Ginza skyline overlooking Tokyo Tower at night, classy, confident, nostalgic, seamless loop, high-fidelity studio mix, no vocals.`

### Track 2 — `BGM_Club_Main` (Club Office / Pre-Shift Menus)
> `Instrumental smooth Japanese jazz-funk and upscale Ginza cocktail lounge groove, 104 BPM, groovy muted electric bass, warm Rhodes piano comping, subtle clean funk guitar chords, velvet muted trumpet melody, crisp tight studio drums with light shakers, sophisticated VIP nightlife atmosphere, endlessly loopable background music for management menus, no vocals.`

### Track 3 — `BGM_Makeover_Runway` (Dressing Room / Makeover)
> `Instrumental glamorous late-80s Japanese city-pop and chic French-house runway nu-disco, 122 BPM, bouncy four-on-the-floor disco kick and crisp offbeat hi-hats, playful octave slap-bass groove, glittering disco string stabs, bright brass hits, lush Rhodes electric piano, sparkling bell synth arpeggios, upbeat, fashionable, flirty, catchy endless loop for a luxury fashion dressing room, no vocals.`

### Track 4 — `BGM_Shift_FloorLoop` (Live Shift Floor)
> `Instrumental high-energy Tokyo acid-jazz and upbeat 80s disco-funk, 128 BPM, driving funky slap bassline, rhythmic wah-wah guitar strums, punchy brass horn section stabs, bright acoustic piano fills, brisk energetic disco-funk drums with crisp hi-hats and claps, exciting bustling luxury nightclub floor energy without feeling chaotic, seamless loop, no vocals.`

### Track 5 — `BGM_Fever_PartyTime` (Fever / Showtime!)
> `Instrumental euphoric bubble-era Tokyo nu-disco and brassy champagne-pop dance anthem, 136 BPM, explosive celebratory horn fanfare intro, soaring bright synth-brass lead hook, driving octave bassline, energetic four-on-the-floor kick with handclaps and tambourine, sparkling high synth chimes, peak VIP party excitement and triumph, seamless high-energy loop, no vocals.`

### Track 6 — `STING_Shift_Results` (4-Second Victory Fanfare)
> `Short 4-second instrumental luxury jazz-disco victory fanfare stinger, 124 BPM, punchy triumphant brass chord hit, sparkling harp and chime glissando upward, crisp cymbal swell resolving into a warm major-7th champagne lounge chord, clean fade out, no vocals.`

---

## 3. Adaptive Mixing & Loop Guidelines
- **Loudness Target:** Normalize all BGM loops to `-14 LUFS` (peak `-1.0 dBTP`) so switching between Office, Makeover, Shift, and Fever never jumps harshly in volume.
- **Seamless Loop Points:** Trim any leading/trailing silence in Audacity or ffmpeg before dropping into `Assets/Resources/Audio/Music/`.
- **Cutscene Auto-Mute:** `MusicManager.Update()` automatically mutes BGM whenever `StorylineCutscenePlayer.IsPlaying` is true so Google Flow video audio plays cleanly.
