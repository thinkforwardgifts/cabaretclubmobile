# Hostess Master Roster & V2 Upgrade Notes (`v12.10` — Finalized `2026-12-10`)

**Version:** `v12.10` (Frozen archive: `Archive/HostessModels_v12.10/`, live Unity path: `Assets/Resources/HostessModels_v2/`, verified `UNITY_EXIT=0`)  
**Status:** Active in-game (`PortraitCache.cs` + `Booth3DVisuals.cs` + `RecruitRosterCatalog.cs`)  
**Total Active Hostesses:** **40** (**8 Headliners** + **32 Non-Headliner Recruits**, 4 per archetype across 8 silhouettes)  
**Customers:** Unchanged (`Assets/Resources/CustomerModels/` & `Assets/Resources/Portraits/Customers/` untouched; MakeHuman V2 test files archived to `Archive/MakeHuman_Customers_v2/`).

---

## 1. What Changed in `12/6 v4` (VRoid Models, Eyes, Faces, Hair, Sprites & Wiring)

### VRoid / Blender Model & Material Enhancements
- **VRoid-First Pipeline:** Upgraded all **8 Headliners** directly from `RawAssets/HeadlinerHostesses3D/*.blend` and all **32 Archetypes** from `Assets/Resources/HostessModels/Hostess_Arch_01..08.glb` into `Assets/Resources/HostessModels_v2/` (preserving V1 `HostessModels/` untouched).
- **Eyes (`eyeiris`):**
  - Switched iris coloring to luminance-driven RGB with `multiply_fac=0.0` so **both eyes match identically** without double-multiplying.
  - Added crisp painted anime white catchlights and dark pupil centers.
  - Changed `eyeiris` material from glossy (`rough=0.06, spec=0.65`) to `rough=0.65, spec=0.02`, eliminating the square area-light glare that washed out iris color.
- **Clean Faces & Eye-Level Lighting (`face_00`):**
  - Removed `dlip` UV painting (`v_uv = 0.197`, which mapped to the VRoid chin tip and caused a pink chin mark) and set `face_00` to `force_flat=True` with zero cheek blush.
  - Lowered Key (`head_z + 0.08`) and Fill (`head_z + 0.06`) area lights to eye level (`86°` pitch) for soft, even facial illumination without overhead chin shadows.
- **Hair, Kimono & Rigging Fixes:**
  - Mapped `ClassicBlackToon` (`arch_h21`–`h24`), `TallPlatToon` (`arch_h11`–`h14`), and `KimonoBlackToon` (`arch_h31`–`h34`) to `hair_col` instead of falling through to `dress_col`.
  - Mapped `JubanWhite` to crisp white `(0.96, 0.96, 0.98)` and `KimonoObi` / `belt` to contrasting accent tones.
  - Added a fitted inner `HairScalpCap` bound to `J_Bip_C_Head` on Silhouette 3 (`arch_h11`–`h14`) to eliminate front hairline gaps.
  - Stripped stray arm/hand vertex groups from `Outfit_*` meshes on `Hostess_Plat_01_v2` (Yuzuki) and `Hostess_Plat_05_v2` (Koharu).
  - Lowered portrait arms using actual bone-direction vectors (`(LowerArm.head - UpperArm.head)`) so all 40 sprites render with relaxed arms down (including Kimono `KimonoTamoto` sleeves) while keeping exported `.glb` rigs in T-pose for Unity's Humanoid Animator.

### 3D VRoid Sprites & Runtime Wiring
- **3D VRoid Portraits as Sprites:** Rendered 512×512 portraits for all 8 Headliners (`plat_01_v2.png`–`plat_08_v2.png`) and 32 Recruits (`arch_hXX_v2.png`) in `Assets/Resources/Portraits/Hostesses_v2/`, with `textureType: 8` (`spriteMode: 1`) `.meta` files.
- **Sprite Wiring (`Assets/Scripts/Core/PortraitCache.cs`):** `ResolveKey` now maps `r01`–`r39` recruits to `Hostesses_v2/{portraitKey}_v2` and Headliners (`hos_1`–`hos_8` / `h1`–`h8`) to `Hostesses_v2/plat_{n:D2}_v2`.
- **3D Model Wiring (`Assets/Scripts/Floor/Booth3DVisuals.cs`):** `ResolveHostessModelKey` now loads `HostessModels_v2/arch_hXX_v2` and `HostessModels_v2/Hostess_Plat_XX_v2`. `ApplyHostessAppearance` skips runtime `ApplyHostessLook` re-tinting when `mover.usesBespokeModel` is true so each pre-colored V2 model matches its sprite 1:1.

