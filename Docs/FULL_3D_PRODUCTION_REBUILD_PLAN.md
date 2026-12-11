# Full 3D Production Rebuild — Scope and Implementation Plan

**Branch:** `feature/character-overhaul`  
**Pipeline:** Hybrid (free tools and assets only)  
**Character policy:** Existing hostess and customer character models are approved and must be preserved.

## 1. Scope decision

The existing hostess and customer character designs/models are accepted as the canonical cast. They are **not** part of the remake scope. Do not remodel, retopologize, restyle, or replace them as part of this project.

Everything else in the 3D presentation is considered not production-ready and is in scope for a rebuild:

- Character rigs, retargeting, skinning corrections where required for animation, and animation clips/systems.
- Staff and supporting-role characters (bartender, waiter, bouncer, front desk and other non-roster NPCs).
- Club environment and all room variants: architecture, floor/walls/ceilings, bar, booths, VIP areas, foyer, back-of-house, stage, dressing/training spaces as applicable.
- Furniture, lighting fixtures, decorative assets, gameplay props, handheld props, drinks, glassware, gifts, table objects and VFX.
- Character-to-world interactions, seating/standing/approach/exit, serving, drinking, conversation, Fever Time and camera presentation.
- Unity prefabs, materials/shaders, lighting, scene integration, mobile optimization, and production QA.

Existing environment, furniture, props and staff assets may be consulted as references or temporary blockout material, but are not automatically approved for final use. Rebuild them to the new quality bar.

## 2. Non-negotiable preservation rules

1. Keep all 40 active hostess model files and their resource paths intact.
2. Keep all 70 customer model files and their index mapping intact. `Booth3DVisuals.cs` loads `CustomerModels/Cust_{archIdx:00}`; changing the numbered filenames or enum mapping risks breaking gameplay.
3. Keep character IDs, roster stats, portraits, recruitment progression, outfit/accessory systems, and gameplay references intact.
4. Keep original source assets and existing live prefabs/controllers available for rollback.
5. Do not bulk-edit production scenes or regenerate Animator Controllers destructively.
6. New animation assets must be compatible with the existing character skeletons or use a tested retargeting workflow. Do not require redesigning the character meshes.

## 3. Production pipeline and free toolchain

- **Blender:** environment, furniture, prop and staff modelling; UVs; retopology; rigging; animation; baking and exports.
- **Krita / GIMP:** hand-painted texture work, atlases, decals and UI-adjacent art.
- **Material Maker:** optional procedural texture authoring where useful.
- **Unity:** final assembly, URP materials, lighting, Animator setup, VFX, profiling and QA.
- **Free animation sources:** only use assets with clear commercial-use rights and record source/license/attribution. Mixamo may be used as a motion starting point where compatible, but must be cleaned, retargeted and tested.
- **AI assistance:** concept exploration and reference generation only; final meshes, UVs, rigs, materials and animation must be editable and validated in Blender/Unity.

Do not introduce paid plugins, paid asset packs, or subscription dependencies. Any external asset must have a verified license suitable for the game's intended distribution.

## 4. Workstreams

### A. Animation and character motion rebuild

Audit the current 40-state procedural driver and existing controller contracts before replacement. The codebase currently relies heavily on `CabaretVrmPoseDriver.cs` rather than baked animation clips; the five controller assets are documented as having no baked clips. The procedural driver is substantial and should be treated as a legacy behavior reference, not assumed to be production-ready or discarded without mapping its gameplay calls.

Build a new clip-first animation library, with procedural secondary motion only for subtle gaze, breathing, posture variation and facial response.

Required animation groups:

1. **Locomotion:** idle, walk, turn-in-place, approach table, stop, leave, path correction.
2. **Seating:** chair approach, turn, sit, seated idle, stand, chair exit. Include root/seat alignment and foot placement.
3. **Social:** talk/listen, gaze, nod, laugh, smile, neutral/positive/negative reactions, shy/angry/surprised.
4. **Service:** bartender idle, polish glass, shake cocktail, pour, waiter carry/serve/clear, hostess serve/offer menu/hand signals.
5. **Props:** correct bottle/glass/cigar/menu/towel grips, handoff timing, IK targets and release timing.
6. **Cabaret events:** cheers, celebration, Fever Time, dance, special reactions and transition back to seated state.
7. **Staff loops:** bartender station loops, front-desk greeting, bouncer idle/patrol/door response.

