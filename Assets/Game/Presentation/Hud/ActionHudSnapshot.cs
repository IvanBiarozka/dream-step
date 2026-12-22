namespace DreamDuelArena.Presentation
{
    /// <summary>The local player's shuriken stock and dash recharge, as the HUD shows them.</summary>
    public readonly struct ActionHudSnapshot
    {
        public readonly int Shurikens;
        public readonly int MaxShurikens;

        // 0 right after a dash, 1 when the dash is ready again.
        public readonly float DashShare;

        public ActionHudSnapshot(int shurikens, int maxShurikens, float dashShare)
        {
            Shurikens = shurikens;
            MaxShurikens = maxShurikens;
            DashShare = dashShare;
        }

        public bool IsDashReady => DashShare >= 1f;
    }
}