### Roster Culling
- Cut the 5th girl from each of the 8 archetypes (`r05` Bessie, `r10` Eleanor, `r13` Greta, `r20` Chiyo, `r25` Bianca, `r30` Maeve, `r35` Simone, `r40` Freya) from `RecruitRosterCatalog.cs` and moved their 24 `.glb`/`.png`/`.meta` files to `Archive/Cut_Hostesses_v2/`.

---

## 2. Master List: 8 Headliners (`Platinum`)

Unlocked automatically as you conquer Rival Clubs across districts (`ClubProgressionManager.cs`).

| ID | Name | Model (`HostessModels_v2/`) | Sprite (`Portraits/Hostesses_v2/`) | Hair | Eyes | Dress / Outfit |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `hos_1` / `h1` | **Yuzuki** | `Hostess_Plat_01_v2.glb` | `plat_01_v2.png` | Chestnut brown | Warm amber | Ivory sweetheart bodice & tulle skirt |
| `hos_2` / `h2` | **Sakura** | `Hostess_Plat_02_v2.glb` | `plat_02_v2.png` | Jet black | Violet | Black & silver-trimmed evening gown |
| `hos_3` / `h3` | **Hinata** | `Hostess_Plat_03_v2.glb` | `plat_03_v2.png` | Honey blonde | Emerald green | Gold one-shoulder mini dress |
| `hos_4` / `h4` | **Reika** | `Hostess_Plat_04_v2.glb` | `plat_04_v2.png` | Auburn red | Ruby red | Crimson halter plunge gown & gloves |
| `hos_5` / `h5` | **Koharu** | `Hostess_Plat_05_v2.glb` | `plat_05_v2.png` | Lavender silver | Sky blue | Pastel lilac strapless dress |
| `hos_6` / `h6` | **Chika** | `Hostess_Plat_06_v2.glb` | `plat_06_v2.png` | Icy silver-white | Ice blue | Deep plum-navy strapless gown |
| `hos_7` / `h7` | **Kanae** | `Hostess_Plat_07_v2.glb` | `plat_07_v2.png` | Mahogany brown | Olive green | Emerald off-shoulder gown |
| `hos_8` / `h8` | **Mirai** | `Hostess_Plat_08_v2.glb` | `plat_08_v2.png` | Platinum white | Teal | Hot-pink strapless mini (tan skin) |

---

## 3. Master List: 32 Non-Headliner Recruits (`RecruitRosterCatalog.cs`)

Unlocked by Tokyo Region Level (`Lv.1`–`Lv.5`) and hired with Club Cash (¥) in **SCOUT & HIRE**.

### Region Lv.1 (6 Bronze — Unlocked at Start; `r01`–`r04` Auto-Starter)
| ID | Name | Tier | Cap | Hire (¥) | Model & Sprite Key | Archetype | Look Summary |
| :--- | :--- | :--- | :---: | :---: | :--- | :---: | :--- |
| `r01` | **Toshiko** | Bronze | 56 | ¥14k | `arch_h01_v2` | Sil 1 | Burgundy wrap dress, silver curls & pearls |
| `r02` | **Mama D** | Bronze | 57 | ¥16k | `arch_h02_v2` | Sil 1 | Plum wrap dress, silver curls, warm brown skin |
| `r03` | **Mireille** | Bronze | 58 | ¥18k | `arch_h03_v2` | Sil 1 | Slate-grey wrap dress, platinum curls & specs |
| `r04` | **Soon-Ja** | Bronze | 59 | ¥20k | `arch_h04_v2` | Sil 1 | Teal wrap dress, dark curls & jade drops |
| `r06` | **Fumiko** | Bronze | 61 | ¥15k | `arch_h21_v2` | Sil 5 | Charcoal sheath, black updo & glasses |
| `r07` | **Clara** | Bronze | 62 | ¥26k | `arch_h22_v2` | Sil 5 | Navy sheath, chestnut hair & glasses |

