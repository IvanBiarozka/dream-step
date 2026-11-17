namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Everything a player may try to start that the rule table has an opinion about.</summary>
    public enum ActionKind : byte
    {
        Attack,
        Throw,
        Block,
        Dash,
        Slide,
        WallRun,
    }
}
