using UnityEngine;
using UnityEngine.UI;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Self-contained 3D spinning item pedestal rendered into a RawImage RenderTexture
    /// for the Styling Suite preview (no hostess camera zoom required).
    /// </summary>
    public class StylingItem3DSpinner : MonoBehaviour
    {
        private RenderTexture _rt;
        private GameObject _stageRoot;
        private Transform _turntable;
        private Material _primaryMat;
        private Material _accentMat;
        private Material _pedestalMat;

        public static void AttachTo(RawImage targetImage, StylingItemDef item)
        {
            if (targetImage == null || item == null) return;
            var spinner = targetImage.gameObject.GetComponent<StylingItem3DSpinner>();
            if (spinner == null)
                spinner = targetImage.gameObject.AddComponent<StylingItem3DSpinner>();
            spinner.BuildOrUpdate(targetImage, item);
        }

        private void BuildOrUpdate(RawImage targetImage, StylingItemDef item)
        {
            if (_rt == null)
            {
                _rt = new RenderTexture(360, 360, 16, RenderTextureFormat.ARGB32);
                _rt.Create();
            }
            targetImage.texture = _rt;
            targetImage.color = Color.white;

            if (_stageRoot != null)
            {
                Destroy(_stageRoot);
                _stageRoot = null;
            }

            _stageRoot = new GameObject("Styling3DSpinnerStage");
            _stageRoot.transform.position = new Vector3(450f, -120f, 450f);

            var camGo = new GameObject("SpinnerCamera", typeof(Camera));
            camGo.transform.SetParent(_stageRoot.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.55f, -2.05f);
            camGo.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            var cam = camGo.GetComponent<Camera>();
            cam.targetTexture = _rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.04f, 0.08f, 1f);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;

            var keyGo = new GameObject("KeyLight", typeof(Light));
            keyGo.transform.SetParent(_stageRoot.transform, false);
            keyGo.transform.localRotation = Quaternion.Euler(35f, -35f, 0f);
            var keyL = keyGo.GetComponent<Light>();
            keyL.type = LightType.Directional;
            keyL.intensity = 1.6f;
            keyL.color = new Color(1.0f, 0.96f, 0.90f);

            var rimGo = new GameObject("RimLight", typeof(Light));
            rimGo.transform.SetParent(_stageRoot.transform, false);
            rimGo.transform.localRotation = Quaternion.Euler(20f, 145f, 0f);
            var rimL = rimGo.GetComponent<Light>();
            rimL.type = LightType.Directional;
            rimL.intensity = 0.85f;
            rimL.color = new Color(0.65f, 0.85f, 1.0f);

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _primaryMat = MakeMat(shader, item.primaryColor, 0.55f, 0.25f);
            _accentMat  = MakeMat(shader, item.accentColor,  0.82f, 0.85f);
            _pedestalMat = MakeMat(shader, new Color(0.22f, 0.12f, 0.18f), 0.4f, 0.2f);

            // Velvet & gold pedestal disc
            var baseDisc = CreatePart(PrimitiveType.Cylinder, _stageRoot.transform, _pedestalMat, new Vector3(0f, -0.36f, 0f), new Vector3(0.86f, 0.045f, 0.86f));
            CreatePart(PrimitiveType.Cylinder, baseDisc.transform, _accentMat, new Vector3(0f, 0.55f, 0f), new Vector3(1.03f, 0.22f, 1.03f));

            var ttGo = new GameObject("Turntable");
            ttGo.transform.SetParent(_stageRoot.transform, false);
            ttGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            _turntable = ttGo.transform;

            BuildItemGeometry(item.meshKind);
        }

        private void Update()
        {
            if (_turntable != null)
                _turntable.Rotate(0f, 38f * Time.unscaledDeltaTime, 0f, Space.World);
        }

        private void BuildItemGeometry(StylingMeshKind kind)
        {
            switch (kind)
            {
                case StylingMeshKind.DressLong:
                    CreatePart(PrimitiveType.Cylinder, _turntable, _primaryMat, new Vector3(0f, -0.18f, 0f), new Vector3(0.46f, 0.28f, 0.40f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _primaryMat, new Vector3(0f,  0.18f, 0f), new Vector3(0.32f, 0.34f, 0.26f));
                    CreatePart(PrimitiveType.Cylinder, _turntable, _accentMat,  new Vector3(0f,  0.04f, 0f), new Vector3(0.30f, 0.03f, 0.25f));
                    break;

                case StylingMeshKind.DressCocktail:
                    CreatePart(PrimitiveType.Cylinder, _turntable, _primaryMat, new Vector3(0f, -0.10f, 0f), new Vector3(0.44f, 0.16f, 0.42f));
                    CreatePart(PrimitiveType.Capsule,  _turntable, _primaryMat, new Vector3(0f,  0.16f, 0f), new Vector3(0.28f, 0.22f, 0.24f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f,  0.04f, -0.14f), new Vector3(0.18f, 0.08f, 0.06f));
                    break;

                case StylingMeshKind.Tiara:
                    CreatePart(PrimitiveType.Cylinder, _turntable, _primaryMat, new Vector3(0f, 0.00f, 0f), new Vector3(0.62f, 0.04f, 0.62f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f, 0.15f, -0.26f), new Vector3(0.14f, 0.22f, 0.06f), new Vector3(0, 0, 45f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(-0.22f, 0.10f, -0.16f), new Vector3(0.10f, 0.14f, 0.08f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(0.22f, 0.10f, -0.16f), new Vector3(0.10f, 0.14f, 0.08f));
                    break;

                case StylingMeshKind.Perfume:
                    CreatePart(PrimitiveType.Cube,     _turntable, _primaryMat, new Vector3(0f, 0.02f, 0f), new Vector3(0.44f, 0.44f, 0.26f));
                    CreatePart(PrimitiveType.Cylinder, _turntable, _accentMat,  new Vector3(0f, 0.30f, 0f), new Vector3(0.16f, 0.08f, 0.16f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(0f, 0.42f, 0f), new Vector3(0.22f, 0.22f, 0.22f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f, 0.02f, -0.135f), new Vector3(0.24f, 0.22f, 0.02f));
                    break;

                case StylingMeshKind.Clutch:
                    CreatePart(PrimitiveType.Cube,     _turntable, _primaryMat, new Vector3(0f, 0.04f, 0f), new Vector3(0.64f, 0.34f, 0.18f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f, 0.14f, -0.095f), new Vector3(0.22f, 0.10f, 0.03f));
                    CreatePart(PrimitiveType.Cylinder, _turntable, _accentMat,  new Vector3(0f, 0.24f, 0f), new Vector3(0.56f, 0.02f, 0.04f));
                    break;

                case StylingMeshKind.Heels:
                    CreatePart(PrimitiveType.Cube,     _turntable, _primaryMat, new Vector3(0f, -0.08f, 0.04f), new Vector3(0.22f, 0.08f, 0.54f), new Vector3(-18f, 0, 0));
                    CreatePart(PrimitiveType.Cylinder, _turntable, _accentMat,  new Vector3(0f, -0.14f, 0.22f), new Vector3(0.05f, 0.16f, 0.05f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _primaryMat, new Vector3(0f, -0.14f, -0.18f), new Vector3(0.22f, 0.14f, 0.26f));
                    break;

                case StylingMeshKind.Watch:
                    CreatePart(PrimitiveType.Cylinder, _turntable, _primaryMat, new Vector3(0f, 0.06f, 0f), new Vector3(0.36f, 0.06f, 0.36f), new Vector3(70f, 0, 0));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f, 0.06f, -0.02f), new Vector3(0.18f, 0.44f, 0.12f));
                    break;

                case StylingMeshKind.Choker:
                    CreatePart(PrimitiveType.Cylinder, _turntable, _primaryMat, new Vector3(0f, 0.06f, 0f), new Vector3(0.54f, 0.06f, 0.54f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _accentMat,  new Vector3(0f, 0.00f, -0.27f), new Vector3(0.14f, 0.14f, 0.06f), new Vector3(0, 0, 45f));
                    break;

                case StylingMeshKind.Earrings:
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(-0.18f, 0.22f, 0f), new Vector3(0.10f, 0.10f, 0.10f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _primaryMat, new Vector3(-0.18f, 0.02f, 0f), new Vector3(0.18f, 0.22f, 0.18f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(0.18f,  0.22f, 0f), new Vector3(0.10f, 0.10f, 0.10f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _primaryMat, new Vector3(0.18f,  0.02f, 0f), new Vector3(0.18f, 0.22f, 0.18f));
                    break;

                case StylingMeshKind.FurStole:
                    CreatePart(PrimitiveType.Capsule,  _turntable, _primaryMat, new Vector3(0f, 0.08f, 0f), new Vector3(0.68f, 0.24f, 0.42f), new Vector3(0, 0, 90f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(0f, 0.08f, -0.20f), new Vector3(0.14f, 0.14f, 0.08f));
                    break;

                default: // Hairpin / Brooch
                    CreatePart(PrimitiveType.Cube,     _turntable, _primaryMat, new Vector3(-0.12f, 0.08f, 0f), new Vector3(0.28f, 0.22f, 0.06f), new Vector3(0, 0, 22f));
                    CreatePart(PrimitiveType.Cube,     _turntable, _primaryMat, new Vector3(0.12f,  0.08f, 0f), new Vector3(0.28f, 0.22f, 0.06f), new Vector3(0, 0, -22f));
                    CreatePart(PrimitiveType.Sphere,   _turntable, _accentMat,  new Vector3(0f,     0.08f, -0.04f), new Vector3(0.14f, 0.20f, 0.12f));
                    break;
            }
        }

        private static GameObject CreatePart(PrimitiveType type, Transform parent, Material mat, Vector3 pos, Vector3 scale, Vector3? rot = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localEulerAngles = rot.Value;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return go;
        }

        private static Material MakeMat(Shader shader, Color color, float smoothness, float metallic)
        {
            var m = new Material(shader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        private void OnDestroy()
        {
            if (_stageRoot != null) Destroy(_stageRoot);
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}
