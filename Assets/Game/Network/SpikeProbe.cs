using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using FishNet;
using FishNet.Managing.Timing;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Records what the spike must measure: the order of Input System updates, Fish-Net tick events and frame
    /// events within a frame, tick rate, RTT and prediction error. No Update: everything is event driven.
    /// Writes a report on quit.
    /// </summary>
    public sealed class SpikeProbe : MonoBehaviour
    {
        private const int WarmupTicks = 100;
        private const int MaxSampledTickFrames = 6;
        private const int MaxRttSamples = 100000;
        private const string TickEventName = "Tick";

        private readonly List<string> order = new List<string>();
        private readonly List<long> rtt = new List<long>();
        private TimeManager time;
        private int currentFrame = -1;
        private int sampledTickFrames;
        private bool hasCurrentTick;
        private List<string> currentLines = new List<string>();
        private List<string> previousLines = new List<string>();
        private int ticksInFrame;
        private int maxTicksInFrame;
        private int lastTickFrame = -1;
        private string role = "unknown";

        private void Start()
        {
            time = InstanceFinder.TimeManager;

            if (time == null)
            {
                Debug.LogWarning("SpikeProbe: no NetworkManager in the scene.");
                return;
            }

            time.OnPreTick += PreTick;
            time.OnTick += Tick;
            time.OnPostTick += PostTick;
            time.OnUpdate += FrameUpdate;
            time.OnLateUpdate += FrameLateUpdate;
            time.OnRoundTripTimeUpdated += OnRtt;
            InputSystem.onAfterUpdate += AfterInputUpdate;
        }

        private void OnDestroy()
        {
            InputSystem.onAfterUpdate -= AfterInputUpdate;

            if (time == null)
                return;

            time.OnPreTick -= PreTick;
            time.OnTick -= Tick;
            time.OnPostTick -= PostTick;
            time.OnUpdate -= FrameUpdate;
            time.OnLateUpdate -= FrameLateUpdate;
            time.OnRoundTripTimeUpdated -= OnRtt;
        }

        private void OnApplicationQuit() => WriteReport();

        public void Configure(string roleName) => role = roleName;

        /// <summary>
        /// Lines of the current and the previous frame are kept; a frame that contained a tick flushes both
        /// (up to a limit).
        /// </summary>
        public void Record(string name) => Note(name);

        public string BuildReport()
        {
            StringBuilder report = new StringBuilder();
            int tickRate = time != null ? time.TickRate : 0;
            uint tick = time != null ? time.Tick : 0u;
            float fps = Time.unscaledTime > 0f ? Time.frameCount / Time.unscaledTime : 0f;

            report.AppendLine($"role={role} tickRate={tickRate} tick={tick} fps~{fps:F0}");
            report.AppendLine($"maxTicksInOneFrame={maxTicksInFrame}");

            AppendRttSummary(report);
            AppendAdapters(report);

            report.AppendLine("event order (first sampled frames):");

            foreach (string line in order)
                report.AppendLine("  " + line);

            return report.ToString();
        }

        public void WriteReport()
        {
            string text = BuildReport();
            Debug.Log("[Spike] report\n" + text);

            try
            {
                int processId = System.Diagnostics.Process.GetCurrentProcess().Id;
                string fileName = $"spike-report-{role}-{processId}.txt";
                string path = Path.Combine(Application.persistentDataPath, fileName);
                File.WriteAllText(path, text);
                Debug.Log("[Spike] report written to " + path);
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Spike] cannot write report: " + error.Message);
            }
        }

        private void AppendRttSummary(StringBuilder report)
        {
            if (rtt.Count == 0)
                return;

            long sum = 0;
            long max = 0;

            foreach (long value in rtt)
            {
                sum += value;

                if (value > max)
                    max = value;
            }

            report.AppendLine($"rtt samples={rtt.Count} mean={sum / (double)rtt.Count:F1}ms max={max}ms");
        }

        private void AppendAdapters(StringBuilder report)
        {
            foreach (PlayerNetworkAdapter adapter in FindObjectsByType<PlayerNetworkAdapter>())
            {
                report.AppendLine(
                    $"adapter owner={adapter.OwnerId} isOwner={adapter.IsOwner} server={adapter.IsServerStarted} " +
                    $"replicates={adapter.ReplicateCalls} ticked={adapter.TickedReplicates} " +
                    $"reconcileCalls={adapter.ReconcileCalls} pos={adapter.Move.State.Position}");

                report.AppendLine(
                    $"coverage wallRun={adapter.WallRunTicks} dash={adapter.DashTicks} slide={adapter.SlideTicks} " +
                    $"block={adapter.BlockTicks} swing={adapter.SwingTicks}");

                if (adapter.IsOwner && !adapter.IsServerStarted)
                    adapter.Metrics.Describe(report);
            }
        }

        private void OnRtt(long value)
        {
            if (rtt.Count < MaxRttSamples)
                rtt.Add(value);
        }

        private void Note(string name)
        {
            if (time == null || time.Tick < WarmupTicks || sampledTickFrames >= MaxSampledTickFrames)
                return;

            int frame = Time.frameCount;

            if (frame != currentFrame)
            {
                previousLines = currentLines;
                currentLines = new List<string>();
                currentFrame = frame;
                hasCurrentTick = false;
            }

            string line = $"f{frame} {name} tick={time.LocalTick}";
            currentLines.Add(line);

            if (hasCurrentTick)
            {
                order.Add(line);
                return;
            }

            if (name != TickEventName)
                return;

            hasCurrentTick = true;
            sampledTickFrames++;
            order.Add("  ---");
            order.AddRange(previousLines);
            order.AddRange(currentLines);
        }

        private void PreTick() => Note("PreTick");

        private void PostTick() => Note("PostTick");

        private void FrameUpdate() => Note("TimeManager.OnUpdate");

        private void FrameLateUpdate() => Note("TimeManager.OnLateUpdate");

        private void AfterInputUpdate() => Note("InputSystem.onAfterUpdate");

        private void Tick()
        {
            Note(TickEventName);

            int frame = Time.frameCount;
            ticksInFrame = frame == lastTickFrame ? ticksInFrame + 1 : 1;
            lastTickFrame = frame;

            if (ticksInFrame > maxTicksInFrame)
                maxTicksInFrame = ticksInFrame;
        }
    }
}
