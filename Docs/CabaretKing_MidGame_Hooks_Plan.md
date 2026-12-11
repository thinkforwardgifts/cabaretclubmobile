# Cabaret King — Detailed Mid-Game Hooks, Rival Gimmicks & Personality Spec

> **Git Baseline:** `9d49129` (`12/7 v2`)  
> **Scope:** Complete, production-ready specification for all 4 mid-game retention & personality systems, built directly on top of existing `CabaretClub` managers (`ClubDecorCatalog`, `ClubProgressionManager`, `ClubGameManager`, `TableController`, `CabaretMenuController`, `ClubOfficeScreen`, `HostessVoiceManager`, `StorylineCutscenePlayer`, `RivalVsBarUI`, `ShiftHudUI`, `DevQADrawerUI`).

---

## Phase 1: Club Theme Perks & Dress-Up Style Synergy Callouts

### 1A. Club Theme Perks (`ClubDecorManager.cs` + `ClubGameManager.cs` + `TableController.cs`)
Every room theme has a clear tactical identity displayed in the Club Decor / Theme UI and enforced live during shifts:

| Theme ID | Display Name | Perk Label | Exact Gameplay Multipliers |
| :--- | :--- | :--- | :--- |
| `theme_classic` | **Velvet Crimson** | `Classic Cabaret Standard (No Bonus)` | Baseline (`1.00×` — unlocks upgrade incentive for premium themes) |
| `theme_imperial` | **Imperial Gold Lounge** | `+15% Guest Spend & +10% Wealthy/VIP Tips` | `GetGuestSpendMult` `+0.15f`, `GetVipTipMult` `1.10f` for Wealthy / Mega-Rich / Gold-Jacket VIP checkouts |
| `theme_roppongi` | **Neon Roppongi Cyber** | `+20% Champagne Time Charge` | `GetShowtimeChargeMult` `+0.20f` |
| `theme_sakura` | **Kyoto Sakura Blossom** | `+15% Fans, -15% Mood Decay & -15% Stamina Drain` | `GetRegionFanMult` `1.15f`, `GetMoodDecayMult` `0.85f`, `GetStaminaDrainMult` `* 0.85f` |

- Also display the active theme's perk pill on the **Club Office** header / **Shift Start** log so players always feel the bonus they unlocked.

### 1B. Dress-Up Style Synergy Callouts (`CabaretMenuController.cs` + `HostessVoiceManager.cs`)
When equipping an accessory/outfit in `DrawDressingRoom`, evaluate the Headliner's 4 Looks stats (`Bold`, `Elegant`, `Sweet`, `Playful`). Whenever a stat crosses **`80+`** (or upgrades to a new highest `80+` tier):
- Pop a **champagne-gold Art-Deco Style Synergy banner** (`3.2s` auto-fade) over the Dressing Room stage:
  - `Bold >= 80`: `✦ BOLD SHOWSTOPPER ✦`
  - `Elegant >= 80`: `✦ ELEGANT ICON ✦`
  - `Sweet >= 80`: `✦ SWEET CHARMER ✦`
  - `Playful >= 80`: `✦ PLAYFUL SPARK ✦`
- Display a **Headliner-specific reaction quote** (tailored to each of the 8 Headliners `hos_01..hos_08`) and trigger her voice greeting clip via `HostessVoiceManager.PlayGreeting(h.id)`.

---

## Phase 2: Rival Club Bosses — Every District Gimmick & Voiced Pre-Shift Taunts

All 10 Rival Leagues (`r1`–`r10`) get a **named mechanical Boss Gimmick** (active ONLY during Rival Boss showdown shifts, clearly telegraphed in a gold/crimson **BOSS GIMMICK** banner on `RivalVsBarUI` and in `ClubEventLogUI`) plus a **voiced pre-shift taunt popup** before the clock starts.

### Complete 10-District Rival Boss Gimmick Table

