using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DreamDuelArena.Presentation;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// Builds the main menu scene and the game player: Bootstrap, Menu and the arena (Spike) in one build that
    /// starts in the menu. The spike player stays a separate build for scripted runs and the server.
    /// </summary>
    public static class MenuTools
    {
        public const string MenuScenePath = "Assets/Game/Scenes/Menu.unity";

        private const string ArenaScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string DefaultAddress = "127.0.0.1";
        private const string GameBuildPath = "Builds/Game/mac/DreamDuelArena.app";
        private const int TitleFontSize = 80;
        private const int NoticeFontSize = 28;
        private const float Row = 100f;
        private const float NoticeWidth = 1400f;
        private const long BytesPerMegabyte = 1024 * 1024;

        private static readonly Color BackgroundColor = new Color(0.08f, 0.09f, 0.12f);

        [MenuItem("Tools/Dream Duel Arena/Menu/Create Menu Scene")]
        public static void CreateMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            HudTools.CreateEventSystem();
            CreateMenu();

            EditorSceneManager.SaveScene(scene, MenuScenePath);
            ConfigureBuildScenes();
            AssetDatabase.Refresh();
            Debug.Log("Menu scene saved to " + MenuScenePath);
        }

        [MenuItem("Tools/Dream Duel Arena/Menu/Build macOS Game")]
        public static void BuildMacGame()
        {
            // A server build before leaves the Server subtarget set; the game is a player.
            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Player;

            if (!MapTools.BuildContent())
                return;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = GameScenes(),
                locationPathName = GameBuildPath,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log(
                $"Game build: {summary.result}, {summary.totalSize / BytesPerMegabyte} MB, " +
                $"errors={summary.totalErrors}, {GameBuildPath}");
        }

        /// <summary>Play in the Editor goes Bootstrap, Menu, arena like the game build.</summary>
        public static void ConfigureBuildScenes()
        {
            string[] paths = GameScenes();
            EditorBuildSettingsScene[] scenes = new EditorBuildSettingsScene[paths.Length];

            for (int i = 0; i < paths.Length; i++)
                scenes[i] = new EditorBuildSettingsScene(paths[i], true);

            EditorBuildSettings.scenes = scenes;
        }

        private static string[] GameScenes()
        {
            string[] scenes = { BootstrapPlayMode.ScenePath, MenuScenePath, ArenaScenePath };

            foreach (string scene in scenes)
            {
                if (!File.Exists(scene))
                    Debug.LogError("Menu: missing scene " + scene);
            }

            return scenes;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Menu Camera", typeof(Camera));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
        }

        private static void CreateMenu()
        {
            Transform canvas = HudTools.CreateCanvas("Menu");
            RectTransform root = (RectTransform)canvas;
            Vector2 centre = new Vector2(0.5f, 0.5f);

            Text title = HudTools.CreateText("Title", root, TitleFontSize, new Vector2(0f, Row * 3f), NoticeWidth);
            title.text = "Dream Duel Arena";

            InputField address = HudTools.CreateInputField("Address", root, new Vector2(0f, Row), "Адрес сервера");
            address.text = DefaultAddress;

            Button play = HudTools.CreateButton("Play", root, "Играть", centre, new Vector2(-Row * 1.7f, 0f));
            Button host = HudTools.CreateButton("Host", root, "Создать игру", centre, new Vector2(Row * 1.7f, 0f));
            Vector2 left = new Vector2(-Row * 1.7f, -Row);
            Vector2 right = new Vector2(Row * 1.7f, -Row);
            Button map = HudTools.CreateButton("Map", root, string.Empty, centre, right);
            Button settings = HudTools.CreateButton("Settings", root, "Настройки", centre, left);
            Vector2 lowLeft = new Vector2(-Row * 1.7f, -Row * 2f);
            Vector2 lowRight = new Vector2(Row * 1.7f, -Row * 2f);
            Button training = HudTools.CreateButton("Training", root, "Тренировка", centre, lowLeft);
            Button quit = HudTools.CreateButton("Quit", root, "Выход", centre, lowRight);
            Text notice = HudTools.CreateText("Notice", root, NoticeFontSize, new Vector2(0f, -Row * 3f), NoticeWidth);
            SettingsComponent settingsScreen = HudTools.CreateSettings(canvas);

            MenuComponent menu = canvas.gameObject.AddComponent<MenuComponent>();
            SerializedObject fields = new SerializedObject(menu);
            fields.FindProperty("address").objectReferenceValue = address;
            fields.FindProperty("play").objectReferenceValue = play;
            fields.FindProperty("host").objectReferenceValue = host;
            fields.FindProperty("training").objectReferenceValue = training;
            fields.FindProperty("settings").objectReferenceValue = settings;
            fields.FindProperty("settingsScreen").objectReferenceValue = settingsScreen;
            fields.FindProperty("quit").objectReferenceValue = quit;
            fields.FindProperty("notice").objectReferenceValue = notice;
            fields.FindProperty("maps").objectReferenceValue = MapTools.LoadOrCreateCatalog();
            fields.FindProperty("mapChoice").objectReferenceValue = map;
            fields.FindProperty("mapLabel").objectReferenceValue = map.GetComponentInChildren<Text>();
            fields.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
