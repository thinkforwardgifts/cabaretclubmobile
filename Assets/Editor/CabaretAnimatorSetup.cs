#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CabaretClub.Editor
{
    public static class CabaretAnimatorSetup
    {
        private static readonly string[] LoopingAnims = { "Walking", "Sitting_Idle", "Sitting_Talking" };

        public static RuntimeAnimatorController BuildOrLoadController()
        {
            // Ensure all Mixamo Customer & Animation FBXs are Humanoid + proper Loop Time so characters never freeze!
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models/Customers", "Assets/Animations" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) continue;

                bool dirty = false;
                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    dirty = true;
                }

                bool shouldLoop = LoopingAnims.Any(a => path.EndsWith(a + ".fbx"));
                if (shouldLoop && importer.defaultClipAnimations != null && importer.defaultClipAnimations.Length > 0)
                {
                    var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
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
                        importer.clipAnimations = clips;
                        dirty = true;
                    }
                }

                if (dirty) importer.SaveAndReimport();
            }

            string ctrlPath = "Assets/Animations/CabaretNPC.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null && existing.parameters.Any(p => p.name == "Wave")) return existing;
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
            var sWalk    = AddClipState(sm, "Walking",         "Assets/Animations/Walking.fbx");
            var sSitIdle = AddClipState(sm, "Sitting_Idle",    "Assets/Animations/Sitting_Idle.fbx");
            var sSitTalk = AddClipState(sm, "Sitting_Talking", "Assets/Animations/Sitting_Talking.fbx");
            var sWave    = AddClipState(sm, "Waving",          "Assets/Animations/Waving.fbx");
            var sAngry   = AddClipState(sm, "Angry",           "Assets/Animations/Angry.fbx");
            var sCheer   = AddClipState(sm, "Cheering",        "Assets/Animations/Cheering.fbx");

            sm.defaultState = sSitIdle;

            // 1. Walk-in from Grand Entrance doorway -> Sit down into Idle or Talking
            var toWalk = sm.AddAnyStateTransition(sWalk);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toWalk.canTransitionToSelf = false;
            toWalk.duration = 0.18f;

            var walkToIdle = sWalk.AddTransition(sSitIdle);
            walkToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            walkToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            walkToIdle.duration = 0.22f;

            var walkToTalk = sWalk.AddTransition(sSitTalk);
            walkToTalk.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            walkToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");
            walkToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
            walkToTalk.duration = 0.22f;

            // 2. Seated Idle (waiting alone) <-> Seated Talking (hostess assigned)
            var idleToTalk = sSitIdle.AddTransition(sSitTalk);
            idleToTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");
            idleToTalk.duration = 0.25f;

            var talkToIdle = sSitTalk.AddTransition(sSitIdle);
            talkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            talkToIdle.duration = 0.25f;

            // 3. Waving (Flagging manager for Checkout / Impatient wait)
            var toWave = sm.AddAnyStateTransition(sWave);
            toWave.AddCondition(AnimatorConditionMode.If, 0, "Wave");
            toWave.canTransitionToSelf = false;
            toWave.duration = 0.20f;
            var waveBackIdle = sWave.AddTransition(sSitIdle);
            waveBackIdle.hasExitTime = true; waveBackIdle.exitTime = 0.85f; waveBackIdle.duration = 0.22f;
            waveBackIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsTalking");
            var waveBackTalk = sWave.AddTransition(sSitTalk);
            waveBackTalk.hasExitTime = true; waveBackTalk.exitTime = 0.85f; waveBackTalk.duration = 0.22f;
            waveBackTalk.AddCondition(AnimatorConditionMode.If, 0, "IsTalking");

            // 4. Positive Reaction & Fever Celebration -> Smooth return to Talking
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
            cheerBack.hasExitTime = true; cheerBack.exitTime = 0.88f; cheerBack.duration = 0.22f;
            cheerBack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFever");

            // 5. Negative Reaction & Rowdy Trouble -> Smooth return to Talking once resolved
            var toRowdy = sm.AddAnyStateTransition(sAngry);
            toRowdy.AddCondition(AnimatorConditionMode.If, 0, "IsRowdy");
            toRowdy.canTransitionToSelf = false;
            toRowdy.duration = 0.20f;

            var toReactNeg = sm.AddAnyStateTransition(sAngry);
            toReactNeg.AddCondition(AnimatorConditionMode.If, 0, "ReactNeg");
            toReactNeg.canTransitionToSelf = false;
            toReactNeg.duration = 0.20f;

            var angryBack = sAngry.AddTransition(sSitTalk);
            angryBack.hasExitTime = true; angryBack.exitTime = 0.88f; angryBack.duration = 0.22f;
            angryBack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsRowdy");

            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimatorState AddClipState(AnimatorStateMachine sm, string stateName, string fbxPath)
        {
            var state = sm.AddState(stateName);
            var clip = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip != null) state.motion = clip;
            return state;
        }
    }
}
#endif
