using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Gameplay.Match;
using DreamDuelArena.Presentation;
using DreamDuelArena.Server;
using FishNet;
using FishNet.Component.Spawning;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Runs the match on the server and shows it to the clients. ServerCombatComponent calls Step at the end of
    /// its post-tick, after damage and pickups, so a death in a tick comes before a capture. A new round puts both
    /// players on their (swapped) spawns with full health and stock and resets the map. Clients only mirror the
    /// phase: they stop sending input while the match is frozen, and the server ignores input then anyway.
    /// </summary>
    public sealed class MatchNetworkComponent : MonoBehaviour
    {
        private const int NoOwner = -1;
        private const float PercentScale = 100f;

        [SerializeField] private MatchSettings settings = new MatchSettings();

        [Tooltip("Technical boundary of the map: leaving this box loses the round.")]
        [SerializeField] private Vector3 arenaCenter = new Vector3(0f, 10f, 0f);

        [SerializeField] private Vector3 arenaSize = new Vector3(60f, 40f, 60f);

        private readonly MatchState state = new MatchState();
        private readonly int[] ownerIds = { NoOwner, NoOwner };
        private NetworkManager manager;
        private MatchSystem system;
        private ServerLifecycleComponent lifecycle;
        private CapturePointComponent capturePoint;
        private PlayerSpawner spawner;
        private MatchHudComponent hud;
        private MatchStateBroadcast sent;
        private uint revision;
        private uint clientRevision;
        private MatchPhase clientPhase = MatchPhase.Waiting;

        /// <summary>
        /// False keeps free play: no rounds, no resets, nobody frozen. The movement prediction run uses it, because its
        /// bots rely on the spawn they got and must not be moved or have sides swapped.
        /// </summary>
        public bool IsMatchEnabled { get; set; } = true;

        /// <summary>The last match state a client received.</summary>
        public MatchStateBroadcast ClientState { get; private set; }

        /// <summary>Whether players may move and attack: the server's phase, or the last one a client heard.</summary>
        public bool CanAct
        {
            get
            {
                bool isServer = manager != null && manager.IsServerStarted;

                return MatchSystem.CanAct(isServer ? state.Phase : clientPhase);
            }
        }

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            lifecycle = GetComponent<ServerLifecycleComponent>();
            spawner = GetComponent<PlayerSpawner>();
            capturePoint = FindFirstObjectByType<CapturePointComponent>();
            hud = FindAnyObjectByType<MatchHudComponent>();

            if (manager != null)
                manager.ClientManager.RegisterBroadcast<MatchStateBroadcast>(OnMatchState);
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.ClientManager.UnregisterBroadcast<MatchStateBroadcast>(OnMatchState);
        }

        /// <summary>Server: one match tick; resets the round through combat when a new round starts.</summary>
        public void Step(IReadOnlyList<PlayerNetworkAdapter> adapters, ServerCombatComponent combat)
        {
            if (!IsMatchEnabled)
                return;

            if (system == null)
                system = new MatchSystem(settings, manager.TimeManager.TickRate);

            MatchEvent happened = Advance(adapters);

            if (happened == MatchEvent.RoundStarted)
                StartRound(adapters, combat);

            if (happened != MatchEvent.None)
                Report(happened);

            if (happened != MatchEvent.None || HasVisibleChange())
                Publish();
        }

        /// <summary>Server: brings a client that has just joined up to date.</summary>
        public void SendTo(NetworkConnection connection)
        {
            if (manager != null && manager.IsServerStarted)
                manager.ServerManager.Broadcast(connection, CreateMessage(revision));
        }

        private MatchEvent Advance(IReadOnlyList<PlayerNetworkAdapter> adapters)
        {
            ServerLifecycle match = lifecycle != null ? lifecycle.Lifecycle : null;

            if (match != null && match.State >= LifecycleState.Finished)
                return Forfeit(match.LoserId);

            if (state.Phase == MatchPhase.Waiting)
                return TryBegin(adapters, match);

            MatchContestant first = Contestant(adapters, 0);
            MatchContestant second = Contestant(adapters, 1);

            return system.Step(state, first, second);
        }

        private MatchEvent TryBegin(IReadOnlyList<PlayerNetworkAdapter> adapters, ServerLifecycle match)
        {
            bool isFull = match != null && match.State == LifecycleState.InMatch;

            if (!isFull || adapters.Count < MatchState.Slots)
                return MatchEvent.None;

            for (int slot = 0; slot < MatchState.Slots; slot++)
                ownerIds[slot] = adapters[slot].OwnerId;

            return system.Begin(state);
        }

        private MatchEvent Forfeit(int loserOwnerId)
        {
            int slot = SlotOf(loserOwnerId);

            if (slot == NoOwner || state.Phase == MatchPhase.Waiting)
                return MatchEvent.None;

            return system.Forfeit(state, slot);
        }

        private MatchContestant Contestant(IReadOnlyList<PlayerNetworkAdapter> adapters, int slot)
        {
            PlayerNetworkAdapter adapter = Find(adapters, ownerIds[slot]);

            // A player who left is judged by the lifecycle (a forfeit), not as a death in the round.
            if (adapter == null)
                return new MatchContestant(true, false, false);

            Vector3 feet = adapter.Move.State.Position;
            bool isOut = !new Bounds(arenaCenter, arenaSize).Contains(feet);
            bool isInZone = capturePoint != null && capturePoint.Contains(feet);

            return new MatchContestant(adapter.Combat.IsAlive, isOut, isInZone);
        }

        private void StartRound(IReadOnlyList<PlayerNetworkAdapter> adapters, ServerCombatComponent combat)
        {
            for (int slot = 0; slot < MatchState.Slots; slot++)
            {
                PlayerNetworkAdapter adapter = Find(adapters, ownerIds[slot]);
                Transform spawn = SpawnFor(slot);

                if (adapter != null && spawn != null)
                    adapter.ResetForRound(spawn.position, spawn.eulerAngles.y);
            }

            combat.ResetRound();
        }

        private Transform SpawnFor(int slot)
        {
            if (spawner == null || spawner.Spawns.Length < MatchState.Slots)
                return null;

            return spawner.Spawns[state.SpawnIndex(slot)];
        }

        private void Report(MatchEvent happened)
        {
            RoundResult last = state.LastResult;
            string winner = last.IsDraw ? "draw" : $"owner={ownerIds[last.WinnerSlot]}";

            switch (happened)
            {
                case MatchEvent.RoundStarted:
                    Debug.Log($"[Match] round {state.Round} countdown epoch={state.Epoch} {Score()}");
                    break;
                case MatchEvent.RoundEnded:
                    Debug.Log(
                        $"[Match] round {last.Round} over winner={winner} reason={last.Reason} {Score()} " +
                        $"draws={state.ConsecutiveDraws}");
                    break;
                case MatchEvent.MatchFinished:
                    FinishLifecycle();
                    break;
                default:
                    Debug.Log($"[Match] round {state.Round} {happened}");
                    break;
            }
        }

        private void FinishLifecycle()
        {
            int winner = ownerIds[state.MatchWinnerSlot];
            int loser = ownerIds[state.MatchWinnerSlot == 0 ? 1 : 0];
            Debug.Log($"[Match] finished winner=owner={winner} reason={state.LastResult.Reason} {Score()}");

            if (lifecycle != null)
                lifecycle.Lifecycle.Finish(FinishReason.Completed, loser);
        }

        // Wins of slot 0 and slot 1, then which owners hold those slots.
        private string Score() => $"score={state.Wins[0]}:{state.Wins[1]} owners={ownerIds[0]},{ownerIds[1]}";

        private bool HasVisibleChange()
        {
            MatchStateBroadcast now = CreateMessage(revision);
            bool isTimeChanged = now.SecondsLeft != sent.SecondsLeft;
            bool isCaptureChanged = now.FirstCapturePercent != sent.FirstCapturePercent
                || now.SecondCapturePercent != sent.SecondCapturePercent;

            return isTimeChanged || isCaptureChanged;
        }

        private void Publish()
        {
            revision++;
            sent = CreateMessage(revision);
            manager.ServerManager.Broadcast(sent);
        }

        private MatchStateBroadcast CreateMessage(uint number)
        {
            int tickRate = Mathf.Max(1, manager.TimeManager.TickRate);
            RoundResult last = state.LastResult;
            bool isMatchOver = state.Phase == MatchPhase.Finished;

            return new MatchStateBroadcast
            {
                Revision = number,
                Phase = (byte)state.Phase,
                Round = (ushort)state.Round,
                Epoch = state.Epoch,
                FirstOwnerId = ownerIds[0],
                SecondOwnerId = ownerIds[1],
                FirstWins = (byte)state.Wins[0],
                SecondWins = (byte)state.Wins[1],
                SecondsLeft = (ushort)Mathf.CeilToInt((float)state.TicksLeft / tickRate),
                FirstCapturePercent = CapturePercent(0),
                SecondCapturePercent = CapturePercent(1),
                LastWinnerOwnerId = last.Round > 0 && !last.IsDraw ? ownerIds[last.WinnerSlot] : NoOwner,
                LastReason = (byte)last.Reason,
                MatchWinnerOwnerId = isMatchOver ? ownerIds[state.MatchWinnerSlot] : NoOwner,
                ConsecutiveDraws = (ushort)state.ConsecutiveDraws,
            };
        }

        private byte CapturePercent(int slot)
        {
            if (system == null)
                return 0;

            float share = (float)state.CaptureProgress[slot] / system.CaptureTarget;

            return (byte)Mathf.Clamp(Mathf.FloorToInt(share * PercentScale), 0, (int)PercentScale);
        }

        private void OnMatchState(MatchStateBroadcast message, Channel channel)
        {
            if (message.Revision <= clientRevision)
                return;

            MatchPhase phase = (MatchPhase)message.Phase;
            bool isPhaseChanged = phase != clientPhase;
            clientRevision = message.Revision;
            clientPhase = phase;
            ClientState = message;

            if (hud != null)
                hud.Show(ToHud(message));

            if (isPhaseChanged)
            {
                Debug.Log(
                    $"[Net] match phase={phase} round={message.Round} score={message.FirstWins}:{message.SecondWins} " +
                    $"lastWinner={message.LastWinnerOwnerId} matchWinner={message.MatchWinnerOwnerId}");
            }

            // A headless client draws nothing, so the run log proves what the HUD would say.
            if (isPhaseChanged && hud != null)
                LogHud();
        }

        private void LogHud()
        {
            string banner = hud.IsBannerShown ? $"{hud.DisplayedBannerTitle} / {hud.DisplayedBannerDetail}" : "-";
            Debug.Log($"[Hud] score=\"{hud.DisplayedScore}\" phase=\"{hud.DisplayedPhase}\" banner=\"{banner}\"");
        }

        /// <summary>The message from the local player's side: its own wins and capture first.</summary>
        private MatchHudSnapshot ToHud(in MatchStateBroadcast message)
        {
            int local = manager.ClientManager.Connection.ClientId;
            bool isSecond = MatchHudSystem.LocalSlot(message.FirstOwnerId, message.SecondOwnerId, local) == 1;
            MatchPhase phase = (MatchPhase)message.Phase;
            RoundEndReason reason = (RoundEndReason)message.LastReason;
            bool isRoundDecided = message.Round > 0 && reason != RoundEndReason.None;

            return new MatchHudSnapshot(
                phase,
                message.Round,
                isSecond ? message.SecondWins : message.FirstWins,
                isSecond ? message.FirstWins : message.SecondWins,
                message.SecondsLeft,
                isSecond ? message.SecondCapturePercent : message.FirstCapturePercent,
                isSecond ? message.FirstCapturePercent : message.SecondCapturePercent,
                MatchHudSystem.Outcome(isRoundDecided, message.LastWinnerOwnerId, local),
                reason,
                MatchHudSystem.Outcome(phase == MatchPhase.Finished, message.MatchWinnerOwnerId, local));
        }

        private int SlotOf(int ownerId)
        {
            for (int slot = 0; slot < MatchState.Slots; slot++)
            {
                if (ownerIds[slot] == ownerId && ownerId != NoOwner)
                    return slot;
            }

            return NoOwner;
        }

        private static PlayerNetworkAdapter Find(IReadOnlyList<PlayerNetworkAdapter> adapters, int ownerId)
        {
            for (int i = 0; i < adapters.Count; i++)
            {
                if (adapters[i].OwnerId == ownerId)
                    return adapters[i];
            }

            return null;
        }
    }
}