| League | District & Boss | Gimmick Name | Exact Mechanical Rule During Boss Shift | Pre-Shift Taunt Line (Voiced) |
| :--- | :--- | :--- | :--- | :--- |
| **`r1`** | **Kabukicho Backstreet** — *Taro (Club Ember)* | **Backstreet Rush** | **+22% faster guest arrival rate** (`spawnInterval * 0.78f`), testing early multi-table juggling. | *"Think your rookie lounge can handle Kabukicho's rush? Let's see your floor survive a real crowd!"* |
| **`r2`** | **Ikebukuro Arcade** — *Kenji (Club Neon)* | **Short-Fuse Crowd** | **+25% faster waiting & table mood decay** (`moodDecay * 1.25f`) — rewards fast seating and attentive hand signals. | *"Ikebukuro regulars hate waiting. Blink once and they're walking straight back to Club Neon!"* |
| **`r3`** | **Shibuya Center-Gai** — *Kuroki (Club Crimson)* | **Vogue Critic Standards** | **Style-Match Polarization:** Matching customer preferred trait gives **+25% bonus spend**, mismatching suffers **-20% spend & +20% faster mood decay**. | *"Shibuya only pays for real presence. Put the wrong girl at a VIP booth and watch them walk."* |
| **`r4`** | **Shinbashi Express Row** — *Haruto (Club Sapphire)* | **Executive Demanding Service** | **+40% more frequent hand-signal requests** (`requestInterval * 0.65f`), but nailing each signal grants **+30% bonus tip**. | *"Shinbashi directors expect perfection the second their glass dips. Keep up—or close your doors."* |
| **`r5`** | **Ueno Night Market** — *Kanzaki (Club Sovereign)* | **Endurance Gauntlet** | **+30% hostess stamina drain** (`staminaDrain * 1.30f`) whenever Champagne Time (Fever) is NOT active; popping Fever completely cancels the extra drain. | *"My regulars drink 'til sunrise. Let's see how long your cast lasts before they collapse!"* |
| **`r6`** | **Roppongi Night Lounge** — *Ren (Club Mirage)* | **High-Roller Surge** | **+35% higher Wealthy / Mega-Rich guest weight**, with **+15% faster impatience** if left unseated — huge payout ceiling if managed cleanly. | *"Welcome to Roppongi's big leagues. These whales tip in millions—if you can actually entertain them."* |
| **`r7`** | **Akasaka Executive Row** — *Saeki (Club Imperial)* | **Champagne Tax (Fever Suppression)** | **-25% slower Champagne Time gauge fill** (`feverCharge * 0.75f`), forcing sharp hand-signal streaks and Roppongi/Disco synergy to build Fever. | *"Flashy tricks won't sway Akasaka's elite. Earn every yen through pure discipline."* |
| **`r8`** | **Aoyama Designer Quarter** — *Ryota (Club Eclipse)* | **Atelier Perfectionism** | **Zero-Tolerance Trouble & Strict Looks:** Guest trouble/request windows shrink **20%**, while Great Matches earn **+30% Fan & Spend multiplier**. | *"Aoyama is an art gallery, not a tavern. One clumsy mistake and the whole room notices."* |
| **`r9`** | **Ginza Chuo-Dori** — *Daigo (Club Orion)* | **Double Pressure (VIP + Stamina)** | Combines **+25% Wealthy/Mega-Rich wave** + **+20% stamina drain** outside Fever — the Grand Prix semi-final stress test. | *"You've made it to Chuo-Dori. Now let's see if your girls can survive Ginza's real whales."* |
| **`r10`** | **Ginza Penthouse Final** — *Mizuno (Club Crescent)* | **Sovereign Crown Gauntlet** | **Rotating 30-second Boss Phases** (Phase A: *High-Roller Surge* → Phase B: *Executive Service Rush* → Phase C: *Sovereign Fever Test* — faster mood + stamina drain, `+35%` Great Match payout). | *"Everything in Tokyo leads to this penthouse. Show me you deserve the title of Cabaret King!"* |

### Voice Integration for Rival Bosses
- Reuse existing `StorylineCutscenePlayer` / `HostessVoiceManager` audio channels: each rival boss taunt checks `Resources/Audio/Voices/Rival_{id}_Taunt` (and plays a dramatic brass/rival sting fallback if no custom clip is dropped in yet), so dropping in recorded/TTS `.wav` clips works with zero code changes.

---

## Phase 3: Shift 15+ Gold-Jacket Mystery VIP / Critic & Between-Shift Office Rumor Events

### 3A. Gold-Jacket Mystery VIP / Critic ("The Golden Critic")
- **Unlock Gate:** Activates starting at **`totalShiftsCompleted >= 15`** (plus a **Dev QA "Force Gold-Jacket VIP Next Shift"** toggle in `DevQADrawerUI` so you can test on Shift 1 immediately).
- **Spawn Cadence:** **35% chance per standard shift** at Shift 15+, with a hard cooldown (never 2 shifts in a row, never during a Rival Boss shift). Guaranteed to spawn once around `35%–55%` through the shift clock so the floor is active.
- **Brand-New Standalone 3D Model (`Assets/Resources/SpecialGuests/VIP_GoldJacket_Critic.glb`):**
  - **Strict rule:** Does NOT touch `CustomerModels/` or `Portraits/Customers/`.
  - Custom Blender-built stylized VIP gentleman: **metallic brushed-gold dinner jacket**, jet-black satin shawl lapels & bow tie, crisp white dress shirt, tailored charcoal trousers, dark glossy shades, polished dress shoes, and an **animated/glowing gold floor aura ring** beneath him.
