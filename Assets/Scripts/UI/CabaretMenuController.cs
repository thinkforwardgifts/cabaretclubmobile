using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using CabaretClub.Core;
using CabaretClub.Floor;

namespace CabaretClub.UI
{
    /// <summary>
    /// Unified 3-panel Classic Cabaret Club Front-End:
    /// 1. PREPARE TO OPEN Hub (Menu | 2x4 Cast on Duty | Overall Status Radar)
    /// 2. CAST ON DUTY Inspector & 3-Col Swap (out vs in Profile Cards)
    /// 3. MAKEOVER 2x4 Platinum Picker
    /// 4. MAKEOVER 3D Dressing Room (Menu | 3D Stage + Data | Live Profile Card + Look Delta Arrows)
    /// </summary>
    public partial class CabaretMenuController : MonoBehaviour
    {
        public enum ScreenState { Hidden, Hub, TokyoRegions, RegionMap, HostessRecruit, BarStock, ClubDecor, SpecialTraining, DressingPicker, DressingRoom, LineupInspect, LineupSwap, Store }

        public ClubOfficeScreen officeScreen;
        public ClubGameManager gameManager;
        public ClubProgressionManager progression;
        public CabaretFullUIManager fullUI;
        public bool IsOpen => state != ScreenState.Hidden;

        private GameObject rootCanvasPanel;
        private ScreenState state = ScreenState.Hidden;
        private int hubCursor = 1; // Default highlight: HOSTESS LIST
        private int selectedSlotIdx = 0; // 0..7
        private int swapRosterCursor = 0;
        private int recruitCursor = 0;
        private int regionCursor = 0;
        private int mapBizCursor = 0;
        private int decorCursor = 0; // 0..3 Themes or 0..5 Centerpieces
        private int barCursor = 0;     // 0..7 Bar & Cigar Stock
        private int shopTabIdx = 0;    // 0=Centerpieces, 1=Themes
        private string comingSoonNotice = null;
        private ScreenState storeReturnState = ScreenState.Hub;
        private string storePurchaseToast = null;
        private int hubTourStep = 0;
        private int dressingTourStep = 0;
        private string styleSynergyTitle = null;
        private string styleSynergyQuote = null;
        private string styleSynergyHostessId = null;
        private float styleSynergyExpiresAt = -10f;
        private readonly string[] slotIds = new string[ClubGameManager.MaxStandbyLineup];
        private int _lastLineupTapSlot = -1;
        private float _lastLineupTapTime = -10f;

        private void Start()
        {
            ResolveRefs();
            SyncSlotsFromGameManager();
            bool skipInitialHubForTutorial = progression != null
                && progression.shiftsCompleted == 0
                && !PlayerPrefs.HasKey("CabaretClub_TutorialDone");
            if (!skipInitialHubForTutorial && officeScreen != null && officeScreen.officeRoot != null && officeScreen.officeRoot.activeSelf)
                OpenHub();
        }

        private void ResolveRefs()
        {
            if (officeScreen == null) officeScreen = ClubSceneServices.Get<ClubOfficeScreen>(true);
            if (gameManager == null) gameManager = officeScreen != null && officeScreen.gameManager != null ? officeScreen.gameManager : ClubSceneServices.Get<ClubGameManager>(true);
            if (progression == null) progression = officeScreen != null && officeScreen.progression != null ? officeScreen.progression : ClubSceneServices.Get<ClubProgressionManager>(true);
            if (fullUI == null) fullUI = officeScreen != null && officeScreen.fullUI != null ? officeScreen.fullUI : ClubSceneServices.Get<CabaretFullUIManager>(true);
        }

        private void SyncSlotsFromGameManager()
        {
            if (gameManager == null) return;
            if (gameManager.activeLineupIds.Count == 0)
                gameManager.LoadActiveLineupFromPrefs();
            for (int i = 0; i < slotIds.Length; i++)
                slotIds[i] = i < gameManager.activeLineupIds.Count ? gameManager.activeLineupIds[i] : "";
        }

