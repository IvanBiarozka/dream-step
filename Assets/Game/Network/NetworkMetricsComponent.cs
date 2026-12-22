using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using DreamDuelArena.Diagnostics;
using FishNet;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Client side of the network diagnostics: feeds NetworkMetrics from Fish-Net (RTT, ticks per frame)
    /// and from the local player's reconciles, shows the overlay (F3) a few times a second, writes a summary to
    /// the log every few seconds and, with -net-stats FILE, one CSV row per second. Nothing on a server.
    /// </summary>
    public sealed class NetworkMetricsComponent : MonoBehaviour
    {
        private const string OverlayBinding = "<Keyboard>/f3";
        private const double OverlayPeriodSeconds = 0.25d;
        private const double LogPeriodSeconds = 5d;
        private const double CsvPeriodSeconds = 1d;

        private readonly NetworkMetrics metrics = new NetworkMetrics();
        private NetworkManager manager;
        private NetworkOverlayComponent overlay;
        private NetworkProfileComponent profile;
        private InputAction overlayKey;
        private StringBuilder csv;
        private string csvPath;
        private int ticksThisFrame;
        private double nextOverlay;
        private double nextLog;
        private double nextCsv;

        public NetworkMetrics Metrics => metrics;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            overlay = FindAnyObjectByType<NetworkOverlayComponent>(FindObjectsInactive.Include);
            profile = GetComponent<NetworkProfileComponent>();

            if (manager == null)
                return;

            manager.TimeManager.OnTick += OnTick;
            manager.TimeManager.OnUpdate += OnFrame;
            manager.TimeManager.OnRoundTripTimeUpdated += OnRoundTrip;
            overlayKey = new InputAction("NetworkOverlay", InputActionType.Button, OverlayBinding);
            overlayKey.performed += OnOverlayKey;
            overlayKey.Enable();
        }

        private void OnDestroy()
        {
            if (manager != null)
            {
                manager.TimeManager.OnTick -= OnTick;
                manager.TimeManager.OnUpdate -= OnFrame;
                manager.TimeManager.OnRoundTripTimeUpdated -= OnRoundTrip;
            }

            if (overlayKey != null)
            {
                overlayKey.performed -= OnOverlayKey;
                overlayKey.Dispose();
            }

            WriteCsv();
        }

        /// <summary>Writes one CSV row per second to this file when the process ends.</summary>
        public void WriteCsvTo(string path)
        {
            csvPath = path;
            csv = new StringBuilder(NetworkMetricsSnapshot.CsvHeader).AppendLine();
        }

        /// <summary>
        /// The local player got the server's state for its input of this (local) tick: a skipped tick counts as lost,
        /// and the distance to the current local tick is the input round trip.
        /// </summary>
        public void RecordReconcile(uint tick)
        {
            metrics.RecordReconcile(tick, Now());
            metrics.RecordInputRoundTrip((int)((long)manager.TimeManager.LocalTick - tick));
        }

        /// <summary>How far the server's state moved the local prediction at a reconcile, in metres.</summary>
        public void RecordCorrection(float metres) => metrics.RecordCorrection(metres, Now());

        private static double Now() => Time.realtimeSinceStartupAsDouble;

        private void OnTick() => ticksThisFrame++;

        private void OnRoundTrip(long milliseconds) => metrics.RecordRtt(milliseconds);

        private void OnOverlayKey(InputAction.CallbackContext context)
        {
            if (overlay != null && manager.IsClientStarted)
                overlay.Toggle();
        }

        private void OnFrame()
        {
            if (!manager.IsClientStarted)
                return;

            double now = Now();
            metrics.RecordFrameTicks(ticksThisFrame, now);
            ticksThisFrame = 0;

            if (now >= nextOverlay)
                RefreshOverlay(now);

            if (now >= nextLog)
                Log(now);

            if (csv != null && now >= nextCsv)
            {
                nextCsv = now + CsvPeriodSeconds;
                csv.AppendLine(metrics.Snapshot(now).ToCsvRow(now));
            }
        }

        private void RefreshOverlay(double now)
        {
            nextOverlay = now + OverlayPeriodSeconds;

            if (overlay != null && overlay.IsShown)
                overlay.Show(metrics.Snapshot(now), ProfileName());
        }

        private void Log(double now)
        {
            nextLog = now + LogPeriodSeconds;
            Debug.Log($"[NetStats] profile={ProfileName()} {metrics.Snapshot(now).ToLogLine()}");
        }

        private string ProfileName() => profile != null ? profile.ActiveName : "без профиля";

        private void WriteCsv()
        {
            if (csv == null)
                return;

            string directory = Path.GetDirectoryName(csvPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(csvPath, csv.ToString());
            csv = null;
        }
    }
}
