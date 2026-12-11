# *King of Cabaret* — Female Hostess Archetypes & 40-Roster Baseline (`v12.10`)

> **Version:** `v12.10` (Finalized `2026-12-10` — all 40 hostess GLBs archived in `Archive/HostessModels_v12.10/` and active in `Assets/Resources/HostessModels_v2/`, `UNITY_EXIT=0`)  
> **Visual Target:** All 3D Blender/Unity models for the 8 Fixed Female Archetype Bases must match the proportions, silhouettes, facial character, hairstyles, and fixed outfits established in the two baseline lineup sheets below.

---

## 1. Visual Baseline Reference Sheets

### Archetypes 1–4
![Archetypes 1 to 4 Baseline](References/archetypes_1_to_4_baseline.jpg)

### Archetypes 5–8
![Archetypes 5 to 8 Baseline](References/archetypes_5_to_8_baseline.jpg)

---

## 2. Production Rules & Architecture

1. **6 Customizable Platinum Hostesses**:
   - Built from the unified VRoid Platinum female base (`RawAssets/VRoid/Backup_AvatarSample_A.vrm`).
   - Fully customizable via `PlatinumWardrobeCatalog.cs` (48 modular items across Dress, Hairstyle, Makeup, Tiara, Glasses, Earrings, Necklace).
   - Full `CabaretVrmPoseDriver.cs` animation & `Face.M_F00_000_00_Fcl_*` blendshape support.

2. **8 Fixed Female Archetype Base Models (Non-Customizable)**:
   - Each archetype has **1 fixed base body/face/outfit `.glb`** (`Hostess_Arch_01.glb` – `08.glb`) derived from `Backup_AvatarSample_A.vrm` in Blender (`64` `J_Bip_*` bones + `Face.M_F00_000_00_Fcl_*` morphs preserved).
   - **Dynamic Personalities & Specialty Leans**: Personality bios, Look traits (`Sexy`, `Beauty`, `Cute`, `Funny`), and Service leans (`Talk`, `Party`, `Love`, `Skill`) are assigned dynamically per recruit in `RecruitRosterCatalog` / `HostessData`, independent of the 3D visual base.
   - **Minimal Variations**: Recruits sharing an archetype use the **same fixed outfit mesh**, varying only by **dress color** (`MaterialPropertyBlock`), **hair color + 2–3 curated `Prop_Hair_*` styles**, and **small jewelry/glasses toggles** (`J_Bip_C_Head` / `J_Bip_C_UpperChest`).

---

## 3. The 8 Archetype Base Specs & 40 Hostesses (5 Each)

### Archetype 1: Older "Grandma" Matron
- **Visual Target**: Late 50s–60s (`0.94×` height); fuller, soft-bellied matronly figure, lower mature bust, fuller arms/thighs/calves; warm smiling hazel eyes, silver-grey brows, soft smile lines; voluminous silver-grey permed/fro-like bob; **fixed outfit**: comfortable velvet V-neck wrap-dress with 3/4 cardigan sleeves, waist sash, pearl brooch, reading glasses.
- **Hair Variants**: (A) Voluminous silver-grey curly perm, (B) Soft permed auntie bob, (C) Curly updo.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 1 | **Etsuko Morita** (Osaka, Japan) | Burgundy / Reading glasses + pearl brooch | **Talk / Skill** (Funny) | Retired *okonomiyaki* stall owner whose shop burned down; works nights to rebuild her neighborhood kitchen without taking loans from loan sharks. |
| 2 | **Dolores "Mama D" Reyes** (Manila, Philippines) | Plum / Gold hoop studs + bead necklace | **Party / Love** (Funny) | Former cruise-ship lounge singer in her 60s; missed the spotlight and the laughter of late-night crowds after retiring to Osaka. |
| 3 | **Mireille Laurent** (Lyon, France) | Charcoal / Reading glasses + silver brooch | **Talk / Love** (Beauty) | Ex-pastry chef whose arthritis ended 4 a.m. baking shifts; pours her warmth and sharp wit into comforting stressed executives. |
| 4 | **Soon-Ja Park** (Busan, South Korea) | Deep Teal / Pearl brooch (no glasses) | **Skill / Talk** (Cute) | Raised three kids alone running a night market stall; works to fund her granddaughter's conservatory cello tuition. |
| 5 | **Bessie Mae Holloway** (New Orleans, USA) | Warm Plum / Gold bead necklace + glasses | **Party / Talk** (Funny) | Former jazz club bartender who moved to Japan with her late husband; keeps working because quiet evenings at home bore her to tears. |

