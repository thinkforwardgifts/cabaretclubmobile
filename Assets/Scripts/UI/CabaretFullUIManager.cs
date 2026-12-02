using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;
using CabaretClub.Hostesses;
using CabaretClub.Monetization;
using CabaretClub.Customization;

namespace CabaretClub.UI
{
    /// <summary>
    /// Connects Unity UI buttons and modals to all meta-game systems:
    /// End-of-Shift Summary (with 2x Rewarded Ad / VIP button), 10 Leagues,
    /// Bar & Smokes Inventory, Club Upgrades, Special Training (! + 3D Date Camera), and Challenges.
    /// </summary>
    public class CabaretFullUIManager : MonoBehaviour
    {
        [Header("Core Managers")]
        public ClubGameManager gameManager;
        public ClubProgressionManager progression;
        public SpecialTrainingManager trainingManager;
        public AdAndIapManager adAndIap;
        public Training3DCameraController trainingCamera;
        public DressUp3DCameraController dressUpCamera;
        public Transform dressUpPreviewHostess;

        [Header("Panels")]
        public GameObject manageModalRoot;
        public HostessRosterPanelUI rosterPanel;
        public TMP_Text manageTitleText;
        public TMP_Text manageBodyText;
        public Button actionPrimaryBtn;
        public TMP_Text actionPrimaryLabel;

        [Header("End-of-Shift Summary")]
        public GameObject summaryModalRoot;
        public TMP_Text summaryBodyText;
        public Button doubleCashAdBtn;
        public Button closeSummaryBtn;

        private int lastShiftRevenue = 0;
        private int dressUpSlotIdx = 0;
        private int recruitIdx = 0;
        private readonly string[] recruitPool = { "Sakura", "Rina", "Haruka", "Ayaka", "Chihiro", "Reiko", "Natsuki", "Kaguya", "Sora", "Mei", "Aoi", "Kana", "Nana", "Yuna", "Rio", "Emi", "Saki", "Momo", "Kurumi", "Akane", "Shiori" };

        private void Awake()
        {
            if (manageModalRoot != null) manageModalRoot.SetActive(false);
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);

            if (gameManager != null)
                gameManager.OnShiftEnded += HandleShiftEnded;

            if (closeSummaryBtn != null)
                closeSummaryBtn.onClick.AddListener(() => { if (summaryModalRoot != null) summaryModalRoot.SetActive(false); });

            if (doubleCashAdBtn != null)
                doubleCashAdBtn.onClick.AddListener(OnDoubleCashClicked);
        }

        private void HandleShiftEnded(float revenue)
        {
            lastShiftRevenue = Mathf.RoundToInt(revenue);
            if (adAndIap != null) adAndIap.OnShiftCompleted();

            if (summaryModalRoot != null) summaryModalRoot.SetActive(true);
            if (summaryBodyText != null && progression != null)
            {
                summaryBodyText.text =
                    $"<b>Shift Revenue:</b> ¥{lastShiftRevenue:N0}\n" +
                    $"<b>Total Club Cash:</b> ¥{progression.clubCash:N0}\n" +
                    $"<b>Club Fans:</b> {progression.totalFans:N0}\n" +
                    $"<b>Best Record:</b> ¥{progression.bestShiftRecord:N0}";
            }

            if (doubleCashAdBtn != null)
                doubleCashAdBtn.interactable = lastShiftRevenue > 0;
        }

        private void OnDoubleCashClicked()
        {
            if (adAndIap == null || progression == null || lastShiftRevenue <= 0) return;
            adAndIap.ShowRewardedAd(RewardedAdType.DoubleShiftCash, () =>
            {
                progression.clubCash += lastShiftRevenue;
                progression.SaveGame();
                if (doubleCashAdBtn != null) doubleCashAdBtn.interactable = false;
                if (summaryBodyText != null)
                    summaryBodyText.text += $"\n<color=#00FF99><b>+¥{lastShiftRevenue:N0} 2x Bonus Claimed!</b></color>";
            });
        }

