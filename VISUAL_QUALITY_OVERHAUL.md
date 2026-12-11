# CabaretClubMobile — Riot-Tier Visual, Model, Texture & "Juice" Overhaul Blueprint

> **Goal:** Upgrade `CabaretClubMobile` from a flat, dark-brown prototype into a **vibrant, warm, Riot-tier (*Teamfight Tactics* / *Wild Rift* / *Persona 5*) stylized 3D mobile game** with cohesive anime-stylized 3D models, hand-painted gradient textures, jewel-tone lighting, and addicting tactile feedback.

---

## 1. The Honest Reality: Shaders Alone Aren't Enough (Models, Textures & Animation)

Post-processing and shaders can elevate lighting and mood immediately, **but they cannot turn simple low-poly/procedural geometry or flat solid materials into Riot-quality 3D art**. Reaching true top-tier mobile quality requires **four pillars working together**:

1. **Stylized 3D Geometry & Silhouettes (Blender / Mesh Upgrades)**
   - **Hostesses & Guests:** Clean anime proportions, layered sculpted hair clumps (not helmet blobs), tailored clothing silhouettes (dress pleats, lapels, cuffs, jewelry) with clean edge flow.
   - **Hero Environment Props:** Curved, tufted plush leather booths (beveled piping & cushions), sculpted crystal chandeliers, detailed bar bottles/glassware, and rounded warm wood/brass trim—avoiding raw Unity primitives (`Cube`/`Cylinder`/`Sphere`) on focal props.
2. **Hand-Painted & Baked Texture Maps (Albedo + AO + Roughness/Metallic + Normal)**
   - **Albedo (Diffuse) Maps:** Never flat solid colors. Every booth, dress, hairpiece, and wall panel needs **baked Ambient Occlusion (AO)** in crevices, **top-to-bottom value gradients** (brighter upper surfaces, deeper grounded bases), and **painted edge highlights**.
   - **Material Separation (Roughness / Metallic):**
     - **Silk / Sequins / Satin Dresses:** High-sheen anisotropic specular + subtle glitter/normal detail.
     - **Leather Booths & Marble Tables:** Soft satin-gloss highlights (`Smoothness 0.55–0.75`) so warm chandeliers reflect softly across surfaces.
     - **Brass / Gold Trim & Crystal:** Crisp metallic (`Metallic 0.85+`) catchlights.
     - **Velvet Carpet & Walls:** Plush matte (`Smoothness 0.1–0.2`) so characters pop cleanly against the floor.
   - **Anime Faces & Hair:** Crisp multi-tone painted irises with specular catchlights, soft warm skin/blush gradients, and stylized hair-shine bands.
3. **Expressive Animation & Secondary Motion**
   - Natural idle weight-shifts, breathing, head-turns toward customers, lively drink-pouring/toast/laugh reactions, and subtle skirt/hair spring motion so characters feel alive on the floor.
4. **Cohesive Lighting, Color & Dopamine UI ("Juice")** — detailed below.

---

## 2. Stylized Toon/Cel + Rim-Light Shader (`CabaretStylizedLit.shader`)

Create a custom URP stylized shader for all 3D hostesses, guests, bartender, and hero club props:
- **Stepped Soft-Cel Shading:** Warm lit side + **deep royal plum / indigo shadow tint** (never muddy grey or pure black).
- **Colored Fresnel Rim-Light:** Warm champagne-gold / neon-magenta edge highlight so every character silhouette pops cleanly off the dark lounge booths.
- **Texture-Driven Specular & Emission:** Supports Albedo, Normal, Roughness/Smoothness, AO, and **Emissive masks** (for neon signs, glowing drink accents, chandelier bulbs, and Fever trim).

---

## 3. Jewel-Tone Color Palette, URP Post-Processing & Warmth

Replace muddy dark-brown/black ambient lighting with a **1988 Tokyo Nightlife jewel-tone palette**:
- **Shadows / Walls / Carpet:** Deep midnight plum & velvet indigo (`#1A0F2E` – `#2B153D`) — keeps the arena slightly darker and lower-contrast so characters and VFX pop.
- **Warm Key Lighting:** `2900K` champagne-gold & warm amber tabletop pools (`#FFBE6B`) illuminating every booth and the bar counter.
- **Vibrant Neon Accents:** Electric magenta (`#FF3B9A`), cyan (`#32E6FF`), and emerald (`#2AF598`) on wall signs, glassware, dresses, and interactive table beacons.
- **Runtime URP `Volume`:**
  - **ACES Filmic Tonemapping** for rich highlight roll-off.
  - **Warm Bloom** (threshold `~0.95`, soft scatter) so chandeliers, neon trim, gold coins, and Fever lights actually radiate glow.
  - **Split Toning** (warm golden-amber highlights / cool royal-plum shadows).
  - **Subtle Framing Vignette** to focus the eye on the cabaret floor.
- **Grounded Contact Shadows:** Soft contact shadow discs under every booth, hostess, and guest so nothing floats.

---

## 4. Addicting Dopamine Loop & Flying Reward "Juice"

- **0.2-Second Color-Coded Table Readability:**
  - Happy tables radiate **warm gold/pink**.
  - Hand-signal alerts pulse an unmistakable **electric-cyan / magenta beacon**.
  - Rowdy trouble flashes **warning crimson**.
  - Fever tables bathe in **magenta & gold spotlights** with spinning disco reflections.
- **Physical Flying Rewards:** On table payouts, hand-signal hits, and fan gains, spawn **glowing coins, pink hearts, and fan stars** that physically arc across the screen into the top Yen counter and Showtime gauge—triggering a crisp **scale-pop + flash** on impact.
- **Combo Streaks & Micro-Feedback:** Track consecutive good matches & hand signals (`COMBO x2 / x3 / x5!`) with rising-pitch chimes, animated floating callouts, and spring/overshoot easing (`1.08× → 1.0×`) on every button, card, and popup.

---

## 5. Clean Riot-Style Mobile HUD Hierarchy

- **Breathable Club Floor:** Auto-fade the text event log after `3.5s` so it doesn't sit as a permanent dark rectangle over the 3D scene.
- **Sleek Framing & Hierarchy:** Replace thin-bordered boxy rectangles with **chamfered translucent velvet-glass panels, beveled gold trim, bold numeric hierarchy, and animated gauge fills**, keeping `Standby`, `Table Cards`, and `Showtime` compact, readable, and snappy.

---

## 6. Recommended Execution Order

1. **Phase A — Texture & Material Audit:** Upgrade character/booth/prop materials with gradient + AO textures and roughness/metallic separation.
2. **Phase B — URP Lighting, Volume & Stylized Shader:** Deploy `CabaretStylizedLit.shader`, jewel-tone lighting, Bloom/ACES Volume, and contact shadows.
3. **Phase C — Hero 3D Model Upgrades (Blender):** Refine stiff silhouettes (booths, chandeliers, bar props, hair/outfit meshes) and add expressive idle/reaction animations.
4. **Phase D — Flying Rewards, Combos & HUD Polish:** Add arcing yen/heart VFX, streak callouts, spring UI animations, and auto-fading event feed.