---

### Archetype 2: Petite / Youthful
- **Visual Target**: Early 20s (`0.90×` height); noticeably shorter, delicate slender frame; large bright eyes, rosy cheeks, shorter cute chin; cropped asymmetrical bob; **fixed outfit**: fitted A-line cocktail mini-dress with cropped bolero.
- **Hair Variants**: (A) Cropped asymmetrical bob, (B) Fluffy chin-length bob w/ blunt bangs, (C) Short pixie w/ side sweep.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 6 | **Riko Tanabe** (Fukuoka, Japan) | Sky Blue / Silver stud earrings | **Party / Cute** (Funny) | Struggling indie-game pixel artist who needs steady rent money while finishing her first mobile game demo. |
| 7 | **Min-Ji Seo** (Seoul, South Korea) | Coral / Star hairclip + thin pendant | **Love / Cute** (Cute) | Former K-pop trainee who aged out of idol contracts; channels her stage charm and fan-service instincts into winning over lonely regulars. |
| 8 | **Linh Nguyen** (Ho Chi Minh City, Vietnam) | Mint / Pearl studs (no clip) | **Talk / Skill** (Cute) | Engineering exchange student working part-time to pay international lab fees without burdening her parents back home. |
| 9 | **Pippa Bennett** (Brighton, UK) | Lemon / Silver ear-cuff + hairclip | **Party / Funny** (Funny) | Gap-year street photographer enchanted by neon Sotenbori; took the job to fund a darkroom and document nightlife culture. |
| 10 | **Chiyo Fujita** (Kyoto, Japan) | Powder Blue / Tiny gold pendant | **Skill / Talk** (Beauty) | Runs a tiny struggling family incense shop by day; works evenings to pay off her father's lingering medical bills. |

---

### Archetype 3: Tall / Statuesque
- **Visual Target**: Mid–late 20s (`1.08×` height); tallest, long-legged athletic model frame; sculpted cheekbones, longer refined chin, sleek upturned almond eyes; sleek high ponytail; **fixed outfit**: floor-length side-slit evening column gown.
- **Hair Variants**: (A) Sleek high ponytail, (B) Long straight hime-cut, (C) Low sleek power-bun.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 11 | **Svetlana Volkova** (St. Petersburg, Russia) | Midnight Blue / Silver drop earrings | **Skill / Beauty** (Beauty) | Former rhythmic gymnast sidelined by a knee injury; uses her poise and discipline to handle high-stakes Mega-Rich tables effortlessly. |
| 12 | **Camila Ferreira** (São Paulo, Brazil) | Emerald / Gold drop earrings + thin chain | **Party / Sexy** (Sexy) | Runway model who grew tired of unpredictable agency gigs; prefers the reliable cash and lively energy of cabaret VIP booths. |
| 13 | **Ayaka Kurosawa** (Tokyo, Japan) | Onyx / Pearl drop earrings | **Talk / Skill** (Beauty) | Former corporate paralegal who quit after corporate burnout; treats high-roller negotiation like closing a courtroom deal. |
| 14 | **Nadia Al-Mansoor** (Amman, Jordan) | Champagne / Gold chain necklace | **Love / Beauty** (Beauty) | Architecture grad student saving for a Tokyo studio fellowship; loves observing how lighting and atmosphere shape human mood. |
| 15 | **Freya Lindqvist** (Stockholm, Sweden) | Deep Emerald / Silver drops (minimal) | **Talk / Party** (Funny) | Tall, deadpan translator who took the job to master colloquial Kansai-ben and pay off her student flat. |

---

