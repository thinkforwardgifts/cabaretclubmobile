using System.Collections;
using UnityEngine;
using CabaretClub.Core;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// 18-second studio-directed 3D Cold Open -> Interior Reveal -> Hostess Character Focus -> Logo Reveal -> Title Screen.
    /// Tap anywhere to skip straight to the clean Title Screen.
    /// </summary>
    public class CinematicIntroDirector : MonoBehaviour
    {
        [Header("Scene & Camera")]
        public Club3DCameraController cameraController;
        public CanvasGroup fadeOverlay;      // Full-screen black fade
        public CanvasGroup characterGroup;   // Hostess spotlight card
        public Image characterPortrait;
        public TMP_Text characterNameText;
        public TMP_Text characterRoleText;

        [Header("Logo & Title")]
        public CanvasGroup logoGroup;
        public RectTransform logoTransform;
        public CanvasGroup menuGroup;        // Continue / New Game / Credits
        public CanvasGroup studioGroup;      // Small bottom-corner studio mark
        public TMP_Text skipHintText;

        private readonly (string id, string name, string role)[] featuredHostesses =
        {
            ("h1", "SAKURA", "Headliner Ace  ·  Glamour & Charisma"),
            ("h5", "KOHARU", "Sweetheart  ·  Warmth & Charm"),
            ("h3", "YUZUKI", "Elegance  ·  Sophisticated Grace")
        };

        private bool skipped = false;
        private bool finished = false;
        private Transform camT;

        private void Awake()
        {
            if (cameraController == null)
                cameraController = ClubSceneServices.Get<Club3DCameraController>();
            camT = cameraController != null ? cameraController.transform : (Camera.main != null ? Camera.main.transform : null);
        }

        public void PlayIntro()
        {
            if (cameraController == null)
                cameraController = ClubSceneServices.Get<Club3DCameraController>();
            if (camT == null)
                camT = cameraController != null ? cameraController.transform : (Camera.main != null ? Camera.main.transform : null);
            skipped = false;
            finished = false;
            StopAllCoroutines();
            // Skip the blank cold-open intro sequence and go straight to the Title Screen
            SkipToTitle();
        }

        private void Update()
        {
            if (!finished && !skipped && Input.GetMouseButtonDown(0))
                SkipToTitle();
        }

        public void SkipToTitle()
        {
            if (finished) return;
            skipped = true;
            finished = true;
            StopAllCoroutines();

            if (fadeOverlay != null) { fadeOverlay.alpha = 0f; fadeOverlay.blocksRaycasts = false; fadeOverlay.interactable = false; }
            if (characterGroup != null) { characterGroup.alpha = 0f; characterGroup.blocksRaycasts = false; characterGroup.interactable = false; }
            if (logoGroup != null) { logoGroup.alpha = 1f; logoGroup.blocksRaycasts = false; }
            if (logoTransform != null) logoTransform.localScale = Vector3.one;
            if (menuGroup != null) { menuGroup.alpha = 1f; menuGroup.interactable = true; menuGroup.blocksRaycasts = true; }
            if (studioGroup != null) { studioGroup.alpha = 0f; studioGroup.blocksRaycasts = false; }
            if (skipHintText != null) { skipHintText.raycastTarget = false; skipHintText.gameObject.SetActive(false); }
            if (cameraController != null)
            {
                cameraController.enabled = true;
                cameraController.cinematicShowcase = true;
            }
        }

        private IEnumerator RunSequence()
        {
            if (cameraController != null) cameraController.enabled = false;
            if (fadeOverlay != null) { fadeOverlay.alpha = 1f; fadeOverlay.blocksRaycasts = false; fadeOverlay.interactable = false; }
            if (characterGroup != null) { characterGroup.alpha = 0f; characterGroup.blocksRaycasts = false; characterGroup.interactable = false; }
            if (logoGroup != null) { logoGroup.alpha = 0f; logoGroup.blocksRaycasts = false; }
            if (menuGroup != null) { menuGroup.alpha = 0f; menuGroup.interactable = false; menuGroup.blocksRaycasts = false; }
            if (studioGroup != null) { studioGroup.alpha = 0f; studioGroup.blocksRaycasts = false; }
            if (skipHintText != null) { skipHintText.raycastTarget = false; skipHintText.gameObject.SetActive(true); }

            // 1. Cold Open (0 - 3.5s): Fade from black, slow push-in toward glowing bar & neon entrance
            yield return MoveCameraAndFade(
                new Vector3(3f, 2.6f, -12.5f), new Vector3(3f, 2.2f, 6.5f),
                new Vector3(3f, 2.8f, -5.5f),  new Vector3(3f, 2.1f, 6.5f),
                3.5f, fadeFrom: 1f, fadeTo: 0f);

            // 2. Interior Reveal (3.5 - 8.0s): Smooth tracking shot across velvet booths & chandeliers
            yield return MoveCameraAndFade(
                new Vector3(-9.5f, 3.8f, -4.5f), new Vector3(2f, 1.5f, 2f),
                new Vector3(8.5f, 3.6f, -4.5f),  new Vector3(2f, 1.5f, 2f),
                4.5f, fadeFrom: 0f, fadeTo: 0f);

            // 3. Character Focus (8.0 - 13.5s): 3 Star Hostess Spotlights
            for (int i = 0; i < featuredHostesses.Length; i++)
            {
                var h = featuredHostesses[i];
                if (characterPortrait != null)
                    characterPortrait.sprite = Resources.Load<Sprite>($"Portraits/{h.id}");
                if (characterNameText != null) characterNameText.text = h.name;
                if (characterRoleText != null) characterRoleText.text = h.role;

                float xOff = (i - 1) * 2.2f;
                if (camT != null)
                {
                    camT.position = new Vector3(-0.5f + xOff, 1.7f, 0.8f);
                    camT.LookAt(new Vector3(-1.5f + xOff, 1.35f, 3.8f));
                }

                yield return FadeGroup(characterGroup, 0f, 1f, 0.45f);
                yield return new WaitForSeconds(0.95f);
                yield return FadeGroup(characterGroup, 1f, 0f, 0.40f);
            }

            // 4. Logo Reveal (13.5 - 16.5s) -> Final Title Screen Hold
            if (cameraController != null)
            {
                cameraController.enabled = true;
                cameraController.cinematicShowcase = true;
            }
            if (skipHintText != null) skipHintText.gameObject.SetActive(false);

            float t = 0f;
            while (t < 1.2f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 1.2f);
                if (logoGroup != null) logoGroup.alpha = k;
                if (logoTransform != null) logoTransform.localScale = Vector3.Lerp(Vector3.one * 0.88f, Vector3.one, k);
                if (studioGroup != null) studioGroup.alpha = k * 0.85f;
                yield return null;
            }

            if (menuGroup != null)
            {
                yield return FadeGroup(menuGroup, 0f, 1f, 0.75f);
                menuGroup.interactable = true;
                menuGroup.blocksRaycasts = true;
            }
            finished = true;
        }

        private IEnumerator MoveCameraAndFade(Vector3 p0, Vector3 l0, Vector3 p1, Vector3 l1, float dur, float fadeFrom, float fadeTo)
        {
            float t = 0f;
            while (t < dur)
            {
                t += Mathf.Min(Time.deltaTime, 0.04f);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / dur));
                if (camT != null)
                {
                    camT.position = Vector3.Lerp(p0, p1, k);
                    camT.LookAt(Vector3.Lerp(l0, l1, k));
                }
                if (fadeOverlay != null && Mathf.Abs(fadeTo - fadeFrom) > 0.01f)
                    fadeOverlay.alpha = Mathf.Lerp(fadeFrom, fadeTo, Mathf.Clamp01(k * 1.8f));
                yield return null;
            }
        }

        private IEnumerator FadeGroup(CanvasGroup cg, float a0, float a1, float dur)
        {
            if (cg == null) yield break;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(a0, a1, Mathf.Clamp01(t / dur));
                yield return null;
            }
            cg.alpha = a1;
        }
    }
}
