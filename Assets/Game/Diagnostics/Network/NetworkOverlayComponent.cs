using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Diagnostics
{
    /// <summary>The network overlay of a development client: a text block in a corner, toggled with F3.</summary>
    public sealed class NetworkOverlayComponent : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text text;

        public bool IsShown => panel.activeSelf;
        public string DisplayedText => text.text;

        public void Toggle() => panel.SetActive(!panel.activeSelf);

        public void Show(in NetworkMetricsSnapshot metrics, string profileName)
        {
            text.text =
                $"Сеть ({profileName})\n" +
                $"RTT {metrics.RttMs:F0} мс, разброс {metrics.JitterMs:F1} мс\n" +
                $"Потери {metrics.LossPercent:F1}%, reconcile {metrics.ReconcilesPerSecond:F0}/с\n" +
                $"Поправки: средн. {metrics.CorrectionMeanCm:F2} см, макс. {metrics.CorrectionMaxCm:F1} см, " +
                $">1 см: {metrics.CorrectionsOverEpsilon}\n" +
                $"Тиков за кадр (макс.) {metrics.MaxTicksPerFrame}, " +
                $"ввод → ответ сервера {metrics.InputRoundTripTicks} тиков";
        }
    }
}
