using UnityEngine;
using DreamDuelArena.Gameplay.Player;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Connects one player to Fish-Net prediction. The owner consumes the input buffer once per network tick,
    /// every replicate (live tick or replay) runs MatchTickPipeline, and a reconcile restores the whole
    /// authoritative state. It is the only place the network drives the simulation; there is no Update.
    /// </summary>
    [RequireComponent(typeof(PlayerInputComponent))]
    [RequireComponent(typeof(PlayerMoveComponent))]
    [RequireComponent(typeof(PlayerActionComponent))]
    public sealed class PlayerNetworkAdapter : TickNetworkBehaviour
    {
        private const int HistorySize = 128;
        private const uint Epoch = 1;

        private readonly Vector3[] history = new Vector3[HistorySize];
        private readonly uint[] historyTicks = new uint[HistorySize];
        private PlayerInputComponent input;
        private PlayerMoveComponent move;
        private PlayerActionComponent action;
        private PlayerReplicateData lastTicked;
        private bool isInitialized;

        public SpikeMetrics Metrics { get; } = new SpikeMetrics();
        public bool Bot { get; set; }
        public PlayerMoveComponent Move => move;
        public int ReplicateCalls { get; private set; }
        public int TickedReplicates { get; private set; }
        public int ReconcileCalls { get; private set; }

        // Ticks of live simulation spent in each state: proves a run exercised the mechanic through the network.
        public int WallRunTicks { get; private set; }
        public int DashTicks { get; private set; }
        public int SlideTicks { get; private set; }
        public int BlockTicks { get; private set; }
        public int SwingTicks { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInputComponent>();
            move = GetComponent<PlayerMoveComponent>();
            action = GetComponent<PlayerActionComponent>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        public override void OnStartNetwork()
        {
            if (isInitialized)
                return;

            isInitialized = true;

            bool local = Owner.IsLocalClient;
            Bot = Bot || (local && SpikeLauncher.BotRequested);
            Debug.Log($"[Net] adapter started: owner={OwnerId} local={local} bot={Bot} server={IsServerStarted}");

            // Position comes from the spawn the server decided; the client never picks its own.
            move.Initialize(transform.position, transform.eulerAngles.y);
            action.Initialize(move.Settings);
            input.Initialize(new EntityId(OwnerId), local && !Bot);

            if (local && !Bot)
                input.RequestContext(InputContext.Gameplay);
        }

        public override void CreateReconcile() =>
            PerformReconcile(new PlayerReconcileData(move.State, action.State));

        protected override void TimeManager_OnTick() => PerformReplicate(BuildData());

        protected override void TimeManager_OnPostTick() => CreateReconcile();

        private PlayerReplicateData BuildData()
        {
            if (!IsOwner)
                return default;

            uint tick = TimeManager.LocalTick;

            if (Bot)
                return new PlayerReplicateData(PlayerBotInput.Build(tick, OwnerId));

            input.ApplyContext();

            return new PlayerReplicateData(input.Buffer.Consume(tick, Epoch));
        }

        [Replicate]
        private void PerformReplicate(
            PlayerReplicateData rd,
            ReplicateState state = ReplicateState.Invalid,
            Channel channel = Channel.Unreliable)
        {
            if (!IsServerStarted && !IsOwner)
                rd = PredictRemote(rd, state);

            ReplicateCalls++;

            if (state.ContainsTicked())
                TickedReplicates++;

            // Whatever the sender wrote, the simulation only sees a frame a real client could have produced.
            PlayerInputFrame frame = InputSanitizer.Sanitize(rd.ToFrame(Epoch));
            TickContext tick = new TickContext(rd.GetTick(), Epoch, (float)TimeManager.TickDelta);

            MatchTickPipeline.StepPlayer(move, action, MatchTickPipeline.ScaleLook(frame), tick);

            if (state.ContainsTicked())
                CountCoverage();

            if (IsOwner && !IsServerStarted && state.ContainsTicked())
            {
                uint slot = rd.GetTick() % HistorySize;
                history[slot] = move.State.Position;
                historyTicks[slot] = rd.GetTick();
            }
        }

        [Reconcile]
        private void PerformReconcile(PlayerReconcileData rd, Channel channel = Channel.Unreliable)
        {
            ReconcileCalls++;

            if (IsOwner && !IsServerStarted)
                RecordPredictionError(rd);

            PlayerSnapshot snapshot = rd.ToSnapshot();
            move.Restore(snapshot);
            action.Restore(snapshot);
        }

        /// <summary>
        /// A remote player's missing input is predicted as at most one tick of the last real input,
        /// without one-shot presses and look turns, so a wrong guess never repeats a jump or a swing.
        /// </summary>
        private PlayerReplicateData PredictRemote(PlayerReplicateData rd, ReplicateState state)
        {
            if (state.ContainsTicked())
            {
                lastTicked = rd;
                return rd;
            }

            if (!state.IsFuture())
                return rd;

            if (rd.GetTick() - lastTicked.GetTick() > 1)
                return default;

            PlayerReplicateData guess = lastTicked;
            guess.Pressed = 0;
            guess.LookX = 0f;
            guess.LookY = 0f;

            return guess;
        }

        private void CountCoverage()
        {
            if (move.State.IsWallRunning)
                WallRunTicks++;

            if (move.State.DashTicksLeft > 0)
                DashTicks++;

            if (move.State.SlideTicksLeft > 0)
                SlideTicks++;

            if (action.State.IsBlocking)
                BlockTicks++;

            if (action.State.AttackPhase != AttackPhase.None)
                SwingTicks++;
        }

        private void RecordPredictionError(PlayerReconcileData rd)
        {
            uint slot = rd.GetTick() % HistorySize;

            if (historyTicks[slot] == rd.GetTick())
                Metrics.Record(Vector3.Distance(history[slot], rd.Move.Position));
            else
                Metrics.RecordMissingHistory();
        }
    }
}