        public void CloseManage()
        {
            if (manageModalRoot != null) manageModalRoot.SetActive(false);
            if (trainingCamera != null) trainingCamera.ExitDateView();
            if (dressUpCamera != null) dressUpCamera.ExitDressUp();
        }

        public void OpenLeagues()
        {
            if (manageModalRoot == null || progression == null) return;
            manageModalRoot.SetActive(true);
            if (manageTitleText != null) manageTitleText.text = "10 Cabaret Leagues";

            var sb = new StringBuilder();
            RivalLeagueData nextChallenge = null;
            for (int i = 0; i < progression.leagues.Count; i++)
            {
                var l = progression.leagues[i];
                bool prevDone = i == 0 || progression.leagues[i - 1].defeated;
                string status = l.defeated ? "<color=#00FF99>[CONQUERED]</color>" : prevDone ? "<color=#FFD700>[READY]</color>" : "[LOCKED]";
                sb.AppendLine($"{status} {l.leagueTitle} — {l.clubName} (Target: ¥{l.targetRevenue:N0})");
                if (!l.defeated && prevDone && nextChallenge == null)
                    nextChallenge = l;
            }
            if (manageBodyText != null) manageBodyText.text = sb.ToString();

            BindPrimaryAction(nextChallenge != null ? $"Challenge {nextChallenge.clubName}!" : "All 10 Leagues Conquered!", nextChallenge != null, () =>
            {
                gameManager.activeRival = nextChallenge;
                CloseManage();
                gameManager.StartShift();
            });
        }

        public void OpenInventory()
        {
            if (manageModalRoot == null || progression == null) return;
            manageModalRoot.SetActive(true);
            if (manageTitleText != null) manageTitleText.text = $"Bar & Smokes (Cash: ¥{progression.clubCash:N0})";

            var sb = new StringBuilder();
            InventoryItem nextItem = null;
            foreach (var item in progression.inventory)
            {
                string st = item.unlocked ? $"Stock: {item.stock} (Sells ¥{item.sellPrice:N0})" : $"LOCKED (Unlock ¥{item.unlockCost:N0})";
                sb.AppendLine($"• <b>{item.itemName}</b> [{item.category}] — {st}");
                if (nextItem == null && (!item.unlocked || item.stock < 5))
                    nextItem = item;
            }
            if (manageBodyText != null) manageBodyText.text = sb.ToString();

            if (nextItem != null && !nextItem.unlocked)
            {
                BindPrimaryAction($"Unlock {nextItem.itemName} (¥{nextItem.unlockCost:N0})", progression.clubCash >= nextItem.unlockCost, () =>
                {
                    progression.clubCash -= nextItem.unlockCost;
                    nextItem.unlocked = true;
                    nextItem.stock += 5;
                    progression.SaveGame();
                    OpenInventory();
                });
            }
            else if (nextItem != null)
            {
                int cost = nextItem.unitCost * 5;
                BindPrimaryAction($"Buy +5 {nextItem.itemName} (¥{cost:N0})", progression.clubCash >= cost, () =>
                {
                    progression.clubCash -= cost;
                    nextItem.stock += 5;
                    progression.SaveGame();
                    OpenInventory();
                });
            }
            else
            {
                BindPrimaryAction("All Bar & Smokes Stocked!", false, null);
            }
        }

        public void OpenClubUpgrades()
        {
            if (manageModalRoot == null || progression == null) return;
            manageModalRoot.SetActive(true);
            if (manageTitleText != null) manageTitleText.text = $"Club Upgrades (Cash: ¥{progression.clubCash:N0})";

            var sb = new StringBuilder();
            ClubUpgradeItem nextUp = null;
            foreach (var u in progression.clubUpgrades)
            {
                sb.AppendLine($"• <b>{u.upgradeName}</b> Lv.{u.level}/{u.maxLevel} — {u.description}");
                if (!u.IsMaxed && nextUp == null) nextUp = u;
            }
            if (manageBodyText != null) manageBodyText.text = sb.ToString();

            if (nextUp != null)
            {
                int cost = nextUp.NextCost;
                BindPrimaryAction($"Upgrade {nextUp.upgradeName} (¥{cost:N0})", progression.clubCash >= cost, () =>
                {
                    progression.clubCash -= cost;
                    nextUp.level++;
                    progression.SaveGame();
                    OpenClubUpgrades();
                });
            }
            else
            {
                BindPrimaryAction("All Club Upgrades MAXED!", false, null);
            }
        }

