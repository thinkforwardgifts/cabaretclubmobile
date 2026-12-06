# King of Cabaret — Club Expansion & Decor Plan (v2: Purpose-Built Blender Pipeline)

> **Universal Architecture Rule (v2 Mandate):** **STOP reusing or runtime-reskinning old low-poly Unity GLBs (`ClubInterior_StudioGLB`, `Booth_Sofa_Corner.glb`).** Every tier (`4 / 6 / 8` booths), upgrade state, and theme MUST be **purpose-built from scratch in Blender**, verified in Cycles against its concept art, and exported as a clean mobile-budget `.glb` (`<= 85,000` triangles, `<= 6 MB` target) while keeping all `Booth3D_*` seat anchors (`3.25m × 2.25m` Option A footprint) and 32-state VRM animations 100% forward-facing (`0°` / `180°`) and untouched.

---

## 1. Universal Standards & Booth Compatibility

| Spec | Standard Across All Tiers (`4 / 6 / 8` Booths) |
| :--- | :--- |
| **Straight Booth Footprint (Option A)** | **`3.25m × 2.25m`** matching Unity `VelvetSofa3D` (`colBox = (3.4, 1.8, 2.6)`, `Customer3D = (-0.6, 0.24, 0.86)`) |
| **Curved Left Booths (`6 / 8` Booths)** | Smooth `bmesh` arcs (`r_in = 1.56m`, `r_out = 1.72m`, plinth `r = 1.98m`), oriented **`0°`** straight toward `-Y` |
| **Classic Velvet Pillar Globes** | Jewel-toned **Tiffany stained-glass mosaic** (`emerald green`, `ruby red`, `amber`, `gold`, `sapphire`, dark bronze lead lines) |
| **Disco Ball Placement** | Centered over the main atrium bay (`0.52m` radius in 8-booth; `0.34m` in 6-booth; `0.30m` in 4-booth) |
| **Mobile GLB Budget** | Clean PBR materials, lathed transmissive glass, and static architectural meshes batch-mergeable by material |

---

## 2. Tier Progression & Final Blender Deliverables

### Tier 1 — `4` Booths (Cozy Starter -> Upgraded)
- **Starter (Grungier Option A — Approved):** Matches [concept_4booths_starter_1796581272995.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_4booths_starter_1796581272995.jpg) with weathered scuffed wood planks, aged mottled plum damask walls, worn dusty-plum rug, matte walnut (`roughness = 0.54`), dimmer moody lighting, 9 brass dome pendants, upright piano, and Option A `3.25m × 2.25m` booths.
  - *Builder:* [build_4booth_starter_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_4booth_starter_blender.py)
  - *Renders:* [blender_4booth_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_4booth_render.png) · [concept_4booth_vs_blender.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_4booth_vs_blender.png)
- **Upgraded (All 6 Yen Upgrades + 4 Themes):** Adds 4 crystal chandeliers, centered disco ball, Koi fish aquarium bar, raised white marble Grand Piano stage, Champagne Tower, Nero-marble Orchid Urn, and Hostess Podium stanchion.
  - *Builder:* [build_4booth_upgraded_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_4booth_upgraded_blender.py)
  - *Renders:* [blender_4booth_upgraded_classic_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_4booth_upgraded_classic_render.png) · [blender_4booth_upgraded_imperial_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_4booth_upgraded_imperial_render.png) · [blender_4booth_upgraded_roppongi_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_4booth_upgraded_roppongi_render.png) · [blender_4booth_upgraded_sakura_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_4booth_upgraded_sakura_render.png)

### Tier 2 — `6` Booths (Open Left Wing `-18.5m` + Stepped Row 2 `+0.28m` + Bar Dais `+0.64m`)
- **Base (No Upgrades):** Matches [cabaret_6booth_anime_bg_clean_1796570965557.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/cabaret_6booth_anime_bg_clean_1796570965557.jpg) — full-floor crimson damask carpet, 5-medallion runner, cream-ivory diamond wall panels, 4 crystal chandeliers, curio cabinet, and two-tier backlit bar.
  - *Builder & Render:* [build_6booth_starter_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_6booth_starter_blender.py) -> [blender_6booth_starter_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_6booth_starter_render.png)
- **Upgraded (All 6 Yen Upgrades + 4 Concept-Matched Themes):** Expands left wall to `-18.5m` with seamless back-wall panels (eliminating any closed-corner look), centered disco ball, Koi fish aquarium bar, 4-tier champagne coupe pyramid, 6-spray cascading Orchid Urn, and raised white marble Grand Piano stage.
  - *Builder:* [build_6booth_upgraded_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_6booth_upgraded_blender.py)
  - *Renders & Comparisons:*
    - Classic: [blender_6booth_upgraded_classic_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_6booth_upgraded_classic_render.png)
    - Imperial Gold: [blender_6booth_upgraded_imperial_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_6booth_upgraded_imperial_render.png) · [concept_vs_blender_6booth_imperial.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_vs_blender_6booth_imperial.png)
    - Neon Roppongi Cyber: [blender_6booth_upgraded_roppongi_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_6booth_upgraded_roppongi_render.png) · [concept_vs_blender_6booth_roppongi.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_vs_blender_6booth_roppongi.png)
    - Kyoto Sakura Blossom: [blender_6booth_upgraded_sakura_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_6booth_upgraded_sakura_render.png) · [concept_vs_blender_6booth_sakura.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_vs_blender_6booth_sakura.png)