- **Gameplay Twist:**
  - Enters with a dramatic chime + log announcement: `"✦ MYSTERY VIP ARRIVED: The Golden Critic seeks [ELEGANT / BOLD / SWEET / PLAYFUL]!"`
  - Overhead HUD badge clearly highlights `★ GOLDEN CRITIC · WANTS [TRAIT]` in champagne gold.
  - **Great Match** (seated hostess's top trait or strong stat `>= 70` matches his request):
    - **`2.5×` checkout tip multiplier**
    - **`+250` bonus Club Fans**
    - Special **End-Shift Ledger Headline** (`"★ GOLDEN CRITIC RAVE REVIEW! +250 Fans"`)
  - **Mismatch:** Patience drains `1.45×` faster; if he leaves dissatisfied, posts a dry critic toast (`"Not quite Ginza standard... I expected sharper pairing."`).

### 3B. Between-Shift Office Rumor Events (`ClubOfficeScreen.cs`, Shift 10+)
Every **3 completed shifts** starting at **Shift 10+** (plus a Dev QA trigger button), returning to the Club Office opens a clean **2-choice Ginza Art-Deco Event Popup** whose effect applies directly to the **next shift**:

1. **Midnight Magazine Shoot:**
   - *Accept:* `+180 Fans` immediately, but top Headliner starts next shift with `-20` Stamina.
   - *Decline:* Top Headliner rests (`+25` Stamina recovery).
2. **Champagne Distributor Showcase:**
   - *Sponsor (`-¥35,000`):* Next shift earns **`+35%` Champagne / Guest Spend bonus**.
   - *Pass:* Keep your Yen (`+¥0`, normal shift).
3. **Rival Scout Spotting:**
   - *Host VIP Preview:* Next shift spawns **`+30%` more Wealthy/VIP guests**, `+15%` stamina drain.
   - *Keep Low-Key:* Normal guest mix, all active cast gain `+10` Stamina.
4. **Ginza Sommelier Guest Appearance:**
   - *Hire (`-¥25,000`):* Next shift has **`+25%` faster Champagne Time charge**.
   - *Decline:* Save Yen.
5. **Backstage Morale Toast:**
   - *Treat the Cast (`-¥20,000`):* All 8 Headliners recover **`+30` Stamina** and reset Tired → Rested.
   - *Save Budget:* `+¥15,000` house tip jar bonus.

---

## Phase 4: In-Shift Headliner 1-Liners & Bond Lv 10 / 20 / 30 Milestones

### 4A. Non-Blocking In-Shift Headliner 1-Liners (`ShiftHudUI.cs` + `ClubGameManager.cs` + `HostessVoiceManager.cs`)
- Never pauses the shift clock (`1.6s` slide-in champagne-noir toast pill with Headliner portrait + quote + `HostessVoiceManager` voice clip, with a `7s` global cooldown so it never spams):
  - **On Great Match Seating:** Signature line per Headliner (e.g., Sakura: *"Leave this gentleman to me—he'll remember tonight."*, Hinata: *"Ooh, VIP energy! Watch this!"*, Reiko: *"A refined match. Pour the vintage."*).
  - **On Champagne Time (Fever):** Excited callout from the highest-earning active Headliner.
  - **On End-Shift MVP:** Displayed cleanly on the End-Shift Ledger card.

### 4B. Headliner Bond Milestones (Lv 10 / Lv 20 / Lv 30)
- Checked automatically in `ClubOfficeScreen` when a Headliner reaches **Lv 10**, **Lv 20**, or **Lv 30** (tracked via `PlayerPrefs` keys `KOC_BondSeen_{hostessId}_{tier}` so each milestone plays once, replayable from Roster/Dev QA):
  - **Lv 10 — "Rising Star" Bond Scene:** 4-line voiced visual-novel overlay (using Headliner portrait + `HostessVoiceManager` / `Resources/Audio/Voices/Bond_{id}_10`) → permanent **`+5%` Table Spend** passive for that Headliner.
  - **Lv 20 — "Ginza Confidante" Bond Scene:** 4-line voiced scene → permanent **`+8%` Champagne Time Charge** when seated + **`-10%` Stamina Drain**.
  - **Lv 30 — "Diamond Crown" Bond Scene:** 5-line voiced finale scene → permanent **`+12%` VIP/Mega-Rich Tip Bonus** + **Golden Crown Bond Badge** on her profile card.
