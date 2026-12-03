# 3D Anime Base Animation System Specification
**Project:** *King of Cabaret* (`CabaretClubMobile`)  
**Driver:** `Assets/Scripts/Floor/CabaretVrmPoseDriver.cs` + `Assets/Scripts/Floor/Booth3DVisuals.cs`  
**Target Bases:** Uniform VRoid Female Hostess & VRoid Male Customer (`.glb` / `.vrm` via Unity `glTFast`)

---

## 1. Critical Rule: Conversational Facing Geometry

Characters in a booth **must orient toward each other** during conversation and reactions rather than staring blankly at the camera.

- **Booth Placement:**
  - **Customer:** Left seat (`localX = -0.58`, facing `-Z`). Hostess is to the Customer's **Left**.
  - **Hostess:** Right seat (`localX = +0.54`, facing `-Z`). Customer is to the Hostess's **Right**.
- **Anatomical Turn Distribution (`~48°–54°` total yaw, never stiff neck-only twisting):**
  - `Spine`: `28%` of total yaw
  - `Chest`: `24%` of total yaw
  - `Neck`: `16%` of total yaw
  - `Head`: `32%` of total yaw
- **Synchronized Turn-Taking:**
  - Each booth shares a `tableSeed` conversation clock (`4.5s` turns). Hostess and Customer alternate smoothly between **Talking** (3 light hand-gesture variations + expressive nods) and **Listening** (attentive forward lean + rhythmic agreement nods).

---

## 2. Complete Core Animation Set & Priority Order

Higher-priority states override lower-priority states seamlessly via frame-rate independent exponential blending (`1 - exp(-8.5 * dt)`):

| Priority | State Name (`CabaretAnimStateName`) | Role | Orientation & Key Motion | Timing / Loop |
| :---: | :--- | :--- | :--- | :--- |
| **1** | `Fever_Cheer` | Both | Turned `22°` toward partner; both arms raised & pumping rhythmically | Continuous loop during Fever |
| **2** | `Hostess_Signal_GuestGlass` | Hostess | Slight `-10°` glance toward manager; right arm raised high holding wide glass | `1.5–3.0s` pulse loop until answered |
| **2** | `Hostess_Signal_LadysGlass` | Hostess | High delicate right-arm flute gesture near shoulder | `1.5–3.0s` pulse loop until answered |
| **2** | `Hostess_Signal_Ice` | Hostess | Both hands raised at chest height forming tight cube/pinch gesture | `1.5–3.0s` pulse loop until answered |
| **2** | `Hostess_Signal_Ashtray` | Hostess | Both hands extended forward-low tracing flat tray silhouette | `1.5–3.0s` pulse loop until answered |
| **2** | `Hostess_Signal_Menu` | Hostess | Both hands held open wide at chest height like an open book | `1.5–3.0s` pulse loop until answered |
| **2** | `Hostess_Signal_Towel` | Hostess | Classic two-hand *oshibori* wringing twist at chest height | `1.5–3.0s` pulse loop until answered |
| **3** | `Customer_Troublemaker_Agitated` | Customer | Turns demandingly (`±28°`) between hostess & staff; bold raised-arm gestures (even booths) | Continuous loop while `IsRowdy` |
| **3** | `Customer_Troublemaker_TableSlam` | Customer | Half-stands lunging forward over the marble table (`+24°` lean) and rhythmically slams both hands down onto the table (odd booths) | `0.87s` slam loop while `IsRowdy` |
| **4** | `Customer_Unhappy_TurnAway` | Customer | Turns **away** (`-26°`) from hostess, leans back (`-6°`), slow displeased head shake, pulled-back arms | Continuous while `mood < 40` |
| **5** | `Customer_Drink` | Customer | Oriented `14°–28°` toward table/hostess; right arm lifts glass → head tilts back & sips → lowers cleanly | `2.35s` arc every `8.5–14s` (2 variants) |
| **6** | `Conversation_Talk` | Both | Turned `48°–52°` toward partner; 3 cycling conversational hand-gesture variations + natural head nods | `4.5s` alternating turns |
| **6** | `Conversation_Listen` / `Customer_Happy_Turn` | Both | Turned `48°–52°` toward partner; attentive lean-in & warm rhythmic agreement nods (`mood >= 72` boosts warmth) | `4.5s` alternating turns |
| **7** | `Walk_Approach` | Customer | Forward stride with natural backward knee bend (`-X`) & opposite arm swing | Seamless walk loop (`Speed > 0.1`) |
| **8** | `Idle_Seated` | Both | Grounded seated posture, gentle breathing, subtle room scan (`±18°`) when waiting alone | Seamless loop |
| **9** | `Idle_Stand` | Showcase / Staff | Relaxed arms at sides, natural breathing & subtle weight shift | Seamless loop |

---

## 3. Zero-Retargeting Reuse Guidelines for All Future Variants

Every future hostess (26+ cast) and customer (20+ cast) derived from our uniform VRoid bases automatically inherits **100% of this animation set with zero manual retargeting**:
1. Export any new character from VRoid Studio (or VRoid-compatible `.vrm`) and save as `.glb` in `Assets/Models/Hostesses/` or `Assets/Models/Customers/`.
2. Attach `CabaretVrmPoseDriver` (auto-attached by `Cabaret3DSceneBuilder.cs`).
3. The driver automatically resolves standard VRoid `J_Bip_*` bones (or Unity `HumanBodyBones`), captures each character's unique rest T-pose proportions on `Start()`, snaps cleanly on frame 0 (`OnEnable`), and drives all 16 states relative to that character's own bone lengths and rest rotations.
