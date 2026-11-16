using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Network;
using FishNet.Component.Spawning;
using FishNet.Managing;
using FishNet.Object;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// T07a helpers: builds the spike scene/prefab and the server and client players.
    /// Not part of the game flow.
    /// </summary>
    public static class SpikeTools
    {
        private const string PrefabPath = "Assets/Game/Network/SpikePlayer.prefab";
        private const string ScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const string BuildRoot = "Builds/Spike";
        private const string DefaultPrefabsPath = "Assets/DefaultPrefabObjects.asset";
        private const int BytesPerMegabyte = 1048576;

        [MenuItem("Tools/Dream Duel Arena/Spike/Create Spike Scene")]
        public static void CreateSpikeScene()
        {
            InputActionAsset controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);

            if (controls == null)
            {
                Debug.LogError("Spike: missing " + ControlsPath);
                return;
            }

            GameObject prefab = CreatePlayerPrefab(controls);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateEnvironment();
            CreateNetworkObjects(prefab);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log(
                "Spike scene saved to " + ScenePath + ". If the player prefab is missing from " +
                "Assets/DefaultPrefabObjects.asset, run Tools > Fish-Networking > Utility > Refresh Default Prefabs.");
        }

        [MenuItem("Tools/Dream Duel Arena/Spike/Build Linux Dedicated Server")]
        public static void BuildLinuxServer()
        {
            string output = Path.Combine(BuildRoot, "linux-server", "spike-server.x86_64");
            Build(BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server, output);
        }

        // One development player serves both roles: run it with -batchmode -nographics -spike-role server
        // for the server.
        [MenuItem("Tools/Dream Duel Arena/Spike/Build macOS Player (server and clients)")]
        public static void BuildMacPlayer()
        {
            string output = Path.Combine(BuildRoot, "mac", "spike.app");
            Build(BuildTarget.StandaloneOSX, StandaloneBuildSubtarget.Player, output);
        }

        private static GameObject CreatePlayerPrefab(InputActionAsset controls)
        {
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "SpikePlayer";
            Object.DestroyImmediate(player.GetComponent<Collider>());

            NetworkObject networkObject = player.AddComponent<NetworkObject>();

            // Without prediction enabled on the NetworkObject, Fish-Net never exchanges replicate/reconcile data.
            SerializedObject predictionSettings = new SerializedObject(networkObject);
            predictionSettings.FindProperty("_enablePrediction").boolValue = true;
            predictionSettings.FindProperty("_enableStateForwarding").boolValue = true;
            predictionSettings.ApplyModifiedPropertiesWithoutUndo();

            PlayerInputComponent input = player.AddComponent<PlayerInputComponent>();
            SerializedObject serialized = new SerializedObject(input);
            serialized.FindProperty("controls").objectReferenceValue = controls;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<SpikePlayerAdapter>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            Object.DestroyImmediate(player);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return prefab;
        }

        private static void CreateEnvironment()
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener))
            {
                tag = "MainCamera",
            };
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 14f, -16f), Quaternion.Euler(40f, 0f, 0f));

            new GameObject("Light", typeof(Light)).GetComponent<Light>().type = LightType.Directional;

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.transform.position = new Vector3(0f, -1f, 0f);
        }

        private static void CreateNetworkObjects(GameObject prefab)
        {
            GameObject network = new GameObject("NetworkManager");
            NetworkManager manager = network.AddComponent<NetworkManager>();
            FishNet.Managing.Object.PrefabObjects defaults =
                AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.PrefabObjects>(DefaultPrefabsPath);

            if (defaults != null)
                manager.SpawnablePrefabs = defaults;

            PlayerSpawner spawner = network.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab.GetComponent<NetworkObject>());

            GameObject spikes = new GameObject("Spike", typeof(SpikeProbe), typeof(SpikeLauncher));
            Debug.Log("Spike: created " + spikes.name);
        }

        private static void Build(BuildTarget target, StandaloneBuildSubtarget subtarget, string output)
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("Spike: create the scene first (Create Spike Scene).");
                return;
            }

            StandaloneBuildSubtarget previousSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;

            try
            {
                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = target,
                    subtarget = (int)subtarget,
                    options = BuildOptions.Development,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;
                Debug.Log(
                    $"Spike build {target}/{subtarget}: {summary.result}, " +
                    $"{summary.totalSize / BytesPerMegabyte} MB, errors={summary.totalErrors}, {output}");
            }
            finally
            {
                EditorUserBuildSettings.standaloneBuildSubtarget = previousSubtarget;
            }
        }
    }
}
