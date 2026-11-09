using System.Collections.Generic;
using System.IO;
using System.Text;
using FishNet;
using FishNet.Managing.Timing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Records what the spike must measure: the order of Input System updates, Fish-Net tick events and frame events within a
    /// frame, tick rate, RTT and prediction error. No Update: everything is event driven. Writes a report on quit.
    /// </summary>
    public sealed class SpikeProbe : MonoBehaviour
    {
        private const int WarmupTicks = 100, MaxSampledTickFrames = 6;

        private readonly List<string> order = new List<string>();
        private readonly List<long> rtt = new List<long>();
        private TimeManager time;
        private int currentFrame = -1, sampledTickFrames;
        private bool currentHadTick;
        private List<string> currentLines = new List<string>(), previousLines = new List<string>();
        private int ticksInFrame, maxTicksInFrame;
        private int lastTickFrame = -1;
        private string role = "unknown";

        public void Configure(string roleName) { role = roleName; }

        private void Start()
        {
            time = InstanceFinder.TimeManager;
            if (time == null) { Debug.LogWarning("SpikeProbe: no NetworkManager in the scene."); return; }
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
            if (time == null) return;
            time.OnPreTick -= PreTick;
            time.OnTick -= Tick;
            time.OnPostTick -= PostTick;
            time.OnUpdate -= FrameUpdate;
            time.OnLateUpdate -= FrameLateUpdate;
            time.OnRoundTripTimeUpdated -= OnRtt;
        }

        private void OnApplicationQuit() { WriteReport(); }

        private void OnRtt(long value) { if (rtt.Count < 100000) rtt.Add(value); }

        // Lines of the current and the previous frame are kept; a frame that contained a tick flushes both (up to a limit).
        public void Record(string name) { Note(name); }

        private void Note(string name)
        {
            if (time == null || time.Tick < WarmupTicks || sampledTickFrames >= MaxSampledTickFrames) return;
            int frame = Time.frameCount;
            if (frame != currentFrame)
            {
                previousLines = currentLines;
                currentLines = new List<string>();
                currentFrame = frame;
                currentHadTick = false;
            }
            string line = $"f{frame} {name} tick={time.LocalTick}";
            currentLines.Add(line);
            if (currentHadTick) { order.Add(line); return; }
            if (name != "Tick") return;
            currentHadTick = true;
            sampledTickFrames++;
            order.Add("  ---");
            order.AddRange(previousLines);
            order.AddRange(currentLines);
        }

        private void PreTick() { Note("PreTick"); }
        private void PostTick() { Note("PostTick"); }
        private void FrameUpdate() { Note("TimeManager.OnUpdate"); }
        private void FrameLateUpdate() { Note("TimeManager.OnLateUpdate"); }
        private void AfterInputUpdate() { Note("InputSystem.onAfterUpdate"); }

        private void Tick()
        {
            Note("Tick");
            int frame = Time.frameCount;
            ticksInFrame = frame == lastTickFrame ? ticksInFrame + 1 : 1;
            lastTickFrame = frame;
            if (ticksInFrame > maxTicksInFrame) maxTicksInFrame = ticksInFrame;
        }

        public string BuildReport()
        {
            var report = new StringBuilder();
            report.AppendLine($"role={role} tickRate={(time != null ? time.TickRate : 0)} tick={(time != null ? time.Tick : 0u)} fps~{(Time.unscaledTime > 0f ? Time.frameCount / Time.unscaledTime : 0f):F0}");
            report.AppendLine($"maxTicksInOneFrame={maxTicksInFrame}");
            if (rtt.Count > 0)
            {
                long sum = 0, max = 0;
                foreach (long v in rtt) { sum += v; if (v > max) max = v; }
                report.AppendLine($"rtt samples={rtt.Count} mean={sum / (double)rtt.Count:F1}ms max={max}ms");
            }
            foreach (var adapter in FindObjectsByType<SpikePlayerAdapter>())
            {
                report.AppendLine($"adapter owner={adapter.OwnerId} isOwner={adapter.IsOwner} server={adapter.IsServerStarted} replicates={adapter.ReplicateCalls} ticked={adapter.TickedReplicates} reconcileCalls={adapter.ReconcileCalls} pos={adapter.Current.Position}");
                if (adapter.IsOwner && !adapter.IsServerStarted) adapter.Metrics.Describe(report);
            }
            report.AppendLine("event order (first sampled frames):");
            foreach (string line in order) report.AppendLine("  " + line);
            return report.ToString();
        }

        public void WriteReport()
        {
            string text = BuildReport();
            Debug.Log("[Spike] report\n" + text);
            try
            {
                string path = Path.Combine(UnityEngine.Application.persistentDataPath, $"spike-report-{role}-{System.Diagnostics.Process.GetCurrentProcess().Id}.txt");
                File.WriteAllText(path, text);
                Debug.Log("[Spike] report written to " + path);
            }
            catch (System.Exception error) { Debug.LogWarning("[Spike] cannot write report: " + error.Message); }
        }
    }
}
