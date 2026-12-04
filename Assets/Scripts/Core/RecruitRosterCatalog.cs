using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public enum RecruitTier { Bronze, Silver, Gold }

    [Serializable]
    public class RecruitProfile
    {
        public string id;
        public string displayName;
        public RecruitTier tier;
        public int startLevel;
        public int hireCost;
        public string outfitSummary; // Fixed signature dress, hair & accessories (non-Platinum: no Dressing Room!)
        public string bio;
        public Color fixedDressColor;
        public Color fixedHairColor;
        public int sexy, beauty, cute, funny;
        public int talk, party, love, skill;
        public string portraitKey; // Maps cleanly to realistic portrait in Resources/Portraits/
    }

    /// <summary>
    /// 26 distinct Non-Platinum recruitable female hostesses (Bronze / Silver / Gold).
    /// Each has a fixed signature dress, hairstyle, accessories, and unique skill profile
    /// — they DO NOT enter the Platinum Dressing Room!
    /// </summary>
    public static class RecruitRosterCatalog
    {
        private static List<RecruitProfile> _recruits;

        public static List<RecruitProfile> AllRecruits
        {
            get
            {
                if (_recruits == null) BuildRecruits();
                return _recruits;
            }
        }

        public static RecruitProfile FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var r in AllRecruits)
                if (r.id == id) return r;
            return null;
        }

        public static HostessData CreateHostessData(RecruitProfile p)
        {
            return new HostessData
            {
                id = p.id,
                displayName = p.displayName,
                archetype = $"{p.tier} Recruit · {p.outfitSummary}",
                bio = p.bio,
                level = p.startLevel,
                maxStamina = 90f + p.startLevel * 8f,
                currentStamina = 90f + p.startLevel * 8f,
                hourlyWage = p.tier == RecruitTier.Gold ? 2800 : p.tier == RecruitTier.Silver ? 1800 : 1100,
                stats = new HostessStats
                {
                    sexy = p.sexy, beauty = p.beauty, cute = p.cute, funny = p.funny,
                    talk = p.talk, party = p.party, love = p.love, skill = p.skill
                }
            };
        }

        private static void BuildRecruits()
        {
            _recruits = new List<RecruitProfile>
            {
                // 10 BRONZE RECRUITS (Affordable rookies with quirky spikes)
                R("r01", "Sora",    RecruitTier.Bronze, 1,  20000, "Sky-blue cocktail dress, short bob & silver studs",       "Cheerful college student who keeps tables laughing.",    new Color(0.24f, 0.54f, 0.82f), new Color(0.14f, 0.09f, 0.06f), 28, 36, 68, 62, 48, 64, 42, 34, "h2"),
                R("r02", "Mei",     RecruitTier.Bronze, 1,  22000, "Coral pink sundress gown, ribbon clip & pearl bracelet",  "Sweet bakery worker with warm hospitality.",             new Color(0.86f, 0.44f, 0.46f), new Color(0.10f, 0.06f, 0.04f), 24, 40, 74, 44, 44, 40, 68, 36, "h4"),
                R("r03", "Aoi",     RecruitTier.Bronze, 1,  25000, "Midnight-blue halter dress, sleek ponytail & choker",     "Calm bookstore clerk who excels at quiet listening.",    new Color(0.12f, 0.18f, 0.44f), new Color(0.05f, 0.04f, 0.05f), 42, 56, 38, 32, 66, 34, 48, 52, "h1"),
                R("r04", "Kana",    RecruitTier.Bronze, 1,  26000, "Lemon-gold mini gown, curled pigtails & hoop earrings",   "High-energy karaoke fan who lights up Party tables.",    new Color(0.86f, 0.72f, 0.22f), new Color(0.42f, 0.24f, 0.10f), 36, 38, 64, 72, 52, 76, 38, 30, "h8"),
                R("r05", "Nana",    RecruitTier.Bronze, 1,  28000, "Mint velvet cocktail dress, side braid & crystal pin",    "Polite florist who remembers every guest's drink.",      new Color(0.18f, 0.56f, 0.44f), new Color(0.18f, 0.11f, 0.07f), 30, 52, 62, 40, 56, 44, 58, 48, "h6"),
                R("r06", "Momo",    RecruitTier.Bronze, 1,  30000, "Peach satin dress, fluffy bangs & heart pendant",         "Bubbly rookie loved by tired salarymen.",                new Color(0.90f, 0.58f, 0.48f), new Color(0.32f, 0.18f, 0.10f), 32, 42, 78, 54, 46, 56, 66, 32, "h12"),
                R("r07", "Emi",     RecruitTier.Bronze, 2,  32000, "Wine-red wrap dress, shoulder waves & gold stud",         "Former waitress with fast table instincts.",             new Color(0.54f, 0.10f, 0.18f), new Color(0.08f, 0.05f, 0.04f), 54, 48, 44, 50, 58, 54, 50, 54, "h5"),
                R("r08", "Saki",    RecruitTier.Bronze, 2,  34000, "Lavender chiffon gown, silver hairpin & glass beads",     "Gentle violinist bringing refined poise to booths.",     new Color(0.56f, 0.42f, 0.78f), new Color(0.07f, 0.05f, 0.06f), 34, 66, 54, 30, 60, 36, 56, 56, "h3"),
                R("r09", "Yuna",    RecruitTier.Bronze, 2,  35000, "Teal sequin mini dress, auburn bob & gold bangle",        "Quick-witted comedian who defuses rowdy guests.",        new Color(0.08f, 0.48f, 0.54f), new Color(0.36f, 0.14f, 0.08f), 44, 44, 52, 78, 62, 70, 42, 44, "h9"),
                R("r10", "Rio",     RecruitTier.Bronze, 2,  38000, "Charcoal lace dress, straight black hair & pearl drop",   "Cool-headed bartender's sister with steady stamina.",    new Color(0.18f, 0.18f, 0.22f), new Color(0.04f, 0.03f, 0.04f), 58, 56, 34, 38, 58, 46, 48, 64, "h7"),

                // 10 SILVER RECRUITS (Experienced club veterans with distinct looks)
                R("r11", "Rina",    RecruitTier.Silver, 2, 55000, "Crimson satin off-shoulder, high bun & ruby drops",       "Confident lounge veteran who closes big champagne.",     new Color(0.68f, 0.08f, 0.16f), new Color(0.06f, 0.04f, 0.04f), 74, 64, 38, 46, 66, 68, 62, 58, "h5"),
                R("r12", "Haruka",  RecruitTier.Silver, 2, 60000, "Champagne silk column gown, honey waves & gold chain",    "Former boutique model with effortless Beauty aura.",     new Color(0.84f, 0.72f, 0.44f), new Color(0.46f, 0.30f, 0.14f), 56, 78, 54, 42, 68, 56, 62, 62, "h8"),
                R("r13", "Chihiro", RecruitTier.Silver, 3, 65000, "Royal-purple velvet gown, hime-cut & silver brooch",      "Sharp conversationalist who wins over stern executives.",new Color(0.38f, 0.10f, 0.56f), new Color(0.05f, 0.04f, 0.05f), 54, 72, 42, 48, 78, 52, 56, 74, "h3"),
                R("r14", "Kurumi",  RecruitTier.Silver, 3, 68000, "Rose-velvet ruffled dress, curly bob & pearl choker",     "Beloved neighborhood regular with unmatched charm.",     new Color(0.78f, 0.34f, 0.46f), new Color(0.28f, 0.16f, 0.09f), 46, 58, 82, 62, 64, 62, 76, 52, "h10"),
                R("r15", "Akane",   RecruitTier.Silver, 3, 72000, "Burnt-amber silk gown, auburn waves & brass cuff",        "Fiery jazz singer who thrives during Fever Time.",       new Color(0.78f, 0.36f, 0.12f), new Color(0.40f, 0.13f, 0.06f), 68, 62, 46, 72, 66, 82, 58, 54, "h6"),
                R("r16", "Shiori",  RecruitTier.Silver, 3, 75000, "Deep-emerald satin dress, French twist & jade pendant",   "Tea-ceremony instructor with impeccable table manners.", new Color(0.06f, 0.38f, 0.24f), new Color(0.06f, 0.04f, 0.03f), 48, 76, 52, 40, 74, 48, 66, 76, "h2"),
                R("r17", "Nozomi",  RecruitTier.Silver, 3, 80000, "Silver-frost cocktail gown, platinum bob & crystal clip", "Trendy Shibuya stylist who keeps VIPs entertained.",     new Color(0.74f, 0.78f, 0.86f), new Color(0.78f, 0.72f, 0.58f), 64, 74, 58, 56, 70, 74, 56, 62, "h12"),
                R("r18", "Hana",    RecruitTier.Silver, 3, 82000, "Blossom-pink chiffon gown, long waves & floral comb",     "Warmhearted dancer whose smile melts grumpy guests.",    new Color(0.88f, 0.52f, 0.64f), new Color(0.16f, 0.09f, 0.06f), 44, 66, 84, 58, 64, 64, 80, 56, "h4"),
                R("r19", "Mika",    RecruitTier.Silver, 4, 88000, "Cobalt velvet mermaid gown, swept waves & sapphire drop", "Bilingual concierge who handles visiting VIPs with ease.",new Color(0.10f, 0.26f, 0.64f), new Color(0.07f, 0.05f, 0.04f), 62, 76, 48, 52, 80, 60, 62, 74, "h11"),
                R("r20", "Tsubaki", RecruitTier.Silver, 4, 92000, "Burgundy kimono-inspired gown, updo & gold hairpin",      "Traditional Ginza hostess with magnetic elegance.",      new Color(0.46f, 0.06f, 0.14f), new Color(0.04f, 0.03f, 0.04f), 72, 78, 42, 44, 74, 58, 72, 76, "h7"),

                // 6 GOLD RECRUITS (Elite non-Platinum aces with high starting levels & fixed luxury outfits)
                R("r21", "Natsuki", RecruitTier.Gold,   4, 120000, "Onyx-and-gold couture gown, sleek updo & diamond studs",  "Former rival club captain with razor-sharp Skill.",      new Color(0.10f, 0.10f, 0.14f), new Color(0.05f, 0.04f, 0.04f), 78, 84, 52, 58, 84, 74, 72, 88, "h1"),
                R("r22", "Eriko",   RecruitTier.Gold,   4, 130000, "Pearl-white silk gown, chestnut waves & pearl necklace",  "Graceful stage actress adored by Mega-Rich VIPs.",       new Color(0.92f, 0.89f, 0.83f), new Color(0.16f, 0.09f, 0.06f), 68, 90, 74, 56, 82, 70, 84, 78, "h8"),
                R("r23", "Misaki",  RecruitTier.Gold,   4, 140000, "Scarlet-gold brocade gown, honey waves & ruby choker",    "Legendary Osaka party queen who doubles Fever energy.",  new Color(0.74f, 0.10f, 0.16f), new Color(0.50f, 0.32f, 0.14f), 84, 78, 60, 82, 78, 92, 74, 72, "h5"),
                R("r24", "Fumiko",  RecruitTier.Gold,   5, 160000, "Imperial-plum velvet gown, silver haircomb & spectacles", "Retired hostess-bar owner with encyclopedic Talk skill.",new Color(0.32f, 0.08f, 0.28f), new Color(0.08f, 0.06f, 0.07f), 70, 82, 54, 76, 92, 72, 78, 90, "h3"),
                R("r25", "Kiyomi",  RecruitTier.Gold,   5, 175000, "Gold-sequin evening gown, platinum waves & chandelier",   "Glamorous high-roller specialist from Roppongi.",        new Color(0.88f, 0.68f, 0.24f), new Color(0.84f, 0.76f, 0.56f), 88, 88, 62, 66, 82, 88, 80, 82, "h12"),
                R("r26", "Sayuri",  RecruitTier.Gold,   5, 190000, "Deep-sapphire couture gown, chignon & diamond pendant",   "Unflappable Ginza legend—steady under any crisis.",      new Color(0.08f, 0.20f, 0.52f), new Color(0.04f, 0.03f, 0.04f), 80, 92, 68, 64, 88, 78, 88, 92, "h11"),
            };
        }

        private static RecruitProfile R(string id, string name, RecruitTier tier, int lv, int cost, string outfit, string bio,
            Color dress, Color hair, int sx, int bt, int ct, int fn, int tk, int pt, int lvStat, int sk, string pKey) =>
            new RecruitProfile
            {
                id = id, displayName = name, tier = tier, startLevel = lv, hireCost = cost,
                outfitSummary = outfit, bio = bio, fixedDressColor = dress, fixedHairColor = hair,
                sexy = sx, beauty = bt, cute = ct, funny = fn,
                talk = tk, party = pt, love = lvStat, skill = sk, portraitKey = pKey
            };
    }
}
