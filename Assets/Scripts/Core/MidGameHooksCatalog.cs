using System;
using System.Collections.Generic;
using UnityEngine;

namespace CabaretClub.Core
{
    public class RivalBossGimmickDef
    {
        public string leagueId;
        public string gimmickName;
        public string shortDesc;
        public string tauntLine;
        public string voiceResourcePath;

        public float spawnIntervalMult = 1f;
        public float moodDecayMult = 1f;
        public float staminaDrainOutsideFeverMult = 1f;
        public float feverChargeMult = 1f;
        public float vipWeightBonus = 0f;
        public float requestFreqMult = 1f;
        public float greatMatchSpendMult = 1f;
        public float mismatchSpendMult = 1f;
        public float signalBonusTipMult = 1f;
        public float troubleRateMult = 1f;
        public float patienceDrainMult = 1f;
        public float feverDrainOnWalkout = 0f;
        public bool isRotatingPhases = false;
    }

    public class OfficeRumorEventDef
    {
        public string id;
        public string title;
        public string body;
        public string acceptLabel;
        public string acceptDetail;
        public string declineLabel;
        public string declineDetail;
        public int acceptYenCost;
        public int acceptFansGain;
        public int acceptStaminaDeltaTop;
        public int acceptStaminaDeltaAll;
        public float nextShiftSpendBonus;
        public float nextShiftFeverBonus;
        public float nextShiftVipBonus;
        public float nextShiftStaminaPenalty;
        public int declineStaminaDeltaTop;
        public int declineStaminaDeltaAll;
        public int declineCashGain;
    }

    public class HeadlinerBondBeat
    {
        public int levelRequired;
        public string title;
        public string rewardLabel;
        public string[] lines;
    }

    /// <summary>
    /// Centralized data & runtime modifiers for Cabaret King Mid-Game Hooks:
    /// - 10 District Rival Boss Gimmicks (r1..r10) + voiced pre-shift taunts
    /// - Shift 10+ Between-Shift Office Rumor Events & next-shift modifiers
    /// - Shift 15+ Gold-Jacket Mystery VIP state & QA override
    /// - Headliner in-shift 1-liners & Bond Lv 10/20/30 milestones + passive perks
    /// </summary>
    public static class MidGameHooksCatalog
    {
        // Next-shift Office Rumor Event modifiers (consumed when shift ends)
        public static float NextShiftSpendMult = 1f;
        public static float NextShiftFeverMult = 1f;
        public static float NextShiftVipBonus = 0f;
        public static float NextShiftStaminaMult = 1f;
        public static string ActiveOfficeEventLabel = null;

        // Shift 15+ Gold-Jacket Mystery VIP controls
        public static bool ForceGoldenCriticNextShift = false;
        public static bool GoldenCriticAppearedLastShift = false;

        public static void ClearNextShiftOfficeModifiers()
        {
            NextShiftSpendMult = 1f;
            NextShiftFeverMult = 1f;
            NextShiftVipBonus = 0f;
            NextShiftStaminaMult = 1f;
            ActiveOfficeEventLabel = null;
        }

