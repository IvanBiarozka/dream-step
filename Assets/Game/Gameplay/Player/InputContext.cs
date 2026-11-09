namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Which input a local player produces: gameplay commands, or none (UI, countdown, death).</summary>
    public enum InputContext : byte
    {
        Gameplay,
        Disabled,
    }
}