        private void PushSlotsToGameManager()
        {
            if (gameManager == null) return;
            gameManager.activeLineupIds.Clear();
            for (int i = 0; i < slotIds.Length; i++)
            {
                if (!string.IsNullOrEmpty(slotIds[i]) && !gameManager.activeLineupIds.Contains(slotIds[i]))
                    gameManager.activeLineupIds.Add(slotIds[i]);
            }
            gameManager.SaveActiveLineupToPrefs();
            var bench = ClubSceneServices.Get<HostessBenchUI>(true);
            bench?.RefreshBenchBindings();
        }

        private int CountAssignedHostesses()
        {
            int count = 0;
            for (int i = 0; i < slotIds.Length; i++)
                if (!string.IsNullOrEmpty(slotIds[i])) count++;
            return count;
        }

        private void CompactSlotsLeft()
        {
            var packed = new List<string>(slotIds.Length);
            for (int i = 0; i < slotIds.Length; i++)
                if (!string.IsNullOrEmpty(slotIds[i]) && !packed.Contains(slotIds[i]))
                    packed.Add(slotIds[i]);
            for (int i = 0; i < slotIds.Length; i++)
                slotIds[i] = i < packed.Count ? packed[i] : "";
        }

        private List<HostessData> GetSlotHostessList()
        {
            var list = new List<HostessData>(8);
            for (int i = 0; i < 8; i++)
                list.Add(string.IsNullOrEmpty(slotIds[i]) ? null : gameManager?.roster.Find(x => x != null && x.id == slotIds[i]));
            return list;
        }

        private List<HostessData> GetSortedAllHostesses()
        {
            var list = new List<HostessData>();
            if (gameManager == null || gameManager.roster == null) return list;
            list.AddRange(gameManager.roster);
            list.Sort((a, b) => GetTierOrder(a).CompareTo(GetTierOrder(b)));
            return list;
        }

        private static int GetTierOrder(HostessData h) => CabaretMenuChrome.GetRarityCode(h) switch
        {
            "H" => 0, "G" => 1, "S" => 2, _ => 3
        };

        private void EnsureRoot()
        {
            if (rootCanvasPanel != null) return;
            Transform canvasTr = officeScreen != null && officeScreen.officeRoot != null ? officeScreen.officeRoot.transform.parent : transform.root;
            rootCanvasPanel = new GameObject("Classic Cabaret_FrontEndRoot", typeof(RectTransform));
            rootCanvasPanel.transform.SetParent(canvasTr, false);
            var rt = rootCanvasPanel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var scrim = rootCanvasPanel.AddComponent<Image>();
            scrim.color = new Color(0.02f, 0.01f, 0.03f, 0.88f);
        }

        public void OpenHub()
        {
            ResolveRefs();
            gameManager?.SyncRecruitedHostessesFromProgression();
            SyncSlotsFromGameManager();
            if (officeScreen != null && officeScreen.officeRoot != null)
                officeScreen.officeRoot.SetActive(false);
            state = ScreenState.Hub;
            comingSoonNotice = null;
            Redraw();
        }

        public void RefreshIfOpen()
        {
            ResolveRefs();
            if (progression != null && progression.clubCash == 0 && progression.diamonds == 0)
                progression.LoadGame();
            gameManager?.SyncRecruitedHostessesFromProgression();
            SyncSlotsFromGameManager();
            if (IsOpen) Redraw();
        }

        public void HideAll()
        {
            state = ScreenState.Hidden;
            dressUpStage?.HideStage();
            if (rootCanvasPanel != null) rootCanvasPanel.SetActive(false);
        }

