using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using FishNet;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Measures what lag does to a duel (T12a), only when started with -lag-probe DIR. The server writes where the
    /// players really are and what its swings and throws met; a client writes where it draws the opponent and
    /// what its own swings and throws met on its screen. Rows carry the UTC wall clock, so processes on one
    /// machine can be joined (Tools/lag_baseline.py). Everything is kept in memory and written on exit.
    /// </summary>
    public sealed class LagProbeComponent : MonoBehaviour
    {
        private const int PositionCapacity = 20000;
        private const int EventCapacity = 2000;

        private readonly List<PositionSample> positions = new List<PositionSample>(PositionCapacity);
        private readonly List<string> events = new List<string>(EventCapacity);
        private readonly List<PlayerNetworkAdapter> adapters = new List<PlayerNetworkAdapter>();
        private readonly Dictionary<int, SwingTrack> swings = new Dictionary<int, SwingTrack>();
        private readonly Dictionary<int, ushort> throwIds = new Dictionary<int, ushort>();
        private NetworkManager manager;
        private string directory;
        private string role;
        private uint lastSampledTick;

        public bool IsEnabled => directory != null;

        private void OnDestroy()
        {
            if (manager != null)
                manager.TimeManager.OnPostTick -= OnPostTick;

            Write();
        }

        public void Enable(string outputDirectory, string roleName)
        {
            directory = outputDirectory;
            role = roleName;
            manager = InstanceFinder.NetworkManager;
            manager.TimeManager.OnPostTick += OnPostTick;
            Debug.Log($"[Lag] probe on role={role} dir={directory}");
        }

        public void Register(PlayerNetworkAdapter adapter)
        {
            if (IsEnabled && adapter.OwnerId >= 0 && !adapters.Contains(adapter))
                adapters.Add(adapter);
        }

        private void OnPostTick()
        {
            adapters.RemoveAll(IsGone);

            if (manager.IsServerStarted)
                SampleServer();
            else
                SampleClient();
        }

        private void SampleServer()
        {
            double now = NowMs();

            foreach (PlayerNetworkAdapter adapter in adapters)
            {
                positions.Add(new PositionSample(now, adapter.OwnerId, adapter.Move.State.Position));
                PlayerNetworkAdapter other = Other(adapter);

                if (other != null)
                    TrackActions(adapter, other.Move.State.Position, true);
            }
        }

        private void SampleClient()
        {
            bool isNewTick = manager.TimeManager.LocalTick != lastSampledTick;
            lastSampledTick = manager.TimeManager.LocalTick;

            foreach (PlayerNetworkAdapter adapter in adapters)
            {
                RemoteInterpolationComponent remote = Interpolation(adapter);

                if (!adapter.IsOwner && remote != null && remote.IsActive && isNewTick)
                    positions.Add(new PositionSample(remote.DisplayedAtMs, adapter.OwnerId, remote.DisplayedPosition));
            }

            foreach (PlayerNetworkAdapter adapter in adapters)
            {
                RemoteInterpolationComponent seen = Interpolation(Other(adapter));

                if (adapter.IsOwner && seen != null && seen.IsActive)
                    TrackActions(adapter, seen.DisplayedPosition, false);
            }
        }

        /// <summary>
        /// A swing counts as contact if any of its active ticks touched the opponent (as this process sees it),
        /// blocked or not; it is written when the active window ends. A throw writes how far its line passes from
        /// the opponent's centre.
        /// </summary>
        private void TrackActions(PlayerNetworkAdapter attacker, Vector3 target, bool isServer)
        {
            PlayerActionState actions = attacker.Action.State;
            MotorSettings settings = attacker.Move.Settings;
            swings.TryGetValue(attacker.OwnerId, out SwingTrack track);
            bool isActive = actions.AttackPhase == AttackPhase.Active;

            if (track.AttackId != 0 && (!isActive || actions.AttackId != track.AttackId))
            {
                bool contact = isServer ? attacker.Combat.HasHit(track.AttackId) : track.Contact;
                events.Add(Invariant($"swing,{attacker.OwnerId},{track.AttackId},{(contact ? 1 : 0)}"));
                track = default;
            }

            if (isActive)
            {
                track.AttackId = actions.AttackId;
                track.Contact |= !isServer && Touches(attacker.Move.State, target, settings);
            }

            swings[attacker.OwnerId] = track;
            TrackThrow(attacker, target, settings);
        }

        private void TrackThrow(PlayerNetworkAdapter attacker, Vector3 target, MotorSettings settings)
        {
            ushort throwId = attacker.Action.State.ThrowId;
            throwIds.TryGetValue(attacker.OwnerId, out ushort known);
            throwIds[attacker.OwnerId] = throwId;

            if (throwId == known || throwId == 0)
                return;

            PlayerMoveState move = attacker.Move.State;
            Vector3 origin = move.Position + Vector3.up * PlayerCameraSystem.EyeHeight;
            Vector3 direction = MeleeGeometry.Aim(move.Yaw, move.Pitch);
            Vector3 centre = target + Vector3.up * (settings.Height * 0.5f);
            float offset = Vector3.Cross(direction, centre - origin).magnitude;
            events.Add(Invariant($"throw,{attacker.OwnerId},{throwId},{offset:F4}"));
        }

        private static bool Touches(in PlayerMoveState attacker, Vector3 target, MotorSettings settings)
        {
            Vector3 origin = attacker.Position + Vector3.up * PlayerCameraSystem.EyeHeight;
            Vector3 bottom = target + Vector3.up * settings.Radius;
            Vector3 top = target + Vector3.up * (settings.Height - settings.Radius);

            return MeleeGeometry.TrySweep(
                origin,
                MeleeGeometry.Aim(attacker.Yaw, attacker.Pitch),
                settings.MeleeRange,
                settings.MeleeRadius,
                bottom,
                top,
                settings.Radius,
                out float _);
        }

        private PlayerNetworkAdapter Other(PlayerNetworkAdapter adapter)
        {
            foreach (PlayerNetworkAdapter candidate in adapters)
            {
                if (candidate != adapter)
                    return candidate;
            }

            return null;
        }

        private void Write()
        {
            if (!IsEnabled)
                return;

            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, $"{role}-{System.Diagnostics.Process.GetCurrentProcess().Id}.csv");
            StringBuilder text = new StringBuilder();

            foreach (PositionSample sample in positions)
            {
                Vector3 at = sample.Position;
                text.AppendLine(Invariant($"pos,{sample.Owner},{sample.AtMs:F3},{at.x:F4},{at.y:F4},{at.z:F4}"));
            }

            foreach (string line in events)
                text.AppendLine(line);

            File.WriteAllText(path, text.ToString());
            Debug.Log($"[Lag] wrote {positions.Count} positions and {events.Count} events to {path}");
            directory = null;
        }

        private static RemoteInterpolationComponent Interpolation(PlayerNetworkAdapter adapter) =>
            adapter != null ? adapter.GetComponent<RemoteInterpolationComponent>() : null;

        // Destroyed, or its client left: the server keeps the object a moment with no owner.
        private static bool IsGone(PlayerNetworkAdapter adapter) => adapter == null || adapter.OwnerId < 0;

        private static double NowMs() => DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerMillisecond;

        private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

        private struct SwingTrack
        {
            public ushort AttackId;
            public bool Contact;
        }

        private readonly struct PositionSample
        {
            public readonly double AtMs;
            public readonly int Owner;
            public readonly Vector3 Position;

            public PositionSample(double atMs, int owner, Vector3 position)
            {
                AtMs = atMs;
                Owner = owner;
                Position = position;
            }
        }
    }
}