        public static readonly RivalBossGimmickDef[] RivalGimmicks =
        {
            new RivalBossGimmickDef {
                leagueId = "r1",
                gimmickName = "BACKSTREET RUSH",
                shortDesc = "+22% faster guest arrivals",
                tauntLine = "Think your rookie lounge can handle Kabukicho's rush? Let's see your floor survive a real crowd!",
                voiceResourcePath = "Audio/Voices/Rival_r1_Taunt",
                spawnIntervalMult = 0.78f,
                troubleRateMult = 1.20f
            },
            new RivalBossGimmickDef {
                leagueId = "r2",
                gimmickName = "SHORT-FUSE CROWD",
                shortDesc = "+25% faster mood decay — seat fast!",
                tauntLine = "Ikebukuro regulars hate waiting. Blink once and they're walking straight back to Club Neon!",
                voiceResourcePath = "Audio/Voices/Rival_r2_Taunt",
                moodDecayMult = 1.25f,
                patienceDrainMult = 1.15f
            },
            new RivalBossGimmickDef {
                leagueId = "r3",
                gimmickName = "VOGUE CRITIC STANDARDS",
                shortDesc = "Great Match +25% spend · Mismatch -20%",
                tauntLine = "Shibuya only pays for real presence. Put the wrong girl at a VIP booth and watch them walk.",
                voiceResourcePath = "Audio/Voices/Rival_r3_Taunt",
                greatMatchSpendMult = 1.25f,
                mismatchSpendMult = 0.80f,
                moodDecayMult = 1.10f
            },
            new RivalBossGimmickDef {
                leagueId = "r4",
                gimmickName = "EXECUTIVE DEMANDING SERVICE",
                shortDesc = "+40% hand signals · +30% signal tip bonus",
                tauntLine = "Shinbashi directors expect perfection the second their glass dips. Keep up—or close your doors.",
                voiceResourcePath = "Audio/Voices/Rival_r4_Taunt",
                requestFreqMult = 0.65f,
                signalBonusTipMult = 1.30f
            },
            new RivalBossGimmickDef {
                leagueId = "r5",
                gimmickName = "ENDURANCE GAUNTLET",
                shortDesc = "+30% stamina drain outside Champagne Time",
                tauntLine = "My regulars drink 'til sunrise. Let's see how long your cast lasts before they collapse!",
                voiceResourcePath = "Audio/Voices/Rival_r5_Taunt",
                staminaDrainOutsideFeverMult = 1.30f,
                troubleRateMult = 1.25f
            },
            new RivalBossGimmickDef {
                leagueId = "r6",
                gimmickName = "HIGH-ROLLER SURGE",
                shortDesc = "+35% VIP/Wealthy wave · +15% mood decay",
                tauntLine = "Welcome to Roppongi's big leagues. These whales tip in millions—if you can actually entertain them.",
                voiceResourcePath = "Audio/Voices/Rival_r6_Taunt",
                vipWeightBonus = 0.35f,
                moodDecayMult = 1.15f
            },
            new RivalBossGimmickDef {
                leagueId = "r7",
                gimmickName = "CHAMPAGNE TAX",
                shortDesc = "-25% Champagne Time gauge fill",
                tauntLine = "Flashy tricks won't sway Akasaka's elite. Earn every yen through pure discipline.",
                voiceResourcePath = "Audio/Voices/Rival_r7_Taunt",
                feverChargeMult = 0.75f,
                patienceDrainMult = 1.25f,
                feverDrainOnWalkout = 0.06f
            },
            new RivalBossGimmickDef {
                leagueId = "r8",
                gimmickName = "ATELIER PERFECTIONISM",
                shortDesc = "Faster signals · +30% Great Match spend",
                tauntLine = "Aoyama is an art gallery, not a tavern. One clumsy mistake and the whole room notices.",
                voiceResourcePath = "Audio/Voices/Rival_r8_Taunt",
                requestFreqMult = 0.78f,
                greatMatchSpendMult = 1.30f,
                mismatchSpendMult = 0.85f,
                feverDrainOnWalkout = 0.08f
            },
            new RivalBossGimmickDef {
                leagueId = "r9",
                gimmickName = "GINZA DOUBLE PRESSURE",
                shortDesc = "+25% VIP wave & +20% stamina drain",
                tauntLine = "You've made it to Chuo-Dori. Now let's see if your girls can survive Ginza's real whales.",
                voiceResourcePath = "Audio/Voices/Rival_r9_Taunt",
                vipWeightBonus = 0.25f,
                staminaDrainOutsideFeverMult = 1.20f,
                troubleRateMult = 1.30f,
                patienceDrainMult = 1.20f,
                feverDrainOnWalkout = 0.08f
            },
            new RivalBossGimmickDef {
                leagueId = "r10",
                gimmickName = "SOVEREIGN CROWN GAUNTLET",
                shortDesc = "Rotating VIP / Service / Fever pressure · +35% Great Match",
                tauntLine = "Everything in Tokyo leads to this penthouse. Show me you deserve the title of Cabaret King!",
                voiceResourcePath = "Audio/Voices/Rival_r10_Taunt",
                vipWeightBonus = 0.25f,
                moodDecayMult = 1.18f,
                staminaDrainOutsideFeverMult = 1.20f,
                greatMatchSpendMult = 1.35f,
                troubleRateMult = 1.35f,
                patienceDrainMult = 1.30f,
                feverDrainOnWalkout = 0.10f,
                isRotatingPhases = true
            }
        };