        private void Redraw()
        {
            EnsureRoot();
            rootCanvasPanel.SetActive(state != ScreenState.Hidden);
            if (state == ScreenState.Hidden) return;

            for (int i = rootCanvasPanel.transform.childCount - 1; i >= 0; i--)
                Destroy(rootCanvasPanel.transform.GetChild(i).gameObject);

            // Menu backdrops: only Club Upgrades (ClubDecor) shows the live 3D Blender club room behind UI;
            // all other non-session menus use dedicated 2D Ginza backdrops.
            var bg = rootCanvasPanel.GetComponent<Image>() ?? rootCanvasPanel.AddComponent<Image>();
            bg.raycastTarget = false;
            if (state == ScreenState.ClubDecor)
            {
                bg.sprite = null;
                bg.color = new Color(0.05f, 0.01f, 0.03f, 0.52f);
            }
            else
            {
                string bgPath;
                Color bgTint;
                switch (state)
                {
                    case ScreenState.TokyoRegions:
                    case ScreenState.RegionMap:
                    case ScreenState.SpecialTraining:
                        bgPath = "UI/Menus/BG_Menu_TokyoSkyline";
                        bgTint = new Color(0.62f, 0.58f, 0.68f, 1f);
                        break;
                    case ScreenState.DressingPicker:
                    case ScreenState.DressingRoom:
                        bgPath = "UI/Title/Title_BG_EmptyLounge";
                        bgTint = new Color(0.32f, 0.14f, 0.24f, 1f);
                        break;
                    case ScreenState.BarStock:
                        bgPath = "UI/Title/Title_BG_EmptyLounge";
                        bgTint = new Color(0.45f, 0.34f, 0.28f, 1f);
                        break;
                    default: // Hub, HostessRecruit, LineupInspect, LineupSwap
                        bgPath = "UI/Title/Title_BG_EmptyLounge";
                        bgTint = new Color(0.42f, 0.36f, 0.44f, 1f);
                        break;
                }
                var bgTex = Resources.Load<Texture2D>(bgPath);
                if (bgTex != null)
                {
                    bg.sprite = Sprite.Create(bgTex, new Rect(0, 0, bgTex.width, bgTex.height), new Vector2(0.5f, 0.5f), 100f);
                    bg.preserveAspect = false;
                    bg.color = bgTint;
                }
                else
                {
                    bg.sprite = null;
                    bg.color = new Color(0.09f, 0.02f, 0.06f, 1f);
                }
            }

            if (state != ScreenState.ClubDecor && progression != null)
            {
                ClubDecorManager.ApplyDecor(progression);
                ClubSceneServices.Get<Club3DCameraController>()?.SetMenuPreviewFocus(null);
            }

            if (state != ScreenState.DressingRoom)
                dressUpStage?.HideStage();

            if (state != ScreenState.Hidden && (gameManager == null || !gameManager.isShiftRunning))
                CabaretClub.Audio.MusicManager.Instance?.SetMood(
                    (state == ScreenState.DressingRoom || state == ScreenState.DressingPicker)
                        ? CabaretClub.Audio.MusicMood.Makeover
                        : CabaretClub.Audio.MusicMood.ClubMain);

            switch (state)
            {
                case ScreenState.Hub:            DrawHub(); break;
                case ScreenState.TokyoRegions:   DrawTokyoRegions(); break;
                case ScreenState.RegionMap:      DrawRegionMap(); break;
                case ScreenState.HostessRecruit: DrawHostessRecruit(); break;
                case ScreenState.BarStock:       DrawBarStock(); break;
                case ScreenState.ClubDecor:      DrawClubDecor(); break;
                case ScreenState.SpecialTraining: DrawSpecialTraining(); break;
                case ScreenState.DressingPicker: DrawDressingPicker(); break;
                case ScreenState.DressingRoom:   DrawDressingRoom(); break;
                case ScreenState.LineupInspect:  DrawLineupInspect(); break;
                case ScreenState.LineupSwap:     DrawLineupSwap(); break;
                case ScreenState.Store:          DrawStoreOverlay(); break;
            }
            CabaretUITheme.ApplyToHierarchy(rootCanvasPanel.transform);
        }

    }
}
