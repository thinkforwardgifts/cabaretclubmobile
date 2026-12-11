using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CabaretClub.Editor
{
    public static class CabaretSceneRepair
    {
        [MenuItem("Cabaret/QA/Remove Missing Customer3D Prefabs In Gameplay")]
        public static void FixMissingCustomer3D()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
            int removed = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                var trs = root.GetComponentsInChildren<Transform>(true);
                for (int i = trs.Length - 1; i >= 0; i--)
                {
                    if (trs[i] == null) continue;
                    var go = trs[i].gameObject;
                    if (PrefabUtility.IsPrefabAssetMissing(go))
                    {
                        Object.DestroyImmediate(go);
                        removed++;
                    }
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[CabaretSceneRepair] Removed {removed} missing Customer3D prefab instances from Gameplay.unity.");
        }
    }
}