        public static RivalBossGimmickDef GetRivalGimmick(string leagueId)
        {
            if (string.IsNullOrEmpty(leagueId)) return null;
            for (int i = 0; i < RivalGimmicks.Length; i++)
                if (RivalGimmicks[i].leagueId == leagueId) return RivalGimmicks[i];
            return null;
        }

        public static readonly OfficeRumorEventDef[] OfficeEvents =
        {
            new OfficeRumorEventDef {
                id = "ev_magazine",
                title = "MIDNIGHT MAGAZINE SHOOT",
                body = "Ginza Vogue wants an exclusive midnight cover shoot with your top Headliner before doors open.",
                acceptLabel = "ACCEPT SHOOT",
                acceptDetail = "+180 Club Fans · Top Headliner -20 Stamina",
                declineLabel = "LET HER REST",
                declineDetail = "Top Headliner recovers +25 Stamina",
                acceptFansGain = 180,
                acceptStaminaDeltaTop = -20,
                declineStaminaDeltaTop = 25
            },
            new OfficeRumorEventDef {
                id = "ev_champagne",
                title = "CHAMPAGNE DISTRIBUTOR SHOWCASE",
                body = "A French vintage importer offers to feature rare bottles on your floor tonight for an upfront fee.",
                acceptLabel = "SPONSOR (¥35,000)",
                acceptDetail = "+35% Guest Spend on next shift",
                declineLabel = "PASS TONIGHT",
                declineDetail = "Keep your Yen · Normal shift",
                acceptYenCost = 35000,
                nextShiftSpendBonus = 0.35f
            },
            new OfficeRumorEventDef {
                id = "ev_scout",
                title = "RIVAL SCOUT RUMOR",
                body = "Word is out that rival VIP regulars are curious about your club. Open a high-roller preview?",
                acceptLabel = "HOST VIP PREVIEW",
                acceptDetail = "+30% Wealthy/VIP wave · +15% stamina drain",
                declineLabel = "KEEP LOW-KEY",
                declineDetail = "Normal guest mix · All cast +10 Stamina",
                nextShiftVipBonus = 0.30f,
                nextShiftStaminaPenalty = 0.15f,
                declineStaminaDeltaAll = 10
            },
            new OfficeRumorEventDef {
                id = "ev_sommelier",
                title = "GUEST GINZA SOMMELIER",
                body = "A renowned sommelier is free for one night and offers to supercharge your Champagne Time service.",
                acceptLabel = "HIRE (¥25,000)",
                acceptDetail = "+25% faster Champagne Time charge next shift",
                declineLabel = "DECLINE",
                declineDetail = "Save Yen · Normal shift",
                acceptYenCost = 25000,
                nextShiftFeverBonus = 0.25f
            },
            new OfficeRumorEventDef {
                id = "ev_toast",
                title = "BACKSTAGE MORALE TOAST",
                body = "Your cast has been working hard. Treat everyone to a pre-shift banquet or pocket the house tip jar?",
                acceptLabel = "TREAT CAST (¥20,000)",
                acceptDetail = "All Headliners +30 Stamina & rested",
                declineLabel = "HOUSE TIP JAR",
                declineDetail = "+¥15,000 cash immediately",
                acceptYenCost = 20000,
                acceptStaminaDeltaAll = 30,
                declineCashGain = 15000
            }
        };

