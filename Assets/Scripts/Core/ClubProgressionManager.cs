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
        public List<string> recruitedHostessIds = new List<string>();

        public event Action OnGameSaved;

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
                    new InventoryItem { id="beer",      itemName="Draft Beer",    category="Liquor", unlocked=true,  unlockCost=0,      stock=8, unitCost=1500,  sellPrice=5000 },
                    new InventoryItem { id="sake",      itemName="Junmai Sake",   category="Liquor", unlocked=false, unlockCost=30000,  stock=0, unitCost=4000,  sellPrice=12000 },
                    new InventoryItem { id="wine",      itemName="Vintage Wine",  category="Liquor", unlocked=false, unlockCost=75000,  stock=0, unitCost=8500,  sellPrice=25000 },
                    new InventoryItem { id="tequila",   itemName="Gold Tequila",  category="Liquor", unlocked=false, unlockCost=150000, stock=0, unitCost=15000, sellPrice=45000 },
                    new InventoryItem { id="champagne", itemName="Dom Champagne", category="Liquor", unlocked=false, unlockCost=300000, stock=0, unitCost=28000, sellPrice=90000 },
                    new InventoryItem { id="cigs",      itemName="Cigarettes",    category="Smokes", unlocked=true,  unlockCost=0,      stock=8, unitCost=1200,  sellPrice=4000 },
                    new InventoryItem { id="clove",     itemName="Clove Cigars",  category="Smokes", unlocked=false, unlockCost=50000,  stock=0, unitCost=5000,  sellPrice=15000 },
                    new InventoryItem { id="cuban",     itemName="Cuban Cigars",  category="Smokes", unlocked=false, unlockCost=180000, stock=0, unitCost=13000, sellPrice=40000 }
                });
            }

            if (clubUpgrades.Count == 0)
            {
                clubUpgrades.AddRange(new[]
                {
                    new ClubUpgradeItem { id="decor",    upgradeName="Velvet Booths & Tables",     description="+10% Guest Spend per level",                  maxLevel=10, baseCost=80000 },
                    new ClubUpgradeItem { id="ambiance", upgradeName="Marble Flooring & Lighting", description="8% slower guest mood decay per level",        maxLevel=10, baseCost=65000 },
                    new ClubUpgradeItem { id="sound",    upgradeName="Crystal Chandelier & Sound", description="+15% faster Fever charge & +2s duration/lvl", maxLevel=10, baseCost=95000 },
                    new ClubUpgradeItem { id="spa",      upgradeName="Backstage Spa & Bar",        description="8% slower hostess stamina drain per level",   maxLevel=10, baseCost=75000 }
                });
            }

            if (leagues.Count == 0)
            {
                leagues.AddRange(new[]
                {
                    new RivalLeagueData { id="r1",  leagueTitle="League 1 · Rookie Alley",      tier="Bronze",   clubName="Club Ember",    bossName="Taro",    specialty=AppealTrait.Funny,  skillRequirement=55, targetRevenue=250000,  winBonus=120000 },
                    new RivalLeagueData { id="r2",  leagueTitle="League 2 · Neon Backstreet",   tier="Bronze",   clubName="Club Neon",     bossName="Kenji",   specialty=AppealTrait.Cute,   skillRequirement=62, targetRevenue=400000,  winBonus=200000 },
                    new RivalLeagueData { id="r3",  leagueTitle="League 3 · Dotonbori Canal",   tier="Silver",   clubName="Club Mars",     bossName="Kuroki",  specialty=AppealTrait.Sexy,   skillRequirement=68, targetRevenue=600000,  winBonus=320000 },
                    new RivalLeagueData { id="r4",  leagueTitle="League 4 · Shinsaibashi",      tier="Silver",   clubName="Club Sapphire", bossName="Haruto",  specialty=AppealTrait.Beauty, skillRequirement=74, targetRevenue=850000,  winBonus=450000 },
                    new RivalLeagueData { id="r5",  leagueTitle="League 5 · Kabukicho North",   tier="Gold",     clubName="Club Jupiter",  bossName="Kanzaki", specialty=AppealTrait.Funny,  skillRequirement=80, targetRevenue=1150000, winBonus=650000 },
                    new RivalLeagueData { id="r6",  leagueTitle="League 6 · Roppongi Velvet",   tier="Gold",     clubName="Club Mirage",   bossName="Ren",     specialty=AppealTrait.Sexy,   skillRequirement=85, targetRevenue=1500000, winBonus=900000 },
                    new RivalLeagueData { id="r7",  leagueTitle="League 7 · Ginza Prestige",    tier="Platinum", clubName="Club Imperial", bossName="Saeki",   specialty=AppealTrait.Beauty, skillRequirement=90, targetRevenue=1950000, winBonus=1200000 },
                    new RivalLeagueData { id="r8",  leagueTitle="League 8 · Sovereign Lounge",  tier="Platinum", clubName="Club Eclipse",  bossName="Ryota",   specialty=AppealTrait.Cute,   skillRequirement=93, targetRevenue=2450000, winBonus=1600000 },
                    new RivalLeagueData { id="r9",  leagueTitle="League 9 · Grand Prix Semi",   tier="Diamond",  clubName="Club Orion",    bossName="Daigo",   specialty=AppealTrait.Sexy,   skillRequirement=96, targetRevenue=3000000, winBonus=2200000 },
                    new RivalLeagueData { id="r10", leagueTitle="League 10 · Grand Prix Final", tier="Legend",   clubName="Club Moon",     bossName="Mizuno",  specialty=AppealTrait.Beauty, skillRequirement=99, targetRevenue=3800000, winBonus=3500000 }
                });
            }

            if (vipRegulars.Count == 0)
            {
                vipRegulars.AddRange(new[]
                {
                    new VipRegularData { regularName="President Tanaka",   favoriteHostessId="hos_01", preferredTrait=AppealTrait.Cute,   baseSpend=220000 },
                    new VipRegularData { regularName="Director Kobayashi", favoriteHostessId="hos_02", preferredTrait=AppealTrait.Beauty, baseSpend=280000 },
                    new VipRegularData { regularName="Chairman Fujimoto",  favoriteHostessId="hos_04", preferredTrait=AppealTrait.Sexy,   baseSpend=360000 },
                    new VipRegularData { regularName="Producer Sato",      favoriteHostessId="hos_03", preferredTrait=AppealTrait.Funny,  baseSpend=250000 }
                });
            }

            if (challenges.Count == 0)
            {
                challenges.AddRange(new[]
                {
                    new ClubChallenge { id="c1", title="Master Bartender",  description="Serve 10 Liquor/Cigar orders",      goal=10,       rewardCash=100000 },
                    new ClubChallenge { id="c2", title="Dedicated Manager", description="Complete 5 full shifts",            goal=5,        rewardCash=150000 },
                    new ClubChallenge { id="c3", title="High-Roller Night", description="Serve 3 Champagne or Cuban Cigars", goal=3,        rewardCash=250000 },
                    new ClubChallenge { id="c4", title="Fever Conductor",   description="Activate Lv.2 or Lv.3 Fever",       goal=1,        rewardCash=180000 },
                    new ClubChallenge { id="c5", title="Millionaire Club",  description="Earn ¥5,000,000 lifetime",          goal=5000000,  rewardCash=600000 }
                });
            }
        }

        public int GetUpgradeLevel(string id) => clubUpgrades.Find(u => u.id == id)?.level ?? 0;

        /// <summary>Returns the current progression target League (first undefeated league, or cycled Endless league).</summary>
        public RivalLeagueData GetCurrentDistrictLeague()
        {
            if (leagues == null || leagues.Count == 0) return null;
            for (int i = 0; i < leagues.Count; i++)
            {
                if (leagues[i] != null && !leagues[i].defeated)
                    return leagues[i];
            }
            return leagues[endlessWins % leagues.Count];
        }

        /// <summary>
        /// Dynamic ranked vibe priorities (Look Trait + Service Stat) for a given League.
        /// Keeps customer vibes independent of customer wealth tier or occupation!
        /// </summary>
        public static void GetLeagueVibePriorities(RivalLeagueData league, out AppealTrait primaryTrait, out AppealTrait secondaryTrait, out ServiceStat primaryService, out ServiceStat secondaryService)
        {
            string lid = league != null ? league.id : "r1";
            switch (lid)
            {
                case "r1":  primaryTrait = AppealTrait.Funny;  secondaryTrait = AppealTrait.Cute;   primaryService = ServiceStat.Talk;  secondaryService = ServiceStat.Party; break;
                case "r2":  primaryTrait = AppealTrait.Cute;   secondaryTrait = AppealTrait.Funny;  primaryService = ServiceStat.Love;  secondaryService = ServiceStat.Party; break;
                case "r3":  primaryTrait = AppealTrait.Sexy;   secondaryTrait = AppealTrait.Beauty; primaryService = ServiceStat.Love;  secondaryService = ServiceStat.Talk;  break;
                case "r4":  primaryTrait = AppealTrait.Beauty; secondaryTrait = AppealTrait.Cute;   primaryService = ServiceStat.Skill; secondaryService = ServiceStat.Love;  break;
                case "r5":  primaryTrait = AppealTrait.Funny;  secondaryTrait = AppealTrait.Sexy;   primaryService = ServiceStat.Party; secondaryService = ServiceStat.Talk;  break;
                case "r6":  primaryTrait = AppealTrait.Sexy;   secondaryTrait = AppealTrait.Funny;  primaryService = ServiceStat.Party; secondaryService = ServiceStat.Love;  break;
                case "r7":  primaryTrait = AppealTrait.Beauty; secondaryTrait = AppealTrait.Sexy;   primaryService = ServiceStat.Skill; secondaryService = ServiceStat.Talk;  break;
                case "r8":  primaryTrait = AppealTrait.Cute;   secondaryTrait = AppealTrait.Beauty; primaryService = ServiceStat.Love;  secondaryService = ServiceStat.Skill; break;
                case "r9":  primaryTrait = AppealTrait.Sexy;   secondaryTrait = AppealTrait.Beauty; primaryService = ServiceStat.Party; secondaryService = ServiceStat.Skill; break;
                case "r10": primaryTrait = AppealTrait.Beauty; secondaryTrait = AppealTrait.Cute;   primaryService = ServiceStat.Skill; secondaryService = ServiceStat.Love;  break;
                default:
                    primaryTrait   = league != null ? league.specialty : AppealTrait.Funny;
                    secondaryTrait = (AppealTrait)(((int)primaryTrait + 1) % 4);
                    primaryService = ServiceStat.Talk;
                    secondaryService = ServiceStat.Party;
                    break;
            }
        }

        public void BumpChallenge(string id, int amount = 1)
        {
            var c = challenges.Find(x => x.id == id);
            if (c != null && !c.claimed)
                c.progress = Mathf.Min(c.goal, c.progress + amount);
        }

        [Serializable]
        private class SaveBlob
        {
            public int clubCash, totalFans, shiftsCompleted, endlessWins, bestShiftRecord;
            public List<InventoryItem> inventory;
            public List<ClubUpgradeItem> clubUpgrades;
            public List<MarketingCampaign> marketing;
            public List<DistrictPartnership> districts;
            public List<RivalLeagueData> leagues;
            public List<ClubChallenge> challenges;
            public List<string> recruitedHostessIds;
        }

        public void SaveGame()
        {
            var blob = new SaveBlob
            {
                clubCash = clubCash,
                totalFans = totalFans,
                shiftsCompleted = shiftsCompleted,
                endlessWins = endlessWins,
                bestShiftRecord = bestShiftRecord,
                inventory = inventory,
                clubUpgrades = clubUpgrades,
                marketing = marketing,
                districts = districts,
                leagues = leagues,
                challenges = challenges,
                recruitedHostessIds = recruitedHostessIds
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(blob));
            PlayerPrefs.Save();
            OnGameSaved?.Invoke();
        }

        public void LoadGame()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            var blob = JsonUtility.FromJson<SaveBlob>(PlayerPrefs.GetString(SaveKey));
            if (blob == null) return;
            clubCash = blob.clubCash;
            totalFans = blob.totalFans;
            shiftsCompleted = blob.shiftsCompleted;
            endlessWins = blob.endlessWins;
            bestShiftRecord = blob.bestShiftRecord;
            if (blob.inventory?.Count > 0) inventory = blob.inventory;
            if (blob.clubUpgrades?.Count > 0) clubUpgrades = blob.clubUpgrades;
            if (blob.marketing?.Count > 0) marketing = blob.marketing;
            if (blob.districts?.Count > 0) districts = blob.districts;
            if (blob.leagues?.Count > 0) leagues = blob.leagues;
            if (blob.challenges?.Count > 0) challenges = blob.challenges;
            if (blob.recruitedHostessIds != null) recruitedHostessIds = blob.recruitedHostessIds;
        }
    }
}
