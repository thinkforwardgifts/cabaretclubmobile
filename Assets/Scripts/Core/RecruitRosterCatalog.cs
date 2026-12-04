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
        public int sexy, beauty, cute, funny;
        public int talk, party, love, skill;
        public string portraitKey; // Maps cleanly to Resources/Portraits/arch_h01..arch_h40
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
                // BRONZE TIER (13) — Plainest / Matronly / Stern Rookies (Max Cap 56..66)
                // ============================================================
                R("r01", "Etsuko (Osaka)",      RecruitTier.Bronze, 1, 56,  14000, "Burgundy wrap dress, silver curls & pearl strand",      "Old-school Osaka obachan with gruff humor.",             new Color(0.56f, 0.10f, 0.18f), new Color(0.75f, 0.75f, 0.78f), 18, 24, 22, 54, 48, 38, 36, 44, "arch_h01"),
                R("r02", "Mama D (Manila)",     RecruitTier.Bronze, 1, 57,  16000, "Plum wrap dress, silver side braid & gold beads",      "Boisterous karaoke auntie who never stops talking.",     new Color(0.52f, 0.16f, 0.44f), new Color(0.62f, 0.60f, 0.64f), 20, 26, 24, 56, 50, 46, 38, 40, "arch_h02"),
                R("r03", "Mireille (Lyon)",     RecruitTier.Bronze, 1, 58,  18000, "Slate-grey wrap dress, platinum curls & reading specs","Fussy retired baker who critiques every drink.",         new Color(0.32f, 0.34f, 0.38f), new Color(0.84f, 0.82f, 0.78f), 22, 30, 20, 44, 52, 34, 40, 48, "arch_h03"),
                R("r04", "Soon-Ja (Busan)",     RecruitTier.Bronze, 1, 59,  20000, "Teal wrap dress, dark curls & jade drop earrings",     "Sharp-tongued seafood market veteran.",                  new Color(0.10f, 0.46f, 0.48f), new Color(0.14f, 0.14f, 0.16f), 24, 30, 26, 52, 54, 44, 38, 46, "arch_h04"),
                R("r05", "Bessie (NOLA)",       RecruitTier.Bronze, 1, 60,  22000, "Mauve wrap dress, silver waves & gold hoops",          "Warm jazz-lounge cook with big motherly energy.",        new Color(0.62f, 0.22f, 0.40f), new Color(0.78f, 0.78f, 0.82f), 26, 32, 28, 56, 52, 50, 46, 42, "arch_h05"),
                R("r06", "Fumiko (Kanazawa)",   RecruitTier.Bronze, 1, 61,  24000, "Charcoal sheath, black ponytail & spectacles",         "Strict former accountant who runs tables by the clock.", new Color(0.24f, 0.25f, 0.29f), new Color(0.08f, 0.08f, 0.10f), 28, 42, 22, 28, 58, 34, 36, 56, "arch_h21"),
                R("r07", "Clara (Boston)",      RecruitTier.Bronze, 1, 62,  26000, "Navy tailored sheath, chestnut ponytail & silver chain","No-nonsense paralegal with dry wit.",                   new Color(0.12f, 0.22f, 0.44f), new Color(0.36f, 0.20f, 0.12f), 30, 44, 26, 34, 60, 36, 38, 54, "arch_h22"),
                R("r08", "Mei-Ling (Taipei)",   RecruitTier.Bronze, 2, 63,  28000, "Ivory tailored sheath, side braid & pearl strand",     "Detail-obsessed tea sommelier with poised posture.",     new Color(0.84f, 0.82f, 0.76f), new Color(0.08f, 0.08f, 0.10f), 32, 46, 30, 32, 58, 38, 42, 58, "arch_h23"),
                R("r09", "Ananya (Mumbai)",     RecruitTier.Bronze, 2, 64,  30000, "Plum tailored sheath, glasses & gold pendant",         "Bookish strategist who remembers every guest's job.",    new Color(0.46f, 0.14f, 0.40f), new Color(0.08f, 0.08f, 0.10f), 34, 48, 32, 36, 62, 40, 44, 58, "arch_h24"),
                R("r10", "Eleanor (Edinburgh)", RecruitTier.Bronze, 2, 64,  32000, "Royal-blue sheath, auburn updo, specs & pearl choker", "Prim literature tutor who warms up over whisky.",      new Color(0.14f, 0.24f, 0.50f), new Color(0.56f, 0.24f, 0.12f), 34, 50, 30, 38, 60, 40, 46, 56, "arch_h25"),
                R("r11", "Kurumi (Sapporo)",    RecruitTier.Bronze, 2, 65,  34000, "Dusty-rose tea dress, chestnut bob & pearl strand",    "Gentle bakery sister with comforting small talk.",       new Color(0.68f, 0.36f, 0.42f), new Color(0.38f, 0.20f, 0.12f), 30, 44, 48, 42, 56, 44, 58, 48, "arch_h36"),
                R("r12", "Hanae (Sendai)",      RecruitTier.Bronze, 2, 65,  36000, "Lavender tea dress, chestnut braid & pearl choker",    "Soft-spoken florist who calms stressed executives.",     new Color(0.58f, 0.48f, 0.70f), new Color(0.40f, 0.24f, 0.18f), 32, 46, 46, 40, 58, 42, 60, 50, "arch_h38"),
                R("r13", "Greta (Vienna)",      RecruitTier.Bronze, 2, 66,  38000, "Rosewood tea dress, blonde bob, specs & silk bow",     "Musical conservatory grad with polite Viennese charm.",  new Color(0.68f, 0.34f, 0.42f), new Color(0.84f, 0.74f, 0.46f), 34, 50, 48, 44, 60, 46, 58, 52, "arch_h40"),

                // ============================================================
                // SILVER TIER (14) — Cute, Flashy & Charming Veterans (Max Cap 68..76)
                // ============================================================
                R("r14", "Rosa (Madrid)",       RecruitTier.Silver, 2, 68,  48000, "Warm-amber tea dress, dark waves & gold pendant",      "Lively tapas-bar hostess who keeps laughter flowing.",   new Color(0.78f, 0.48f, 0.18f), new Color(0.10f, 0.08f, 0.10f), 46, 54, 48, 60, 62, 64, 62, 54, "arch_h37"),
                R("r15", "Amina (Dakar)",       RecruitTier.Silver, 2, 69,  52000, "Terracotta tea dress, black side braid & gold choker", "Radiant big-sister figure with effortless warmth.",      new Color(0.82f, 0.52f, 0.42f), new Color(0.08f, 0.08f, 0.10f), 48, 58, 46, 56, 64, 62, 66, 56, "arch_h39"),
                R("r16", "Riko (Fukuoka)",      RecruitTier.Silver, 2, 70,  56000, "Powder-blue babydoll & bolero, black bob & studs",     "Energetic rookie idol fan who charms younger guests.",   new Color(0.46f, 0.68f, 0.90f), new Color(0.08f, 0.08f, 0.10f), 34, 50, 66, 58, 56, 64, 62, 48, "arch_h06"),
                R("r17", "Min-Ji (Seoul)",      RecruitTier.Silver, 3, 70,  60000, "Coral babydoll & bolero, chestnut bob & gold pendant", "Sweet dessert-cafe regular with bright smiles.",         new Color(0.88f, 0.42f, 0.44f), new Color(0.40f, 0.22f, 0.12f), 36, 52, 68, 56, 58, 62, 66, 50, "arch_h07"),
                R("r18", "Linh (HCMC)",         RecruitTier.Silver, 3, 71,  64000, "Mint babydoll & bolero, side braid & pearl choker",    "Polite, quick-footed waitress with soothing voice.",     new Color(0.36f, 0.80f, 0.68f), new Color(0.08f, 0.08f, 0.10f), 36, 56, 66, 52, 62, 58, 66, 56, "arch_h08"),
                R("r19", "Pippa (Brighton)",    RecruitTier.Silver, 3, 71,  68000, "Buttercup babydoll & bolero, blonde bob & silver hoop","Bubbly exchange student who turns tables into parties.",  new Color(0.90f, 0.78f, 0.30f), new Color(0.88f, 0.76f, 0.46f), 38, 54, 68, 66, 60, 70, 60, 50, "arch_h09"),
                R("r20", "Chiyo (Kyoto)",       RecruitTier.Silver, 3, 72,  72000, "Sky-blue babydoll & bolero, auburn bob & silk bow",    "Refined Kyoto sweet-shop daughter with gentle poise.",   new Color(0.52f, 0.72f, 0.92f), new Color(0.56f, 0.24f, 0.12f), 38, 58, 70, 52, 64, 58, 68, 58, "arch_h10"),
                R("r21", "Kiki (Shibuya)",      RecruitTier.Silver, 3, 73,  76000, "Hot-pink mini, platinum twintails & gold chains",      "Flashy Shibuya trendsetter who owns Fever Time.",        new Color(0.78f, 0.16f, 0.56f), new Color(0.88f, 0.84f, 0.86f), 62, 56, 64, 68, 60, 72, 54, 54, "arch_h26"),
                R("r22", "Ploy (Bangkok)",      RecruitTier.Silver, 3, 73,  80000, "Gold mini dress, blonde twintails & gold drops",       "Playful club promoter who upsells premium bottles.",     new Color(0.84f, 0.66f, 0.24f), new Color(0.88f, 0.74f, 0.42f), 64, 60, 62, 66, 64, 72, 58, 56, "arch_h27"),
                R("r23", "Tasha (Atlanta)",     RecruitTier.Silver, 3, 74,  84000, "Teal cutout mini, black twintails & gold chains",      "High-energy dancer who keeps VIP booths buzzing.",       new Color(0.12f, 0.60f, 0.62f), new Color(0.08f, 0.08f, 0.10f), 66, 60, 58, 70, 64, 74, 56, 58, "arch_h28"),
                R("r24", "Yuna-Rae (Incheon)",  RecruitTier.Silver, 3, 74,  88000, "Onyx cutout mini, icy-platinum twintails & silver hoop","Cool K-pop stylist with razor-sharp fashion sense.",    new Color(0.14f, 0.14f, 0.18f), new Color(0.80f, 0.84f, 0.94f), 64, 66, 60, 62, 66, 72, 58, 62, "arch_h29"),
                R("r25", "Bianca (Rio)",        RecruitTier.Silver, 4, 75,  92000, "Magenta cutout mini, auburn twintails & gold chains",  "Carnival spirit—unstoppable charisma during rushes.",    new Color(0.84f, 0.18f, 0.54f), new Color(0.62f, 0.26f, 0.14f), 68, 62, 62, 70, 66, 74, 62, 58, "arch_h30"),
                R("r26", "Soo-Hyun (Gyeongju)", RecruitTier.Silver, 4, 75,  96000, "Indigo kimono, jade kanzashi & pearl drop earrings",   "Graceful heritage guide with calming, royal bearing.",   new Color(0.16f, 0.20f, 0.40f), new Color(0.08f, 0.08f, 0.10f), 50, 70, 48, 44, 70, 52, 68, 70, "arch_h32"),
                R("r27", "Sako (Nagasaki)",     RecruitTier.Silver, 4, 76, 100000, "Blush-pink kimono, chestnut updo & lacquer comb",      "Warm traditional hostess beloved by older patrons.",     new Color(0.88f, 0.58f, 0.68f), new Color(0.38f, 0.22f, 0.14f), 52, 72, 56, 48, 72, 56, 72, 70, "arch_h33"),

                // ============================================================
                // GOLD TIER (13) — Prettiest, Glamorous & Statuesque Aces (Max Cap 78..86)
                // ============================================================
                R("r28", "Tsubaki (Nara)",      RecruitTier.Gold,   4, 78, 118000, "Crimson kimono, black updo & gold kanzashi",           "Poised traditional beauty with classic Ginza grace.",    new Color(0.56f, 0.10f, 0.18f), new Color(0.06f, 0.06f, 0.08f), 62, 76, 50, 48, 74, 58, 74, 76, "arch_h31"),
                R("r29", "Xinyi (Suzhou)",      RecruitTier.Gold,   4, 79, 126000, "Emerald kimono, silver kanzashi & jade drops",         "Serene silk-weaver's daughter with magnetic elegance.",  new Color(0.12f, 0.40f, 0.22f), new Color(0.06f, 0.06f, 0.08f), 62, 78, 52, 50, 76, 60, 76, 76, "arch_h34"),
                R("r30", "Maeve (Dublin)",      RecruitTier.Gold,   4, 79, 134000, "Cobalt kimono, auburn side braid & pearl studs",       "Striking Celtic-Kyoto fusion beauty with sharp wit.",    new Color(0.16f, 0.22f, 0.44f), new Color(0.62f, 0.24f, 0.12f), 64, 76, 54, 60, 76, 66, 74, 74, "arch_h35"),
                R("r31", "Valentina (Milan)",   RecruitTier.Gold,   4, 80, 145000, "Crimson off-shoulder gown, chestnut waves & rubies",   "Sultry runway stunner who commands every VIP table.",    new Color(0.64f, 0.08f, 0.16f), new Color(0.36f, 0.18f, 0.10f), 78, 76, 52, 54, 74, 72, 72, 72, "arch_h16"),
                R("r32", "Reina (Yokohama)",    RecruitTier.Gold,   4, 81, 155000, "Wine off-shoulder gown, black waves & gold choker",    "Confident lounge queen who closes huge champagne.",     new Color(0.46f, 0.06f, 0.16f), new Color(0.06f, 0.06f, 0.08f), 78, 78, 50, 56, 76, 74, 74, 74, "arch_h17"),
                R("r33", "Isabela (CDMX)",      RecruitTier.Gold,   4, 82, 165000, "Royal-violet gown, auburn side braid & silver drops",  "Passionate, glamorous conversationalist with huge heart.",new Color(0.44f, 0.14f, 0.60f), new Color(0.56f, 0.24f, 0.14f), 76, 78, 56, 62, 78, 76, 78, 74, "arch_h18"),
                R("r34", "Jiwon (Daegu)",       RecruitTier.Gold,   4, 82, 175000, "Sapphire off-shoulder gown, platinum waves & choker",  "Cool luxury model with flawless Beauty & Style.",        new Color(0.14f, 0.28f, 0.72f), new Color(0.84f, 0.86f, 0.94f), 76, 80, 58, 56, 78, 74, 74, 78, "arch_h19"),
                R("r35", "Simone (Montreal)",   RecruitTier.Gold,   5, 83, 185000, "Ruby off-shoulder gown, gold headband & pearl choker", "Velvet-voiced jazz diva adored by Mega-Rich VIPs.",      new Color(0.56f, 0.08f, 0.14f), new Color(0.06f, 0.06f, 0.08f), 80, 80, 54, 60, 80, 76, 78, 76, "arch_h20"),
                R("r36", "Svetlana (SPb)",      RecruitTier.Gold,   5, 84, 200000, "Midnight-navy slit gown, platinum bun & silver drops", "Statuesque ballet alumna with icy aristocratic poise.",  new Color(0.08f, 0.12f, 0.30f), new Color(0.90f, 0.90f, 0.92f), 76, 82, 52, 54, 80, 70, 74, 82, "arch_h11"),
                R("r37", "Camila (Sao Paulo)",  RecruitTier.Gold,   5, 84, 215000, "Emerald slit gown, chestnut updo, gold band & chain",  "Sun-kissed supermodel who dazzles the entire floor.",    new Color(0.10f, 0.50f, 0.28f), new Color(0.36f, 0.20f, 0.12f), 80, 82, 58, 64, 80, 78, 78, 78, "arch_h12"),
                R("r38", "Ayaka (Tokyo)",       RecruitTier.Gold,   5, 85, 230000, "Obsidian slit gown, sleek black updo & pearl choker",  "Haughty Ginza legend—second only to Platinum aces.",     new Color(0.12f, 0.12f, 0.16f), new Color(0.06f, 0.06f, 0.08f), 78, 84, 54, 58, 82, 74, 78, 84, "arch_h13"),
                R("r39", "Nadia (Amman)",       RecruitTier.Gold,   5, 85, 245000, "Champagne slit gown, black side braid & gold hoops",   "Regal diplomat's daughter with captivating presence.",   new Color(0.84f, 0.74f, 0.58f), new Color(0.08f, 0.08f, 0.10f), 78, 84, 56, 60, 84, 76, 80, 82, "arch_h14"),
                R("r40", "Freya (Stockholm)",   RecruitTier.Gold,   5, 86, 260000, "Forest-emerald slit gown, blonde bun & silver drops",  "Crowned jewel of the non-Platinum roster (Max Cap 86).",new Color(0.08f, 0.38f, 0.24f), new Color(0.92f, 0.84f, 0.56f), 80, 85, 60, 62, 84, 78, 82, 84, "arch_h15"),
            };
        }

        private static RecruitProfile R(string id, string name, RecruitTier tier, int lv, int maxCap, int cost, string outfit, string bio,
            Color dress, Color hair, int sx, int bt, int ct, int fn, int tk, int pt, int lvStat, int sk, string pKey) =>
            new RecruitProfile
            {
                id = id, displayName = name, tier = tier, startLevel = lv, maxStatCap = maxCap, hireCost = 0, // 0 for testing
                outfitSummary = outfit, bio = bio, fixedDressColor = dress, fixedHairColor = hair,
                sexy = sx, beauty = bt, cute = ct, funny = fn,
                talk = tk, party = pt, love = lvStat, skill = sk, portraitKey = pKey
            };
    }
}
