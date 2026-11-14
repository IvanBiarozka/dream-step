using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace DreamDuelArena.Editor
{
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
            if (UnityEngine.Application.isBatchMode) return;
            SetStartScene();
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void SetStartScene()
        {
            EditorSceneManager.playModeStartScene = SessionState.GetBool(TestRunKey, false)
                ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }

        // The Playground is loaded over Bootstrap so the application loop and containers exist (see PlaygroundLauncher).
        [MenuItem("Tools/Dream Duel Arena/Play Playground")]
        public static void PlayPlayground()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            SessionState.SetBool(PlaygroundKey, true);
            SetStartScene();
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Dream Duel Arena/Play Spike Scene (host)")]
        public static void PlaySpike()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(SpikeScenePath);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }

        // The start scene is restored when the Editor leaves Play Mode after a spike run.
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PlaygroundKey, false))
            {
                SessionState.SetBool(PlaygroundKey, false);
                EditorSceneManager.LoadSceneInPlayMode(PlaygroundTools.ScenePath, new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Additive));
            }
            if (change == PlayModeStateChange.EnteredEditMode && !SessionState.GetBool(TestRunKey, false)) SetStartScene();
        }

        [MenuItem("Tools/Dream Duel Arena/Run EditMode Tests")]
        public static void RunEditModeTests() { RunTests(TestMode.EditMode); }

        [MenuItem("Tools/Dream Duel Arena/Run PlayMode Tests")]
        public static void RunPlayModeTests() { RunTests(TestMode.PlayMode); }

        private static void RunTests(TestMode mode)
        {
            SessionState.SetString(TestModeKey, mode.ToString());
            // Clear before Execute: the runner must enter its own initialization scene.
            EditorSceneManager.playModeStartScene = null;
            ScriptableObject.CreateInstance<TestRunnerApi>().Execute(new ExecutionSettings(new Filter
            {
                testMode = mode,
                assemblyNames = new[] { "DreamDuelArena.Tests." + mode }
            }));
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
                TestRunnerApi.SaveResultToFile(result,
                    "Logs/" + SessionState.GetString(TestModeKey, "Unity") + "-results.xml");
                SessionState.SetBool(TestRunKey, false);
                if (!UnityEngine.Application.isBatchMode) SetStartScene();
            }

            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor result) { }
        }
    }
}
