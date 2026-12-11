# CabaretClubMobile — Riot-Level Quality Evaluation & Remediation Game Plan

> **Honest Verdict:** **Not yet Riot Games (*Wild Rift* / *Teamfight Tactics*) ship quality** — it is now a **polished, cohesive stylized indie/AA build** with major technical & art upgrades completed, and **4 focused gaps** remaining to reach true AAA mobile ship quality.

---

## 1. Completed Upgrades (Verified)
- **Audio Identity:** 7 original *Yakuza 0*-matched BGM tracks (`-14 LUFS`, including `BossBattle`) + 17 studio-grade SFX (`Assets/Resources/Audio/`).
- **URP Lighting & Post-Processing:** Active `PostProcessData` (`Renderer3D.asset`), runtime ACES/Bloom/Split-Toning/Vignette/Depth-of-Field Volume (with mobile Gaussian DoF tier), warm tabletop light pools, jewel accents, and grounded contact shadows (`ClubLightingController.cs`).
- **All ~360 `.glb` Models Remastered & Textured (Blender 5.3):**
  - 11 Club Rooms: subdivided plush cushions, raycast AO (`COLOR_0`), and `stylized_tufted_velvet` / mahogany / marble / carpet / brass textures.
  - 65 Hostesses & 136 `PlatinumStyling` outfits: sculpted skirt pleats, auto-UVs, raycast AO, and painted skin/hair/satin/sequin textures.
  - 73 Customers & VIPs + 76 Decor/Furniture/Props: raycast AO, smooth normals, and wool/pinstripe/skin/hair textures.
- **256 `.mp4` Cutscenes Fixed:** Re-encoded all 256 `.mp4`s to H.264 `Baseline` `yuv420p` (`+faststart`), eliminating Unity timestamp skew warnings.
- **Floor Juice, Haptics & Caching:** Time-frozen Renji Fever cut-in, spinning disco ball & synced lights, flying 4-point star rewards, `STREAK xN` badge, auto-fading event log, color-coded table beacons, `PanelSpringReveal`, `CabaretHaptics`, cached popup references (`HandSignalPopupUI`, `CheckoutPopupUI`), and zero per-frame `FindAnyObjectByType` in `ClubDecorManager.HasDiscoUpgradeActive()`.
- **Test Scaffolding:** Added EditMode asset/shader audit tests (`Assets/Tests/EditMode/CabaretRiotReadyAuditTests.cs`) and PlayMode scene smoke test (`Assets/Tests/PlayMode/CabaretPlayModeSmokeTests.cs`).

---

## 2. Remaining Issues Keeping It Below Riot Quality

### Issue 1 — Shared Tileable Textures vs. Bespoke 1-of-1 Painted Hero Art
- **Current State:** Hostesses, customers, and outfits use shared tileable stylized textures multiplied by base colors + vertex AO.
- **Why It Falls Short:** Riot heroes have **unique UV-baked 1-of-1 painted diffuse/eye/makeup/embroidery atlases** per Platinum hostess and custom-sculpted facial/hair topology.

### Issue 2 — Monolithic Code-Built Menu UI (`CabaretMenuController.cs` is `156 KB`)
- **Current State:** `CabaretMenuChrome` now has `PanelSpringReveal`, **but** the Pre-Shift Hub, Lineup, Store, and Ledger still rely heavily on `Studio_HairlineBox` rectangles and generic button lists inside a 156 KB monolith.
- **Why It Falls Short:** Riot clients feature **custom-illustrated art-deco/neon frames, bespoke icons for every stat/trait/drink, shader-animated meters, and modular screen controllers**.

### Issue 3 — Remaining `FindAnyObjectByType` & `ALLOC_TEMP_MAIN` Profiling
- **Current State:** Fixed `HandSignalPopupUI` and `CheckoutPopupUI`, **but** `CabaretMenuController` (13), `ClubDecorManager` (11), and `Booth3DVisuals` (6) still contain `FindAnyObjectByType` calls, and `ALLOC_TEMP_MAIN` needs a live Unity Profiler capture.

### Issue 4 — Mobile Bundle Size (`256` Local `.mp4`s) & On-Device 60 FPS Profiling
- **Current State:** All 256 `.mp4`s are now clean H.264 Baseline, **but** bundling 256 videos locally inflates mobile `.apk`/`.ipa` size; optional training/chapter videos should move to on-demand Addressables/CDN, and URP `ASTC` compression + GPU frame times need on-device profiling.

---

## 3. Game Plan to Fix All Remaining Issues

| Priority | Target | Concrete Fix |
|---|---|---|
| **1. Bespoke 1-of-1 Hero Art** | 8 Platinum Hostesses | Paint unique UV-mapped diffuse + eye + embroidery atlases per Platinum hostess and refine hair strand silhouettes in Blender 5.3. |
| **2. Modular Menu UI & Icons** | `CabaretMenuController.cs`, `EndShiftLedgerView.cs`, `HostessBenchUI.cs` | Split `CabaretMenuController.cs` into modular screen controllers, replace `Studio_HairlineBox` lists with bespoke Art-Deco icon cards, and add shader shimmer to Showtime/Boss bars. |
| **3. Zero-Alloc & `Find` Cleanup** | `ClubDecorManager.cs`, `Booth3DVisuals.cs`, `CabaretMenuController.cs` | Cache all manager references in `Awake()` and run a Unity Profiler pass to eliminate `ALLOC_TEMP_MAIN` warnings. |
| **4. Mobile Packaging & 60 FPS** | `256` `.mp4`s, `UniversalRP.asset` | Move optional cutscenes to Addressables/streaming, verify `ASTC` texture compression, and run EditMode + PlayMode test suites + on-device 60 FPS GPU checks. |
