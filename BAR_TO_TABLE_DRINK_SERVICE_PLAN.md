# Club Velvet — Bar-to-Table Drink Service: Detailed Engineering Production Plan
**Target Quality Bar:** Riot Games Studio-Ready (98%+ Sign-Off Standard) · **Layouts:** Strictly `6`-Table & `8`-Table District Shifts (`maxTables == 4` dead branch in `ClubGameManager.cs` removed).

---

## 1. System Architecture Overview (Zero Duplicate Systems)
Instead of inventing a parallel drink inventory or prop spawner, we extend and unify the existing floor, progression, and UI systems:

```text
ClubProgressionManager (InventoryItem stock: wine, sake, cocktail, clove, cuban, etc.)
        │
        ▼  (Spawns in-stock activeDrinkOrder during TableState.ActiveService)
TableController.cs  ──►  BoothWorldHUD.cs (Order icon + countdown ring + edge alert pill)
        ▲                        │
        │ TryServeBarItem()      │ IDropHandler (BoothHudDragHandler) + 3D Raycast fallback
        │                        ▼
BarDrinkTrayUI.cs  ◄──►  Club3DCameraController.cs (Locks pan while IsDraggingDrink == true)
        │
        ├──► BartenderPatrol.cs (TriggerPourAtStation + station turn/shake)
        ├──► Booth3DVisuals.cs  (Spawns 3D table bottle/glass via servedBarItemId)
        ├──► ClubAudioEvents.cs & CabaretHaptics.cs (Pickup, Perfect, Wrong, Expired)
        └──► CabaretTelemetry.cs (drink_order_spawned / served_perfect / served_wrong / expired)
```

---

## 2. Phase 1 — Core Order State Machine & Economy (`TableController.cs` + `ClubGameManager.cs`)

### 2.1 `TableController.cs` Extensions (`Assets/Scripts/Floor/TableController.cs`)
- **New Enum & Result Struct:**
  ```csharp
  public enum DrinkOrderState { None, Requested, Served, Expired }
  public enum DrinkServeOutcome { PerfectMatch, WrongItem, OutOfStock, Expired, NoOrder }

  public struct DrinkServeResult
  {
      public DrinkServeOutcome outcome;
      public string requestedId;
      public string attemptedId;
      public int payoutAmount;
      public int bonusTip;
      public float moodDelta;
      public float feverDelta;
      public int newStreak;
  }
  ```
- **Fields on `TableController`:**
  - `[NonSerialized] public DrinkOrderState drinkOrderState = DrinkOrderState.None;`
  - `[NonSerialized] public float drinkOrderTimeRemaining = 0f;`
  - `[NonSerialized] public float drinkOrderDuration = 14f;` (`14f` normal/High-Roller, `10f` VIP)
  - `[NonSerialized] public float drinkOrderCooldown = 0f;`
- **Events on `TableController`:**
  - `public event Action<TableController> OnDrinkOrderChanged;`
  - `public event Action<TableController, DrinkServeResult> OnDrinkServed;`
- **Spawning Rules (ActiveService Decoupling):**
  - Drink orders spawn during **`TableState.ActiveService`** (independent of `HandSignalType` / `NeedsAttention`) whenever:
    1. `currentState == TableState.ActiveService && !isRowdyEvent && !isGuestWalkingIn`
    2. `drinkOrderState == DrinkOrderState.None && drinkOrderCooldown <= 0f`
    3. `ClubGameManager` global concurrent cap allows (`<= 2` active orders on `6`-table shifts; `<= 3` active orders on `8`-table shifts; `4.5s` global stagger between spawns).
    4. `ClubProgressionManager` has at least one bar `InventoryItem` with `stock > 0` (prevents soft-locks).
- **Pause-Safe Timer Update:**
  - Decrement `drinkOrderTimeRemaining -= Time.deltaTime` ONLY when:
    - `!isPopupOpen` AND `!HandSignalPopupUI.IsAnyOpen` AND `!CheckoutPopupUI.IsAnyOpen` AND `!MidShiftRestockPopupUI.IsAnyOpen` AND `!SpecialTrainingCinemaPlayer.IsPlaying`.
  - On `drinkOrderTimeRemaining <= 0f`: transition to `Expired`, deduct `-10f` `customerMood` (clamped `>= 5f`, never causes instant walkout), reset streak to `0`, set `drinkOrderCooldown = Random.Range(9f, 14f)`, clear `activeDrinkOrder`, fire `OnDrinkServed` (`Expired`) & `OnDrinkOrderChanged`.
