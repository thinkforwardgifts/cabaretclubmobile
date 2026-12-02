#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace CabaretClub.Editor
{
    public static class CabaretAnimatorSetup
    {
        public static RuntimeAnimatorController BuildOrLoadController()
        {
            // Ensure Customer_Leonard & all Mixamo FBXs are configured as Humanoid rigs
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models/Customers", "Assets/Animations" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null && importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.SaveAndReimport();
                }
            }

            string ctrlPath = "Assets/Animations/CabaretNPC.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (existing != null && existing.parameters.Any(p => p.name == "ReactPos")) return existing;
            if (existing != null) AssetDatabase.DeleteAsset(ctrlPath);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsSitting", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsRowdy", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsFever", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("ReactPos", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("ReactNeg", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sWalk = AddClipState(sm, "Walking", "Assets/Animations/Walking.fbx");
            var sSitTalk = AddClipState(sm, "Sitting_Talking", "Assets/Animations/Sitting_Talking.fbx");
            var sSitIdle = AddClipState(sm, "Sitting_Idle", "Assets/Animations/Sitting_Idle.fbx");
            var sAngry = AddClipState(sm, "Angry", "Assets/Animations/Angry.fbx");
            var sCheer = AddClipState(sm, "Cheering", "Assets/Animations/Cheering.fbx");

            sm.defaultState = sSitTalk;

            // Transitions
            var toWalk = sm.AddAnyStateTransition(sWalk);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toWalk.canTransitionToSelf = false;

            var walkToSit = sWalk.AddTransition(sSitTalk);
            walkToSit.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            walkToSit.AddCondition(AnimatorConditionMode.If, 0, "IsSitting");

            var toAngry = sm.AddAnyStateTransition(sAngry);
            toAngry.AddCondition(AnimatorConditionMode.If, 0, "IsRowdy");
            toAngry.canTransitionToSelf = false;

            var toCheer = sm.AddAnyStateTransition(sCheer);
            toCheer.AddCondition(AnimatorConditionMode.If, 0, "IsFever");
            toCheer.canTransitionToSelf = false;

            var toReactPos = sm.AddAnyStateTransition(sCheer);
            toReactPos.AddCondition(AnimatorConditionMode.If, 0, "ReactPos");
            toReactPos.canTransitionToSelf = false;
            var posBack = sCheer.AddTransition(sSitTalk);
            posBack.hasExitTime = true;
            posBack.exitTime = 0.88f;

            var toReactNeg = sm.AddAnyStateTransition(sAngry);
            toReactNeg.AddCondition(AnimatorConditionMode.If, 0, "ReactNeg");
            toReactNeg.canTransitionToSelf = false;
            var negBack = sAngry.AddTransition(sSitTalk);
            negBack.hasExitTime = true;
            negBack.exitTime = 0.88f;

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
