using UnityEngine;

namespace CabaretClub.Monetization
{
    /// <summary>
    /// Controls Free vs Paid (VIP Expansion) feature gating.
    /// Free: 1 Wing (up to 6 tables).
    /// Paid: 2 Scrollable Wings (up to 12 tables) + Offscreen Thought-Bubble (!) Alerts.
    /// </summary>
    [CreateAssetMenu(fileName = "ClubTierConfig", menuName = "CabaretClub/Club Tier Config")]
    public class ClubTierConfig : ScriptableObject
    {
        [Header("Edition")]
        public bool isPaidExpansionUnlocked = false;

        [Header("Table Limits")]
        public int freeMaxTables = 6;
        public int paidMaxTables = 12;

        public int ActiveMaxTables => isPaidExpansionUnlocked ? paidMaxTables : freeMaxTables;
        public bool CanScrollSecondWing => isPaidExpansionUnlocked;
        public bool EnableOffscreenAlerts => isPaidExpansionUnlocked;

        public void UnlockPaidExpansion()
        {
            isPaidExpansionUnlocked = true;
            PlayerPrefs.SetInt("Cabaret_PaidUnlocked", 1);
            PlayerPrefs.Save();
        }

        public void LoadSavedTier()
        {
            isPaidExpansionUnlocked = PlayerPrefs.GetInt("Cabaret_PaidUnlocked", 0) == 1;
        }
    }
}