- **Unified `TryServeBarItem(string itemId)`:**
  - Replaces passive `HandSignalPopupUI` `serveDrinkBtn` flow while preserving `ResolveDrinkOrder` compatibility:
    - If `activeDrinkOrder == null || drinkOrderState != DrinkOrderState.Requested` → return `NoOrder`.
    - Look up `InventoryItem` in `ClubProgressionManager` by `itemId`. If `stock <= 0` → return `OutOfStock` (triggers `MidShiftRestockPopupUI` quick prompt, does NOT penalize guest).
    - If `itemId == activeDrinkOrder.id`:
      - Decrement `activeDrinkOrder.stock--`, set `servedBarItemId = activeDrinkOrder.id` (which `Booth3DVisuals.cs` `L852` reads to spawn the 3D bottle/glass prop!).
      - Increment `ClubGameManager.drinkServeStreak` (`1 → 2 → 3+`), compute multiplier `1.0f` / `1.25f` / `1.5f` / `2.0f` (capped at `2.0f`).
      - Apply `moodGain` (`+12f` base, `+18f` premium), `patienceRemaining += 5f`, `RecordFoodBevWholesaleCost(activeDrinkOrder.unitCost)`, `OnTablePayout?.Invoke(this, sellPrice + multipliedTip)`, and `+15f` Fever charge.
      - Clear `activeDrinkOrder`, set `drinkOrderState = Served` → `None`, `drinkOrderCooldown = Random.Range(8f, 13f)`, return `PerfectMatch`.
    - Else (`itemId != activeDrinkOrder.id`):
      - Decrement attempted bar item's `stock--` and call `RecordFoodBevWholesaleCost(attemptedItem.unitCost)` (the pour was still used).
      - Reset `ClubGameManager.drinkServeStreak = 0`, deduct `-8f` `customerMood`, keep `activeDrinkOrder` active so the player can still deliver the right drink, return `WrongItem`.
    - If `currentState == TableState.ActiveService && drinkOrderState == DrinkOrderState.None` (seated table with no active order):
      - Decrement attempted bar item's `stock--` and call `RecordFoodBevWholesaleCost(attemptedItem.unitCost)`, set `servedBarItemId = itemId`, apply `+4f` complimentary mood bump (`0` tip, `0` streak change), return `NoOrder`.

### 2.2 `ClubGameManager.cs` Cleanup & Coordinator (`Assets/Scripts/Core/ClubGameManager.cs`)
- **Deprecate 4-Table Branch:** Remove the dead `maxTables == 4` branch in `ConfigureActiveTables()` (`L286–287`) so only `6` and `8` table configurations exist.
- **Global Drink Coordinator:**
  - `public int drinkServeStreak { get; private set; }`
  - `public bool CanTableSpawnDrinkOrder(TableController table)` — iterates `tables` (`activeInHierarchy` only), enforces `maxConcurrent = GetActiveTableCountForRegion() >= 8 ? 3 : 2` and `globalDrinkSpawnCooldown >= 4.5f`.

---

## 3. Phase 2 — `BarDrinkTrayUI.cs` & Dual-Input Delivery (`Drag & Drop` + `Tap-Tap`)

### 3.1 Screen Layout & Non-Overlapping Anchors
- `HostessBenchUI` owns `x: 0.012..0.098` (left) and `0.110..0.655, y: 0.02..0.270` (bottom-left/center).
- `ShiftHudUI` owns top bar (`y: 0.88..1.00`).
- **`BarDrinkTrayUI` Dock:** Anchored cleanly in the **free bottom-right zone** (`anchorMin = (0.675f, 0.02f)`, `anchorMax = (0.985f, 0.22f)`), safe-area padded for `1920x1080` and `19.5:9` mobile aspect ratios.
- **Tray Slots (`4–6` Bar Items):** Each slot displays:
  1. Drink icon sprite + short label (`Wine`, `Whisky`, `Sake`, `Cocktail`, `Tea`, `Cigar`).
  2. Live stock badge (`x4`, turns amber at `1`, dimmed `"OUT"` at `0` with 1-tap `MidShiftRestockPopupUI` trigger).
  3. Armed highlight ring (gold pulse when tapped in Tap-Tap mode).

### 3.2 Dual Input Flow (Zero Camera / Modal Conflicts)
1. **Static Drag Lock:** `public static bool IsDraggingDrink { get; private set; }` and `public static string ArmedDrinkItemId { get; private set; }`.
2. **Camera Pan Lock (`Club3DCameraController.cs` `L166`):**
   - Update `bool draggingHostess = ... || BarDrinkTrayUI.IsDraggingDrink;` so dragging a drink across the floor **never** pans the camera.