### Tier 3 — `8` Booths (Grand Velvet 3-Tier Showcase Stage)
Distinct restyled architecture matching [concept_8booths_grand_velvet_1796581321294.jpg](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/concept_8booths_grand_velvet_1796581321294.jpg):
- **3-Tier Elevation (Clears Row 2 on Wide & Booth Zoom-In):**
  - **Level 1 (`z = 0.0m`):** Dark veined Nero Marquina marble floor, crimson/gold medallion runner, Front Row (`Booth_1–3`, `CurvedBooth_1`), and compact right stanchions.
  - **Level 2 (`z = 0.45m`):** Crimson-carpeted Mezzanine with white travertine risers, illuminated gold under-step trim, stairs, Row 2 (`Booth_4–6`, `CurvedBooth_2`), and raised Double Entrance Doors (`z = 0.45m` on `9.65m` right wall).
  - **Level 3 (`z = 0.95m`):** Gleaming white travertine **Grand Showcase Stage** (`y = 3.12m` back edge) holding the **flush-base Concert Grand Piano** (hidden cleanly below by `CurvedBooth_2`), **ornate 5-tier Crystal Champagne Fountain** (12-rib fluted pedestal, 12 base crystal coupes, hanging prism fringes), **`8.20m` Koi Aquarium Bar** (3 arched bays, 11 bottles/shelf, 9 3D koi, 48 plants, 6 stools), **Imperial Orchid Urn**, and raised **Staff Door** (`z = 0.95m`).
- **Base (No Upgrades):** 5 brass dome pendants, solid walnut & brass-paneled `8.20m` front bar, upright walnut piano on Level 3.
  - *Builder & Renders:* [build_8booth_grand_velvet_base_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_8booth_grand_velvet_base_blender.py) -> [blender_8booth_grand_velvet_base_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_8booth_grand_velvet_base_render.png) · [comparison_8booth_base_vs_v2.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/comparison_8booth_base_vs_v2.png)
- **Upgraded v2 + All 4 Themes:**
  - *Builder:* [build_8booth_grand_velvet_blender.py](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/build_8booth_grand_velvet_blender.py)
  - *4-Theme Overview:* [grid_8booth_all_4_themes.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/grid_8booth_all_4_themes.png)
  - *Individual Renders & GLBs:*
    - Classic v2: [blender_8booth_grand_velvet_v2_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_8booth_grand_velvet_v2_render.png) · [club_8booth_grand_velvet_v2.glb](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/club_8booth_grand_velvet_v2.glb)
    - Imperial Gold: [blender_8booth_grand_velvet_imperial_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_8booth_grand_velvet_imperial_render.png) · [club_8booth_grand_velvet_imperial.glb](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/club_8booth_grand_velvet_imperial.glb)
    - Neon Roppongi Cyber: [blender_8booth_grand_velvet_roppongi_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_8booth_grand_velvet_roppongi_render.png) · [club_8booth_grand_velvet_roppongi.glb](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/club_8booth_grand_velvet_roppongi.glb)
    - Kyoto Sakura Blossom: [blender_8booth_grand_velvet_sakura_render.png](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/blender_8booth_grand_velvet_sakura_render.png) · [club_8booth_grand_velvet_sakura.glb](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/scratch/club_8booth_grand_velvet_sakura.glb)

---

## 3. Concept-Matched Theme Specs (`Classic / Imperial / Roppongi / Sakura`)

1. **Classic Velvet *(Default)*:** Deep crimson damask/carpet + walnut + crimson velvet booths + colorful Tiffany stained-glass mosaic pillar globes.
2. **Imperial Gold Lounge:** Textured burnished amber-gold damask carpet, cream-ivory foreground runner, cream-silk back panels with gold diamonds, two-tone booths (espresso-bronze Row 1 + caramel Row 2/curved), and warm amber-gold filigree globes & chandeliers.
3. **Neon Roppongi Cyber:** Midnight-navy damask floor, dark obsidian walls with **hollow electric-cyan neon diamond outlines**, alternating **cyan (`left`) & magenta (`right`) chandeliers and back-bar bays**, alternating **cyan/magenta glowing pillar orbs**, neon table coaster rings, cyan under-step trim, and cyan/magenta foreground runner.
4. **Kyoto Sakura Blossom:** Mapped [cabaret_carpet_sakura.png](file:///C:/Users/erics/CabaretClubMobile/Assets/Resources/Textures/cabaret_carpet_sakura.png) floor, [sakura_wall_panel.png](file:///C:/Users/erics/CabaretClubMobile/Assets/Resources/Textures/sakura_wall_panel.png) back panels (no wall diamonds), honey-hinoki woodwork, deep wine-plum velvet booths with blush-sakura/plum pillows, **cylindrical warm-lit shoji paper pillar lanterns**, and soft sakura chandeliers.

---

## 4. Archive & Preserved Unity Constraints
- **Archived Superseded Drafts:** `94` old/superseded plan v1, earlier draft renders, QA comparisons, helper generator scripts, and Unity QA logs moved cleanly to [archive](file:///C:/Users/erics/.gemini/antigravity/brain/aa239b22-2a7d-460e-a73d-63287a4c7942/archive).
- **Zero Animation Breakage:** All `Booth3D_*` seat anchors, colliders (`3.25m × 2.25m`), `SeatedPartnerFacingRot = 180° ± 28°`, and 32 `CabaretAnimStateName` VRM states remain untouched.