### Archetype 4: Curvy / Hourglass Glam
- **Visual Target**: Early–mid 30s (`1.00×` height); fuller hourglass bust, deeply cinched waist, wide hips; alluring upturned eyes, bold crimson lips, winged eyeliner; side-parted shoulder waves; **fixed outfit**: off-shoulder ruched satin cocktail dress.
- **Hair Variants**: (A) Side-parted shoulder waves, (B) Voluminous Hollywood curls (half-up), (C) Messy French twist.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 16 | **Valentina Rossi** (Milan, Italy) | Crimson / Ruby drop earrings | **Sexy / Love** (Sexy) | Former boutique buyer whose small fashion label folded; works to clear supplier debt and relaunch her own eveningwear line. |
| 17 | **Reina Takahashi** (Yokohama, Japan) | Wine / Gold choker + bangle | **Skill / Sexy** (Beauty) | Ex-sommelier from a Michelin restaurant; joined for the high champagne commissions and zero daytime micromanagement. |
| 18 | **Isabela Morales** (Mexico City, Mexico) | Royal Purple / Silver drops + bangle | **Party / Love** (Funny) | Latin ballroom instructor whose dance studio flooded; working a few seasons to fund the studio's full renovation. |
| 19 | **Jiwon Han** (Daegu, South Korea) | Cobalt / Velvet choker | **Talk / Sexy** (Sexy) | Sharp-tongued beauty influencer recovering from a messy agency split; rebuilding her savings independently away from sponsors. |
| 20 | **Simone Baptiste** (Montreal, Canada) | Deep Crimson / Pearl drops | **Love / Skill** (Beauty) | Bilingual hotel concierge who realized cabaret VIPs tip five times better than five-star hotel lobbies. |

---

### Archetype 5: Reserved / Classic Tailored
- **Visual Target**: Late 20s–30s (`1.00×` height); lean, straight, slightly square-shouldered build; calm narrower eyes, composed oval jaw; neat low chignon/bun; **fixed outfit**: high-neck sleeveless sheath dress with tailored waist belt.
- **Hair Variants**: (A) Neat low chignon/bun, (B) Straight collar-length bob, (C) Braided crown updo.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 21 | **Fumiko Aizawa** (Kanazawa, Japan) | Charcoal / Thin-frame glasses + pearl studs | **Talk / Skill** (Beauty) | Former university librarian whose branch closed; remembers every regular's birthday, drink, and favorite baseball team. |
| 22 | **Clara Vance** (Boston, USA) | Navy / Delicate silver necklace | **Skill / Talk** (Beauty) | Disillusioned finance analyst paying off MBA loans fast so she can start an ethical micro-lending fund. |
| 23 | **Mei-Ling Zhou** (Taipei, Taiwan) | Ivory / Pearl studs (no glasses) | **Love / Skill** (Cute) | Classical cellist saving for a rare instrument restoration; finds quiet joy in soothing anxious, overworked guests. |
| 24 | **Ananya Sharma** (Mumbai, India) | Deep Plum / Thin glasses + gold studs | **Talk / Party** (Funny) | Tech QA lead by day who surprisingly thrives on late-night banter; works to fund her younger brother's medical residency. |
| 25 | **Eleanor Hughes** (Edinburgh, UK) | Navy / Gold belt buckle + pearl necklace | **Skill / Love** (Beauty) | Antique appraiser in Japan for a museum fellowship; moonlights to afford rare Japanese ceramics for her collection. |

---

### Archetype 6: Flashy / Nightlife Trendsetter
- **Visual Target**: Early 20s (`0.96×` height); compact toned hourglass build with warm golden-tan skin; vivid upturned eyes, glossy pink lips; voluminous wavy twin-tails; **fixed outfit**: asymmetrical halter mini-dress.
- **Hair Variants**: (A) Voluminous wavy twin-tails, (B) High messy space-buns w/ long strands, (C) Layered wolf-cut / gyaru curls.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 26 | **Kira "Kiki" Sasaki** (Shibuya, Japan) | Magenta / Gold hoop earrings | **Party / Funny** (Cute) | Aspiring club DJ saving up for custom turntables and studio monitors; treats every booth like a warm-up set. |
| 27 | **Ploy Wattana** (Bangkok, Thailand) | Gold-Sequin / Layered chain necklace | **Sexy / Party** (Sexy) | Street-food entrepreneur's daughter who wants to open a trendy Thai-fusion late-night bar in Osaka. |
| 28 | **Tasha Brooks** (Atlanta, USA) | Teal / Large hoops + layered chain | **Party / Talk** (Funny) | Touring backup dancer grounded in Japan after her tour ended; fell in love with Osaka's nightlife and stayed. |
| 29 | **Yuna-Rae Cho** (Incheon, South Korea) | Black / Silver hoops | **Love / Party** (Cute) | Nail-salon artist building capital to open her own 24-hour luxury nail & lash studio for nightlife workers. |
| 30 | **Bianca Silva** (Rio de Janeiro, Brazil) | Hot Magenta / Gold chain | **Sexy / Skill** (Sexy) | Former carnival costume designer who loves bold silhouettes and works to buy industrial embroidery machines. |

