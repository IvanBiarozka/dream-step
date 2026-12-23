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
    /// T07a helpers: builds the arena shell scene (network, HUD, camera; the map is loaded into it), the player
    /// prefab and the server and client players.
    /// </summary>
    public static class SpikeTools
    {
        private const string PrefabPath = "Assets/Game/Network/NetworkPlayer.prefab";
        private const string ScenePath = "Assets/Game/Scenes/Spike.unity";
        private const string BuildRoot = "Builds/Spike";
        private const string DefaultPrefabsPath = "Assets/DefaultPrefabObjects.asset";
        private const int BytesPerMegabyte = 1048576;
        private const ushort TickRate = 60;
        private const string LinuxArm64Folder = "linux-arm64-server";
        private const string LinuxArm64Executable = "DreamDuelArenaServer";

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

        /// <summary>
        /// The dedicated server for Linux ARM64 (IL2CPP): runs natively in Docker on Apple silicon and on ARM
        /// hosts such as Oracle Cloud Always Free. Needs the com.unity.toolchain.macos-arm64-linux and
        /// com.unity.sdk.linux-arm64 packages. The scripting backend and architecture are restored afterwards.
        /// </summary>
        [MenuItem("Tools/Dream Duel Arena/Spike/Build Linux ARM64 Dedicated Server (IL2CPP)")]
        public static void BuildLinuxArm64Server()
        {
            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Server);
            OSArchitecture architecture = UnityEditor.LinuxStandalone.UserBuildSettings.architecture;

            try
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, ScriptingImplementation.IL2CPP);
                UnityEditor.LinuxStandalone.UserBuildSettings.architecture = OSArchitecture.ARM64;
                string output = Path.Combine(BuildRoot, LinuxArm64Folder, LinuxArm64Executable);
                Build(BuildTarget.StandaloneLinux64, StandaloneBuildSubtarget.Server, output);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Server, backend);
                UnityEditor.LinuxStandalone.UserBuildSettings.architecture = architecture;
            }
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
            AddMapLoading(network);
            ServerManager server = network.GetComponent<ServerManager>();

            if (server == null)
                server = network.AddComponent<ServerManager>();

            SerializedObject serverSettings = new SerializedObject(server);
            serverSettings.FindProperty("_authenticator").objectReferenceValue = authenticator;
            serverSettings.ApplyModifiedPropertiesWithoutUndo();

            PlayerSpawner spawner = network.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab.GetComponent<NetworkObject>());
            spawner.Spawns = new Transform[0]; // the map brings its spawns (MapLoadCoordinatorComponent)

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

        /// <summary>
        /// Maps come from Addressables through Fish-Net's scene manager (one processor for both), and the
        /// coordinator picks the map from the catalog and checks that every client has the same one.
        /// </summary>
        private static void AddMapLoading(GameObject network)
        {
            AddressableSceneProcessor processor = network.AddComponent<AddressableSceneProcessor>();
            FishNet.Managing.Scened.SceneManager scenes = network.GetComponent<FishNet.Managing.Scened.SceneManager>();

            if (scenes == null)
                scenes = network.AddComponent<FishNet.Managing.Scened.SceneManager>();

            SerializedObject sceneSettings = new SerializedObject(scenes);
            sceneSettings.FindProperty("_sceneProcessor").objectReferenceValue = processor;
            sceneSettings.ApplyModifiedPropertiesWithoutUndo();

            MapLoadCoordinatorComponent maps = network.AddComponent<MapLoadCoordinatorComponent>();
            SerializedObject mapSettings = new SerializedObject(maps);
            mapSettings.FindProperty("catalog").objectReferenceValue = MapTools.LoadOrCreateCatalog();
            mapSettings.ApplyModifiedPropertiesWithoutUndo();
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

            // Addressables builds the map content for the active platform, and a platform switch needs a script
            // reload first, so the editor must already run on the target (Tools/build.sh passes -buildTarget).
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                Debug.LogError(
                    $"Spike: the active platform is {EditorUserBuildSettings.activeBuildTarget}, not {target}. " +
                    "Build with Tools/build.sh, or switch the platform in Build Profiles first.");
                return;
            }

            StandaloneBuildSubtarget previousSubtarget = EditorUserBuildSettings.standaloneBuildSubtarget;
            EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;

            try
            {
                // The map scenes travel as Addressables content, not as build scenes.
                if (!MapTools.BuildContent())
                    return;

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
