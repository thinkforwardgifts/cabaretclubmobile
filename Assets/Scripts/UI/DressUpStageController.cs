using UnityEngine;
using UnityEngine.EventSystems;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Isolated 3D Dress-Up Studio stage + RenderTexture camera for previewing
    /// the 8 Headliners with 5-slot 3D Accessories in the Dressing Room menu.
    /// </summary>
    public class DressUpStageController : MonoBehaviour
    {
        private static readonly Vector3 StageOrigin = new Vector3(0f, -60f, 0f);

        private GameObject stageRoot;
        private GameObject studioProp;
        private GameObject currentModel;
        private Camera stageCamera;
        private RenderTexture renderTex;
        private string loadedHostessId;
        private float currentYaw = 22f;
        private bool closeupMode = true;

        public RenderTexture Texture
        {
            get
            {
                EnsureRenderTexture();
                return renderTex;
            }
        }

        public bool IsCloseup => closeupMode;

        private void EnsureRenderTexture()
        {
            if (renderTex == null)
            {
                renderTex = new RenderTexture(960, 1120, 24, RenderTextureFormat.Default);
                renderTex.antiAliasing = 1;
                renderTex.Create();
            }
        }

        public void ShowHeadliner(HostessData hostess, bool closeup)
        {
            closeupMode = closeup;
            EnsureStage();

            if (hostess == null || !hostess.IsHeadliner) return;

            if (loadedHostessId != hostess.id || currentModel == null)
            {
                if (currentModel != null) Destroy(currentModel);
                loadedHostessId = hostess.id;

                int platNum = 1;
                if (hostess.id.StartsWith("hos_") && int.TryParse(hostess.id.Substring(4), out int n))
                    platNum = Mathf.Clamp(n, 1, 8);

                var prefab = Resources.Load<GameObject>($"HostessModels_v2/Hostess_Plat_{platNum:00}_v2");
                if (prefab != null)
                {
                    currentModel = Instantiate(prefab, stageRoot.transform);
                    currentModel.name = $"DressUpModel_{hostess.id}";
                    currentModel.transform.localPosition = Vector3.zero;
                    currentModel.transform.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
                    currentModel.transform.localScale = Vector3.one;
                    CabaretCharacterShaderHelper.ApplyAnimeToonShader(currentModel);

                    var anim = currentModel.GetComponent<Animator>() ?? currentModel.AddComponent<Animator>();
                    var ctrl = Resources.Load<RuntimeAnimatorController>("Animations/HostessIdleController");
                    if (ctrl != null) anim.runtimeAnimatorController = ctrl;
                }
            }

            if (currentModel != null)
            {
                currentModel.transform.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
                Accessory3DApplier.ApplyAll(currentModel, hostess.id, hostess.GetEquippedAccessoryIds());
            }

            UpdateCameraTransform();
            if (stageCamera != null)
                stageCamera.Render();
        }

        public void RotateBy(float deltaDegrees)
        {
            currentYaw = Mathf.Repeat(currentYaw + deltaDegrees, 360f);
            if (currentModel != null)
                currentModel.transform.localRotation = Quaternion.Euler(0f, currentYaw, 0f);
        }

        public void SetCloseup(bool closeup)
        {
            closeupMode = closeup;
            UpdateCameraTransform();
            if (stageCamera != null)
                stageCamera.Render();
        }

        private void EnsureStage()
        {
            EnsureRenderTexture();
            if (stageRoot != null) return;

            stageRoot = new GameObject("DressUpStudioStage");
            stageRoot.transform.position = StageOrigin;

            var camGo = new GameObject("DressUpStageCamera");
            camGo.transform.SetParent(stageRoot.transform, false);
            stageCamera = camGo.AddComponent<Camera>();
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = new Color(0.20f, 0.03f, 0.09f, 1f);
            stageCamera.fieldOfView = 30f;
            stageCamera.nearClipPlane = 0.05f;
            stageCamera.farClipPlane = 30f;
            stageCamera.cullingMask = -1;
            stageCamera.allowHDR = false;
            stageCamera.allowMSAA = false;
            stageCamera.targetTexture = renderTex;

            // Warm 3-point studio lighting
            CreateLight("KeyLight",  new Vector3( 1.2f, 2.2f,  1.6f), 1.6f, new Color(1.00f, 0.94f, 0.86f));
            CreateLight("FillLight", new Vector3(-1.4f, 1.7f,  1.4f), 0.95f, new Color(0.86f, 0.90f, 1.00f));
            CreateLight("RimLight",  new Vector3( 0.0f, 2.3f, -1.5f), 1.15f, new Color(1.00f, 0.82f, 0.92f));
        }

        private void CreateLight(string lightName, Vector3 localPos, float intensity, Color col)
        {
            var go = new GameObject(lightName);
            go.transform.SetParent(stageRoot.transform, false);
            go.transform.localPosition = localPos;
            go.transform.LookAt(StageOrigin + new Vector3(0f, 1.35f, 0f));
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.range = 8f;
            lt.intensity = intensity;
            lt.color = col;
        }

        private void UpdateCameraTransform()
        {
            if (stageCamera == null || stageRoot == null) return;

            Bounds b = new Bounds(StageOrigin + new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.7f, 0.6f));
            bool hasBounds = false;
            if (currentModel != null)
            {
                var renderers = currentModel.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null || !renderers[i].enabled) continue;
                    if (!hasBounds) { b = renderers[i].bounds; hasBounds = true; }
                    else b.Encapsulate(renderers[i].bounds);
                }
            }

            float h = Mathf.Max(0.4f, b.size.y);
            Vector3 target = closeupMode
                ? new Vector3(b.center.x, b.min.y + h * 0.76f, b.center.z)
                : new Vector3(b.center.x, b.center.y, b.center.z);
            float dist = closeupMode ? Mathf.Max(0.9f, h * 0.82f) : Mathf.Max(1.8f, h * 1.95f);
            Vector3 offset = new Vector3(0f, closeupMode ? h * 0.03f : h * 0.12f, dist);

            stageCamera.transform.position = target + offset;
            stageCamera.transform.LookAt(target);
        }

        public void HideStage()
        {
            if (stageRoot != null)
                stageRoot.SetActive(false);
        }

        public void ShowStage()
        {
            if (stageRoot != null)
                stageRoot.SetActive(true);
        }

        private void OnDestroy()
        {
            if (stageRoot != null) Destroy(stageRoot);
            if (renderTex != null)
            {
                renderTex.Release();
                Destroy(renderTex);
            }
        }
    }

    /// <summary>Drag handler for rotating the 3D Headliner model inside the Dressing Room RawImage.</summary>
    public class DressUpDragRotator : MonoBehaviour, IDragHandler
    {
        public DressUpStageController stage;
        public void OnDrag(PointerEventData eventData)
        {
            if (stage != null)
                stage.RotateBy(-eventData.delta.x * 0.65f);
        }
    }
}
