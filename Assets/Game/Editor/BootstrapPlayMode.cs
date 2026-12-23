using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;

namespace DreamDuelArena.Editor
{
    using Application = UnityEngine.Application;

    [InitializeOnLoad]
    public static class BootstrapPlayMode
    {
        public const string ScenePath = "Assets/Game/Scenes/Bootstrap.unity";

        private const string SpikeScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string PlaygroundKey = "DreamDuelArena.PlayPlayground";
        private const string TestRunKey = "DreamDuelArena.TestRunActive";
        private const string TestModeKey = "DreamDuelArena.TestMode";

        static BootstrapPlayMode()
        {
            TestRunnerApi.RegisterTestCallback(new TestCallbacks());

            if (Application.isBatchMode)
                return;

            SetStartScene();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        // The Playground is loaded over Bootstrap so the application loop and containers exist
        // (see PlaygroundLauncher).
        [MenuItem("Tools/Dream Duel Arena/Play Playground")]
        public static void PlayPlayground()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            SessionState.SetBool(PlaygroundKey, true);
            SetStartScene();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Dream Duel Arena/Play Spike Scene (host)")]
        public static void PlaySpike()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(SpikeScenePath);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Dream Duel Arena/Run EditMode Tests")]
        public static void RunEditModeTests() => RunTests(TestMode.EditMode);

        [MenuItem("Tools/Dream Duel Arena/Run PlayMode Tests")]
        public static void RunPlayModeTests() => RunTests(TestMode.PlayMode);

        private static void SetStartScene()
        {
            EditorSceneManager.playModeStartScene = SessionState.GetBool(TestRunKey, false)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }

        // The start scene is restored when the Editor leaves Play Mode after a spike run.
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PlaygroundKey, false))
            {
                SessionState.SetBool(PlaygroundKey, false);

                LoadSceneParameters parameters = new LoadSceneParameters(LoadSceneMode.Additive);
                EditorSceneManager.LoadSceneInPlayMode(PlaygroundTools.ScenePath, parameters);
            }

            if (change == PlayModeStateChange.EnteredEditMode && !SessionState.GetBool(TestRunKey, false))
                SetStartScene();
        }

        private static void RunTests(TestMode mode)
        {
            SessionState.SetString(TestModeKey, mode.ToString());

            // Clear before Execute: the runner must enter its own initialization scene.
            EditorSceneManager.playModeStartScene = null;

            Filter filter = new Filter
            {
                testMode = mode,
                assemblyNames = new[] { "DreamDuelArena.Tests." + mode },
            };
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(filter));
        }

        private sealed class TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                SessionState.SetBool(TestRunKey, true);
                EditorSceneManager.playModeStartScene = null;
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Directory.CreateDirectory("Logs");
                string mode = SessionState.GetString(TestModeKey, "Unity");
                TestRunnerApi.SaveResultToFile(result, "Logs/" + mode + "-results.xml");
                SessionState.SetBool(TestRunKey, false);

                if (!Application.isBatchMode)
                    SetStartScene();
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
