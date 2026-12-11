using System;
using UnityEngine;
using CabaretClub.Core;

namespace CabaretClub.Monetization
{
    public enum RewardedAdType
    {
        DoubleShiftCash,
        InstantSpaRecovery,
        FreeBarRestock,
        WatchForDiamonds
    }

    /// <summary>
    /// Handles Free (Ads) vs Paid (No Ads + 12-Table Expansion) monetization hooks.
    /// Compiles cleanly out of the box; wire Unity Ads / LevelPlay & Unity IAP callbacks when ready.
    /// </summary>
    public class AdAndIapManager : MonoBehaviour
    {
        [Header("References")]
        public ClubTierConfig tierConfig;
        public ClubProgressionManager progression;

        [Header("Ad Pacing (Free Tier Only)")]
        public int shiftsBetweenInterstitials = 1;
        private int shiftsCompletedSinceAd = 0;

        public bool IsAdFree => tierConfig != null && tierConfig.isPaidExpansionUnlocked;

        public void OnShiftCompleted(bool wasBossBattle = false)
        {
            if (IsAdFree || wasBossBattle) return;

            shiftsCompletedSinceAd++;
            if (shiftsCompletedSinceAd >= shiftsBetweenInterstitials)
            {
                shiftsCompletedSinceAd = 0;
                ShowInterstitialAd();
            }
        }

        public void ShowRewardedAd(RewardedAdType rewardType, Action onRewardGranted)
        {
            if (IsAdFree)
            {
                // Paid VIP players get rewarded bonuses immediately with zero ads!
                onRewardGranted?.Invoke();
                return;
            }

            // TODO: Replace with Unity Ads / LevelPlay ShowAd() callback once SDK is imported
            Debug.Log($"[AdAndIapManager] Showing Rewarded Ad for {rewardType}...");
            onRewardGranted?.Invoke();
        }

        public void PurchaseNoAdsAnd12Tables()
        {
            // TODO: Trigger Unity IAP Purchase("remove_ads_399") and call UnlockPaid on receipt
            if (tierConfig != null)
            {
                tierConfig.UnlockPaidExpansion();
                Debug.Log("[AdAndIapManager] Remove Ads ($3.99) unlocked!");
            }
        }

        public void PurchaseCashPack(int cashAmount, string productId)
        {
            // TODO: Trigger Unity IAP Purchase(productId) and credit on receipt
            if (progression != null)
            {
                progression.clubCash += cashAmount;
                progression.SaveGame();
                Debug.Log($"[AdAndIapManager] Purchased {productId}: +¥{cashAmount:N0}!");
            }
        }

        public void PurchaseDiamondPack(int diamondAmount, string productId)
        {
            // TODO: Trigger Unity IAP Purchase(productId) and credit on receipt
            if (progression != null)
            {
                progression.diamonds += diamondAmount;
                progression.SaveGame();
                Debug.Log($"[AdAndIapManager] Purchased {productId}: +{diamondAmount:N0} Diamonds!");
            }
        }

        private void ShowInterstitialAd()
        {
            // TODO: Replace with Unity Ads / LevelPlay interstitial call
            Debug.Log("[AdAndIapManager] Showing between-shift Interstitial Ad (Free Tier).");
        }
    }
}
