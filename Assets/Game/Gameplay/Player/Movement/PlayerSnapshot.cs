namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Value copy of a player's replay-relevant state. Later tasks add their component state here.</summary>
    public readonly struct PlayerSnapshot
    {
        public readonly PlayerMoveState Move;
        public readonly PlayerActionState Actions;

        public PlayerSnapshot(in PlayerMoveState move, in PlayerActionState actions = default)
        {
            Move = move;
            Actions = actions;
        }
    }
}
