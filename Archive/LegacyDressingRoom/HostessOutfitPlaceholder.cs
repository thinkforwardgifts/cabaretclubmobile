using System;

namespace CabaretClub.Core
{
    /// <summary>
    /// Archived from GameModels.cs — Look stats (Bold/Elegant/Sweet/Playful) are now trained
    /// via Date Option Training instead of Dressing Room outfit placeholders.
    /// </summary>
    [Serializable]
    public class HostessOutfitPlaceholder
    {
        public string equippedOutfitId = "default";
        public string equippedOutfitName = "Signature Gown";
        public int sexyBonus = 0;
        public int beautyBonus = 0;
        public int cuteBonus = 0;
        public int funnyBonus = 0;
        public int serviceBonus = 0;

        public int GetLookBonus(AppealTrait trait) => trait switch
        {
            AppealTrait.Sexy   => sexyBonus,
            AppealTrait.Beauty => beautyBonus,
            AppealTrait.Cute   => cuteBonus,
            AppealTrait.Funny  => funnyBonus,
            _                  => 0
        };
    }
}
