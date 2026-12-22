using System;
using UnityEngine;
using DreamDuelArena.Diagnostics;
using FishNet;
using FishNet.Managing;
using FishNet.Managing.Transporting;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;
    using Random = System.Random;

    /// <summary>
    /// Makes this process's network bad on purpose: picks a profile by name (-net-profile) from the profile set,
    /// or takes the one built from -spike-latency/-spike-jitter/-spike-loss, and drives Fish-Net's latency
    /// simulator every tick (jitter, loss bursts). Only in the Editor and development builds.
    /// </summary>
    public sealed class NetworkProfileComponent : MonoBehaviour
    {
        [SerializeField] private NetworkProfileSet profiles;

        private NetworkManager manager;
        private LatencySimulator simulator;
        private NetworkProfile active;
        private Random random;
        private double startedAt;

        public NetworkProfileSet Profiles => profiles;

        /// <summary>The applied profile's name, or "без профиля" for a clean link.</summary>
        public string ActiveName => active != null ? active.Name : "без профиля";

        private void OnDestroy() => Stop();

        public bool TryApply(string profileName)
        {
            if (profiles != null && profiles.TryFind(profileName, out NetworkProfile profile))
            {
                Apply(profile);
                return true;
            }

            Debug.LogError($"[Net] no network profile named {profileName}");
            return false;
        }

        public void Apply(NetworkProfile profile)
        {
            if (!Debug.isDebugBuild && !Application.isEditor)
            {
                Debug.LogWarning("[Net] network profiles work only in the Editor and development builds.");
                return;
            }

            Stop();

            if (profile.IsClean)
                return;

            manager = InstanceFinder.NetworkManager;
            simulator = manager.TransportManager.LatencySimulator;
            active = profile;
            random = new Random(Environment.TickCount);
            startedAt = Time.realtimeSinceStartupAsDouble;
            simulator.SetEnabled(true);
            Redraw();
            manager.TimeManager.OnTick += Redraw;
            Debug.Log(
                $"[Net] network profile {profile.Name}: rtt={profile.RttMs}ms jitter={profile.JitterMs}ms " +
                $"loss={profile.LossPercent}% burst={profile.BurstSeconds}s/{profile.BurstPeriodSeconds}s");
        }

        private void Stop()
        {
            if (manager != null)
                manager.TimeManager.OnTick -= Redraw;

            manager = null;
        }

        // Packets sent from now on get a fresh delay (jitter) and the loss of this moment (bursts).
        private void Redraw()
        {
            double elapsed = Time.realtimeSinceStartupAsDouble - startedAt;
            simulator.SetLatency(active.LatencyAt(random.NextDouble()));
            simulator.SetPacketLoss(active.LossAt(elapsed));
        }
    }
}