        // Headliner in-shift non-blocking 1-liners
        public static string GetGreatMatchLine(string hostessId) => hostessId switch
        {
            "hos_01" or "h1" => "Ooh, my favorite kind of guest! Leave this booth to me!",
            "hos_02" or "h2" => "A refined pairing. He'll remember tonight for a long time.",
            "hos_03" or "h3" => "Instant chemistry! Watch the tips roll in!",
            "hos_04" or "h4" => "High standards? Good. Pour the vintage champagne.",
            "hos_05" or "h5" => "He's smiling already! I'll keep him happy all night!",
            "hos_06" or "h6" => "Sharp conversation coming right up—consider him won over.",
            "hos_07" or "h7" => "Now that's my crowd! Time to turn up the charm!",
            "hos_08" or "h8" => "Like moonlight on crystal... I'll handle him effortlessly.",
            _                => "Great match—I've got this table covered!"
        };

        public static string GetFeverLine(string hostessId) => hostessId switch
        {
            "hos_01" or "h1" => "CHAMPAGNE TIME! Let's light up the entire floor!",
            "hos_02" or "h2" => "Raise every glass—this is Ginza at its finest!",
            "hos_03" or "h3" => "WOOHOO! Pop the corks, it's party time!",
            "hos_04" or "h4" => "Watch closely—this is how a Queen commands the room.",
            "hos_05" or "h5" => "Sparkles everywhere! Keep the cheers going!",
            "hos_06" or "h6" => "Every booth is locked in—let's break the house record!",
            "hos_07" or "h7" => "All eyes on us! Let's make tonight legendary!",
            "hos_08" or "h8" => "Golden hour in midnight Tokyo... toast with us!",
            _                => "CHAMPAGNE TIME! Let's make tonight unforgettable!"
        };

        // Bond Milestones (Lv 10 / Lv 20 / Lv 30) & Permanent Passives
        public static float GetHostessBondSpendMult(HostessData h)
        {
            if (h == null) return 1f;
            return h.level >= 10 ? 1.05f : 1f;
        }

        public static float GetHostessBondFeverMult(HostessData h)
        {
            if (h == null) return 1f;
            return h.level >= 20 ? 1.08f : 1f;
        }

        public static float GetHostessBondStaminaMult(HostessData h)
        {
            if (h == null) return 1f;
            return h.level >= 20 ? 0.90f : 1f;
        }

        public static float GetHostessBondVipTipMult(HostessData h)
        {
            if (h == null) return 1f;
            return h.level >= 30 ? 1.12f : 1f;
        }

