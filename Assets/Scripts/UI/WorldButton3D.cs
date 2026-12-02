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

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) && Camera.main != null && Time.unscaledTime - lastClickTime > 0.25f)
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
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
