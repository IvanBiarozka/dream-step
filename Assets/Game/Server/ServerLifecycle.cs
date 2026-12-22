using System;
using System.Collections.Generic;

namespace DreamDuelArena.Server
{
    public enum LifecycleState : byte
    {
        Idle = 0,
        WaitingPlayers = 1,
        InMatch = 2,
        Finished = 3,
        Exited = 4,
    }

    public enum FinishReason : byte
    {
        None = 0,
        Completed = 1,
        Disconnect = 2,
        TechnicalLoss = 3,
    }

    /// <summary>
    /// One server process serves one match and its rematches: Idle, WaitingPlayers, InMatch, Finished, Exited.
    /// It has no engine dependencies; the Fish-Net glue feeds it connections, timeouts and the passing of time.
    /// </summary>
    public sealed class ServerLifecycle
    {
        public const int PlayersPerMatch = 2;
        // The results screen: the players may ask for a rematch until the process gives up on them.
        public const float FinishedLingerSeconds = 30f;
        public const int NoPlayer = -1;

        private readonly List<int> players = new List<int>(PlayersPerMatch);
        private float lingerLeft;

        public event Action<LifecycleState> StateChanged;

        public LifecycleState State { get; private set; }
        public FinishReason Reason { get; private set; }
        public int LoserId { get; private set; } = NoPlayer;
        public int PlayerCount => players.Count;
        public bool AcceptsPlayers => State == LifecycleState.WaitingPlayers && players.Count < PlayersPerMatch;

        public void Open()
        {
            if (State == LifecycleState.Idle)
                SetState(LifecycleState.WaitingPlayers);
        }

        /// <summary>Admits a player; asking again for an admitted player is safe and changes nothing.</summary>
        public bool TryAdmit(int playerId)
        {
            if (players.Contains(playerId))
                return true;

            if (!AcceptsPlayers)
                return false;

            players.Add(playerId);

            if (players.Count == PlayersPerMatch)
                SetState(LifecycleState.InMatch);

            return true;
        }

        public bool Contains(int playerId) => players.Contains(playerId);

        public void Remove(int playerId)
        {
            if (!players.Remove(playerId))
                return;

            if (State == LifecycleState.InMatch)
                Finish(FinishReason.Disconnect, playerId);
        }

        /// <summary>A silent client loses the running match; before it the caller just drops the client.</summary>
        public void ReportTimeout(int playerId)
        {
            if (State == LifecycleState.InMatch && players.Contains(playerId))
                Finish(FinishReason.TechnicalLoss, playerId);
        }

        public void Finish(FinishReason reason, int loserId)
        {
            if (State != LifecycleState.InMatch)
                return;

            Reason = reason;
            LoserId = loserId;
            lingerLeft = FinishedLingerSeconds;
            SetState(LifecycleState.Finished);
        }

        /// <summary>Both players agreed to play again: the finished match turns back into a running one.</summary>
        public bool TryRematch()
        {
            if (State != LifecycleState.Finished || players.Count < PlayersPerMatch)
                return false;

            Reason = FinishReason.None;
            LoserId = NoPlayer;
            SetState(LifecycleState.InMatch);

            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (State != LifecycleState.Finished)
                return;

            lingerLeft -= deltaSeconds;

            if (lingerLeft <= 0f)
                SetState(LifecycleState.Exited);
        }

        private void SetState(LifecycleState value)
        {
            State = value;
            StateChanged?.Invoke(value);
        }
    }
}
