
namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Cached references of one registered player; no GetComponent during simulation.</summary>
    public readonly struct PlayerEntity
    {
        public readonly EntityId Id;
        public readonly bool IsLocal;
        public readonly PlayerInputComponent Input;

        public PlayerEntity(EntityId id, bool isLocal, PlayerInputComponent input)
        { Id = id; IsLocal = isLocal; Input = input; }
    }
}
