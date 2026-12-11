# Cabaret Club Mobile — 2026 Animation Audit & Master List

**Audited Source:** `Assets/Scripts/Floor/CabaretVrmPoseDriver.cs` (`40` states in `CabaretAnimStateName`), `ClubNPCMover.cs`, `Booth3DVisuals.cs`, `Assets/Animations/*.controller`  
**Quality Target:** Riot Games / 2026 AAA Living-Club Standard (wide-view silhouette readability + close-up anatomical overlap, secondary spring lag, and facial micro-expressions)

---

## Part 1 — Audit of Existing Animations (Findings)

1. **Strengths Already Present:**
   - **Anatomical Arm Chain:** `ApplyArm` couples clavicle lift/roll (`_lShoulder`/`_rShoulder`) with upper arm, forearm, wrist, and `7` `FingerPose` presets (`Relaxed`, `Fist`, `OpenFlat`, `CupGrip`, `PinchC`, `FluteDelicate`, `TwoFingerTap`).
   - **Speed-Integrated Walk Cycle:** `ApplyWalking` integrates `_walkCyclePhase += dt * cadence` with gender-distinct cadence (`6.2` hostess vs `5.6` customer) and hip sway, avoiding foot-sliding when decelerating into a booth.
   - **6 Distinct 2-Pass Hand Signals:** `ApplyHostessHandSignal` (`GuestGlass`, `LadysGlass`, `Ice`, `Ashtray`, `Menu`, `Towel`) has clean, unmistakable silhouettes and a counter-rotated glance toward the manager.
   - **Held Prop Synchronization:** `SyncHeldProps` attaches `WhiskyGlass`, `ChampagneBottle` (with `_pourTiltWeight` pour-angle interpolation), and `ChampagneFlute` to `_rHand`.

2. **2015 / Robotic Weaknesses & Bugs Found:**
   - **Single-Rate Blending (Fixed partially, needs per-archetype spring):** Originally `Spine`, `Chest`, `Neck`, `Head`, and `Hand` all used the exact same `lerp` rate, making upper bodies lock like a single rigid stick. *(Just upgraded `ApplyTorsoAndHead` and `ApplyArm` with `0.88x` chest, `0.72x` neck, `0.62x` head, and `0.74x` wrist lag.)*
   - **Empty `.controller` Assets (`0` Baked Clips):** `Assets/Animations/*.controller` (`Bartender`, `Bouncer`, `Customer`, `Hostess`, `Waiter`) have no baked `.anim` clips—every movement depends on `CabaretVrmPoseDriver.cs`.
   - **Bartender & Front Desk Staff Missing Live Motion:** The Bartender behind `BackBar_3Bay` and Front Desk host at the foyer podium are not running dedicated procedural loops (`Bartender_ShakeCocktail`, `Bartender_PolishGlass`, `FrontDesk_ClipboardGreet`, `FrontDesk_Bow`).
   - **Lower-Body Stiffness While Seated:** Seated legs stay locked at `82°/-82°` across all idle/chatting states—no **crossed-leg shift**, **foot tap**, or **leaning onto armrest**.
   - **Micro-Detail Gaps in Existing States:**
     - `Hostess_Bow_StepBack`: Holds a static `20°` lean (`t` unused!) instead of an eased **anticipation → 45° *ojigi* hold → smooth rise**.
     - `Walk_Hostess` / `Walk_Approach`: Hands stay `FingerPose.Relaxed` with zero subtle head glance/eye-saccade toward the target booth.
     - `Customer_Drink`: No **multi-stage throat-tilt swallow** or post-sip **contented exhale**; glass pops on/off at `sipK > 0.10f` without a table-coaster reach.
     - `Hostess_Attend_Pour`: Needs a smoother two-hand **bottle cradle + glass steady** and **champagne pop** variant at high mood.
     - `UpdateFacialExpressions`: No **eye-saccade micro-glances**, **wink** on blow-kiss, or **brow-furrow/cheek-puff** during drunk/trouble states.

---

## Part 2 — Master Animation List (Existing + 2026 Expansion)

### A. Locomotion & Entrance / Exit
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Idle_Stand` | All | **Upgraded** | `0.4 Hz` weight-shift hip sway & micro-head scan (`ApplyStandingShowcase`) |
| `Walk_Approach` | Customer | **Upgraded** | Confident shoulder swagger & booth-scanning head glance |
| `Walk_Hostess` | Hostess | **Upgraded** | Runway hip-sway, poised `26°` forearm carry, wrist counter-flow, & head glance |
| `Walk_Stagger_EscortOut` | Customer | **Implemented** | Drunken/bounced stagger walk (`isStaggerExit`) when kicked out after Trouble |
| `Hostess_Bow_StepBack` | Hostess | **Upgraded** | Smooth eased anticipation → 45° *ojigi* bow hold → smooth rise |

### B. Solo & Waiting Booth Life (Wide-View Readable)
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Idle_Seated` | All | **Upgraded** | Smooth crossed-leg shift (`legShift`), asymmetric knee spread, & sofa poise |
| `Customer_Wait_Impatient` | Customer | **Upgraded** | Watch-check + rhythmic `11 Hz` foot tap on floor while waiting |
| `Customer_CheckPhone` | Customer | **New (Added)** | Tilted head down + thumb-scroll micro-taps + glance up at passersby |
| `Customer_SwirlGlass` | Customer | **New (Added)** | Circular wrist swirl of `WhiskyGlass` + relaxed sofa lean |
| `Customer_LoosenTie_Relax` | Customer | **Implemented** | Adjusts collar/tie, leans back, admires club chandeliers |