        public static HeadlinerBondBeat GetBondBeat(string hostessId, string displayName, int tierLevel)
        {
            string n = string.IsNullOrEmpty(displayName) ? "Headliner" : displayName;
            string hid = hostessId ?? "";
            int idx = hid.EndsWith("01") || hid == "h1" ? 1 :
                      hid.EndsWith("02") || hid == "h2" ? 2 :
                      hid.EndsWith("03") || hid == "h3" ? 3 :
                      hid.EndsWith("04") || hid == "h4" ? 4 :
                      hid.EndsWith("05") || hid == "h5" ? 5 :
                      hid.EndsWith("06") || hid == "h6" ? 6 :
                      hid.EndsWith("07") || hid == "h7" ? 7 :
                      hid.EndsWith("08") || hid == "h8" ? 8 : 0;

            if (tierLevel == 10)
            {
                string[] lines10 = idx switch
                {
                    1 => new[] {
                        $"{n}: \"Everyone thinks smiling for three hours straight is the hard part. It isn't—it's walking out to an empty lobby alone.\"",
                        $"{n}: \"You stayed until I counted the last tip tray tonight, Manager. Nobody's done that since my old boss retired.\"",
                        $"{n}: \"We're taking Kabukicho first, then Ginza. Let's make sure every district remembers our name.\""
                    },
                    2 => new[] {
                        $"{n}: \"Do you take your matcha whisked light or ceremonial, Manager? My family's Kyoto ryokan taught me patience.\"",
                        $"{n}: \"Every cabaret booth deserves the same quiet grace as a tea room—even when the neon outside gets loud.\"",
                        $"{n}: \"With you guarding the floor, I never feel out of place here.\""
                    },
                    3 => new[] {
                        $"{n}: \"Phew... extra chashu ramen tastes ten times better when you're not doing idol poses!\"",
                        $"{n}: \"Honestly? I get terrified whenever a VIP's mood drops—like I failed an encore.\"",
                        $"{n}: \"Thanks for catching my hand signals so fast. We're gonna light up Ikebukuro!\""
                    },
                    4 => new[] {
                        $"{n}: \"A half-poured bottle of Dom tells you everything about a club's discipline, Manager.\"",
                        $"{n}: \"I've watched sharper talkers than you sink their clubs on sloppy books. You're different—you actually count every yen.\"",
                        $"{n}: \"Keep that standard, and I'll bring you the highest spenders in Tokyo.\""
                    },
                    5 => new[] {
                        $"{n}: \"Good thing I brought a spare umbrella—nobody should walk home alone in this Shinjuku rain.\"",
                        $"{n}: \"One of my regulars only came in tonight because his daughter moved abroad. Sometimes listening is worth more than champagne.\"",
                        $"{n}: \"You built a lounge where people actually feel seen, Manager.\""
                    },
                    6 => new[] {
                        $"{n}: \"Look at these bar margins: Vintage Wine and Gold Tequila carry double the profit per pour of house mixers.\"",
                        $"{n}: \"Most managers guess. You actually read the numbers and rotate the bench before anyone burns out.\"",
                        $"{n}: \"That's why I'm betting my career on your floor.\""
                    },
                    7 => new[] {
                        $"{n}: \"Stage lights feel cold when nobody's in the seats... thank you for staying for my soundcheck.\"",
                        $"{n}: \"Critics keep calling me 'untouchable,' but half the time I just wish guests felt comfortable enough to laugh.\"",
                        $"{n}: \"Keep pairing me with warm tables—I'll show Tokyo a whole new side.\""
                    },
                    8 => new[] {
                        $"{n}: \"Here's my late-night sketchbook—three new silhouettes and jewel palettes for the Dressing Room.\"",
                        $"{n}: \"Aoyama thinks cabaret fashion is just noise, but we're about to make them copy our runway.\"",
                        $"{n}: \"Pick my next look tomorrow, Manager—let's turn heads!\""
                    },
                    _ => new[] {
                        $"{n}: \"I've been watching how you read the room—you always put me where I shine brightest.\"",
                        $"{n}: \"Guests are starting to ask for me by name now. Count on me for even bigger tabs!\""
                    }
                };
                return new HeadlinerBondBeat
                {
                    levelRequired = 10,
                    title = $"BOND LV.10 · {n.ToUpperInvariant()} — RISING STAR",
                    rewardLabel = "PERMANENT PERK UNLOCKED: +5% Table Spend",
                    lines = lines10
                };
            }
            if (tierLevel == 20)
            {
                string[] lines20 = idx switch
                {
                    1 => new[] {
                        $"{n}: \"Kanzaki's scout left this gold card on my dressing mirror—double guarantee, private driver.\"",
                        $"{n}: \"I tore it in half before you walked in. I'm not looking for a safety net anymore, Manager.\""
                    },
                    2 => new[] {
                        $"{n}: \"That rowdy executive mocked traditional manners tonight... thank you for stepping in before I lost my composure.\"",
                        $"{n}: \"Grace doesn't mean weakness. Next rush, watch me command that entire wing.\""
                    },
                    3 => new[] {
                        $"{n}: \"My voice almost gave out at table four... good thing you rotated me to the bench right before Fever Time.\"",
                        $"{n}: \"You taught me it's not about talking nonstop—it's reading their eyes.\""
                    },
                    4 => new[] {
                        $"{n}: \"That man in the foyer tonight was my old partner from Club Imperial—the one who embezzled our payroll.\"",
                        $"{n}: \"Watching him choke when he saw our ledger... thank you for running a club I never have to doubt.\""
                    },
                    5 => new[] {
                        $"{n}: \"I tried to fix every table alone and nearly collapsed. You reminded me we're a whole team.\"",
                        $"{n}: \"Next rush, I'll trust the floor and save my spark for Champagne Time!\""
                    },
                    6 => new[] {
                        $"{n}: \"That 'Golden Critic' had a rival plant whisper in his ear before sitting down—good thing we swapped booths in time.\"",
                        $"{n}: \"Two steps ahead, just how I like it.\""
                    },
                    7 => new[] {
                        $"{n}: \"That nervous apprentice stammered through his whole order... and when I poured him simple Junmai Sake, he smiled for the first time.\"",
                        $"{n}: \"Maybe warmth beats perfection after all.\""
                    },
                    8 => new[] {
                        $"{n}: \"That Aoyama buyer called our lounge 'flashy'—until every single VIP booth sold out before midnight!\"",
                        $"{n}: \"Now they're begging to dress our headliners.\""
                    },
                    _ => new[] {
                        $"{n}: \"With you backing me up, I don't even feel tired during the midnight rush anymore.\"",
                        $"{n}: \"Let's keep our momentum unstoppable—Champagne Time is ours!\""
                    }
                };
                return new HeadlinerBondBeat
                {
                    levelRequired = 20,
                    title = $"BOND LV.20 · {n.ToUpperInvariant()} — GINZA CONFIDANTE",
                    rewardLabel = "PERMANENT PERK UNLOCKED: +8% Champagne Charge & -10% Stamina Drain",
                    lines = lines20
                };
            }
            string[] lines30 = idx switch
            {
                1 => new[] {
                    $"{n}: \"Look down at Chuo-dori from this terrace, Manager. Six dusty booths and a flickering neon sign—that's where we started.\"",
                    $"{n}: \"When we step onto Mizuno's penthouse floor, pour our finest Dom Champagne. Tonight, we aren't challengers anymore.\""
                },
                2 => new[] {
                    $"{n}: \"Under these late-night cherry blossoms, my family's debt is finally paid in full.\"",
                    $"{n}: \"Let's bring Kyoto grace to the summit of Ginza together.\""
                },
                3 => new[] {
                    $"{n}: \"Turn up the mirrorball! Tonight's Champagne Time is going to shake every chandelier in Tokyo!\"",
                    $"{n}: \"Thank you for never letting my spark fade, Manager!\""
                },
                4 => new[] {
                    $"{n}: \"Level 30... the absolute pinnacle of Ginza nightlife. Every whale in Tokyo asks for our VIP room now.\"",
                    $"{n}: \"You're the only partner I'd ever trust with the keys to this empire.\""
                },
                5 => new[] {
                    $"{n}: \"I sewed this lucky charm for your jacket pocket. No matter how wild the rush gets, this club is home.\"",
                    $"{n}: \"Let's win the Grand Prix for everyone who believed in us!\""
                },
                6 => new[] {
                    $"{n}: \"Cuban cigars, aged whisky, and an undefeated ledger. Backing you was the highest-yield bet in Tokyo.\"",
                    $"{n}: \"Checkmate, Mizuno.\""
                },
                7 => new[] {
                    $"{n}: \"Step into the spotlight with me tonight—not on a pedestal, but right beside the guests.\"",
                    $"{n}: \"Every toast in Ginza belongs to us!\""
                },
                8 => new[] {
                    $"{n}: \"Like moonlight on crystal... our style, our cast, and our floor are untouchable now.\"",
                    $"{n}: \"Let's claim the Crown of Ginza!\""
                },
                _ => new[] {
                    $"{n}: \"There's only one club—and one manager—worth wearing this Diamond Crown for.\"",
                    $"{n}: \"Thank you for believing in me, Cabaret King. Now let's rule Tokyo together!\""
                }
            };
            return new HeadlinerBondBeat
            {
                levelRequired = 30,
                title = $"BOND LV.30 · {n.ToUpperInvariant()} — DIAMOND CROWN FINALE",
                rewardLabel = "PERMANENT PERK UNLOCKED: +12% VIP & Mega-Rich Tip Bonus",
                lines = lines30
            };
        }
    }
}
