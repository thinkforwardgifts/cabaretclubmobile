using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Customization
{
    public enum DressUp3DSlot
    {
        Dress,
        Hairstyle,
        Tiara,
        Makeup,
        Glasses,
        Earrings,
        Necklace,
        ArmAccessory,
        Stockings,
        Heels
    }

    [Serializable]
    public class PlatinumWardrobeItem
    {
        public string id;
        public string itemName;
        public DressUp3DSlot slot;
        public int price; // In-game ¥ price (free while FreeTestMode == true)
        public Color primaryColor;
        public int sexyMod, beautyMod, cuteMod, funnyMod;
        public int talkMod, partyMod, loveMod, skillMod;
    }

    [Serializable]
    public class PlatinumHostessOutfitSave
    {
        public string hostessId;
        public string dressId;
        public string hairId;
        public string makeupId;
        public string tiaraId;
        public string glassesId;
        public string earringsId;
        public string necklaceId;

        public string GetSlot(DressUp3DSlot slot) => slot switch
        {
            DressUp3DSlot.Dress     => dressId,
            DressUp3DSlot.Hairstyle => hairId,
            DressUp3DSlot.Makeup    => makeupId,
            DressUp3DSlot.Tiara     => tiaraId,
            DressUp3DSlot.Glasses   => glassesId,
            DressUp3DSlot.Earrings  => earringsId,
            DressUp3DSlot.Necklace  => necklaceId,
            _ => null
        };

        public void SetSlot(DressUp3DSlot slot, string itemId)
        {
            switch (slot)
            {
                case DressUp3DSlot.Dress:     dressId = itemId; break;
                case DressUp3DSlot.Hairstyle: hairId = itemId; break;
                case DressUp3DSlot.Makeup:    makeupId = itemId; break;
                case DressUp3DSlot.Tiara:     tiaraId = itemId; break;
                case DressUp3DSlot.Glasses:   glassesId = itemId; break;
                case DressUp3DSlot.Earrings:  earringsId = itemId; break;
                case DressUp3DSlot.Necklace:  necklaceId = itemId; break;
            }
        }
    }

    [Serializable]
    public class PlatinumWardrobeSaveData
    {
        public List<string> unlockedIds = new List<string>();
        public List<PlatinumHostessOutfitSave> outfits = new List<PlatinumHostessOutfitSave>();
    }

    /// <summary>
    /// Complete 48-item Platinum Hostess Dressing Room Catalog + Permanent Save System.
    /// Applies equipped 3D dresses, hairstyles, makeup, tiaras, glasses, earrings, and necklaces
    /// permanently across BOTH the 3D Dressing Room AND all 3D Booths + UI Portrait accents!
    /// </summary>
    public static class PlatinumWardrobeCatalog
    {
        /// <summary>Right now all 48 items are FREE for testing; set false to enforce in-game ¥ currency costs.</summary>
        public static bool FreeTestMode = true;

        private const string SaveKey = "CabaretClub_PlatinumWardrobe_v1";
        private static readonly HashSet<string> PlatinumIds = new HashSet<string>
        {
            "h1", "h2", "h3", "h4", "h5", "h6", "h7", "h8",
            "hos_01", "hos_02", "hos_03", "hos_04", "hos_05", "hos_06", "hos_07", "hos_08"
        };
        private static List<PlatinumWardrobeItem> _allItems;
        private static PlatinumWardrobeSaveData _save;
        private static MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public static bool IsPlatinum(string hostessId) => !string.IsNullOrEmpty(hostessId) && PlatinumIds.Contains(hostessId);

        public static List<PlatinumWardrobeItem> AllItems
        {
            get
            {
                if (_allItems == null) BuildCatalog();
                return _allItems;
            }
        }

        public static List<PlatinumWardrobeItem> GetBySlot(DressUp3DSlot slot)
        {
            var list = new List<PlatinumWardrobeItem>();
            foreach (var it in AllItems)
                if (it.slot == slot) list.Add(it);
            return list;
        }

        public static PlatinumWardrobeItem FindItem(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var it in AllItems)
                if (it.id == id) return it;
            return null;
        }

        private static void EnsureLoaded()
        {
            if (_save != null) return;
            string json = PlayerPrefs.GetString(SaveKey, "");
            if (!string.IsNullOrEmpty(json))
            {
                try { _save = JsonUtility.FromJson<PlatinumWardrobeSaveData>(json); }
                catch { _save = null; }
            }
            if (_save == null) _save = new PlatinumWardrobeSaveData();
        }

        public static void Save()
        {
            EnsureLoaded();
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_save));
            PlayerPrefs.Save();
        }

        public static bool IsUnlocked(string itemId)
        {
            EnsureLoaded();
            return FreeTestMode || _save.unlockedIds.Contains(itemId);
        }

        public static PlatinumHostessOutfitSave GetOrCreateOutfit(string hostessId)
        {
            EnsureLoaded();
            foreach (var o in _save.outfits)
                if (o.hostessId == hostessId) return o;
            var created = new PlatinumHostessOutfitSave { hostessId = hostessId };
            _save.outfits.Add(created);
            return created;
        }

        public static bool BuyAndEquip(HostessData hostess, PlatinumWardrobeItem item, ClubProgressionManager prog)
        {
            if (hostess == null || item == null || !IsPlatinum(hostess.id)) return false;
            EnsureLoaded();

            int cost = FreeTestMode ? 0 : item.price;
            if (!_save.unlockedIds.Contains(item.id))
            {
                if (cost > 0 && prog != null && prog.clubCash < cost) return false;
                if (cost > 0 && prog != null) prog.clubCash -= cost;
                _save.unlockedIds.Add(item.id);
            }

            var outfit = GetOrCreateOutfit(hostess.id);
            // Subtract previous item's stat modifiers if replacing
            var prev = FindItem(outfit.GetSlot(item.slot));
            if (prev != null && prev.id != item.id)
                ApplyStatsDelta(hostess, prev, -1);

            if (prev == null || prev.id != item.id)
                ApplyStatsDelta(hostess, item, +1);

            outfit.SetSlot(item.slot, item.id);
            Save();
            if (prog != null) prog.SaveGame();
            return true;
        }

        private static void ApplyStatsDelta(HostessData h, PlatinumWardrobeItem it, int sign)
        {
            if (h == null || h.stats == null || it == null) return;
            h.stats.sexy   = Mathf.Clamp(h.stats.sexy   + sign * it.sexyMod,   0, 100);
            h.stats.beauty = Mathf.Clamp(h.stats.beauty + sign * it.beautyMod, 0, 100);
            h.stats.cute   = Mathf.Clamp(h.stats.cute   + sign * it.cuteMod,   0, 100);
            h.stats.funny  = Mathf.Clamp(h.stats.funny  + sign * it.funnyMod,  0, 100);
            h.stats.talk   = Mathf.Clamp(h.stats.talk   + sign * it.talkMod,   0, 100);
            h.stats.party  = Mathf.Clamp(h.stats.party  + sign * it.partyMod,  0, 100);
            h.stats.love   = Mathf.Clamp(h.stats.love   + sign * it.loveMod,   0, 100);
            h.stats.skill  = Mathf.Clamp(h.stats.skill  + sign * it.skillMod,  0, 100);
        }

        /// <summary>Returns the hostess's current customized dress accent color (for UI portrait framing & badge matching).</summary>
        public static Color GetPortraitAccentColor(string hostessId, Color fallback)
        {
            if (!IsPlatinum(hostessId)) return fallback;
            var outfit = GetOrCreateOutfit(hostessId);
            var dress = FindItem(outfit.dressId);
            return dress != null ? dress.primaryColor : fallback;
        }

        /// <summary>
        /// Permanently applies a Platinum hostess's equipped Dressing Room look onto any 3D MPFB2 Hostess instance
        /// (used in BOTH the 3D Dressing Room preview AND every 3D Booth on the club floor!).
        /// </summary>
        public static void ClearSculptedProps(GameObject root)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Slot3D_Tiara" || t.name == "Slot3D_Glasses" || t.name == "Slot3D_Earrings" || t.name == "Slot3D_Necklace")
                    UnityEngine.Object.Destroy(t.gameObject);
            }
        }

        public static void ApplyPermanentLookTo3D(GameObject root, string hostessId)
        {
            if (root == null) return;
            if (!IsPlatinum(hostessId))
            {
                ClearSculptedProps(root);
                return;
            }
            var outfit = GetOrCreateOutfit(hostessId);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            var dress    = FindItem(outfit.dressId);
            var hair     = FindItem(outfit.hairId);
            var makeup   = FindItem(outfit.makeupId);
            var tiara    = FindItem(outfit.tiaraId);
            var glasses  = FindItem(outfit.glassesId);
            var earrings = FindItem(outfit.earringsId);
            var necklace = FindItem(outfit.necklaceId);

            Transform headBone = null, chestBone = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "J_Bip_C_Head" || t.name == "head") headBone = t;
                else if (t.name == "J_Bip_C_UpperChest" || t.name == "J_Bip_C_Chest" || t.name == "spine_03") chestBone = t;
            }
            bool isVrm = headBone != null && headBone.name.StartsWith("J_Bip_");

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.name.ToLower();
                if (rn.Contains("modular_acc_tiara") || rn.Contains("modular_acc_necklace"))
                {
                    r.enabled = false;
                    continue;
                }
                if (rn.StartsWith("acc_"))
                {
                    if (rn.Contains("tiara"))         r.enabled = tiara    != null && tiara.id != "ti_none";
                    else if (rn.Contains("pearlband"))r.enabled = tiara    != null && tiara.id.Contains("band");
                    else if (rn.Contains("silkbow"))  r.enabled = tiara    != null && tiara.id.Contains("bow");
                    else if (rn.Contains("glasses_f"))r.enabled = glasses  != null && glasses.id != "gl_none" && !glasses.id.Contains("round");
                    else if (rn.Contains("glasses_r"))r.enabled = glasses  != null && glasses.id.Contains("round");
                    else if (rn.Contains("ear_s"))    r.enabled = earrings != null && earrings.id != "ea_none" && earrings.id.Contains("stud");
                    else if (rn.Contains("ear_d"))    r.enabled = earrings != null && earrings.id != "ea_none" && !earrings.id.Contains("stud") && !earrings.id.Contains("hoop");
                    else if (rn.Contains("ear_h"))    r.enabled = earrings != null && earrings.id.Contains("hoop");
                    else if (rn.Contains("neck_p"))   r.enabled = necklace != null && necklace.id != "nk_none" && necklace.id.Contains("pearl");
                    else if (rn.Contains("neck_g"))   r.enabled = necklace != null && necklace.id != "nk_none" && !necklace.id.Contains("pearl") && !necklace.id.Contains("choker");
                    else if (rn.Contains("neck_c"))   r.enabled = necklace != null && necklace.id.Contains("choker");
                    continue;
                }

                var mats = r.sharedMaterials;
                for (int mi = 0; mi < mats.Length; mi++)
                {
                    if (mats[mi] == null) continue;
                    string mn = mats[mi].name.ToLower();
                    if (mn.Contains("skin") || mn.Contains("face") || mn.Contains("eye") || mn.Contains("lash"))
                        continue;

                    if (dress != null && (rn.Contains("dress") || mn.Contains("onepiece") || mn.Contains("dress") || mn.Contains("tops") || mn.Contains("skirt") || mn.Contains("cloth")))
                        TintRendererSlot(r, mi, Color.Lerp(Color.white, dress.primaryColor, 0.72f));
                    else if (hair != null && (rn.Contains("hair") || mn.Contains("hair") || mn.Contains("brow")))
                        TintRendererSlot(r, mi, Color.Lerp(Color.white, hair.primaryColor, 0.48f));
                    else if (makeup != null && (rn.Contains("lip") || mn.Contains("lip") || mn.Contains("mouth")))
                        TintRendererSlot(r, mi, makeup.primaryColor);
                }
            }

            // Spawn real sculpted 3D GLB accessories from Resources/Props3D/ (VRM-aware orientation & offsets!)
            Quaternion accRot = isVrm ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            if (headBone != null)
            {
                SwapSculptedProp(headBone, "Slot3D_Tiara",    tiara    != null ? MapPropPrefab(tiara.id)    : null, new Vector3(0f, 0.165f, isVrm ? -0.01f : 0.01f),   accRot, tiara    != null ? tiara.primaryColor    : Color.white);
                SwapSculptedProp(headBone, "Slot3D_Glasses",  glasses  != null ? MapPropPrefab(glasses.id)  : null, new Vector3(0f, 0.080f, isVrm ? -0.095f : -0.098f), accRot, glasses  != null ? glasses.primaryColor  : Color.white);
                SwapSculptedProp(headBone, "Slot3D_Earrings", earrings != null ? MapPropPrefab(earrings.id) : null, new Vector3(0f, 0.025f, isVrm ? 0.004f : -0.004f), accRot, earrings != null ? earrings.primaryColor : Color.white);
            }
            if (chestBone != null)
            {
                SwapSculptedProp(chestBone, "Slot3D_Necklace", necklace != null ? MapPropPrefab(necklace.id) : null, new Vector3(0f, 0.072f, isVrm ? -0.01f : -0.01f), accRot, necklace != null ? necklace.primaryColor : Color.white);
            }
        }

        private static string MapPropPrefab(string itemId) => itemId switch
        {
            "tr_01" or "tr_06" => "Props3D/Prop_Tiara_Diamond",
            "tr_02"            => "Props3D/Prop_Tiara_Crown",
            "tr_03"            => "Props3D/Prop_Hair_Comb",
            "tr_04"            => "Props3D/Prop_Hair_RosePin",
            "tr_05"            => "Props3D/Prop_Hair_Butterfly",
            "gl_01"            => "Props3D/Prop_Glasses_Classic",
            "gl_02" or "gl_04" => "Props3D/Prop_Glasses_CatEye",
            "gl_03"            => "Props3D/Prop_Glasses_Round",
            "gl_05"            => "Props3D/Prop_Glasses_VIPShades",
            "er_01" or "er_04" or "er_05" => "Props3D/Prop_Earrings_Drops",
            "er_02"            => "Props3D/Prop_Earrings_Studs",
            "er_03"            => "Props3D/Prop_Earrings_Hoops",
            "nk_01" or "nk_06" => "Props3D/Prop_Necklace_Pearl",
            "nk_02"            => "Props3D/Prop_Necklace_Tennis",
            "nk_03" or "nk_05" => "Props3D/Prop_Necklace_Pendant",
            "nk_04"            => "Props3D/Prop_Necklace_Choker",
            _ => null
        };

        private static void SwapSculptedProp(Transform parent, string slotName, string resourcePath, Vector3 localPos, Quaternion localRot, Color tint)
        {
            var existing = parent.Find(slotName);
            if (existing != null) UnityEngine.Object.Destroy(existing.gameObject);
            if (string.IsNullOrEmpty(resourcePath)) return;

            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return;
            var inst = UnityEngine.Object.Instantiate(prefab, parent, false);
            inst.name = slotName;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                TintRendererSlot(r, 0, tint);
        }

        private static void TintRendererSlot(Renderer r, int slotIdx, Color col)
        {
            r.GetPropertyBlock(_mpb, slotIdx);
            _mpb.SetColor(BaseColorId, col);
            r.SetPropertyBlock(_mpb, slotIdx);
        }

        private static void BuildCatalog()
        {
            _allItems = new List<PlatinumWardrobeItem>
            {
                // 12 DRESSES
                Add("dr_01", "Sapphire Velvet Gown",      DressUp3DSlot.Dress, 18000, new Color(0.10f, 0.22f, 0.56f),  4, 12,  2,  0,  4,  0,  2,  4),
                Add("dr_02", "Scarlet Satin Mermaid",     DressUp3DSlot.Dress, 24000, new Color(0.66f, 0.06f, 0.14f), 14,  8, -2,  0,  0,  4,  6,  0),
                Add("dr_03", "Champagne Sequin Cocktail", DressUp3DSlot.Dress, 32000, new Color(0.84f, 0.70f, 0.38f),  6, 12,  4,  4,  2, 10,  0,  2),
                Add("dr_04", "Emerald Velvet Wrap",       DressUp3DSlot.Dress, 22000, new Color(0.06f, 0.40f, 0.24f),  6,  8,  2,  8,  6,  4,  0,  2),
                Add("dr_05", "Royal Violet Halter",       DressUp3DSlot.Dress, 28000, new Color(0.36f, 0.10f, 0.54f),  8, 14,  0,  0,  4,  0,  4,  8),
                Add("dr_06", "Rose-Gold Chiffon Dress",   DressUp3DSlot.Dress, 20000, new Color(0.82f, 0.48f, 0.54f),  2,  6, 14,  4,  2,  2,  8,  0),
                Add("dr_07", "Midnight Onyx Couture",     DressUp3DSlot.Dress, 45000, new Color(0.09f, 0.09f, 0.12f), 12, 14, -2,  0,  6,  0,  4, 10),
                Add("dr_08", "Pearl Ivory Bridal Gown",   DressUp3DSlot.Dress, 55000, new Color(0.94f, 0.91f, 0.85f),  0, 16, 12,  0,  4,  2, 10,  4),
                Add("dr_09", "Ruby Lace Off-Shoulder",    DressUp3DSlot.Dress, 34000, new Color(0.56f, 0.05f, 0.24f), 14,  8,  2,  0,  2,  6,  8,  0),
                Add("dr_10", "Sunset Gold Silk Slip",     DressUp3DSlot.Dress, 30000, new Color(0.88f, 0.56f, 0.18f), 10,  6,  4,  8,  0, 10,  2,  0),
                Add("dr_11", "Burgundy Imperial Brocade", DressUp3DSlot.Dress, 60000, new Color(0.36f, 0.04f, 0.10f), 10, 14,  0,  0,  8,  2,  6, 10),
                Add("dr_12", "Starlight Teal Gown",       DressUp3DSlot.Dress, 26000, new Color(0.08f, 0.44f, 0.52f),  4, 10,  6,  6,  6,  6,  0,  4),

                // 8 HAIRSTYLES
                Add("hr_01", "Chestnut Cabaret Waves",    DressUp3DSlot.Hairstyle, 10000, new Color(0.14f, 0.08f, 0.05f),  2,  8,  4,  0,  2,  0,  4,  2),
                Add("hr_02", "Jet-Black High Chignon",    DressUp3DSlot.Hairstyle, 16000, new Color(0.04f, 0.03f, 0.04f),  8, 10, -2,  0,  4,  0,  2,  6),
                Add("hr_03", "Honey-Blonde Socialite Bob",DressUp3DSlot.Hairstyle, 18000, new Color(0.58f, 0.40f, 0.18f),  4,  6, 10,  4,  2,  8,  2,  0),
                Add("hr_04", "Auburn Wavy Ponytail",      DressUp3DSlot.Hairstyle, 14000, new Color(0.38f, 0.12f, 0.07f),  2,  4,  8, 10,  4,  8,  0,  0),
                Add("hr_05", "Platinum Blonde Glamour",   DressUp3DSlot.Hairstyle, 28000, new Color(0.86f, 0.78f, 0.56f), 12, 10,  2,  2,  0, 10,  4,  2),
                Add("hr_06", "Rose-Pink Idol Waves",      DressUp3DSlot.Hairstyle, 22000, new Color(0.76f, 0.34f, 0.48f),  2,  4, 14,  8,  2,  6,  6,  0),
                Add("hr_07", "Burgundy Velvet Bob",       DressUp3DSlot.Hairstyle, 20000, new Color(0.32f, 0.06f, 0.12f), 10,  8,  0,  2,  4,  2,  6,  4),
                Add("hr_08", "Silky Espresso Hime-Cut",   DressUp3DSlot.Hairstyle, 24000, new Color(0.09f, 0.05f, 0.04f),  4, 12,  6,  0,  6,  0,  4,  8),

                // 6 MAKEUP STYLES
                Add("mk_01", "Classic Ruby Glamour",      DressUp3DSlot.Makeup,  8000, new Color(0.76f, 0.12f, 0.20f), 10,  6,  0,  0,  2,  2,  4,  0),
                Add("mk_02", "Soft Rose Sweetheart",      DressUp3DSlot.Makeup,  8000, new Color(0.84f, 0.40f, 0.50f),  0,  4, 12,  2,  2,  2,  6,  0),
                Add("mk_03", "Champagne Pearl Shimmer",   DressUp3DSlot.Makeup, 14000, new Color(0.86f, 0.52f, 0.44f),  4, 10,  6,  0,  4,  6,  2,  2),
                Add("mk_04", "Crimson Siren Matte",       DressUp3DSlot.Makeup, 18000, new Color(0.58f, 0.05f, 0.12f), 14,  8, -2,  0,  2,  4,  8,  2),
                Add("mk_05", "Peach Natural Glow",        DressUp3DSlot.Makeup, 10000, new Color(0.84f, 0.48f, 0.38f),  2,  4,  8,  8,  4,  4,  2,  0),
                Add("mk_06", "Imperial Plum Lip",         DressUp3DSlot.Makeup, 20000, new Color(0.46f, 0.10f, 0.28f), 10, 12,  0,  0,  4,  0,  4,  8),

                // 6 TIARAS & HAIRPINS
                Add("tr_01", "Diamond Princess Tiara",    DressUp3DSlot.Tiara,  48000, new Color(0.95f, 0.97f, 1.00f),  4, 16,  6,  0,  4,  6,  4,  8),
                Add("tr_02", "Gold Starburst Crown",      DressUp3DSlot.Tiara,  65000, new Color(0.98f, 0.80f, 0.26f),  8, 14,  2,  4,  4, 10,  4,  6),
                Add("tr_03", "Pearl Bridal Haircomb",     DressUp3DSlot.Tiara,  22000, new Color(0.96f, 0.93f, 0.86f),  0, 10, 10,  0,  4,  2,  6,  2),
                Add("tr_04", "Ruby Velvet Rose Pin",      DressUp3DSlot.Tiara,  18000, new Color(0.76f, 0.08f, 0.18f), 10,  6,  4,  0,  2,  4,  8,  0),
                Add("tr_05", "Crystal Butterfly Clip",    DressUp3DSlot.Tiara,  26000, new Color(0.72f, 0.88f, 1.00f),  2,  8, 12,  6,  2,  6,  4,  2),
                Add("tr_06", "Silver Crescent Tiara",     DressUp3DSlot.Tiara,  42000, new Color(0.84f, 0.88f, 0.94f),  6, 14,  4,  0,  6,  4,  2, 10),

                // 5 GLASSES
                Add("gl_01", "Rimless Intellectual",      DressUp3DSlot.Glasses, 14000, new Color(0.85f, 0.88f, 0.92f),  2,  8,  4,  2, 10,  0,  2, 10),
                Add("gl_02", "Gold Cat-Eye Frames",       DressUp3DSlot.Glasses, 22000, new Color(0.92f, 0.74f, 0.28f), 10,  8,  2,  4,  6,  4,  4,  4),
                Add("gl_03", "Rose-Gold Round Glasses",   DressUp3DSlot.Glasses, 16000, new Color(0.88f, 0.56f, 0.58f),  0,  4, 12,  8,  6,  4,  4,  2),
                Add("gl_04", "Tortoiseshell Designer",    DressUp3DSlot.Glasses, 20000, new Color(0.38f, 0.20f, 0.10f),  4, 10,  2,  4,  8,  2,  2,  8),
                Add("gl_05", "Tinted VIP Shades",         DressUp3DSlot.Glasses, 30000, new Color(0.14f, 0.10f, 0.16f), 12,  6,  0, 10,  2, 12,  2,  2),

                // 5 EARRINGS
                Add("er_01", "Diamond Drop Earrings",     DressUp3DSlot.Earrings, 36000, new Color(0.94f, 0.96f, 1.00f),  6, 14,  2,  0,  4,  4,  6,  6),
                Add("er_02", "Classic Pearl Studs",       DressUp3DSlot.Earrings, 12000, new Color(0.96f, 0.94f, 0.88f),  0,  8,  8,  0,  4,  2,  4,  4),
                Add("er_03", "Gold Chandelier Hoops",     DressUp3DSlot.Earrings, 24000, new Color(0.96f, 0.78f, 0.28f), 10,  6,  2,  6,  2, 10,  2,  2),
                Add("er_04", "Ruby Teardrop Drops",       DressUp3DSlot.Earrings, 28000, new Color(0.80f, 0.08f, 0.18f), 12,  8,  0,  0,  2,  4, 10,  2),
                Add("er_05", "Sapphire Cluster Drops",    DressUp3DSlot.Earrings, 32000, new Color(0.14f, 0.34f, 0.86f),  4, 12,  4,  0,  6,  2,  4,  8),

                // 6 NECKLACES
                Add("nk_01", "Imperial Pearl Choker",     DressUp3DSlot.Necklace, 22000, new Color(0.96f, 0.94f, 0.88f),  4, 12,  6,  0,  4,  2,  6,  4),
                Add("nk_02", "Diamond Tennis Necklace",   DressUp3DSlot.Necklace, 75000, new Color(0.95f, 0.98f, 1.00f), 10, 18,  2,  0,  6,  8,  6, 10),
                Add("nk_03", "Gold Heart Pendant",        DressUp3DSlot.Necklace, 16000, new Color(0.96f, 0.78f, 0.30f),  2,  4, 12,  4,  2,  4, 10,  0),
                Add("nk_04", "Ruby Velvet Choker",        DressUp3DSlot.Necklace, 34000, new Color(0.72f, 0.06f, 0.16f), 14,  8,  0,  0,  2,  6, 10,  2),
                Add("nk_05", "Sapphire Royal Pendant",    DressUp3DSlot.Necklace, 44000, new Color(0.12f, 0.32f, 0.84f),  6, 14,  2,  0,  8,  2,  4, 10),
                Add("nk_06", "Triple-Strand Gold Pearls", DressUp3DSlot.Necklace, 52000, new Color(0.94f, 0.82f, 0.44f),  8, 14,  4,  4,  4, 10,  6,  6),
            };
        }

        private static PlatinumWardrobeItem Add(string id, string name, DressUp3DSlot slot, int price, Color col,
            int sx, int bt, int ct, int fn, int tk, int pt, int lv, int sk) =>
            new PlatinumWardrobeItem
            {
                id = id, itemName = name, slot = slot, price = price, primaryColor = col,
                sexyMod = sx, beautyMod = bt, cuteMod = ct, funnyMod = fn,
                talkMod = tk, partyMod = pt, loveMod = lv, skillMod = sk
            };
    }
}