3. **Drag-to-Booth Flow:**
   - `OnBeginDrag`: sets `IsDraggingDrink = true`, spawns floating ghost drink icon (`1.2x` scale, `raycastTarget = false`), plays `SFX_Glass_Pickup` + light haptic, pulses all booths with `drinkOrderState == Requested` (extra bright glow on the exact matching booth).
   - `OnDrag`: updates ghost position; if `GetActiveTableCountForRegion() == 8` and pointer `x < 0.06f * Screen.width` or `x > 0.94f * Screen.width`, gently auto-pans `Club3DCameraController` toward off-screen booths.
   - `OnEndDrag`: clears `IsDraggingDrink`, resolves drop target in priority order:
     1. **`BoothHudDragHandler` (`IDropHandler`)** — `+24px` generous mobile drop padding on the Booth HUD & Order Bubble.
     2. **3D Booth Raycast Fallback** (`Booth3DClickHandler` / `TableController` collider) — if dropped directly on the 3D booth mesh/tabletop.
     3. Snap-back fade if dropped on empty floor.
4. **Tap-Drink → Tap-Booth Flow (Mobile Rush Mode):**
   - Tapping a tray slot arms `ArmedDrinkItemId` (gold pulse).
   - Tapping a requesting `BoothHudDragHandler` or `Booth3DClickHandler` while `ArmedDrinkItemId != null` immediately calls `table.TryServeBarItem(ArmedDrinkItemId)` and suppresses opening `HandSignalPopupUI` / `CheckoutPopupUI` for that tap.

### 3.3 Drop & Tap Edge-Case Matrix (All 10 Scenarios Covered)
| Scenario | Stock Consumed? | Mood / Streak Impact | UX / Feedback |
| :--- | :---: | :--- | :--- |
| **1. Right drink on requesting booth** | `-1` | `+12..18` Mood, `+15` Fever, Streak `+1` (`up to 2.0x`) | 3D prop spawns, Bartender pour anim, `+¥Tip` popup, chime + medium haptic |
| **2. Wrong drink on requesting booth** | `-1` (pour used) | `-8` Mood, Streak reset to `0` | `"Wrong Pour!"` shake, thud SFX + warning haptic; order stays open for retry |
| **3. Drop on seated booth with NO order (`None`)** | `-1` (pour used) | `+4` Mood (complimentary), `0` Tip/Streak | 3D prop spawns, `"Complimentary Pour"` hint (wholesale cost logged) |
| **4. Drop on `Empty` / walking-in booth** | `0` | `None` | Clean bounce-back, zero penalty |
| **5. Drop on `ReadyToCheckout` booth** | `0` | `None` | Clean bounce-back, suppresses `CheckoutPopupUI` on drop |
| **6. Drop on `NeedsAttention` (Rowdy)** | `0` | `None` | Clean bounce-back (`"Resolve trouble first!"`), suppresses `HandSignalPopupUI` |
| **7. Drop on empty floor / back on tray** | `0` | `None` | Ghost snaps back & fades, clears `IsDraggingDrink` / `ArmedDrinkItemId` |
| **8. Order expires mid-drag** | `0` | Expiry `-10` already applied | Clean bounce-back (`"Order timed out"`), no double penalty |
| **9. Tap/drag an `OUT` (`stock == 0`) slot** | `0` | `None` | Slot not draggable; tap opens `MidShiftRestockPopupUI` directly |
| **10. Modal popup opens mid-drag** | `0` | `None` | `CancelActiveDrag()` aborts drag cleanly and pauses all order timers |

### 3.4 Additional Shift Lifecycle & Multi-Touch Safeguards
1. **Last Call / Closing Shift (`isClosingShift == true`):** Stop spawning *new* drink orders once the shift timer hits `0`. Existing active orders resolve normally or auto-clear cleanly when the booth transitions to `ReadyToCheckout`.
2. **Table Checkout / Walkout Cleanup (`ClearTable()` & `ReadyToCheckout`):** Always reset `activeDrinkOrder = null`, `drinkOrderState = DrinkOrderState.None`, and invoke `OnDrinkOrderChanged` so no ghost order bubble or edge alert pill ever lingers on an empty or checking-out booth.
3. **Hostess Swapped or Unassigned Mid-Order:** If a booth returns to `WaitingForHostess` while a drink order is active, pause `drinkOrderTimeRemaining` until a hostess is re-seated.
4. **All Bar Stock Hits `0` (`totalBarStock == 0`):** Suppress new drink order spawns until at least 1 item is restocked via `MidShiftRestockPopupUI` (prevents unwinnable mood drain) and pulse a `"RESTOCK BAR"` badge on `BarDrinkTrayUI`.
5. **Fever Mode Synergy:** Keep the same `2` (`6`-table) / `3` (`8`-table) concurrency cap during Fever; `PerfectMatch` pours during Fever grant Fever-multiplied tips.
6. **District-Aware Order Pool:** Only request bar items that are both unlocked for the current district/tier and in stock (`stock > 0`).
7. **Multi-Touch Pointer-ID Lock:** `BarDrinkTrayUI` tracks `activePointerId = eventData.pointerId` from `OnBeginDrag` through `OnEndDrag`, ignoring stray second-finger touches on mobile screens.

