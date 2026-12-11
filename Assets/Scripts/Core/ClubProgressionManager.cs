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
        public const string PlayerClubName = "Club Velvet";
        private const string SaveKey = "CabaretClub_UnitySave_v1";

        [Header("Economy & Fans")]
        public int clubCash = 0;
        public int diamonds = 0;
        public int totalFans = 0;
        public int shiftsCompleted = 0;
        public int endlessWins = 0;
        public int bestShiftRecord = 0;
        public string selectedDistrictId = "r1";
        public string activeThemeId = "theme_classic";
        public List<string> ownedThemeIds = new List<string> { "theme_classic" };
        public List<string> ownedCenterpieceIds = new List<string>();
        public List<string> activeCenterpieceIds = new List<string>();

        public bool IsBarUnlocked => shiftsCompleted >= 1;
        public bool IsUpgradesUnlocked => shiftsCompleted >= 5;
        public bool IsLeaguesUnlocked => shiftsCompleted >= 8;

        [Header("Systems")]
        public List<InventoryItem> inventory = new List<InventoryItem>();
        public List<ClubUpgradeItem> clubUpgrades = new List<ClubUpgradeItem>();
        public List<MarketingCampaign> marketing = new List<MarketingCampaign>();
        public List<DistrictPartnership> districts = new List<DistrictPartnership>();
        public List<RivalLeagueData> leagues = new List<RivalLeagueData>();
        public List<DistrictBusiness> regionBusinesses = new List<DistrictBusiness>();
        public List<ClubChallenge> challenges = new List<ClubChallenge>();
        public List<VipRegularData> vipRegulars = new List<VipRegularData>();
        [Serializable]
        public class ClubNewsItem
        {
            public string id;
            public string tag;    // LEVEL, HEADLINER, RECRUIT, BOSS, CLUB
            public string title;
            public string detail;
            public bool read;
        }

        [Serializable]
        public class HostessSaveState
        {
            public string id;
            public int level, xp, fatigue, talk, party, love, skill;
            public float currentStamina;
            public string equippedGlassesId, equippedNecklaceId, equippedTiaraId, equippedHairpinId, equippedEarringsId;
            public string equippedDressId, equippedMakeupId, equippedHairId;
        }

        [Serializable]
        public class AccessoryStockEntry
        {
            public string id;
            public int count;
        }

        public List<string> recruitedHostessIds = new List<string>();
        public List<ClubNewsItem> clubNews = new List<ClubNewsItem>();
        public List<string> activeLineupIds = new List<string>();
        public bool hasCustomLineup = false;
        public List<HostessSaveState> hostessStates = new List<HostessSaveState>();
        public List<AccessoryStockEntry> ownedAccessories = new List<AccessoryStockEntry>();

        public event Action OnGameSaved;

        private void Awake()
        {
            InitializeDefaults();
            LoadGame();
            EnsureStarterRecruits();
            EnsureStarterNews();
            CheckLowStockNews();
        }

        private void InitializeDefaults()
        {
            if (inventory.Count == 0)
            {
                inventory.AddRange(new[]
                {
                    new InventoryItem { id="sake",      itemName="Junmai Sake",   category="Liquor", unlocked=false, unlockCost=30000,  stock=0, unitCost=4000,  sellPrice=12000 },
                    new InventoryItem { id="wine",      itemName="Vintage Wine",  category="Liquor", unlocked=false, unlockCost=75000,  stock=0, unitCost=8500,  sellPrice=25000 },
                    new InventoryItem { id="tequila",   itemName="Gold Tequila",  category="Liquor", unlocked=false, unlockCost=150000, stock=0, unitCost=15000, sellPrice=45000 },
                    new InventoryItem { id="champagne", itemName="Dom Champagne", category="Liquor", unlocked=false, unlockCost=300000, stock=0, unitCost=28000, sellPrice=90000 },
                    new InventoryItem { id="clove",     itemName="Clove Cigars",  category="Smokes", unlocked=false, unlockCost=50000,  stock=0, unitCost=5000,  sellPrice=15000 },
                    new InventoryItem { id="cuban",     itemName="Cuban Cigars",  category="Smokes", unlocked=false, unlockCost=180000, stock=0, unitCost=13000, sellPrice=40000 }
                });
            }

            if (clubUpgrades.Count == 0)
            {
                clubUpgrades.AddRange(new[]
                {
                    new ClubUpgradeItem { id="decor",    upgradeName="Velvet Booths & Tables",     description="+10% Guest Spend per level",                  maxLevel=10, baseCost=15 },
                    new ClubUpgradeItem { id="ambiance", upgradeName="Marble Flooring & Lighting", description="8% slower guest mood decay per level",        maxLevel=10, baseCost=12 },
                    new ClubUpgradeItem { id="sound",    upgradeName="Crystal Chandelier & Sound", description="+15% faster Champagne Time charge & +2s duration/lvl", maxLevel=10, baseCost=18 },
                    new ClubUpgradeItem { id="spa",      upgradeName="Backstage Spa & Bar",        description="8% slower hostess stamina drain per level",   maxLevel=10, baseCost=14 }
                });
            }

            if (leagues.Count == 0)
            {
                leagues.AddRange(new[]
                {
                    new RivalLeagueData { id="r1",  leagueTitle="Lv.1 · Kabukicho Backstreet",   tier="Bronze",   clubName="Club Ember",     bossName="Taro",    specialty=AppealTrait.Funny,  skillRequirement=55, targetRevenue=42000,   winBonus=25000,  bossUnlockFans=580,
                        ladderClubs=new[]{ "Club Ash", "Club Spark", "Club Alleycat", "Club Lantern" },
                        storyIntro="Your rookie club's first stand in Shinjuku's neon alleys. Taro's rowdy regulars think your cast can't keep up with backstreet energy.",
                        storyVictory="Taro tips his hat in defeat—Kabukicho's backstreets now answer to your club, opening the road to Ikebukuro." },
                    new RivalLeagueData { id="r2",  leagueTitle="Lv.2 · Ikebukuro Arcade",       tier="Bronze",   clubName="Club Neon",      bossName="Kenji",   specialty=AppealTrait.Cute,   skillRequirement=62, targetRevenue=75000,   winBonus=45000,  bossUnlockFans=950,
                        ladderClubs=new[]{ "Club Pixel", "Club Fizz", "Club Comet", "Club Prism" },
                        storyIntro="Arcade crowds and young tech workers pack Ikebukuro. Kenji boasts his idol-style lineup owns every booth in town.",
                        storyVictory="Kenji's regulars flood your VIP booths instead. Ikebukuro is yours—next stop, Shibuya Center-Gai!" },
                    new RivalLeagueData { id="r3",  leagueTitle="Lv.3 · Shibuya Center-Gai",     tier="Silver",   clubName="Club Crimson",   bossName="Kuroki",  specialty=AppealTrait.Sexy,   skillRequirement=68, targetRevenue=115000,  winBonus=70000,  bossUnlockFans=1350,
                        ladderClubs=new[]{ "Club Pulse", "Club Vogue", "Club Scarlet", "Club Spotlight" },
                        storyIntro="Shibuya's fashion-forward nightlife demands bold presence and sharp banter. Kuroki mocks your girls as small-time.",
                        storyVictory="Kuroki's VIPs leave Club Crimson behind. With Shibuya conquered, Shinbashi's executive district awaits." },
                    new RivalLeagueData { id="r4",  leagueTitle="Lv.4 · Shinbashi Express Row",  tier="Silver",   clubName="Club Sapphire",  bossName="Haruto",  specialty=AppealTrait.Beauty, skillRequirement=74, targetRevenue=165000,  winBonus=100000, bossUnlockFans=1780,
                        ladderClubs=new[]{ "Club Rail", "Club Amber", "Club Cobalt", "Club Breeze" },
                        storyIntro="Exhausted executives gather beneath Shinbashi's tracks seeking refined grace and attentive service. Haruto guards his turf fiercely.",
                        storyVictory="Shinbashi's top directors now book your tables exclusively. You've earned passage into Ueno's night market." },
                    new RivalLeagueData { id="r5",  leagueTitle="Lv.5 · Ueno Night Market",      tier="Gold",     clubName="Club Sovereign", bossName="Kanzaki", specialty=AppealTrait.Funny,  skillRequirement=80, targetRevenue=220000,  winBonus=135000, bossUnlockFans=2200,
                        ladderClubs=new[]{ "Club Sakura", "Club Torch", "Club Banquet", "Club Thunder" },
                        storyIntro="Boisterous merchants and high-volume party groups test your stamina in Ueno. Kanzaki bets your cast will burn out mid-shift.",
                        storyVictory="Your cast outlasts Kanzaki's toughest rush! Half of Tokyo is yours, and Roppongi's velvet lounges beckon." },
                    new RivalLeagueData { id="r6",  leagueTitle="Lv.6 · Roppongi Night Lounge",  tier="Gold",     clubName="Club Mirage",    bossName="Ren",     specialty=AppealTrait.Sexy,   skillRequirement=85, targetRevenue=285000,  winBonus=175000, bossUnlockFans=2700,
                        ladderClubs=new[]{ "Club Haze", "Club Champagne", "Club Rouge", "Club Silhouette" },
                        storyIntro="Models, producers, and late-night high-rollers fill Roppongi. Ren's Club Mirage sets a dazzling, high-energy pace.",
                        storyVictory="Roppongi's elite toast your victory. Ren concedes the district, clearing the way to Akasaka." },
                    new RivalLeagueData { id="r7",  leagueTitle="Lv.7 · Akasaka Executive Row",  tier="Platinum", clubName="Club Imperial",  bossName="Saeki",   specialty=AppealTrait.Beauty, skillRequirement=90, targetRevenue=350000,  winBonus=220000, bossUnlockFans=3200,
                        ladderClubs=new[]{ "Club Rosewood", "Club Onyx", "Club Regency", "Club Diplomatic" },
                        storyIntro="Politicians and corporate titans in Akasaka demand razor-sharp banter and impeccable table service. Saeki accepts no amateurs.",
                        storyVictory="Saeki bows to your professionalism. Akasaka falls in line as Aoyama's luxury quarter opens." },
                    new RivalLeagueData { id="r8",  leagueTitle="Lv.8 · Aoyama Designer Quarter",tier="Platinum", clubName="Club Eclipse",   bossName="Ryota",   specialty=AppealTrait.Cute,   skillRequirement=93, targetRevenue=420000,  winBonus=275000, bossUnlockFans=3750,
                        ladderClubs=new[]{ "Club Ivory", "Club Opal", "Club Atelier", "Club Serenade" },
                        storyIntro="Boutique tastemakers and art patrons in Aoyama crave effortless warmth and polished charm from Ryota's Club Eclipse.",
                        storyVictory="Ryota applauds your hostesses' poise. Only the legendary Ginza districts stand between you and the Crown." },
                    new RivalLeagueData { id="r9",  leagueTitle="Lv.9 · Ginza Chuo-Dori",        tier="Diamond",  clubName="Club Orion",     bossName="Daigo",   specialty=AppealTrait.Sexy,   skillRequirement=96, targetRevenue=490000,  winBonus=330000, bossUnlockFans=4350,
                        ladderClubs=new[]{ "Club Aurelia", "Club Diamond", "Club Chateau", "Club Monarch" },
                        storyIntro="The storied heart of Tokyo luxury. Daigo's Club Orion guards the Grand Prix semi-finals with ruthless VIP standards.",
                        storyVictory="Daigo's empire crumbles under your record-breaking night! One final showdown remains at Ginza Sovereign Penthouse." },
                    new RivalLeagueData { id="r10", leagueTitle="Lv.10 · Ginza Penthouse Final", tier="Legend",   clubName="Club Crescent",  bossName="Mizuno",  specialty=AppealTrait.Beauty, skillRequirement=99, targetRevenue=580000,  winBonus=420000, bossUnlockFans=5000,
                        ladderClubs=new[]{ "Club Zenith", "Club Majesty", "Club Crown", "Club Valhalla" },
                        storyIntro="The Grand Prix Final atop Ginza's skyline. Undefeated Mizuno and Club Crescent stand as the ultimate test of your cast.",
                        storyVictory="CHAMPION OF TOKYO! Mizuno crowns your club the undisputed King of Cabaret. Replay any Tokyo region anytime!" }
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
                    new ClubChallenge { id="c4", title="Champagne Master",  description="Activate Lv.2 or Lv.3 Champagne Time", goal=1,      rewardCash=180000 },
                    new ClubChallenge { id="c5", title="Millionaire Club",  description="Earn ¥5,000,000 lifetime",          goal=5000000,  rewardCash=600000 }
                });
            }

            if (regionBusinesses.Count == 0)
            {
                regionBusinesses.AddRange(new[]
                {
                    // r1: Kabukicho Backstreet (Sakura-dori, Central Rd, Golden Gai, Yasukuni-dori)
                    B("b1_1","r1","Tonkotsu Ramen Stall","Ramen Shop","Late-night noodle counter on Sakura-dori feeding bar-hoppers.",22000,28,25,6,0.28f,0.68f),
                    B("b1_2","r1","Shinjuku Midnight Cinema","Movie Theater","Central Rd indie cinema whose late crowds spill onto the street.",38000,40,25,9,0.50f,0.78f),
                    B("b1_3","r1","Golden Alley Yakitori","Izakaya","Smoky charcoal grill tucked inside Golden Gai's tight alleys.",30000,32,25,7,0.74f,0.36f),
                    B("b1_4","r1","24h Kabukicho Corner Mart","Convenience","Yasukuni-dori neon mart handing out club flyers all night.",48000,48,25,11,0.34f,0.20f),
                    // r2: Ikebukuro Arcade (East-Gate Blvd, Green Blvd, Otome Rd)
                    B("b2_1","r2","Pixel Palace Arcade","Game Center","East-Gate Blvd rhythm & fighting game hub.",42000,45,25,9,0.44f,0.66f),
                    B("b2_2","r2","Ikebukuro Crepe Stand","Cafe","Sweet spot in East Ikebukuro drawing couples and solo guests.",36000,38,25,8,0.76f,0.78f),
                    B("b2_3","r2","Otome Manga & Vinyl","Bookstore","Cult-favorite Otome Road shop with loyal evening browsers.",50000,52,25,10,0.78f,0.34f),
                    B("b2_4","r2","Ikebukuro Bowling Lanes","Entertainment","Green Blvd party venue sending thirsty winners down the block.",65000,62,25,13,0.34f,0.36f),
                    // r3: Shibuya Center-Gai (Center-Gai, Cat St, Scramble, Dogenzaka)
                    B("b3_1","r3","Center-Gai Vinyl Bar","Record Shop","Trendsetting DJ lounge in Center-Gai spinning city pop.",68000,65,25,12,0.26f,0.76f),
                    B("b3_2","r3","Cat Street Boutique","Boutique","Fashion label near Cat Street & Miyashita Park.",82000,76,25,15,0.78f,0.76f),
                    B("b3_3","r3","Scramble Rooftop Bistro","Bistro","Date-night spot overlooking Shibuya Scramble Crossing.",95000,88,25,17,0.52f,0.50f),
                    B("b3_4","r3","Dogenzaka Karaoke Tower","Karaoke","10-floor party tower on Dogenzaka Hill.",110000,98,25,20,0.22f,0.34f),
                    // r4: Shinbashi Express Row (SL Square, Underpass Viaduct, Shiodome)
                    B("b4_1","r4","Underpass Standing Sushi","Sushi Bar","Crisp nigiri counter tucked under the JR brick viaduct.",90000,82,25,15,0.48f,0.62f),
                    B("b4_2","r4","SL Square Craft Beer Hall","Gastropub","Bustling salaryman hub right beside Shinbashi SL Square.",115000,96,25,18,0.24f,0.44f),
                    B("b4_3","r4","Sotobori Bespoke Tailor","Tailor","Executive suit shop on Sotobori-dori.",135000,110,25,21,0.28f,0.78f),
                    B("b4_4","r4","Shiodome Jazz Cigar Lounge","Cigar Lounge","Quiet velvet-booth lounge in Shiodome.",160000,125,25,24,0.80f,0.36f),
                    // r5: Ueno Night Market (Ameyoko, Shinobazu Pond, Okachimachi)
                    B("b5_1","r5","Ameyoko Street Ramen","Ramen Shop","Roaring open-air noodle stall in Ameyoko Alley.",130000,110,25,20,0.58f,0.56f),
                    B("b5_2","r5","Shinobazu Pond Tea House","Tea House","Traditional matcha pavilion beside Ueno Park's pond.",155000,128,25,23,0.22f,0.68f),
                    B("b5_3","r5","Okachimachi Gem & Watch","Jeweler","Bustling Kasuga-dori jewelry arcade at Okachimachi.",185000,145,25,26,0.60f,0.24f),
                    B("b5_4","r5","Ueno Grand Cinema","Movie Theater","Evening multiplex on Showa-dori drawing market crowds.",210000,165,25,30,0.82f,0.74f),
                    // r6: Roppongi Night Lounge (Hinokicho Park, Roppongi Crossing, Azabu-dori)
                    B("b6_1","r6","Hinokicho Art Cafe","Gallery Cafe","Upscale cafe beside Hinokicho Park in northern Roppongi.",190000,145,25,26,0.24f,0.76f),
                    B("b6_2","r6","Crossing Champagne Terrace","Wine Bar","Sparkling bar right above Roppongi Crossing.",230000,170,25,30,0.52f,0.50f),
                    B("b6_3","r6","Keyakizaka Designer Salon","Hair Salon","Celebrity styling studio in southwestern Roppongi.",260000,190,25,34,0.26f,0.24f),
                    B("b6_4","r6","Velvet Steak & Teppan","Steakhouse","Wagyu teppanyaki house on Gaien-Higashi-dori.",310000,220,25,38,0.78f,0.30f),
                    // r7: Akasaka Executive Row (Hitotsugi-dori, Akasaka-dori, Kioicho)
                    B("b7_1","r7","Kioicho Kaiseki Dining","Fine Dining","Private tatami dining rooms near Benkeibashi Moat.",260000,185,25,32,0.24f,0.78f),
                    B("b7_2","r7","Sotobori Wine Cellar","Wine Bar","Rare vintage cellar along Sotobori-dori.",310000,210,25,36,0.80f,0.68f),
                    B("b7_3","r7","Hitotsugi Press Bistro","Bistro","Media & broadcast hangout on Hitotsugi-dori.",350000,235,25,40,0.42f,0.48f),
                    B("b7_4","r7","Akasaka Chauffeur Fleet","Valet Service","Black-car service staging along Akasaka-dori.",400000,265,25,45,0.68f,0.24f),
                    // r8: Aoyama Designer Quarter (Omotesando, Aoyama-dori, Kotto-dori)
                    B("b8_1","r8","Omotesando Patisserie","Bakery","Artisanal French pastry boutique on Omotesando Blvd.",320000,215,25,36,0.24f,0.74f),
                    B("b8_2","r8","Aoyama Flagship Atelier","Boutique","Haute-couture showroom at Omotesando Crossing.",380000,250,25,42,0.58f,0.58f),
                    B("b8_3","r8","Kotto-dori Jazz Club","Music Venue","Live jazz supper club off Aoyama Kotto-dori.",430000,280,25,46,0.66f,0.26f),
                    B("b8_4","r8","Minami-Aoyama Florist","Florist","Luxury bouquet studio near Minami-Aoyama Garden.",480000,310,25,52,0.24f,0.28f),
                    // r9: Ginza Chuo-Dori (Chuo-Dori, Harumi-dori, Showa-dori, Miyuki-dori)
                    B("b9_1","r9","Ginza Swiss Watch Salon","Watchmaker","Flagship timepiece boutique on Chuo-Dori.",420000,260,25,45,0.50f,0.74f),
                    B("b9_2","r9","4-Chome Department Store","Department","Historic luxury department store at Ginza 4-chome.",490000,295,25,50,0.50f,0.48f),
                    B("b9_3","r9","Ginza Grand Theater Lounge","Theater","Classic cultural theater lounge off Showa & Harumi-dori.",550000,330,25,56,0.82f,0.48f),
                    B("b9_4","r9","Miyuki-dori Master Sushi","Sushi Bar","20-seat omakase counter on Miyuki-dori.",640000,370,25,62,0.26f,0.24f),
                    // r10: Ginza Penthouse Final (Chuo-Dori, Imperial Moat, Hibiya, Yurakucho)
                    B("b10_1","r10","Ginza Rooftop Sky Lounge","Sky Bar","Panoramic rooftop champagne bar above Chuo-Dori.",560000,310,25,55,0.64f,0.68f),
                    B("b10_2","r10","Marunouchi Art Vault","Gallery","Invitation-only fine art salon near the Imperial Moat.",650000,350,25,62,0.24f,0.80f),
                    B("b10_3","r10","Hibiya Bespoke Jewelers","Jeweler","High-jewelry house overlooking Hibiya Park.",740000,395,25,70,0.22f,0.34f),
                    B("b10_4","r10","Yurakucho Heli-Concierge","Concierge","Ultra-VIP private concierge at Harumi & Chuo-Dori.",850000,450,25,80,0.66f,0.30f),
                });
            }
        }

        private static DistrictBusiness B(string id, string regId, string name, string cat, string desc, int cost, int fans, int aware, int passive, float x, float y) =>
            new DistrictBusiness
            {
                id = id, regionId = regId, businessName = name, category = cat, description = desc,
                partnerCost = cost * 3, fansGain = fans, awarenessGainPct = aware, passiveFansPerShift = passive,
                mapX = x, mapY = y, partnered = false
            };

        public List<DistrictBusiness> GetBusinessesForRegion(string regionId) =>
            regionBusinesses.FindAll(b => b != null && b.regionId == regionId);

        public int GetRegionAwarenessPct(string regionId)
        {
            int sum = 0;
            foreach (var b in regionBusinesses)
                if (b != null && b.regionId == regionId && b.partnered)
                    sum += b.awarenessGainPct;
            return Mathf.Clamp(sum, 0, 100);
        }

        public int GetRegionPassiveFans(string regionId)
        {
            int sum = 0;
            foreach (var b in regionBusinesses)
                if (b != null && b.regionId == regionId && b.partnered)
                    sum += b.passiveFansPerShift;
            return sum;
        }

        public bool PartnerWithBusiness(string businessId)
        {
            var b = regionBusinesses.Find(x => x != null && x.id == businessId);
            if (b == null || b.partnered || clubCash < b.partnerCost) return false;
            clubCash -= b.partnerCost;
            b.partnered = true;
            totalFans += b.fansGain;
            var reg = leagues.Find(l => l != null && l.id == b.regionId);
            if (reg != null) reg.regionFans += b.fansGain;
            SaveGame();
            return true;
        }

        /// <summary>
        /// Customer spawn cadence & max table/floor volume tailored to each Tokyo region + business awareness.
        /// </summary>
        public static void GetRegionCustomerPacing(RivalLeagueData league, int awarenessPct, out float minInterval, out float maxInterval, out int maxTablesBonus)
        {
            string lid = league != null ? league.id : "r1";
            float baseMin, baseMax;
            switch (lid)
            {
                case "r1":  baseMin = 5.4f; baseMax = 7.2f; maxTablesBonus = 0; break; // Kabukicho Backstreet: steady rookie pace
                case "r2":  baseMin = 4.9f; baseMax = 6.5f; maxTablesBonus = 0; break; // Ikebukuro Arcade: brisker evening rush
                case "r3":  baseMin = 4.4f; baseMax = 5.9f; maxTablesBonus = 1; break; // Shibuya Center-Gai: busy trend crowd
                case "r4":  baseMin = 4.2f; baseMax = 5.6f; maxTablesBonus = 1; break; // Shinbashi Express: steady after-work waves
                case "r5":  baseMin = 3.5f; baseMax = 4.8f; maxTablesBonus = 2; break; // Ueno Night Market: high-volume rush!
                case "r6":  baseMin = 3.7f; baseMax = 5.0f; maxTablesBonus = 2; break; // Roppongi Hills: lively VIP flow
                case "r7":  baseMin = 3.6f; baseMax = 4.9f; maxTablesBonus = 2; break; // Akasaka Executive: brisk high-tier pace
                case "r8":  baseMin = 3.3f; baseMax = 4.5f; maxTablesBonus = 2; break; // Aoyama Quarter: upscale steady flow
                case "r9":  baseMin = 2.9f; baseMax = 4.0f; maxTablesBonus = 3; break; // Ginza Chuo-Dori: intense luxury rush
                case "r10": baseMin = 2.5f; baseMax = 3.5f; maxTablesBonus = 3; break; // Ginza Penthouse: nonstop Grand Prix rush
                default:    baseMin = 4.5f; baseMax = 6.2f; maxTablesBonus = 0; break;
            }
            // Business awareness (0..100%) speeds up customer arrival cadence up to 22%
            float awareMul = 1f - Mathf.Clamp01(awarenessPct / 100f) * 0.22f;
            minInterval = Mathf.Max(1.8f, baseMin * awareMul);
            maxInterval = Mathf.Max(minInterval + 0.6f, baseMax * awareMul);
        }

        /// <summary>
        /// Rolls customer wealth tier per Tokyo region across 5 tiers (Poor -> Average -> Wealthy -> MegaRich -> VIP).
        /// VIPs appear from Lv.6+ (4% rare) up to Lv.10 (30%).
        /// </summary>
        public static CustomerTier RollRegionCustomerTier(RivalLeagueData league, int awarenessPct)
        {
            string lid = league != null ? league.id : "r1";
            float pPoor, pAvg, pWealthy, pMega;
            switch (lid)
            {
                case "r1":  pPoor = 0.85f; pAvg = 0.15f; pWealthy = 0.00f; pMega = 0.00f; break;
                case "r2":  pPoor = 0.65f; pAvg = 0.35f; pWealthy = 0.00f; pMega = 0.00f; break;
                case "r3":  pPoor = 0.45f; pAvg = 0.50f; pWealthy = 0.05f; pMega = 0.00f; break;
                case "r4":  pPoor = 0.25f; pAvg = 0.60f; pWealthy = 0.15f; pMega = 0.00f; break;
                case "r5":  pPoor = 0.10f; pAvg = 0.58f; pWealthy = 0.28f; pMega = 0.04f; break;
                case "r6":  pPoor = 0.05f; pAvg = 0.41f; pWealthy = 0.40f; pMega = 0.10f; break; // 4% VIP
                case "r7":  pPoor = 0.00f; pAvg = 0.20f; pWealthy = 0.50f; pMega = 0.20f; break; // 10% VIP
                case "r8":  pPoor = 0.00f; pAvg = 0.10f; pWealthy = 0.44f; pMega = 0.30f; break; // 16% VIP
                case "r9":  pPoor = 0.00f; pAvg = 0.00f; pWealthy = 0.36f; pMega = 0.40f; break; // 24% VIP
                case "r10": pPoor = 0.00f; pAvg = 0.00f; pWealthy = 0.20f; pMega = 0.50f; break; // 30% VIP
                default:    pPoor = 0.50f; pAvg = 0.40f; pWealthy = 0.10f; pMega = 0.00f; break;
            }
            float awareShift = Mathf.Clamp01(awarenessPct / 100f) * 0.06f;
            float r = Mathf.Clamp01(UnityEngine.Random.value + awareShift);
            if (r < pPoor) return CustomerTier.Poor;
            if (r < pPoor + pAvg) return CustomerTier.Average;
            if (r < pPoor + pAvg + pWealthy) return CustomerTier.Wealthy;
            if (r < pPoor + pAvg + pWealthy + pMega) return CustomerTier.MegaRich;
            return CustomerTier.VIP;
        }

        public int GetUpgradeLevel(string id) => clubUpgrades.Find(u => u.id == id)?.level ?? 0;

        public bool IsDistrictUnlocked(int index)
        {
            if (leagues == null || index < 0 || index >= leagues.Count) return false;
            return index == 0 || leagues[index - 1].defeated;
        }

        public bool IsDistrictUnlocked(string leagueId)
        {
            if (leagues == null) return false;
            int idx = leagues.FindIndex(l => l != null && l.id == leagueId);
            return IsDistrictUnlocked(idx);
        }

        /// <summary>Returns the currently selected unlocked Tokyo region (defaults to highest unlocked frontier).</summary>
        public RivalLeagueData GetSelectedDistrictLeague()
        {
            if (leagues == null || leagues.Count == 0) return null;
            if (!string.IsNullOrEmpty(selectedDistrictId) && IsDistrictUnlocked(selectedDistrictId))
            {
                var sel = leagues.Find(l => l != null && l.id == selectedDistrictId);
                if (sel != null) return sel;
            }
            return GetCurrentDistrictLeague();
        }

        public bool SelectDistrict(string leagueId)
        {
            if (!IsDistrictUnlocked(leagueId)) return false;
            selectedDistrictId = leagueId;
            CheckAndPostBossReadyNews();
            SaveGame();
            return true;
        }

        public void AdvanceAfterBossVictory(RivalLeagueData defeatedLeague)
        {
            if (leagues == null || defeatedLeague == null) return;
            if (clubNews != null)
                clubNews.RemoveAll(n => n != null && n.id == $"boss_ready_{defeatedLeague.id}");
            int idx = leagues.FindIndex(l => l != null && l.id == defeatedLeague.id);
            if (idx >= 0 && idx + 1 < leagues.Count && IsDistrictUnlocked(idx + 1))
            {
                var nextReg = leagues[idx + 1];
                selectedDistrictId = nextReg.id;
                int nextLevel = idx + 2;
                AddNews($"unlock_{nextReg.id}", "LEVEL",
                    $"Lv.{nextLevel} Unlocked: {nextReg.leagueTitle}",
                    $"Defeated {defeatedLeague.clubName}! {nextReg.clubName} awaits in {nextReg.leagueTitle}.");
                AddNews($"mkt_unlock_{nextReg.id}", "MARKETING",
                    $"New Marketing Opportunities in {nextReg.leagueTitle}!",
                    $"Promote in {nextReg.leagueTitle} (TOKYO REGIONS) to boost fans toward {nextReg.clubName}.");
                if (nextLevel == 2)
                {
                    AddNews("expand_6_booths", "CLUB UPGRADE",
                        "Full 6-Booth Capacity Unlocked!",
                        "All 6 booths can now seat guests simultaneously!");
                }
                else if (nextLevel == 7)
                {
                    AddNews("expand_8_booths", "CLUB UPGRADE",
                        "Upgraded to a New Club Location!",
                        "You have upgraded to a new 8-booth club location!");
                }

                string[] headlinerNames = { "Sakura", "Hinata", "Reiko", "Koharu", "Chika", "Kanae", "Mirai" };
                if (idx >= 0 && idx < headlinerNames.Length)
                {
                    string hlName = headlinerNames[idx];
                    AddNews($"headliner_lv{nextLevel}", "HEADLINER",
                        $"New Headliner Joined: {hlName}!",
                        $"{hlName} joined your cast after defeating {defeatedLeague.clubName}! Check FLOOR LINEUP.");
                }

                var newRecruits = RecruitRosterCatalog.AllRecruits.FindAll(r => r != null && r.requiredRegionLevel == nextLevel);
                if (newRecruits.Count > 0)
                {
                    var names = string.Join(", ", newRecruits.ConvertAll(r => r.displayName));
                    AddNews($"recruit_lv{nextLevel}", "RECRUIT",
                        $"{newRecruits.Count} New Hostesses Ready to Scout!",
                        $"Visit SCOUT & HIRE to recruit: {names}.");
                }
                if (nextLevel == 3)
                {
                    AddNews("stock_guide_lv3", "STOCK",
                        "Wealthy Guests Arriving — Stock the Bar!",
                        "Unlock Junmai Sake, Vintage Wine, or Clove Cigars in UPGRADES & DECOR so Wealthy guests spawn.");
                }
                else if (nextLevel == 5 || nextLevel == 6)
                {
                    AddNews($"stock_guide_lv{nextLevel}", "STOCK",
                        nextLevel == 6 ? "VIP Tycoons Incoming — Top-Shelf Required!" : "Mega-Rich Guests Incoming — Top-Shelf Required!",
                        "Stock Gold Tequila, Dom Champagne & Cuban Cigars in BAR & CIGARS (¥) or VIPs won't show up!");
                }
            }
            else if (idx == leagues.Count - 1)
            {
                AddNews("champ_grand_prix", "HEADLINER",
                    "Tokyo Grand Prix Champion!",
                    $"You conquered {defeatedLeague.clubName} and claimed #1 across all 10 Tokyo districts!");
            }
        }

        public void AddNews(string id, string tag, string title, string detail)
        {
            if (clubNews == null) clubNews = new List<ClubNewsItem>();
            if (!string.IsNullOrEmpty(id) && clubNews.Exists(n => n != null && n.id == id))
                return;

            clubNews.Insert(0, new ClubNewsItem
            {
                id = id ?? "",
                tag = string.IsNullOrEmpty(tag) ? "CLUB" : tag.ToUpperInvariant(),
                title = title ?? "",
                detail = detail ?? "",
                read = false
            });

            if (clubNews.Count > 24)
                clubNews.RemoveRange(24, clubNews.Count - 24);
        }

        public int GetUnreadNewsCount()
        {
            if (clubNews == null) return 0;
            int count = 0;
            foreach (var n in clubNews)
                if (n != null && !n.read) count++;
            return count;
        }

        public void MarkAllNewsRead()
        {
            if (clubNews == null) return;
            bool changed = false;
            foreach (var n in clubNews)
            {
                if (n != null && !n.read) { n.read = true; changed = true; }
            }
            if (changed) SaveGame();
        }

        public void EnsureStarterRecruits()
        {
            if (shiftsCompleted > 0 || recruitedHostessIds.Count > 0) return;
            var all = RecruitRosterCatalog.AllRecruits;
            for (int i = 0; i < 4 && i < all.Count; i++)
            {
                if (all[i] != null && !recruitedHostessIds.Contains(all[i].id))
                    recruitedHostessIds.Add(all[i].id);
            }
        }

        public void EnsureStarterNews()
        {
            if (clubNews == null) clubNews = new List<ClubNewsItem>();
            if (clubNews.Count > 0) return;

            int lv1Goal = (leagues != null && leagues.Count > 0 && leagues[0] != null) ? leagues[0].bossUnlockFans : 380;
            AddNews("starter_lv1", "LEVEL",
                "Lv.1 · Kabukicho Backstreet Open",
                $"Build fans to Rank #2 ({lv1Goal} fans) to challenge Club Ember.");
            int lv1Available = RecruitRosterCatalog.AllRecruits.FindAll(r => r != null && r.requiredRegionLevel == 1 && !recruitedHostessIds.Contains(r.id)).Count;
            if (lv1Available > 0)
            {
                AddNews("recruit_lv1", "RECRUIT",
                    $"{lv1Available} Hostesses Available for Recruit",
                    "Check SCOUT & HIRE to recruit new talent for your lineup.");
            }
            AddNews("mkt_lv1", "MARKETING",
                "New Marketing Opportunities Available!",
                "Promote in your active Tokyo region (TOKYO REGIONS) to boost fan growth & guest traffic.");
        }

        /// <summary>Posts or clears [STOCK] alerts for any unlocked bar/smoke item running low (<= 2).</summary>
        public void CheckLowStockNews()
        {
            if (clubNews == null) clubNews = new List<ClubNewsItem>();
            clubNews.RemoveAll(n => n != null && n.id == "low_stock_bar");
            if (inventory == null) return;

            var lowItems = new List<string>();
            for (int i = 0; i < inventory.Count; i++)
            {
                var it = inventory[i];
                if (it != null && it.unlocked && it.stock <= 2)
                    lowItems.Add($"{it.itemName} ({it.stock})");
            }
            if (lowItems.Count > 0)
            {
                string joined = string.Join(", ", lowItems);
                AddNews("low_stock_bar", "STOCK",
                    "Low Bar & Smoke Stock!",
                    $"Running low/out: {joined}. Restock in BAR & CIGARS (¥) before opening!");
            }
        }

        /// <summary>Fan thresholds for the 4 regional ladder clubs (#5, #4, #3, #2); reaching #2 unlocks #1 Boss.</summary>
        public static int[] GetDistrictLadderThresholds(RivalLeagueData league)
        {
            int goal = league != null && league.bossUnlockFans > 0 ? league.bossUnlockFans : 100;
            return new[]
            {
                Mathf.RoundToInt(goal * 0.20f), // Pass #5 -> Rank #5
                Mathf.RoundToInt(goal * 0.45f), // Pass #4 -> Rank #4
                Mathf.RoundToInt(goal * 0.72f), // Pass #3 -> Rank #3
                goal                            // Pass #2 -> Rank #2 (Boss Unlocked!)
            };
        }

        public static int GetDistrictRank(RivalLeagueData league)
        {
            if (league == null) return 6;
            if (league.defeated) return 1;
            int[] thr = GetDistrictLadderThresholds(league);
            if (league.regionFans >= thr[3]) return 2;
            if (league.regionFans >= thr[2]) return 3;
            if (league.regionFans >= thr[1]) return 4;
            if (league.regionFans >= thr[0]) return 5;
            return 6;
        }

        public static bool CanChallengeBoss(RivalLeagueData league) =>
            league != null && !league.defeated && GetDistrictRank(league) <= 2;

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
            public int clubCash, diamonds, totalFans, shiftsCompleted, endlessWins, bestShiftRecord;
            public string selectedDistrictId, activeThemeId;
            public List<InventoryItem> inventory;
            public List<ClubUpgradeItem> clubUpgrades;
            public List<MarketingCampaign> marketing;
            public List<DistrictPartnership> districts;
            public List<RivalLeagueData> leagues;
            public List<DistrictBusiness> regionBusinesses;
            public List<ClubChallenge> challenges;
            public List<string> recruitedHostessIds;
            public List<ClubNewsItem> clubNews;
            public List<string> ownedThemeIds;
            public List<string> ownedCenterpieceIds;
            public List<string> activeCenterpieceIds;
            public List<string> activeLineupIds;
            public bool hasCustomLineup;
            public List<HostessSaveState> hostessStates;
            public List<AccessoryStockEntry> ownedAccessories;
        }

        private static string SaveFilePath => System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json");
        private static string BackupFilePath => System.IO.Path.Combine(Application.persistentDataPath, "cabaret_save.json.bak");

        public static string ReadSaveSummary()
        {
            string json = null;
            try
            {
                if (System.IO.File.Exists(SaveFilePath))
                    json = System.IO.File.ReadAllText(SaveFilePath);
                else if (System.IO.File.Exists(BackupFilePath))
                    json = System.IO.File.ReadAllText(BackupFilePath);
            }
            catch { }
            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(SaveKey))
                json = PlayerPrefs.GetString(SaveKey);
            if (string.IsNullOrEmpty(json)) return "";
            var blob = JsonUtility.FromJson<SaveBlob>(json);
            if (blob == null) return "";
            string regLabel = "Lv.1";
            if (blob.leagues != null && !string.IsNullOrEmpty(blob.selectedDistrictId))
            {
                int idx = blob.leagues.FindIndex(l => l != null && l.id == blob.selectedDistrictId);
                if (idx >= 0) regLabel = $"Lv.{idx + 1}";
            }
            string shiftLabel = blob.shiftsCompleted == 1 ? "1 Shift" : $"{blob.shiftsCompleted} Shifts";
            return $"{regLabel} · ¥{blob.clubCash:N0} · {blob.totalFans:N0} Fans · {shiftLabel}";
        }

        public void SaveGame()
        {
            var blob = new SaveBlob
            {
                clubCash = clubCash,
                diamonds = diamonds,
                totalFans = totalFans,
                shiftsCompleted = shiftsCompleted,
                endlessWins = endlessWins,
                bestShiftRecord = bestShiftRecord,
                selectedDistrictId = selectedDistrictId,
                activeThemeId = activeThemeId,
                inventory = inventory,
                clubUpgrades = clubUpgrades,
                marketing = marketing,
                districts = districts,
                leagues = leagues,
                regionBusinesses = regionBusinesses,
                challenges = challenges,
                recruitedHostessIds = recruitedHostessIds,
                clubNews = clubNews,
                ownedThemeIds = ownedThemeIds,
                ownedCenterpieceIds = ownedCenterpieceIds,
                activeCenterpieceIds = activeCenterpieceIds,
                activeLineupIds = activeLineupIds,
                hasCustomLineup = hasCustomLineup,
                hostessStates = hostessStates,
                ownedAccessories = ownedAccessories
            };
            string json = JsonUtility.ToJson(blob, prettyPrint: false);
            try
            {
                if (System.IO.File.Exists(SaveFilePath))
                    System.IO.File.Copy(SaveFilePath, BackupFilePath, overwrite: true);
                System.IO.File.WriteAllText(SaveFilePath, json);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] JSON file write failed: {e.Message}"); }
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
            OnGameSaved?.Invoke();
        }

        public void LoadGame()
        {
            string json = null;
            try
            {
                if (System.IO.File.Exists(SaveFilePath))
                    json = System.IO.File.ReadAllText(SaveFilePath);
                else if (System.IO.File.Exists(BackupFilePath))
                    json = System.IO.File.ReadAllText(BackupFilePath);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] JSON file read failed, falling back to PlayerPrefs: {e.Message}"); }

            if (string.IsNullOrEmpty(json) && PlayerPrefs.HasKey(SaveKey))
                json = PlayerPrefs.GetString(SaveKey);
            if (string.IsNullOrEmpty(json)) return;

            var blob = JsonUtility.FromJson<SaveBlob>(json);
            if (blob == null) return;
            clubCash = blob.clubCash;
            diamonds = blob.diamonds;
            totalFans = blob.totalFans;
            shiftsCompleted = blob.shiftsCompleted;
            endlessWins = blob.endlessWins;
            bestShiftRecord = blob.bestShiftRecord;
            if (!string.IsNullOrEmpty(blob.selectedDistrictId)) selectedDistrictId = blob.selectedDistrictId;
            if (!string.IsNullOrEmpty(blob.activeThemeId)) activeThemeId = blob.activeThemeId;
            if (blob.inventory?.Count > 0) inventory = blob.inventory;
            inventory.RemoveAll(i => i == null || i.id == "beer" || i.id == "cigs");
            if (blob.clubUpgrades?.Count > 0) clubUpgrades = blob.clubUpgrades;
            if (blob.marketing?.Count > 0) marketing = blob.marketing;
            if (blob.districts?.Count > 0) districts = blob.districts;
            if (blob.leagues?.Count > 0) leagues = blob.leagues;
            if (blob.regionBusinesses?.Count > 0) regionBusinesses = blob.regionBusinesses;
            if (blob.challenges?.Count > 0) challenges = blob.challenges;
            if (blob.recruitedHostessIds != null) recruitedHostessIds = blob.recruitedHostessIds;
            if (blob.clubNews != null) clubNews = blob.clubNews;
            if (blob.ownedThemeIds?.Count > 0) ownedThemeIds = blob.ownedThemeIds;
            if (blob.ownedCenterpieceIds != null) ownedCenterpieceIds = blob.ownedCenterpieceIds;
            if (blob.activeCenterpieceIds != null) activeCenterpieceIds = blob.activeCenterpieceIds;
            activeLineupIds = blob.activeLineupIds ?? new List<string>();
            hasCustomLineup = blob.hasCustomLineup;
            hostessStates = blob.hostessStates ?? new List<HostessSaveState>();
            ownedAccessories = blob.ownedAccessories ?? new List<AccessoryStockEntry>();
        }

        public void ResetAllProgress()
        {
            try
            {
                if (System.IO.File.Exists(SaveFilePath)) System.IO.File.Delete(SaveFilePath);
                if (System.IO.File.Exists(BackupFilePath)) System.IO.File.Delete(BackupFilePath);
            }
            catch (Exception e) { Debug.LogWarning($"[Save] Delete failed: {e.Message}"); }

            // Preserve audio/FPS/paid-unlock settings while wiping campaign & hostess progress
            float music = PlayerPrefs.GetFloat("KOC_MusicVol", 0.75f);
            float sfx = PlayerPrefs.GetFloat("KOC_SfxVol", 0.85f);
            int fps = PlayerPrefs.GetInt("KOC_FpsCap", 60);
            int paid = PlayerPrefs.GetInt("Cabaret_PaidUnlocked", 0);
            PlayerPrefs.DeleteAll();
            PlayerPrefs.SetFloat("KOC_MusicVol", music);
            PlayerPrefs.SetFloat("KOC_SfxVol", sfx);
            PlayerPrefs.SetInt("KOC_FpsCap", fps);
            if (paid != 0) PlayerPrefs.SetInt("Cabaret_PaidUnlocked", paid);
            PlayerPrefs.Save();

            clubCash = 0; diamonds = 0; totalFans = 0; shiftsCompleted = 0; endlessWins = 0; bestShiftRecord = 0;
            selectedDistrictId = "r1";
            activeThemeId = "theme_classic";
            ownedThemeIds = new List<string> { "theme_classic" };
            ownedCenterpieceIds.Clear(); activeCenterpieceIds.Clear();
            inventory.Clear(); clubUpgrades.Clear(); marketing.Clear(); districts.Clear();
            leagues.Clear(); regionBusinesses.Clear(); challenges.Clear(); vipRegulars.Clear();
            recruitedHostessIds.Clear(); clubNews.Clear();
            activeLineupIds.Clear(); hasCustomLineup = false; hostessStates.Clear();
            InitializeDefaults();
            EnsureStarterRecruits();
            EnsureStarterNews();
            CheckLowStockNews();
            SaveGame();

            var gm = ClubSceneServices.Get<ClubGameManager>(true);
            if (gm != null)
            {
                gm.roster.Clear();
                gm.activeLineupIds.Clear();
                gm.SyncRecruitedHostessesFromProgression();
                gm.SaveActiveLineupToPrefs();
            }
        }

        public HostessSaveState FindHostessState(string id)
        {
            if (string.IsNullOrEmpty(id) || hostessStates == null) return null;
            for (int i = 0; i < hostessStates.Count; i++)
                if (hostessStates[i] != null && hostessStates[i].id == id) return hostessStates[i];
            return null;
        }

        public void SaveHostessState(HostessData h, int? fatigueOverride = null)
        {
            if (h == null || string.IsNullOrEmpty(h.id)) return;
            if (hostessStates == null) hostessStates = new List<HostessSaveState>();
            var st = FindHostessState(h.id);
            if (st == null)
            {
                st = new HostessSaveState { id = h.id, fatigue = PlayerPrefs.GetInt($"KOC_Fatigue_{h.id}", 0) };
                hostessStates.Add(st);
            }
            st.level = h.level;
            st.xp = h.xp;
            st.currentStamina = h.currentStamina;
            if (fatigueOverride.HasValue) st.fatigue = fatigueOverride.Value;
            if (h.stats != null)
            {
                st.talk = h.stats.talk;
                st.party = h.stats.party;
                st.love = h.stats.love;
                st.skill = h.stats.skill;
            }
            st.equippedGlassesId  = h.equippedGlassesId ?? "";
            st.equippedNecklaceId = h.equippedNecklaceId ?? "";
            st.equippedTiaraId    = h.equippedTiaraId ?? "";
            st.equippedHairpinId  = h.equippedHairpinId ?? "";
            st.equippedEarringsId = h.equippedEarringsId ?? "";
            st.equippedDressId    = h.equippedDressId ?? "";
            st.equippedMakeupId   = h.equippedMakeupId ?? "";
            st.equippedHairId     = h.equippedHairId ?? "";
        }

        public void LoadHostessState(HostessData h)
        {
            if (h == null || string.IsNullOrEmpty(h.id)) return;
            var st = FindHostessState(h.id);
            if (st == null)
            {
                h.LoadProgressFromPrefs();
                return;
            }
            h.level = Mathf.Clamp(st.level, 1, h.MaxLevel);
            h.maxStamina = Mathf.Max(h.maxStamina, 100f + (h.level - 1) * 4f);
            h.xp = Mathf.Max(0, st.xp);
            h.currentStamina = Mathf.Clamp(st.currentStamina, 0f, h.maxStamina);
            if (h.stats != null)
            {
                h.stats.talk = st.talk;
                h.stats.party = st.party;
                h.stats.love = st.love;
                h.stats.skill = st.skill;
            }
            h.equippedGlassesId  = st.equippedGlassesId ?? "";
            h.equippedNecklaceId = st.equippedNecklaceId ?? "";
            h.equippedTiaraId    = st.equippedTiaraId ?? "";
            h.equippedHairpinId  = st.equippedHairpinId ?? "";
            h.equippedEarringsId = st.equippedEarringsId ?? "";
            h.equippedDressId    = st.equippedDressId ?? "";
            h.equippedMakeupId   = st.equippedMakeupId ?? "";
            h.equippedHairId     = st.equippedHairId ?? "";
        }

        public int GetAccessoryOwnedCount(string accessoryId)
        {
            if (string.IsNullOrEmpty(accessoryId) || ownedAccessories == null) return 0;
            for (int i = 0; i < ownedAccessories.Count; i++)
            {
                if (ownedAccessories[i] != null && ownedAccessories[i].id == accessoryId)
                    return Mathf.Max(0, ownedAccessories[i].count);
            }
            return 0;
        }

        public bool BuyAccessory(string accessoryId, int yenCost)
        {
            if (string.IsNullOrEmpty(accessoryId) || yenCost < 0 || clubCash < yenCost) return false;
            clubCash -= yenCost;
            if (ownedAccessories == null) ownedAccessories = new List<AccessoryStockEntry>();
            AccessoryStockEntry entry = null;
            for (int i = 0; i < ownedAccessories.Count; i++)
            {
                if (ownedAccessories[i] != null && ownedAccessories[i].id == accessoryId) { entry = ownedAccessories[i]; break; }
            }
            if (entry == null)
            {
                entry = new AccessoryStockEntry { id = accessoryId, count = 0 };
                ownedAccessories.Add(entry);
            }
            entry.count++;
            SaveGame();
            return true;
        }

        public int GetAccessoryInUseCount(string accessoryId, AccessorySlot slot, IEnumerable<HostessData> roster, out string firstHolderName)
        {
            firstHolderName = null;
            if (string.IsNullOrEmpty(accessoryId) || roster == null) return 0;
            int count = 0;
            foreach (var h in roster)
            {
                if (h == null || !h.IsHeadliner) continue;
                if (h.GetEquippedAccessoryId(slot) == accessoryId)
                {
                    count++;
                    if (firstHolderName == null)
                        firstHolderName = h.displayName;
                }
            }
            return count;
        }

        public int GetHostessFatigue(string id)
        {
            var st = FindHostessState(id);
            return st != null ? st.fatigue : PlayerPrefs.GetInt($"KOC_Fatigue_{id}", 0);
        }

        public void SetHostessFatigue(string id, int fatigue)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (hostessStates == null) hostessStates = new List<HostessSaveState>();
            var st = FindHostessState(id);
            if (st == null)
            {
                st = new HostessSaveState { id = id, level = 1, currentStamina = 100f };
                hostessStates.Add(st);
            }
            st.fatigue = fatigue;
        }

        public int GetUpgradeCost(ClubUpgradeItem u) =>
            u != null ? u.baseCost + u.level * 5 : 0;

        public bool UpgradeClubWithDiamonds(string upgradeId)
        {
            var u = clubUpgrades != null ? clubUpgrades.Find(x => x != null && x.id == upgradeId) : null;
            if (u == null || u.level >= u.maxLevel) return false;
            int cost = GetUpgradeCost(u);
            if (diamonds < cost) return false;
            diamonds -= cost;
            u.level++;
            SaveGame();
            return true;
        }

        public bool BuyOrEquipTheme(string themeId, int diamondCost)
        {
            if (string.IsNullOrEmpty(themeId)) return false;
            if (!ownedThemeIds.Contains(themeId))
            {
                if (diamonds < diamondCost) return false;
                diamonds -= diamondCost;
                ownedThemeIds.Add(themeId);
            }
            activeThemeId = themeId;
            SaveGame();
            return true;
        }

        public bool BuyOrToggleCenterpiece(string cpId, int yenCost)
        {
            if (string.IsNullOrEmpty(cpId)) return false;
            if (!ownedCenterpieceIds.Contains(cpId))
            {
                if (clubCash < yenCost) return false;
                clubCash -= yenCost;
                ownedCenterpieceIds.Add(cpId);
                if (!activeCenterpieceIds.Contains(cpId))
                    activeCenterpieceIds.Add(cpId);
            }
            else
            {
                if (activeCenterpieceIds.Contains(cpId)) activeCenterpieceIds.Remove(cpId);
                else activeCenterpieceIds.Add(cpId);
            }
            SaveGame();
            return true;
        }

        public bool BuyOrToggleCenterpieceWithDiamonds(string cpId, int diamondCost)
        {
            if (string.IsNullOrEmpty(cpId)) return false;
            if (!ownedCenterpieceIds.Contains(cpId))
            {
                if (diamonds < diamondCost) return false;
                diamonds -= diamondCost;
                ownedCenterpieceIds.Add(cpId);
                if (!activeCenterpieceIds.Contains(cpId))
                    activeCenterpieceIds.Add(cpId);
            }
            else
            {
                if (activeCenterpieceIds.Contains(cpId)) activeCenterpieceIds.Remove(cpId);
                else activeCenterpieceIds.Add(cpId);
            }
            SaveGame();
            return true;
        }

        // Bar & Cigar Inventory Helpers (gates Wealthy / MegaRich / VIP guests + slight spawn boost)
        public bool HasWealthyBarStock() =>
            HasAnyStock("sake", "wine", "clove", "tequila", "champagne", "cuban");

        public bool HasTopShelfBarStock() =>
            HasAnyStock("tequila", "champagne", "cuban");

        public int CountDistinctHighTierStock()
        {
            int c = 0;
            foreach (var id in new[] { "sake", "wine", "clove", "tequila", "champagne", "cuban" })
                if (HasAnyStock(id)) c++;
            return c;
        }

        private bool HasAnyStock(params string[] ids)
        {
            if (inventory == null) return false;
            foreach (var item in inventory)
            {
                if (item == null || !item.unlocked || item.stock <= 0) continue;
                foreach (var id in ids)
                    if (item.id == id) return true;
            }
            return false;
        }

        public bool UnlockInventoryItem(string id)
        {
            var item = inventory?.Find(x => x != null && x.id == id);
            if (item == null || item.unlocked || clubCash < item.unlockCost) return false;
            clubCash -= item.unlockCost;
            item.unlocked = true;
            item.stock += 5; // Includes initial 5-unit stock on unlock
            ClearStockNewsFor(id);
            SaveGame();
            return true;
        }

        public bool RestockInventoryItem(string id, int qty = 5)
        {
            var item = inventory?.Find(x => x != null && x.id == id);
            if (item == null || !item.unlocked || item.stock >= 99) return false;
            int actualQty = Mathf.Min(qty, 99 - item.stock);
            int cost = item.unitCost * actualQty;
            if (clubCash < cost) return false;
            clubCash -= cost;
            item.stock = Mathf.Min(99, item.stock + actualQty);
            ClearStockNewsFor(id);
            SaveGame();
            return true;
        }

        public bool RestockWithDiamonds(string id, int diamondCost = 5, int qty = 5)
        {
            var item = inventory?.Find(x => x != null && x.id == id);
            if (item == null || !item.unlocked || item.stock >= 99) return false;
            if (diamonds < diamondCost) return false;
            int actualQty = Mathf.Min(qty, 99 - item.stock);
            if (actualQty <= 0) return false;
            diamonds -= diamondCost;
            item.stock = Mathf.Min(99, item.stock + actualQty);
            ClearStockNewsFor(id);
            SaveGame();
            return true;
        }

        public static bool IsExpensiveBarItem(string id)
        {
            return id == "sake" || id == "wine" || id == "clove"
                || id == "tequila" || id == "champagne" || id == "cuban";
        }

        private void ClearStockNewsFor(string id)
        {
            if (clubNews == null) return;
            clubNews.RemoveAll(n => n != null && (n.id == $"low_stock_{id}" || n.id == $"out_stock_{id}"));
        }

        public static string[] GetRequiredBarIdsForArchetype(CustomerArchetype arch, CustomerTier tier)
        {
            return arch switch
            {
                CustomerArchetype.CorporateCEO    => new[] { "champagne", "cuban" },
                CustomerArchetype.CabinetMinister => new[] { "sake", "wine", "cuban" },
                CustomerArchetype.MobUnderboss    => new[] { "tequila", "cuban" },
                CustomerArchetype.JewelryMagnate  => new[] { "champagne", "tequila" },
                _ => tier switch
                {
                    CustomerTier.VIP or CustomerTier.MegaRich => new[] { "champagne", "tequila", "cuban" },
                    CustomerTier.Wealthy                      => new[] { "wine", "sake", "clove", "champagne", "tequila", "cuban" },
                    _                                         => Array.Empty<string>()
                }
            };
        }

        public bool HasRequiredStockForArchetype(CustomerArchetype arch, CustomerTier tier)
        {
            if (tier == CustomerTier.Poor || tier == CustomerTier.Average) return true;
            return HasAnyStock(GetRequiredBarIdsForArchetype(arch, tier));
        }

        public bool TryConsumeStockForArchetype(CustomerArchetype arch, CustomerTier tier)
            => TryConsumeStockForArchetype(arch, tier, out _);

        public bool TryConsumeStockForArchetype(CustomerArchetype arch, CustomerTier tier, out InventoryItem depletedItem)
        {
            depletedItem = null;
            string[] preferredIds = GetRequiredBarIdsForArchetype(arch, tier);
            if (inventory == null) return false;
            var candidates = new List<InventoryItem>();
            foreach (var item in inventory)
            {
                if (item == null || !item.unlocked || item.stock <= 0) continue;
                foreach (var pid in preferredIds)
                    if (item.id == pid) { candidates.Add(item); break; }
            }
            if (candidates.Count == 0) return false;
            var chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            chosen.stock = Mathf.Max(0, chosen.stock - 1);
            if (chosen.stock == 0)
                depletedItem = chosen;
            return true;
        }

        public int GetBarMarginForArchetype(CustomerArchetype arch, CustomerTier tier)
        {
            if (inventory == null) return 0;
            string[] ids = GetRequiredBarIdsForArchetype(arch, tier);
            int bestMargin = 0;
            foreach (var item in inventory)
            {
                if (item == null || !item.unlocked || item.stock <= 0) continue;
                foreach (var pid in ids)
                {
                    if (item.id == pid)
                        bestMargin = Mathf.Max(bestMargin, Mathf.Max(0, item.sellPrice - item.unitCost));
                }
            }
            return bestMargin;
        }

        public void ConsumeSessionBarStock()
        {
            if (inventory == null) return;
            foreach (var item in inventory)
            {
                if (item != null && item.unlocked && item.stock > 0)
                    item.stock = Mathf.Max(0, item.stock - 1);
            }
        }

        public void CheckAndPostLowStockNews()
        {
            if (inventory == null) return;
            foreach (var item in inventory)
            {
                if (item == null || !item.unlocked) continue;
                if (item.stock <= 0)
                {
                    AddNews($"out_stock_{item.id}", "STOCK",
                        $"Out of Stock: {item.itemName}!",
                        $"Restock {item.itemName} in UPGRADES & DECOR → BAR & CIGARS (¥) or matching guests won't spawn.");
                }
                else if (item.stock <= 3)
                {
                    AddNews($"low_stock_{item.id}", "STOCK",
                        $"Low Stock: {item.itemName} ({item.stock} left)",
                        $"Restock {item.itemName} in BAR & CIGARS (¥) before your next shift.");
                }
            }
            CheckAndPostBossReadyNews();
        }

        public void CheckAndPostBossReadyNews()
        {
            if (leagues == null) return;
            for (int i = 0; i < leagues.Count; i++)
            {
                var reg = leagues[i];
                if (reg == null || !IsDistrictUnlocked(i) || reg.defeated) continue;
                if (CanChallengeBoss(reg))
                {
                    AddNews($"boss_ready_{reg.id}", "BOSS",
                        $"Boss Battle Ready: {reg.clubName}!",
                        $"Reached Rank #2 in {reg.leagueTitle}. Challenge {reg.bossName} via BOSS BATTLE!");
                }
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugJumpToRegion(int level1Based)
        {
            if (leagues == null || leagues.Count == 0) return;
            int targetIdx = Mathf.Clamp(level1Based - 1, 0, leagues.Count - 1);
            for (int i = 0; i < leagues.Count; i++)
            {
                if (leagues[i] == null) continue;
                leagues[i].defeated = (i < targetIdx);
                if (i == targetIdx)
                    leagues[i].regionFans = Mathf.Max(leagues[i].regionFans, leagues[i].bossUnlockFans);
            }
            selectedDistrictId = leagues[targetIdx].id;
            AddNews($"qa_jump_lv{targetIdx + 1}", "LEVEL",
                $"[QA] Jumped to Lv.{targetIdx + 1}: {leagues[targetIdx].leagueTitle}",
                $"Regions 1–{targetIdx} marked defeated; Rank #2 reached for Boss Battle testing.");
            if (targetIdx >= 6)
            {
                AddNews("expand_8_booths", "CLUB UPGRADE",
                    "Upgraded to a New Club Location!",
                    "You have upgraded to a new 8-booth club location!");
            }
            else if (targetIdx >= 1)
            {
                AddNews("expand_6_booths", "CLUB UPGRADE",
                    "Full 6-Booth Capacity Unlocked!",
                    "All 6 booths can now seat guests simultaneously!");
            }
            SaveGame();
        }
#endif
    }
}
