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
        public int maxStatCap; // Strictly below Platinum's 100 (Bronze 56..66, Silver 68..76, Gold 78..86)
        public int hireCost;
        public string outfitSummary; // Fixed signature dress, hair & accessories (non-Platinum: no Dressing Room!)
        public string bio;
        public Color fixedDressColor;
        public Color fixedHairColor;
        public Color fixedSkinColor = Color.white;
        public int sexy, beauty, cute, funny;
        public int talk, party, love, skill;
        public string portraitKey; // Maps cleanly to Resources/Portraits/arch_h01..arch_h40
        public int requiredRegionLevel = 1; // 1..10 Tokyo region unlock gate
    }

    /// <summary>
    /// All 40 distinct Non-Platinum recruitable female hostesses (Bronze / Silver / Gold),
    /// ordered from plainest/weakest (Bronze) to prettiest/strongest (Gold).
    /// Even top Gold recruits cap at 86 max stats — never reaching Platinum's 100 cap.
    /// </summary>
    public static class RecruitRosterCatalog
    {
        private static List<RecruitProfile> _recruits;

        public static List<RecruitProfile> AllRecruits
        {
            get
            {
                if (_recruits == null)
                {
                    BuildRecruits();
                    ApplySkinTones();
                    // Unlock all 40 recruits progressively across Regions 1..7 (100% available by start of Level 7).
                    int[] regionBuckets = { 6, 6, 6, 6, 6, 5, 5 };
                    int idx = 0;
                    for (int reg = 0; reg < regionBuckets.Length; reg++)
                    {
                        for (int k = 0; k < regionBuckets[reg] && idx < _recruits.Count; k++, idx++)
                            _recruits[idx].requiredRegionLevel = reg + 1;
                    }
                }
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

        public static int FindFirstIndexOfTier(RecruitTier tier)
        {
            var list = AllRecruits;
            for (int i = 0; i < list.Count; i++)
                if (list[i].tier == tier) return i;
            return 0;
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
                maxStatCap = p.maxStatCap,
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
                // ============================================================
                // BRONZE TIER (13) — Region 1-3 Rookies (Max Cap 56..66)
                // Lv.1 (r01-r06): Playful+Sweet / Banter+Energy (5 match + 1 wild)
                // Lv.2 (r07-r12): Sweet+Playful / Romance+Energy (4 match + 2 wild)
                // ============================================================
                R("r01", "Toshiko",     RecruitTier.Bronze, 1, 56,  14000, "Burgundy wrap dress, silver curls & pearl strand",      "Sharp-tongued Osaka auntie with decades of barroom wit.",new Color(0.56f, 0.10f, 0.18f), new Color(0.75f, 0.75f, 0.78f), 20, 24, 46, 55, 54, 48, 30, 38, "arch_h01"),
                R("r02", "Mama D",     RecruitTier.Bronze, 1, 57,  16000, "Plum wrap dress, silver side braid & gold beads",      "Boisterous karaoke auntie who never stops talking.",     new Color(0.52f, 0.16f, 0.44f), new Color(0.62f, 0.60f, 0.64f), 22, 26, 44, 56, 52, 54, 34, 36, "arch_h02"),
                R("r03", "Mireille",     RecruitTier.Bronze, 1, 58,  18000, "Slate-grey wrap dress, platinum curls & reading specs","Fussy retired baker who critiques every drink.",         new Color(0.32f, 0.34f, 0.38f), new Color(0.84f, 0.82f, 0.78f), 22, 32, 48, 52, 56, 46, 36, 42, "arch_h03"),
                R("r04", "Soon-Ja",     RecruitTier.Bronze, 1, 59,  20000, "Teal wrap dress, dark curls & jade drop earrings",     "Sharp-tongued seafood market veteran.",                  new Color(0.10f, 0.46f, 0.48f), new Color(0.14f, 0.14f, 0.16f), 24, 28, 44, 56, 54, 52, 34, 40, "arch_h04"),
                R("r05", "Bessie",       RecruitTier.Bronze, 1, 60,  10000, "Mauve wrap dress, silver waves & gold hoops",          "Warm jazz-lounge cook with big motherly energy.",        new Color(0.62f, 0.22f, 0.40f), new Color(0.78f, 0.78f, 0.82f), 24, 30, 52, 58, 52, 56, 40, 38, "arch_h05"),
                R("r06", "Fumiko",   RecruitTier.Bronze, 1, 61,  15000, "Charcoal sheath, black ponytail & spectacles",         "Strict former accountant who runs tables by the clock.", new Color(0.24f, 0.25f, 0.29f), new Color(0.08f, 0.08f, 0.10f), 28, 54, 24, 26, 50, 32, 34, 58, "arch_h21"),
                R("r07", "Clara",      RecruitTier.Bronze, 1, 62,  26000, "Navy tailored sheath, chestnut ponytail & silver chain","No-nonsense paralegal with dry wit.",                   new Color(0.12f, 0.22f, 0.44f), new Color(0.36f, 0.20f, 0.12f), 30, 52, 28, 34, 60, 38, 38, 54, "arch_h22"),
                R("r08", "Mei-Ling",   RecruitTier.Bronze, 2, 63,  28000, "Crimson tailored sheath, side braid & pearl strand",   "Detail-obsessed tea sommelier with poised posture.",     new Color(0.58f, 0.08f, 0.14f), new Color(0.08f, 0.08f, 0.10f), 28, 42, 58, 46, 44, 54, 60, 40, "arch_h23"),
                R("r09", "Ananya",     RecruitTier.Bronze, 2, 64,  30000, "Plum tailored sheath, glasses & gold pendant",         "Bookish strategist who remembers every guest's job.",    new Color(0.46f, 0.14f, 0.40f), new Color(0.08f, 0.08f, 0.10f), 30, 44, 56, 50, 46, 56, 62, 42, "arch_h24"),
                R("r10", "Eleanor", RecruitTier.Bronze, 2, 64,  32000, "Royal-blue sheath, auburn updo, specs & pearl choker", "Prim literature tutor who warms up over whisky.",      new Color(0.14f, 0.24f, 0.50f), new Color(0.56f, 0.24f, 0.12f), 34, 56, 32, 34, 60, 38, 44, 56, "arch_h25"),
                R("r11", "Kurumi",    RecruitTier.Bronze, 2, 65,  34000, "Dusty-rose tea dress, chestnut bob & pearl strand",    "Gentle bakery sister with comforting small talk.",       new Color(0.68f, 0.36f, 0.42f), new Color(0.38f, 0.20f, 0.12f), 28, 40, 62, 50, 46, 56, 62, 38, "arch_h36"),
                R("r12", "Hanae",      RecruitTier.Bronze, 2, 65,  36000, "Lavender tea dress, chestnut braid & pearl choker",    "Soft-spoken florist who calms stressed executives.",     new Color(0.58f, 0.48f, 0.70f), new Color(0.40f, 0.24f, 0.18f), 28, 44, 62, 48, 46, 58, 64, 40, "arch_h38"),
                R("r13", "Greta",      RecruitTier.Bronze, 2, 66,  38000, "Rosewood tea dress, blonde bob, specs & silk bow",     "Musical conservatory grad with polite Viennese charm.",  new Color(0.68f, 0.34f, 0.42f), new Color(0.84f, 0.74f, 0.46f), 46, 62, 44, 34, 62, 40, 58, 50, "arch_h40"),

                // ============================================================
                // SILVER TIER (14) — Region 3-5 Veterans (Max Cap 68..76)
                // Lv.3 (r13-r18): Bold+Elegant / Romance+Banter
                // Lv.4 (r19-r24): Elegant+Sweet / Service+Romance
                // ============================================================
                R("r14", "Rosa",       RecruitTier.Silver, 2, 68,  48000, "Warm-amber tea dress, dark waves & gold pendant",      "Lively tapas-bar hostess who keeps laughter flowing.",   new Color(0.78f, 0.48f, 0.18f), new Color(0.10f, 0.08f, 0.10f), 62, 56, 40, 54, 64, 50, 64, 44, "arch_h37"),
                R("r15", "Amina",       RecruitTier.Silver, 2, 69,  52000, "Terracotta tea dress, black side braid & gold choker", "Radiant big-sister figure with effortless warmth.",      new Color(0.82f, 0.52f, 0.42f), new Color(0.08f, 0.08f, 0.10f), 60, 64, 42, 44, 64, 48, 68, 48, "arch_h39"),
                R("r16", "Riko",      RecruitTier.Silver, 2, 70,  56000, "Powder-blue babydoll & bolero, black bob & studs",     "Energetic rookie idol fan who charms younger guests.",   new Color(0.46f, 0.68f, 0.90f), new Color(0.08f, 0.08f, 0.10f), 36, 48, 66, 62, 54, 66, 58, 44, "arch_h06"),
                R("r17", "Min-Ji",      RecruitTier.Silver, 3, 70,  60000, "Coral babydoll & bolero, chestnut bob & gold pendant", "Sweet dessert-cafe regular with bright smiles.",         new Color(0.88f, 0.42f, 0.44f), new Color(0.40f, 0.22f, 0.12f), 62, 60, 52, 42, 64, 48, 68, 48, "arch_h07"),
                R("r18", "Linh",         RecruitTier.Silver, 3, 71,  64000, "Mint babydoll & bolero, side braid & pearl choker",    "Polite, quick-footed waitress with soothing voice.",     new Color(0.36f, 0.80f, 0.68f), new Color(0.08f, 0.08f, 0.10f), 58, 66, 50, 40, 66, 46, 68, 54, "arch_h08"),
                R("r19", "Pippa",    RecruitTier.Silver, 3, 71,  68000, "Buttercup babydoll & bolero, blonde bob & silver hoop","Bubbly exchange student who turns tables into parties.",  new Color(0.90f, 0.78f, 0.30f), new Color(0.88f, 0.76f, 0.46f), 40, 50, 66, 68, 56, 70, 56, 46, "arch_h09"),
                R("r20", "Chiyo",       RecruitTier.Silver, 3, 72,  72000, "Sky-blue babydoll & bolero, auburn bob & silk bow",    "Refined Kyoto sweet-shop daughter with gentle poise.",   new Color(0.52f, 0.72f, 0.92f), new Color(0.56f, 0.24f, 0.12f), 38, 68, 66, 42, 54, 46, 68, 70, "arch_h10"),
                R("r21", "Kiki",      RecruitTier.Silver, 3, 73,  76000, "Hot-pink mini, platinum twintails & gold chains",      "Flashy Shibuya trendsetter who owns Champagne Time.",    new Color(0.78f, 0.16f, 0.56f), new Color(0.88f, 0.84f, 0.86f), 64, 52, 60, 70, 58, 72, 50, 52, "arch_h26"),
                R("r22", "Ploy",      RecruitTier.Silver, 3, 73,  80000, "Gold mini dress, blonde twintails & gold drops",       "Playful club promoter who upsells premium bottles.",     new Color(0.84f, 0.66f, 0.24f), new Color(0.88f, 0.74f, 0.42f), 48, 68, 64, 50, 56, 52, 66, 72, "arch_h27"),
                R("r23", "Tasha",     RecruitTier.Silver, 3, 74,  84000, "Teal cutout mini, black twintails & gold chains",      "High-energy dancer who keeps VIP booths buzzing.",       new Color(0.12f, 0.60f, 0.62f), new Color(0.08f, 0.08f, 0.10f), 50, 68, 64, 48, 54, 52, 68, 72, "arch_h28"),
                R("r24", "Yuna-Rae",  RecruitTier.Silver, 3, 74,  88000, "Onyx cutout mini, icy-platinum twintails & silver hoop","Cool K-pop stylist with razor-sharp fashion sense.",    new Color(0.14f, 0.14f, 0.18f), new Color(0.80f, 0.84f, 0.94f), 46, 72, 66, 44, 58, 48, 70, 74, "arch_h29"),
                R("r25", "Bianca",        RecruitTier.Silver, 4, 75,  92000, "Magenta cutout mini, auburn twintails & gold chains",  "Carnival spirit—unstoppable charisma during rushes.",    new Color(0.84f, 0.18f, 0.54f), new Color(0.62f, 0.26f, 0.14f), 70, 54, 56, 74, 70, 75, 52, 54, "arch_h30"),
                R("r26", "Soo-Hyun", RecruitTier.Silver, 4, 75,  96000, "Indigo kimono, jade kanzashi & pearl drop earrings",   "Graceful heritage guide with calming, royal bearing.",   new Color(0.16f, 0.20f, 0.40f), new Color(0.08f, 0.08f, 0.10f), 52, 72, 50, 44, 70, 50, 68, 72, "arch_h32"),
                R("r27", "Sako",     RecruitTier.Silver, 4, 76, 100000, "Blush-pink kimono, chestnut updo & lacquer comb",      "Warm traditional hostess beloved by older patrons.",     new Color(0.88f, 0.58f, 0.68f), new Color(0.38f, 0.22f, 0.14f), 68, 56, 52, 72, 72, 74, 54, 56, "arch_h33"),

                // ============================================================
                // GOLD TIER (13) — Region 5-7 Aces (All 40 unlocked by Lv.7!)
                // Lv.5 (r25-r30): Playful+Bold / Energy+Banter
                // Lv.6 (r31-r35): Bold+Playful / Energy+Romance
                // Lv.7 (r36-r40): Elegant+Bold / Service+Banter
                // ============================================================
                R("r28", "Tsubaki",      RecruitTier.Gold,   4, 78, 118000, "Crimson kimono, black updo & gold kanzashi",           "Poised traditional beauty with classic Ginza grace.",    new Color(0.56f, 0.10f, 0.18f), new Color(0.06f, 0.06f, 0.08f), 72, 62, 50, 76, 74, 76, 56, 62, "arch_h31"),
                R("r29", "Xinyi",      RecruitTier.Gold,   4, 79, 126000, "Emerald kimono, silver kanzashi & jade drops",         "Serene silk-weaver's daughter with magnetic elegance.",  new Color(0.12f, 0.40f, 0.22f), new Color(0.06f, 0.06f, 0.08f), 62, 78, 52, 50, 76, 58, 74, 78, "arch_h34"),
                R("r30", "Maeve",      RecruitTier.Gold,   4, 79, 134000, "Cobalt kimono, auburn side braid & pearl studs",       "Striking Celtic-Kyoto fusion beauty with sharp wit.",    new Color(0.16f, 0.22f, 0.44f), new Color(0.62f, 0.24f, 0.12f), 74, 62, 54, 76, 78, 76, 58, 60, "arch_h35"),
                R("r31", "Valentina",   RecruitTier.Gold,   4, 80, 145000, "Crimson off-shoulder gown, chestnut waves & rubies",   "Sultry runway stunner who commands every VIP table.",    new Color(0.64f, 0.08f, 0.16f), new Color(0.36f, 0.18f, 0.10f), 80, 68, 52, 74, 66, 78, 76, 62, "arch_h16"),
                R("r32", "Reina",    RecruitTier.Gold,   4, 81, 155000, "Wine off-shoulder gown, black waves & gold choker",    "Confident lounge queen who closes huge champagne.",     new Color(0.46f, 0.06f, 0.16f), new Color(0.06f, 0.06f, 0.08f), 80, 70, 50, 76, 68, 80, 78, 64, "arch_h17"),
                R("r33", "Isabela",      RecruitTier.Gold,   4, 82, 165000, "Royal-violet gown, auburn side braid & silver drops",  "Passionate, glamorous conversationalist with huge heart.",new Color(0.44f, 0.14f, 0.60f), new Color(0.56f, 0.24f, 0.14f), 78, 68, 56, 78, 70, 80, 80, 64, "arch_h18"),
                R("r34", "Jiwon",       RecruitTier.Gold,   4, 82, 175000, "Sapphire off-shoulder gown, platinum waves & choker",  "Cool luxury model with flawless Elegance & Style.",      new Color(0.14f, 0.28f, 0.72f), new Color(0.84f, 0.86f, 0.94f), 74, 82, 58, 54, 78, 64, 72, 80, "arch_h19"),
                R("r35", "Simone",   RecruitTier.Gold,   5, 83, 185000, "Ruby off-shoulder gown, gold headband & pearl choker", "Velvet-voiced jazz diva adored by Mega-Rich VIPs.",      new Color(0.56f, 0.08f, 0.14f), new Color(0.06f, 0.06f, 0.08f), 82, 70, 54, 78, 72, 82, 80, 66, "arch_h20"),
                R("r36", "Svetlana",      RecruitTier.Gold,   5, 84, 200000, "Midnight-navy slit gown, platinum bun & silver drops", "Statuesque ballet alumna with icy aristocratic poise.",  new Color(0.08f, 0.12f, 0.30f), new Color(0.90f, 0.90f, 0.92f), 78, 84, 52, 50, 82, 62, 68, 84, "arch_h11"),
                R("r37", "Camila",  RecruitTier.Gold,   5, 84, 215000, "Emerald slit gown, chestnut updo, gold band & chain",  "Sun-kissed supermodel who dazzles the entire floor.",    new Color(0.10f, 0.50f, 0.28f), new Color(0.36f, 0.20f, 0.12f), 82, 82, 58, 60, 82, 68, 72, 82, "arch_h12"),
                R("r38", "Ayaka",       RecruitTier.Gold,   5, 85, 230000, "Obsidian slit gown, sleek black updo & pearl choker",  "Haughty Ginza legend—second only to Platinum aces.",     new Color(0.12f, 0.12f, 0.16f), new Color(0.06f, 0.06f, 0.08f), 80, 85, 54, 54, 84, 64, 70, 85, "arch_h13"),
                R("r39", "Nadia",       RecruitTier.Gold,   5, 85, 245000, "Champagne slit gown, black side braid & gold hoops",   "Regal diplomat's daughter with captivating presence.",   new Color(0.84f, 0.74f, 0.58f), new Color(0.08f, 0.08f, 0.10f), 80, 84, 56, 56, 84, 66, 74, 84, "arch_h14"),
                R("r40", "Freya",   RecruitTier.Gold,   5, 86, 260000, "Forest-emerald slit gown, blonde bun & silver drops",  "Crowned jewel of the non-Platinum roster (Max Cap 86).",new Color(0.08f, 0.38f, 0.24f), new Color(0.92f, 0.84f, 0.56f), 78, 86, 76, 62, 80, 74, 82, 86, "arch_h15"),
            };
        }

        private static RecruitProfile R(string id, string name, RecruitTier tier, int lv, int maxCap, int cost, string outfit, string bio,
            Color dress, Color hair, int sx, int bt, int ct, int fn, int tk, int pt, int lvStat, int sk, string pKey)
        {
            float mult = tier == RecruitTier.Gold ? 3.0f : tier == RecruitTier.Silver ? 2.5f : 2.0f;
            int scaledCost = Mathf.RoundToInt(cost * mult / 1000f) * 1000;
            return new RecruitProfile
            {
                id = id, displayName = name, tier = tier, startLevel = lv, maxStatCap = maxCap, hireCost = scaledCost,
                outfitSummary = outfit, bio = bio, fixedDressColor = dress, fixedHairColor = hair, fixedSkinColor = Color.white,
                sexy = sx, beauty = bt, cute = ct, funny = fn,
                talk = tk, party = pt, love = lvStat, skill = sk, portraitKey = pKey
            };
        }

        private static void ApplySkinTones()
        {
            // Uniform body + face skin tint multipliers (for the 14 non-fair varietals; remaining 26 stay Color.white)
            var map = new Dictionary<string, Color>
            {
                { "r02", new Color(0.88f, 0.77f, 0.69f) }, // Mama D
                { "r05", new Color(0.77f, 0.63f, 0.54f) }, // Bessie
                { "r18", new Color(0.94f, 0.85f, 0.79f) }, // Linh
                { "r37", new Color(0.76f, 0.56f, 0.42f) }, // Camila (warm golden tan)
                { "r39", new Color(0.80f, 0.60f, 0.46f) }, // Nadia (warm olive tan)
                { "r33", new Color(0.88f, 0.77f, 0.69f) }, // Isabela
                { "r35", new Color(0.68f, 0.49f, 0.36f) }, // Simone (rich warm brown)
                { "r09", new Color(0.71f, 0.51f, 0.37f) }, // Ananya (rich warm brown)
                { "r21", new Color(0.78f, 0.61f, 0.46f) }, // Kiki (warm light tan)
                { "r22", new Color(0.74f, 0.57f, 0.41f) }, // Ploy (golden tan)
                { "r23", new Color(0.61f, 0.43f, 0.30f) }, // Tasha (rich warm brown)
                { "r24", new Color(0.72f, 0.54f, 0.39f) }, // Yuna-Rae (warm bronze tan)
                { "r25", new Color(0.70f, 0.52f, 0.38f) }, // Bianca (warm medium tan)
                { "r15", new Color(0.59f, 0.41f, 0.29f) }, // Amina (rich deep brown)
            };
            foreach (var r in _recruits)
            {
                if (map.TryGetValue(r.id, out var col))
                    r.fixedSkinColor = col;
            }
        }
    }
}
