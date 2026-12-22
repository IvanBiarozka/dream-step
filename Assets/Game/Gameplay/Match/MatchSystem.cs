using UnityEngine;

namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>
    /// The rules of a match, one server tick at a time: countdown, regular time, overtime with the capture point,
    /// the round result and the match result. Losses are checked before the capture, so damage and death come
    /// first in a tick (GDD). A round ends once: later ticks of the same round cannot end it again.
    /// </summary>
    public sealed class MatchSystem
    {
        private const int CaptureGainPerTick = 2;
        private const int CaptureLossPerTick = 1; // one second of progress lost for every two seconds away

        private readonly MatchSettings settings;
        private readonly int countdownTicks;
        private readonly int roundTicks;
        private readonly int overtimeTicks;
        private readonly int roundOverTicks;
        private readonly int captureTarget;

        public MatchSystem(MatchSettings settings, int ticksPerSecond)
        {
            this.settings = settings;
            countdownTicks = ToTicks(settings.CountdownSeconds, ticksPerSecond);
            roundTicks = Mathf.Max(1, ToTicks(settings.RoundSeconds, ticksPerSecond));
            overtimeTicks = Mathf.Max(1, ToTicks(settings.OvertimeSeconds, ticksPerSecond));
            roundOverTicks = ToTicks(settings.RoundOverSeconds, ticksPerSecond);
            captureTarget = Mathf.Max(1, ToTicks(settings.CaptureSeconds, ticksPerSecond)) * CaptureGainPerTick;
        }

        /// <summary>Capture progress needed to win, in the half-tick units of MatchState.CaptureProgress.</summary>
        public int CaptureTarget => captureTarget;

        /// <summary>Both players are in: the first round starts with its countdown.</summary>
        public MatchEvent Begin(MatchState state)
        {
            if (state.Phase != MatchPhase.Waiting)
                return MatchEvent.None;

            StartRound(state);

            return MatchEvent.RoundStarted;
        }

        /// <summary>Players may move and attack only while a round is running.</summary>
        public static bool CanAct(MatchPhase phase) =>
            phase == MatchPhase.Waiting || phase == MatchPhase.Regular || phase == MatchPhase.Overtime;

        public MatchEvent Step(MatchState state, in MatchContestant first, in MatchContestant second)
        {
            switch (state.Phase)
            {
                case MatchPhase.Countdown:
                    return StepCountdown(state);
                case MatchPhase.Regular:
                    return StepRegular(state, first, second);
                case MatchPhase.Overtime:
                    return StepOvertime(state, first, second);
                case MatchPhase.RoundOver:
                    return StepRoundOver(state);
                default:
                    return MatchEvent.None;
            }
        }

        /// <summary>A player who left or went silent loses the whole match at once (technical defeat).</summary>
        public MatchEvent Forfeit(MatchState state, int loserSlot)
        {
            if (state.Phase == MatchPhase.Finished)
                return MatchEvent.None;

            int winner = Other(loserSlot);
            state.LastResult = new RoundResult(state.Round, winner, RoundEndReason.Forfeit);
            state.MatchWinnerSlot = winner;
            state.Phase = MatchPhase.Finished;

            return MatchEvent.MatchFinished;
        }

        /// <summary>
        /// A finished match starts again once both players asked for it; the first vote only waits for the other.
        /// The caller checks that both players are still there.
        /// </summary>
        public MatchEvent VoteRematch(MatchState state, int slot)
        {
            if (state.Phase != MatchPhase.Finished || state.RematchVotes[slot])
                return MatchEvent.None;

            state.RematchVotes[slot] = true;

            if (!state.RematchVotes[Other(slot)])
                return MatchEvent.RematchVoted;

            state.ResetForRematch();
            StartRound(state);

            return MatchEvent.RoundStarted;
        }

        /// <summary>The opponent left the results screen: a waiting vote can no longer be answered.</summary>
        public static void ClearRematchVotes(MatchState state)
        {
            for (int slot = 0; slot < MatchState.Slots; slot++)
                state.RematchVotes[slot] = false;
        }

        private MatchEvent StepCountdown(MatchState state)
        {
            state.TicksLeft--;

            if (state.TicksLeft > 0)
                return MatchEvent.None;

            state.Phase = MatchPhase.Regular;
            state.TicksLeft = roundTicks;

            return MatchEvent.RoundLive;
        }

        private MatchEvent StepRegular(MatchState state, in MatchContestant first, in MatchContestant second)
        {
            if (TryEndByLoss(state, first, second))
                return MatchEvent.RoundEnded;

            state.TicksLeft--;

            if (state.TicksLeft > 0)
                return MatchEvent.None;

            state.Phase = MatchPhase.Overtime;
            state.TicksLeft = overtimeTicks;
            state.CaptureProgress[0] = 0;
            state.CaptureProgress[1] = 0;

            return MatchEvent.OvertimeStarted;
        }

        private MatchEvent StepOvertime(MatchState state, in MatchContestant first, in MatchContestant second)
        {
            if (TryEndByLoss(state, first, second))
                return MatchEvent.RoundEnded;

            int captured = StepCapture(state, first.IsInZone, second.IsInZone);

            if (captured != RoundResult.NoWinner)
            {
                EndRound(state, captured, RoundEndReason.Capture);
                return MatchEvent.RoundEnded;
            }

            state.TicksLeft--;

            if (state.TicksLeft > 0)
                return MatchEvent.None;

            EndRound(state, RoundResult.NoWinner, RoundEndReason.OvertimeExpired);

            return MatchEvent.RoundEnded;
        }

        private MatchEvent StepRoundOver(MatchState state)
        {
            state.TicksLeft--;

            if (state.TicksLeft > 0)
                return MatchEvent.None;

            int leader = Leader(state);

            if (leader != RoundResult.NoWinner)
            {
                state.MatchWinnerSlot = leader;
                state.Phase = MatchPhase.Finished;
                return MatchEvent.MatchFinished;
            }

            StartRound(state);

            return MatchEvent.RoundStarted;
        }

        /// <summary>Death and the technical boundary; both out in one tick is a draw.</summary>
        private bool TryEndByLoss(MatchState state, in MatchContestant first, in MatchContestant second)
        {
            if (!first.HasLost && !second.HasLost)
                return false;

            if (first.HasLost && second.HasLost)
            {
                EndRound(state, RoundResult.NoWinner, RoundEndReason.BothEliminated);
                return true;
            }

            MatchContestant loser = first.HasLost ? first : second;
            int winner = first.HasLost ? 1 : 0;
            RoundEndReason reason = loser.IsAlive ? RoundEndReason.OutOfBounds : RoundEndReason.Elimination;
            EndRound(state, winner, reason);

            return true;
        }

        /// <summary>Alone on the point gains, both freeze, away loses half as fast; returns the capturer.</summary>
        private int StepCapture(MatchState state, bool isFirstIn, bool isSecondIn)
        {
            if (isFirstIn && isSecondIn)
                return RoundResult.NoWinner;

            UpdateProgress(state, 0, isFirstIn);
            UpdateProgress(state, 1, isSecondIn);

            for (int slot = 0; slot < MatchState.Slots; slot++)
            {
                if (state.CaptureProgress[slot] >= captureTarget)
                    return slot;
            }

            return RoundResult.NoWinner;
        }

        private static void UpdateProgress(MatchState state, int slot, bool isIn)
        {
            int change = isIn ? CaptureGainPerTick : -CaptureLossPerTick;
            state.CaptureProgress[slot] = Mathf.Max(0, state.CaptureProgress[slot] + change);
        }

        private void EndRound(MatchState state, int winnerSlot, RoundEndReason reason)
        {
            state.LastResult = new RoundResult(state.Round, winnerSlot, reason);
            state.Phase = MatchPhase.RoundOver;
            state.TicksLeft = Mathf.Max(1, roundOverTicks);

            if (winnerSlot == RoundResult.NoWinner)
            {
                state.ConsecutiveDraws++;
                return;
            }

            state.Wins[winnerSlot]++;
            state.ConsecutiveDraws = 0;
        }

        private void StartRound(MatchState state)
        {
            state.Round++;
            state.Epoch++;
            state.Phase = MatchPhase.Countdown;
            state.TicksLeft = Mathf.Max(1, countdownTicks);
            state.CaptureProgress[0] = 0;
            state.CaptureProgress[1] = 0;
        }

        private int Leader(MatchState state)
        {
            for (int slot = 0; slot < MatchState.Slots; slot++)
            {
                if (state.Wins[slot] >= settings.RoundsToWin)
                    return slot;
            }

            return RoundResult.NoWinner;
        }

        private static int Other(int slot) => slot == 0 ? 1 : 0;

        private static int ToTicks(float seconds, int ticksPerSecond) => Mathf.RoundToInt(seconds * ticksPerSecond);
    }
}
