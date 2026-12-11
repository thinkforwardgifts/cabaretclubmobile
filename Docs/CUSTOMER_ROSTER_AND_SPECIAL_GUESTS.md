# Cabaret King — Customer & Special Guest Registry

## Standard Customers (Protected — Do Not Alter)
- **3D Models:** `Assets/Resources/CustomerModels/Cust_00.glb` – `Cust_19.glb` (VRoid rigged humanoids)
- **2D Portraits:** `Assets/Resources/Portraits/Customers/cust_00.png` – `cust_19.png`
- **Definitions:** `CustomerData.AllOccupations` in `Assets/Scripts/Core/GameModels.cs`

---

## Special Guests (Standalone Assets — Separate Folder)

### ★ The Golden Critic (Shift 15+ Mystery VIP)
| Field | Value |
| :--- | :--- |
| **Display Name** | `★ The Golden Critic` |
| **Unlock Gate** | `progression.shiftsCompleted >= 15` (or Dev QA `Force Gold Critic` button) |
| **Spawn Cadence** | `35%` chance on standard shifts (never back-to-back, never during Rival Boss shifts) |
| **3D Model** | `Assets/Resources/SpecialGuests/VIP_GoldJacket_Critic.glb` (VRoid rigged humanoid with metallic brushed-gold jacket, shades, pompadour, and glowing gold floor aura ring) |
| **2D Portrait Sprite** | `Assets/Resources/SpecialGuests/Portrait_VIP_GoldJacket_Critic.png` (`portraitKey = "vip_golden_critic"`, loaded via `PortraitCache.Get("vip_golden_critic")`) |
| **Japanese VOICEVOX Clips** | `Assets/Resources/Audio/Voices/VIP_GoldenCritic_Enter.wav`, `VIP_GoldenCritic_Praise.wav`, `VIP_GoldenCritic_Leave.wav` (Speaker `21` `剣崎雌雄`) |
| **Gameplay Rule** | Requests a specific Looks trait (`Bold` / `Elegant` / `Sweet` / `Playful`). **Great Match (`>= 72`):** `2.5×` checkout tip + `+250` Club Fans + rave review cinema subtitle. **Mismatch:** `1.45×` faster mood decay + walkout critic subtitle. |
