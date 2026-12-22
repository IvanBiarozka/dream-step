using UnityEngine;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Pickups;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using DreamDuelArena.Server;
using FishNet.Object;
using FishNet.Object.Prediction;
using FishNet.Object.Synchronizing;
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
    [RequireComponent(typeof(PlayerCombatComponent))]
    public sealed class PlayerNetworkAdapter : TickNetworkBehaviour
    {
        private const int HistorySize = 128;
        private const uint Epoch = 1;

        private readonly Vector3[] history = new Vector3[HistorySize];
        private readonly uint[] historyTicks = new uint[HistorySize];

        // Health the server published, as damage taken so that the default (0) means unhurt on a fresh client.
        private readonly SyncVar<int> damageTaken = new SyncVar<int>();
        private readonly ClientWatchdog watchdog = new ClientWatchdog();
        private PlayerInputComponent input;
        private PlayerMoveComponent move;
        private PlayerActionComponent action;
        private PlayerCombatComponent combat;
        private ServerCombatComponent serverCombat;
        private ClientProjectileComponent projectileView;
        private MatchNetworkComponent match;
        private ActionHudComponent actionHud;
        private RemoteInterpolationComponent interpolation;
        private OpponentViewComponent opponentView;
        private NetworkMetricsComponent networkMetrics;
        private ConnectionState connectionState;
        private ServerLifecycleComponent lifecycle;
        private PlayerReplicateData lastTicked;
        private bool isInitialized;
        private bool isTimeoutReported;

        public SpikeMetrics Metrics { get; } = new SpikeMetrics();
        public bool Bot { get; set; }
        public PlayerMoveComponent Move => move;
        public PlayerActionComponent Action => action;
        public PlayerCombatComponent Combat => combat;
        /// <summary>Server: the tick at which this player's client last drew its opponent (0 if never).</summary>
        public double ViewTick { get; private set; }

        public int ReplicateCalls { get; private set; }
        public int TickedReplicates { get; private set; }
        public int ReconcileCalls { get; private set; }

        // Server side: input the validator refused and ticks played as neutral because the client went silent.
        public int RejectedInputs => connectionState.RejectedTotal;
        public InputRejection LastRejection => connectionState.LastRejection;
        public int SilentTicksPlayedNeutral { get; private set; }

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
            combat = GetComponent<PlayerCombatComponent>();
            interpolation = GetComponent<RemoteInterpolationComponent>();
            damageTaken.OnChange += OnDamageTakenChanged;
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
            combat.Initialize(OwnerId, move.Settings);

            if (IsClientStarted)
            {
                BindHud(local);
                projectileView = NetworkManager.GetComponent<ClientProjectileComponent>();
            }

            // The other player is drawn from server snapshots; a host already has the true state of everyone.
            if (IsClientStarted)
                opponentView = NetworkManager.GetComponent<OpponentViewComponent>();

            if (local && !IsServerStarted)
                networkMetrics = NetworkManager.GetComponent<NetworkMetricsComponent>();

            if (IsClientStarted && !local && !IsServerStarted && interpolation != null)
            {
                interpolation.Activate(TimeManager);

                if (opponentView != null)
                    opponentView.Watch(interpolation);
            }

            match = NetworkManager.GetComponent<MatchNetworkComponent>();
            LagProbeComponent probe = NetworkManager.GetComponent<LagProbeComponent>();

            if (probe != null)
                probe.Register(this);

            if (IsServerStarted)
                lifecycle = NetworkManager.GetComponent<ServerLifecycleComponent>();

            if (local && !Bot)
                input.RequestContext(InputContext.Gameplay);
        }

        /// <summary>
        /// The local player feeds its own bars, camera and control; on a client the other player feeds the
        /// opponent bar.
        /// </summary>
        private void BindHud(bool local)
        {
            HealthHudComponent[] bars = FindObjectsByType<HealthHudComponent>();

            foreach (HealthHudComponent bar in bars)
            {
                if (bar.IsOpponent != local)
                    bar.Bind(combat);
            }

            if (!local)
                return;

            actionHud = FindAnyObjectByType<ActionHudComponent>();
            ShowActions();
            ClientCameraComponent view = NetworkManager.GetComponent<ClientCameraComponent>();

            if (view != null)
                view.Follow(move);

            ClientControlComponent control = NetworkManager.GetComponent<ClientControlComponent>();

            if (control != null && !Bot)
                control.Control(input);
        }

        public override void OnStartServer()
        {
            serverCombat = NetworkManager.GetComponent<ServerCombatComponent>();

            if (serverCombat != null)
                serverCombat.Register(this);

            PickupSyncComponent pickups = NetworkManager.GetComponent<PickupSyncComponent>();

            if (pickups != null)
                pickups.SendTo(Owner);

            if (match != null)
                match.SendTo(Owner);
        }

        /// <summary>
        /// Server only: a new round puts the player on its spawn with full health, stock and dash; the reconcile
        /// carries the new state to the owner and the health goes out through the SyncVar.
        /// </summary>
        public void ResetForRound(Vector3 position, float yaw)
        {
            move.Teleport(position, yaw);
            action.Initialize(move.Settings);
            combat.Initialize(OwnerId, move.Settings);
            PublishHealth();
        }

        public override void OnStopServer()
        {
            if (serverCombat != null)
                serverCombat.Unregister(this);
        }

        /// <summary>Server only: sends the current health to the clients.</summary>
        public void PublishHealth() => damageTaken.Value = combat.MaxHealth - combat.Health;

        public PickupTaker ToPickupTaker() =>
            new PickupTaker(
                OwnerId,
                move.State.Position,
                combat.IsAlive,
                combat.Health,
                combat.MaxHealth,
                action.State.Shurikens,
                move.Settings.ShurikenMaxCount);

        /// <summary>Server only: tells the clients a shuriken of this player started at the given tick.</summary>
        public void PublishProjectileSpawned(in ProjectileState projectile, uint tick) =>
            ObserveProjectileSpawned(projectile.ThrowId, projectile.Position, projectile.Direction, tick);

        /// <summary>Server only: tells the clients a shuriken of this player vanished.</summary>
        public void PublishProjectileEnded(in ProjectileEnd end) => ObserveProjectileEnded(end.ThrowId);

        public override void CreateReconcile() =>
            PerformReconcile(new PlayerReconcileData(move.State, action.State));

        protected override void TimeManager_OnTick() => PerformReplicate(BuildData());

        protected override void TimeManager_OnPostTick() => CreateReconcile();

        private PlayerReplicateData BuildData()
        {
            if (!IsOwner)
                return default;

            // During a countdown or a round result nobody moves; the server ignores such input anyway.
            if (!CanAct)
                return default;

            // A dead player stands still; the server plays neutral input for it too.
            if (!Bot && !combat.IsAlive)
                return default;

            PlayerReplicateData data = new PlayerReplicateData(CollectInput(TimeManager.LocalTick));

            if (opponentView != null)
                data.SetView(opponentView.ViewTick);

            return data;
        }

        private PlayerInputFrame CollectInput(uint tick)
        {
            if (Bot)
                return PlayerBotInput.Build(tick, OwnerId, move.State.Position, move.State.Yaw);

            input.ApplyContext();

            return input.Buffer.Consume(tick, Epoch);
        }

        [Replicate]
        private void PerformReplicate(
            PlayerReplicateData rd,
            ReplicateState state = ReplicateState.Invalid,
            Channel channel = Channel.Unreliable)
        {
            if (IsServerStarted)
            {
                // Only what the client really sent says what it saw; a made-up tick keeps the last view.
                if (state.IsTickedCreated())
                    ViewTick = rd.View;

                rd = FreezeOutsideRound(GuardServerInput(rd, state));
            }
            else if (!IsOwner)
                rd = PredictRemote(rd, state);

            ReplicateCalls++;

            if (state.ContainsTicked())
                TickedReplicates++;

            // Whatever the sender wrote, the simulation only sees a frame a real client could have produced.
            PlayerInputFrame frame = InputSanitizer.Sanitize(rd.ToFrame(Epoch));
            TickContext tick = new TickContext(rd.GetTick(), Epoch, (float)TimeManager.TickDelta);

            ushort throwBefore = action.State.ThrowId;
            MatchTickPipeline.StepPlayer(move, action, MatchTickPipeline.ScaleLook(frame), tick);

            if (action.State.ThrowId != throwBefore)
                PreviewThrow(state);

            // A replay would show the past for a moment; the live tick shows the newest predicted state.
            if (state.ContainsTicked() && !state.ContainsReplayed())
                ShowActions();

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

            if (!IsOwner && interpolation != null && interpolation.IsActive)
                interpolation.Push(rd.GetTick(), rd.Move);

            PlayerSnapshot snapshot = rd.ToSnapshot();
            move.Restore(snapshot);
            action.Restore(snapshot);
        }

        /// <summary>
        /// The server's view of one client: a frame no honest client could send is replaced by neutral input,
        /// a client that keeps doing it is disconnected, and a silent client first loses its held buttons,
        /// then the match is told about the timeout.
        /// </summary>
        private PlayerReplicateData GuardServerInput(PlayerReplicateData rd, ReplicateState state)
        {
            // Ticked alone is data Fish-Net made up for a missing tick; Created means the client really sent it.
            bool received = state.IsTickedCreated();

            if (!combat.IsAlive)
                return Dead(rd);

            WatchdogState dog = watchdog.Observe(received || IsHeard());

            if (dog == WatchdogState.TimedOut && !isTimeoutReported)
                ReportTimeout();

            // A client back from a pause resumes with old ticks; its tick lead is measured anew.
            if (dog != WatchdogState.Active)
                connectionState.HasBaseline = false;

            if (!received)
                return dog == WatchdogState.Active ? rd : Neutral(rd);

            PlayerInputFrame frame = rd.ToFrame(Epoch);

            if (InputValidator.TryAccept(frame, TimeManager.Tick, Epoch, ref connectionState))
                return rd;

            WarnAboutRejection(frame, state);

            if (connectionState.ShouldDisconnect)
            {
                Debug.LogWarning($"[Server] owner {OwnerId} disconnected: input kept being rejected");
                Owner.Disconnect(true);
            }

            return Neutral(rd);
        }

        private bool CanAct => match == null || match.CanAct;

        private void ShowActions()
        {
            if (actionHud == null)
                return;

            string before = actionHud.DisplayedAmmo;
            actionHud.Show(ActionHudSystem.Create(move.State, action.State, move.Settings));

            // The text is rewritten only when the stock changes; a headless client logs what the HUD would say.
            if (!ReferenceEquals(before, actionHud.DisplayedAmmo))
            {
                Debug.Log(
                    $"[Hud] owner={OwnerId} tick={TimeManager.LocalTick} throw={action.State.ThrowId} " +
                    $"\"{actionHud.DisplayedAmmo}\" \"{actionHud.DisplayedDash}\"");
            }
        }

        private PlayerReplicateData FreezeOutsideRound(PlayerReplicateData rd) => CanAct ? rd : Dead(rd);

        // Fish-Net sends no idle input, so a standing client is known to be alive only by its heartbeat.
        private bool IsHeard() =>
            lifecycle == null || lifecycle.TicksSinceHeard(OwnerId) <= ClientWatchdog.HeartbeatGraceTicks;

        private PlayerReplicateData Neutral(PlayerReplicateData rd)
        {
            SilentTicksPlayedNeutral++;
            return Dead(rd);
        }

        private static PlayerReplicateData Dead(PlayerReplicateData rd)
        {
            PlayerReplicateData neutral = default;
            neutral.SetTick(rd.GetTick());
            return neutral;
        }

        /// <summary>
        /// The owner shows its own throw at once. Only a live tick does it: a replay of the same tick restores the
        /// stock from the snapshot and throws again, but must not show a second shuriken.
        /// </summary>
        private void PreviewThrow(ReplicateState state)
        {
            bool isLive = state.ContainsTicked() && !state.ContainsReplayed();

            if (!IsOwner || IsServerStarted || !isLive || projectileView == null)
                return;

            Vector3 origin = move.State.Position + Vector3.up * PlayerCameraSystem.EyeHeight;
            Vector3 direction = MeleeGeometry.Aim(move.State.Yaw, move.State.Pitch);
            projectileView.ShowPreview(OwnerId, action.State.ThrowId, origin, direction, move.Settings);
        }

        [ObserversRpc]
        private void ObserveProjectileSpawned(ushort throwId, Vector3 origin, Vector3 direction, uint tick)
        {
            if (projectileView != null)
                projectileView.ShowConfirmed(OwnerId, throwId, origin, direction, tick, move.Settings);
        }

        [ObserversRpc]
        private void ObserveProjectileEnded(ushort throwId)
        {
            if (projectileView != null)
                projectileView.Hide(OwnerId, throwId);
        }

        private void OnDamageTakenChanged(int previous, int next, bool asServer)
        {
            if (asServer)
                return;

            combat.SetHealth(combat.MaxHealth - next);
            Debug.Log($"[Net] health owner={OwnerId} now={combat.Health}");
        }

        private void ReportTimeout()
        {
            isTimeoutReported = true;
            Debug.LogWarning($"[Server] owner {OwnerId} sent no input for {watchdog.SilentTicks} ticks");

            if (lifecycle != null)
                lifecycle.ReportTimeout(Owner);
        }

        private void WarnAboutRejection(in PlayerInputFrame frame, ReplicateState state)
        {
            if (connectionState.RejectedTotal > 8 && connectionState.ConsecutiveRejects != 1)
                return;

            Debug.LogWarning(
                $"[Server] owner {OwnerId} input rejected: {connectionState.LastRejection} " +
                $"frameTick={frame.Tick} lastAccepted={connectionState.LastSequence} serverTick={TimeManager.Tick} " +
                $"state={state}");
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

            if (networkMetrics != null)
                networkMetrics.RecordReconcile(rd.GetTick());

            if (historyTicks[slot] != rd.GetTick())
            {
                Metrics.RecordMissingHistory();
                return;
            }

            float correction = Vector3.Distance(history[slot], rd.Move.Position);
            Metrics.Record(correction);

            if (networkMetrics != null)
                networkMetrics.RecordCorrection(correction);
        }
    }
}
