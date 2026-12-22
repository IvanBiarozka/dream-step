using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// Shuriken stock and dash recharge of the local player. The network shows it once per live tick; the texts
    /// change only when the numbers do, so a quiet tick allocates nothing.
    /// </summary>
    public sealed class ActionHudComponent : MonoBehaviour
    {
        [SerializeField] private Text ammo;
        [SerializeField] private RectTransform dashFill;
        [SerializeField] private Image dashImage;
        [SerializeField] private Text dashLabel;

        private bool hasShown;
        private ActionHudSnapshot shown;

        public string DisplayedAmmo => ammo.text;
        public string DisplayedDash => dashLabel.text;
        public float DashFillShare => dashFill.anchorMax.x;

        public void Show(in ActionHudSnapshot actions)
        {
            bool isAmmoChanged = !hasShown
                || actions.Shurikens != shown.Shurikens
                || actions.MaxShurikens != shown.MaxShurikens;
            bool isReadyChanged = !hasShown || actions.IsDashReady != shown.IsDashReady;
            bool isShareChanged = !hasShown || !Mathf.Approximately(actions.DashShare, shown.DashShare);
            hasShown = true;
            shown = actions;

            if (isAmmoChanged)
                ammo.text = ActionHudSystem.AmmoText(actions.Shurikens, actions.MaxShurikens);

            if (isShareChanged)
                dashFill.anchorMax = new Vector2(actions.DashShare, 1f);

            if (isReadyChanged)
                ShowDashReady(actions.IsDashReady);
        }

        private void ShowDashReady(bool isReady)
        {
            dashLabel.text = ActionHudSystem.DashText(isReady);
            dashImage.color = ActionHudSystem.DashColor(isReady);
        }
    }
}
