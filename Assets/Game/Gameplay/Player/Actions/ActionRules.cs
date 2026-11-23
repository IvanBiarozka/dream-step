namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// The single table of which action may start in which state. The client preview, the server and the
    /// motor all ask it, so they cannot disagree. It only answers "may it start"; timers, charges and speed
    /// requirements of an action stay with the system that owns the action.
    /// </summary>
    public static class ActionRules
    {
        public static bool CanStart(ActionKind action, in PlayerMoveState move, in PlayerActionState actions)
        {
            bool isDashing = move.DashTicksLeft > 0;
            bool isSwinging = actions.AttackPhase != AttackPhase.None;

            // A throw waits until the swing has landed: Recovery is the first phase after the hit.
            bool isStriking = actions.AttackPhase == AttackPhase.Windup || actions.AttackPhase == AttackPhase.Active;

            switch (action)
            {
                case ActionKind.Attack:
                    return !isDashing && !actions.IsBlocking && !isSwinging && actions.AttackCooldownTicks == 0;
                case ActionKind.Throw:
                    return !isDashing && !actions.IsBlocking && !isStriking;
                case ActionKind.Block:
                    return !isDashing && !move.IsWallRunning && !isSwinging;
                case ActionKind.Dash:
                    return !move.IsWallRunning && !actions.IsBlocking && !isSwinging;
                case ActionKind.Slide:
                case ActionKind.WallRun:
                    return !actions.IsBlocking;
                default:
                    return false;
            }
        }
    }
}
