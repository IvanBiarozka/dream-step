namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Cached references of one registered player; no GetComponent during simulation.</summary>
    public readonly struct PlayerEntity
    {
        public readonly EntityId Id;
        public readonly bool IsLocal;
        public readonly PlayerInputComponent Input;
        public readonly PlayerMoveComponent Move; // null for prefabs without a motor
        public readonly PlayerActionComponent Action; // null for prefabs without combat actions

        public PlayerEntity(
            EntityId id,
            bool isLocal,
            PlayerInputComponent input,
            PlayerMoveComponent move = null,
            PlayerActionComponent action = null)
        {
            Id = id;
            IsLocal = isLocal;
            Input = input;
            Move = move;
            Action = action;
        }

        /// <summary>Replay-relevant state of the whole player; components that are missing stay at default.</summary>
        public PlayerSnapshot Capture()
        {
            PlayerMoveState move = Move != null ? Move.State : default;
            PlayerActionState actions = Action != null ? Action.State : default;

            return new PlayerSnapshot(move, actions);
        }

        public void Restore(in PlayerSnapshot snapshot)
        {
            if (Move != null)
                Move.Restore(snapshot);

            if (Action != null)
                Action.Restore(snapshot);
        }
    }
}
