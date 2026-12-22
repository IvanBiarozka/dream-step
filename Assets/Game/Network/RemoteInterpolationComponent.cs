using System;
using UnityEngine;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using FishNet.Managing.Timing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// On a client, draws the other player from the server's snapshots a few ticks in the past instead of from
    /// the local guess, which jumps with every correction. It moves only the body child, after the ticks of the
    /// frame (Fish-Net's late frame callback, no Update of its own); the motor state is never touched.
    /// </summary>
    [RequireComponent(typeof(PlayerMoveComponent))]
    public sealed class RemoteInterpolationComponent : MonoBehaviour
    {
        [Tooltip("How many ticks behind the newest server snapshot the remote player is drawn.")]
        [SerializeField] private float delayTicks = 3f;

        [Tooltip("How many ticks past the newest snapshot the body may be extrapolated before it holds still.")]
        [SerializeField] private float maxExtrapolationTicks = 2f;

        private SnapshotInterpolation buffer;
        private PlayerMoveComponent move;
        private Transform body;
        private Vector3 bodyOffset;
        private TimeManager time;

        public bool IsActive => time != null;
        public Vector3 DisplayedPosition { get; private set; }

        /// <summary>Wall clock (UTC, ms) of the last drawn pose; the lag probe compares processes by it.</summary>
        public double DisplayedAtMs { get; private set; }
        public double RenderTick => buffer != null ? buffer.RenderTick : 0d;

        private void OnDestroy() => Deactivate();

        /// <summary>Starts drawing this player from snapshots; called for the other player on a client.</summary>
        public void Activate(TimeManager timeManager)
        {
            move = GetComponent<PlayerMoveComponent>();
            body = move.Body;

            if (body == null || time != null)
                return;

            buffer = new SnapshotInterpolation(delayTicks, maxExtrapolationTicks);
            bodyOffset = body.localPosition;
            time = timeManager;
            time.OnLateUpdate += OnLateFrame;
        }

        /// <summary>A server state of this player at a tick (from its reconcile).</summary>
        public void Push(uint tick, in PlayerMoveState state)
        {
            if (buffer != null)
                buffer.Add(new RemoteSnapshot(tick, state.Position, state.Yaw));
        }

        private void Deactivate()
        {
            if (time != null)
                time.OnLateUpdate -= OnLateFrame;

            time = null;
        }

        private void OnLateFrame()
        {
            if (!buffer.TrySample(Time.deltaTime, time.TickRate, out Vector3 position, out float yaw))
                return;

            DisplayedPosition = position;
            DisplayedAtMs = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerMillisecond;
            RemoteVisualSystem.Apply(body, bodyOffset, position, yaw);
        }
    }
}
