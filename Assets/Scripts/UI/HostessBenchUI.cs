using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;
using CabaretClub.Customization;

namespace CabaretClub.UI
{
    [Serializable]
    public class HostessBenchSlot
    {
        public Button selectButton;
        public TMP_Text nameText;
        public TMP_Text rankBadgeText;
        public TMP_Text miniStatsText;
        public Slider staminaBar;
        public GameObject selectedHighlight;
        public GameObject busyOverlay;
        public TMP_Text busyBadgeText;
        public Image matchPreviewBadge;
    }

    /// <summary>
    /// Bottom hostess bench for landscape shifts.
    /// Tap a hostess to select her, preview compatibility (◎ / ○ / △ / ✕) against waiting tables,
    /// and tap a table to assign her.
    /// </summary>
    public class HostessBenchUI : MonoBehaviour
    {
        [Header("References")]
        public ClubGameManager gameManager;
        public List<HostessBenchSlot> benchSlots = new List<HostessBenchSlot>();

        [Header("Selection State")]
        [NonSerialized] public HostessData selectedHostess;
        [NonSerialized] public TableController selectedWaitingTable;

        [Header("Selected Hostess Detail Panel (5 Color-Coded Bars + Looks)")]
        public GameObject selectedDetailRoot;
        public Image detailPortrait;
        public TMP_Text detailRankText;
        public TMP_Text detailNameText;
        public TMP_Text detailLooksText;
        public Slider detailHpBar;
        public Slider detailTalkBar;
        public Slider detailPartyBar;
        public Slider detailLoveBar;
        public Slider detailSkillBar;
        private HostessData lastDetailHostess;
        private Sprite spMatchDouble, spMatchCircle, spMatchTri, spMatchCross;

        private void Start()
        {
            spMatchDouble = Resources.Load<Sprite>("UI/Icons/Match_DoubleCircle");
            spMatchCircle = Resources.Load<Sprite>("UI/Icons/Match_Circle");
            spMatchTri    = Resources.Load<Sprite>("UI/Icons/Match_Triangle");
            spMatchCross  = Resources.Load<Sprite>("UI/Icons/Match_Cross");
            RefreshBenchBindings();
        }

        public void RefreshBenchBindings()
        {
            if (gameManager == null) return;

            for (int i = 0; i < benchSlots.Count; i++)
            {
                HostessBenchSlot slot = benchSlots[i];
                bool hasHostess = i < gameManager.roster.Count;

                if (slot.selectButton != null)
                {
                    slot.selectButton.gameObject.SetActive(hasHostess);
                    slot.selectButton.onClick.RemoveAllListeners();
                    if (hasHostess)
                    {
                        HostessData hostess = gameManager.roster[i];
                        slot.selectButton.onClick.AddListener(() => SelectHostess(hostess));
                    }
                }
            }
        }

