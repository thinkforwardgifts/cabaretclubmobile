using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using CabaretClub.Core;

namespace CabaretClub.UI
{
    /// <summary>
    /// Dev-Only QA Drawer (#if UNITY_EDITOR || DEVELOPMENT_BUILD).
    /// Stripped completely from Release App Store / Google Play builds.
    /// </summary>
    public class DevQADrawerUI : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static DevQADrawerUI _instance;
        private GameObject modalRoot;
        private TMP_Text statusTxt;

        public static void Open(Transform parent = null)
        {
            if (_instance == null)
            {
                var go = new GameObject("DevQADrawerUI");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<DevQADrawerUI>();
            }
            _instance.Show(parent);
        }

        private void Show(Transform parent)
        {
            if (modalRoot != null) Destroy(modalRoot);
            modalRoot = new GameObject("DevQADrawerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = modalRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 650;
            var scaler = modalRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var dimObj = new GameObject("DevQADrawerModal", typeof(RectTransform), typeof(Image));
            dimObj.transform.SetParent(modalRoot.transform, false);
            var rt = dimObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            dimObj.GetComponent<Image>().color = new Color(0.02f, 0.01f, 0.03f, 0.82f);

            var frame = CabaretMenuChrome.CreatePanelFrame(dimObj.transform, "DevQABox", 0.16f, 0.84f, "DEV QA DRAWER (STRIPPED IN RELEASE)");
            frame.anchorMin = new Vector2(0.16f, 0.10f);
            frame.anchorMax = new Vector2(0.84f, 0.90f);

            var prog = ClubSceneServices.Get<ClubProgressionManager>(true);
            bool tempProg = false;
            if (prog == null)
            {
                var pGo = new GameObject("TempQAProgression");
                prog = pGo.AddComponent<ClubProgressionManager>();
                prog.LoadGame();
                tempProg = true;
            }
            var gm   = ClubSceneServices.Get<ClubGameManager>(true);

            CabaretMenuChrome.MakeTMP(frame, "<b>JUMP TO TOKYO REGION</b> (unlocks Headliners, Recruits & Rank #2 Boss Battle)", 13,
                new Color(0.99f, 0.95f, 0.84f), new Vector2(0.04f, 0.81f), new Vector2(0.96f, 0.88f), TextAlignmentOptions.MidlineLeft);

            // 2x5 Grid for Lv.1 .. Lv.10
            for (int lv = 1; lv <= 10; lv++)
            {
                int targetLv = lv;
                int col = (lv - 1) % 5;
                int row = (lv - 1) / 5;
                float x0 = 0.04f + col * 0.186f;
                float x1 = x0 + 0.172f;
                float y1 = 0.80f - row * 0.105f;
                float y0 = y1 - 0.088f;

                MakeBtn(frame, $"Lv.{lv}", new Vector2(x0, y0), new Vector2(x1, y1), () =>
                {
                    if (prog == null) return;
                    prog.DebugJumpToRegion(targetLv);
                    gm?.SyncRecruitedHostessesFromProgression();
                    gm?.ConfigureActiveTables();
                    RefreshHubIfVisible();
                    SetStatus($"Jumped to Lv.{targetLv}. Earlier regions defeated & Boss Battle unlocked!");
                });
            }

            CabaretMenuChrome.MakeTMP(frame, "<b>ECONOMY & ROSTER</b>", 13,
                new Color(0.99f, 0.95f, 0.84f), new Vector2(0.04f, 0.51f), new Vector2(0.96f, 0.57f), TextAlignmentOptions.MidlineLeft);

            MakeBtn(frame, "+¥500k Cash", new Vector2(0.04f, 0.41f), new Vector2(0.26f, 0.495f), () =>
            {
                if (prog == null) return;
                prog.clubCash += 500000;
                prog.SaveGame();
                RefreshHubIfVisible();
                SetStatus($"Added ¥500,000. Club Cash: ¥{prog.clubCash:N0}");
            });

            MakeBtn(frame, "Max Money & Fans", new Vector2(0.275f, 0.41f), new Vector2(0.495f, 0.495f), () =>
            {
                if (prog == null) { SetStatus("No progression found."); return; }
                prog.clubCash = 99999999;
                prog.diamonds = 9999;
                prog.totalFans = 99999;
                var reg = prog.GetSelectedDistrictLeague();
                if (reg != null) reg.regionFans = Mathf.Max(reg.regionFans, reg.bossUnlockFans);
                prog.SaveGame();
                RefreshHubIfVisible();
                SetStatus($"Maxed! Cash: ¥{prog.clubCash:N0} · Gems: {prog.diamonds:N0} · Fans: {prog.totalFans:N0}");
            });

            MakeBtn(frame, "+100 Fans", new Vector2(0.51f, 0.41f), new Vector2(0.73f, 0.495f), () =>
            {
                var reg = prog != null ? prog.GetSelectedDistrictLeague() : null;
                if (reg == null) return;
                reg.regionFans += 100;
                prog.totalFans += 100;
                prog.SaveGame();
                RefreshHubIfVisible();
                SetStatus($"{reg.leagueTitle}: {reg.regionFans}/{reg.bossUnlockFans} fans.");
            });

            MakeBtn(frame, "+50 Gems", new Vector2(0.745f, 0.41f), new Vector2(0.96f, 0.495f), () =>
            {
                if (prog == null) return;
                prog.diamonds += 50;
                prog.SaveGame();
                RefreshHubIfVisible();
                SetStatus($"Added 50. Total: {prog.diamonds}");
            });

            MakeBtn(frame, "Restore All Stamina", new Vector2(0.04f, 0.305f), new Vector2(0.48f, 0.39f), () =>
            {
                if (gm == null || gm.roster == null) return;
                foreach (var h in gm.roster)
                {
                    if (h == null) continue;
                    h.currentStamina = h.maxStamina;
                    if (prog != null) prog.SaveHostessState(h, 0);
                    else PlayerPrefs.SetInt($"KOC_Fatigue_{h.id}", 0);
                }
                if (prog != null) prog.SaveGame();
                else PlayerPrefs.Save();
                RefreshHubIfVisible();
                SetStatus("All hostesses restored to 100% stamina (Great condition).");
            });

            string recLabel = $"All 40 Recruits: {(ClubGameManager.AllRecruitsUnlockedForTesting ? "ON" : "OFF")}";
            MakeBtn(frame, recLabel, new Vector2(0.51f, 0.305f), new Vector2(0.96f, 0.39f), () =>
            {
                ClubGameManager.AllRecruitsUnlockedForTesting = !ClubGameManager.AllRecruitsUnlockedForTesting;
                gm?.SyncRecruitedHostessesFromProgression();
                RefreshHubIfVisible();
                Show(parent);
                SetStatus($"AllRecruitsUnlockedForTesting = {ClubGameManager.AllRecruitsUnlockedForTesting}");
            });

            CabaretMenuChrome.MakeTMP(frame, "<b>LIVE SHIFT AUDIT</b> (Active during 3D Floor Shift)", 13,
                new Color(0.99f, 0.95f, 0.84f), new Vector2(0.04f, 0.225f), new Vector2(0.96f, 0.285f), TextAlignmentOptions.MidlineLeft);

            MakeBtn(frame, "Spawn VIP", new Vector2(0.04f, 0.13f), new Vector2(0.26f, 0.215f), () =>
            {
                if (gm == null || !gm.isShiftRunning) { SetStatus("Start a shift first to spawn a VIP."); return; }
                bool ok = gm.DebugSpawnCustomerOfTier(CustomerTier.VIP);
                SetStatus(ok ? "Spawned a VIP guest at an open booth!" : "No empty booth available right now.");
            });

            MakeBtn(frame, "Spawn MegaRich", new Vector2(0.275f, 0.13f), new Vector2(0.495f, 0.215f), () =>
            {
                if (gm == null || !gm.isShiftRunning) { SetStatus("Start a shift first to spawn MegaRich."); return; }
                bool ok = gm.DebugSpawnCustomerOfTier(CustomerTier.MegaRich);
                SetStatus(ok ? "Spawned a MegaRich guest at an open booth!" : "No empty booth available right now.");
            });

            MakeBtn(frame, "Max Guests", new Vector2(0.51f, 0.13f), new Vector2(0.73f, 0.215f), () =>
            {
                if (gm == null || !gm.isShiftRunning) { SetStatus("Start a shift first to fill all booths."); return; }
                int cnt = gm.DebugFillAllTablesWithGuests();
                SetStatus(cnt > 0 ? $"Filled {cnt} open booth(s) with guests!" : "All booths are already occupied.");
            });

            MakeBtn(frame, "Instant Win", new Vector2(0.745f, 0.13f), new Vector2(0.96f, 0.215f), () =>
            {
                if (gm == null || !gm.isShiftRunning) { SetStatus("Start a shift first to instant-win."); return; }
                Destroy(modalRoot);
                gm.DebugInstantWinShift();
            });

            MakeBtn(frame, "Force Gold Critic", new Vector2(0.04f, 0.08f), new Vector2(0.26f, 0.125f), () =>
            {
                MidGameHooksCatalog.ForceGoldenCriticNextShift = true;
                SetStatus("Armed: The Golden Critic will visit on the next standard shift!");
            });

            MakeBtn(frame, "Test Office Event", new Vector2(0.275f, 0.08f), new Vector2(0.495f, 0.125f), () =>
            {
                if (gm == null) { SetStatus("Open Gameplay scene to test Office Event."); return; }
                var ev = MidGameHooksCatalog.OfficeEvents[UnityEngine.Random.Range(0, MidGameHooksCatalog.OfficeEvents.Length)];
                Destroy(modalRoot);
                MidGameHooksOverlayUI.Instance?.ShowOfficeRumorEvent(ev, gm);
            });

            MakeBtn(frame, "Test Bond Scene", new Vector2(0.51f, 0.08f), new Vector2(0.73f, 0.125f), () =>
            {
                if (gm == null || gm.roster == null || gm.roster.Count == 0) { SetStatus("No roster loaded."); return; }
                var h = gm.roster.Find(x => x != null && x.maxStatCap >= 100) ?? gm.roster[0];
                Destroy(modalRoot);
                MidGameHooksOverlayUI.Instance?.ShowBondScene(h, 10);
            });

            statusTxt = CabaretMenuChrome.MakeTMP(frame, "Ready for QA audit.", 12, new Color(0.65f, 0.95f, 0.78f),
                new Vector2(0.04f, 0.02f), new Vector2(0.72f, 0.075f), TextAlignmentOptions.MidlineLeft);

            MakeBtn(frame, "Close", new Vector2(0.75f, 0.02f), new Vector2(0.96f, 0.11f), () =>
            {
                if (tempProg && prog != null) Destroy(prog.gameObject);
                if (modalRoot != null) Destroy(modalRoot);
                RefreshHubIfVisible();
            });

            CabaretUITheme.ApplyToHierarchy(modalRoot.transform);
        }

        private void SetStatus(string msg)
        {
            if (statusTxt != null) statusTxt.text = msg;
        }

        private static void RefreshHubIfVisible()
        {
            ClubSceneServices.Get<ClubOfficeScreen>(true)?.RefreshOfficeUI();
            var menu = ClubSceneServices.Get<CabaretMenuController>(true);
            if (menu != null && menu.IsOpen)
                menu.RefreshIfOpen();
        }

        private static void MakeBtn(Transform parent, string label, Vector2 min, Vector2 max, Action onClick)
        {
            var boxSp = Resources.Load<Sprite>("UI/Studio_HairlineBox");
            var go = new GameObject($"QABtn_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            if (boxSp != null) { img.sprite = boxSp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; img.color = Color.white; }
            else img.color = new Color(0.08f, 0.06f, 0.10f, 0.92f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            go.AddComponent<StudioButtonPolish>();

            var txt = CabaretMenuChrome.MakeTMP(go.transform, label, 13, new Color(0.98f, 0.96f, 0.93f), Vector2.zero, Vector2.one, TextAlignmentOptions.Center);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 10f;
            txt.fontSizeMax = 14f;
            txt.raycastTarget = false;
        }
#endif
    }
}
