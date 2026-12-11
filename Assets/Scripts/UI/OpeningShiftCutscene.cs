using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CabaretClub.Core;
using TMPro;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// 4.5-second Classic Cabaret Club shift-opening cutscene:
    /// Lights On / Club Awakens -> Floor Sweep -> Manager Overview -> Live Shift Start!
    /// Tap anywhere to skip straight into gameplay.
    /// </summary>
    public class OpeningShiftCutscene : MonoBehaviour
    {
        public Club3DCameraController cameraController;
        public CanvasGroup bannerGroup;
        public TMP_Text bannerText;

        private bool playing = false;
        private Action onComplete;
        private readonly List<(Light light, float origIntensity)> clubLights = new List<(Light, float)>();

        public void PlayOpeningCutscene(Action onFinished)
        {
            if (playing) return;
            if (cameraController == null)
                cameraController = ClubSceneServices.Get<Club3DCameraController>();
            onComplete = onFinished;
            playing = true;
            var lc = ClubSceneServices.Get<ClubLightingController>();
            if (lc != null) lc.suspended = true;
            CaptureLights();
            StopAllCoroutines();
            StartCoroutine(RunCutscene());
        }

        private void Update()
        {
            if (playing && Input.GetMouseButtonDown(0))
                FinishImmediate();
        }

        private void CaptureLights()
        {
            clubLights.Clear();
            foreach (var l in ClubSceneServices.GetAll<Light>(false))
                clubLights.Add((l, l.intensity));
        }

        private void SetLightsScale(float s)
        {
            foreach (var pair in clubLights)
                if (pair.light != null)
                    pair.light.intensity = pair.origIntensity * s;
        }

        private void FinishImmediate()
        {
            if (!playing) return;
            playing = false;
            StopAllCoroutines();
            SetLightsScale(1f);
            var lc = ClubSceneServices.Get<ClubLightingController>();
            if (lc != null) lc.suspended = false;
            if (bannerGroup != null) bannerGroup.alpha = 0f;
            if (cameraController != null)
            {
                cameraController.enabled = true;
                cameraController.cinematicShowcase = false;
                cameraController.transform.position = cameraController.leftWingCamPos;
                cameraController.transform.rotation = cameraController.gameplayRot;
            }
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke();
        }

        private IEnumerator RunCutscene()
        {
            Transform camT = cameraController != null ? cameraController.transform : (Camera.main != null ? Camera.main.transform : null);
            if (cameraController != null) cameraController.enabled = false;
            if (bannerGroup != null) bannerGroup.alpha = 0f;
            if (bannerText != null)
            {
                var gm = ClubSceneServices.Get<CabaretClub.Core.ClubGameManager>();
                var rival = gm != null ? gm.activeRival : null;
                if (rival != null)
                {
                    bannerText.text = $"<color=#FFD766>BOSS BATTLE: {rival.clubName}</color>\n<size=56%>Boss: {rival.bossName}  ·  Target: ¥{rival.targetRevenue:N0}\n\"{rival.storyIntro}\"</size>";
                }
                else
                {
                    bannerText.text = "OPEN FOR BUSINESS!";
                }
            }

            // 1. Lights On / Club Awakens (0 - 1.8s): Push down red carpet as chandeliers & stage spots illuminate
            float t = 0f;
            Vector3 p0 = new Vector3(0f, 2.2f, -8.5f);
            Vector3 p1 = new Vector3(0f, 3.0f, -2.5f);
            Vector3 lookStage = new Vector3(0f, 1.8f, 3.2f);
            while (t < 1.8f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 1.8f);
                SetLightsScale(Mathf.Lerp(0.15f, 1f, k));
                if (camT != null)
                {
                    camT.position = Vector3.Lerp(p0, p1, k);
                    camT.LookAt(lookStage);
                }
                yield return null;
            }
            SetLightsScale(1f);

            // 2. Hostesses & Floor Sweep -> Manager Overview (1.8 - 4.2s) with "OPEN FOR BUSINESS!" banner
            Vector3 targetPos = cameraController != null ? cameraController.leftWingCamPos : new Vector3(-7.8f, 8.6f, -9.8f);
            Quaternion targetRot = cameraController != null ? cameraController.gameplayRot : Quaternion.Euler(34f, 6f, 0f);
            Quaternion startRot = camT != null ? camT.rotation : Quaternion.identity;

            t = 0f;
            while (t < 2.2f)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / 2.2f);
                if (camT != null)
                {
                    camT.position = Vector3.Lerp(p1, targetPos, k);
                    camT.rotation = Quaternion.Slerp(startRot, targetRot, k);
                }
                if (bannerGroup != null)
                {
                    float bAlpha = t < 0.35f ? t / 0.35f : t > 1.75f ? Mathf.Clamp01((2.2f - t) / 0.45f) : 1f;
                    bannerGroup.alpha = bAlpha;
                }
                yield return null;
            }

            FinishImmediate();
        }
    }
}
