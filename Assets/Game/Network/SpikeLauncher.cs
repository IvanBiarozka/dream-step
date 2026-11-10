using System;
using FishNet;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Starts the spike from command-line arguments so server and clients run as separate processes:
    /// -spike-role server|client|host (host is the default in the Editor)  -spike-address 127.0.0.1  -spike-latency 50  -spike-loss 0.01  -spike-bot  -spike-seconds 60.
    /// In the Editor without arguments it connects as a human client to localhost.
    /// </summary>
    public sealed class SpikeLauncher : MonoBehaviour
    {
        public static bool BotRequested { get; private set; }

        private string role = UnityEngine.Application.isEditor ? "host" : "client";
        private string address = "127.0.0.1";
        private long latencyMs;
        private double loss;
        private float seconds;

        private void Start()
        {
            ParseArguments();
            var manager = InstanceFinder.NetworkManager;
            if (manager == null) { Debug.LogError("SpikeLauncher: no NetworkManager in the scene."); return; }
            GetComponent<SpikeProbe>()?.Configure(role);

            var simulator = manager.TransportManager.LatencySimulator;
            if (latencyMs > 0 || loss > 0d)
            {
                simulator.SetEnabled(true);
                simulator.SetLatency(latencyMs);
                simulator.SetPacketLoss(loss);
                if (!UnityEngine.Debug.isDebugBuild && !UnityEngine.Application.isEditor)
                    Debug.LogWarning("Latency simulator only works in the Editor and development builds.");
            }

            if (role == "server" || role == "host") manager.ServerManager.StartConnection();
            if (role != "server") manager.ClientManager.StartConnection(role == "host" ? "127.0.0.1" : address);
            Debug.Log($"[Spike] role={role} address={address} latency={latencyMs}ms loss={loss} bot={BotRequested}");
            if (seconds > 0f) Invoke(nameof(Quit), seconds);
        }

        private void ParseArguments()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : string.Empty;
                switch (args[i])
                {
                    case "-spike-role": role = next; break;
                    case "-spike-address": address = next; break;
                    case "-spike-latency": long.TryParse(next, out latencyMs); break;
                    case "-spike-loss": double.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out loss); break;
                    case "-spike-seconds": float.TryParse(next, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out seconds); break;
                    case "-spike-bot": BotRequested = true; break;
                }
            }
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }
    }
}
