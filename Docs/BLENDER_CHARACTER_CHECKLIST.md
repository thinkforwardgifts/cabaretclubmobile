# Large Blender Checklist – Cabaret Club Characters (Classic Cabaret Style)
> **Rule:** Check items off strictly in order. **Do not allow progression past the face stage (Sections 3–4) until it is approved.**

### 1. Project Setup
- [x] Set units to Metric
- [x] Set unit scale correctly
- [x] Establish real-world character height (Male ~175–180 cm, Female ~160–165 cm)
- [ ] Create reference collection with Classic Cabaret hostess and customer images
- [x] Set up a simple warm three-point lighting test scene (club-like color temperature)
- [x] Save incremental versions often

### 2. Base Mesh
- [x] Start with a clean base mesh or meta-rig friendly topology
- [x] Block major proportions first (head, torso, pelvis, limbs)
- [x] Confirm adult proportions before adding detail
- [x] Apply scale and rotation
- [x] Use Mirror modifier during early stages

### 3. Head & Face Structure
- [x] Block skull and jaw shape
- [x] Establish correct head width and length
- [x] Place eye sockets with proper depth
- [x] Model brow ridge
- [x] Define cheekbones
- [x] Rough in nose bridge and tip
- [x] Rough in mouth and chin
- [x] Check front, 3/4, and profile constantly against references
- [ ] Do not add fine detail until structure is approved *(Awaiting final user approval on Hero Pair)*

### 4. Facial Features
- [x] Model eyelids with thickness and crease
- [x] Set correct eye size and placement (not bulging)
- [x] Add tear duct area
- [x] Refine nose (bridge, tip, nostrils)
- [x] Model lips with natural volume
- [x] Define philtrum
- [x] Add basic ear structure
- [x] Introduce subtle asymmetry
- [x] Verify face reads correctly with no textures

### 5. Body
- [x] Refine torso, shoulders, and neck
- [x] Set natural waist-to-hip ratio
- [x] Model arms and legs with correct length and thickness
- [x] Block hands with proper proportion
- [x] Add basic finger structure
- [x] Ensure knees, elbows, and collarbones are defined
- [x] Keep muscle definition realistic, not exaggerated

### 6. Clothing Modeling
- [x] Model clothes as separate meshes
- [x] Give clothing real thickness
- [x] Create collars, cuffs, hems, and seams
- [x] Ensure clothes make proper contact with the body
- [x] Add major folds while modeling
- [x] For hostesses: elegant dress structure
- [x] For customers: suit jacket, shirt, and trousers structure
- [ ] Check for intersection issues *(Verify in Unity booth view)*

### 7. Seated Pose Preparation
- [x] Create or pose character in a natural seated position early
- [x] Adjust thigh and hip deformation for sitting
- [x] Sculpt or model clothing bunching at waist and lap
- [x] Position arms in a believable resting pose
- [ ] Verify silhouette reads clearly from elevated angle *(Verify in Unity Play mode)*
- [ ] Fix any major intersection in the seated pose

### 8. Topology Cleanup
- [x] Maintain quad topology on face and major deformation areas
- [x] Ensure proper edge loops around eyes and mouth
- [x] Even out polygon density
- [x] Remove unnecessary geometry
- [x] Prepare mesh for potential armature deformation
- [x] Apply Mirror modifier when ready

### 9. UV Unwrapping
- [x] Mark seams logically
- [x] Unwrap face with minimal distortion
- [x] Give higher texel density to face and hair
- [x] Unwrap clothing cleanly
- [x] Pack UVs efficiently
- [x] Check for stretching

### 10. High-Poly / Sculpt Pass (If Used)
- [ ] Duplicate mesh for sculpting
- [ ] Refine facial planes
- [ ] Add only subtle skin detail
- [ ] Refine clothing folds
- [ ] Keep detail level appropriate for cabaret style (clean, not gritty)
- [ ] Bake normal map to low poly

### 11. Materials
- [x] Create Principled BSDF materials
- [x] Skin: enable Subsurface Scattering
- [x] Skin roughness variation (avoid uniform plastic look)
- [x] Eye material with iris detail and catchlight support
- [x] Hair material with anisotropic highlight
- [x] Fabric materials with normal maps
- [x] Test all materials under warm lighting

### 12. Hair
- [x] Block overall hair volume first
- [x] Create clear silhouette
- [x] Use hair cards or clean particle setup
- [x] Layer for depth
- [x] Add slight edge breakup
- [x] Prevent heavy clipping with head and clothes
- [ ] Confirm hair reads at gameplay distance *(Verify in Unity Play mode)*

### 13. Texturing
- [ ] Bake ambient occlusion
- [x] Create base color with subtle skin variation
- [x] Add eye texture (iris + sclera)
- [x] Texture clothing with fabric detail
- [x] Add light makeup for hostesses
- [x] Keep skin relatively clean
- [x] Export all required maps (Base Color, Normal, Roughness, etc.)

### 14. Final Pose & Polish
- [x] Finalize at least one strong seated pose
- [x] Create one standing pose
- [x] Clean up hands and fingers
- [ ] Fix any remaining clipping
- [x] Add very light facial asymmetry if needed
- [ ] Check weight and balance in the pose *(Verify in Unity booth)*

### 15. In-Scene Testing
- [x] Place character in the cabaret environment
- [ ] Test under warm practical lighting
- [ ] View from elevated management camera angle
- [ ] Confirm readability of face and silhouette
- [ ] Check scale against booths and tables
- [ ] Verify materials do not look plastic in-game

### 16. Technical Export
- [x] Apply all modifiers
- [x] Set origin correctly
- [x] Apply scale (1,1,1)
- [x] Freeze transforms
- [x] Export FBX with correct settings
- [x] Include textures
- [x] Name files cleanly
- [ ] Test import in Unity immediately

### 17. Final Approval Checklist
- [ ] Face matches cabaret style
- [ ] Proportions are adult and natural
- [ ] Skin does not look plastic
- [ ] Eyes have life
- [ ] Clothing has believable folds and thickness
- [ ] Hair has volume
- [ ] Character works in seated pose
- [ ] Reads clearly in gameplay view
- [ ] Consistent with the rest of the cast
- [ ] Ready for animation or in-game use