### 3.5 Playtester UX & Feel Tuning (Zero-Friction Controls)
1. **0.5-Second Silhouette + Color Recognition:** Each bar slot uses a distinct silhouette + color-coded badge (`WINE` Gold/Emerald, `SAKE` Frosted Blue, `COCKTAIL` Magenta, `TEA` Warm Amber, `CIGAR` Crimson) mirrored 1:1 on `BoothWorldHUD`'s Order Bubble.
2. **Smart Magnetic Drop Priority (`+40px` Snap Radius):** When releasing a dragged drink between two close booths (especially in `8`-table mode), drop resolution prioritizes: (a) a booth inside snap radius with a **matching** `Requested` order, (b) a booth with any `Requested` order, (c) closest seated booth (`NoOrder` complimentary pour). Eliminates frustrating near-miss drops.
3. **First-Class One-Thumb Mobile Play:** **Tap-Drink → Tap-Booth** works identically to **Drag-to-Booth** (and `ArmedDrinkItemId` auto-clears after 1 delivery or tapping the tray slot again to cancel).
4. **Non-Colliding Bubble Offset:** `BoothWorldHUD` offsets the Drink Order Bubble cleanly to the **top-right** of the main booth mood/action badge so `NeedsAttention` and `DrinkOrder` icons never overlap.

### 3.6 `BoothWorldHUD.cs` & `HandSignalPopupUI.cs` Updates
- **`BoothWorldHUD.cs`:** Add a dedicated **Drink Order Bubble** anchored beside the mood ring (`anchor` top-right of booth bubble) showing the requested drink icon + radial countdown ring (green `> 60%`, amber `30–60%`, pulsing crimson `< 30%`).
- **8-Table Off-Screen Edge Indicator:** If a `TableController` with `Requested` order projects outside `[0.04..0.96]` viewport X on an `8`-table shift, `BoothWorldHUD` activates a left/right edge alert pill (`"T7 🍸 8s"`) — tapping it smoothly pans `Club3DCameraController` to that booth.
- **`HandSignalPopupUI.cs`:** Retire `serveDrinkBtn` (`L65`, `L286`, `L334`) so drink service lives cleanly in `BarDrinkTrayUI` + `BoothWorldHUD`.

---

## 4. Phase 3 — Bartender Animation, 3D Props, Audio & VFX
- **`BartenderPatrol.cs`:** Add `public void TriggerPourAtStation(string itemId)` — pauses patrol for `1.2s`, faces bar/guest, triggers pour/shake pose (`CabaretAnimStateName`), and spawns subtle glass sparkle VFX.
- **`Booth3DVisuals.cs`:** Already reads `table.servedBarItemId` (`L852`) to show the served bottle/glass on the booth tabletop — verify all bar item IDs map cleanly to existing 3D props.
- **`ClubAudioEvents.cs` & `CabaretHaptics.cs`:**
  - `PlayDrinkPickup()` (`SFX_Glass_Pickup` + `CabaretHaptics.Light()`)
  - `PlayDrinkServedPerfect(int streak)` (`SFX_Drink_Served_Perfect`, slight pitch-up per streak + `CabaretHaptics.Medium()`)
  - `PlayDrinkServedWrong()` (`SFX_Drink_Wrong` + `CabaretHaptics.Warning()`)
- **Floating World Feedback:** Spawn `+¥Tip` & `x1.5 STREAK!` floating text at booth world position on `PerfectMatch`, or `"Wrong Pour!"` toast on `WrongItem`.

---

## 5. Phase 4 — Tutorial, Telemetry & Verification Gates
1. **`TutorialShiftDirector.cs`:** Add a guided Night 1 drink-service beat (`"A guest wants a drink! Drag it from the Bar Tray to Table 1"`), pausing order countdown until the player completes their first pour.
2. **`CabaretTelemetry.cs`:** Log `drink_order_spawned`, `drink_served_perfect` (with `streak` & `delivery_time_sec`), `drink_served_wrong`, and `drink_order_expired`.
3. **Automated Tests (EditMode + PlayMode):**
   - `EditMode`: `TryServeBarItem` (`PerfectMatch`, `WrongItem`, `OutOfStock`, `Expired`, `NoOrder`), streak multiplier cap (`2.0x`), pause-safe timer freeze during popups, `6`-table (`max 2`) vs `8`-table (`max 3`) concurrency cap.
   - `PlayMode`: End-to-end simulated drag/tap-serve on `6`-table and `8`-table scenes, `Club3DCameraController` pan-lock assertion during `IsDraggingDrink`, `BartenderPatrol` pour trigger, and `Booth3DVisuals` prop activation.
4. **Release Gates:** `CabaretBuildGates.RunAllGates()` (`0` shader/bundle errors) + full 3-minute shift soak test at `1920x1080` and `19.5:9` mobile safe area.
