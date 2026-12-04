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
        private EndShiftLedgerView endShiftLedgerView;
        private int dressUpHostessIdx = 0;
        private int dressUpSlotIdx = 0;
        private int dressUpItemIdx = 0;
        private int recruitIdx = 0;
        private GameObject subNavRow;
        private GameObject visualPreviewRoot;
        private Image previewPortraitImg;
        private Image previewBorderImg;
        private Image previewSwatchImg;
        private readonly DressUp3DSlot[] dressUpSlots = {
            DressUp3DSlot.Dress, DressUp3DSlot.Hairstyle, DressUp3DSlot.Makeup,
            DressUp3DSlot.Tiara, DressUp3DSlot.Glasses, DressUp3DSlot.Earrings, DressUp3DSlot.Necklace
        };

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

            if (summaryModalRoot != null)
            {
                summaryModalRoot.SetActive(true);
                if (endShiftLedgerView == null)
                    endShiftLedgerView = new EndShiftLedgerView(summaryModalRoot, doubleCashAdBtn, closeSummaryBtn, OnSummaryClosed);
                endShiftLedgerView.Show(gameManager, progression, 0);
            }

            if (doubleCashAdBtn != null)
            {
                int doubleTarget = gameManager != null && gameManager.lastShiftNetProfit > 0
                    ? gameManager.lastShiftNetProfit
                    : lastShiftRevenue;
                doubleCashAdBtn.interactable = doubleTarget > 0;
            }
        }

        private void OnSummaryClosed()
        {
            if (rosterPanel != null && rosterPanel.gameObject.activeInHierarchy)
                rosterPanel.OpenRoster();
        }

        private void OnDoubleCashClicked()
        {
            int doubleAmt = gameManager != null && gameManager.lastShiftNetProfit > 0
                ? gameManager.lastShiftNetProfit
                : lastShiftRevenue;
            if (adAndIap == null || progression == null || doubleAmt <= 0) return;
            adAndIap.ShowRewardedAd(RewardedAdType.DoubleShiftCash, () =>
            {
                progression.clubCash += doubleAmt;
                progression.SaveGame();
                if (doubleCashAdBtn != null) doubleCashAdBtn.interactable = false;
                endShiftLedgerView?.ShowDoubleBonusClaimed(doubleAmt);
            });
        }

        public void CloseManage()
        {
            ClearSubNav();
            if (manageModalRoot != null) manageModalRoot.SetActive(false);
            if (trainingCamera != null) trainingCamera.ExitDateView();
            if (dressUpCamera != null) dressUpCamera.ExitDressUp();
        }

        public void OpenLeagues()
        {
            ClearSubNav();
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

        private void ClearSubNav()
        {
            if (subNavRow != null) { Destroy(subNavRow); subNavRow = null; }
            if (visualPreviewRoot != null) visualPreviewRoot.SetActive(false);
        }

        private void ShowVisualPreview(string portraitId, Color frameAccent, Color swatchColor)
        {
            if (manageModalRoot == null) return;
            if (visualPreviewRoot == null)
            {
                visualPreviewRoot = new GameObject("VisualPreviewCard", typeof(RectTransform));
                visualPreviewRoot.transform.SetParent(manageModalRoot.transform, false);
                var rt = visualPreviewRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.73f, 0.56f);
                rt.anchorMax = new Vector2(0.95f, 0.81f);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                previewBorderImg = visualPreviewRoot.AddComponent<Image>();

                var pObj = new GameObject("Portrait", typeof(RectTransform));
                pObj.transform.SetParent(visualPreviewRoot.transform, false);
                var prt = pObj.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.06f); prt.anchorMax = new Vector2(0.94f, 0.94f);
                prt.offsetMin = Vector2.zero; prt.offsetMax = Vector2.zero;
                previewPortraitImg = pObj.AddComponent<Image>();
                previewPortraitImg.preserveAspect = true;

                var swObj = new GameObject("SwatchChip", typeof(RectTransform));
                swObj.transform.SetParent(visualPreviewRoot.transform, false);
                var srt = swObj.GetComponent<RectTransform>();
                srt.anchorMin = new Vector2(0.72f, 0.04f); srt.anchorMax = new Vector2(0.98f, 0.30f);
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                previewSwatchImg = swObj.AddComponent<Image>();
            }
            visualPreviewRoot.SetActive(true);
            if (previewPortraitImg != null) previewPortraitImg.sprite = PortraitCache.Get(portraitId);
            if (previewBorderImg != null) previewBorderImg.color = Color.Lerp(Color.white, frameAccent, 0.65f);
            if (previewSwatchImg != null) previewSwatchImg.color = swatchColor;
        }

        private void BuildSubNav((string label, System.Action onClick)[] buttons)
        {
            ClearSubNav();
            if (manageModalRoot == null) return;
            subNavRow = new GameObject("SubNavRow", typeof(RectTransform));
            subNavRow.transform.SetParent(manageModalRoot.transform, false);
            var rt = subNavRow.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.17f);
            rt.anchorMax = new Vector2(0.95f, 0.26f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var hlg = subNavRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var (lbl, cb) in buttons)
            {
                var btnObj = new GameObject("NavBtn", typeof(RectTransform));
                btnObj.transform.SetParent(subNavRow.transform, false);
                var img = btnObj.AddComponent<Image>();
                img.color = new Color(0.18f, 0.08f, 0.14f, 0.96f);
                var btn = btnObj.AddComponent<Button>();
                var act = cb;
                btn.onClick.AddListener(() => act?.Invoke());

                var txtObj = new GameObject("Txt", typeof(RectTransform));
                txtObj.transform.SetParent(btnObj.transform, false);
                var trt = txtObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(4, 2); trt.offsetMax = new Vector2(-4, -2);
                var tmp = txtObj.AddComponent<TextMeshProUGUI>();
                tmp.text = lbl;
                tmp.fontSize = 18;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.90f, 0.55f);
            }
        }

        public void OpenRecruit()
        {
            if (manageModalRoot == null || progression == null || gameManager == null) return;
            manageModalRoot.SetActive(true);
            var all = RecruitRosterCatalog.AllRecruits;
            if (recruitIdx < 0) recruitIdx = all.Count - 1;
            recruitIdx %= all.Count;
            var p = all[recruitIdx];
            bool alreadyHired = gameManager.roster.Exists(h => h.id == p.id);
            int effCost = PlatinumWardrobeCatalog.FreeTestMode ? 0 : p.hireCost;
            string priceTag = PlatinumWardrobeCatalog.FreeTestMode ? $"FREE (Reg. ¥{p.hireCost:N0})" : $"¥{p.hireCost:N0}";

            if (manageTitleText != null) manageTitleText.text = $"Recruit ({recruitIdx + 1}/{all.Count}) · {p.tier} Tier";
            Color tierCol = p.tier == RecruitTier.Gold ? new Color(1f, 0.84f, 0.2f) : p.tier == RecruitTier.Silver ? new Color(0.80f, 0.86f, 0.96f) : new Color(0.78f, 0.50f, 0.28f);
            ShowVisualPreview(p.id, tierCol, p.fixedDressColor);
            if (manageBodyText != null)
            {
                manageBodyText.text =
                    $"<b>{p.displayName}</b>  <color=#FFD766>Lv.{p.startLevel} · {p.tier}</color>\n" +
                    $"<color=#C8B8A8><i>Non-Platinum (Fixed Outfit — No Dressing Room)</i></color>\n\n" +
                    $"<b>Fixed Outfit:</b> {p.outfitSummary}\n" +
                    $"<b>Bio:</b> {p.bio}\n\n" +
                    $"<b>Looks:</b> Sexy {p.sexy} · Beauty {p.beauty} · Cute {p.cute} · Funny {p.funny}\n" +
                    $"<b>Skills:</b> Talk {p.talk} · Party {p.party} · Love {p.love} · Skill {p.skill}\n" +
                    $"<b>Hiring Fee:</b> {priceTag}   |   <b>Club Cash:</b> ¥{progression.clubCash:N0}";
            }

            BuildSubNav(new (string, System.Action)[] {
                ("< Prev Recruit", () => { recruitIdx = (recruitIdx - 1 + all.Count) % all.Count; OpenRecruit(); }),
                ("Next Recruit >", () => { recruitIdx = (recruitIdx + 1) % all.Count; OpenRecruit(); }),
                ("Jump Gold", () => { recruitIdx = 20; OpenRecruit(); })
            });

            BindPrimaryAction(alreadyHired ? $"{p.displayName} Already on Roster" : $"Recruit {p.displayName} ({priceTag})",
                !alreadyHired && progression.clubCash >= effCost, () =>
            {
                if (effCost > 0) progression.clubCash -= effCost;
                gameManager.roster.Add(RecruitRosterCatalog.CreateHostessData(p));
                progression.SaveGame();
                OpenRecruit();
            });
        }

        public void OpenDressUp()
        {
            if (manageModalRoot == null || gameManager == null) return;
            manageModalRoot.SetActive(true);

            // Strictly Platinum Hostesses ONLY (h1, h2, h3, h4, h5, h8)!
            var platinums = gameManager.roster.FindAll(h => PlatinumWardrobeCatalog.IsPlatinum(h.id));
            if (platinums.Count == 0)
            {
                ClearSubNav();
                if (manageTitleText != null) manageTitleText.text = "Platinum Dressing Room";
                if (manageBodyText != null) manageBodyText.text = "Only Platinum Hostesses can enter the Dressing Room.";
                return;
            }

            dressUpHostessIdx = (dressUpHostessIdx + platinums.Count) % platinums.Count;
            var ace = platinums[dressUpHostessIdx];
            var slot = dressUpSlots[dressUpSlotIdx % dressUpSlots.Length];
            var items = PlatinumWardrobeCatalog.GetBySlot(slot);
            dressUpItemIdx = (dressUpItemIdx + items.Count) % items.Count;
            var item = items[dressUpItemIdx];

            // Zoom 3D Camera directly onto the body region being customized + apply live permanent look!
            if (dressUpCamera != null && dressUpPreviewHostess != null)
            {
                dressUpCamera.EnterDressUp(dressUpPreviewHostess);
                dressUpCamera.SetFocus(slot);
                PlatinumWardrobeCatalog.ApplyPermanentLookTo3D(dressUpPreviewHostess.gameObject, ace.id);
            }

            var outfit = PlatinumWardrobeCatalog.GetOrCreateOutfit(ace.id);
            bool isEquipped = outfit.GetSlot(slot) == item.id;
            string priceTag = PlatinumWardrobeCatalog.FreeTestMode ? $"FREE (Reg. ¥{item.price:N0})" : $"¥{item.price:N0}";

            if (manageTitleText != null) manageTitleText.text = $"Dressing Room · {ace.displayName} (Platinum)";
            ShowVisualPreview(ace.id, PlatinumWardrobeCatalog.GetPortraitAccentColor(ace.id, new Color(1f, 0.84f, 0.25f)), item.primaryColor);
            if (manageBodyText != null)
            {
                manageBodyText.text =
                    $"<b>Category:</b> <color=#FFD766>{slot}</color> ({dressUpItemIdx + 1}/{items.Count} · 48 Total Items)\n" +
                    $"<b>Item:</b> {item.itemName}  {(isEquipped ? "<color=#44FF88>[EQUIPPED]</color>" : "")}\n" +
                    $"<b>Price:</b> {priceTag}   |   <i>Drag left screen to rotate 360°</i>\n\n" +
                    $"<b>Item Bonuses:</b> Sexy {item.sexyMod:+#;-#;0} · Beauty {item.beautyMod:+#;-#;0} · Cute {item.cuteMod:+#;-#;0} · Funny {item.funnyMod:+#;-#;0}\n" +
                    $"<b>Current {ace.displayName}:</b> Sexy {ace.stats.sexy} · Beauty {ace.stats.beauty} · Cute {ace.stats.cute} · Funny {ace.stats.funny}\n" +
                    $"<i>Equipped items save permanently on her 3D booth model & portrait!</i>";
            }

            BuildSubNav(new (string, System.Action)[] {
                ("Next Girl", () => { dressUpHostessIdx++; OpenDressUp(); }),
                ($"Slot: {slot} >", () => { dressUpSlotIdx = (dressUpSlotIdx + 1) % dressUpSlots.Length; dressUpItemIdx = 0; OpenDressUp(); }),
                ("< Item", () => { dressUpItemIdx = (dressUpItemIdx - 1 + items.Count) % items.Count; OpenDressUp(); }),
                ("Item >", () => { dressUpItemIdx = (dressUpItemIdx + 1) % items.Count; OpenDressUp(); })
            });

            BindPrimaryAction(isEquipped ? $"Equipped: {item.itemName}" : $"Equip {item.itemName} ({priceTag})", !isEquipped, () =>
            {
                if (PlatinumWardrobeCatalog.BuyAndEquip(ace, item, progression))
                {
                    if (dressUpPreviewHostess != null)
                        PlatinumWardrobeCatalog.ApplyPermanentLookTo3D(dressUpPreviewHostess.gameObject, ace.id);
                    OpenDressUp();
                }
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
            if (manageModalRoot != null) YakuzaUITheme.ApplyToHierarchy(manageModalRoot.transform);
            if (actionPrimaryBtn == null) return;
            actionPrimaryBtn.onClick.RemoveAllListeners();
            actionPrimaryBtn.interactable = interactable;
            if (onClick != null) actionPrimaryBtn.onClick.AddListener(onClick);
        }
    }
}