### Region Lv.2 (4 Bronze + 3 Silver)
| ID | Name | Tier | Cap | Hire (¥) | Model & Sprite Key | Archetype | Look Summary |
| :--- | :--- | :--- | :---: | :---: | :--- | :---: | :--- |
| `r08` | **Mei-Ling** | Bronze | 63 | ¥28k | `arch_h23_v2` | Sil 5 | Crimson sheath, black hair & glasses |
| `r09` | **Ananya** | Bronze | 64 | ¥30k | `arch_h24_v2` | Sil 5 | Plum sheath, dark hair, specs, rich brown skin |
| `r11` | **Kurumi** | Bronze | 65 | ¥34k | `arch_h36_v2` | Sil 8 | Dusty-rose tea dress, chestnut bob & pearls |
| `r12` | **Hanae** | Bronze | 65 | ¥36k | `arch_h38_v2` | Sil 8 | Lavender tea dress, chestnut hair & pearls |
| `r14` | **Rosa** | Silver | 68 | ¥48k | `arch_h37_v2` | Sil 8 | Warm-amber tea dress, dark waves & gold |
| `r15` | **Amina** | Silver | 69 | ¥52k | `arch_h39_v2` | Sil 8 | Terracotta tea dress, black hair, deep brown skin |
| `r16` | **Riko** | Silver | 70 | ¥56k | `arch_h06_v2` | Sil 2 | Powder-blue babydoll & bolero, black bob |

### Region Lv.3 (7 Silver)
| ID | Name | Tier | Cap | Hire (¥) | Model & Sprite Key | Archetype | Look Summary |
| :--- | :--- | :--- | :---: | :---: | :--- | :---: | :--- |
| `r17` | **Min-Ji** | Silver | 70 | ¥60k | `arch_h07_v2` | Sil 2 | Coral babydoll & bolero, chestnut bob |
| `r18` | **Linh** | Silver | 71 | ¥64k | `arch_h08_v2` | Sil 2 | Mint babydoll & bolero, black bob |
| `r19` | **Pippa** | Silver | 71 | ¥68k | `arch_h09_v2` | Sil 2 | Buttercup babydoll & bolero, blonde bob |
| `r21` | **Kiki** | Silver | 73 | ¥76k | `arch_h26_v2` | Sil 6 | Hot-pink mini, platinum twintails, tan skin |
| `r22` | **Ploy** | Silver | 73 | ¥80k | `arch_h27_v2` | Sil 6 | Gold mini, blonde twintails, golden tan skin |
| `r23` | **Tasha** | Silver | 74 | ¥84k | `arch_h28_v2` | Sil 6 | Teal cutout mini, black twintails, warm brown skin |
| `r24` | **Yuna-Rae** | Silver | 74 | ¥88k | `arch_h29_v2` | Sil 6 | Onyx cutout mini, icy-platinum twintails, bronze tan |

### Region Lv.4 (2 Silver + 6 Gold)
| ID | Name | Tier | Cap | Hire (¥) | Model & Sprite Key | Archetype | Look Summary |
| :--- | :--- | :--- | :---: | :---: | :--- | :---: | :--- |
| `r26` | **Soo-Hyun** | Silver | 75 | ¥96k | `arch_h32_v2` | Sil 7 | Indigo kimono, black updo & white collar |
| `r27` | **Sako** | Silver | 76 | ¥100k | `arch_h33_v2` | Sil 7 | Blush-pink kimono, chestnut updo & white collar |
| `r28` | **Tsubaki** | Gold | 78 | ¥118k | `arch_h31_v2` | Sil 7 | Crimson kimono, black updo & gold kanzashi |
| `r29` | **Xinyi** | Gold | 79 | ¥126k | `arch_h34_v2` | Sil 7 | Emerald kimono, black updo & white collar |
| `r31` | **Valentina** | Gold | 80 | ¥145k | `arch_h16_v2` | Sil 4 | Crimson off-shoulder gown, chestnut waves |
| `r32` | **Reina** | Gold | 81 | ¥155k | `arch_h17_v2` | Sil 4 | Wine off-shoulder gown, black waves |
| `r33` | **Isabela** | Gold | 82 | ¥165k | `arch_h18_v2` | Sil 4 | Royal-violet gown, auburn waves |
| `r34` | **Jiwon** | Gold | 82 | ¥175k | `arch_h19_v2` | Sil 4 | Sapphire off-shoulder gown, platinum waves |

### Region Lv.5 (4 Gold)
| ID | Name | Tier | Cap | Hire (¥) | Model & Sprite Key | Archetype | Look Summary |
| :--- | :--- | :--- | :---: | :---: | :--- | :---: | :--- |
| `r36` | **Svetlana** | Gold | 84 | ¥200k | `arch_h11_v2` | Sil 3 | Midnight-navy slit gown, platinum bun |
| `r37` | **Camila** | Gold | 84 | ¥215k | `arch_h12_v2` | Sil 3 | Emerald slit gown, chestnut updo, golden tan |
| `r38` | **Ayaka** | Gold | 85 | ¥230k | `arch_h13_v2` | Sil 3 | Obsidian slit gown, black updo |
| `r39` | **Nadia** | Gold | 85 | ¥245k | `arch_h14_v2` | Sil 3 | Champagne slit gown, black updo, olive tan |