Define one owner for each bone channel. Use Animator layers/masks and IK or explicit procedural overlays; do not allow multiple scripts to overwrite the same bone rotations in LateUpdate. Every clip needs an owner, target rig, loop setting, transition contract, event markers, and test case.

### B. Staff character rebuild

Create role-specific staff characters rather than sharing the businessman customer model. Rebuild bartender, waiter, bouncer, front desk host and any other active staff roles. Establish one shared humanoid rig where proportions allow, with role-specific meshes, uniforms, accessories and animations. Existing archived staff FBXs may be references, not final approved assets.

### C. Club environment rebuild

Rebuild the club as modular, reusable scene kits rather than one monolithic mesh.

Required modular kits:
- Structural shell: floor sections, walls, ceilings, columns, stairs, doors, thresholds and trims.
- Main floor: bar, stage/performance area, circulation paths, booth seating and service lanes.
- Seating tiers: standard, premium and VIP booth sets with table/chair variants.
- Back bar: shelving, bottle display, counters, sinks, glass storage and staff access.
- Foyer/front desk: entrance, reception podium, waiting zone and signage.
- VIP/expansion themes: material and decoration variants built on shared modular geometry where possible.
- Dressing/training spaces and any other rooms exposed in gameplay.

Establish a coherent Japanese upscale nightlife art direction: believable scale, rich but controlled materials, warm practical lighting, restrained neon accents, layered depth, legible silhouettes, and clean gameplay sightlines. Build a greybox first and validate camera, pathing, booth interaction and navigation before high-detail modelling.

### D. Furniture, props and VFX rebuild

Create production-ready furniture and prop families:
- Booth sofas, corners, tables, VIP tables, bar counters, stools, reception furniture.
- Chandelier and practical fixtures, wall lights, signs, screens, decorative pieces.
- Glasses, bottles, ice buckets, champagne service, menus, ashtrays, cigars, gifts and hand signals.
- Gameplay VFX: champagne sparkle, Fever Time accents, celebration bursts, highlights, subtle ambient particles.

Use shared materials/atlases and modular construction. Create collision proxies separately from render meshes. Props used in hand interactions must have named grip/attach transforms.

### E. Lighting, rendering and camera

Define the Unity render pipeline and target device baseline before final material authoring. Establish:
- Baked or mixed lighting for static club geometry.
- Limited, art-directed real-time lights for moving characters and key effects.
- Reflection probe strategy and light probes for characters.
- Consistent exposure, color grading and post-processing tuned for mobile.
- Camera framing tests for gameplay, VIP, entrances, Fever Time and close interaction shots.

Avoid a lighting setup that depends on many expensive real-time shadow-casting lights.

### F. Unity architecture and integration

Create a new asset namespace under `Assets/Production3D/` (or an agreed project convention) without moving current Resources assets during the first pass:

```
Assets/Production3D/
  Environment/
    ModularKit/
    ClubRooms/
    Materials/
    Lighting/
  Furniture/
  Props/
    Bar/
    Service/
    Gifts/
    VFX/
  Staff/
    Models/
    Rigs/
    Animations/
    Prefabs/
  Animation/
    Locomotion/
    Seated/
    Social/
    Service/
    FeverTime/
    Staff/
  Prefabs/
  Scenes/
    Greybox/
    LightingLab/
    AnimationLab/
  Documentation/
```

Preserve current Resources paths for the hostess/customer models. Use explicit prefab references or addressable-style cataloging for new production assets, but do not introduce a new dependency without checking the project's Unity/package constraints.

## 5. Technical audit items already identified

- `Assets/Editor/CabaretAnimatorSetup.cs` contains stale hostess paths and staff role assignments that point to the same businessman model. It also recreates controllers; do not run until made non-destructive and validated.
- `Assets/Scripts/Floor/CabaretVrmPoseDriver.cs` contains extensive procedural behavior (40 named states per `ANIMATION_MASTER_LIST.md`). Map every gameplay call/state to the new clip system before retiring it.
- `Assets/Scripts/Floor/CustomerCharacterAnimator.cs` avoids secondary bone rotations when `CabaretVrmPoseDriver` exists. Preserve or improve this ownership contract.
- `Assets/Scripts/Floor/ClubNPCMover.cs` owns navigation/seating-related movement and Animator parameter updates. Separate movement/seat alignment from pose playback.
- `Assets/Scripts/Floor/Booth3DVisuals.cs` dynamically loads character prefabs and manages variants. Keep existing character model lookup behavior stable while replacing scene and presentation assets.
- `Assets/Scripts/Editor/CabaretMobileAssetRules.cs` needs path matching reviewed for new asset folders and texture import rules.
- `ANIMATION_MASTER_LIST.md` should become a behavior mapping and migration checklist, not an assumption that the old procedural implementation is production ready.