        private void Update()
        {
            if (gameManager == null) return;

            for (int i = 0; i < benchSlots.Count && i < gameManager.roster.Count; i++)
            {
                HostessBenchSlot slot = benchSlots[i];
                HostessData hostess = gameManager.roster[i];
                int assignedTableNum = GetAssignedTableNumber(hostess);
                bool isBusy = assignedTableNum > 0;
                bool isResting = !isBusy && hostess.currentStamina <= 10f;

                if (slot.nameText != null)
                    slot.nameText.text = hostess.displayName;

                if (slot.rankBadgeText != null)
                {
                    string rank = i < 5 ? "PLAT" : i < 10 ? "GOLD" : i < 16 ? "SILV" : "BRNZ";
                    slot.rankBadgeText.text = rank;
                    slot.rankBadgeText.color = i < 5 ? new Color(0.85f, 0.96f, 1f) : i < 10 ? new Color(1f, 0.84f, 0f) : new Color(0.82f, 0.82f, 0.88f);
                }

                if (slot.miniStatsText != null && hostess.stats != null)
                {
                    var st = hostess.stats;
                    slot.miniStatsText.text = $"<color=#38B6FF>T:{st.talk}</color> <color=#FF9F1C>P:{st.party}</color> <color=#FF2D55>L:{st.love}</color> <color=#22C55E>S:{st.skill}</color>";
                }

                if (slot.staminaBar != null && hostess.maxStamina > 0f)
                    slot.staminaBar.value = hostess.currentStamina / hostess.maxStamina;

                bool waitingTableFocused = selectedWaitingTable != null &&
                                           selectedWaitingTable.currentState == TableState.WaitingForHostess &&
                                           selectedWaitingTable.currentCustomer != null;

                if (slot.selectedHighlight != null)
                    slot.selectedHighlight.SetActive(selectedHostess == hostess || (waitingTableFocused && !isBusy && !isResting));

                if (slot.matchPreviewBadge != null)
                {
                    bool showBenchMatch = waitingTableFocused && !isBusy && !isResting;
                    slot.matchPreviewBadge.gameObject.SetActive(showBenchMatch);
                    if (showBenchMatch)
                    {
                        float score = TableController.EvaluateMatchScore(hostess, selectedWaitingTable.currentCustomer, i);
                        slot.matchPreviewBadge.sprite = score >= 82f ? spMatchDouble
                                                      : score >= 62f ? spMatchCircle
                                                      : score >= 40f ? spMatchTri
                                                      : spMatchCross;
                    }
                }

                if (slot.busyOverlay != null)
                    slot.busyOverlay.SetActive(isBusy || isResting);

                if (slot.busyBadgeText != null)
                    slot.busyBadgeText.text = isBusy ? $"No.{assignedTableNum}" : isResting ? "Rest" : "";

                if (slot.selectButton != null)
                {
                    slot.selectButton.interactable = !isBusy && !isResting;
                    if (slot.selectButton.targetGraphic != null)
                    {
                        Color accent = CabaretClub.Customization.PlatinumWardrobeCatalog.GetPortraitAccentColor(hostess.id, Color.white);
                        slot.selectButton.targetGraphic.color = Color.Lerp(Color.white, accent, 0.35f);
                    }
                }
            }

            if (selectedDetailRoot != null)
            {
                bool showDetail = selectedHostess != null;
                if (selectedDetailRoot.activeSelf != showDetail)
                    selectedDetailRoot.SetActive(showDetail);
                if (showDetail && selectedHostess.stats != null)
                {
                    if (selectedHostess != lastDetailHostess)
                    {
                        lastDetailHostess = selectedHostess;
                        var st = selectedHostess.stats;
                        int rosterIdx = gameManager.roster.IndexOf(selectedHostess);
                        if (detailPortrait != null)
                            detailPortrait.sprite = PortraitCache.Get(selectedHostess.id, Mathf.Max(0, rosterIdx));
                        if (detailRankText != null)
                        {
                            detailRankText.text = rosterIdx < 5 ? "P" : rosterIdx < 10 ? "G" : rosterIdx < 16 ? "S" : "B";
                            detailRankText.color = rosterIdx < 5 ? new Color(0.88f, 0.96f, 1f) : rosterIdx < 10 ? new Color(1f, 0.84f, 0f) : Color.white;
                        }
                        if (detailNameText != null) detailNameText.text = selectedHostess.displayName;
                        if (detailLooksText != null)
                            detailLooksText.text = $"Sexy: {st.sexy}  |  Beauty: {st.beauty}  |  Cute: {st.cute}  |  Funny: {st.funny}";
                        if (detailTalkBar != null) detailTalkBar.value = Mathf.Clamp01(st.talk / 120f);
                        if (detailPartyBar != null) detailPartyBar.value = Mathf.Clamp01(st.party / 120f);
                        if (detailLoveBar != null) detailLoveBar.value = Mathf.Clamp01(st.love / 120f);
                        if (detailSkillBar != null) detailSkillBar.value = Mathf.Clamp01(st.skill / 120f);
                    }
                    if (detailHpBar != null && selectedHostess.maxStamina > 0f)
                        detailHpBar.value = selectedHostess.currentStamina / selectedHostess.maxStamina;
                }
                else if (!showDetail)
                {
                    lastDetailHostess = null;
                }
            }
        }

