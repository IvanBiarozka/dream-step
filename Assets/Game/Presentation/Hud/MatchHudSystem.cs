using UnityEngine;
using DreamDuelArena.Gameplay.Match;

namespace DreamDuelArena.Presentation
{
    /// <summary>What the match part of the HUD says: score, clock, phase line, banner and capture bars.</summary>
    public static class MatchHudSystem
    {
        public const int NoOwner = -1;

        private const int SecondsPerMinute = 60;
        private const float PercentScale = 100f;

        /// <summary>The server slot of the local player; a client that is not playing sees slot 0 as its own.</summary>
        public static int LocalSlot(int firstOwnerId, int secondOwnerId, int localOwnerId)
        {
            if (localOwnerId == NoOwner || firstOwnerId == localOwnerId)
                return 0;

            return secondOwnerId == localOwnerId ? 1 : 0;
        }

        /// <summary>A result for the local player: no winner is a draw, as long as the result exists at all.</summary>
        public static HudOutcome Outcome(bool isDecided, int winnerOwnerId, int localOwnerId)
        {
            if (!isDecided)
                return HudOutcome.None;

            if (winnerOwnerId == NoOwner)
                return HudOutcome.Draw;

            return winnerOwnerId == localOwnerId ? HudOutcome.Won : HudOutcome.Lost;
        }

        // Free play also stays in Waiting, and a score of a match that is not running would only mislead.
        public static bool IsScoreVisible(MatchPhase phase) => phase != MatchPhase.Waiting;

        public static bool IsClockVisible(MatchPhase phase) =>
            phase == MatchPhase.Regular || phase == MatchPhase.Overtime;

        public static bool IsCaptureVisible(MatchPhase phase) => phase == MatchPhase.Overtime;

        // The finished match has its own results screen instead of the banner.
        public static bool IsBannerVisible(MatchPhase phase) =>
            phase == MatchPhase.Countdown || phase == MatchPhase.RoundOver;

        public static bool IsResultsVisible(MatchPhase phase) => phase == MatchPhase.Finished;

        /// <summary>A rematch needs the opponent still connected; asking twice changes nothing.</summary>
        public static bool CanRequestRematch(in MatchHudSnapshot match) =>
            match.Phase == MatchPhase.Finished && match.IsEnemyPresent && !match.LocalWantsRematch;

        public static string RematchStatus(in MatchHudSnapshot match)
        {
            if (!match.IsEnemyPresent)
                return "Соперник покинул матч";

            if (match.LocalWantsRematch)
                return "Ждём ответа соперника…";

            return match.EnemyWantsRematch ? "Соперник хочет реванш" : string.Empty;
        }

        public static float CaptureShare(int percent) => Mathf.Clamp01(percent / PercentScale);

        public static string ClockText(int seconds)
        {
            int clamped = Mathf.Max(0, seconds);

            return $"{clamped / SecondsPerMinute}:{clamped % SecondsPerMinute:00}";
        }

        public static string ScoreText(int localWins, int enemyWins) => $"{localWins} : {enemyWins}";

        public static string PhaseText(in MatchHudSnapshot match)
        {
            switch (match.Phase)
            {
                case MatchPhase.Waiting:
                    return string.Empty;
                case MatchPhase.Overtime:
                    return "Доп. время: захватите точку";
                case MatchPhase.Finished:
                    return "Матч окончен";
                default:
                    return $"Раунд {match.Round}";
            }
        }

        public static string BannerTitle(in MatchHudSnapshot match)
        {
            switch (match.Phase)
            {
                case MatchPhase.Countdown:
                    return match.SecondsLeft.ToString();
                case MatchPhase.RoundOver:
                    return RoundTitle(match.RoundOutcome);
                case MatchPhase.Finished:
                    return MatchTitle(match.MatchOutcome);
                default:
                    return string.Empty;
            }
        }

        public static string BannerDetail(in MatchHudSnapshot match)
        {
            switch (match.Phase)
            {
                case MatchPhase.Countdown:
                    return $"Раунд {match.Round}";
                case MatchPhase.RoundOver:
                    return ReasonText(match.Reason, match.RoundOutcome);
                case MatchPhase.Finished:
                    return FinishText(match);
                default:
                    return string.Empty;
            }
        }

        public static string ReasonText(RoundEndReason reason, HudOutcome outcome)
        {
            bool isWon = outcome == HudOutcome.Won;

            switch (reason)
            {
                case RoundEndReason.Elimination:
                    return isWon ? "Соперник повержен" : "Вы повержены";
                case RoundEndReason.BothEliminated:
                    return "Оба повержены";
                case RoundEndReason.OutOfBounds:
                    return isWon ? "Соперник покинул арену" : "Вы покинули арену";
                case RoundEndReason.Capture:
                    return isWon ? "Вы захватили точку" : "Соперник захватил точку";
                case RoundEndReason.OvertimeExpired:
                    return "Время вышло";
                case RoundEndReason.Forfeit:
                    return isWon ? "Техническая победа" : "Техническое поражение";
                default:
                    return string.Empty;
            }
        }

        private static string RoundTitle(HudOutcome outcome)
        {
            switch (outcome)
            {
                case HudOutcome.Won:
                    return "Раунд выигран";
                case HudOutcome.Lost:
                    return "Раунд проигран";
                case HudOutcome.Draw:
                    return "Ничья";
                default:
                    return string.Empty;
            }
        }

        private static string MatchTitle(HudOutcome outcome) => outcome == HudOutcome.Won ? "Победа" : "Поражение";

        // A forfeit ends the match early, so its reason matters more than the score.
        private static string FinishText(in MatchHudSnapshot match)
        {
            string score = $"Счёт {ScoreText(match.LocalWins, match.EnemyWins)}";

            if (match.Reason != RoundEndReason.Forfeit)
                return score;

            return $"{ReasonText(match.Reason, match.MatchOutcome)}. {score}";
        }
    }
}