### C. Chatting, Flirting & Drinking (Multi-Beat Booth Banter)
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Conversation_Talk` | All | Existing | Keep as base conversational beat with multi-vowel (`A/I/O`) lip-sync |
| `Conversation_Listen` | All | **Upgraded** | Micro eye-saccade head turns + varied 1-nod / 2-nod cadence |
| `Conversation_AnimatedStory` | All | **Implemented** | Wide two-hand expressive storytelling readable from floor overview |
| `Conversation_WhisperFlirt` | All | **Implemented** | Cross-table forward lean; hostess tucks hair behind ear (`HairTuck`) |
| `Customer_HeartyLaugh` | Customer | **Implemented** | Head thrown back, torso rock, shoulder bounce + knee/table slap |
| `Hostess_CoverMouth_Laugh` | Hostess | **Upgraded** | Delicate wrist oscillation & joy eye-squint (`targetJoy`) |
| `Customer_Happy_Turn` | Customer | **Upgraded** | Chest-open posture, 1-nod/2-nod variety, & satisfied lean |
| `Customer_Drink` | Customer | **Upgraded** | 4-phase: coaster reach → lift & sip tilt → throat-tilt swallow → contented exhale & return |
| `Customer_Toast` / `Hostess_Attend_Toast` | Both | **Upgraded** | Synchronized center **glass-clink** peak impulse + simultaneous smile |
| `Hostess_Attend_Pour` | Hostess | **Upgraded** | Left-hand bottle-neck steady cradle (`PinchC`) + post-pour polite nod |
| `Hostess_LighterSpark` | Hostess | **Implemented** | Classic Ginza hostess leaning forward with cupped-hand lighter spark |
| `Customer_SmokeCigar` | Customer | **Implemented** | Holds `Prop_CubanCigar` (`HeldPropType.CubanCigar`) in two-finger grip, raises to mouth, draws, and tilts head back to exhale |

### D. Causing Trouble & De-Escalation (3-Stage Drama)
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Customer_Drunk_Sway` | Customer | **Implemented** | Off-balance torso roll + slack head bob + slurred arm wave |
| `Customer_Troublemaker_TableSlam` | Customer | **Upgraded** | Sharp `0.12s` impact snap + post-slam chest/shoulder recoil |
| `Customer_Trouble_ConfrontStand` | Customer | **Implemented** | Stands abruptly leaning across table wagging accusing finger |
| `Customer_Unhappy_TurnAway` | Customer | **Upgraded** | Deeper arms-crossed slouch + impatient head-shake burst turned away |
| `Customer_Sheepish_Apology` | Customer | **Implemented** | Scratches back of head sheepishly (`Apology` one-shot) when trouble resolves |
| `Hostess_Recoil_Rowdy` | Hostess | Existing | Sofa recoil flinch synced to guest table slam |
| `Hostess_Trouble_DefensiveStand` | Hostess | Existing | Stands defensively with open palms calming/shielding |
| `Hostess_Distressed_CoverFace` | Hostess | Existing | Covers face / wipes tear when mood < 35 |

### E. Dancing on the Booth & Fever Time Showtime (`124 BPM`)
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Customer_Booth_Dance_Disco` | Customer | **New (Added)** | Stands/bounces at booth: skyward disco-point + double fist-pump |
| `Customer_Booth_Dance_Hype` | Customer | **Implemented** | Beat-locked overhead clap + energetic bounce + shoulder shimmy |
| `Hostess_Fever_Dance_BlowKiss` | Hostess | **Implemented** | Hip-sway groove + raised `ChampagneFlute` + two-beat blow-kiss |
| `Hostess_Champagne_Pop` | Hostess | **Implemented** | Two-hand bottle uncork anticipation → celebratory upward pop |
| `Fever_Cheer` | All | Existing | Legacy fallback cheer |

### F. Hostess Hand Signals, Checkout & Reactions
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Hostess_Signal_GuestGlass` | Hostess | **Upgraded** | High tumbler lift (`CupGrip`) + crisp `9 Hz` wrist-flick emphasis |
| `Hostess_Signal_LadysGlass` | Hostess | Existing | Cheek-height flute (`FluteDelicate`) + collarbone hand |
| `Hostess_Signal_Ice` | Hostess | Existing | Chest-high `"C"` pinch (`PinchC`) forward double-pulse |
| `Hostess_Signal_Ashtray` | Hostess | Existing | Flat left palm tray + right two-finger tap |
| `Hostess_Signal_Menu` | Hostess | Existing | Two-hand menu booklet hinge open/close |
| `Hostess_Signal_Towel` | Hostess | Existing | Both fists counter-twisting oshibori wring |
| `Hostess_Signal_GeneralAssist` | Hostess | Existing | Bent-elbow wave/beckon |
| `Hostess_Checkout_Polite` | Hostess | **Upgraded** | Clasped-hands poise + periodic two-hand goodbye wave as guest departs |
| `React_Positive` / `React_Negative` / `Customer_Wave_Attention` | Both | Existing | Keep 1-shot triggers |

### G. Staff & VIP Ambient Life (Non-Booth Club Life)
| State | Role | Status | Audit / 2026 Upgrade Notes |
|---|---|---|---|
| `Bartender_ShakeCocktail` | Bartender | **Implemented** | Overhead two-hand Boston shaker shake (`StaffAnimRole.Bartender`) |
| `Bartender_PolishGlass` | Bartender | **Implemented** | Holds coupe glass up & polishes with cloth (`StaffAnimRole.Bartender`) |
| `FrontDesk_ClipboardGreet` | Front Desk | **Implemented** | Checks reservation ledger, waves guest in, executes 45° *ojigi* bow (`StaffAnimRole.FrontDesk`) |
| `VIP_CriticalAppraisal` | Golden Critic | **Implemented** | Arms crossed + chin-stroke evaluation → slow-clap or head-shake (`StaffAnimRole.VIPCritic`) |
