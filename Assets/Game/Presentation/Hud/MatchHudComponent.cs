using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// Score, round clock, phase line, the centre banner (countdown and results) and the overtime capture bars.
    /// It redraws only when a new match message arrives, so it needs no Update.
    /// </summary>
    public sealed class MatchHudComponent : MonoBehaviour
    {
        [SerializeField] private Text score;
        [SerializeField] private Text clock;
        [SerializeField] private Text phase;
        [SerializeField] private GameObject banner;
        [SerializeField] private Text bannerTitle;
        [SerializeField] private Text bannerDetail;
        [SerializeField] private GameObject capture;
        [SerializeField] private RectTransform localCaptureFill;
        [SerializeField] private RectTransform enemyCaptureFill;

        public string DisplayedScore => score.text;
        public string DisplayedClock => clock.text;
        public string DisplayedPhase => phase.text;
        public string DisplayedBannerTitle => bannerTitle.text;
        public string DisplayedBannerDetail => bannerDetail.text;
        public bool IsScoreShown => score.gameObject.activeSelf;
        public bool IsBannerShown => banner.activeSelf;
        public bool IsClockShown => clock.gameObject.activeSelf;
        public bool IsCaptureShown => capture.activeSelf;
        public float LocalCaptureShare => localCaptureFill.anchorMax.x;
        public float EnemyCaptureShare => enemyCaptureFill.anchorMax.x;

        public void Show(in MatchHudSnapshot match)
        {
            score.gameObject.SetActive(MatchHudSystem.IsScoreVisible(match.Phase));
            score.text = MatchHudSystem.ScoreText(match.LocalWins, match.EnemyWins);
            phase.text = MatchHudSystem.PhaseText(match);
            ShowClock(match);
            ShowBanner(match);
            ShowCapture(match);
        }

        private void ShowClock(in MatchHudSnapshot match)
        {
            bool isVisible = MatchHudSystem.IsClockVisible(match.Phase);
            clock.gameObject.SetActive(isVisible);

            if (isVisible)
                clock.text = MatchHudSystem.ClockText(match.SecondsLeft);
        }

        private void ShowBanner(in MatchHudSnapshot match)
        {
            bool isVisible = MatchHudSystem.IsBannerVisible(match.Phase);
            banner.SetActive(isVisible);

            if (!isVisible)
                return;

            bannerTitle.text = MatchHudSystem.BannerTitle(match);
            bannerDetail.text = MatchHudSystem.BannerDetail(match);
        }

        private void ShowCapture(in MatchHudSnapshot match)
        {
            capture.SetActive(MatchHudSystem.IsCaptureVisible(match.Phase));
            localCaptureFill.anchorMax = new Vector2(MatchHudSystem.CaptureShare(match.LocalCapturePercent), 1f);
            enemyCaptureFill.anchorMax = new Vector2(MatchHudSystem.CaptureShare(match.EnemyCapturePercent), 1f);
        }
    }
}
