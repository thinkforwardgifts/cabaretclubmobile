#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CabaretClub.Editor
{
    public static class CabaretAnimatorSetup
    {
        public static readonly string[] CustomerFbxPaths = {
            "Assets/Models/Customers/Customer_01_YoungSalaryman.fbx",
            "Assets/Models/Customers/Customer_02_OverworkedClerk.fbx",
            "Assets/Models/Customers/Customer_03_SalesRep.fbx",
            "Assets/Models/Customers/Customer_04_MiddleManager.fbx",
            "Assets/Models/Customers/Customer_05_NightShiftForeman.fbx",
            "Assets/Models/Customers/Customer_06_TechFounder.fbx",
            "Assets/Models/Customers/Customer_07_JuniorBanker.fbx",
            "Assets/Models/Customers/Customer_08_DrunkRegular.fbx",
            "Assets/Models/Customers/Customer_09_FlashySpender.fbx",
            "Assets/Models/Customers/Customer_10_NightlifePlayboy.fbx",
            "Assets/Models/Customers/Customer_11_SeniorAttorney.fbx",
            "Assets/Models/Customers/Customer_12_RecordProducer.fbx",
            "Assets/Models/Customers/Customer_13_DoctorSurgeon.fbx",
            "Assets/Models/Customers/Customer_14_BoutiqueOwner.fbx",
            "Assets/Models/Customers/Customer_15_DistinguishedVIP.fbx",
            "Assets/Models/Customers/Customer_16_SyndicateBoss.fbx",
            "Assets/Models/Customers/Customer_17_WhiteDinnerVIP.fbx",
            "Assets/Models/Customers/Customer_18_OldMoneyPatriarch.fbx",
            "Assets/Models/Customers/Customer_19_ForeignExecutive.fbx",
            "Assets/Models/Customers/Customer_20_OilBaronVIP.fbx"
        };
        public static readonly string[] HostessFbxPaths = {
            "Assets/Models/Hostesses/Hostess_P01_Sakura.fbx",
            "Assets/Models/Hostesses/Hostess_P02_Reiko.fbx",
            "Assets/Models/Hostesses/Hostess_P03_Kaguya.fbx",
            "Assets/Models/Hostesses/Hostess_P04_Hinata.fbx",
            "Assets/Models/Hostesses/Hostess_P05_Yuzuki.fbx",
            "Assets/Models/Hostesses/Hostess_P06_Ayaka.fbx",
            "Assets/Models/Hostesses/Recruit_CuteMini.fbx",
            "Assets/Models/Hostesses/Recruit_ClassicWrap.fbx",
            "Assets/Models/Hostesses/Recruit_KimonoGown.fbx",
            "Assets/Models/Hostesses/Recruit_LuxuryCouture.fbx"
        };
        public const string CustomerFbxPath  = "Assets/Models/Customers/Customer_01_YoungSalaryman.fbx";
        public const string HostessFbxPath   = "Assets/Models/Hostesses/Hostess_P01_Sakura.fbx";
        public const string BartenderFbxPath = "Assets/Models/Customers/Bartender_MPFB.fbx";
        public const string WaiterFbxPath    = "Assets/Models/Customers/Waiter_MPFB.fbx";
        public const string BouncerFbxPath   = "Assets/Models/Customers/Bouncer_MPFB.fbx";

        private static void ConfigureFbxClips(string fbxPath)
        {
            var imp = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (imp == null) return;

            bool dirty = false;
            if (imp.animationType != ModelImporterAnimationType.Generic)
            {
                imp.animationType = ModelImporterAnimationType.Generic;
                dirty = true;
            }
            if (imp.importAnimation != true)
            {
                imp.importAnimation = true;
                dirty = true;
            }
            if (imp.defaultClipAnimations != null && imp.defaultClipAnimations.Length > 0)
            {
                var clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
                bool clipDirty = false;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime)
                    {
                        clips[i].loopTime = true;
                        clipDirty = true;
                    }
                }
                if (clipDirty)
                {
                    imp.clipAnimations = clips;
                    dirty = true;
                }
            }
            if (dirty) imp.SaveAndReimport();

            // Extract embedded CC0 MakeHuman textures (skin, eyes, hair, suits, dresses) so URP Lit renders full crisp textures!
            string texDir = System.IO.Path.GetDirectoryName(fbxPath).Replace("\\", "/") + "/Textures";
            if (!AssetDatabase.IsValidFolder(texDir))
            {
                string parent = System.IO.Path.GetDirectoryName(fbxPath).Replace("\\", "/");
                AssetDatabase.CreateFolder(parent, "Textures");
            }
            try { imp.ExtractTextures(texDir); } catch { }
        }

        public static RuntimeAnimatorController BuildOrLoadController()
        {
            AssetDatabase.Refresh();
            foreach (var p in CustomerFbxPaths) ConfigureFbxClips(p);
            ConfigureFbxClips(BartenderFbxPath);

            string ctrlPath = "Assets/Animations/CabaretCustomer3D.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsSitting", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsRowdy", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFever", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("ReactPos", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("ReactNeg", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Wave", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sWalk    = AddNamedClip(sm, "Walking",         CustomerFbxPath, "Walk_Natural");
            var sSitIdle = AddNamedClip(sm, "Sitting_Idle",    CustomerFbxPath, "Seated_Idle");
            var sSitTalk = AddNamedClip(sm, "Sitting_Talking", CustomerFbxPath, "Seated_Chatting");
            var sWave    = AddNamedClip(sm, "Waving",          CustomerFbxPath, "Waving");
            var sAngry   = AddNamedClip(sm, "Angry",           CustomerFbxPath, "Angry_Rowdy");
            var sCheer   = AddNamedClip(sm, "Cheering",        CustomerFbxPath, "Happy_Cheer");

            sm.defaultState = sSitIdle;

            // Walk <-> Seated Idle / Chatting
            var toWalk = sm.AddAnyStateTransition(sWalk);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toWalk.canTransitionToSelf = false;
            toWalk.duration = 0.22f;

            var walkToIdle = sWalk.AddTransition(sSitIdle);
            walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            walkToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            walkToIdle.duration = 0.28f;

            var walkToTalk = sWalk.AddTransition(sSitTalk);
            walkToTalk.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            walkToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");
            walkToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
            walkToTalk.duration = 0.28f;

            var idleToTalk = sSitIdle.AddTransition(sSitTalk);
            idleToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
            idleToTalk.duration = 0.25f;

            var talkToIdle = sSitTalk.AddTransition(sSitIdle);
            talkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            talkToIdle.duration = 0.25f;

            // Waving
            var toWave = sm.AddAnyStateTransition(sWave);
            toWave.AddCondition(AnimatorConditionMode.If, 0, "Wave");
            toWave.canTransitionToSelf = false;
            toWave.duration = 0.20f;
            var waveBack = sWave.AddTransition(sSitIdle);
            waveBack.hasExitTime = true; waveBack.exitTime = 0.90f; waveBack.duration = 0.22f;

            // Fever / Positive Cheer
            var toFever = sm.AddAnyStateTransition(sCheer);
            toFever.AddCondition(AnimatorConditionMode.If, 0, "IsFever");
            toFever.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");
            toFever.canTransitionToSelf = false;
            toFever.duration = 0.20f;

            var toReactPos = sm.AddAnyStateTransition(sCheer);
            toReactPos.AddCondition(AnimatorConditionMode.If, 0, "ReactPos");
            toReactPos.canTransitionToSelf = false;
            toReactPos.duration = 0.20f;

            var cheerBack = sCheer.AddTransition(sSitTalk);
            cheerBack.hasExitTime = true; cheerBack.exitTime = 0.90f; cheerBack.duration = 0.22f;
            cheerBack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFever");

            // Angry / Rowdy
            var toRowdy = sm.AddAnyStateTransition(sAngry);
            toRowdy.AddCondition(AnimatorConditionMode.If, 0, "IsRowdy");
            toRowdy.canTransitionToSelf = false;
            toRowdy.duration = 0.18f;

            var toReactNeg = sm.AddAnyStateTransition(sAngry);
            toReactNeg.AddCondition(AnimatorConditionMode.If, 0, "ReactNeg");
            toReactNeg.canTransitionToSelf = false;
            toReactNeg.duration = 0.18f;

            var angryBack = sAngry.AddTransition(sSitTalk);
            angryBack.hasExitTime = true; angryBack.exitTime = 0.90f; angryBack.duration = 0.22f;
            angryBack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRowdy");

            AssetDatabase.SaveAssets();
            return ctrl;
        }

        public static RuntimeAnimatorController BuildOrLoadHostessController()
        {
            AssetDatabase.Refresh();
            foreach (var p in HostessFbxPaths) ConfigureFbxClips(p);

            string ctrlPath = "Assets/Animations/CabaretHostess3D.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFever", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("HandSignalIdx", AnimatorControllerParameterType.Int); // -1=None, 0..5 = 6 Yakuza 0 Hand Signals!
            ctrl.AddParameter("ReactPos", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle   = AddNamedClip(sm, "Seated_Idle",     HostessFbxPath, "Seated_Idle");
            var sChat   = AddNamedClip(sm, "Seated_Chatting", HostessFbxPath, "Seated_Chatting");
            var sCheer  = AddNamedClip(sm, "Happy_Cheer",     HostessFbxPath, "Happy_Cheer");
            var sSig0   = AddNamedClip(sm, "Sig_GuestGlass",  HostessFbxPath, "Sig_GuestGlass");
            var sSig1   = AddNamedClip(sm, "Sig_LadysGlass",  HostessFbxPath, "Sig_LadysGlass");
            var sSig2   = AddNamedClip(sm, "Sig_Ice",         HostessFbxPath, "Sig_Ice");
            var sSig3   = AddNamedClip(sm, "Sig_Ashtray",     HostessFbxPath, "Sig_Ashtray");
            var sSig4   = AddNamedClip(sm, "Sig_Menu",        HostessFbxPath, "Sig_Menu");
            var sSig5   = AddNamedClip(sm, "Sig_Towel",       HostessFbxPath, "Sig_Towel");

            sm.defaultState = sChat;

            var idleToChat = sIdle.AddTransition(sChat);
            idleToChat.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
            idleToChat.duration = 0.22f;

            var chatToIdle = sChat.AddTransition(sIdle);
            chatToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            chatToIdle.duration = 0.22f;

            // Fever / Positive Cheer
            var toFever = sm.AddAnyStateTransition(sCheer);
            toFever.AddCondition(AnimatorConditionMode.If, 0, "IsFever");
            toFever.AddCondition(AnimatorConditionMode.Equals, -1, "HandSignalIdx");
            toFever.canTransitionToSelf = false;
            toFever.duration = 0.20f;

            var toPos = sm.AddAnyStateTransition(sCheer);
            toPos.AddCondition(AnimatorConditionMode.If, 0, "ReactPos");
            toPos.canTransitionToSelf = false;
            toPos.duration = 0.18f;

            var cheerBack = sCheer.AddTransition(sChat);
            cheerBack.hasExitTime = true; cheerBack.exitTime = 0.90f; cheerBack.duration = 0.22f;
            cheerBack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFever");

            // All 6 Physical 3D Hand Signals!
            AnimatorState[] sigStates = { sSig0, sSig1, sSig2, sSig3, sSig4, sSig5 };
            for (int idx = 0; idx < sigStates.Length; idx++)
            {
                var toSig = sm.AddAnyStateTransition(sigStates[idx]);
                toSig.AddCondition(AnimatorConditionMode.Equals, idx, "HandSignalIdx");
                toSig.canTransitionToSelf = false;
                toSig.duration = 0.18f;

                var backChat = sigStates[idx].AddTransition(sChat);
                backChat.AddCondition(AnimatorConditionMode.Equals, -1, "HandSignalIdx");
                backChat.duration = 0.22f;
            }

            AssetDatabase.SaveAssets();
            return ctrl;
        }

        public static RuntimeAnimatorController BuildOrLoadBartenderController()
        {
            AssetDatabase.Refresh();
            ConfigureFbxClips(BartenderFbxPath);
            string ctrlPath = "Assets/Animations/CabaretBartender3D.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            sm.defaultState = AddNamedClip(sm, "Bar_Idle", BartenderFbxPath, "Bar_Idle");
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        public static RuntimeAnimatorController BuildOrLoadStaffController(string fbxPath, string ctrlName)
        {
            AssetDatabase.Refresh();
            ConfigureFbxClips(fbxPath);
            string ctrlPath = $"Assets/Animations/{ctrlName}.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            var sm = ctrl.layers[0].stateMachine;
            sm.defaultState = AddNamedClip(sm, "Staff_Idle", fbxPath, "Staff_Idle");
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimatorState AddNamedClip(AnimatorStateMachine sm, string stateName, string fbxPath, string clipContains)
        {
            var state = sm.AddState(stateName);
            var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToArray();
            var match = clips.FirstOrDefault(c => c.name.Contains(clipContains)) ?? clips.FirstOrDefault();
            if (match != null) state.motion = match;
            return state;
        }
    }
}
#endif
