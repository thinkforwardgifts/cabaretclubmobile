using System;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Customization
{
    public enum WardrobeSlot
    {
        Dress,
        Hairstyle,
        Makeup,
        Accessory
    }

    [Serializable]
    public class WardrobeItem
    {
        public string id;
        public string itemName;
        public WardrobeSlot slot;
        public int price;
        public bool unlockedByDefault;

        [Header("Stat Modifiers")]
        public int sexyMod;
        public int beautyMod;
        public int cuteMod;
        public int funnyMod;

        public int talkMod;
        public int partyMod;
        public int loveMod;
        public int skillMod;

        [Header("Visuals (Assign in Inspector or load by ID)")]
        public Sprite layeredSprite;
    }

    [Serializable]
    public class WardrobeCatalogWrapper
    {
        public List<WardrobeItem> items = new List<WardrobeItem>();
    }

    [Serializable]
    public class HostessLoadout
    {
        public string hostessId;
        public string dressId;
        public string hairstyleId;
        public string makeupId;
        public string accessoryId;

        public string GetEquippedId(WardrobeSlot slot) => slot switch
        {
            WardrobeSlot.Dress => dressId,
            WardrobeSlot.Hairstyle => hairstyleId,
            WardrobeSlot.Makeup => makeupId,
            WardrobeSlot.Accessory => accessoryId,
            _ => null
        };

        public void SetEquippedId(WardrobeSlot slot, string itemId)
        {
            switch (slot)
            {
                case WardrobeSlot.Dress: dressId = itemId; break;
                case WardrobeSlot.Hairstyle: hairstyleId = itemId; break;
                case WardrobeSlot.Makeup: makeupId = itemId; break;
                case WardrobeSlot.Accessory: accessoryId = itemId; break;
            }
        }
    }

    public static class HostessStatsCalculator
    {
        public static HostessStats GetEffectiveStats(
            HostessData hostess,
            HostessLoadout loadout,
            List<WardrobeItem> catalog)
        {
            HostessStats result = new HostessStats
            {
                sexy = hostess.stats.sexy,
                beauty = hostess.stats.beauty,
                cute = hostess.stats.cute,
                funny = hostess.stats.funny,
                talk = hostess.stats.talk,
                party = hostess.stats.party,
                love = hostess.stats.love,
                skill = hostess.stats.skill
            };

            if (loadout == null || catalog == null)
                return result;

            foreach (WardrobeSlot slot in Enum.GetValues(typeof(WardrobeSlot)))
            {
                string itemId = loadout.GetEquippedId(slot);
                if (string.IsNullOrEmpty(itemId)) continue;

                WardrobeItem item = catalog.Find(i => i.id == itemId);
                if (item == null) continue;

                result.sexy = Mathf.Clamp(result.sexy + item.sexyMod, 0, 100);
                result.beauty = Mathf.Clamp(result.beauty + item.beautyMod, 0, 100);
                result.cute = Mathf.Clamp(result.cute + item.cuteMod, 0, 100);
                result.funny = Mathf.Clamp(result.funny + item.funnyMod, 0, 100);
                result.talk = Mathf.Clamp(result.talk + item.talkMod, 0, 100);
                result.party = Mathf.Clamp(result.party + item.partyMod, 0, 100);
                result.love = Mathf.Clamp(result.love + item.loveMod, 0, 100);
                result.skill = Mathf.Clamp(result.skill + item.skillMod, 0, 100);
            }

            return result;
        }
    }
}
