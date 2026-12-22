using System;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The results screen after the match: victory or defeat, the score, the rematch state and two buttons.
    /// It redraws on a new match message and only reports the clicks; the network decides what they do.
    /// </summary>
    public sealed class ResultsHudComponent : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text title;
        [SerializeField] private Text detail;
        [SerializeField] private Text status;
        [SerializeField] private Button rematch;
        [SerializeField] private Button leave;

        public event Action RematchRequested;
        public event Action LeaveRequested;

        public bool IsShown => panel.activeSelf;
        public string DisplayedTitle => title.text;
        public string DisplayedDetail => detail.text;
        public string DisplayedStatus => status.text;
        public bool CanRequestRematch => rematch.interactable;

        private void Awake()
        {
            rematch.onClick.AddListener(OnRematchClicked);
            leave.onClick.AddListener(OnLeaveClicked);
        }

        private void OnDestroy()
        {
            rematch.onClick.RemoveListener(OnRematchClicked);
            leave.onClick.RemoveListener(OnLeaveClicked);
        }

        public void Show(in MatchHudSnapshot match)
        {
            bool isVisible = MatchHudSystem.IsResultsVisible(match.Phase);
            panel.SetActive(isVisible);

            if (!isVisible)
                return;

            title.text = MatchHudSystem.BannerTitle(match);
            detail.text = MatchHudSystem.BannerDetail(match);
            status.text = MatchHudSystem.RematchStatus(match);
            rematch.interactable = MatchHudSystem.CanRequestRematch(match);
        }

        private void OnRematchClicked() => RematchRequested?.Invoke();

        private void OnLeaveClicked() => LeaveRequested?.Invoke();
    }
}
