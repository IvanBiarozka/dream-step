namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Advances the attack phases and the held block of one player. It runs before the motor each tick and asks
    /// ActionRules whether a press may start. The hit itself (the Active phase) is resolved by MeleeSystem.
    /// </summary>
    public sealed class PlayerActionSystem
    {
        private readonly MotorSettings settings;

        public PlayerActionSystem(MotorSettings settings)
        {
            this.settings = settings;
        }

        public void Step(ref PlayerActionState state, in PlayerMoveState move, in PlayerInputFrame input)
        {
            AdvanceAttack(ref state);

            if (input.WasPressed(InputButtons.Attack) && ActionRules.CanStart(ActionKind.Attack, move, state))
                StartAttack(ref state);

            UpdateBlock(ref state, move, input);
        }

        private void AdvanceAttack(ref PlayerActionState state)
        {
            if (state.AttackCooldownTicks > 0)
                state.AttackCooldownTicks--;

            if (state.AttackPhase == AttackPhase.None)
                return;

            state.AttackPhaseTicksLeft--;

            if (state.AttackPhaseTicksLeft > 0)
                return;

            switch (state.AttackPhase)
            {
                case AttackPhase.Windup:
                    SetPhase(ref state, AttackPhase.Active, settings.AttackActiveTicks);
                    break;
                case AttackPhase.Active:
                    SetPhase(ref state, AttackPhase.Recovery, settings.AttackRecoveryTicks);
                    break;
                default:
                    SetPhase(ref state, AttackPhase.None, 0);
                    break;
            }
        }

        private void StartAttack(ref PlayerActionState state)
        {
            SetPhase(ref state, AttackPhase.Windup, settings.AttackWindupTicks);
            state.AttackCooldownTicks = settings.AttackIntervalTicks;
            state.AttackId = (ushort)(state.AttackId % ushort.MaxValue + 1);
        }

        /// <summary>A held block starts only where the table allows it and then lasts while the key is held.</summary>
        private static void UpdateBlock(ref PlayerActionState state, in PlayerMoveState move, in PlayerInputFrame input)
        {
            if (!input.IsHeld(InputButtons.Block))
            {
                state.IsBlocking = false;
                return;
            }

            if (!state.IsBlocking)
                state.IsBlocking = ActionRules.CanStart(ActionKind.Block, move, state);
        }

        private static void SetPhase(ref PlayerActionState state, AttackPhase phase, ushort ticks)
        {
            state.AttackPhase = phase;
            state.AttackPhaseTicksLeft = ticks;
        }
    }
}
