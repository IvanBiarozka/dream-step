namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Cached references of one registered player; no GetComponent during simulation.</summary>
    public readonly struct PlayerEntity
    {
        public readonly EntityId Id;
        public readonly bool IsLocal;
        public readonly PlayerInputComponent Input;
        public readonly PlayerMoveComponent Move; // null for prefabs without a motor

        public PlayerEntity(EntityId id, bool isLocal, PlayerInputComponent input, PlayerMoveComponent move = null)
        {
            Id = id;
            IsLocal = isLocal;
            Input = input;
            Move = move;
        }
    }
}