---

### Archetype 7: Traditional / Kimono-Gown
- **Visual Target**: Early 30s (`0.98×` height); narrow, sloped-shoulder graceful build; porcelain skin, serene narrow eyes, vivid cherry-red lips; classic updo with kanzashi pin; **fixed outfit**: modern kimono-inspired wrap gown with obi sash.
- **Hair Variants**: (A) Classic geisha-inspired chignon, (B) Low twisted updo w/ side-swept bangs, (C) Long straight w/ half-up clip.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 31 | **Tsubaki Mizuno** (Nara, Japan) | Deep Burgundy / Gold kanzashi pin | **Skill / Beauty** (Beauty) | Former *ryokan* (traditional inn) hostess whose family inn went under; brings flawless etiquette to high-roller booths. |
| 32 | **Soo-Hyun Kang** (Gyeongju, South Korea) | Indigo / Jade hairpin + pearl drop | **Talk / Love** (Beauty) | Traditional textile restorer working nights to buy out her late mentor's historic dye workshop. |
| 33 | **Sakurako "Sako" Abe** (Nagasaki, Japan) | Sakura Pink / Lacquer comb | **Cute / Love** (Cute) | Grew up in a strict tea-ceremony household and joined the cabaret secretly to experience modern freedom and independence. |
| 34 | **Xinyi Chen** (Suzhou, China) | Forest Green / Pearl drop + silver pin | **Skill / Talk** (Beauty) | Calligrapher and silk painter funding an independent gallery exhibition in Kyoto. |
| 35 | **Maeve O'Connor** (Dublin, Ireland) | Indigo / Silver kanzashi + pearl studs | **Party / Talk** (Funny) | Folklore researcher obsessed with Japanese craft; works to extend her visa and travel rural craft towns on weekends. |

---

### Archetype 8: Warm / Fuller "Big Sister"
- **Visual Target**: Mid 30s–40s (`0.98×` height); soft pear-shaped build with fuller bust, fuller hips/thighs, and fuller upper arms; warm gentle downturned eyes, rosy blush; warm shoulder-length curls; **fixed outfit**: modest ruffled midi wrap-dress.
- **Hair Variants**: (A) Warm shoulder-length curls, (B) Soft side-braid over one shoulder, (C) Loose low ponytail w/ soft bangs.

| # | Name & Origin | Color / Jewelry Variant | Dynamic Lean | Bio & Reason for Working Here |
|---|---|---|---|---|
| 36 | **Kurumi Honda** (Sapporo, Japan) | Rose / Pearl choker | **Love / Talk** (Cute) | Former kindergarten teacher who couldn't live on entry-level pay; naturally mothers tired salarymen until their stress melts away. |
| 37 | **Rosa Delgado** (Madrid, Spain) | Warm Amber / Gold stud earrings | **Party / Love** (Funny) | Former tapas-bar manager who moved to Osaka for love, stayed after the breakup, and thrives on warm hospitality. |
| 38 | **Hanae Sato** (Sendai, Japan) | Dusty Lavender / Pearl choker + studs | **Skill / Love** (Cute) | Vet-tech student working night shifts to pay for emergency-clinic training and care for three rescue cats. |
| 39 | **Amina Diallo** (Dakar, Senegal) | Peach / Gold choker | **Talk / Skill** (Beauty) | Multilingual import/export coordinator saving seed money for her own fair-trade coffee roasting business. |
| 40 | **Greta Lindner** (Vienna, Austria) | Rose / Pearl studs | **Love / Party** (Funny) | Former opera chorus singer who lost her voice for classical aria roles; still commands a cozy booth with her warm laugh. |
