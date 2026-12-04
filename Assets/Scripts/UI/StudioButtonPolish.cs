using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CabaretClub.UI
{
    /// <summary>
    /// Studio-grade tactile press feedback (0.96x scale on press, instant release)
    /// and consistent ColorBlock states (+12% highlight, -15% pressed, 42% disabled).
    /// </summary>
    public class StudioButtonPolish : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = 0.96f;
        private Vector3 restScale = Vector3.one;
        private Selectable selectable;

        private void Awake()
        {
            restScale = transform.localScale;
            selectable = GetComponent<Selectable>();
            if (selectable != null)
            {
                var cb = selectable.colors;
                // Preserve custom magenta/gold hover states set by menu row builders; only apply neutral studio defaults when unstyled.
                bool hasCustomHighlight = cb.highlightedColor != ColorBlock.defaultColorBlock.highlightedColor;
                if (!hasCustomHighlight)
                {
                    cb.normalColor      = Color.white;
                    cb.highlightedColor = new Color(1.12f, 1.10f, 1.05f, 1f);
                    cb.pressedColor     = new Color(0.85f, 0.82f, 0.78f, 1f);
                    cb.selectedColor    = new Color(1.06f, 1.04f, 1.00f, 1f);
                }
                cb.disabledColor    = new Color(0.55f, 0.52f, 0.55f, 0.42f);
                cb.fadeDuration     = 0.08f;
                selectable.colors   = cb;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable()) return;
            transform.localScale = restScale * pressedScale;
            if (CabaretClub.Audio.ClubAudioEvents.Instance != null)
                CabaretClub.Audio.ClubAudioEvents.Instance.PlayUiClick();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            transform.localScale = restScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            transform.localScale = restScale;
        }

        private void OnDisable()
        {
            transform.localScale = restScale;
        }
    }
}
