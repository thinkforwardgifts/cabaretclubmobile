# 3D Anime Conversion Master Plan
**Project:** *King of Cabaret* (`CabaretClubMobile`)  
**Direction Lock:** Clean, Modern 3D Anime Aesthetic (*Persona 5* / *Catherine* mature cabaret tone — NOT chibi, NOT realistic PBR mannequins)  
**Core Rule:** Convert gradually in strict order. **Never break the playable build.** Preserve all 12 booths, spatial layout, camera angles, hostess assignment loop, hand signals, Fever, and Dressing Room functionality.

---

## Phase 2: Locked Style Rules

1. **Uniform Character Foundation:** Every hostess, customer, and staff member derives from uniform **VRoid / VRM** male and female anime bases imported directly into Unity via **UniVRM (`v0.131.4`)** — zero Blender conversion required.
2. **Shading Language:** Smooth, clean soft cel-shading via URP `CabaretAnimeToon.shader` (2-band soft ramp, rose-tinted shadow warmth, golden cabaret rim highlight, crisp alpha-cutout eyelashes/hair/lace — zero realistic skin pores or heavy noise normal maps).
3. **Cohesion Across World & UI:** Environment surfaces, booth fabrics, props, and UI panels will be progressively restyled so characters never look pasted onto a mismatched photorealistic room.
4. **Legacy Preservation:** All realistic assets remain archived on `legacy-realistic-branch` / `v0-legacy-realistic-archive` and in `Archive/Characters/`.

---

## Phase 3: Controlled 8-Step Conversion Sequence

| Step | Milestone | Scope & Deliverable | Status |
| :--- | :--- | :--- | :--- |
| **1** | **Establish Uniform Anime Bases (VRoid)** | Lock official uniform Female Hostess base and Male Customer base (`.vrm`, commercial-use safe) + install UniVRM (`v0.131.4`) directly in `Packages/manifest.json`. | **COMPLETE** (`d69a682`) |
| **2** | **Replace Active Characters with Anime Bases** | Swap active Hero Hostess (`Hero_Hostess_Sakura.vrm`) and Hero Customer (`Hero_Customer_Businessman.vrm`) into Booths, Title Showcase, and Platinum Dressing Room. Verify seated height, scale, and camera framing in Unity Play Mode. *(Staff Bartender/Waiter/Bouncer convert next once Hero pair is visually locked.)* | **IN PROGRESS** — Ready for Unity Play-Mode visual check |
| **3** | **Adapt Lighting & Shaders to Anime Style** | Tune `CabaretAnimeToon.shader` shadow thresholds, rim-light intensity, and booth point-light temperatures so anime faces, eyes, and hair pop cleanly without blown-out highlights or muddy shadows. | **NEXT** |
| **4** | **Restyle Environment Materials & Surfaces** | Replace high-frequency realistic normal maps and noisy PBR textures on floor carpet, walls, wood trim, and booth velvet with clean, stylized anime painted/cel-friendly surfaces — **keeping exact room geometry and 12-booth layout intact**. | Pending |
| **5** | **Update Props & Furniture Readability** | Restyle booth tables, champagne sets, lamps, trophy case, bar bottles, and Dressing Room props with clean anime silhouette contrast, simplified speculars, and matching toon shading. | Pending |
| **6** | **Convert UI to Match Anime Direction** | Refresh HUD frames, booth world badges, hostess portrait cards (rendered from the new VRoid bases), hand-signal popups, and office menus into a sleek modern anime cabaret aesthetic. | Pending |
| **7** | **Full Hand Signals & Animations on VRM Rigs** | Polish `CabaretVrmPoseDriver.cs` (and optional Unity Humanoid animation clips) for all 6 cabaret-style hand signals, walking, seated idle/chat, Fever cheering, rowdy gestures, and VRM facial expression blendshapes (`Joy`, `Blink`, `Sorrow`, `Angry`, `Fun`). | Pending (Baseline driver live) |
| **8** | **Final Cohesion & Roster Expansion Pass** | Once the 2 Hero Benchmarks + club cohesion are 100% locked, duplicate the uniform VRoid bases into the full hostess & customer cast, verify mobile FPS/memory, and lock final build. | Pending |

---

## Risks, Dependencies & Mitigations

| Risk / Dependency | Impact | Mitigation |
| :--- | :--- | :--- |
| **URP 17.6 vs. VRM 0.0 `MToon` Shader** | VRM 0.0 models default to Built-in RP `VRM/MToon`, which renders magenta/pink in URP. | Handled automatically: `Cabaret3DSceneBuilder.ApplyAnimeToonShader()` remaps every VRM material (`_MainTex` / `_Color`) onto our native URP `CabaretAnimeToon.shader` with `_Cutoff` alpha cutouts for eyelashes, brows, eye highlights, hair, and lace. |
| **VRoid Hub Third-Party License Limits (`Alterations: Do not allow`)** | The current `白ドレス` hostess `.vrm` allows commercial use, but disallows redistribution/alterations — great for benchmarking, not for deriving 26 edits. | Use `白ドレス` + `LINKED suit` to lock **Step 2 & Step 3** in Unity right now; when expanding to the full 26-hostess / 20-customer cast in **Step 8**, derive all variants from Pixiv's official VRoid Studio built-in Feminine/Masculine base templates (already backed up in `RawAssets/VRoid/Backup_AvatarSample_*.vrm`), which allow unlimited commercial edits. |
| **Seated Height & Arm Alignment in Booths** | VRoid skeleton hip height differs slightly from legacy MPFB2 rigs. | `CabaretVrmPoseDriver.seatedHipDrop` (`0.34f`) and booth `localScale` are exposed as live inspector fields so we can dial exact seated posture in Play Mode in seconds. |
| **GitHub File Size & Mobile Memory** | Multiple `.vrm` files (~15 MB each) can bloat repo & mobile RAM if unmanaged. | Keep active cast locked to the **2 Hero VRMs** until visual cohesion is approved; optimize texture resolutions in Unity import settings (`Max Size = 1024`, ASTC compression) before expanding the roster. |
| **Unity Package Resolution Timing** | First load after adding UniVRM to `Packages/manifest.json` requires Unity Editor to fetch Git UPM packages. | Focus Unity Editor and let Package Manager finish importing `com.vrmc.gltf`, `com.vrmc.univrm`, and `com.vrmc.vrm` cleanly before running `CabaretClub → Build Separate Scenes`. |
