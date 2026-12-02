using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    /// <summary>
    /// Manages all meta-game progression in Unity: Club Cash, Fans, 10 Leagues + Endless,
    /// Bar & Smokes Inventory, Physical Club Upgrades, Word-of-Mouth Marketing, Challenges, and Save/Load.
    /// </summary>
    public class ClubProgressionManager : MonoBehaviour
    {
        private const string SaveKey = "CabaretClub_UnitySave_v1";

        [Header("Economy & Fans")]
        public int clubCash = 0;
        public int totalFans = 100;
        public int shiftsCompleted = 0;
        public int endlessWins = 0;
        public int bestShiftRecord = 0;

        public bool IsBarUnlocked => shiftsCompleted >= 1;
        public bool IsUpgradesUnlocked => shiftsCompleted >= 5;
        public bool IsLeaguesUnlocked => shiftsCompleted >= 8;

        [Header("Systems")]
        public List<InventoryItem> inventory = new List<InventoryItem>();
        public List<ClubUpgradeItem> clubUpgrades = new List<ClubUpgradeItem>();
        public List<MarketingCampaign> marketing = new List<MarketingCampaign>();
        public List<DistrictPartnership> districts = new List<DistrictPartnership>();
        public List<RivalLeagueData> leagues = new List<RivalLeagueData>();
        public List<ClubChallenge> challenges = new List<ClubChallenge>();
        public List<VipRegularData> vipRegulars = new List<VipRegularData>();

        private void Awake()
        {
            InitializeDefaults();
            LoadGame();
        }

        private void InitializeDefaults()
        {
            if (inventory.Count == 0)
            {
                inventory.AddRange(new[]
                {
                    new InventoryItem { id="beer",      itemName="Draft Beer",    category="Liquor", unlocked=true,  unlockCost=0,     stock=8, unitCost=500,  sellPrice=1500 },
                    new InventoryItem { id="sake",      itemName="Junmai Sake",   category="Liquor", unlocked=false, unlockCost=8000,  stock=0, unitCost=1200, sellPrice=3500 },
                    new InventoryItem { id="wine",      itemName="Vintage Wine",  category="Liquor", unlocked=false, unlockCost=20000, stock=0, unitCost=2500, sellPrice=7500 },
                    new InventoryItem { id="tequila",   itemName="Gold Tequila",  category="Liquor", unlocked=false, unlockCost=45000, stock=0, unitCost=4500, sellPrice=14000 },
                    new InventoryItem { id="champagne", itemName="Dom Champagne", category="Liquor", unlocked=false, unlockCost=90000, stock=0, unitCost=8000, sellPrice=26000 },
                    new InventoryItem { id="cigs",      itemName="Cigarettes",    category="Smokes", unlocked=true,  unlockCost=0,     stock=8, unitCost=400,  sellPrice=1200 },
                    new InventoryItem { id="clove",     itemName="Clove Cigars",  category="Smokes", unlocked=false, unlockCost=15000, stock=0, unitCost=1500, sellPrice=4500 },
                    new InventoryItem { id="cuban",     itemName="Cuban Cigars",  category="Smokes", unlocked=false, unlockCost=60000, stock=0, unitCost=4000, sellPrice=12000 }
                });
            }

            if (clubUpgrades.Count == 0)
            {
                clubUpgrades.AddRange(new[]
                {
                    new ClubUpgradeItem { id="decor",    upgradeName="Velvet Booths & Tables",     description="+10% Guest Spend per level",                  maxLevel=10, baseCost=15000 },
                    new ClubUpgradeItem { id="ambiance", upgradeName="Marble Flooring & Lighting", description="8% slower guest mood decay per level",        maxLevel=10, baseCost=12000 },
                    new ClubUpgradeItem { id="sound",    upgradeName="Crystal Chandelier & Sound", description="+15% faster Fever charge & +2s duration/lvl", maxLevel=10, baseCost=18000 },
                    new ClubUpgradeItem { id="spa",      upgradeName="Backstage Spa & Bar",        description="8% slower hostess stamina drain per level",   maxLevel=10, baseCost=14000 }
                });
            }

            if (leagues.Count == 0)
            {
                leagues.AddRange(new[]
                {
                    new RivalLeagueData { id="r1",  leagueTitle="League 1 · Rookie Alley",      tier="Bronze",   clubName="Club Ember",    bossName="Taro",    specialty=AppealTrait.Funny,  skillRequirement=55, targetRevenue=25000,  winBonus=15000 },
                    new RivalLeagueData { id="r2",  leagueTitle="League 2 · Neon Backstreet",   tier="Bronze",   clubName="Club Neon",     bossName="Kenji",   specialty=AppealTrait.Cute,   skillRequirement=62, targetRevenue=45000,  winBonus=28000 },
                    new RivalLeagueData { id="r3",  leagueTitle="League 3 · Dotonbori Canal",   tier="Silver",   clubName="Club Mars",     bossName="Kuroki",  specialty=AppealTrait.Sexy,   skillRequirement=68, targetRevenue=75000,  winBonus=45000 },
                    new RivalLeagueData { id="r4",  leagueTitle="League 4 · Shinsaibashi",      tier="Silver",   clubName="Club Sapphire", bossName="Haruto",  specialty=AppealTrait.Beauty, skillRequirement=74, targetRevenue=115000, winBonus=70000 },
                    new RivalLeagueData { id="r5",  leagueTitle="League 5 · Kabukicho North",   tier="Gold",     clubName="Club Jupiter",  bossName="Kanzaki", specialty=AppealTrait.Funny,  skillRequirement=80, targetRevenue=165000, winBonus=100000 },
                    new RivalLeagueData { id="r6",  leagueTitle="League 6 · Roppongi Velvet",   tier="Gold",     clubName="Club Mirage",   bossName="Ren",     specialty=AppealTrait.Sexy,   skillRequirement=85, targetRevenue=230000, winBonus=140000 },
                    new RivalLeagueData { id="r7",  leagueTitle="League 7 · Ginza Prestige",    tier="Platinum", clubName="Club Imperial", bossName="Saeki",   specialty=AppealTrait.Beauty, skillRequirement=90, targetRevenue=310000, winBonus=190000 },
                    new RivalLeagueData { id="r8",  leagueTitle="League 8 · Sovereign Lounge",  tier="Platinum", clubName="Club Eclipse",  bossName="Ryota",   specialty=AppealTrait.Cute,   skillRequirement=93, targetRevenue=410000, winBonus=250000 },
                    new RivalLeagueData { id="r9",  leagueTitle="League 9 · Grand Prix Semi",   tier="Diamond",  clubName="Club Orion",    bossName="Daigo",   specialty=AppealTrait.Sexy,   skillRequirement=96, targetRevenue=540000, winBonus=340000 },
                    new RivalLeagueData { id="r10", leagueTitle="League 10 · Grand Prix Final", tier="Legend",   clubName="Club Moon",     bossName="Mizuno",  specialty=AppealTrait.Beauty, skillRequirement=99, targetRevenue=720000, winBonus=500000 }
                });
            }

            if (vipRegulars.Count == 0)
            {
                vipRegulars.AddRange(new[]
                {
                    new VipRegularData { regularName="President Tanaka",   favoriteHostessId="hos_01", preferredTrait=AppealTrait.Cute,   baseSpend=32000 },
                    new VipRegularData { regularName="Director Kobayashi", favoriteHostessId="hos_02", preferredTrait=AppealTrait.Beauty, baseSpend=42000 },
                    new VipRegularData { regularName="Chairman Fujimoto",  favoriteHostessId="hos_04", preferredTrait=AppealTrait.Sexy,   baseSpend=55000 },
                    new VipRegularData { regularName="Producer Sato",      favoriteHostessId="hos_03", preferredTrait=AppealTrait.Funny,  baseSpend=36000 }
                });
            }

            if (challenges.Count == 0)
            {
                challenges.AddRange(new[]
                {
                    new ClubChallenge { id="c1", title="Master Bartender",  description="Serve 10 Liquor/Cigar orders",      goal=10,      rewardCash=15000 },
                    new ClubChallenge { id="c2", title="Dedicated Manager", description="Complete 5 full shifts",            goal=5,       rewardCash=25000 },
                    new ClubChallenge { id="c3", title="High-Roller Night", description="Serve 3 Champagne or Cuban Cigars", goal=3,       rewardCash=45000 },
                    new ClubChallenge { id="c4", title="Fever Conductor",   description="Activate Lv.2 or Lv.3 Fever",       goal=1,       rewardCash=30000 },
                    new ClubChallenge { id="c5", title="Millionaire Club",  description="Earn ¥1,000,000 lifetime",          goal=1000000, rewardCash=100000 }
                });
            }
        }

        public int GetUpgradeLevel(string id) => clubUpgrades.Find(u => u.id == id)?.level ?? 0;

        public void BumpChallenge(string id, int amount = 1)
        {
            var c = challenges.Find(x => x.id == id);
            if (c != null && !c.claimed)
                c.progress = Mathf.Min(c.goal, c.progress + amount);
        }

        [Serializable]
        private class SaveBlob
        {
            public int clubCash, totalFans, endlessWins, bestShiftRecord;
            public List<InventoryItem> inventory;
            public List<ClubUpgradeItem> clubUpgrades;
            public List<RivalLeagueData> leagues;
            public List<ClubChallenge> challenges;
        }

        public void SaveGame()
        {
            var blob = new SaveBlob
            {
                clubCash = clubCash,
                totalFans = totalFans,
                endlessWins = endlessWins,
                bestShiftRecord = bestShiftRecord,
                inventory = inventory,
                clubUpgrades = clubUpgrades,
                leagues = leagues,
                challenges = challenges
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(blob));
            PlayerPrefs.Save();
        }

        public void LoadGame()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            var blob = JsonUtility.FromJson<SaveBlob>(PlayerPrefs.GetString(SaveKey));
            if (blob == null) return;
            clubCash = blob.clubCash;
            totalFans = blob.totalFans;
            endlessWins = blob.endlessWins;
            bestShiftRecord = blob.bestShiftRecord;
            if (blob.inventory?.Count > 0) inventory = blob.inventory;
            if (blob.clubUpgrades?.Count > 0) clubUpgrades = blob.clubUpgrades;
            if (blob.leagues?.Count > 0) leagues = blob.leagues;
            if (blob.challenges?.Count > 0) challenges = blob.challenges;
        }
    }
}