        public void OpenTrainingDate()
        {
            if (manageModalRoot == null) return;
            manageModalRoot.SetActive(true);
            if (trainingCamera != null) trainingCamera.EnterDateView();
            if (manageTitleText != null) manageTitleText.text = "Special Training (3D Date View)";
            var ace = gameManager != null && gameManager.roster.Count > 0 ? gameManager.roster[0] : null;
            if (manageBodyText != null && ace != null)
            {
                manageBodyText.text =
                    $"<b>☕ Cozy Jazz Cafe — {ace.displayName}</b>\n" +
                    $"Service Stats: Talk {ace.stats.talk} · Party {ace.stats.party} · Love {ace.stats.love} · Skill {ace.stats.skill}\n\n" +
                    $"\"{ace.displayName}: Manager, how should I win over tough VIP guests tonight?\"";
            }
            BindPrimaryAction("Coach: \"Anticipate their favorite drink!\" (+12 Skill)", ace != null, () =>
            {
                if (ace != null)
                {
                    ace.stats.skill = Mathf.Min(200, ace.stats.skill + 12);
                    ace.stats.love = Mathf.Min(200, ace.stats.love + 8);
                    progression?.SaveGame();
                }
                CloseManage();
            });
        }

        public void OpenLineup()
        {
            if (rosterPanel != null)
            {
                if (manageModalRoot != null) manageModalRoot.SetActive(false);
                rosterPanel.OpenRoster();
                return;
            }
            if (manageModalRoot == null || gameManager == null) return;
            manageModalRoot.SetActive(true);
            if (manageTitleText != null) manageTitleText.text = "Shift Lineup & Fatigue";
            var sb = new StringBuilder();
            HostessData firstLow = null;
            foreach (var h in gameManager.roster)
            {
                string cond = h.currentStamina < 40f ? "<color=#FF4466>[TIRED]</color>" : "<color=#00FF99>[GOOD]</color>";
                sb.AppendLine($"• <b>{h.displayName}</b> Lv.{h.level} — Stamina: {Mathf.RoundToInt(h.currentStamina)}/{Mathf.RoundToInt(h.maxStamina)} {cond}");
                if (h.currentStamina < 40f && firstLow == null) firstLow = h;
            }
            if (manageBodyText != null) manageBodyText.text = sb.ToString();
            BindPrimaryAction(firstLow != null ? $"Spa Rest {firstLow.displayName} (Ad/VIP)" : "All Hostesses Ready!", firstLow != null, () =>
            {
                adAndIap?.ShowRewardedAd(RewardedAdType.InstantSpaRecovery, () =>
                {
                    foreach (var h in gameManager.roster) h.currentStamina = h.maxStamina;
                    OpenLineup();
                });
            });
        }

        public void OpenRecruit()
        {
            if (manageModalRoot == null || progression == null) return;
            manageModalRoot.SetActive(true);
            if (manageTitleText != null) manageTitleText.text = $"Recruit Hostesses (Cash: ¥{progression.clubCash:N0})";
            if (manageBodyText != null)
                manageBodyText.text =
                    "<b>Scouting Pool (In-Game ¥):</b>\n" +
                    "• Bronze (Sora, Mei, Aoi, Kana): ¥4,000 – ¥7,000\n" +
                    "• Silver (Rina, Nana, Yuna, Haruka, Rio, Emi, Saki, Ayaka): ¥12,000 – ¥25,000\n" +
                    "• Gold (Momo, Chihiro, Kurumi, Akane, Shiori): ¥32,000 – ¥50,000\n" +
                    "• Platinum: Sakura (¥15k), Natsuki (¥30k + League 3), Reiko (¥45k), Kaguya (¥80k + League 10)";
            string nextName = recruitPool[recruitIdx % recruitPool.Length];
            int cost = 12000 + (recruitIdx % 5) * 8000;
            BindPrimaryAction($"Hire {nextName} (¥{cost:N0})", progression.clubCash >= cost, () =>
            {
                progression.clubCash -= cost;
                gameManager.roster.Add(new HostessData { id = $"hos_{gameManager.roster.Count + 1}", displayName = nextName, level = 1 });
                recruitIdx++;
                progression.SaveGame();
                OpenRecruit();
            });
        }

