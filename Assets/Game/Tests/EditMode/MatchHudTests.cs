using System.Collections.Generic;
using DreamDuelArena.Editor;
using DreamDuelArena.Gameplay.Match;
using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>The match part of the HUD: who is "you", clock, banner per phase, results and capture bars.</summary>
    public sealed class MatchHudTests
    {
        private const int LocalId = 7;
        private const int EnemyId = 3;

        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in created)
                Object.DestroyImmediate(go);

            created.Clear();
        }

        [Test]
        public void TheLocalPlayerFindsItsSlotEitherWay()
        {
            Assert.That(MatchHudSystem.LocalSlot(LocalId, EnemyId, LocalId), Is.EqualTo(0));
            Assert.That(MatchHudSystem.LocalSlot(EnemyId, LocalId, LocalId), Is.EqualTo(1));
            Assert.That(MatchHudSystem.LocalSlot(EnemyId, LocalId, MatchHudSystem.NoOwner), Is.EqualTo(0));
        }

        [Test]
        public void ResultsAreToldFromTheLocalSide()
        {
            Assert.That(MatchHudSystem.Outcome(true, LocalId, LocalId), Is.EqualTo(HudOutcome.Won));
            Assert.That(MatchHudSystem.Outcome(true, EnemyId, LocalId), Is.EqualTo(HudOutcome.Lost));
            Assert.That(MatchHudSystem.Outcome(true, MatchHudSystem.NoOwner, LocalId), Is.EqualTo(HudOutcome.Draw));
            Assert.That(MatchHudSystem.Outcome(false, LocalId, LocalId), Is.EqualTo(HudOutcome.None));
        }

        [TestCase(90, "1:30")]
        [TestCase(60, "1:00")]
        [TestCase(9, "0:09")]
        [TestCase(0, "0:00")]
        [TestCase(-4, "0:00")]
        public void TheClockShowsMinutesAndSeconds(int seconds, string expected)
        {
            Assert.That(MatchHudSystem.ClockText(seconds), Is.EqualTo(expected));
        }

        [Test]
        public void TheCountdownShowsTheSecondsInTheBannerAndHidesTheClock()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.Countdown, secondsLeft: 3));

            Assert.That(hud.IsBannerShown, Is.True);
            Assert.That(hud.DisplayedBannerTitle, Is.EqualTo("3"));
            Assert.That(hud.DisplayedBannerDetail, Is.EqualTo("Раунд 2"));
            Assert.That(hud.IsClockShown, Is.False);
        }

        [Test]
        public void ALiveRoundShowsScoreAndClockWithoutTheBanner()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.Regular, secondsLeft: 75, localWins: 2, enemyWins: 1));

            Assert.That(hud.IsBannerShown, Is.False);
            Assert.That(hud.IsClockShown, Is.True);
            Assert.That(hud.DisplayedClock, Is.EqualTo("1:15"));
            Assert.That(hud.DisplayedScore, Is.EqualTo("2 : 1"));
            Assert.That(hud.IsCaptureShown, Is.False);
        }

        [Test]
        public void OvertimeShowsBothCaptureBars()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.Overtime, localCapture: 40, enemyCapture: 15));

            Assert.That(hud.IsCaptureShown, Is.True);
            Assert.That(hud.LocalCaptureShare, Is.EqualTo(0.4f).Within(1e-5f));
            Assert.That(hud.EnemyCaptureShare, Is.EqualTo(0.15f).Within(1e-5f));
            Assert.That(hud.DisplayedPhase, Does.StartWith("Доп. время"));
        }

        [Test]
        public void ARoundResultNamesTheWinnerAndTheReason()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.RoundOver, round: HudOutcome.Lost, reason: RoundEndReason.Capture));

            Assert.That(hud.DisplayedBannerTitle, Is.EqualTo("Раунд проигран"));
            Assert.That(hud.DisplayedBannerDetail, Is.EqualTo("Соперник захватил точку"));
        }

        [Test]
        public void ADrawRoundSaysSo()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.RoundOver, round: HudOutcome.Draw, reason: RoundEndReason.OvertimeExpired));

            Assert.That(hud.DisplayedBannerTitle, Is.EqualTo("Ничья"));
            Assert.That(hud.DisplayedBannerDetail, Is.EqualTo("Время вышло"));
        }

        [Test]
        public void TheFinishedMatchShowsVictoryAndTheScore()
        {
            MatchHudComponent hud = NewHud();
            MatchHudSnapshot finished = Snapshot(
                MatchPhase.Finished,
                localWins: 3,
                enemyWins: 2,
                reason: RoundEndReason.Elimination,
                match: HudOutcome.Won);

            hud.Show(finished);

            Assert.That(hud.DisplayedBannerTitle, Is.EqualTo("Победа"));
            Assert.That(hud.DisplayedBannerDetail, Is.EqualTo("Счёт 3 : 2"));
        }

        [Test]
        public void AForfeitExplainsTheDefeat()
        {
            MatchHudSnapshot finished = Snapshot(
                MatchPhase.Finished,
                reason: RoundEndReason.Forfeit,
                match: HudOutcome.Lost);

            Assert.That(MatchHudSystem.BannerTitle(finished), Is.EqualTo("Поражение"));
            Assert.That(MatchHudSystem.BannerDetail(finished), Does.StartWith("Техническое поражение"));
        }

        [Test]
        public void FreePlayShowsNoMatchAtAll()
        {
            MatchHudComponent hud = NewHud();

            hud.Show(Snapshot(MatchPhase.Waiting));

            Assert.That(hud.IsScoreShown, Is.False);
            Assert.That(hud.IsClockShown, Is.False);
            Assert.That(hud.IsBannerShown, Is.False);
            Assert.That(hud.IsCaptureShown, Is.False);
        }

        private MatchHudComponent NewHud()
        {
            MatchHudComponent hud = HudTools.CreateMatchHud();
            created.Add(hud.transform.root.gameObject);

            return hud;
        }

        private static MatchHudSnapshot Snapshot(
            MatchPhase phase,
            int secondsLeft = 0,
            int localWins = 0,
            int enemyWins = 0,
            int localCapture = 0,
            int enemyCapture = 0,
            HudOutcome round = HudOutcome.None,
            RoundEndReason reason = RoundEndReason.None,
            HudOutcome match = HudOutcome.None) =>
            new MatchHudSnapshot(
                phase,
                2,
                localWins,
                enemyWins,
                secondsLeft,
                localCapture,
                enemyCapture,
                round,
                reason,
                match);
    }
}
