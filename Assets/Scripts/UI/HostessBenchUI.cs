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
        public Slider staminaBar;
        public GameObject selectedHighlight;
        public GameObject busyOverlay;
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
        public DressUpController dressUpController;
        public List<HostessBenchSlot> benchSlots = new List<HostessBenchSlot>();

        [Header("Selection State")]
        public HostessData selectedHostess;

        private void Start()
        {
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
                bool isBusy = IsHostessAssigned(hostess);

                if (slot.nameText != null)
                    slot.nameText.text = hostess.displayName;

                if (slot.staminaBar != null && hostess.maxStamina > 0f)
                    slot.staminaBar.value = hostess.currentStamina / hostess.maxStamina;

                if (slot.selectedHighlight != null)
                    slot.selectedHighlight.SetActive(selectedHostess == hostess);

                if (slot.busyOverlay != null)
                    slot.busyOverlay.SetActive(isBusy);

                if (slot.selectButton != null)
                    slot.selectButton.interactable = !isBusy && hostess.currentStamina > 5f;
            }
        }

        public void SelectHostess(HostessData hostess)
        {
            selectedHostess = (selectedHostess == hostess) ? null : hostess;
        }

        /// <summary>
        /// Called when the player taps a table while a hostess is selected.
        /// </summary>
        public void OnTableTapped(TableController table)
        {
            if (table == null || selectedHostess == null)
                return;

            if (table.currentState == TableState.WaitingForHostess)
            {
                if (table.AssignHostess(selectedHostess))
                {
                    selectedHostess = null;
                }
            }
        }

        /// <summary>
        /// Returns Yakuza-style compatibility symbol (◎, ○, △, ✕) factoring in equipped outfits.
        /// </summary>
        public string GetCompatibilitySymbol(HostessData hostess, CustomerData customer)
        {
            if (hostess == null || customer == null)
                return string.Empty;

            HostessLoadout loadout = dressUpController != null ? dressUpController.GetLoadout(hostess.id) : null;
            List<WardrobeItem> catalog = dressUpController != null ? dressUpController.catalog : null;

            HostessStats effective = HostessStatsCalculator.GetEffectiveStats(hostess, loadout, catalog);
            int score = effective.GetAppeal(customer.preferredTrait);

            if (score >= 80) return "◎";
            if (score >= 60) return "○";
            if (score >= 40) return "△";
            return "✕";
        }

        private bool IsHostessAssigned(HostessData hostess)
        {
            foreach (var table in gameManager.tables)
            {
                if (table.gameObject.activeInHierarchy &&
                    table.currentState != TableState.Empty &&
                    table.assignedHostess == hostess)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
