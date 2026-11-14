using System.IO;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Network;
using FishNet.Component.Spawning;
using FishNet.Managing;
using FishNet.Object;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Editor
{
    /// <summary>T07a helpers: builds the spike scene/prefab and the server and client players. Not part of the game flow.</summary>
    public static class SpikeTools
    {
        private const string PrefabPath = "Assets/Game/Network/SpikePlayer.prefab";
        private const string ScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const string BuildRoot = "Builds/Spike";

        [MenuItem("Tools/Dream Duel Arena/Spike/Create Spike Scene")]
        public static void CreateSpikeScene()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null) { Debug.LogError("Spike: missing " + ControlsPath); return; }

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "SpikePlayer";
            Object.DestroyImmediate(player.GetComponent<Collider>());
            var networkObject = player.AddComponent<NetworkObject>();
            // Without prediction enabled on the NetworkObject, Fish-Net never exchanges replicate/reconcile data.
            var predictionSettings = new SerializedObject(networkObject);
            predictionSettings.FindProperty("_enablePrediction").boolValue = true;
            predictionSettings.FindProperty("_enableStateForwarding").boolValue = true;
            predictionSettings.ApplyModifiedPropertiesWithoutUndo();
            var input = player.AddComponent<PlayerInputComponent>();
            var serialized = new SerializedObject(input);
            serialized.FindProperty("controls").objectReferenceValue = controls;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            player.AddComponent<SpikePlayerAdapter>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            Object.DestroyImmediate(player);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 14f, -16f), Quaternion.Euler(40f, 0f, 0f));
            new GameObject("Light", typeof(Light)).GetComponent<Light>().type = LightType.Directional;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.transform.position = new Vector3(0f, -1f, 0f);

            var network = new GameObject("NetworkManager");
            var manager = network.AddComponent<NetworkManager>();
            var defaults = AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.PrefabObjects>("Assets/DefaultPrefabObjects.asset");
            if (defaults != null) manager.SpawnablePrefabs = defaults;
            var spawner = network.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab.GetComponent<NetworkObject>());
            var spikes = new GameObject("Spike", typeof(SpikeProbe), typeof(SpikeLauncher));
            Debug.Log("Spike: created " + spikes.name);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Spike scene saved to " + ScenePath + ". If the player prefab is missing from Assets/DefaultPrefabObjects.asset, run Tools > Fish-Networking > Utility > Refresh Default Prefabs.");
        }

        [MenuItem("Tools/Dream Duel Arena/Spike/Build Linux Dedicated Server")]
        public static void BuildLinuxServer()
        {
            Build(BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server, Path.Combine(BuildRoot, "linux-server", "spike-server.x86_64"));
        }

        // One development player serves both roles: run it with -batchmode -nographics -spike-role server for the server.
        [MenuItem("Tools/Dream Duel Arena/Spike/Build macOS Player (server and clients)")]
        public static void BuildMacPlayer()
        {
            Build(BuildTarget.StandaloneOSX, StandaloneBuildSubtarget.Player, Path.Combine(BuildRoot, "mac", "spike.app"));
        }

        private static void Build(BuildTarget target, StandaloneBuildSubtarget subtarget, string output)
        {
            if (!File.Exists(ScenePath)) { Debug.LogError("Spike: create the scene first (Create Spike Scene)."); return; }
            var previousSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = target,
                    subtarget = (int)subtarget,
                    options = BuildOptions.Development
                });
                Debug.Log($"Spike build {target}/{subtarget}: {report.summary.result}, {report.summary.totalSize / 1048576} MB, errors={report.summary.totalErrors}, {output}");
            }
            finally { EditorUserBuildSettings.standaloneBuildSubtarget = previousSubtarget; }
        }
    }
}
