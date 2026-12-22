using DreamDuelArena.Gameplay.Match;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Round and match rules: timers, overtime capture, draws, losses, sides, forfeit, match end.</summary>
    public sealed class MatchRulesTests
    {
        private const int TicksPerSecond = 60;

        private static readonly MatchContestant Alive = new MatchContestant(true, false, false);
        private static readonly MatchContestant Dead = new MatchContestant(false, false, false);
        private static readonly MatchContestant OnPoint = new MatchContestant(true, false, true);
        private static readonly MatchContestant OutOfBounds = new MatchContestant(true, true, false);

        private MatchSettings settings;
        private MatchSystem system;
        private MatchState state;

        [SetUp]
        public void SetUp()
        {
            settings = new MatchSettings();
            system = new MatchSystem(settings, TicksPerSecond);
            state = new MatchState();
        }

        [Test]
        public void ARoundStartsWithAThreeSecondFrozenCountdown()
        {
            MatchEvent started = system.Begin(state);

            MatchEvent beforeTheEnd = Run(Seconds(3) - 1, Alive, Alive);
            MatchEvent live = system.Step(state, Alive, Alive);

            Assert.That(started, Is.EqualTo(MatchEvent.RoundStarted));
            Assert.That(beforeTheEnd, Is.EqualTo(MatchEvent.None));
            Assert.That(live, Is.EqualTo(MatchEvent.RoundLive));
            Assert.That(MatchSystem.CanAct(MatchPhase.Countdown), Is.False);
            Assert.That(MatchSystem.CanAct(MatchPhase.Regular), Is.True);
        }

        [Test]
        public void NinetySecondsWithBothAliveOpenOvertime()
        {
            StartLiveRound();

            MatchEvent beforeTheEnd = Run(Seconds(90) - 1, Alive, Alive);
            MatchEvent overtime = system.Step(state, Alive, Alive);

            Assert.That(beforeTheEnd, Is.EqualTo(MatchEvent.None));
            Assert.That(overtime, Is.EqualTo(MatchEvent.OvertimeStarted));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Overtime));
        }

        [Test]
        public void KillingTheOpponentWinsTheRound()
        {
            StartLiveRound();

            MatchEvent ended = system.Step(state, Alive, Dead);

            Assert.That(ended, Is.EqualTo(MatchEvent.RoundEnded));
            Assert.That(state.LastResult.WinnerSlot, Is.EqualTo(0));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.Elimination));
            Assert.That(state.Wins[0], Is.EqualTo(1));
        }

        [Test]
        public void DyingTogetherIsADrawWithoutPoints()
        {
            StartLiveRound();

            system.Step(state, Dead, Dead);

            Assert.That(state.LastResult.IsDraw, Is.True);
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.BothEliminated));
            Assert.That(state.Wins[0] + state.Wins[1], Is.EqualTo(0));
            Assert.That(state.ConsecutiveDraws, Is.EqualTo(1));
        }

        [Test]
        public void LeavingTheMapLosesTheRound()
        {
            StartLiveRound();

            system.Step(state, OutOfBounds, Alive);

            Assert.That(state.LastResult.WinnerSlot, Is.EqualTo(1));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.OutOfBounds));
        }

        [Test]
        public void TenSecondsAloneOnThePointWinTheRound()
        {
            StartOvertime();

            MatchEvent beforeTheEnd = Run(Seconds(10) - 1, OnPoint, Alive);
            MatchEvent captured = system.Step(state, OnPoint, Alive);

            Assert.That(beforeTheEnd, Is.EqualTo(MatchEvent.None));
            Assert.That(captured, Is.EqualTo(MatchEvent.RoundEnded));
            Assert.That(state.LastResult.WinnerSlot, Is.EqualTo(0));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.Capture));
        }

        [Test]
        public void BothOnThePointFreezeTheProgress()
        {
            StartOvertime();
            Run(Seconds(4), OnPoint, Alive);
            int progress = state.CaptureProgress[0];

            Run(Seconds(20), OnPoint, OnPoint);

            Assert.That(state.CaptureProgress[0], Is.EqualTo(progress));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Overtime));
        }

        [Test]
        public void AwayFromThePointProgressFallsOneSecondEveryTwo()
        {
            StartOvertime();
            Run(Seconds(6), OnPoint, Alive);

            Run(Seconds(4), Alive, Alive);

            int secondsLeft = state.CaptureProgress[0] / 2 / TicksPerSecond;
            Assert.That(secondsLeft, Is.EqualTo(4));
        }

        [Test]
        public void ProgressSurvivesAShortStepOffThePoint()
        {
            StartOvertime();
            Run(Seconds(8), OnPoint, Alive);
            Run(Seconds(2), Alive, Alive);

            MatchEvent result = Run(Seconds(3), OnPoint, Alive);

            Assert.That(result, Is.EqualTo(MatchEvent.RoundEnded));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.Capture));
        }

        [Test]
        public void SixtySecondsOfOvertimeEndInADraw()
        {
            StartOvertime();

            MatchEvent beforeTheEnd = Run(Seconds(60) - 1, Alive, Alive);
            MatchEvent ended = system.Step(state, Alive, Alive);

            Assert.That(beforeTheEnd, Is.EqualTo(MatchEvent.None));
            Assert.That(ended, Is.EqualTo(MatchEvent.RoundEnded));
            Assert.That(state.LastResult.IsDraw, Is.True);
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.OvertimeExpired));
        }

        [Test]
        public void DeathComesBeforeACaptureInTheSameTick()
        {
            StartOvertime();
            Run(Seconds(10) - 1, OnPoint, Alive);

            MatchContestant killedOnPoint = new MatchContestant(false, false, true);
            system.Step(state, killedOnPoint, Alive);

            Assert.That(state.LastResult.WinnerSlot, Is.EqualTo(1));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.Elimination));
        }

        [Test]
        public void AnEndedRoundCannotEndAgain()
        {
            StartLiveRound();
            system.Step(state, Alive, Dead);

            MatchEvent repeated = system.Step(state, Alive, Dead);

            Assert.That(repeated, Is.EqualTo(MatchEvent.None));
            Assert.That(state.Wins[0], Is.EqualTo(1));
        }

        [Test]
        public void TheNextRoundSwapsTheSidesAndRaisesTheEpoch()
        {
            StartLiveRound();
            int firstSpawn = state.SpawnIndex(0);
            uint firstEpoch = state.Epoch;
            system.Step(state, Alive, Dead);

            MatchEvent next = Run(Seconds(3), Alive, Alive);

            Assert.That(next, Is.EqualTo(MatchEvent.RoundStarted));
            Assert.That(state.Round, Is.EqualTo(2));
            Assert.That(state.Epoch, Is.GreaterThan(firstEpoch));
            Assert.That(state.SpawnIndex(0), Is.Not.EqualTo(firstSpawn));
            Assert.That(state.SpawnIndex(1), Is.EqualTo(firstSpawn));
        }

        [Test]
        public void ThreeRoundWinsFinishTheMatch()
        {
            system.Begin(state);
            PlayRound(Alive, Dead);
            PlayRound(Alive, Dead);

            MatchEvent finished = PlayRound(Alive, Dead);

            Assert.That(finished, Is.EqualTo(MatchEvent.MatchFinished));
            Assert.That(state.MatchWinnerSlot, Is.EqualTo(0));
            Assert.That(state.Round, Is.EqualTo(3));
        }

        [Test]
        public void DrawsDoNotEndTheMatchButAreCounted()
        {
            system.Begin(state);

            for (int round = 0; round < 5; round++)
                PlayRound(Dead, Dead);

            Assert.That(state.ConsecutiveDraws, Is.EqualTo(5));
            Assert.That(state.Round, Is.EqualTo(6));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Countdown));
            Assert.That(state.MatchWinnerSlot, Is.EqualTo(RoundResult.NoWinner));
        }

        [Test]
        public void AWinResetsTheDrawCount()
        {
            StartLiveRound();
            system.Step(state, Dead, Dead);
            Run(Seconds(3), Alive, Alive);
            Run(Seconds(3), Alive, Alive);

            system.Step(state, Alive, Dead);

            Assert.That(state.ConsecutiveDraws, Is.EqualTo(0));
        }

        [Test]
        public void ALeaverLosesTheMatchAtOnce()
        {
            StartLiveRound();

            MatchEvent finished = system.Forfeit(state, 0);
            MatchEvent repeated = system.Forfeit(state, 1);

            Assert.That(finished, Is.EqualTo(MatchEvent.MatchFinished));
            Assert.That(repeated, Is.EqualTo(MatchEvent.None));
            Assert.That(state.MatchWinnerSlot, Is.EqualTo(1));
            Assert.That(state.LastResult.Reason, Is.EqualTo(RoundEndReason.Forfeit));
        }

        [Test]
        public void OneRematchVoteWaitsForTheOther()
        {
            FinishMatch();

            MatchEvent first = system.VoteRematch(state, 0);
            MatchEvent repeated = system.VoteRematch(state, 0);

            Assert.That(first, Is.EqualTo(MatchEvent.RematchVoted));
            Assert.That(repeated, Is.EqualTo(MatchEvent.None));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Finished));
        }

        [Test]
        public void BothVotesStartAFreshMatchInANewEpoch()
        {
            FinishMatch();
            uint oldEpoch = state.Epoch;
            system.VoteRematch(state, 1);

            MatchEvent started = system.VoteRematch(state, 0);

            Assert.That(started, Is.EqualTo(MatchEvent.RoundStarted));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Countdown));
            Assert.That(state.Round, Is.EqualTo(1));
            Assert.That(state.Wins[0] + state.Wins[1], Is.EqualTo(0));
            Assert.That(state.MatchWinnerSlot, Is.EqualTo(RoundResult.NoWinner));
            Assert.That(state.RematchVotes[0] || state.RematchVotes[1], Is.False);
            Assert.That(state.Epoch, Is.GreaterThan(oldEpoch));
        }

        [Test]
        public void NobodyVotesForARematchDuringTheMatch()
        {
            StartLiveRound();

            MatchEvent voted = system.VoteRematch(state, 0);

            Assert.That(voted, Is.EqualTo(MatchEvent.None));
            Assert.That(state.RematchVotes[0], Is.False);
        }

        [Test]
        public void ALeaverTakesTheWaitingVotesAway()
        {
            FinishMatch();
            system.VoteRematch(state, 0);

            MatchSystem.ClearRematchVotes(state);
            MatchEvent afterReturn = system.VoteRematch(state, 1);

            Assert.That(afterReturn, Is.EqualTo(MatchEvent.RematchVoted));
            Assert.That(state.Phase, Is.EqualTo(MatchPhase.Finished));
        }

        [Test]
        public void TheZoneHoldsFeetInsideItsCylinderOnly()
        {
            Vector3 center = Vector3.zero;

            Assert.That(CapturePointComponent.Contains(center, 2.5f, 3f, new Vector3(2f, 0f, 0f)), Is.True);
            Assert.That(CapturePointComponent.Contains(center, 2.5f, 3f, new Vector3(3f, 0f, 0f)), Is.False);
            Assert.That(CapturePointComponent.Contains(center, 2.5f, 3f, new Vector3(0f, 4f, 0f)), Is.False);
        }

        private void StartLiveRound()
        {
            system.Begin(state);
            Run(Seconds(3), Alive, Alive);
        }

        private void FinishMatch()
        {
            system.Begin(state);

            for (int round = 0; round < settings.RoundsToWin; round++)
                PlayRound(Alive, Dead);
        }

        private void StartOvertime()
        {
            StartLiveRound();
            Run(Seconds(90), Alive, Alive);
        }

        // Countdown, one deciding tick, then the result pause; returns what the pause ended with.
        private MatchEvent PlayRound(in MatchContestant first, in MatchContestant second)
        {
            Run(Seconds(3), Alive, Alive);
            system.Step(state, first, second);

            return Run(Seconds(3), Alive, Alive);
        }

        private MatchEvent Run(int ticks, in MatchContestant first, in MatchContestant second)
        {
            MatchEvent last = MatchEvent.None;

            for (int i = 0; i < ticks; i++)
                last = system.Step(state, first, second);

            return last;
        }

        private static int Seconds(int seconds) => seconds * TicksPerSecond;
    }
}
