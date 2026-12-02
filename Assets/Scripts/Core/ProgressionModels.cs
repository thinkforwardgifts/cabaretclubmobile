using System;
using UnityEngine;

namespace CabaretClub.Core
{
    [Serializable]
    public class InventoryItem
    {
        public string id;
        public string itemName;
        public string category; // Liquor | Smokes
        public bool unlocked;
        public int unlockCost;
        public int stock;
        public int unitCost;
        public int sellPrice;
    }

    [Serializable]
    public class ClubUpgradeItem
    {
        public string id;
        public string upgradeName;
        public string description;
        public int level;
        public int maxLevel = 5;
        public int baseCost;

        public int NextCost => Mathf.RoundToInt(baseCost * Mathf.Pow(2.1f, level));
        public bool IsMaxed => level >= maxLevel;
    }

    [Serializable]
    public class MarketingCampaign
    {
        public string id;
        public string campaignName;
        public int upfrontCost;
        public int fansBonus;
        public float salesCutPct;        // e.g. 0.05 = 5% of shift sales deducted as marketing fee
        public float spawnBoostSeconds;
        public bool active;
    }

    [Serializable]
    public class DistrictPartnership
    {
        public string id;
        public string districtName;
        public int upfrontCost;
        public int fansBonus;
        public float salesCutPct;        // e.g. 0.04 = 4% of shift sales partner share
        public bool active;
    }

    [Serializable]
    public class RivalLeagueData
    {
        public string id;
        public string leagueTitle;
        public string tier;
        public string clubName;
        public string bossName;
        public AppealTrait specialty;
        public int skillRequirement;
        public int targetRevenue;
        public int winBonus;
        public bool defeated;
    }

    [Serializable]
    public class ClubChallenge
    {
        public string id;
        public string title;
        public string description;
        public int goal;
        public int progress;
        public int rewardCash;
        public bool claimed;
    }

    [Serializable]
    public class VipRegularData
    {
        public string regularName;
        public string favoriteHostessId;
        public AppealTrait preferredTrait;
        public int baseSpend;
    }
}
