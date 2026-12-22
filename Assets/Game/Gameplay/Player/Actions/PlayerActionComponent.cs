using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Holds the combat action state of one player. The loop calls Step before the motor.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerActionComponent : MonoBehaviour
    {
        private PlayerActionSystem system;
        private PlayerActionState state;

        public ref readonly PlayerActionState State => ref state;

        public void Initialize(MotorSettings settings)
        {
            system = new PlayerActionSystem(settings);
            state = PlayerActionSystem.Initial(settings);
        }

        public void Step(in PlayerInputFrame input, in PlayerMoveState move) => system.Step(ref state, move, input);

        public void Restore(in PlayerSnapshot snapshot) => state = snapshot.Actions;

        /// <summary>
        /// Server only: shurikens from a pickup. The stock is predicted state, so the next reconcile carries the new
        /// count to the owner, who never predicts a pickup itself.
        /// </summary>
        public void AddShurikens(int count)
        {
            int stock = Mathf.Clamp(state.Shurikens + count, 0, byte.MaxValue);
            state.Shurikens = (byte)stock;
        }
    }
}
