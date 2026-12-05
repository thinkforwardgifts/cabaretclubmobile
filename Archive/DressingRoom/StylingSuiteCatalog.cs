using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public enum StylingSlot
    {
        Dress = 0,
        JewelryHair = 1,
        PerfumeAccent = 2
    }

    public enum StylingMeshKind
    {
        DressLong,
        DressCocktail,
        Earrings,
        Hairpin,
        Watch,
        Choker,
        Tiara,
        Brooch,
        Heels,
        Clutch,
        Perfume,
        FurStole
    }

    public class StylingItemDef
    {
        public string id;
        public string name;
        public StylingSlot slot;
        public int yenCost;
        public int diamondCost;
        public int sexyDelta;
        public int beautyDelta;
        public int cuteDelta;
        public int funnyDelta;
        public int serviceBonus;
        public Color primaryColor;
        public Color accentColor;
        public StylingMeshKind meshKind;
        public string iconResourcePath;

        public string TraitSummary
        {
            get
            {
                var parts = new List<string>();
                if (sexyDelta != 0)   parts.Add(FormatDelta(sexyDelta, "Bold"));
                if (beautyDelta != 0) parts.Add(FormatDelta(beautyDelta, "Elegant"));
                if (cuteDelta != 0)   parts.Add(FormatDelta(cuteDelta, "Sweet"));
                if (funnyDelta != 0)  parts.Add(FormatDelta(funnyDelta, "Playful"));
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
    /// 19 original non-Yakuza Styling Suite items across 3 slots (Dress, Jewelry/Hair, Perfume/Accent).
    /// Every item has a clear Pro (+) and Con (-) trade-off; unlocked & equipped per hostess.
    /// </summary>
    public static class StylingSuiteCatalog
    {
        private const int PointsPerTier = 12;

        public static readonly StylingItemDef[] AllItems = new StylingItemDef[]
        {
            // Slot 1: Dresses (Yen) — every dress boosts target vibes while trading off another
            new StylingItemDef { id = "sty_dress_velvet",    name = "Ginza Midnight Velvet Gown",   slot = StylingSlot.Dress, yenCost = 18000, sexyDelta = 2, beautyDelta = 1, funnyDelta = -1, primaryColor = new Color(0.14f, 0.09f, 0.24f), accentColor = new Color(0.95f, 0.80f, 0.35f), meshKind = StylingMeshKind.DressLong, iconResourcePath = "UI/Icons/Icon_Dress" },
            new StylingItemDef { id = "sty_dress_sakura",    name = "Sakura Silk Cocktail Dress",   slot = StylingSlot.Dress, yenCost = 12000, cuteDelta = 2, beautyDelta = 1, sexyDelta = -1, primaryColor = new Color(0.95f, 0.58f, 0.72f), accentColor = new Color(0.98f, 0.90f, 0.82f), meshKind = StylingMeshKind.DressCocktail, iconResourcePath = "UI/Icons/Icon_Dress" },
            new StylingItemDef { id = "sty_dress_sequin",    name = "Shibuya Neon Sequin Mini",     slot = StylingSlot.Dress, yenCost = 15000, funnyDelta = 2, cuteDelta = 1, beautyDelta = -1, primaryColor = new Color(0.88f, 0.18f, 0.56f), accentColor = new Color(0.38f, 0.90f, 1.00f), meshKind = StylingMeshKind.DressCocktail, iconResourcePath = "UI/Icons/Icon_Dress" },
            new StylingItemDef { id = "sty_dress_champagne", name = "Ginza Champagne Satin Slip",   slot = StylingSlot.Dress, yenCost = 24000, beautyDelta = 2, sexyDelta = 1, cuteDelta = -1, primaryColor = new Color(0.93f, 0.82f, 0.58f), accentColor = new Color(1.00f, 0.96f, 0.86f), meshKind = StylingMeshKind.DressLong, iconResourcePath = "UI/Icons/Icon_Dress" },
            new StylingItemDef { id = "sty_dress_pastel",    name = "Harajuku Pastel Bow Dress",    slot = StylingSlot.Dress, yenCost = 10000, cuteDelta = 3, sexyDelta = -2, primaryColor = new Color(0.70f, 0.86f, 1.00f), accentColor = new Color(1.00f, 0.72f, 0.86f), meshKind = StylingMeshKind.DressCocktail, iconResourcePath = "UI/Icons/Icon_Dress" },
            new StylingItemDef { id = "sty_dress_crimson",   name = "Roppongi Crimson Wrap Dress",  slot = StylingSlot.Dress, yenCost = 22000, sexyDelta = 2, funnyDelta = 1, cuteDelta = -1, primaryColor = new Color(0.72f, 0.08f, 0.16f), accentColor = new Color(0.96f, 0.78f, 0.34f), meshKind = StylingMeshKind.DressLong, iconResourcePath = "UI/Icons/Icon_Dress" },

            // Slot 2: Jewelry & Hairpieces (6 Yen + 1 Diamond)
            new StylingItemDef { id = "sty_jewel_pearls",    name = "Akoya Pearl Drop Earrings",    slot = StylingSlot.JewelryHair, yenCost = 8500,  beautyDelta = 2, funnyDelta = -1, primaryColor = new Color(0.96f, 0.94f, 0.90f), accentColor = new Color(0.92f, 0.78f, 0.38f), meshKind = StylingMeshKind.Earrings, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_butterfly", name = "Crystal Butterfly Hairpin",    slot = StylingSlot.JewelryHair, yenCost = 7000,  cuteDelta = 2, sexyDelta = -1, primaryColor = new Color(0.45f, 0.88f, 1.00f), accentColor = new Color(0.94f, 0.84f, 0.45f), meshKind = StylingMeshKind.Hairpin, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_watch",     name = "Rose-Gold Chronograph Watch",  slot = StylingSlot.JewelryHair, yenCost = 16000, beautyDelta = 1, sexyDelta = 1, cuteDelta = -1, primaryColor = new Color(0.88f, 0.62f, 0.56f), accentColor = new Color(0.98f, 0.92f, 0.84f), meshKind = StylingMeshKind.Watch, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_choker",    name = "Diamond-Cut Choker",           slot = StylingSlot.JewelryHair, yenCost = 19500, sexyDelta = 2, cuteDelta = -1, primaryColor = new Color(0.16f, 0.14f, 0.20f), accentColor = new Color(0.74f, 0.95f, 1.00f), meshKind = StylingMeshKind.Choker, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_catears",   name = "Playful Cat-Ear Headband",     slot = StylingSlot.JewelryHair, yenCost = 6500,  funnyDelta = 2, cuteDelta = 1, beautyDelta = -2, primaryColor = new Color(0.18f, 0.14f, 0.22f), accentColor = new Color(0.98f, 0.48f, 0.70f), meshKind = StylingMeshKind.Hairpin, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_fanbrooch", name = "Gold Filigree Fan Brooch",     slot = StylingSlot.JewelryHair, yenCost = 14000, beautyDelta = 1, funnyDelta = 1, sexyDelta = -1, primaryColor = new Color(0.95f, 0.78f, 0.32f), accentColor = new Color(0.86f, 0.22f, 0.36f), meshKind = StylingMeshKind.Brooch, iconResourcePath = "UI/Icons/Icon_Crown" },
            new StylingItemDef { id = "sty_jewel_tiara",     name = "Imperial Emerald Tiara",       slot = StylingSlot.JewelryHair, diamondCost = 12, beautyDelta = 3, sexyDelta = 1, funnyDelta = -2, primaryColor = new Color(0.96f, 0.82f, 0.36f), accentColor = new Color(0.14f, 0.85f, 0.46f), meshKind = StylingMeshKind.Tiara, iconResourcePath = "UI/Icons/Icon_Crown" },

            // Slot 3: Perfume, Bags & Stole (Waist-up accessories)
            new StylingItemDef { id = "sty_acc_sakura_perf", name = "Sakura Blossom Eau de Parfum", slot = StylingSlot.PerfumeAccent, yenCost = 9500,  cuteDelta = 2, sexyDelta = -1, primaryColor = new Color(0.98f, 0.68f, 0.80f), accentColor = new Color(0.96f, 0.82f, 0.38f), meshKind = StylingMeshKind.Perfume, iconResourcePath = "UI/Icons/Icon_Cocktail" },
            new StylingItemDef { id = "sty_acc_minibag",     name = "Quilted Mini Chain Bag",       slot = StylingSlot.PerfumeAccent, yenCost = 17000, cuteDelta = 1, beautyDelta = 1, funnyDelta = -1, primaryColor = new Color(0.14f, 0.12f, 0.18f), accentColor = new Color(0.95f, 0.82f, 0.38f), meshKind = StylingMeshKind.Clutch, iconResourcePath = "UI/Icons/Icon_Heart" },
            new StylingItemDef { id = "sty_acc_goldclutch",  name = "24K Gold Evening Clutch",      slot = StylingSlot.PerfumeAccent, diamondCost = 10, sexyDelta = 2, beautyDelta = 2, cuteDelta = -2, primaryColor = new Color(0.96f, 0.78f, 0.26f), accentColor = new Color(1.00f, 0.94f, 0.68f), meshKind = StylingMeshKind.Clutch, iconResourcePath = "UI/Icons/Icon_Heart" },
            new StylingItemDef { id = "sty_acc_oud_perf",    name = "Midnight Oud Crystal Perfume", slot = StylingSlot.PerfumeAccent, diamondCost = 8,  sexyDelta = 2, cuteDelta = 1, funnyDelta = -2, primaryColor = new Color(0.24f, 0.14f, 0.42f), accentColor = new Color(0.98f, 0.84f, 0.38f), meshKind = StylingMeshKind.Perfume, iconResourcePath = "UI/Icons/Icon_Cocktail" },
            new StylingItemDef { id = "sty_acc_furstole",    name = "Starlight Couture Fur Stole",  slot = StylingSlot.PerfumeAccent, diamondCost = 15, beautyDelta = 2, funnyDelta = 2, sexyDelta = -2, primaryColor = new Color(0.94f, 0.91f, 0.96f), accentColor = new Color(0.95f, 0.80f, 0.36f), meshKind = StylingMeshKind.FurStole, iconResourcePath = "UI/Icons/Icon_Heart" },
        };

        public static List<StylingItemDef> GetBySlot(StylingSlot slot)
        {
            var res = new List<StylingItemDef>();
            foreach (var it in AllItems)
                if (it.slot == slot) res.Add(it);
            return res;
        }

        public static StylingItemDef FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var it in AllItems)
                if (it.id == id) return it;
            return null;
        }

        public static bool IsUnlockedFor(HostessData h, string itemId)
        {
            return h != null && h.unlockedStylingIds != null && h.unlockedStylingIds.Contains(itemId);
        }

        public static string GetEquippedId(HostessData h, StylingSlot slot)
        {
            if (h == null) return "";
            return slot switch
            {
                StylingSlot.Dress         => h.equippedDressId ?? "",
                StylingSlot.JewelryHair   => h.equippedJewelryId ?? "",
                StylingSlot.PerfumeAccent => h.equippedPerfumeId ?? "",
                _                         => ""
            };
        }

        public static void SetEquippedId(HostessData h, StylingSlot slot, string itemId)
        {
            if (h == null) return;
            switch (slot)
            {
                case StylingSlot.Dress:         h.equippedDressId = itemId ?? ""; break;
                case StylingSlot.JewelryHair:   h.equippedJewelryId = itemId ?? ""; break;
                case StylingSlot.PerfumeAccent: h.equippedPerfumeId = itemId ?? ""; break;
            }
            RecalculateBonuses(h);
        }

        public static bool BuyOrEquip(HostessData h, StylingItemDef item, ClubProgressionManager prog, out string error)
        {
            error = null;
            if (h == null || item == null) { error = "Invalid selection."; return false; }

            if (!IsUnlockedFor(h, item.id))
            {
                if (prog == null) { error = "Progression unavailable."; return false; }
                if (item.diamondCost > 0)
                {
                    if (prog.diamonds < item.diamondCost)
                    {
                        error = $"Need {item.diamondCost - prog.diamonds} more Diamonds to unlock for {h.displayName}!";
                        return false;
                    }
                    prog.diamonds -= item.diamondCost;
                }
                else if (item.yenCost > 0)
                {
                    if (prog.clubCash < item.yenCost)
                    {
                        error = $"Need ¥{(item.yenCost - prog.clubCash):N0} more to unlock for {h.displayName}!";
                        return false;
                    }
                    prog.clubCash -= item.yenCost;
                }
                if (h.unlockedStylingIds == null) h.unlockedStylingIds = new List<string>();
                h.unlockedStylingIds.Add(item.id);
            }

            SetEquippedId(h, item.slot, item.id);
            prog?.SaveGame();
            return true;
        }

        public static bool HasDiamondItemEquipped(HostessData h)
        {
            if (h == null) return false;
            return IsDiamondItem(h.equippedDressId) || IsDiamondItem(h.equippedJewelryId) || IsDiamondItem(h.equippedPerfumeId);
        }

        public static bool IsDiamondItem(string id)
        {
            var def = FindById(id);
            return def != null && def.diamondCost > 0;
        }

        public static void RecalculateBonuses(HostessData h)
        {
            if (h == null) return;
            if (h.outfitPlaceholder == null) h.outfitPlaceholder = new HostessOutfitPlaceholder();

            int sexy = 0, beauty = 0, cute = 0, funny = 0;
            bool allowStar = false;
            string[] ids = { h.equippedDressId, h.equippedJewelryId, h.equippedPerfumeId };
            foreach (var id in ids)
            {
                var def = FindById(id);
                if (def == null) continue;
                if (def.diamondCost > 0) allowStar = true;
                sexy   += def.sexyDelta * PointsPerTier;
                beauty += def.beautyDelta * PointsPerTier;
                cute   += def.cuteDelta * PointsPerTier;
                funny  += def.funnyDelta * PointsPerTier;
            }

            // Enforce Look balance rules:
            // 1) Never more than ONE Top Tier (★ if Diamond equipped, else ◎ >= 76)
            // 2) Always at least ONE Triangle (▲, <= 55) even with an optimal 3-item combo
            int cap = allowStar ? 100 : Mathf.Clamp(h.maxStatCap, 1, 100);
            int[] raw = {
                Mathf.Clamp((h.stats != null ? h.stats.sexy : 50) + sexy, 0, cap),
                Mathf.Clamp((h.stats != null ? h.stats.beauty : 50) + beauty, 0, cap),
                Mathf.Clamp((h.stats != null ? h.stats.cute : 50) + cute, 0, cap),
                Mathf.Clamp((h.stats != null ? h.stats.funny : 50) + funny, 0, cap)
            };

            EnforceLookConstraints(raw, allowStar);

            int bSexy   = h.stats != null ? h.stats.sexy   : 50;
            int bBeauty = h.stats != null ? h.stats.beauty : 50;
            int bCute   = h.stats != null ? h.stats.cute   : 50;
            int bFunny  = h.stats != null ? h.stats.funny  : 50;

            h.outfitPlaceholder.sexyBonus   = raw[0] - bSexy;
            h.outfitPlaceholder.beautyBonus = raw[1] - bBeauty;
            h.outfitPlaceholder.cuteBonus   = raw[2] - bCute;
            h.outfitPlaceholder.funnyBonus  = raw[3] - bFunny;
            h.outfitPlaceholder.serviceBonus = 0;
        }

        public static void EnforceLookConstraints(int[] vals4, bool allowStar = false)
        {
            if (vals4 == null || vals4.Length < 4) return;

            // Rule 1: At most ONE top-tier trait (>= 76). Only Diamond Styling items can reach ★ (>= 90).
            int bestIdx = 0;
            for (int i = 1; i < 4; i++)
                if (vals4[i] > vals4[bestIdx]) bestIdx = i;

            if (allowStar && vals4[bestIdx] >= 76)
                vals4[bestIdx] = Mathf.Max(vals4[bestIdx], 92);
            else if (!allowStar && vals4[bestIdx] >= 90)
                vals4[bestIdx] = 89;

            for (int i = 0; i < 4; i++)
                if (i != bestIdx && vals4[i] >= 76) vals4[i] = 75;

            // Rule 2: Always at least ONE trait <= 55 (▲ or ×). If all > 55, cap the lowest at 55 (▲).
            bool hasTriangleOrLower = false;
            int lowIdx = 0;
            for (int i = 0; i < 4; i++)
            {
                if (vals4[i] <= 55) hasTriangleOrLower = true;
                if (vals4[i] < vals4[lowIdx]) lowIdx = i;
            }
            if (!hasTriangleOrLower)
                vals4[lowIdx] = 55;
        }
    }
}
