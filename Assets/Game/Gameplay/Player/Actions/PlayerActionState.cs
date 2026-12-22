namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Replay-relevant state of the combat actions of one player. Throw has no state here: stock and
    /// projectiles arrive with the shuriken task.
    /// </summary>
    public struct PlayerActionState
    {
        public AttackPhase AttackPhase;
        public ushort AttackPhaseTicksLeft;

        // Numbers the swings of one player from 1, so a swing can be told apart from the next one.
        public ushort AttackId;

        // Counted from the start of a swing, so it also spaces swings apart.
        public ushort AttackCooldownTicks;

        public bool IsBlocking;
    }
}
