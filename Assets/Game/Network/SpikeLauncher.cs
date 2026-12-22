using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using DreamDuelArena.Diagnostics;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Gameplay.Pickups;
using FishNet;
using FishNet.Component.Spawning;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Starts the spike from command-line arguments so server and clients run as separate processes:
    /// -spike-role server|client|host (host is the default in the Editor)  -spike-address 127.0.0.1
    /// -spike-latency 50  -spike-loss 0.01  -spike-bot  -spike-seconds 60  -spike-free-play (server: no match rounds)
    /// -spike-rematch (client: ask for a rematch when the match ends)  -spike-jitter 15 (extra random delay, ms)
    /// -spike-strafe (duel: the second bot strafes with its block up)  -lag-probe DIR (see LagProbeComponent)
    /// -lag-policy current (server: judge swords against the present, the T12a baseline)  -lag-rewind-ms 250
    /// -net-profile NAME (a profile of NetworkProfiles.asset, for every process)  -net-stats FILE (client CSV)
    /// -map ID (server: which map of the catalog to load).
    /// Opened alone in the Editor without arguments it hosts. Loaded by the game from the menu (over Bootstrap) it
    /// starts nothing: ClientSessionComponent connects.
    /// </summary>
    public sealed class SpikeLauncher : MonoBehaviour
    {
        private const string ServerRole = "server";
        private const string ClientRole = "client";
        private const string HostRole = "host";
        private const string HostAddress = "127.0.0.1";
        private const float DuelSpawnHeight = 0.03f;
        private const float DuelItemHeight = 0.5f;
        private const float BotStopBeforeEndSeconds = 10f;
        private const float ClientFinalLogBeforeEndSeconds = 2f;
        private const double PercentScale = 100d;
        private const float ServerFinalLogBeforeEndSeconds = 6f;

        private string role = Application.isEditor ? HostRole : ClientRole;
        private string address = HostAddress;
        private long latencyMs;
        private int jitterMs;
        private string lagProbeDirectory;
        private string profileName;
        private string netStatsPath;
        private string mapId;
        private MapLoadCoordinatorComponent maps;
        private bool isCurrentTickPolicy;
        private int rewindLimitMs = -1;
        private double loss;
        private float seconds;
        private bool exitOnFinish;
        private bool isFreePlay;
        private bool hasRole;

        public static bool BotRequested { get; private set; }

        /// <summary>A bot client asks for a rematch as soon as the match ends (-spike-rematch).</summary>
        public static bool AutoRematch { get; private set; }

        private void Start()
        {
            ParseArguments();

            NetworkManager manager = InstanceFinder.NetworkManager;

            // Loaded by the game over Bootstrap: the menu's session connects; the launcher keeps the bot flags
            // and the network conditions, so the real game can be tried on a bad link too.
            if (SceneManager.sceneCount > 1 && !hasRole)
            {
                if (manager != null)
                    ApplyNetworkConditions(manager);

                return;
            }

            if (manager == null)
            {
                Debug.LogError("SpikeLauncher: no NetworkManager in the scene.");
                return;
            }

            GetComponent<SpikeProbe>()?.Configure(role);

            maps = manager.GetComponent<MapLoadCoordinatorComponent>();

            if (maps != null)
                maps.RequestedMapId = mapId;

            // Duel spots are set on the map, so they wait for it (or apply at once in a scene without a loader).
            if (PlayerBotInput.IsDuel && maps != null)
                maps.MapBound += OnMapBound;
            else if (PlayerBotInput.IsDuel)
                PlaceDuelSpawns(manager);

            ServerLifecycleComponent lifecycle = manager.GetComponent<ServerLifecycleComponent>();

            if (lifecycle != null)
                lifecycle.QuitOnExit = exitOnFinish;

            MatchNetworkComponent match = manager.GetComponent<MatchNetworkComponent>();

            if (match != null)
                match.IsMatchEnabled = !isFreePlay;

            ServerCombatComponent combat = manager.GetComponent<ServerCombatComponent>();

            if (combat != null)
                combat.IsRewindEnabled = !isCurrentTickPolicy;

            if (combat != null && rewindLimitMs >= 0)
                combat.MaxRewindSeconds = rewindLimitMs / 1000f;

            ApplyNetworkConditions(manager);
            EnableLagProbe(manager);
            StartConnections(manager);

            Debug.Log($"[Spike] role={role} address={address} latency={latencyMs}ms loss={loss} bot={BotRequested}");

            if (seconds > 0f)
                ScheduleRun();
        }

        /// <summary>
        /// Clients stop their bots a while before the end, then client and server log the settled positions
        /// at nearly the same moment (the server starts a few seconds earlier than the clients).
        /// </summary>
        private void ScheduleRun()
        {
            if (role == ClientRole)
            {
                Invoke(nameof(StopBots), seconds - BotStopBeforeEndSeconds);
                Invoke(nameof(LogFinalPositions), seconds - ClientFinalLogBeforeEndSeconds);
            }
            else
            {
                Invoke(nameof(LogFinalPositions), seconds - ServerFinalLogBeforeEndSeconds);
            }

            Invoke(nameof(Quit), seconds);
        }

        private void StopBots() => PlayerBotInput.Stop();

        private void LogFinalPositions()
        {
            foreach (PlayerNetworkAdapter adapter in FindObjectsByType<PlayerNetworkAdapter>())
            {
                if (role != ClientRole || adapter.IsOwner)
                {
                    Vector3 position = adapter.Move.State.Position;
                    Debug.Log(
                        $"[Spike] final role={role} owner={adapter.OwnerId} " +
                        $"pos={position.x:F3},{position.y:F3},{position.z:F3}");
                    Debug.Log(
                        $"[Spike] guard role={role} owner={adapter.OwnerId} rejected={adapter.RejectedInputs} " +
                        $"neutralTicks={adapter.SilentTicksPlayedNeutral} last={adapter.LastRejection}");
                }
            }
        }

        private void OnDestroy()
        {
            if (maps != null)
                maps.MapBound -= OnMapBound;
        }

        private void OnMapBound(MapComponent map) => PlaceDuelSpawns(InstanceFinder.NetworkManager);

        // Two players two metres apart, facing each other, so a swing reaches.
        private void PlaceDuelSpawns(NetworkManager manager)
        {
            PlayerSpawner spawner = manager.GetComponent<PlayerSpawner>();

            if (spawner == null || spawner.Spawns.Length < 2)
                return;

            Vector3 first = new Vector3(0f, DuelSpawnHeight, -4f);
            Vector3 second = new Vector3(0f, DuelSpawnHeight, -2f);
            spawner.Spawns[0].SetPositionAndRotation(first, Quaternion.identity);
            spawner.Spawns[1].SetPositionAndRotation(second, Quaternion.Euler(0f, 180f, 0f));
            PlaceDuelPickups(first, second);
        }

        // A medkit and a shuriken point under each duel spot: whichever bot gets which spot, the hurt one heals
        // and the thrower refills its stock one at a time (a partial pickup). Every process picks the same items.
        private static void PlaceDuelPickups(Vector3 first, Vector3 second)
        {
            Vector3[] spots = { first, second };
            int medkits = 0;
            int ammo = 0;

            foreach (PickupComponent pickup in PickupSyncComponent.FindSorted())
            {
                bool isMedkit = pickup.Kind == PickupKind.Medkit;
                int placed = isMedkit ? medkits : ammo;

                if (placed >= spots.Length)
                    continue;

                pickup.transform.position = new Vector3(spots[placed].x, DuelItemHeight, spots[placed].z);

                if (isMedkit)
                    medkits++;
                else
                    ammo++;
            }
        }

        /// <summary>
        /// A named profile (-net-profile) or one built from -spike-latency (one way), -spike-jitter and
        /// -spike-loss; either is applied to this process's outgoing packets, so runs give every process the same.
        /// </summary>
        private void ApplyNetworkConditions(NetworkManager manager)
        {
            NetworkProfileComponent conditions = manager.GetComponent<NetworkProfileComponent>();
            NetworkMetricsComponent metrics = manager.GetComponent<NetworkMetricsComponent>();

            if (metrics != null && !string.IsNullOrEmpty(netStatsPath))
                metrics.WriteCsvTo(netStatsPath);

            if (conditions == null)
                return;

            if (!string.IsNullOrEmpty(profileName))
            {
                conditions.TryApply(profileName);
                return;
            }

            NetworkProfile custom = new NetworkProfile
            {
                Name = "custom",
                RttMs = (int)latencyMs * 2,
                JitterMs = jitterMs,
                LossPercent = (float)(loss * PercentScale),
            };

            conditions.Apply(custom);
        }

        private void StartConnections(NetworkManager manager)
        {
            if (role == ServerRole || role == HostRole)
                manager.ServerManager.StartConnection();

            if (role != ServerRole)
                manager.ClientManager.StartConnection(role == HostRole ? HostAddress : address);
        }

        private void ParseArguments()
        {
            string[] args = Environment.GetCommandLineArgs();

            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : string.Empty;

                switch (args[i])
                {
                    case "-spike-role":
                        role = next;
                        hasRole = true;
                        break;
                    case "-spike-address":
                        address = next;
                        break;
                    case "-spike-latency":
                        long.TryParse(next, out latencyMs);
                        break;
                    case "-spike-jitter":
                        int.TryParse(next, out jitterMs);
                        break;
                    case "-map":
                        mapId = next;
                        break;
                    case "-net-profile":
                        profileName = next;
                        break;
                    case "-net-stats":
                        netStatsPath = next;
                        break;
                    case "-lag-policy":
                        isCurrentTickPolicy = next == "current";
                        break;
                    case "-lag-rewind-ms":
                        int.TryParse(next, out rewindLimitMs);
                        break;
                    case "-lag-probe":
                        lagProbeDirectory = next;
                        break;
                    case "-spike-strafe":
                        PlayerBotInput.IsStrafe = true;
                        break;
                    case "-spike-loss":
                        double.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out loss);
                        break;
                    case "-spike-seconds":
                        float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out seconds);
                        break;
                    case "-spike-bot":
                        BotRequested = true;
                        break;
                    case "-spike-duel":
                        PlayerBotInput.IsDuel = true;
                        break;
                    case "-spike-hostile":
                        PlayerBotInput.IsHostile = true;
                        break;
                    case "-spike-rematch":
                        AutoRematch = true;
                        break;
                    case "-spike-free-play":
                        isFreePlay = true;
                        break;
                    case "-exit-on-finish":
                        exitOnFinish = true;
                        break;
                }
            }
        }

        private void EnableLagProbe(NetworkManager manager)
        {
            LagProbeComponent probe = manager.GetComponent<LagProbeComponent>();

            if (probe != null && !string.IsNullOrEmpty(lagProbeDirectory))
                probe.Enable(lagProbeDirectory, role);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
