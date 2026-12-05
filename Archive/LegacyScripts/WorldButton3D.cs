using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace CabaretClub.UI
{
    /// <summary>
    /// Clickable 3D in-world plaque/sign button with hover glow feedback.
    /// Uses Physics.RaycastAll so overlapping booth colliders never block clicks.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WorldButton3D : MonoBehaviour
    {
        public UnityEvent onClick = new UnityEvent();
        public Renderer glowTarget;
        private Color baseColor = Color.white;
        private float lastClickTime = -1f;

        private void Start()
        {
            if (glowTarget != null)
                baseColor = glowTarget.material.color;
        }

        private void OnMouseEnter()
        {
            if (glowTarget != null)
                glowTarget.material.color = baseColor * 1.25f;
        }

        private void OnMouseExit()
        {
            if (glowTarget != null)
                glowTarget.material.color = baseColor;
        }

        private static readonly System.Collections.Generic.List<RaycastResult> uiHits = new System.Collections.Generic.List<RaycastResult>();

        private static bool IsPointerOverVisibleUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;
            var ped = new PointerEventData(EventSystem.current) { position = screenPos };
            uiHits.Clear();
            EventSystem.current.RaycastAll(ped, uiHits);
            for (int i = 0; i < uiHits.Count; i++)
            {
                var go = uiHits[i].gameObject;
                if (go == null || !go.activeInHierarchy) continue;
                // Ignore invisible CanvasGroup overlays (e.g., alpha==0 intro cards/fades)
                bool hiddenByGroup = false;
                foreach (var cg in go.GetComponentsInParent<CanvasGroup>())
                {
                    if (cg.alpha <= 0.05f || !cg.blocksRaycasts) { hiddenByGroup = true; break; }
                }
                if (hiddenByGroup) continue;
                var g = go.GetComponent<UnityEngine.UI.Graphic>();
                if (g != null && g.color.a <= 0.05f) continue;
                return true;
            }
            return false;
        }

        private void Update()
        {
            bool pressed = Input.GetMouseButtonDown(0);
            Vector2 screenPos = Input.mousePosition;
            if (!pressed && Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                pressed = true;
                screenPos = Input.GetTouch(0).position;
            }

            if (pressed && Camera.main != null && Time.unscaledTime - lastClickTime > 0.25f)
            {
                if (IsPointerOverVisibleUI(screenPos))
                    return;
                Ray ray = Camera.main.ScreenPointToRay(screenPos);
                foreach (var hit in Physics.RaycastAll(ray, 100f))
                {
                    if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    {
                        lastClickTime = Time.unscaledTime;
                        onClick?.Invoke();
                        break;
                    }
                }
            }
        }
    }
}
