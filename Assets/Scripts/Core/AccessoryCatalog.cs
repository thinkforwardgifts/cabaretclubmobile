using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public enum AccessorySlot
    {
        Glasses = 0,
        Necklace = 1,
        TiaraCrown = 2,
        Hairpin = 3,
        Earrings = 4,
        Dress = 5,
        Makeup = 6,
        HairStyle = 7
    }

    public readonly struct MaterialTintOverride
    {
        public readonly string materialName;
        public readonly Color color;

        public MaterialTintOverride(string materialName, Color color)
        {
            this.materialName = materialName;
            this.color = color;
        }
    }

    public class AccessoryDef
    {
        public string id;
        public string name;
        public AccessorySlot slot;
        public string glbResourcePath;
        public string archetype;
        public int yenCost;
        public int boldDelta;
        public int elegantDelta;
        public int sweetDelta;
        public int playfulDelta;
        public MaterialTintOverride[] tintOverrides;

        public string VibeSummary
        {
            get
            {
                var parts = new List<string>(4);
                if (boldDelta != 0) parts.Add(FormatDelta(boldDelta, "Bold"));
                if (elegantDelta != 0) parts.Add(FormatDelta(elegantDelta, "Elegant"));
                if (sweetDelta != 0) parts.Add(FormatDelta(sweetDelta, "Sweet"));
                if (playfulDelta != 0) parts.Add(FormatDelta(playfulDelta, "Playful"));
                return string.Join(" · ", parts);
            }
        }

        private static string FormatDelta(int delta, string label)
        {
            return delta > 0
                ? $"<color=#66FF99>+{delta} {label}</color>"
                : $"<color=#FF7788>{delta} {label}</color>";
        }
    }

    /// <summary>
    /// 30 Headliner-only 3D Accessories across 5 simultaneous slots:
    /// Glasses, Necklace, Tiara/Crown, Hairpin, and Earrings.
    /// Built on the 16 Props3D GLBs + curated material/gem/frame tints.
    /// </summary>
    public static class AccessoryCatalog
    {
        private static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var c))
            {
                c.a = alpha;
                return c;
            }
            return Color.white;
        }

        public static readonly AccessoryDef[] AllItems = new AccessoryDef[]
        {
            // ── Slot 1: Glasses (Zero-sum trade-offs: +2/-2 or +2/+1/-2/-1) ────────────────────
            new AccessoryDef {
                id = "acc_glass_classic", name = "Classic Silver Wireframe", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_Classic", archetype = "Intellectual Chic", yenCost = 30000,
                elegantDelta = 1, sweetDelta = 1, boldDelta = -1, playfulDelta = -1
            },
            new AccessoryDef {
                id = "acc_glass_round", name = "Rose-Gold Round Glasses", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_Round", archetype = "Soft Bookish", yenCost = 30000,
                sweetDelta = 2, playfulDelta = 1, boldDelta = -2, elegantDelta = -1
            },
            new AccessoryDef {
                id = "acc_glass_cateye_gold", name = "Noir Gold Cat-Eye", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_CatEye", archetype = "Ginza Femme Fatale", yenCost = 50000,
                boldDelta = 2, elegantDelta = 1, sweetDelta = -2, playfulDelta = -1
            },
            new AccessoryDef {
                id = "acc_glass_cateye_sakura", name = "Sakura Rose Cat-Eye", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_CatEye", archetype = "Pastel Glam", yenCost = 50000,
                sweetDelta = 2, elegantDelta = 1, boldDelta = -1, playfulDelta = -2,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_CatEyeGold", Hex("#E8A89A")),
                    new MaterialTintOverride("Mat_CatEyeGem",  Hex("#FF85B3")),
                    new MaterialTintOverride("Mat_CatEyeLens", Hex("#FFF0F5", 0.06f))
                }
            },
            new AccessoryDef {
                id = "acc_glass_vip_noir", name = "VIP Onyx Shades", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_VIPShades", archetype = "Celebrity VIP", yenCost = 70000,
                boldDelta = 2, playfulDelta = 1, sweetDelta = -2, elegantDelta = -1
            },
            new AccessoryDef {
                id = "acc_glass_vip_champagne", name = "Champagne Platinum Shades", slot = AccessorySlot.Glasses,
                glbResourcePath = "Props3D/Prop_Glasses_VIPShades", archetype = "High-Roller Lounge", yenCost = 70000,
                elegantDelta = 2, boldDelta = 1, sweetDelta = -1, playfulDelta = -2,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_VIPAcetate",    Hex("#E6DEC8")),
                    new MaterialTintOverride("Mat_VIPGoldAccent", Hex("#D8E2EC")),
                    new MaterialTintOverride("Mat_VIPDarkLens",   Hex("#B88B4A", 0.55f))
                }
            },

            // ── Slot 2: Necklaces ─────────────────────────────────────────────────────────────
            new AccessoryDef {
                id = "acc_neck_pearl", name = "Akoya Pearl Collar", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Pearl", archetype = "Classic Lady", yenCost = 40000,
                elegantDelta = 2, sweetDelta = 1, boldDelta = -1, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_neck_tennis", name = "Platinum Diamond Tennis", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Tennis", archetype = "Diamond Sparkle", yenCost = 75000,
                elegantDelta = 2, boldDelta = 1, sweetDelta = -2, playfulDelta = -1
            },
            new AccessoryDef {
                id = "acc_neck_pendant_ruby", name = "Ruby Heart Gold Pendant", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Pendant", archetype = "Romantic Date", yenCost = 40000,
                sweetDelta = 2, boldDelta = 1, elegantDelta = -2, playfulDelta = -1
            },
            new AccessoryDef {
                id = "acc_neck_pendant_emerald", name = "Emerald Heart White-Gold", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Pendant", archetype = "Jewel Tone", yenCost = 55000,
                elegantDelta = 2, sweetDelta = 1, boldDelta = -2, playfulDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_HeartGem",  Hex("#1CA664")),
                    new MaterialTintOverride("Mat_ChainGold", Hex("#DCE4EC"))
                }
            },
            new AccessoryDef {
                id = "acc_neck_choker_ruby", name = "Crimson Velvet Choker", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Choker", archetype = "Midnight Allure", yenCost = 55000,
                boldDelta = 2, playfulDelta = 1, sweetDelta = -2, elegantDelta = -1
            },
            new AccessoryDef {
                id = "acc_neck_choker_sapphire", name = "Midnight Sapphire Choker", slot = AccessorySlot.Necklace,
                glbResourcePath = "Props3D/Prop_Necklace_Choker", archetype = "Velvet Royalty", yenCost = 75000,
                boldDelta = 1, elegantDelta = 2, sweetDelta = -1, playfulDelta = -2,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_BlackVelvet", Hex("#121B3A")),
                    new MaterialTintOverride("Mat_ChokerGold",  Hex("#DCE4EC")),
                    new MaterialTintOverride("Mat_ChokerRuby",  Hex("#2D7BFF"))
                }
            },

            // ── Slot 3: Tiaras & Crowns ───────────────────────────────────────────────────────
            new AccessoryDef {
                id = "acc_tiara_diamond", name = "Platinum Diamond Diadem", slot = AccessorySlot.TiaraCrown,
                glbResourcePath = "Props3D/Prop_Tiara_Floral", archetype = "No.1 Headliner", yenCost = 80000,
                elegantDelta = 3, sweetDelta = 1, boldDelta = -2, playfulDelta = -2,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_TiaraRoseGold",  Hex("#DCE4EC")),
                    new MaterialTintOverride("Mat_TiaraMorganite", Hex("#F0F6FF")),
                    new MaterialTintOverride("Mat_TiaraPearl",     Hex("#FFFFFF"))
                }
            },
            new AccessoryDef {
                id = "acc_tiara_rosegold", name = "Rose-Gold Pearl & Morganite Diadem", slot = AccessorySlot.TiaraCrown,
                glbResourcePath = "Props3D/Prop_Tiara_Floral", archetype = "Princess Blush", yenCost = 80000,
                sweetDelta = 2, elegantDelta = 2, boldDelta = -2, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_crown_imperial", name = "Imperial Ruby Gold Crown", slot = AccessorySlot.TiaraCrown,
                glbResourcePath = "Props3D/Prop_Tiara_Crown", archetype = "Club Empress", yenCost = 100000,
                boldDelta = 2, elegantDelta = 2, sweetDelta = -2, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_crown_emerald", name = "Sovereign Emerald Crown", slot = AccessorySlot.TiaraCrown,
                glbResourcePath = "Props3D/Prop_Tiara_Crown", archetype = "Emerald Queen", yenCost = 100000,
                elegantDelta = 2, boldDelta = 1, playfulDelta = 1, sweetDelta = -4,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_CrownGold",    Hex("#E2EAF2")),
                    new MaterialTintOverride("Mat_CrownDiamond", Hex("#6BFFBA")),
                    new MaterialTintOverride("Mat_CrownRuby",    Hex("#149E5A"))
                }
            },
            new AccessoryDef {
                id = "acc_crown_onyx", name = "Midnight Amethyst Crown", slot = AccessorySlot.TiaraCrown,
                glbResourcePath = "Props3D/Prop_Tiara_Crown", archetype = "After-Hours Diva", yenCost = 120000,
                boldDelta = 3, playfulDelta = 1, sweetDelta = -2, elegantDelta = -2,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_CrownGold",    Hex("#2A2C34")),
                    new MaterialTintOverride("Mat_CrownDiamond", Hex("#C8A2FF")),
                    new MaterialTintOverride("Mat_CrownRuby",    Hex("#8A2BE2"))
                }
            },

            // ── Slot 4: Hairpins & Bows ───────────────────────────────────────────────────────
            new AccessoryDef {
                id = "acc_hair_rose_crimson", name = "Crimson Velvet Rose Pin", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_RosePin", archetype = "Passion Bloom", yenCost = 25000,
                boldDelta = 2, elegantDelta = 1, sweetDelta = -1, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_hair_rose_sakura", name = "Blush Sakura Rose Pin", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_RosePin", archetype = "Spring Blossom", yenCost = 25000,
                sweetDelta = 3, boldDelta = -2, playfulDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_VelvetRose", Hex("#FF9EC0")),
                    new MaterialTintOverride("Mat_ClipGold",   Hex("#E8A89A")),
                    new MaterialTintOverride("Mat_RoseLeaf",   Hex("#78A88A"))
                }
            },
            new AccessoryDef {
                id = "acc_hair_butterfly_aqua", name = "Crystal Aqua Butterfly", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_Butterfly", archetype = "Iridescent Flutter", yenCost = 35000,
                sweetDelta = 2, playfulDelta = 1, boldDelta = -2, elegantDelta = -1
            },
            new AccessoryDef {
                id = "acc_hair_butterfly_violet", name = "Amethyst Silver Butterfly", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_Butterfly", archetype = "Neon Butterfly", yenCost = 35000,
                playfulDelta = 2, elegantDelta = 1, sweetDelta = -2, boldDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_ButterflyGem",  Hex("#B66DFF")),
                    new MaterialTintOverride("Mat_ButterflyGold", Hex("#DCE4EC")),
                    new MaterialTintOverride("Mat_CrystalWing",   Hex("#DFC8FF"))
                }
            },
            new AccessoryDef {
                id = "acc_hair_bow_crimson", name = "Crimson Velvet Ribbon Bow", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_Bow", archetype = "Classic Cabaret", yenCost = 45000,
                elegantDelta = 2, sweetDelta = 1, boldDelta = -1, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_hair_bow_sapphire", name = "Midnight Sapphire Bow", slot = AccessorySlot.Hairpin,
                glbResourcePath = "Props3D/Prop_Hair_Bow", archetype = "Starlight Night", yenCost = 45000,
                elegantDelta = 2, boldDelta = 1, sweetDelta = -2, playfulDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_BowRibbon", Hex("#1D3B7A")),
                    new MaterialTintOverride("Mat_BowGold",   Hex("#DCE4EC")),
                    new MaterialTintOverride("Mat_BowGem",    Hex("#88B8FF"))
                }
            },

            // ── Slot 5: Earrings ──────────────────────────────────────────────────────────────
            new AccessoryDef {
                id = "acc_ear_drops_diamond", name = "Platinum Diamond Drops", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Drops", archetype = "Red Carpet", yenCost = 55000,
                elegantDelta = 2, boldDelta = 1, sweetDelta = -1, playfulDelta = -2
            },
            new AccessoryDef {
                id = "acc_ear_drops_ruby", name = "Gold & Ruby Drops", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Drops", archetype = "Crimson Spark", yenCost = 55000,
                boldDelta = 2, elegantDelta = 1, sweetDelta = -2, playfulDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_Diamond",  Hex("#D1193E")),
                    new MaterialTintOverride("Mat_Platinum", Hex("#E8C05A"))
                }
            },
            new AccessoryDef {
                id = "acc_ear_hoops_gold", name = "Brushed Gold Crystal Hoops", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Hoops", archetype = "Shibuya Glam", yenCost = 40000,
                playfulDelta = 2, boldDelta = 1, elegantDelta = -2, sweetDelta = -1
            },
            new AccessoryDef {
                id = "acc_ear_hoops_silver", name = "White-Gold Ice Hoops", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Hoops", archetype = "Club Platinum", yenCost = 40000,
                playfulDelta = 1, boldDelta = 2, sweetDelta = -2, elegantDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_BrushedGold", Hex("#E2E8F0")),
                    new MaterialTintOverride("Mat_HoopCrystal", Hex("#CFE8FF"))
                }
            },
            new AccessoryDef {
                id = "acc_ear_studs_pearl", name = "Akoya Pearl Gold Studs", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Studs", archetype = "Timeless Stud", yenCost = 28000,
                sweetDelta = 2, elegantDelta = 1, boldDelta = -2, playfulDelta = -1
            },
            new AccessoryDef {
                id = "acc_ear_studs_onyx", name = "Onyx & Gold Studs", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Studs", archetype = "Sleek Minimal", yenCost = 28000,
                boldDelta = 2, playfulDelta = 1, sweetDelta = -2, elegantDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_StudGold",      Hex("#E8C05A")),
                    new MaterialTintOverride("Mat_LuminousPearl", Hex("#1A1C22"))
                }
            },
            new AccessoryDef {
                id = "acc_ear_drops_blush", name = "Rose-Gold Morganite Drops", slot = AccessorySlot.Earrings,
                glbResourcePath = "Props3D/Prop_Earrings_Drops", archetype = "Rose Whisper", yenCost = 55000,
                sweetDelta = 2, elegantDelta = 1, boldDelta = -2, playfulDelta = -1,
                tintOverrides = new[] {
                    new MaterialTintOverride("Mat_Diamond",  Hex("#FFACC7")),
                    new MaterialTintOverride("Mat_Platinum", Hex("#E8A89A"))
                }
            },

            // =========================================================
            // SLOT 5: PLATINUM DRESS / GOWN STUDIO (6 Luxury Palettes)
            // =========================================================
            new AccessoryDef {
                id = "dress_midnight_velvet", name = "3D: Midnight Velvet Slit", slot = AccessorySlot.Dress,
                glbResourcePath = "Dresses/Dress_CocktailSlit", archetype = "Mature / Noir", yenCost = 45000,
                boldDelta = 8, elegantDelta = 6, sweetDelta = -2, playfulDelta = -2,
                tintOverrides = new[] { new MaterialTintOverride("Outfit", Hex("#1D192B")) }
            },
            new AccessoryDef {
                id = "dress_crimson_satin", name = "Crimson Satin Tint", slot = AccessorySlot.Dress,
                glbResourcePath = "", archetype = "Passionate / Bold", yenCost = 35000,
                boldDelta = 10, elegantDelta = 2, sweetDelta = 0, playfulDelta = 2,
                tintOverrides = new[] { new MaterialTintOverride("Outfit", Hex("#9E1734")) }
            },
            new AccessoryDef {
                id = "dress_pearl_gala", name = "3D: White Pearl Mermaid", slot = AccessorySlot.Dress,
                glbResourcePath = "Dresses/Dress_MermaidGala", archetype = "Ginza / Classy", yenCost = 75000,
                boldDelta = 0, elegantDelta = 12, sweetDelta = 4, playfulDelta = -2,
                tintOverrides = new[] { new MaterialTintOverride("Outfit", Hex("#F5EFE6")) }
            },
            new AccessoryDef {
                id = "dress_emerald_vip", name = "3D: Royal Emerald Ballgown", slot = AccessorySlot.Dress,
                glbResourcePath = "Dresses/Dress_PrincessBallgown", archetype = "VIP / Executive", yenCost = 90000,
                boldDelta = 4, elegantDelta = 10, sweetDelta = -2, playfulDelta = 0,
                tintOverrides = new[] { new MaterialTintOverride("Outfit", Hex("#126B50")) }
            },
            new AccessoryDef {
                id = "dress_sakura_silk", name = "3D: Sakura Kimono Furisode", slot = AccessorySlot.Dress,
                glbResourcePath = "Dresses/Dress_KimonoFurisode", archetype = "Sweet / Idol", yenCost = 65000,
                boldDelta = -2, elegantDelta = 4, sweetDelta = 10, playfulDelta = 4,
                tintOverrides = new[] { new MaterialTintOverride("Outfit", Hex("#F49CB8")) }
            },

            // =========================================================
            // SLOT 6: MAKEUP STUDIO (Lipstick, Liner & Shimmer)
            // =========================================================
            new AccessoryDef {
                id = "makeup_velvet_crimson", name = "Crimson Velvet Lip & Liner", slot = AccessorySlot.Makeup,
                glbResourcePath = "", archetype = "Bold / Seductive", yenCost = 18000,
                boldDelta = 6, elegantDelta = 3, sweetDelta = 0, playfulDelta = 0,
                tintOverrides = new[] {
                    new MaterialTintOverride("FaceEyeline",  Hex("#2B1018")),
                    new MaterialTintOverride("FaceEyelash",  Hex("#38121E")),
                    new MaterialTintOverride("FaceMouth",    Hex("#C2183A"))
                }
            },
            new AccessoryDef {
                id = "makeup_rose_quartz", name = "Rose Quartz Blush & Gloss", slot = AccessorySlot.Makeup,
                glbResourcePath = "", archetype = "Sweet / Warm", yenCost = 15000,
                boldDelta = 0, elegantDelta = 2, sweetDelta = 7, playfulDelta = 3,
                tintOverrides = new[] {
                    new MaterialTintOverride("FaceEyeline",  Hex("#4A2C38")),
                    new MaterialTintOverride("FaceEyelash",  Hex("#522E3E")),
                    new MaterialTintOverride("FaceMouth",    Hex("#EC6C94"))
                }
            },
            new AccessoryDef {
                id = "makeup_plum_noir", name = "Smoky Plum & Winged Liner", slot = AccessorySlot.Makeup,
                glbResourcePath = "", archetype = "Mature / Mystery", yenCost = 24000,
                boldDelta = 7, elegantDelta = 5, sweetDelta = -2, playfulDelta = 0,
                tintOverrides = new[] {
                    new MaterialTintOverride("FaceEyeline",  Hex("#181224")),
                    new MaterialTintOverride("FaceEyelash",  Hex("#241430")),
                    new MaterialTintOverride("FaceMouth",    Hex("#7D224C"))
                }
            },
            new AccessoryDef {
                id = "makeup_champagne_glow", name = "Champagne Gold Shimmer", slot = AccessorySlot.Makeup,
                glbResourcePath = "", archetype = "Ginza / Luxury", yenCost = 30000,
                boldDelta = 2, elegantDelta = 8, sweetDelta = 2, playfulDelta = 2,
                tintOverrides = new[] {
                    new MaterialTintOverride("FaceEyeline",  Hex("#3D2B1F")),
                    new MaterialTintOverride("FaceEyelash",  Hex("#543B28")),
                    new MaterialTintOverride("FaceMouth",    Hex("#DF7C6E"))
                }
            },

            // =========================================================
            // SLOT 7: HAIR COLOR & HIGHLIGHT STUDIO
            // =========================================================
            new AccessoryDef {
                id = "hair_platinum_blonde", name = "3D: High Ponytail (Gold Cuff)", slot = AccessorySlot.HairStyle,
                glbResourcePath = "Hairstyles/Hair_HighPonytail", archetype = "Luxury / Glamour", yenCost = 35000,
                boldDelta = 5, elegantDelta = 5, sweetDelta = 2, playfulDelta = 4,
                tintOverrides = new[] { new MaterialTintOverride("Hair_Sculpt", Hex("#E8CFA0")) }
            },
            new AccessoryDef {
                id = "hair_cherry_wine", name = "3D: Ginza Chignon Bun", slot = AccessorySlot.HairStyle,
                glbResourcePath = "Hairstyles/Hair_ChignonBun", archetype = "Classy / Ginza", yenCost = 38000,
                boldDelta = 2, elegantDelta = 10, sweetDelta = 2, playfulDelta = 0,
                tintOverrides = new[] { new MaterialTintOverride("Hair_Sculpt", Hex("#6B2438")) }
            },
            new AccessoryDef {
                id = "hair_midnight_violet", name = "Midnight Violet Silk", slot = AccessorySlot.HairStyle,
                glbResourcePath = "", archetype = "Mysterious / Cool", yenCost = 32000,
                boldDelta = 4, elegantDelta = 6, sweetDelta = 0, playfulDelta = 2,
                tintOverrides = new[] { new MaterialTintOverride("hair", Hex("#2C2144")) }
            },
            new AccessoryDef {
                id = "hair_warm_chestnut", name = "Warm Caramel Chestnut", slot = AccessorySlot.HairStyle,
                glbResourcePath = "", archetype = "Sweet / Natural", yenCost = 20000,
                boldDelta = -2, elegantDelta = 3, sweetDelta = 6, playfulDelta = 4,
                tintOverrides = new[] { new MaterialTintOverride("hair", Hex("#8C5436")) }
            },
        };

        private static readonly Dictionary<string, AccessoryDef> _byId;

        static AccessoryCatalog()
        {
            _byId = new Dictionary<string, AccessoryDef>(AllItems.Length);
            for (int i = 0; i < AllItems.Length; i++)
                _byId[AllItems[i].id] = AllItems[i];
        }

        public static AccessoryDef GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _byId.TryGetValue(id, out var def) ? def : null;
        }

        public static List<AccessoryDef> GetBySlot(AccessorySlot slot)
        {
            var list = new List<AccessoryDef>();
            for (int i = 0; i < AllItems.Length; i++)
            {
                if (AllItems[i].slot == slot)
                    list.Add(AllItems[i]);
            }
            return list;
        }
    }
}