## 6. Production milestones and acceptance gates

### Milestone 0 — Safety and baselines
- Branch and baseline commit recorded.
- Record Unity version, render pipeline, packages, target device, current build status and representative performance captures.
- Confirm all current scenes and gameplay flows still build.
- Lock character asset paths and IDs.

**Gate:** clean baseline build and rollback plan.

### Milestone 1 — Greybox club
- Build one complete representative club room using modular primitives and rough materials.
- Validate all booth/table dimensions, character approach paths, seating alignment, bar and service routes, camera angles and interaction clearances.

**Gate:** gameplay layout works before any final detailing.

### Milestone 2 — Animation prototype
- Select one existing hostess and one existing customer model as rig test subjects; do not alter their meshes.
- Validate rig hierarchy and retargeting.
- Deliver idle, walk, approach, sit, seated talk/listen, stand, serve, drink and one reaction.
- Test hand-held props and transitions.

**Gate:** no visible foot sliding, limb collapse, snapping, chair penetration, prop floating or conflicting bone writers in representative interactions.

### Milestone 3 — Visual benchmark room
- Replace greybox pieces with final modular architecture, booth, bar, furniture, materials, lighting and selected props.
- Add one complete staff role and its animation loops.
- Integrate with unchanged character models.

**Gate:** approved gameplay camera views, visual consistency and mobile performance.

### Milestone 4 — Full club and asset families
- Build remaining room variants and decorative themes.
- Complete furniture and prop families.
- Complete staff roles and service loops.
- Integrate VFX and camera transitions.

**Gate:** all gameplay-accessible spaces and staff roles have production assets.

### Milestone 5 — Animation coverage and polish
- Complete all mapped hostess/customer/staff animation states.
- Add facial expression and subtle secondary motion.
- QA all gameplay-triggered transitions and prop interactions.

**Gate:** no missing animation state or broken transition in the regression matrix.

### Milestone 6 — Optimization and release QA
- Profile representative low/mid-tier mobile devices.
- Optimize geometry, texture memory, material count, batching, lighting, animation cost and VFX overdraw.
- Test load time, scene transitions, long sessions, memory and thermal behavior.

**Gate:** meet the project-agreed frame-time/memory budgets on the actual target devices, with no critical visual or gameplay regressions.

## 7. Required test scenes

- `AnimationLab`: rig, retarget, clip and prop interaction testing.
- `LightingLab`: materials, exposure, light probes, reflection and camera comparisons.
- `ClubGreybox`: full navigation, booth and interaction validation.
- `ClubProductionBenchmark`: representative finished room for visual/performance approval.

## 8. Definition of done

- Existing 40 hostess and 70 customer models, IDs, portraits and gameplay mapping remain intact.
- No placeholder or visibly broken staff models in active scenes.
- Club rooms, furniture, lighting and props meet the approved benchmark.
- All required animation states have authored, tested motion and documented transitions.
- Characters sit, stand, move, converse and handle props convincingly.
- No competing bone writers or unexplained procedural overrides.
- No missing materials/textures, broken prefabs or invalid references.
- Performance budgets are measured and passed on target mobile hardware.
- Original assets remain recoverable until production replacement is accepted.

## 9. First implementation tasks

1. Record project Unity version, URP/Built-in pipeline, package dependencies and target device baseline.
2. Inventory active scenes and determine which club room prefabs are loaded by each gameplay mode.
3. Trace every call into `CabaretVrmPoseDriver` and build the legacy-state-to-new-clip migration matrix.
4. Create `ClubGreybox` and `AnimationLab` without altering live scenes.
5. Prototype the animation system on the unchanged hostess/customer models.
6. Build and approve one representative finished club room before scaling out.

**Scope confirmation:** this plan authorizes rebuilding all non-roster 3D content and animation systems. It explicitly excludes replacement or redesign of the existing hostess and customer character models.
