using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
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
        public ClubOfficeScreen clubOffice;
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
        private int recruitPage = 0;
        private RecruitTier? recruitTierFilter = null;
        private GameObject subNavRow;
        private GameObject recruitGridRoot;
        private TMP_Text recruitDetailText;
        private GameObject visualPreviewRoot;
        private Image previewPortraitImg;
        private Image previewBorderImg;
        private Image previewSwatchImg;
        private GameObject saveToastRoot;
        private TMP_Text saveToastText;
        private CanvasGroup saveToastGroup;
        private float saveToastTimer = 0f;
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

            if (progression != null)
                progression.OnGameSaved += ShowSaveToast;

            if (closeSummaryBtn != null)
                closeSummaryBtn.onClick.AddListener(OnSummaryClosed);

            if (doubleCashAdBtn != null)
                doubleCashAdBtn.onClick.AddListener(OnDoubleCashClicked);
        }

        private void OnDestroy()
        {
            if (progression != null)
                progression.OnGameSaved -= ShowSaveToast;
        }

        private void Update()
        {
            if (saveToastTimer > 0f && saveToastRoot != null)
            {
                saveToastTimer -= Time.unscaledDeltaTime;
                if (saveToastTimer <= 0f)
                {
                    saveToastRoot.SetActive(false);
                }
                else if (saveToastGroup != null)
                {
                    saveToastGroup.alpha = saveToastTimer < 0.35f ? Mathf.Clamp01(saveToastTimer / 0.35f) : 1f;
                }
            }
        }

        private ClubOfficeScreen ResolveOffice()
        {
            if (clubOffice == null)
                clubOffice = FindAnyObjectByType<ClubOfficeScreen>(FindObjectsInactive.Include);
            return clubOffice;
        }

        public void SetOfficeVisible(bool visible)
        {
            var office = ResolveOffice();
            if (office != null && office.officeRoot != null)
            {
                bool allowShow = visible && (gameManager == null || !gameManager.isShiftRunning);
                office.officeRoot.SetActive(allowShow);
                if (allowShow) office.RefreshOfficeUI();
            }
        }

        public void SaveAllProgress()
        {
            if (gameManager != null && gameManager.roster != null)
            {
                foreach (var h in gameManager.roster)
                    h?.SaveProgressToPrefs();
            }
            progression?.SaveGame();
        }

        public void ShowSaveToast()
        {
            Transform canvasRoot = summaryModalRoot != null ? summaryModalRoot.transform.parent
                                 : manageModalRoot != null ? manageModalRoot.transform.parent
                                 : transform;
            if (canvasRoot == null) return;

            if (saveToastRoot == null)
            {
                saveToastRoot = new GameObject("SaveFeedbackToast", typeof(RectTransform));
                saveToastRoot.transform.SetParent(canvasRoot, false);
                var rt = saveToastRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.76f, 0.915f);
                rt.anchorMax = new Vector2(0.985f, 0.975f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                saveToastGroup = saveToastRoot.AddComponent<CanvasGroup>();
                saveToastGroup.blocksRaycasts = false;
                saveToastGroup.interactable = false;

                var bg = saveToastRoot.AddComponent<Image>();
                var pill = Resources.Load<Sprite>("UI/Studio_HairlineBox");
                if (pill != null) { bg.sprite = pill; bg.type = Image.Type.Sliced; }
                bg.color = new Color(0.08f, 0.28f, 0.18f, 0.92f);
                bg.raycastTarget = false;

                var txtGo = new GameObject("Label", typeof(RectTransform));
                txtGo.transform.SetParent(saveToastRoot.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(8f, 2f); trt.offsetMax = new Vector2(-8f, -2f);
                saveToastText = txtGo.AddComponent<TextMeshProUGUI>();
                saveToastText.text = "✓ Progress Saved";
                saveToastText.fontSize = 18;
                saveToastText.fontStyle = FontStyles.Bold;
                saveToastText.color = new Color(0.72f, 1f, 0.84f);
                saveToastText.alignment = TextAlignmentOptions.Center;
                saveToastText.raycastTarget = false;
                if (YakuzaUITheme.CleanSansFont != null)
                    saveToastText.font = YakuzaUITheme.CleanSansFont;
            }

            saveToastRoot.transform.SetAsLastSibling();
            saveToastRoot.SetActive(true);
            if (saveToastGroup != null) saveToastGroup.alpha = 1f;
            saveToastTimer = 1.8f;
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
            Time.timeScale = 1f;
            if (summaryModalRoot != null) summaryModalRoot.SetActive(false);
            if (manageModalRoot != null) manageModalRoot.SetActive(false);
            if (rosterPanel != null) rosterPanel.CloseRoster();

            SaveAllProgress();

            var office = ResolveOffice();
            if (office != null)
                office.ShowOffice();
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
            SetOfficeVisible(true);

            if (gameManager == null || !gameManager.isShiftRunning)
            {
                var office = ResolveOffice();
                if (office != null && office.officeRoot != null && !office.officeRoot.activeSelf)
                    office.ShowOffice();
            }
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
                var office = ResolveOffice();
                if (office != null)
                    office.EnterShift();
                else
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
                    ace.SaveProgressToPrefs();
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
                    foreach (var h in gameManager.roster)
                    {
                        if (h == null) continue;
                        h.currentStamina = h.maxStamina;
                        PlayerPrefs.SetInt($"KOC_Fatigue_{h.id}", 0);
                        h.SaveProgressToPrefs();
                    }
                    progression?.SaveGame();
                    OpenLineup();
                });
            });
        }

        private void ClearSubNav()
        {
            if (subNavRow != null) { Destroy(subNavRow); subNavRow = null; }
            if (visualPreviewRoot != null) visualPreviewRoot.SetActive(false);
            if (recruitGridRoot != null) recruitGridRoot.SetActive(false);
            if (manageBodyText != null) manageBodyText.gameObject.SetActive(true);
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

        private static Color GetRecruitTierColor(RecruitTier tier) => tier switch
        {
            RecruitTier.Gold   => new Color(1.00f, 0.84f, 0.22f, 1f),
            RecruitTier.Silver => new Color(0.78f, 0.86f, 0.98f, 1f),
            _                  => new Color(0.80f, 0.48f, 0.24f, 1f),
        };

        private string FormatRecruitDetail(RecruitProfile p)
        {
            if (p == null) return string.Empty;
            string hexTier = ColorUtility.ToHtmlStringRGB(GetRecruitTierColor(p.tier));
            string feeStr = p.hireCost <= 0 ? "¥0 (FREE)" : $"¥{p.hireCost:N0}";
            return
                $"<b>{p.displayName}</b>  <color=#{hexTier}>[{p.tier}] Lv.{p.startLevel} · Max Stat Cap: {p.maxStatCap}/100</color>  <color=#B8A8B8>(Platinum Max: 100)</color>\n" +
                $"<size=13><b>Backstory:</b> {p.bio}  |  <b>Outfit:</b> {p.outfitSummary}\n" +
                $"<b>Looks:</b> Sexy {p.sexy} · Beauty {p.beauty} · Cute {p.cute} · Funny {p.funny}   |   " +
                $"<b>Skills:</b> Talk {p.talk} · Party {p.party} · Love {p.love} · Skill {p.skill}   |   " +
                $"<b>Fee:</b> {feeStr} · <b>Cash:</b> ¥{progression.clubCash:N0}</size>";
        }

        public void OpenRecruit()
        {
            if (manageModalRoot == null || progression == null || gameManager == null) return;
            SetOfficeVisible(false);
            manageModalRoot.SetActive(true);
            if (manageModalRoot.TryGetComponent<RectTransform>(out var mrt))
            {
                mrt.anchorMin = new Vector2(0.04f, 0.04f);
                mrt.anchorMax = new Vector2(0.96f, 0.96f);
                mrt.offsetMin = Vector2.zero;
                mrt.offsetMax = Vector2.zero;
            }

            var all = RecruitRosterCatalog.AllRecruits;
            var filtered = recruitTierFilter.HasValue
                ? all.FindAll(r => r.tier == recruitTierFilter.Value)
                : all;
            if (filtered.Count == 0) filtered = all;

            const int perPage = 9; // 3x3 grid
            int totalPages = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)perPage));
            recruitPage = ((recruitPage % totalPages) + totalPages) % totalPages;
            int startIdx = recruitPage * perPage;
            int endIdx = Mathf.Min(startIdx + perPage, filtered.Count);

            if (recruitIdx < startIdx || recruitIdx >= endIdx)
                recruitIdx = startIdx;

            var selected = filtered[recruitIdx];
            bool alreadyHired = progression.recruitedHostessIds.Contains(selected.id);
            int effCost = PlatinumWardrobeCatalog.FreeTestMode ? 0 : selected.hireCost;
            string priceTag = effCost <= 0 ? "¥0 (FREE)" : $"¥{effCost:N0}";

            string tierScopeLabel = recruitTierFilter.HasValue ? $"{recruitTierFilter.Value} Tier" : "All (Bronze -> Gold)";
            if (manageTitleText != null)
                manageTitleText.text = $"Recruit 3x3 · {tierScopeLabel} (Page {recruitPage + 1}/{totalPages})";

            BuildSubNav(new (string, System.Action)[] {
                ("< Prev", () => { recruitPage = (recruitPage - 1 + totalPages) % totalPages; recruitIdx = recruitPage * perPage; OpenRecruit(); }),
                ("All", () => { recruitTierFilter = null; recruitPage = 0; recruitIdx = 0; OpenRecruit(); }),
                ("Bronze", () => { recruitTierFilter = RecruitTier.Bronze; recruitPage = 0; recruitIdx = 0; OpenRecruit(); }),
                ("Silver", () => { recruitTierFilter = RecruitTier.Silver; recruitPage = 0; recruitIdx = 0; OpenRecruit(); }),
                ("Gold", () => { recruitTierFilter = RecruitTier.Gold; recruitPage = 0; recruitIdx = 0; OpenRecruit(); }),
                ("Next >", () => { recruitPage = (recruitPage + 1) % totalPages; recruitIdx = recruitPage * perPage; OpenRecruit(); }),
            });

            if (manageBodyText != null) manageBodyText.gameObject.SetActive(false);

            if (recruitGridRoot == null)
            {
                recruitGridRoot = new GameObject("RecruitGrid3x3Root", typeof(RectTransform));
                recruitGridRoot.transform.SetParent(manageModalRoot.transform, false);
                var grt = recruitGridRoot.GetComponent<RectTransform>();
                grt.anchorMin = new Vector2(0.04f, 0.27f);
                grt.anchorMax = new Vector2(0.96f, 0.85f);
                grt.offsetMin = Vector2.zero;
                grt.offsetMax = Vector2.zero;
            }
            recruitGridRoot.SetActive(true);
            for (int c = recruitGridRoot.transform.childCount - 1; c >= 0; c--)
                Destroy(recruitGridRoot.transform.GetChild(c).gameObject);

            // 3x3 Grid area (top 76% of recruitGridRoot)
            var gridObj = new GameObject("Grid3x3", typeof(RectTransform));
            gridObj.transform.SetParent(recruitGridRoot.transform, false);
            var gridRt = gridObj.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0f, 0.25f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.offsetMin = Vector2.zero;
            gridRt.offsetMax = Vector2.zero;

            var gridLayout = gridObj.AddComponent<GridLayoutGroup>();
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.spacing = new Vector2(10f, 10f);
            gridLayout.padding = new RectOffset(4, 4, 4, 4);
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            float panelW = Mathf.Max(360f, gridRt.rect.width > 50f ? gridRt.rect.width : 820f);
            float panelH = Mathf.Max(260f, gridRt.rect.height > 50f ? gridRt.rect.height : 460f);
            gridLayout.cellSize = new Vector2((panelW - 32f) / 3f, (panelH - 32f) / 3f);

            for (int i = startIdx; i < endIdx; i++)
            {
                int capturedIdx = i;
                var p = filtered[i];
                bool isSelected = (i == recruitIdx);
                bool isHired = progression.recruitedHostessIds.Contains(p.id);
                Color tierCol = GetRecruitTierColor(p.tier);

                // Outer Tier Border Card
                var cardObj = new GameObject($"RecruitCard_{p.id}", typeof(RectTransform));
                cardObj.transform.SetParent(gridObj.transform, false);
                var borderImg = cardObj.AddComponent<Image>();
                borderImg.color = isSelected ? Color.Lerp(tierCol, Color.white, 0.45f) : tierCol;

                var cardBtn = cardObj.AddComponent<Button>();
                cardBtn.onClick.AddListener(() => { recruitIdx = capturedIdx; OpenRecruit(); });

                // Hover over card -> immediately preview Name, Stats & Backstory in detail strip
                var hoverTrig = cardObj.AddComponent<EventTrigger>();
                var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                enterEntry.callback.AddListener(_ =>
                {
                    if (recruitDetailText != null) recruitDetailText.text = FormatRecruitDetail(p);
                });
                hoverTrig.triggers.Add(enterEntry);
                var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exitEntry.callback.AddListener(_ =>
                {
                    if (recruitDetailText != null) recruitDetailText.text = FormatRecruitDetail(selected);
                });
                hoverTrig.triggers.Add(exitEntry);

                // Inner dark plate inset by 4px (6px when selected) to create crisp Bronze/Silver/Gold border
                float inset = isSelected ? 6f : 4f;
                var innerObj = new GameObject("Inner", typeof(RectTransform));
                innerObj.transform.SetParent(cardObj.transform, false);
                var irt = innerObj.GetComponent<RectTransform>();
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(inset, inset);
                irt.offsetMax = new Vector2(-inset, -inset);
                var innerImg = innerObj.AddComponent<Image>();
                innerImg.color = isSelected ? new Color(0.18f, 0.11f, 0.20f, 0.98f) : new Color(0.09f, 0.06f, 0.11f, 0.96f);

                // Portrait Sprite (arch_h01..arch_h40) with RectMask2D for clean diagonal banner clipping
                var portObj = new GameObject("Portrait", typeof(RectTransform));
                portObj.transform.SetParent(innerObj.transform, false);
                var prt = portObj.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.06f, 0.30f);
                prt.anchorMax = new Vector2(0.94f, 0.95f);
                prt.offsetMin = Vector2.zero;
                prt.offsetMax = Vector2.zero;
                portObj.AddComponent<RectMask2D>();
                var portImg = portObj.AddComponent<Image>();
                portImg.preserveAspect = true;
                portImg.sprite = PortraitCache.Get(p.id);
                portImg.color = isHired ? new Color(0.75f, 0.75f, 0.75f, 1f) : Color.white;

                // Diagonal RECRUITED banner over the sprite if already recruited
                if (isHired)
                {
                    var bannerObj = new GameObject("RecruitedBanner", typeof(RectTransform));
                    bannerObj.transform.SetParent(portObj.transform, false);
                    var brt = bannerObj.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0.5f, 0.5f);
                    brt.anchorMax = new Vector2(0.5f, 0.5f);
                    brt.sizeDelta = new Vector2(180f, 24f);
                    brt.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    var bBg = bannerObj.AddComponent<Image>();
                    bBg.color = new Color(0.78f, 0.10f, 0.18f, 0.92f);
                    bBg.raycastTarget = false;

                    var bTxtObj = new GameObject("Txt", typeof(RectTransform));
                    bTxtObj.transform.SetParent(bannerObj.transform, false);
                    var btrt = bTxtObj.GetComponent<RectTransform>();
                    btrt.anchorMin = Vector2.zero; btrt.anchorMax = Vector2.one;
                    btrt.offsetMin = Vector2.zero; btrt.offsetMax = Vector2.zero;
                    var bTmp = bTxtObj.AddComponent<TextMeshProUGUI>();
                    bTmp.text = "RECRUITED";
                    bTmp.fontSize = 13;
                    bTmp.fontStyle = FontStyles.Bold;
                    bTmp.alignment = TextAlignmentOptions.Center;
                    bTmp.color = new Color(1f, 0.92f, 0.55f);
                    bTmp.raycastTarget = false;
                }

                // Tier Pill (Top-Left)
                var tierObj = new GameObject("TierBadge", typeof(RectTransform));
                tierObj.transform.SetParent(innerObj.transform, false);
                var trt = tierObj.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.04f, 0.80f);
                trt.anchorMax = new Vector2(0.46f, 0.96f);
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;
                var tierBg = tierObj.AddComponent<Image>();
                tierBg.color = new Color(tierCol.r * 0.35f, tierCol.g * 0.35f, tierCol.b * 0.35f, 0.95f);
                var tierTxtObj = new GameObject("Txt", typeof(RectTransform));
                tierTxtObj.transform.SetParent(tierObj.transform, false);
                var ttrt = tierTxtObj.GetComponent<RectTransform>();
                ttrt.anchorMin = Vector2.zero; ttrt.anchorMax = Vector2.one;
                ttrt.offsetMin = Vector2.zero; ttrt.offsetMax = Vector2.zero;
                var tierTmp = tierTxtObj.AddComponent<TextMeshProUGUI>();
                tierTmp.text = p.tier.ToString().ToUpperInvariant();
                tierTmp.fontSize = 12;
                tierTmp.fontStyle = FontStyles.Bold;
                tierTmp.alignment = TextAlignmentOptions.Center;
                tierTmp.color = tierCol;

                // Name & Max Stat / Status Footer
                var lblObj = new GameObject("Label", typeof(RectTransform));
                lblObj.transform.SetParent(innerObj.transform, false);
                var lrt = lblObj.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0.04f, 0.02f);
                lrt.anchorMax = new Vector2(0.96f, 0.30f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                var lblTmp = lblObj.AddComponent<TextMeshProUGUI>();
                string statusStr = isHired ? "<color=#66FF99>HIRED</color>" : (p.hireCost <= 0 ? "<color=#FFD766>¥0</color>" : $"<color=#FFD766>¥{p.hireCost / 1000}k</color>");
                lblTmp.text = $"<b>{p.displayName}</b>\n<size=12><color=#D8C8B8>Max {p.maxStatCap}</color> · {statusStr}</size>";
                lblTmp.fontSize = 14;
                lblTmp.alignment = TextAlignmentOptions.Center;
                lblTmp.color = Color.white;
            }

            // Bottom Detail Strip (bottom 23% of recruitGridRoot)
            var detailObj = new GameObject("SelectedDetail", typeof(RectTransform));
            detailObj.transform.SetParent(recruitGridRoot.transform, false);
            var drt = detailObj.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0f, 0f);
            drt.anchorMax = new Vector2(1f, 0.23f);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = Vector2.zero;
            var dBg = detailObj.AddComponent<Image>();
            dBg.color = new Color(0.08f, 0.05f, 0.10f, 0.94f);

            var dTxtObj = new GameObject("Txt", typeof(RectTransform));
            dTxtObj.transform.SetParent(detailObj.transform, false);
            var dtrt = dTxtObj.GetComponent<RectTransform>();
            dtrt.anchorMin = Vector2.zero; dtrt.anchorMax = Vector2.one;
            dtrt.offsetMin = new Vector2(10f, 4f); dtrt.offsetMax = new Vector2(-10f, -4f);
            recruitDetailText = dTxtObj.AddComponent<TextMeshProUGUI>();
            recruitDetailText.fontSize = 15;
            recruitDetailText.color = Color.white;
            recruitDetailText.alignment = TextAlignmentOptions.MidlineLeft;
            recruitDetailText.text = FormatRecruitDetail(selected);

            BindPrimaryAction(alreadyHired ? $"{selected.displayName} Already Recruited" : $"Recruit {selected.displayName} ({priceTag})",
                !alreadyHired && progression.clubCash >= effCost, () =>
            {
                if (effCost > 0) progression.clubCash -= effCost;
                if (!gameManager.roster.Exists(h => h != null && h.id == selected.id))
                    gameManager.roster.Add(RecruitRosterCatalog.CreateHostessData(selected));
                if (!progression.recruitedHostessIds.Contains(selected.id))
                    progression.recruitedHostessIds.Add(selected.id);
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
