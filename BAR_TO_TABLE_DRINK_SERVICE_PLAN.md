# Club Velvet — Riot-Quality Bar-to-Table Drink Service Plan

## 1. Executive Goal & Core Loop
Transform seated table service from passive waiting into a tactile, high-skill **Bar-to-Table Drink Service** loop inspired by *Cabaret Club Czar* and *Diner Dash*:
- While a guest is seated in `TableController` (`TableState.ActiveService`), they periodically crave a specific drink (`activeDrinkOrder` — e.g., **Highball**, **Japanese Whisky**, **Chilled Sake**, **Rosé Champagne**, **Craft Cocktail**, or **Oolong Tea**) shown as a crisp **floating order badge** above the booth (`BoothWorldHUD`).
- The player **drags the matching drink from the Bar Tray HUD** (or **taps Bar Drink → taps Booth** on phone screens) directly onto the requesting booth — triggering a Bartender pour animation (`BartenderPatrol`), bottle-deliver VFX (`ClubVFXManager`), foley (`ClubAudioEvents`), mood/tip surge, and **Fever Gauge** charge.

---

## 2. Architecture & Existing Code Touchpoints
We already have key hooks in the codebase that we will unify rather than duplicate:
1. **`TableController.cs`** (`Assets/Scripts/Floor/TableController.cs`):
   - Already declares `activeDrinkOrder` (`InventoryItem`) and `servedBarItemId` (`string`).
   - Add clean order lifecycle: `DrinkOrderState` (`None`, `Requested`, `Served`, `Expired`), `drinkOrderTimer`, `drinkOrderDuration` (`14s` normal, `10s` VIP/High-Roller), and `ServeDrink(string itemId)` returning a structured `DrinkServeResult` (`PerfectMatch`, `WrongDrink`, `Expired`, `NoOrder`).
2. **`BartenderPatrol.cs`** (`Assets/Scripts/Floor/BartenderPatrol.cs`):
   - Add `TriggerPourAtStation(int drinkSlotIndex)` so serving a drink makes the 3D bartender turn, pour/shake at the matching station, and briefly play an active bartending pose.
3. **`BoothWorldHUD.cs` & `BoothHudDragHandler.cs`** (`Assets/Scripts/UI/`):
   - Add a **Drink Order Bubble** next to the booth mood ring (distinct icon + circular countdown ring: green → amber → pulsing crimson under `4s`).
   - Implement `IDropHandler` on `BoothHudDragHandler` (and 3D booth raycast drop fallback) so dragging a drink onto EITHER the **Booth HUD Bubble** OR the **3D Booth** succeeds cleanly with generous hitboxes (`+24px` mobile padding).
4. **New `BarDrinkTrayUI.cs`** (`Assets/Scripts/UI/BarDrinkTrayUI.cs`):
   - Bottom-center/bar-aligned **4–6 Drink Slot Tray** docked cleanly with `ShiftHudUI` (zero overlap with `HostessBenchUI` or `BoothWorldHUD`).
   - Supports **both** interaction modes seamlessly:
     - **Drag & Drop:** `IBeginDragHandler` / `IDragHandler` / `IEndDragHandler` with a floating ghost drink icon that scales up `1.2x` and snaps/highlights valid requesting booths on hover.
     - **Tap-Tap Quick Serve:** Tap a drink slot to arm it (gold glow) → tap the requesting booth to serve instantly (essential for fast 2-thumb mobile play during Fever rushes).
5. **`ClubAudioEvents.cs` & `CabaretHaptics.cs`**:
   - **Pickup:** Crisp glass clink (`SFX_Glass_Pickup`) + light haptic tap.
   - **Perfect Serve:** Champagne pop / ice clink (`SFX_Drink_Served_Perfect`) + `+12` Mood + `+15%` Fever charge + floating `+¥` Tip popup + streak multiplier (`x1.0 → x1.5 → x2.0` on consecutive perfect serves!).
   - **Wrong Drink:** Dull thud (`SFX_Drink_Wrong`) + `-8` Mood + streak reset + brief `"Wrong Pour!"` toast.
   - **Order Expired:** Quiet sigh + `-10` Mood (never an instant walkout on its own, keeping frustration fair).

---

## 3. Balance, Pacing & Anti-Frustration Guardrails
- **Staggered Order Cadence:** Max **2 simultaneous drink orders** on Left Wing (`Tables 1–6`) and **3** across Full Club (`Tables 1–12`), with a `4.5s` global cooldown between new order spawns so players are challenged, never unfairly flooded.
- **Pause-Safe Timers:** `drinkOrderTimer` automatically pauses during `HandSignalPopupUI`, `CheckoutPopupUI`, `MidShiftRestockPopupUI`, and cutscenes.
- **Tutorial Integration (`TutorialShiftDirector.cs`):** Night 1 introduces **1 guided drink order** (`"Drag the Highball from the Bar to Table 1!"`) with a pulsing highlight arrow.
- **Inventory / Stock Synergy:** Ties into `ClubProgressionManager` bar stock — if a rare champagne runs low, `MidShiftRestockPopupUI` or standard bar refills keep the economy meaningful without soft-locking.

---

## 4. Riot-Standard Production Phases & Verification Gates
| Phase | Scope | Acceptance Criteria (98%+ Sign-Off) |
| :--- | :--- | :--- |
| **Phase 1: Core Order State** | `TableController` drink order timer, `ServeDrink()`, streak & tip math | EditMode unit tests for `PerfectMatch`, `WrongDrink`, `Expired`, and pause-safe timers |
| **Phase 2: Bar Tray UI & Dual Input** | `BarDrinkTrayUI.cs` + `BoothHudDragHandler` `IDropHandler` + tap-tap fallback | Zero overlap at `1920x1080` & `1080x1920` / `16:9` mobile; 100% hit reliability on both HUD bubble and 3D booth |
| **Phase 3: Bartender, VFX & Audio** | `BartenderPatrol` pour reaction, floating `+Tip` & streak popups, `ClubAudioEvents` + haptics | Verified audio ducking/SFX balance and zero console errors during Fever Rush |
| **Phase 4: Shift Playtest & CI Gates** | `TutorialShiftDirector` Night 1 beat + PlayMode stress test + `CabaretBuildGates.RunAllGates` | `0` PlayMode/EditMode failures, `0` shader/bundle gate errors, full 3-minute shift visual QA |
