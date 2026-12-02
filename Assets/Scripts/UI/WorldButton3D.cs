using UnityEngine;
using UnityEngine.Events;

namespace CabaretClub.UI
{
    /// <summary>
    /// Clickable 3D in-world plaque/sign button with hover glow feedback.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class WorldButton3D : MonoBehaviour
    {
        public UnityEvent onClick = new UnityEvent();
        public Renderer glowTarget;
        private Color baseColor = Color.white;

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

        private void OnMouseDown()
        {
            onClick?.Invoke();
        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0) && Camera.main != null)
            {
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                foreach (var hit in Physics.RaycastAll(ray, 100f))
                {
                    if (hit.transform == transform || hit.transform.IsChildOf(transform))
                    {
                        onClick?.Invoke();
                        break;
                    }
                }
            }
        }
    }
}