        public void OpenDressUp()
        {
            if (manageModalRoot == null || gameManager == null) return;
            manageModalRoot.SetActive(true);
            var slot = (DressUp3DSlot)(dressUpSlotIdx % 10);
            if (dressUpCamera != null && dressUpPreviewHostess != null)
            {
                dressUpCamera.EnterDressUp(dressUpPreviewHostess);
                dressUpCamera.SetFocus(slot);
            }
            if (manageTitleText != null) manageTitleText.text = $"Platinum Dress-Up — {slot} (3D Zoom)";
            var ace = gameManager.roster.Count > 0 ? gameManager.roster[0] : null;
            if (manageBodyText != null && ace != null)
            {
                manageBodyText.text =
                    $"<b>Customizing: {ace.displayName} (Platinum) · Category: {slot}</b>\n" +
                    $"Sexy: {ace.stats.sexy} · Beauty: {ace.stats.beauty} · Cute: {ace.stats.cute}\n" +
                    $"Funny: {ace.stats.funny} · Classy: {ace.stats.classy} · Wild: {ace.stats.wild}\n\n" +
                    "Tap below to equip & zoom to the next category (Dress, Hair, Tiara, Makeup, Glasses, Earrings, Necklace, Arm, Stockings, Heels)!";
            }
            BindPrimaryAction($"Equip {slot} & Next Category (¥8,000)", progression != null && progression.clubCash >= 8000 && ace != null, () =>
            {
                progression.clubCash -= 8000;
                ace.stats.sexy = Mathf.Clamp(ace.stats.sexy + 8, 0, 100);
                ace.stats.beauty = Mathf.Clamp(ace.stats.beauty + 8, 0, 100);
                ace.stats.cute = Mathf.Clamp(ace.stats.cute - 4, 0, 100);
                dressUpSlotIdx++;
                progression.SaveGame();
                OpenDressUp();
            });
        }

        public void OpenVipStore()
        {
            if (manageModalRoot == null || adAndIap == null) return;
            manageModalRoot.SetActive(true);
            bool owned = adAndIap.IsAdFree;
            if (manageTitleText != null) manageTitleText.text = $"KING OF CABARET — STORE (Cash: ¥{progression?.clubCash ?? 0:N0})";
            if (manageBodyText != null)
            {
                manageBodyText.text =
                    "<b>1. VIP Expansion ($3.99 One-Time):</b>\n" +
                    "• Remove All Ads + Unlock 12 Tables + Instant 2x & Spa Perks\n\n" +
                    "<b>2. Club Cash Packs (In-App Purchase):</b>\n" +
                    "• Starter Roll: +¥50,000 ($0.99)\n" +
                    "• High-Roller Stack: +¥200,000 ($2.99)\n" +
                    "• Syndicate Vault: +¥1,000,000 ($9.99)";
            }
            BindPrimaryAction(owned ? "Buy +¥200,000 Cash Pack ($2.99)" : "Unlock VIP ($3.99) & +¥50,000", true, () =>
            {
                if (!owned)
                {
                    adAndIap.PurchaseNoAdsAnd12Tables();
                    adAndIap.PurchaseCashPack(50000, "vip_starter_bonus");
                    gameManager?.ConfigureActiveTables();
                }
                else
                {
                    adAndIap.PurchaseCashPack(200000, "cash_pack_medium");
                }
                OpenVipStore();
            });
        }

        private void BindPrimaryAction(string label, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            if (actionPrimaryLabel != null) actionPrimaryLabel.text = label;
            if (actionPrimaryBtn == null) return;
            actionPrimaryBtn.onClick.RemoveAllListeners();
            actionPrimaryBtn.interactable = interactable;
            if (onClick != null) actionPrimaryBtn.onClick.AddListener(onClick);
        }
    }
}
