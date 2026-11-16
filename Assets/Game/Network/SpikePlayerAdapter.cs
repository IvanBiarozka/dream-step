using UnityEngine;
using DreamDuelArena.Gameplay.Player;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Network
{
    public struct SpikeReplicateData : IReplicateData
    {
        public float MoveX;
        public float MoveY;
        public float YawDelta;
        public byte Pressed;
        private uint tick;

        public SpikeReplicateData(float moveX, float moveY, float yawDelta, InputButtons pressed)
        {
            MoveX = moveX;
            MoveY = moveY;
            YawDelta = yawDelta;
            Pressed = (byte)pressed;
            tick = 0;
        }

        public SpikeCommand ToCommand()
        {
            bool jump = (Pressed & (byte)InputButtons.Jump) != 0;
            bool dash = (Pressed & (byte)InputButtons.Dash) != 0;
            return new SpikeCommand(MoveX, MoveY, YawDelta, jump, dash);
        }

        public void Dispose()
        {
        }

        public uint GetTick() => tick;

        public void SetTick(uint value) => tick = value;
    }

    public struct SpikeReconcileData : IReconcileData
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Yaw;
        public ushort DashTicksLeft;
        public ushort DashCooldownTicks;
        private uint tick;

        public SpikeReconcileData(in SpikeState s)
        {
            Position = s.Position;
            Velocity = s.Velocity;
            Yaw = s.Yaw;
            DashTicksLeft = s.DashTicksLeft;
            DashCooldownTicks = s.DashCooldownTicks;
            tick = 0;
        }

        public SpikeState ToState() => new SpikeState
        {
            Position = Position,
            Velocity = Velocity,
            Yaw = Yaw,
            DashTicksLeft = DashTicksLeft,
            DashCooldownTicks = DashCooldownTicks,
        };

        public void Dispose()
        {
        }

        public uint GetTick() => tick;

        public void SetTick(uint value) => tick = value;
    }

    /// <summary>
    /// Draft T07a adapter: drives the capsule from PlayerInputFrame through Fish-Net replicate/reconcile.
    /// The owner consumes the T03 InputBuffer once per network tick; a bot mode feeds scripted input for
    /// unattended runs.
    /// </summary>
    [RequireComponent(typeof(PlayerInputComponent))]
    public sealed class SpikePlayerAdapter : TickNetworkBehaviour
    {
        private const int HistorySize = 128;
        private const uint Epoch = 1;
        private const float BotPhasePerTick = 0.02f;
        private const float BotYawDelta = 0.5f;
        private const uint BotJumpPeriodTicks = 120;
        private const uint BotJumpTickOffset = 30;
        private const uint BotDashPeriodTicks = 200;
        private const uint BotDashTickOffset = 100;

        private readonly SpikeState[] history = new SpikeState[HistorySize];
        private readonly uint[] historyTicks = new uint[HistorySize];
        private PlayerInputComponent input;
        private SpikeState current;
        private SpikeReplicateData lastTicked;
        private bool isInitialized;

        public SpikeMetrics Metrics { get; } = new SpikeMetrics();
        public bool Bot { get; set; }
        public SpikeState Current => current;
        public int ReplicateCalls { get; private set; }
        public int TickedReplicates { get; private set; }
        public int ReconcileCalls { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInputComponent>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        public override void OnStartNetwork()
        {
            if (isInitialized)
                return;

            isInitialized = true;

            bool local = Owner.IsLocalClient;
            Bot = Bot || (local && SpikeLauncher.BotRequested);
            Debug.Log($"[Spike] adapter started: owner={OwnerId} local={local} bot={Bot} server={IsServerStarted}");

            input.Initialize(new EntityId(OwnerId), local && !Bot);

            if (local && !Bot)
                input.RequestContext(InputContext.Gameplay);
        }

        public override void CreateReconcile() => PerformReconcile(new SpikeReconcileData(current));

        protected override void TimeManager_OnTick() => PerformReplicate(BuildData());

        protected override void TimeManager_OnPostTick() => CreateReconcile();

        private SpikeReplicateData BuildData()
        {
            if (!IsOwner)
                return default;

            uint tick = TimeManager.LocalTick;

            if (Bot)
                return BuildBotData(tick);

            input.ApplyContext();
            PlayerInputFrame frame = input.Buffer.Consume(tick, Epoch);
            return new SpikeReplicateData(frame.MoveX, frame.MoveY, frame.LookDeltaX, frame.Pressed);
        }

        // Circle strafe with a periodic jump and dash: exercises position, velocity and both timers.
        private static SpikeReplicateData BuildBotData(uint tick)
        {
            float phase = tick * BotPhasePerTick;
            InputButtons pressed = InputButtons.None;

            if (tick % BotJumpPeriodTicks == BotJumpTickOffset)
                pressed |= InputButtons.Jump;

            if (tick % BotDashPeriodTicks == BotDashTickOffset)
                pressed |= InputButtons.Dash;

            return new SpikeReplicateData(Mathf.Sin(phase), Mathf.Cos(phase), BotYawDelta, pressed);
        }

        [Replicate]
        private void PerformReplicate(
            SpikeReplicateData rd,
            ReplicateState state = ReplicateState.Invalid,
            Channel channel = Channel.Unreliable)
        {
            if (!IsServerStarted && !IsOwner)
            {
                if (state.ContainsTicked())
                {
                    lastTicked = rd;
                }
                else if (state.IsFuture())
                {
                    // Predict at most one tick of the remote player's input; never repeat one-shot presses.
                    if (rd.GetTick() - lastTicked.GetTick() > 1)
                    {
                        rd = default;
                    }
                    else
                    {
                        rd = lastTicked;
                        rd.Pressed = 0;
                    }
                }
            }

            ReplicateCalls++;

            if (state.ContainsTicked())
                TickedReplicates++;

            SpikeMotor.Step(ref current, rd.ToCommand(), (float)TimeManager.TickDelta);
            ApplyCurrentToTransform();

            if (IsOwner && !IsServerStarted && state.ContainsTicked())
            {
                uint slot = rd.GetTick() % HistorySize;
                history[slot] = current;
                historyTicks[slot] = rd.GetTick();
            }
        }

        [Reconcile]
        private void PerformReconcile(SpikeReconcileData rd, Channel channel = Channel.Unreliable)
        {
            ReconcileCalls++;

            if (IsOwner && !IsServerStarted)
                RecordPredictionError(rd);

            current = rd.ToState();
            ApplyCurrentToTransform();
        }

        private void RecordPredictionError(SpikeReconcileData rd)
        {
            uint slot = rd.GetTick() % HistorySize;

            if (historyTicks[slot] == rd.GetTick())
                Metrics.Record(Vector3.Distance(history[slot].Position, rd.Position));
            else
                Metrics.RecordMissingHistory();
        }

        private void ApplyCurrentToTransform() =>
            transform.SetPositionAndRotation(current.Position, Quaternion.Euler(0f, current.Yaw, 0f));
    }
}
