using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using DreamDuelArena.Gameplay.Match;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Network;
using FishNet.Component.Spawning;
using FishNet.Managing;
using FishNet.Managing.Predicting;
using FishNet.Managing.Server;
using FishNet.Managing.Timing;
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
        private const string PrefabPath = "Assets/Game/Network/NetworkPlayer.prefab";
        private const string ScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string BuildRoot = "Builds/Spike";
        private const string DefaultPrefabsPath = "Assets/DefaultPrefabObjects.asset";
        private const int BytesPerMegabyte = 1048576;
        private const ushort TickRate = 60;
        private const float SpawnHeight = 0.03f;
        private const float CaptureDiscDiameter = 5f; // twice the default zone radius
        private const float CaptureDiscThickness = 0.02f;

        // Between the spawns, clear of the dash barrier and the items.
        private static readonly Vector3 CapturePointPosition = new Vector3(4f, 0.01f, -10f);
        private static readonly Color CaptureColor = new Color(0.95f, 0.85f, 0.2f);

        // Next to the wall-run wall for odd owner ids (the wall bot) and in open floor for even ones.
        private static readonly Vector3[] SpawnPositions =
        {
            new Vector3(0f, SpawnHeight, -4f),
            new Vector3(15.37f, SpawnHeight, -6f),
        };

        [MenuItem("Tools/Dream Duel Arena/Spike/Create Spike Scene")]
        public static void CreateSpikeScene()
        {
            GameObject prefab = CreatePlayerPrefab();

            if (prefab == null)
                return;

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

        /// <summary>The offline Player prefab plus the network components, saved as its own variant.</summary>
        private static GameObject CreatePlayerPrefab()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PlaygroundTools.PrefabPath);

            if (source == null)
            {
                Debug.LogError("Spike: create the Player prefab first (Create Player Prefab and Playground).");
                return null;
            }

            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(source);
            player.name = "NetworkPlayer";

            NetworkObject networkObject = player.AddComponent<NetworkObject>();

            // Without prediction enabled on the NetworkObject, Fish-Net never exchanges replicate/reconcile data.
            SerializedObject predictionSettings = new SerializedObject(networkObject);
            predictionSettings.FindProperty("_enablePrediction").boolValue = true;
            predictionSettings.FindProperty("_enableStateForwarding").boolValue = true;
            predictionSettings.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<RemoteInterpolationComponent>();
            player.AddComponent<PlayerNetworkAdapter>();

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
            cameraObject.transform.SetPositionAndRotation(new Vector3(8f, 26f, -22f), Quaternion.Euler(50f, 0f, 0f));

            HudTools.CreateHud();
            HudTools.CreateEventSystem();
            PlaygroundTools.ApplyLighting();
            PlaygroundTools.CreateObstacles();
            PickupTools.PlaceSpikePickups();
            CreateCapturePoint();
        }

        private static Transform[] CreateSpawnPoints(Transform parent)
        {
            Transform[] points = new Transform[SpawnPositions.Length];

            for (int i = 0; i < points.Length; i++)
            {
                GameObject point = new GameObject("Spawn" + i);
                point.transform.SetParent(parent, false);
                point.transform.position = SpawnPositions[i];
                points[i] = point.transform;
            }

            return points;
        }

        private static void CreateNetworkObjects(GameObject prefab)
        {
            GameObject network = new GameObject("NetworkManager");
            NetworkManager manager = network.AddComponent<NetworkManager>();

            // The game loads and unloads this scene from the menu; the manager must leave with it.
            SerializedObject managerSettings = new SerializedObject(manager);
            managerSettings.FindProperty("_dontDestroyOnLoad").boolValue = false;
            managerSettings.ApplyModifiedPropertiesWithoutUndo();
            FishNet.Managing.Object.PrefabObjects defaults =
                AssetDatabase.LoadAssetAtPath<FishNet.Managing.Object.PrefabObjects>(DefaultPrefabsPath);

            if (defaults != null)
                manager.SpawnablePrefabs = defaults;

            TimeManager time = network.GetComponent<TimeManager>();

            if (time == null)
                time = network.AddComponent<TimeManager>();

            SerializedObject timeSettings = new SerializedObject(time);
            timeSettings.FindProperty("_tickRate").intValue = TickRate;
            timeSettings.ApplyModifiedPropertiesWithoutUndo();
            DisableLocalReconcileStates(network);

            network.AddComponent<ServerLifecycleComponent>();
            network.AddComponent<ClientHeartbeatComponent>();
            network.AddComponent<ServerCombatComponent>();
            AddProjectileViews(network);
            network.AddComponent<PickupSyncComponent>();
            network.AddComponent<MatchNetworkComponent>();
            HandshakeAuthenticator authenticator = network.AddComponent<HandshakeAuthenticator>();
            network.AddComponent<ClientSessionComponent>();
            network.AddComponent<ClientCameraComponent>();
            network.AddComponent<ClientControlComponent>();
            network.AddComponent<LagProbeComponent>();
            network.AddComponent<OpponentViewComponent>();
            NetworkProfileComponent conditions = network.AddComponent<NetworkProfileComponent>();
            SerializedObject conditionSettings = new SerializedObject(conditions);
            conditionSettings.FindProperty("profiles").objectReferenceValue = NetworkProfileTools.LoadOrCreate();
            conditionSettings.ApplyModifiedPropertiesWithoutUndo();
            network.AddComponent<NetworkMetricsComponent>();
            ServerManager server = network.GetComponent<ServerManager>();

            if (server == null)
                server = network.AddComponent<ServerManager>();

            SerializedObject serverSettings = new SerializedObject(server);
            serverSettings.FindProperty("_authenticator").objectReferenceValue = authenticator;
            serverSettings.ApplyModifiedPropertiesWithoutUndo();

            PlayerSpawner spawner = network.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab.GetComponent<NetworkObject>());
            spawner.Spawns = CreateSpawnPoints(network.transform);

            GameObject spikes = new GameObject("Spike", typeof(SpikeProbe), typeof(SpikeLauncher));
            Debug.Log("Spike: created " + spikes.name);
        }

        /// <summary>
        /// Without a server state for a tick Fish-Net would reconcile to the client's own old prediction, which
        /// knows nothing of server-only changes (a pickup) and keeps undoing them for a round trip.
        /// </summary>
        private static void DisableLocalReconcileStates(GameObject network)
        {
            PredictionManager prediction = network.GetComponent<PredictionManager>();

            if (prediction == null)
                prediction = network.AddComponent<PredictionManager>();

            SerializedObject predictionSettings = new SerializedObject(prediction);
            predictionSettings.FindProperty("_createLocalStates").boolValue = false;
            predictionSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        // A flat disc without a collider marks the zone; the zone itself is CapturePointComponent's cylinder.
        private static void CreateCapturePoint()
        {
            GameObject point = new GameObject("CapturePoint", typeof(CapturePointComponent));
            point.transform.position = CapturePointPosition;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Zone";
            disc.transform.SetParent(point.transform, false);
            disc.transform.localScale = new Vector3(CaptureDiscDiameter, CaptureDiscThickness, CaptureDiscDiameter);
            disc.GetComponent<Renderer>().sharedMaterial = PlaygroundTools.ColorMaterial("CapturePoint", CaptureColor);
        }

        private static void AddProjectileViews(GameObject network)
        {
            ClientProjectileComponent views = network.AddComponent<ClientProjectileComponent>();
            SerializedObject fields = new SerializedObject(views);
            fields.FindProperty("shurikenPrefab").objectReferenceValue = ProjectileTools.LoadOrCreateShurikenPrefab();
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void LogBuildErrors(BuildReport report)
        {
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        Debug.Log("Spike build error in '" + step.name + "': " + message.content);
                }
            }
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
                    $"{summary.totalSize / BytesPerMegabyte} MB, errors={summary.totalErrors}, {output}, " +
                    $"output exists: {File.Exists(output) || Directory.Exists(output)}");
                LogBuildErrors(report);
            }
            finally
            {
                EditorUserBuildSettings.standaloneBuildSubtarget = previousSubtarget;
            }
        }
    }
}
