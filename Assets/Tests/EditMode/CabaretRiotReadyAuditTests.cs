using NUnit.Framework;
using UnityEngine;
using CabaretClub.Floor;

namespace CabaretClub.Tests
{
    public class CabaretRiotReadyAuditTests
    {
        [Test]
        public void All_Required_Music_Tracks_Exist_In_Resources()
        {
            string[] tracks =
            {
                "Audio/Music/BGM_Title_Atmosphere",
                "Audio/Music/BGM_Club_Main",
                "Audio/Music/BGM_Makeover_Runway",
                "Audio/Music/BGM_Shift_FloorLoop",
                "Audio/Music/BGM_Fever_PartyTime",
                "Audio/Music/BGM_Boss_RivalBattle",
                "Audio/Music/STING_Shift_Results"
            };
            foreach (var path in tracks)
                Assert.IsNotNull(Resources.Load<AudioClip>(path), $"Missing music clip: {path}");
        }

        [Test]
        public void All_Core_And_New_SFX_Exist_In_Resources()
        {
            string[] sfx =
            {
                "Audio/SFX/SFX_UI_Click_Soft",
                "Audio/SFX/SFX_UI_Confirm_Gold",
                "Audio/SFX/SFX_UI_Panel_Transition",
                "Audio/SFX/SFX_Guest_Arrive_Chime",
                "Audio/SFX/SFX_Hostess_Assign_Confirm",
                "Audio/SFX/SFX_Match_Positive_Sting",
                "Audio/SFX/SFX_Match_Negative_Tone",
                "Audio/SFX/SFX_Cash_Checkout_Register",
                "Audio/SFX/SFX_Fever_Activate_Burst",
                "Audio/SFX/SFX_Fever_Gauge_Tick",
                "Audio/SFX/SFX_Trouble_Alert_Soft",
                "Audio/SFX/SFX_Timer_Warning_Pulse",
                "Audio/SFX/SFX_HandSignal_Prompt",
                "Audio/SFX/SFX_HandSignal_Success",
                "Audio/SFX/SFX_Champagne_Pop",
                "Audio/SFX/SFX_Makeover_Equip",
                "Audio/SFX/SFX_HP_Recover_Rest"
            };
            foreach (var path in sfx)
                Assert.IsNotNull(Resources.Load<AudioClip>(path), $"Missing SFX clip: {path}");
        }

        [Test]
        public void Stylized_Shaders_Are_Found_And_Supported()
        {
            var toon = Shader.Find("CabaretClub/URP/AnimeToon");
            var env = Shader.Find("CabaretClub/URP/AnimeEnv");
            var shimmer = Shader.Find("CabaretClub/UI/GaugeShimmer");
            Assert.IsNotNull(toon, "CabaretClub/URP/AnimeToon shader missing");
            Assert.IsNotNull(env, "CabaretClub/URP/AnimeEnv shader missing");
            Assert.IsNotNull(shimmer, "CabaretClub/UI/GaugeShimmer shader missing");
            Assert.IsTrue(toon.isSupported, "AnimeToon shader not supported on current platform");
            Assert.IsTrue(env.isSupported, "AnimeEnv shader not supported on current platform");
            Assert.IsTrue(shimmer.isSupported, "GaugeShimmer shader not supported on current platform");
        }

        [Test]
        public void Prebaked_VFX_Flipbooks_And_UI_Icons_Exist_In_Resources()
        {
            string[] paths =
            {
                "VFX/VFX_CoinFlipbook",
                "VFX/VFX_ConfettiFlipbook",
                "VFX/VFX_HeartFlipbook",
                "VFX/VFX_RingFlipbook",
                "VFX/VFX_SparkleFlipbook",
                "UI/ArtDeco_Frame",
                "UI/Studio_HairlineBox",
                "UI/Icons/Trait_Sexy",
                "UI/Icons/Trait_Beauty",
                "UI/Icons/Trait_Cute",
                "UI/Icons/Trait_Funny",
                "UI/Icons/Stat_Talk",
                "UI/Icons/Stat_Party",
                "UI/Icons/Stat_Love",
                "UI/Icons/Stat_Skill",
                "UI/Icons/Signal_GuestGlass",
                "UI/Icons/Signal_GuestAshtray",
                "UI/Icons/Signal_GuestMenu",
                "UI/Icons/Signal_OshiboriTowel",
                "UI/Icons/Signal_IceBucket",
                "UI/Icons/Signal_CheckPlease",
                "UI/Icons/Bar_Champagne",
                "UI/Icons/Bar_Whisky",
                "UI/Icons/Bar_Cocktail",
                "UI/Icons/Bar_Fruit"
            };
            foreach (var p in paths)
                Assert.IsNotNull(Resources.Load<Texture2D>(p), $"Missing Resources texture: {p}");
        }

        [Test]
        public void Disco_Centerpiece_Catalog_Entry_Exists()
        {
            bool found = false;
            foreach (var cp in ClubDecorCatalog.Centerpieces)
            {
                if (cp.id == "cp_disco") { found = true; break; }
            }
            Assert.IsTrue(found, "cp_disco centerpiece missing from ClubDecorCatalog");
        }
    }
}
