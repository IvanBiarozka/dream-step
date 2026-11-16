using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Marks a collider as a wall that can be run along and bounced off. Walls without it are plain obstacles.
    /// It holds no state and has no Update: WallRunSystem only checks that it is present.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WallRunSurfaceComponent : MonoBehaviour
    {
    }
}
