using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;
using CabaretClub.Monetization;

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
        public AdAndIapManager adAndIap;
        public Training3DCameraController trainingCamera;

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

            if (GetComponent<TutorialShiftDirector>() == null)
                gameObject.AddComponent<TutorialShiftDirector>();

            EnsureManageCloseButtonWired();
        }

        private void EnsureManageCloseButtonWired()
        {
            if (manageModalRoot == null) return;
            if (manageTitleText != null) manageTitleText.raycastTarget = false;
            if (manageBodyText != null) manageBodyText.raycastTarget = false;

            foreach (var btn in manageModalRoot.GetComponentsInChildren<Button>(true))
            {
                if (btn == null || btn == actionPrimaryBtn) continue;
                string n = btn.name.ToLowerInvariant();
                var lbl = btn.GetComponentInChildren<TMP_Text>(true);
                string t = lbl != null ? lbl.text.Trim().ToUpperInvariant() : "";
                if (n.Contains("close") || t == "X" || t == "×" || t == "CLOSE")
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(CloseManage);
                    btn.interactable = true;
                    btn.transform.SetAsLastSibling();
                    if (lbl != null) lbl.raycastTarget = false;
                }
            }
        }

        private void OnDestroy()
        {
            if (progression != null)
                progression.OnGameSaved -= ShowSaveToast;
        }

        private void Update()
        {
            if (manageModalRoot != null && manageModalRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape))
                CloseManage();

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
                clubOffice = ClubSceneServices.Get<ClubOfficeScreen>(true);
            return clubOffice;
        }

        public void SetOfficeVisible(bool visible)
        {
            var office = ResolveOffice();
            if (office != null)
            {
                bool allowShow = visible && (gameManager == null || !gameManager.isShiftRunning);
                if (allowShow)
                    office.ShowOffice();
                else if (office.officeRoot != null)
                    office.officeRoot.SetActive(false);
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
                if (CabaretUITheme.CleanSansFont != null)
                    saveToastText.font = CabaretUITheme.CleanSansFont;
            }

            saveToastRoot.transform.SetAsLastSibling();
            saveToastRoot.SetActive(true);
            if (saveToastGroup != null) saveToastGroup.alpha = 1f;
            saveToastTimer = 1.8f;
        }

        private void HandleShiftEnded(float revenue)
        {
            lastShiftRevenue = Mathf.RoundToInt(revenue);
            if (adAndIap != null) adAndIap.OnShiftCompleted(gameManager != null && (gameManager.lastShiftHadRival || gameManager.lastShiftWasTutorial));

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

        [System.Serializable]
        private class DateOptionEntry
        {
            public string option;
            public string promptText;
            public string replyText;
            public string voiceFile;
            public string lookStat;
            public int lookDelta;
            public int xpReward;
        }

        [System.Serializable]
        private class DateChoiceEntry
        {
            public int choice;
            public List<DateOptionEntry> options;
        }

        [System.Serializable]
        private class DateBeatEntry
        {
            public int beat;
            public string speaker;
            public string text;
            public string voiceFile;
        }

        [System.Serializable]
        private class HeadlinerDateEntry
        {
            public string dateId;
            public string headliner;
            public string title;
            public List<string> clips;
            public List<DateBeatEntry> beats;
            public List<DateChoiceEntry> choices;
        }

        [System.Serializable]
        private class DateListWrapper
        {
            public List<HeadlinerDateEntry> dates;
        }

        private static List<HeadlinerDateEntry> cachedDates;
        private GameObject trainingOptionsRoot;
        private GameObject dateVideoRoot;
        private UnityEngine.Video.VideoPlayer dateVideoPlayer;
        private RenderTexture dateVideoRT;
        private AudioSource dateVoiceSource;
        private string activeDateClipName;
        private Vector2? origBodyAnchorMax;
        private int trainingChoiceIdx = 0;
        private string trainingLastReply = null;
        private string trainingActiveHostessId = null;

        private void PlayDateClip(string clipFile)
        {
            if (manageModalRoot == null || string.IsNullOrEmpty(clipFile)) return;
            string fullPath = System.IO.Path.Combine(Application.dataPath, "Videos/Dates", clipFile);
            if (!System.IO.File.Exists(fullPath))
                fullPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Videos/Dates", clipFile);
            if (!System.IO.File.Exists(fullPath)) return;

            if (dateVideoRoot == null)
            {
                dateVideoRoot = new GameObject("DateVideoFrame", typeof(RectTransform));
                dateVideoRoot.transform.SetParent(manageModalRoot.transform, false);
                var vrt = dateVideoRoot.GetComponent<RectTransform>();
                vrt.anchorMin = new Vector2(0.58f, 0.54f);
                vrt.anchorMax = new Vector2(0.95f, 0.86f);
                vrt.offsetMin = Vector2.zero; vrt.offsetMax = Vector2.zero;

                var frameImg = dateVideoRoot.AddComponent<Image>();
                frameImg.color = new Color(0.05f, 0.03f, 0.08f, 0.96f);

                var rawObj = new GameObject("VideoRaw", typeof(RectTransform));
                rawObj.transform.SetParent(dateVideoRoot.transform, false);
                var rrt = rawObj.GetComponent<RectTransform>();
                rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one;
                rrt.offsetMin = new Vector2(4f, 4f); rrt.offsetMax = new Vector2(-4f, -4f);
                var rawImg = rawObj.AddComponent<RawImage>();

                dateVideoRT = new RenderTexture(640, 360, 0);
                rawImg.texture = dateVideoRT;

                dateVideoPlayer = rawObj.AddComponent<UnityEngine.Video.VideoPlayer>();
                dateVideoPlayer.playOnAwake = false;
                dateVideoPlayer.isLooping = true;
                dateVideoPlayer.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
                dateVideoPlayer.targetTexture = dateVideoRT;
                dateVideoPlayer.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None;

                // Bottom-right Skip Clip button on Date Video Frame
                var skObj = new GameObject("SkipDateClipBtn", typeof(RectTransform));
                skObj.transform.SetParent(dateVideoRoot.transform, false);
                var skrt = skObj.GetComponent<RectTransform>();
                skrt.anchorMin = new Vector2(0.70f, 0.04f); skrt.anchorMax = new Vector2(0.98f, 0.22f);
                skrt.offsetMin = Vector2.zero; skrt.offsetMax = Vector2.zero;
                var skBg = skObj.AddComponent<Image>();
                skBg.color = new Color(0.22f, 0.08f, 0.20f, 0.90f);
                var skBtn = skObj.AddComponent<Button>();
                skBtn.targetGraphic = skBg;
                skBtn.onClick.AddListener(() =>
                {
                    if (dateVideoPlayer != null) dateVideoPlayer.Stop();
                    if (dateVoiceSource != null) dateVoiceSource.Stop();
                    if (dateVideoRoot != null) dateVideoRoot.SetActive(false);
                });
                var skLbl = new GameObject("Label", typeof(RectTransform));
                skLbl.transform.SetParent(skObj.transform, false);
                var slrt = skLbl.GetComponent<RectTransform>();
                slrt.anchorMin = Vector2.zero; slrt.anchorMax = Vector2.one;
                slrt.offsetMin = Vector2.zero; slrt.offsetMax = Vector2.zero;
                var skTmp = skLbl.AddComponent<TextMeshProUGUI>();
                skTmp.text = "SKIP >>";
                skTmp.fontSize = 13;
                skTmp.fontStyle = FontStyles.Bold;
                skTmp.color = new Color(1f, 0.90f, 0.50f);
                skTmp.alignment = TextAlignmentOptions.Center;
                skTmp.raycastTarget = false;
            }
            dateVideoRoot.SetActive(true);
            if (activeDateClipName != clipFile)
            {
                activeDateClipName = clipFile;
                dateVideoPlayer.url = "file://" + fullPath.Replace("\\", "/");
                dateVideoPlayer.Play();
            }
        }

        private void PlayDateVoice(string voiceFile)
        {
            if (string.IsNullOrEmpty(voiceFile)) return;
            if (dateVoiceSource == null)
            {
                dateVoiceSource = gameObject.GetComponent<AudioSource>();
                if (dateVoiceSource == null) dateVoiceSource = gameObject.AddComponent<AudioSource>();
            }
            string noExt = System.IO.Path.GetFileNameWithoutExtension(voiceFile);
            AudioClip clip = Resources.Load<AudioClip>($"Audio/Voices/Dates/{noExt}");
#if UNITY_EDITOR
            if (clip == null)
                clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Voices/Dates/{voiceFile}");
#endif
            if (clip != null)
            {
                dateVoiceSource.Stop();
                dateVoiceSource.PlayOneShot(clip);
            }
        }

        private static List<HeadlinerDateEntry> GetDatesCatalog()
        {
            if (cachedDates != null) return cachedDates;
            var ta = Resources.Load<TextAsset>("Data/headliner_dates_dialogue");
            if (ta == null || string.IsNullOrEmpty(ta.text))
            {
                cachedDates = new List<HeadlinerDateEntry>();
                return cachedDates;
            }
            var wrapped = JsonUtility.FromJson<DateListWrapper>("{\"dates\":" + ta.text + "}");
            cachedDates = wrapped != null && wrapped.dates != null ? wrapped.dates : new List<HeadlinerDateEntry>();
            return cachedDates;
        }

        private static string FormatLookStatLabel(string lookStat) => lookStat switch
        {
            "bold"    => "Bold",
            "elegant" => "Elegant",
            "sweet"   => "Sweet",
            "playful" => "Playful",
            _         => "Charm"
        };

        public static int GetRequiredLevelForDateSlot(int slotIndex) =>
            slotIndex <= 0 ? 1 : slotIndex == 1 ? 10 : 15;

        public static int GetDateCost(HostessData h, int slotIndex, int regionLevel = 1)
        {
            int baseCost = slotIndex <= 0 ? 5000 : slotIndex == 1 ? 35000 : 90000;
            float regionMult = 1f + Mathf.Clamp(regionLevel - 1, 0, 9) * 0.30f;
            return Mathf.RoundToInt(baseCost * regionMult / 1000f) * 1000;
        }

        public static int GetDatesCompleted(string hostessId) =>
            string.IsNullOrEmpty(hostessId) ? 0 : Mathf.Clamp(PlayerPrefs.GetInt($"KOC_DatesDone_{hostessId}", 0), 0, 3);

        public static bool IsDateAvailableFor(HostessData h)
        {
            if (h == null || !h.IsHeadliner) return false;
            int done = GetDatesCompleted(h.id);
            return done < 3 && h.level >= GetRequiredLevelForDateSlot(done);
        }

        public void OpenTrainingDate()
        {
            HostessData ace = null;
            if (gameManager != null && gameManager.roster != null)
            {
                ace = gameManager.roster.Find(h => IsDateAvailableFor(h))
                   ?? gameManager.roster.Find(h => h != null && h.IsHeadliner);
            }
            OpenTrainingDateFor(ace);
        }

        private int trainingReplayIdx = -1;

        public void OpenTrainingDateFor(HostessData target, int? replayDateIndex = null)
        {
            ClearSubNav();
            if (manageModalRoot == null) return;

            var ace = (target != null && target.IsHeadliner) ? target
                    : (gameManager != null && gameManager.roster != null ? gameManager.roster.Find(h => h != null && h.IsHeadliner) : null);
            int targetReplay = replayDateIndex.HasValue ? replayDateIndex.Value : -1;
            if (ace != null && (trainingActiveHostessId != ace.id || trainingReplayIdx != targetReplay))
            {
                trainingActiveHostessId = ace.id;
                trainingReplayIdx = targetReplay;
                trainingChoiceIdx = 0;
                trainingLastReply = null;
            }

            var allDates = GetDatesCatalog();
            List<HeadlinerDateEntry> girlDates = ace != null
                ? allDates.FindAll(d => string.Equals(d.headliner, ace.displayName, System.StringComparison.OrdinalIgnoreCase))
                : new List<HeadlinerDateEntry>();

            bool isReplay = targetReplay >= 0 && girlDates.Count > 0;
            int doneCount = ace != null ? GetDatesCompleted(ace.id) : 0;
            int reqLv = GetRequiredLevelForDateSlot(doneCount);
            bool lockedByAllDone = !isReplay && ace != null && doneCount >= Mathf.Min(3, girlDates.Count);
            bool lockedByLevel = !isReplay && ace != null && !lockedByAllDone && ace.level < reqLv;
            int dateIdx = girlDates.Count > 0 ? Mathf.Clamp(isReplay ? targetReplay : doneCount, 0, girlDates.Count - 1) : 0;
            var dateEntry = girlDates.Count > 0 ? girlDates[dateIdx] : null;

            // Launch full-screen cinema player BEFORE activating manageModalRoot or 3D date camera so nothing flashes/pops
            if (ace != null && !lockedByAllDone && !lockedByLevel)
            {
                if (SpecialTrainingCinemaPlayer.PlayEpisode(ace, dateIdx, isReplay, doneCount, progression, CloseManage))
                {
                    manageModalRoot.SetActive(false);
                    if (trainingCamera != null) trainingCamera.ExitDateView();
                    return;
                }
            }

            manageModalRoot.SetActive(true);
            if (trainingCamera != null) trainingCamera.EnterDateView();

            if (manageTitleText != null)
            {
                manageTitleText.text = dateEntry != null && ace != null
                    ? $"Special Training — {ace.displayName} ({dateEntry.dateId}: {dateEntry.title})"
                    : "Special Training (3D Date View)";
            }

            if (ace == null || dateEntry == null || dateEntry.choices == null || dateEntry.choices.Count == 0 || lockedByAllDone || lockedByLevel)
            {
                if (manageBodyText != null)
                {
                    if (ace == null)
                        manageBodyText.text = "Unlock a Headliner hostess first to unlock Special Training dates.";
                    else if (lockedByAllDone)
                        manageBodyText.text = $"<b>{ace.displayName}</b> has completed all 3 Special Training dates!\n\nLook Stats: Bold {ace.stats.sexy} · Elegant {ace.stats.beauty} · Sweet {ace.stats.cute} · Playful {ace.stats.funny}";
                    else if (lockedByLevel)
                        manageBodyText.text = $"<b>{ace.displayName}</b> (Lv.{ace.level}) — Date {doneCount + 1} unlocks at <b>Lv.{reqLv}</b>!\n\nWork shifts with her to reach Lv.{reqLv}.";
                    else
                        manageBodyText.text = $"Look Stats: Bold {ace.stats.sexy} · Elegant {ace.stats.beauty} · Sweet {ace.stats.cute} · Playful {ace.stats.funny}";
                }
                BindPrimaryAction("Close", true, CloseManage);
                return;
            }

            int totalChoices = dateEntry.choices.Count;
            bool dateFinished = trainingChoiceIdx >= totalChoices;
            int clampedBeatIdx = Mathf.Clamp(trainingChoiceIdx, 0, Mathf.Max(0, (dateEntry.beats?.Count ?? 1) - 1));
            string beatText = dateEntry.beats != null && clampedBeatIdx < dateEntry.beats.Count
                ? dateEntry.beats[clampedBeatIdx].text
                : $"\"{ace.displayName}: Manager, what kind of charm should I focus on tonight?\"";

            if (manageBodyText != null)
            {
                if (!origBodyAnchorMax.HasValue)
                    origBodyAnchorMax = manageBodyText.rectTransform.anchorMax;
                manageBodyText.rectTransform.anchorMax = new Vector2(0.55f, origBodyAnchorMax.Value.y);
                string replyBlock = !string.IsNullOrEmpty(trainingLastReply)
                    ? $"<color=#FFE878>{trainingLastReply}</color>\n\n"
                    : "";
                string promptBlock = dateFinished
                    ? $"<b>Date Complete!</b> {ace.displayName}'s charm & experience grew!"
                    : $"<b>Topic {trainingChoiceIdx + 1}/{totalChoices}:</b> \"{beatText}\"";
                manageBodyText.text =
                    $"<b>{ace.displayName} Lv.{ace.level}</b> (XP {ace.xp}/{ace.GetXpRequiredForNextLevel()})  |  " +
                    $"<b>Bold</b> {ace.stats.sexy} · <b>Elegant</b> {ace.stats.beauty} · <b>Sweet</b> {ace.stats.cute} · <b>Playful</b> {ace.stats.funny}\n\n" +
                    replyBlock + promptBlock;
            }

            if (dateEntry.clips != null && dateEntry.clips.Count > 0)
                PlayDateClip(dateEntry.clips[Mathf.Clamp(trainingChoiceIdx, 0, dateEntry.clips.Count - 1)]);

            if (!dateFinished && string.IsNullOrEmpty(trainingLastReply) && dateEntry.beats != null && clampedBeatIdx < dateEntry.beats.Count)
                PlayDateVoice(dateEntry.beats[clampedBeatIdx].voiceFile);

            if (!dateFinished)
            {
                var choice = dateEntry.choices[trainingChoiceIdx];
                trainingOptionsRoot = new GameObject("TrainingOptionsRoot", typeof(RectTransform));
                trainingOptionsRoot.transform.SetParent(manageModalRoot.transform, false);
                var trt = trainingOptionsRoot.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.05f, 0.16f);
                trt.anchorMax = new Vector2(0.95f, 0.52f);
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                var vlg = trainingOptionsRoot.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = true;

                if (choice.options != null)
                {
                    string pickKey = $"KOC_DatePick_{ace.id}_{dateEntry.dateId}_C{trainingChoiceIdx}";
                    string prevPick = PlayerPrefs.GetString(pickKey, "");
                    foreach (var opt in choice.options)
                    {
                        var captured = opt;
                        bool wasPrevPick = isReplay && !string.IsNullOrEmpty(prevPick) && captured.option == prevPick;
                        var btnObj = new GameObject($"Opt_{captured.option}", typeof(RectTransform));
                        btnObj.transform.SetParent(trainingOptionsRoot.transform, false);
                        var bg = btnObj.AddComponent<Image>();
                        bg.color = wasPrevPick ? new Color(0.20f, 0.16f, 0.34f, 0.96f) : new Color(0.16f, 0.10f, 0.24f, 0.95f);
                        var btn = btnObj.AddComponent<Button>();
                        btn.targetGraphic = bg;
                        btn.onClick.AddListener(() =>
                        {
                            PlayerPrefs.SetString(pickKey, captured.option);
                            int cap = ace.IsHeadliner ? 100 : Mathf.Clamp(ace.maxStatCap, 1, 100);
                            int delta = Mathf.Max(1, captured.lookDelta);
                            switch (captured.lookStat)
                            {
                                case "bold":    ace.stats.party = Mathf.Min(cap, ace.stats.party + delta); break;
                                case "elegant": ace.stats.talk  = Mathf.Min(cap, ace.stats.talk  + delta); break;
                                case "sweet":   ace.stats.love  = Mathf.Min(cap, ace.stats.love  + delta); break;
                                case "playful": ace.stats.skill = Mathf.Min(cap, ace.stats.skill + delta); break;
                            }
                            int prevLv = ace.level;
                            ace.xp += Mathf.Max(0, captured.xpReward);
                            int lvUps = ace.ApplyXpAndCheckLevelUps();
                            ace.SaveProgressToPrefs();
                            progression?.SaveGame();

                            string statName = FormatLookStatLabel(captured.lookStat);
                            string lvMsg = lvUps > 0 ? $"  <b>LEVEL UP! Lv.{prevLv} → Lv.{ace.level}</b>" : "";
                            string replyLine = !string.IsNullOrEmpty(captured.replyText)
                                ? $"{ace.displayName}: \"{captured.replyText}\"\n"
                                : "";
                            trainingLastReply = $"{replyLine}[+{delta} {statName} | +{captured.xpReward} XP{lvMsg}]";
                            PlayDateVoice(captured.voiceFile);
                            trainingChoiceIdx++;
                            if (trainingChoiceIdx >= totalChoices && !isReplay)
                            {
                                PlayerPrefs.SetInt($"KOC_DatesDone_{ace.id}", Mathf.Min(3, doneCount + 1));
                                PlayerPrefs.Save();
                            }
                            OpenTrainingDateFor(ace, isReplay ? targetReplay : (int?)null);
                        });

                        var lblObj = new GameObject("Label", typeof(RectTransform));
                        lblObj.transform.SetParent(btnObj.transform, false);
                        var lrt = lblObj.GetComponent<RectTransform>();
                        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
                        lrt.offsetMin = new Vector2(10f, 2f); lrt.offsetMax = new Vector2(-10f, -2f);
                        var tmp = lblObj.AddComponent<TextMeshProUGUI>();
                        tmp.fontSize = 15;
                        tmp.alignment = TextAlignmentOptions.MidlineLeft;
                        tmp.color = Color.white;
                        if (isReplay)
                        {
                            string prevTag = wasPrevPick ? " <color=#88CCFF>[CHOSEN BEFORE]</color>" : "";
                            tmp.text = $"<b>{captured.option}.</b> {captured.promptText}  <color=#FFE878>[+{captured.lookDelta} {FormatLookStatLabel(captured.lookStat)} · +{captured.xpReward} XP]</color>{prevTag}";
                        }
                        else
                        {
                            tmp.text = $"<b>{captured.option}.</b> {captured.promptText}";
                        }
                    }
                }
                BindPrimaryAction("End Date Early", true, CloseManage);
            }
            else
            {
                BindPrimaryAction("Finish Date", true, () =>
                {
                    trainingChoiceIdx = 0;
                    trainingLastReply = null;
                    CloseManage();
                });
            }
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
                        if (progression != null) progression.SaveHostessState(h, 0);
                        else
                        {
                            PlayerPrefs.SetInt($"KOC_Fatigue_{h.id}", 0);
                            h.SaveProgressToPrefs();
                        }
                    }
                    progression?.SaveGame();
                    OpenLineup();
                });
            });
        }

        private void ClearSubNav()
        {
            if (subNavRow != null) { Destroy(subNavRow); subNavRow = null; }
            if (trainingOptionsRoot != null) { Destroy(trainingOptionsRoot); trainingOptionsRoot = null; }
            if (dateVideoPlayer != null) dateVideoPlayer.Stop();
            if (dateVideoRoot != null) dateVideoRoot.SetActive(false);
            activeDateClipName = null;
            if (dateVoiceSource != null) dateVoiceSource.Stop();
            if (visualPreviewRoot != null) visualPreviewRoot.SetActive(false);
            if (recruitGridRoot != null) recruitGridRoot.SetActive(false);
            if (manageBodyText != null)
            {
                manageBodyText.gameObject.SetActive(true);
                if (origBodyAnchorMax.HasValue)
                    manageBodyText.rectTransform.anchorMax = origBodyAnchorMax.Value;
            }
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
                $"<b>{p.displayName}</b>  <color=#{hexTier}>[{p.tier}] Lv.{p.startLevel} · Max Stat Cap: {p.maxStatCap}/100</color>  <color=#B8A8B8>(Headliner Max: 100/85)</color>\n" +
                $"<size=13><b>Backstory:</b> {p.bio}  |  <b>Outfit:</b> {p.outfitSummary}\n" +
                $"<b>Personality:</b> Bold {p.sexy} · Elegant {p.beauty} · Sweet {p.cute} · Playful {p.funny}   |   " +
                $"<b>Skills:</b> Banter {p.talk} · Energy {p.party} · Romance {p.love} · Service {p.skill}   |   " +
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
            int effCost = selected.hireCost;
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

        public void OpenVipStore()
        {
            ClearSubNav();
            if (manageModalRoot == null || adAndIap == null) return;
            manageModalRoot.SetActive(true);
            bool owned = adAndIap.IsAdFree;
            int dia = progression != null ? progression.diamonds : 0;
            int cash = progression != null ? progression.clubCash : 0;
            if (manageTitleText != null) manageTitleText.text = $"GINZA STORE  (◆ {dia:N0}  ·  ¥{cash:N0})";
            if (manageBodyText != null)
            {
                manageBodyText.text =
                    "<b>Diamond Packs (Real-Money In-App Purchase):</b>\n" +
                    "• +100 ◆ ($0.99)   ·   +300 ◆ ($2.99)   ·   +650 ◆ ($4.99)   ·   +1,500 ◆ ($9.99)\n\n" +
                    "<b>Yen Packs (Real-Money In-App Purchase):</b>\n" +
                    "• ¥50,000 ($0.99)   ·   ¥200,000 ($2.99)\n\n" +
                    "<b>Remove Shift Ads ($3.99 One-Time):</b>\n" +
                    "• Removes forced between-shift interstitial ads.";
            }
            BuildSubNav(new (string, System.Action)[]
            {
                ("+100 ◆ ($0.99)", () => { adAndIap.PurchaseDiamondPack(100, "dia_100"); OpenVipStore(); }),
                ("+300 ◆ ($2.99)", () => { adAndIap.PurchaseDiamondPack(300, "dia_300"); OpenVipStore(); }),
                ("+¥50k ($0.99)", () => { adAndIap.PurchaseCashPack(50000, "cash_50k"); OpenVipStore(); }),
                ("+¥200k ($2.99)", () => { adAndIap.PurchaseCashPack(200000, "cash_200k"); OpenVipStore(); }),
                ("▶ Ad (+5 ◆)", () => { adAndIap.ShowRewardedAd(RewardedAdType.WatchForDiamonds, () => { if (progression != null) { progression.diamonds += 5; progression.SaveGame(); } OpenVipStore(); }); })
            });
            BindPrimaryAction(owned ? "No Shift Ads Active" : "Remove Shift Ads ($3.99)", !owned, () =>
            {
                if (!owned)
                    adAndIap.PurchaseNoAdsAnd12Tables();
                OpenVipStore();
            });
        }

        private void BindPrimaryAction(string label, bool interactable, UnityEngine.Events.UnityAction onClick)
        {
            if (actionPrimaryLabel != null) actionPrimaryLabel.text = label;
            if (manageModalRoot != null) CabaretUITheme.ApplyToHierarchy(manageModalRoot.transform);
            EnsureManageCloseButtonWired();
            if (actionPrimaryBtn == null) return;
            actionPrimaryBtn.onClick.RemoveAllListeners();
            actionPrimaryBtn.interactable = interactable;
            if (onClick != null) actionPrimaryBtn.onClick.AddListener(onClick);
        }
    }
}
