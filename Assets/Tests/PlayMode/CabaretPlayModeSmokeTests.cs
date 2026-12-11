using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using CabaretClub.Core;
using CabaretClub.Audio;

namespace CabaretClub.Tests.PlayMode
{
    public class CabaretPlayModeSmokeTests
    {
        [UnityTest]
        public IEnumerator Gameplay_Scene_Loads_Audio_And_Core_Managers_Cleanly()
        {
            var op = SceneManager.LoadSceneAsync("Gameplay");
            if (op == null)
            {
                Assert.Inconclusive("Gameplay scene not in Build Settings.");
                yield break;
            }
            while (!op.isDone)
                yield return null;

            yield return null;

            var gm = Object.FindAnyObjectByType<ClubGameManager>();
            Assert.IsNotNull(gm, "ClubGameManager missing in Gameplay scene.");
            var mm = Object.FindAnyObjectByType<MusicManager>();
            Assert.IsNotNull(mm, "MusicManager missing in Gameplay scene.");
            var ae = ClubSceneServices.Get<CabaretClub.Audio.ClubAudioEvents>();
            Assert.IsNotNull(ae, "ClubAudioEvents missing in Gameplay scene.");

            // Division 7A/7B: Brief Fever & Telemetry Soak
            var telemetry = new CabaretTelemetry(120);
            gm.StartShift();
            yield return null;
            gm.feverGauge = 150f;
            gm.ActivateFever();
            Assert.IsTrue(gm.isFeverActive, "Fever failed to activate during PlayMode soak.");
            for (int f = 0; f < 30; f++)
            {
                telemetry.RecordFrame(Time.unscaledDeltaTime);
                yield return null;
            }
            string json = telemetry.ExportMetricsJson(System.IO.Path.Combine(Application.persistentDataPath, "qa_metrics.json"));
            Assert.IsTrue(json.Contains("\"p95Ms\""), "qa_metrics.json missing p95Ms");
        }
    }
}
