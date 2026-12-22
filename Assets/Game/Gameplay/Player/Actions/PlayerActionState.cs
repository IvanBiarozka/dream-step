namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Replay-relevant state of the combat actions of one player. The shuriken stock lives here, so a replayed
    /// throw restores the stock first and never spends a shuriken twice; the flying shurikens are server state.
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

        public byte Shurikens;

        // Numbers the throws of one player from 1: the server spawns a shuriken when it sees a new number.
        public ushort ThrowId;

        public ushort ThrowCooldownTicks;
    }
}
