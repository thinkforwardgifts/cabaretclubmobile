# CabaretClubMobile — Riot-Ready Build Execution Plan (All 5 Pillars)

> **Scope:** Complete, end-to-end production plan covering **all 5 Riot-Ready Pillars**, prioritizing **Pillar 1 (Hand-Painted Textures & Sculpted Silhouettes)** first.

---

## Pillar 1 — Hand-Painted Textures & Sculpted Silhouettes *(Priority #1)*

### A. Sculpted Hero Silhouettes (Blender 5.3)
1. **8 Platinum Hostesses & Hero Cast (`Resources/Props3D/PlatinumStyling/*.glb`, `Models/Hostesses/Hero_Hostess_Sakura.glb`, `Resources/HostessModels_v2/Hostess_Plat_*.glb`):**
   - **Hair Volumes:** Subdivide & sculpt tapered strand separation, bangs framing, and soft wave tips on stiff hair meshes so silhouettes break up cleanly under rim lighting.
   - **Dress & Outfit Folds:** Add subtle hem pleats, waist-cinching belt/ribbon depth, and shoulder-strap/collar bevels on `*_default`, `*_crimson`, `*_velvet`, `*_sequin`, `*_pastel`, `*_sakura`, and `*_champagne` dresses.
   - **Jewelry & Accessories (`Prop_Tiara_*`, `Prop_Necklace_*`, `Prop_Earrings_*`):** Bevel faceted gem settings and smooth curved hoops/pearls.
2. **Hero Customers & VIPs (`Models/Customers/*.glb`, `SpecialGuests/VIP_GoldJacket_Critic.glb`, `CustomerModels/*.glb`):**
   - Sharpen suit lapels, collar folds, tie knots, and cuff geometry; smooth rigid shoulders/sleeves.
3. **Hero Room & Booth Furniture (`ClubRooms/Blender/*.glb`, `Models/Furniture/*.glb`):**
   - Add deep button-tuft dimples & welted piping on VIP/Curved booth backrests and beveled chamfer profiles on mahogany bar rails & marble tabletops.

### B. Hand-Painted Stylized Textures (Blender + Python / PIL Procedural Painter)
Generate **high-craft stylized diffuse + roughness + normal/emission maps** (replacing flat solid colors in `Assets/Textures/PBR/` and embedded `.glb` textures):
1. **Anime Faces & Eyes (`face` / `eye` materials):**
   - Multi-layered painted **irises** (deep upper shadow crescent, saturated mid-ring, glowing lower crescent + dual crisp white catchlights).
   - Warm **skin subsurface & blush gradients** (soft peach-rose across cheeks, nose bridge, and eyelids; warm plum-rose shadow ramp).
2. **Hair & Fabric Textures:**
   - **Hair:** Anisotropic vertical strand streaks + painted **angel-ring shine band** + darker root-to-tip gradient.
   - **Satin / Velvet / Sequin Dresses:** Painted vertical fold highlights, **baked crevice AO**, and micro-sparkle emissive/specular masks for sequin & champagne gowns.
   - **Booth Leather, Marble & Brass (`Assets/Textures/PBR/`):** Richer warm-to-plum leather grain gradients, higher-contrast Nero marble gold veining, and brushed anisotropic brass maps.

---

## Pillar 2 — Bespoke Client & Menu UI (`CabaretMenuController.cs`, `HostessBenchUI.cs`, `EndShiftLedgerView.cs`)

1. **Art-Directed Cabaret Frames & Custom Icons (`Assets/Resources/UI/`):**
   - Replace generic `Studio_HairlineBox` dark rectangles with **custom chamfered art-deco / neon velvet-gold frames** and **custom icons** for traits (`Bold`, `Elegant`, `Sweet`, `Playful`), stats (`Banter`, `Energy`, `Romance`, `Service`), drinks, and hand signals.
2. **Menu Cohesion & Motion:**
   - Add **1.08× → 1.0× spring overshoot**, **staggered card deal-in** on Hostess Roster / Lineup / Dressing Room, and **shader-animated shimmer** on progress/Showtime bars.
3. **Shift Floor Readability (`BoothWorldHUD.cs`, `ShiftHudUI.cs`):**
   - Keep floating table badges ultra-compact with crisp icon-first hierarchy.

---

## Pillar 3 — Mobile 60 FPS Performance & Memory (`UniversalRP.asset`, `Renderer3D.asset`, `ClubDecorManager.cs`)

1. **Mobile URP Quality Tiers:**
   - Set default mobile target to **2× MSAA**, fast **Gaussian Depth of Field** (or toggleable Bokeh on high-end), and tune SSAO sample count so phones stay cool at **60 FPS**.
2. **Asset & Memory Optimization:**
   - Enable **SRP Batcher + GPU Instancing** across booth/furniture materials, configure **ASTC texture compression + mipmaps** on mobile builds, and **preload/pool** hostess & customer `.glb`s during hub/shift load so mid-shift spawns never hitch.

---

## Pillar 4 — Mobile Touch Ergonomics & Haptics (`BoothHudDragHandler.cs`, `HandSignalPopupUI.cs`, `CheckoutPopupUI.cs`)

1. **Tactile Drag & Snap:**
   - Magnetic booth highlight ring + subtle **scale-up on hover** when dragging a hostess card to a table, plus generous mobile hitboxes (`>= 48dp`).
2. **Mobile Haptics (`Handheld.Vibrate` / iOS & Android Taptic):**
   - Crisp light impact on card snap & hand-signal hit, medium thump on checkout payout, heavy burst on **Champagne Time!!** activation.

---

## Pillar 5 — Build Hygiene, Console Cleanup & Automated Smoke Tests

1. **Console Zero-Warning Cleanup:**
   - Re-encode any non-baseline H.264 cutscene `.mp4`s cleanly (fixing timestamp skew warnings) and eliminate per-frame `ALLOC_TEMP_MAIN` / GC spikes in `Update()` loops.
2. **Automated Unity PlayMode Smoke Tests (`Assets/Tests/`):**
   - Automated test suite verifying: **Title → Club Hub → Dressing Room → Live Shift → Fever Cut-In + Disco Ball → Checkout → End Ledger → Rival Boss** with zero console errors or null-refs.

---

## Execution Order
1. **Start immediately with Pillar 1A & 1B:** Build the Blender 5.3 + Python **Hand-Painted Texture & Sculpted Silhouette** pipeline for your **8 Platinum Hostesses (`PlatinumStyling` + `Hostess_Plat_*`), Hero Customers, and Booth/Furniture textures**!
2. **Pillar 2:** Menu UI frames, icons & spring transitions (`CabaretMenuController`, `EndShiftLedgerView`).
3. **Pillar 4:** Touch ergonomics, magnetic snap & mobile haptics.
4. **Pillar 3 & 5:** Mobile 60 FPS profiling/pooling, H.264 baseline cleanup, and PlayMode smoke tests.