        public void SelectHostess(HostessData hostess)
        {
            if (hostess == null) return;
            // Table-First Flow: if a waiting table is already locked in focus, assign immediately!
            if (selectedWaitingTable != null &&
                (selectedWaitingTable.currentState == TableState.WaitingForHostess || selectedWaitingTable.currentState == TableState.ActiveService))
            {
                int idx = gameManager != null ? Mathf.Max(0, gameManager.roster.IndexOf(hostess)) : 0;
                if (selectedWaitingTable.AssignHostess(hostess, idx))
                {
                    selectedWaitingTable = null;
                    selectedHostess = null;
                    return;
                }
            }
            selectedHostess = (selectedHostess == hostess) ? null : hostess;
        }

        /// <summary>
        /// Supports BOTH Bench-First (hostess selected -> tap table) AND Table-First (tap waiting table -> tap hostess),
        /// plus Mid-Session Swap when a fresh standby hostess is tapped onto an active table.
        /// </summary>
        public void OnTableTapped(TableController table)
        {
            if (table == null) return;

            // One-tap direct entry into Checkout / Help / Trouble options (zero double-clicking!)
            if (table.currentState == TableState.ReadyToCheckout)
            {
                var checkout = FindAnyObjectByType<CheckoutPopupUI>(FindObjectsInactive.Include);
                if (checkout != null) { checkout.OpenForTable(table); return; }
            }
            else if (table.currentState == TableState.NeedsAttention)
            {
                var sig = FindAnyObjectByType<HandSignalPopupUI>(FindObjectsInactive.Include);
                if (sig != null) { sig.OpenForTable(table); return; }
            }

            if (selectedHostess != null)
            {
                if (table.currentState == TableState.WaitingForHostess || table.currentState == TableState.ActiveService)
                {
                    int idx = gameManager != null ? Mathf.Max(0, gameManager.roster.IndexOf(selectedHostess)) : 0;
                    if (table.AssignHostess(selectedHostess, idx))
                    {
                        selectedHostess = null;
                        selectedWaitingTable = null;
                    }
                }
                return;
            }

            // Table-First Flow: tapping a waiting table locks it in focus so tapping a standby hostess assigns her
            if (table.currentState == TableState.WaitingForHostess)
                selectedWaitingTable = (selectedWaitingTable == table) ? null : table;
            else
                selectedWaitingTable = null;
        }

        public float GetMatchScore(HostessData hostess, CustomerData customer)
        {
            int idx = (gameManager != null && hostess != null) ? Mathf.Max(0, gameManager.roster.IndexOf(hostess)) : 0;
            return TableController.EvaluateMatchScore(hostess, customer, idx);
        }

        /// <summary>
        /// Returns Yakuza-style compatibility tier using the exact 55% Service / 45% Looks formula.
        /// </summary>
        public string GetCompatibilitySymbol(HostessData hostess, CustomerData customer)
        {
            float score = GetMatchScore(hostess, customer);
            if (score >= 82f) return "S";
            if (score >= 62f) return "A";
            if (score >= 40f) return "B";
            return "C";
        }

        public bool IsHostessBusy(HostessData hostess) => GetAssignedTableNumber(hostess) > 0;

        private int GetAssignedTableNumber(HostessData hostess)
        {
            foreach (var table in gameManager.tables)
            {
                if (table != null && table.gameObject.activeInHierarchy &&
                    table.currentState != TableState.Empty &&
                    table.assignedHostess == hostess)
                {
                    return table.tableNumber;
                }
            }
            return 0;
        }
    }
}
