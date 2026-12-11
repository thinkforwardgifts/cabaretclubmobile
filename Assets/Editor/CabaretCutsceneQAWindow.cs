using UnityEditor;
using UnityEngine;
using CabaretClub.UI;

namespace CabaretClub.EditorTools
{
    /// <summary>
    /// QA Editor Window to preview all Storyline, League Intro, and Rival Boss Cutscenes
    /// (Chapters 101-110 & Chapters 1-21) directly inside Unity Play Mode.
    /// Open via: CabaretClub -> Cutscene QA Viewer (Bosses & Storyline)
    /// </summary>
    public class CabaretCutsceneQAWindow : EditorWindow
    {
        private Vector2 scrollPos;

        private static readonly (int id, string label)[] LeagueAndBossIntros = new[]
        {
            (101, "Ch. 101 [Cutscene_114–117] — Post-Tutorial: Yuzuki League Briefing & Boss Taro"),
            (102, "Ch. 102 [Cutscene_118–120] — District 2 Arrival: Kenji (Ikebukuro Promo Van)"),
            (103, "Ch. 103 [Cutscene_121–123] — District 3 Arrival: Kuroki (Shibuya Crosswalk)"),
            (104, "Ch. 104 [Cutscene_124–126] — District 4 Arrival: Haruto (Shinbashi Alley)"),
            (105, "Ch. 105 [Cutscene_127–129] — District 5 Arrival: Kanzaki (Ueno VIP Sedan)"),
            (106, "Ch. 106 [Cutscene_130–132] — District 6 Arrival: Ren (Roppongi Sky Elevator)"),
            (107, "Ch. 107 [Cutscene_133–135] — District 7 Arrival: Saeki (Akasaka Locked Elevator)"),
            (108, "Ch. 108 [Cutscene_136–138] — District 8 Arrival: Ryota (Aoyama Boutique)"),
            (109, "Ch. 109 [Cutscene_139–141] — District 9 Arrival: Daigo (Ginza Limo Blockade)"),
            (110, "Ch. 110 [Cutscene_142–144] — District 10 Arrival: Mizuno (Penthouse Summons)"),
        };

        private static readonly (int id, string label)[] MainStoryAndBattles = new[]
        {
            (1,   "Ch. 1   [Cutscene_001–008] — Opening Backstory (Renji & Yuzuki)"),
            (2,   "Ch. 2   [Cutscene_009–016] — Pre-Boss: Taro (Club Ember)"),
            (3,   "Ch. 3   [Cutscene_017–020] — Post-Boss: Taro Defeated"),
            (4,   "Ch. 4   [Cutscene_021–026] — Pre-Boss: Kenji (Club Neon)"),
            (5,   "Ch. 5   [Cutscene_027–030] — Post-Boss: Kenji Defeated (Sakura Joins)"),
            (6,   "Ch. 6   [Cutscene_031–036] — Pre-Boss: Kuroki (Club Crimson)"),
            (7,   "Ch. 7   [Cutscene_037–040] — Post-Boss: Kuroki Defeated (Hinata Joins)"),
            (8,   "Ch. 8   [Cutscene_041–045] — Pre-Boss: Haruto (Club Sapphire)"),
            (9,   "Ch. 9   [Cutscene_046–050] — Post-Boss: Haruto Defeated (Reiko Joins)"),
            (10,  "Ch. 10  [Cutscene_051–056] — Pre-Boss: Kanzaki (Club Sovereign)"),
            (11,  "Ch. 11  [Cutscene_057–060] — Post-Boss: Kanzaki Defeated (Koharu Joins)"),
            (12,  "Ch. 12  [Cutscene_061–064] — Pre-Boss: Ren (Club Mirage)"),
            (13,  "Ch. 13  [Cutscene_065–069] — Post-Boss: Ren Defeated (Chika Joins)"),
            (14,  "Ch. 14  [Cutscene_072–077] — Pre-Boss: Saeki (Club Imperial)"),
            (15,  "Ch. 15  [Cutscene_078–081] — Post-Boss: Saeki Defeated (Kanae Joins)"),
            (16,  "Ch. 16  [Cutscene_082–087] — Pre-Boss: Ryota (Club Eclipse)"),
            (17,  "Ch. 17  [Cutscene_088–091] — Post-Boss: Ryota Defeated"),
            (18,  "Ch. 18  [Cutscene_092–097] — Pre-Boss: Daigo (Club Orion)"),
            (19,  "Ch. 19  [Cutscene_098–102] — Post-Boss: Daigo Defeated"),
            (20,  "Ch. 20  [Cutscene_100–107] — Pre-Boss: Mizuno (Club Crescent Final)"),
            (21,  "Ch. 21  [Cutscene_108–113] — Grand Finale Ending"),
        };

        [MenuItem("CabaretClub/Cutscene QA Viewer (Bosses & Storyline)")]
        public static void OpenWindow()
        {
            var win = GetWindow<CabaretCutsceneQAWindow>("Cutscene QA");
            win.minSize = new Vector2(520, 540);
            win.Show();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Cabaret King — Bosses & Storyline Cutscene QA", EditorStyles.boldLabel);

            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Enter Play Mode in Unity (Gameplay scene) to play any cutscene live with subtitles and VOICEVOX audio.", MessageType.Info);
            }

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset Seen Cutscene Flags"))
            {
                for (int c = 1; c <= 21; c++) PlayerPrefs.DeleteKey($"KOC_StorySeen_{c}");
                for (int c = 101; c <= 110; c++) PlayerPrefs.DeleteKey($"KOC_StorySeen_{c}");
                PlayerPrefs.Save();
                Debug.Log("[QA] Cleared KOC_StorySeen_* flags.");
            }
            if (GUILayout.Button("Open Cutscenes Folder"))
            {
                EditorUtility.RevealInFinder(Application.dataPath + "/Videos/Cutscenes");
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(8);
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            EditorGUILayout.LabelField("League & Boss Arrival Intros (Ch. 101–110)", EditorStyles.boldLabel);
            DrawChapterList(LeagueAndBossIntros);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Main Story & Boss Battles (Ch. 1–21)", EditorStyles.boldLabel);
            DrawChapterList(MainStoryAndBattles);

            EditorGUILayout.EndScrollView();
        }

        private static void DrawChapterList((int id, string label)[] list)
        {
            foreach (var ch in list)
            {
                EditorGUILayout.BeginHorizontal("box");
                EditorGUILayout.LabelField(ch.label, GUILayout.ExpandWidth(true));
                GUI.enabled = Application.isPlaying;
                if (GUILayout.Button("Play", GUILayout.Width(72)))
                {
                    var menu = Object.FindAnyObjectByType<CabaretMenuController>(FindObjectsInactive.Include);
                    menu?.HideAll();
                    StorylineCutscenePlayer.PlayChapter(ch.id);
                }
                GUI.enabled = true;
                EditorGUILayout.EndHorizontal();
            }
        }
    }
}
