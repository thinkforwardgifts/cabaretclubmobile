using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public enum AppealTrait
    {
        Sexy,
        Beauty,
        Cute,
        Funny,
        Classy,
        Wild
    }

    public enum ServiceStat
    {
        Talk,
        Party,
        Love,
        Skill
    }

    public enum CustomerTier
    {
        Poor,
        Average,
        Wealthy,
        MegaRich,
        VIP
    }

    public enum CustomerArchetype
    {
        // Poor (0..9)
        Student = 0,
        ConvenienceClerk = 1,
        BikeCourier = 2,
        LineCook = 3,
        FactoryWorker = 4,
        StreetMusician = 5,
        JuniorApprentice = 6,
        Dockhand = 7,
        NightJanitor = 8,
        ArcadeHustler = 9,

        // Average (10..21)
        ConstructionWorker = 10,
        BikerGangMember = 11,
        Businessman = 12,
        AutoMechanic = 13,
        TaxiDriver = 14,
        OffDutyBartender = 15,
        BoxingCoach = 16,
        TalentScout = 17,
        Photographer = 18,
        Firefighter = 19,
        TattooArtist = 20,
        OffDutyBouncer = 21,

        // Wealthy (22..31)
        Politician = 22,
        Doctor = 23,
        DefenseAttorney = 24,
        RealEstateBroker = 25,
        NightclubPromoter = 26,
        RestaurantOwner = 27,
        HighStakesGambler = 28,
        TechFounder = 29,
        AirlinePilot = 30,
        ProWrestler = 31,

        // MegaRich (32..39)
        RichKid = 32,
        CorporateCEO = 33,
        FilmProducer = 34,
        ArtCollector = 35,
        ShippingTycoon = 36,
        CabinetMinister = 37,
        MobUnderboss = 38,
        JewelryMagnate = 39,

        // Expanded Poor (40..54)
        RamenApprentice = 40,
        PachinkoAttendant = 41,
        FishMarketWholesaler = 42,
        IndieMangaAssistant = 43,
        CarWashAttendant = 44,
        StreetFlyerGuy = 45,
        GarbageCollector = 46,
        KaraokeClerk = 47,
        PunkMessenger = 48,
        RivalFlyerKid = 49,
        PaperCarrier = 50,
        ParkingAttendant = 51,
        BuskerDJ = 52,
        DemolitionLaborer = 53,
        BookstoreClerk = 54,

        // Expanded Average (55..69)
        TrainConductor = 55,
        LongHaulTrucker = 56,
        DojoInstructor = 57,
        LocalRadioDJ = 58,
        BoutiqueBarber = 59,
        ArcadeTechnician = 60,
        IzakayaOwner = 61,
        BowlingManager = 62,
        FurnitureMover = 63,
        BettingRegular = 64,
        WeddingVideographer = 65,
        AutoPartsRep = 66,
        JazzSaxophonist = 67,
        Veterinarian = 68,
        AmateurProGamer = 69
    }

    public enum CustomerOutfitStyle { Suit, Workwear, BikerLeather, CasualHoodie, DesignerBlazer }
    public enum CustomerHairStyle   { DefaultShort, Pompadour, Spiky, SlickBack, MessyPart, CrewBuzz }
    public enum CustomerHeadProp    { None, HardHat, Cap, Beanie, Bandana }
    public enum CustomerEyeProp     { None, SquareGlasses, RoundGlasses, DarkShades }
    public enum CustomerChestProp   { None, GoldPin, SilkScarf, NeckTowel }

    public enum HandSignalType
    {
        GuestGlass,
        LadysGlass,
        Ice,
        Ashtray,
        Menu,
        Towel
    }

    [Serializable]
    public class HostessStats
    {
        public int sexy;
        public int beauty;
        public int cute;
        public int funny;
        public int classy = 60;
        public int wild = 60;

        public int talk;
        public int party;
        public int love;
        public int skill;

        public int GetAppeal(AppealTrait trait) => trait switch
        {
            AppealTrait.Sexy => sexy,
            AppealTrait.Beauty => beauty,
            AppealTrait.Cute => cute,
            AppealTrait.Funny => funny,
            AppealTrait.Classy => classy,
            AppealTrait.Wild => wild,
            _ => 0
        };
    }

    [Serializable]
    public class HostessData
    {
        public string id;
        public string displayName;
        public string japaneseName;
        public string archetype;
        public string bio;
        public int level = 1;
        public int xp = 0;
        public float maxStamina = 100f;
        public float currentStamina = 100f;
        public int hourlyWage = 1500;
        public int maxStatCap = 100; // Platinum = 100; Non-Platinum recruits cap lower (Bronze 56..66, Silver 68..76, Gold 78..86)
        public HostessStats stats = new HostessStats();

        // Per-hostess Styling Suite unlocks & 3 equipped slots (Dress, Jewelry/Hair, Perfume/Accent)
        public List<string> unlockedStylingIds = new List<string>();
        public string equippedDressId = "";
        public string equippedJewelryId = "";
        public string equippedPerfumeId = "";

        // Headliner 5-Slot Dressing Room Accessories
        public string equippedGlassesId = "";
        public string equippedNecklaceId = "";
        public string equippedTiaraId = "";
        public string equippedHairpinId = "";
        public string equippedEarringsId = "";
        public string equippedMakeupId = "";
        public string equippedHairId = "";

        public string GetEquippedAccessoryId(AccessorySlot slot) => slot switch
        {
            AccessorySlot.Glasses    => equippedGlassesId,
            AccessorySlot.Necklace   => equippedNecklaceId,
            AccessorySlot.TiaraCrown => equippedTiaraId,
            AccessorySlot.Hairpin    => equippedHairpinId,
            AccessorySlot.Earrings   => equippedEarringsId,
            AccessorySlot.Dress      => equippedDressId,
            AccessorySlot.Makeup     => equippedMakeupId,
            AccessorySlot.HairStyle  => equippedHairId,
            _                        => ""
        };

        public void SetEquippedAccessoryId(AccessorySlot slot, string accessoryId)
        {
            string val = accessoryId ?? "";
            switch (slot)
            {
                case AccessorySlot.Glasses:    equippedGlassesId  = val; break;
                case AccessorySlot.Necklace:   equippedNecklaceId = val; break;
                case AccessorySlot.TiaraCrown: equippedTiaraId    = val; break;
                case AccessorySlot.Hairpin:    equippedHairpinId  = val; break;
                case AccessorySlot.Earrings:   equippedEarringsId = val; break;
                case AccessorySlot.Dress:      equippedDressId    = val; break;
                case AccessorySlot.Makeup:     equippedMakeupId   = val; break;
                case AccessorySlot.HairStyle:  equippedHairId     = val; break;
            }
        }

        public List<string> GetEquippedAccessoryIds()
        {
            var list = new List<string>(8);
            if (!string.IsNullOrEmpty(equippedGlassesId))  list.Add(equippedGlassesId);
            if (!string.IsNullOrEmpty(equippedNecklaceId)) list.Add(equippedNecklaceId);
            if (!string.IsNullOrEmpty(equippedTiaraId))    list.Add(equippedTiaraId);
            if (!string.IsNullOrEmpty(equippedHairpinId))  list.Add(equippedHairpinId);
            if (!string.IsNullOrEmpty(equippedEarringsId)) list.Add(equippedEarringsId);
            if (!string.IsNullOrEmpty(equippedDressId))    list.Add(equippedDressId);
            if (!string.IsNullOrEmpty(equippedMakeupId))   list.Add(equippedMakeupId);
            if (!string.IsNullOrEmpty(equippedHairId))     list.Add(equippedHairId);
            return list;
        }

        public int GetAccessoryLookDelta(AppealTrait trait)
        {
            if (!IsHeadliner) return 0;
            int total = 0;
            var ids = GetEquippedAccessoryIds();
            for (int i = 0; i < ids.Count; i++)
            {
                var def = AccessoryCatalog.GetById(ids[i]);
                if (def == null) continue;
                total += trait switch
                {
                    AppealTrait.Sexy   => def.boldDelta,
                    AppealTrait.Beauty => def.elegantDelta,
                    AppealTrait.Cute   => def.sweetDelta,
                    AppealTrait.Funny  => def.playfulDelta,
                    _                  => 0
                };
            }
            return total;
        }

        /// <summary>
        /// Placeholder for Girl Leveling Up (Level 1..30): upgrades Talk / Party / Love / Skill!
        /// Preserves her 1-Good / 2-Mediocre / 1-Bad identity (specialty grows fastest, weakness stays lowest).
        /// </summary>
        public int GetLevelServiceBonus(ServiceStat stat)
        {
            int lvAbove1 = Mathf.Clamp(level - 1, 0, MaxLevel - 1);
            if (lvAbove1 <= 0 || stats == null) return 0;

            int baseVal = stat switch
            {
                ServiceStat.Party => stats.party,
                ServiceStat.Love  => stats.love,
                ServiceStat.Skill => stats.skill,
                _                 => stats.talk
            };
            float growthPerLv = baseVal >= 38 ? 1.95f : baseVal >= 26 ? 1.55f : 1.10f;
            return Mathf.RoundToInt(lvAbove1 * growthPerLv);
        }

        /// <summary>Per-stat cap: Headliners (hos_01..08) cap their top 2 signature stats at 100 and their other 2 at 85.</summary>
        public int GetServiceStatCap(ServiceStat stat)
        {
            int baseCap = Mathf.Clamp(maxStatCap, 1, 100);
            if (stats == null || string.IsNullOrEmpty(id) || !id.StartsWith("hos_"))
                return baseCap;
            int[] vals = { stats.talk, stats.party, stats.love, stats.skill };
            int myVal = stat switch
            {
                ServiceStat.Party => stats.party,
                ServiceStat.Love  => stats.love,
                ServiceStat.Skill => stats.skill,
                _                 => stats.talk
            };
            int higherCount = 0;
            for (int i = 0; i < vals.Length; i++)
                if (vals[i] > myVal) higherCount++;
            return higherCount < 2 ? 100 : 85;
        }

        /// <summary>Effective Service Skill (Base + Level-Up Placeholder Bonus, clamped 0..statCap).</summary>
        public int GetEffectiveServiceStat(ServiceStat stat)
        {
            if (stats == null) return 0;
            int raw = stat switch
            {
                ServiceStat.Party => stats.party,
                ServiceStat.Love  => stats.love,
                ServiceStat.Skill => stats.skill,
                _                 => stats.talk
            };
            int cap = GetServiceStatCap(stat);
            return Mathf.Clamp(raw + GetLevelServiceBonus(stat), 0, cap);
        }

        /// <summary>Effective Look Appeal (Base + Date Option Training + zero-sum Accessory trade-offs; clamped 0..100 / maxStatCap).</summary>
        public int GetEffectiveLookAppeal(AppealTrait trait)
        {
            if (stats == null) return 0;
            int raw = stats.GetAppeal(trait) + GetAccessoryLookDelta(trait) * 3;
            int cap = IsHeadliner ? 100 : Mathf.Clamp(maxStatCap, 1, 100);
            return Mathf.Clamp(raw, 0, cap);
        }

        public bool IsHeadliner => id == "h1" || id == "h2" || id == "h3" || id == "h4"
                                || id == "h5" || id == "h6" || id == "h7" || id == "h8"
                                || id == "hos_01" || id == "hos_02" || id == "hos_03" || id == "hos_04"
                                || id == "hos_05" || id == "hos_06" || id == "hos_07" || id == "hos_08";

        public int MaxLevel => 35;

        /// <summary>Progressive XP curve (Lv.1->35): unlocks Lv.30 Bond Finales by r9 Ginza and caps at Lv.35 for the Penthouse Final & Endless.</summary>
        public int GetXpRequiredForNextLevel()
        {
            int lv = Mathf.Max(0, level - 1);
            return 80 + lv * 20 + lv * lv;
        }

        /// <summary>Shift XP from active table time + sales earned (1.25 XP/s worked + 1 XP per ¥180 sales).</summary>
        public void AddTimeWorkedExperience(float secondsWorked, int shiftSales = 0)
        {
            if ((secondsWorked <= 0f && shiftSales <= 0) || level >= MaxLevel) return;
            xp += Mathf.Max(1, Mathf.RoundToInt(secondsWorked * 1.25f + shiftSales / 180f));
        }

        /// <summary>Converts accumulated shift XP into real Level-Ups (Lv.40 Headliner / Lv.30 Recruit) and upgrades Max HP.</summary>
        public int ApplyXpAndCheckLevelUps()
        {
            int gained = 0;
            int capLv = MaxLevel;
            while (level < capLv)
            {
                int req = GetXpRequiredForNextLevel();
                if (xp < req) break;
                xp -= req;
                level++;
                bool isMilestone = (level % 5) == 0;
                maxStamina = Mathf.Min(220f, maxStamina + (isMilestone ? 6f : 4f));
                if (isMilestone && stats != null)
                {
                    stats.talk  = Mathf.Min(100, stats.talk + 2);
                    stats.party = Mathf.Min(100, stats.party + 2);
                    stats.love  = Mathf.Min(100, stats.love + 2);
                    stats.skill = Mathf.Min(100, stats.skill + 2);
                }
                gained++;
            }
            if (level >= capLv) xp = 0;
            return gained;
        }

        public void SaveProgressToPrefs()
        {
            if (string.IsNullOrEmpty(id)) return;
            PlayerPrefs.SetInt($"KOC_HostessLv_{id}", level);
            PlayerPrefs.SetInt($"KOC_HostessXp_{id}", xp);
            PlayerPrefs.SetFloat($"KOC_HostessStamina_{id}", currentStamina);
            if (stats != null)
            {
                PlayerPrefs.SetInt($"KOC_HostessTalk_{id}", stats.talk);
                PlayerPrefs.SetInt($"KOC_HostessParty_{id}", stats.party);
                PlayerPrefs.SetInt($"KOC_HostessLove_{id}", stats.love);
                PlayerPrefs.SetInt($"KOC_HostessSkill_{id}", stats.skill);
                PlayerPrefs.SetInt($"KOC_HostessSexy_{id}", stats.sexy);
                PlayerPrefs.SetInt($"KOC_HostessBeauty_{id}", stats.beauty);
                PlayerPrefs.SetInt($"KOC_HostessCute_{id}", stats.cute);
                PlayerPrefs.SetInt($"KOC_HostessFunny_{id}", stats.funny);
            }
        }

        public void LoadProgressFromPrefs()
        {
            if (string.IsNullOrEmpty(id)) return;
            if (PlayerPrefs.HasKey($"KOC_HostessLv_{id}"))
            {
                level = Mathf.Clamp(PlayerPrefs.GetInt($"KOC_HostessLv_{id}", level), 1, MaxLevel);
                maxStamina = Mathf.Max(maxStamina, 100f + (level - 1) * 4f);
                xp = Mathf.Max(0, PlayerPrefs.GetInt($"KOC_HostessXp_{id}", 0));
            }
            if (PlayerPrefs.HasKey($"KOC_HostessStamina_{id}"))
                currentStamina = Mathf.Clamp(PlayerPrefs.GetFloat($"KOC_HostessStamina_{id}", maxStamina), 0f, maxStamina);
            if (stats != null)
            {
                if (PlayerPrefs.HasKey($"KOC_HostessTalk_{id}"))   stats.talk   = PlayerPrefs.GetInt($"KOC_HostessTalk_{id}", stats.talk);
                if (PlayerPrefs.HasKey($"KOC_HostessParty_{id}"))  stats.party  = PlayerPrefs.GetInt($"KOC_HostessParty_{id}", stats.party);
                if (PlayerPrefs.HasKey($"KOC_HostessLove_{id}"))   stats.love   = PlayerPrefs.GetInt($"KOC_HostessLove_{id}", stats.love);
                if (PlayerPrefs.HasKey($"KOC_HostessSkill_{id}"))  stats.skill  = PlayerPrefs.GetInt($"KOC_HostessSkill_{id}", stats.skill);
                if (PlayerPrefs.HasKey($"KOC_HostessSexy_{id}"))   stats.sexy   = PlayerPrefs.GetInt($"KOC_HostessSexy_{id}", stats.sexy);
                if (PlayerPrefs.HasKey($"KOC_HostessBeauty_{id}")) stats.beauty = PlayerPrefs.GetInt($"KOC_HostessBeauty_{id}", stats.beauty);
                if (PlayerPrefs.HasKey($"KOC_HostessCute_{id}"))   stats.cute   = PlayerPrefs.GetInt($"KOC_HostessCute_{id}", stats.cute);
                if (PlayerPrefs.HasKey($"KOC_HostessFunny_{id}"))  stats.funny  = PlayerPrefs.GetInt($"KOC_HostessFunny_{id}", stats.funny);
            }
        }

        /// <summary>4-tier Look rating badge: ★ (Perfect >=76), ● (Good 56..75), ▲ (Okay 38..55), × (Poor &lt;38).</summary>
        public static string GetLookRankSymbol(int effectiveAppeal) =>
            effectiveAppeal >= 76 ? "★" :
            effectiveAppeal >= 56 ? "●" :
            effectiveAppeal >= 38 ? "▲" : "×";
    }

    [Serializable]
    public class HostessRosterWrapper
    {
        public List<HostessData> hostesses = new List<HostessData>();
    }

    public struct OccupationProfile
    {
        public CustomerArchetype archetype;
        public string displayName;
        public CustomerTier tier;
        public float troubleMultiplier;
        public int baseSpendPerMinute;
        public float patienceSeconds;
        public float heightScale;
        public int portraitIndex;
        public CustomerOutfitStyle outfitStyle;
        public CustomerHairStyle hairStyle;
        public CustomerHeadProp headProp;
        public CustomerEyeProp eyeProp;
        public CustomerChestProp chestProp;
        public Color suitColor;
        public Color hairColor;

        public OccupationProfile(
            CustomerArchetype arch, string name, CustomerTier tier, float troubleMult, int spend, float patience, float height, int portIdx,
            CustomerOutfitStyle outfit, CustomerHairStyle hair, CustomerHeadProp head, CustomerEyeProp eye, CustomerChestProp chest,
            Color suitCol, Color hairCol)
        {
            this.archetype = arch;
            this.displayName = name;
            this.tier = tier;
            this.troubleMultiplier = troubleMult;
            this.baseSpendPerMinute = spend;
            this.patienceSeconds = patience;
            this.heightScale = height;
            this.portraitIndex = portIdx;
            this.outfitStyle = outfit;
            this.hairStyle = hair;
            this.headProp = head;
            this.eyeProp = eye;
            this.chestProp = chest;
            this.suitColor = suitCol;
            this.hairColor = hairCol;
        }
    }

    [Serializable]
    public class CustomerData
    {
        public string customerName;
        public CustomerArchetype archetype = CustomerArchetype.Businessman;
        public string portraitKey = "cust_01";
        public CustomerTier tier;
        public AppealTrait preferredTrait;
        public ServiceStat preferredService = ServiceStat.Talk;
        public bool isLongSession = false;
        public string requestedHostessId; // Optional nomination / VIP regular
        public string requestedHostessName;
        public float patienceSeconds = 20f;
        public int baseSpendPerMinute = 5000;
        public float troubleMultiplier = 1.0f;
        public CustomerOutfitStyle outfitStyle = CustomerOutfitStyle.Suit;
        public CustomerHairStyle hairStyle = CustomerHairStyle.DefaultShort;
        public CustomerHeadProp headProp = CustomerHeadProp.None;
        public CustomerEyeProp eyeProp = CustomerEyeProp.None;
        public CustomerChestProp chestProp = CustomerChestProp.None;
        public float heightScaleOverride = 1.0f;
        public Color customSuitColor = new Color(0.14f, 0.15f, 0.20f);
        public Color customHairColor = new Color(0.12f, 0.10f, 0.09f);
        public bool isGoldenCritic = false;

        private static readonly Color HairBlack    = new Color(0.08f, 0.07f, 0.09f);
        private static readonly Color HairEspresso = new Color(0.20f, 0.12f, 0.08f);
        private static readonly Color HairChestnut = new Color(0.36f, 0.18f, 0.09f);
        private static readonly Color HairBlond    = new Color(0.68f, 0.50f, 0.22f);
        private static readonly Color HairAsh      = new Color(0.48f, 0.46f, 0.44f);
        private static readonly Color HairSilver   = new Color(0.76f, 0.76f, 0.80f);
        private static readonly Color HairSlate    = new Color(0.28f, 0.28f, 0.32f);

        public static readonly OccupationProfile[] AllOccupations =
        {
            // Poor (0..9)
            new(CustomerArchetype.Student,           "Student",             CustomerTier.Poor,     0.50f,  30000, 24f, 0.98f,  1, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.16f, 0.22f, 0.34f), HairChestnut),
            new(CustomerArchetype.ConvenienceClerk,  "Convenience Clerk",   CustomerTier.Poor,     0.60f,  34000, 22f, 0.97f,  2, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.None,      new Color(0.22f, 0.24f, 0.26f), HairBlack),
            new(CustomerArchetype.BikeCourier,       "Bike Courier",        CustomerTier.Poor,     0.70f,  36000, 21f, 0.99f,  3, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.14f, 0.34f, 0.42f), HairEspresso),
            new(CustomerArchetype.LineCook,          "Line Cook",           CustomerTier.Poor,     1.00f,  38000, 20f, 0.99f,  4, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Bandana, CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.24f, 0.24f, 0.25f), HairBlack),
            new(CustomerArchetype.FactoryWorker,     "Factory Worker",      CustomerTier.Poor,     1.10f,  40000, 21f, 1.01f,  5, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.18f, 0.24f, 0.32f), HairSlate),
            new(CustomerArchetype.StreetMusician,    "Street Musician",     CustomerTier.Poor,     0.60f,  32000, 23f, 0.99f,  6, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.MessyPart,    CustomerHeadProp.Beanie,  CustomerEyeProp.RoundGlasses,  CustomerChestProp.SilkScarf, new Color(0.22f, 0.26f, 0.34f), HairAsh),
            new(CustomerArchetype.JuniorApprentice,  "Junior Apprentice",   CustomerTier.Poor,     0.50f,  35000, 23f, 0.96f,  7, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.17f, 0.18f, 0.21f), HairBlack),
            new(CustomerArchetype.Dockhand,          "Dockhand",            CustomerTier.Poor,     1.40f,  42000, 19f, 1.03f,  8, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Bandana, CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.26f, 0.20f, 0.14f), HairEspresso),
            new(CustomerArchetype.NightJanitor,      "Night Janitor",       CustomerTier.Poor,     0.60f,  33000, 22f, 0.97f,  9, CustomerOutfitStyle.Workwear,      CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.20f, 0.26f, 0.24f), HairSlate),
            new(CustomerArchetype.ArcadeHustler,     "Arcade Hustler",      CustomerTier.Poor,     1.10f,  44000, 19f, 0.99f, 10, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.32f, 0.12f, 0.14f), HairBlond),

            // Average (10..21)
            new(CustomerArchetype.ConstructionWorker,"Construction Worker", CustomerTier.Average,  1.60f,  78000, 19f, 1.02f, 11, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.HardHat, CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.76f, 0.42f, 0.08f), HairBlack),
            new(CustomerArchetype.BikerGangMember,   "Biker Gang Member",   CustomerTier.Average,  2.00f,  82000, 17f, 1.03f, 12, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.Pompadour,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.10f, 0.10f, 0.12f), HairBlack),
            new(CustomerArchetype.Businessman,       "Businessman",         CustomerTier.Average,  0.70f,  74000, 21f, 1.00f, 13, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.11f, 0.13f, 0.19f), HairBlack),
            new(CustomerArchetype.AutoMechanic,      "Auto Mechanic",       CustomerTier.Average,  1.10f,  72000, 20f, 1.01f, 14, CustomerOutfitStyle.Workwear,      CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.14f, 0.24f, 0.38f), HairEspresso),
            new(CustomerArchetype.TaxiDriver,        "Taxi Driver",         CustomerTier.Average,  0.60f,  68000, 21f, 0.99f, 15, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.12f, 0.18f, 0.24f), HairSlate),
            new(CustomerArchetype.OffDutyBartender,  "Off-Duty Bartender",  CustomerTier.Average,  0.60f,  76000, 21f, 1.00f, 16, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.16f, 0.10f, 0.12f), HairEspresso),
            new(CustomerArchetype.BoxingCoach,       "Boxing Coach",        CustomerTier.Average,  1.50f,  79000, 18f, 1.03f, 17, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.38f, 0.10f, 0.10f), HairBlack),
            new(CustomerArchetype.TalentScout,       "Talent Scout",        CustomerTier.Average,  1.10f,  84000, 19f, 1.01f, 18, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.24f, 0.18f, 0.30f), HairChestnut),
            new(CustomerArchetype.Photographer,      "Photographer",        CustomerTier.Average,  0.70f,  73000, 21f, 0.99f, 19, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.SilkScarf, new Color(0.24f, 0.22f, 0.18f), HairChestnut),
            new(CustomerArchetype.Firefighter,       "Firefighter",         CustomerTier.Average,  1.00f,  77000, 20f, 1.02f, 20, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.11f, 0.16f, 0.26f), HairBlack),
            new(CustomerArchetype.TattooArtist,      "Tattoo Artist",       CustomerTier.Average,  1.40f,  80000, 18f, 1.01f, 21, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.SlickBack,    CustomerHeadProp.Bandana, CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.14f, 0.12f, 0.14f), HairBlack),
            new(CustomerArchetype.OffDutyBouncer,    "Off-Duty Bouncer",    CustomerTier.Average,  1.50f,  82000, 18f, 1.04f, 22, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.08f, 0.08f, 0.10f), HairSlate),

            // Wealthy (22..31)
            new(CustomerArchetype.Politician,        "Politician",          CustomerTier.Wealthy,  1.50f, 165000, 17f, 1.00f, 23, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.GoldPin,   new Color(0.09f, 0.12f, 0.22f), HairSilver),
            new(CustomerArchetype.Doctor,            "Doctor",              CustomerTier.Wealthy,  0.60f, 155000, 20f, 1.00f, 24, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.22f, 0.24f, 0.28f), HairBlack),
            new(CustomerArchetype.DefenseAttorney,   "Defense Attorney",    CustomerTier.Wealthy,  1.00f, 160000, 19f, 1.01f, 25, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.GoldPin,   new Color(0.12f, 0.12f, 0.15f), HairEspresso),
            new(CustomerArchetype.RealEstateBroker,  "Real Estate Broker",  CustomerTier.Wealthy,  1.50f, 175000, 17f, 1.02f, 26, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.GoldPin,   new Color(0.08f, 0.14f, 0.24f), HairEspresso),
            new(CustomerArchetype.NightclubPromoter, "Nightclub Promoter",  CustomerTier.Wealthy,  1.20f, 168000, 18f, 1.01f, 27, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.30f, 0.08f, 0.18f), HairBlond),
            new(CustomerArchetype.RestaurantOwner,   "Restaurant Owner",    CustomerTier.Wealthy,  0.80f, 158000, 20f, 1.00f, 28, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.SilkScarf, new Color(0.18f, 0.12f, 0.10f), HairEspresso),
            new(CustomerArchetype.HighStakesGambler, "High-Stakes Gambler", CustomerTier.Wealthy,  1.90f, 185000, 17f, 1.02f, 29, CustomerOutfitStyle.Suit,          CustomerHairStyle.Pompadour,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.32f, 0.06f, 0.10f), HairBlack),
            new(CustomerArchetype.TechFounder,       "Tech Founder",        CustomerTier.Wealthy,  0.70f, 162000, 20f, 0.99f, 30, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.None,      new Color(0.11f, 0.11f, 0.13f), HairBlack),
            new(CustomerArchetype.AirlinePilot,      "Airline Pilot",       CustomerTier.Wealthy,  0.70f, 160000, 20f, 1.02f, 31, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.DarkShades,    CustomerChestProp.GoldPin,   new Color(0.08f, 0.11f, 0.20f), HairEspresso),
            new(CustomerArchetype.ProWrestler,       "Pro Wrestler",        CustomerTier.Wealthy,  1.90f, 178000, 17f, 1.05f, 32, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.28f, 0.08f, 0.22f), HairBlond),

            // MegaRich (32..39)
            new(CustomerArchetype.RichKid,           "Rich Kid",            CustomerTier.MegaRich, 1.70f, 315000, 15f, 1.01f, 33, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.SilkScarf, new Color(0.84f, 0.80f, 0.72f), HairBlond),
            new(CustomerArchetype.CorporateCEO,      "Corporate CEO",       CustomerTier.VIP,      1.20f, 460000, 15f, 1.01f, 34, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.GoldPin,   new Color(0.08f, 0.08f, 0.10f), HairSilver),
            new(CustomerArchetype.FilmProducer,      "Film Producer",       CustomerTier.MegaRich, 1.50f, 325000, 16f, 1.02f, 35, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.SilkScarf, new Color(0.20f, 0.10f, 0.18f), HairAsh),
            new(CustomerArchetype.ArtCollector,      "Art Collector",       CustomerTier.MegaRich, 0.70f, 310000, 18f, 0.99f, 36, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.SilkScarf, new Color(0.22f, 0.13f, 0.24f), HairSilver),
            new(CustomerArchetype.ShippingTycoon,    "Shipping Tycoon",     CustomerTier.MegaRich, 1.60f, 340000, 16f, 1.03f, 37, CustomerOutfitStyle.Suit,          CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.GoldPin,   new Color(0.09f, 0.13f, 0.22f), HairSlate),
            new(CustomerArchetype.CabinetMinister,   "Cabinet Minister",    CustomerTier.VIP,      1.80f, 520000, 14f, 1.00f, 38, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.GoldPin,   new Color(0.07f, 0.07f, 0.09f), HairSilver),
            new(CustomerArchetype.MobUnderboss,   "Mob Underboss", CustomerTier.VIP,      2.20f, 560000, 14f, 1.04f, 39, CustomerOutfitStyle.Suit,          CustomerHairStyle.Pompadour,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.GoldPin,   new Color(0.14f, 0.11f, 0.12f), HairBlack),
            new(CustomerArchetype.JewelryMagnate,    "Jewelry Magnate",     CustomerTier.VIP,      1.30f, 480000, 16f, 1.01f, 40, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.SilkScarf, new Color(0.30f, 0.06f, 0.12f), HairSilver),

            // Expanded Poor (40..54)
            new(CustomerArchetype.RamenApprentice,     "Ramen Apprentice",      CustomerTier.Poor,    0.70f,  34000, 22f, 0.99f, 41, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Bandana, CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.14f, 0.14f, 0.16f), HairBlack),
            new(CustomerArchetype.PachinkoAttendant,   "Pachinko Attendant",    CustomerTier.Poor,    0.80f,  37000, 21f, 0.98f, 42, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.42f, 0.10f, 0.18f), HairBlack),
            new(CustomerArchetype.FishMarketWholesaler,"Fish Market Wholesaler",CustomerTier.Poor,    1.20f,  43000, 19f, 1.02f, 43, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Beanie,  CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.20f, 0.24f, 0.30f), HairEspresso),
            new(CustomerArchetype.IndieMangaAssistant, "Manga Assistant",       CustomerTier.Poor,    0.50f,  31000, 24f, 0.97f, 44, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.40f, 0.28f, 0.18f), HairBlack),
            new(CustomerArchetype.CarWashAttendant,    "Car Wash Attendant",    CustomerTier.Poor,    0.70f,  35000, 22f, 0.99f, 45, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.15f, 0.56f, 0.62f), HairChestnut),
            new(CustomerArchetype.StreetFlyerGuy,      "Flyer Distributor",     CustomerTier.Poor,    0.90f,  33000, 21f, 0.98f, 46, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.12f, 0.12f, 0.14f), HairBlond),
            new(CustomerArchetype.GarbageCollector,    "Garbage Collector",     CustomerTier.Poor,    1.30f,  41000, 20f, 1.03f, 47, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.42f, 0.54f, 0.16f), HairSlate),
            new(CustomerArchetype.KaraokeClerk,        "Karaoke Clerk",         CustomerTier.Poor,    0.60f,  36000, 22f, 0.97f, 48, CustomerOutfitStyle.Suit,          CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.38f, 0.10f, 0.18f), HairEspresso),
            new(CustomerArchetype.PunkMessenger,       "Punk Messenger",        CustomerTier.Poor,    1.20f,  38000, 19f, 0.99f, 49, CustomerOutfitStyle.BikerLeather,  CustomerHairStyle.Spiky,        CustomerHeadProp.Beanie,  CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.18f, 0.26f, 0.42f), HairEspresso),
            new(CustomerArchetype.RivalFlyerKid,       "Street Promoter Kid",   CustomerTier.Poor,    1.00f,  39000, 20f, 0.98f, 50, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.72f, 0.68f, 0.64f), HairSilver),
            new(CustomerArchetype.PaperCarrier,        "Newspaper Carrier",     CustomerTier.Poor,    0.60f,  32000, 23f, 0.99f, 51, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.26f, 0.30f, 0.20f), HairEspresso),
            new(CustomerArchetype.ParkingAttendant,    "Parking Attendant",     CustomerTier.Poor,    0.80f,  36000, 21f, 1.01f, 52, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.14f, 0.18f, 0.28f), HairSlate),
            new(CustomerArchetype.BuskerDJ,            "Beatboxer DJ",          CustomerTier.Poor,    0.90f,  37000, 21f, 0.99f, 53, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.MessyPart,    CustomerHeadProp.Beanie,  CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.26f, 0.14f, 0.38f), HairBlack),
            new(CustomerArchetype.DemolitionLaborer,   "Demolition Laborer",    CustomerTier.Poor,    1.60f,  45000, 18f, 1.04f, 54, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.HardHat, CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.30f, 0.32f, 0.34f), HairBlack),
            new(CustomerArchetype.BookstoreClerk,      "Bookstore Clerk",       CustomerTier.Poor,    0.50f,  33000, 24f, 0.97f, 55, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.None,      new Color(0.46f, 0.26f, 0.16f), HairEspresso),

            // Expanded Average (55..69)
            new(CustomerArchetype.TrainConductor,      "Train Conductor",       CustomerTier.Average, 0.70f,  74000, 21f, 1.01f, 56, CustomerOutfitStyle.Suit,          CustomerHairStyle.DefaultShort, CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.GoldPin,   new Color(0.10f, 0.14f, 0.24f), HairSlate),
            new(CustomerArchetype.LongHaulTrucker,     "Long-Haul Trucker",     CustomerTier.Average, 1.40f,  79000, 19f, 1.03f, 57, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.20f, 0.30f, 0.46f), HairEspresso),
            new(CustomerArchetype.DojoInstructor,      "Karate Instructor",     CustomerTier.Average, 1.60f,  81000, 18f, 1.04f, 58, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.12f, 0.12f, 0.14f), HairSlate),
            new(CustomerArchetype.LocalRadioDJ,        "Local Radio DJ",        CustomerTier.Average, 0.90f,  76000, 20f, 1.00f, 59, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.SilkScarf, new Color(0.44f, 0.16f, 0.18f), HairChestnut),
            new(CustomerArchetype.BoutiqueBarber,      "Boutique Barber",       CustomerTier.Average, 1.00f,  78000, 20f, 1.01f, 60, CustomerOutfitStyle.Suit,          CustomerHairStyle.Pompadour,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.12f, 0.12f, 0.14f), HairBlack),
            new(CustomerArchetype.ArcadeTechnician,    "Arcade Technician",     CustomerTier.Average, 0.70f,  72000, 21f, 1.00f, 61, CustomerOutfitStyle.Workwear,      CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.None,      new Color(0.62f, 0.54f, 0.38f), HairEspresso),
            new(CustomerArchetype.IzakayaOwner,        "Izakaya Owner",         CustomerTier.Average, 1.10f,  83000, 19f, 1.02f, 62, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.NeckTowel, new Color(0.12f, 0.18f, 0.32f), HairSlate),
            new(CustomerArchetype.BowlingManager,      "Bowling Manager",       CustomerTier.Average, 0.80f,  75000, 20f, 1.02f, 63, CustomerOutfitStyle.Workwear,      CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.14f, 0.42f, 0.38f), HairEspresso),
            new(CustomerArchetype.FurnitureMover,      "Furniture Mover",       CustomerTier.Average, 1.50f,  77000, 19f, 1.05f, 64, CustomerOutfitStyle.Workwear,      CustomerHairStyle.CrewBuzz,     CustomerHeadProp.Cap,     CustomerEyeProp.None,          CustomerChestProp.None,      new Color(0.16f, 0.32f, 0.64f), HairBlack),
            new(CustomerArchetype.BettingRegular,      "Racing Gambler",        CustomerTier.Average, 1.70f,  82000, 17f, 1.02f, 65, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.None,      new Color(0.60f, 0.54f, 0.42f), HairSlate),
            new(CustomerArchetype.WeddingVideographer, "Wedding Videographer",  CustomerTier.Average, 0.60f,  74000, 21f, 0.99f, 66, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.MessyPart,    CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.22f, 0.22f, 0.26f), HairBlack),
            new(CustomerArchetype.AutoPartsRep,        "Auto Parts Salesman",   CustomerTier.Average, 1.00f,  76000, 20f, 1.01f, 67, CustomerOutfitStyle.Suit,          CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.None,          CustomerChestProp.GoldPin,   new Color(0.52f, 0.14f, 0.16f), HairEspresso),
            new(CustomerArchetype.JazzSaxophonist,     "Jazz Saxophonist",      CustomerTier.Average, 0.80f,  80000, 20f, 1.00f, 68, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.SlickBack,    CustomerHeadProp.None,    CustomerEyeProp.DarkShades,    CustomerChestProp.SilkScarf, new Color(0.16f, 0.16f, 0.18f), HairAsh),
            new(CustomerArchetype.Veterinarian,        "Veterinarian",          CustomerTier.Average, 0.50f,  79000, 22f, 1.00f, 69, CustomerOutfitStyle.DesignerBlazer,CustomerHairStyle.DefaultShort, CustomerHeadProp.None,    CustomerEyeProp.RoundGlasses,  CustomerChestProp.None,      new Color(0.78f, 0.82f, 0.84f), HairChestnut),
            new(CustomerArchetype.AmateurProGamer,     "Esports Player",        CustomerTier.Average, 0.90f,  75000, 20f, 0.98f, 70, CustomerOutfitStyle.CasualHoodie,  CustomerHairStyle.Spiky,        CustomerHeadProp.None,    CustomerEyeProp.SquareGlasses, CustomerChestProp.None,      new Color(0.12f, 0.14f, 0.18f), new Color(0.14f, 0.18f, 0.46f))
        };

        public static OccupationProfile GetProfile(CustomerArchetype arch)
        {
            int idx = (int)arch;
            if (idx >= 0 && idx < AllOccupations.Length)
                return AllOccupations[idx];
            return AllOccupations[(int)CustomerArchetype.Businessman];
        }

        public Color SuitColor   => customSuitColor;
        public Color HairColor   => customHairColor;
        public float HeightScale => Mathf.Clamp(heightScaleOverride, 0.94f, 1.06f);
        public bool WearsGlasses => eyeProp != CustomerEyeProp.None;

        public string ServiceDesireText => preferredService switch
        {
            ServiceStat.Party => "Wants energy",
            ServiceStat.Love  => "Wants romance",
            ServiceStat.Skill => "Wants service",
            _                 => "Wants banter"
        };
    }

    public static class StatDisplayExtensions
    {
        public static string GetDisplayName(this ServiceStat stat) => stat switch
        {
            ServiceStat.Party => "Energy",
            ServiceStat.Love  => "Romance",
            ServiceStat.Skill => "Service",
            _                 => "Banter"
        };

        public static string GetDisplayName(this AppealTrait trait) => trait switch
        {
            AppealTrait.Sexy   => "Bold",
            AppealTrait.Beauty => "Elegant",
            AppealTrait.Cute   => "Sweet",
            AppealTrait.Funny  => "Playful",
            AppealTrait.Classy => "Classy",
            AppealTrait.Wild   => "Wild",
            _                  => trait.ToString()
        };
    }
}
