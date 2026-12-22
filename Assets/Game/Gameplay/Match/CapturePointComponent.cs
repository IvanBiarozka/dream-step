using UnityEngine;

namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>
    /// The capture zone that opens in overtime: a vertical cylinder standing on this object's position. The match
    /// rules ask whether a player's feet are inside; the server alone decides the capture.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CapturePointComponent : MonoBehaviour
    {
        // Feet slightly below the base still count, so a zone placed a bit above uneven ground works.
        private const float BelowBaseTolerance = 0.5f;

        [Tooltip("Radius of the zone in metres, measured on the ground.")]
        [Min(0.1f)]
        [SerializeField] private float radius = 2.5f;

        [Tooltip("Height of the zone above its base; a player jumping higher is outside.")]
        [Min(0.1f)]
        [SerializeField] private float height = 3f;

        public float Radius => radius;
        public float Height => height;

        public bool Contains(Vector3 feet) => Contains(transform.position, radius, height, feet);

        public static bool Contains(Vector3 center, float radius, float height, Vector3 feet)
        {
            Vector2 apart = new Vector2(feet.x - center.x, feet.z - center.z);
            float above = feet.y - center.y;

            return apart.magnitude <= radius && above >= -BelowBaseTolerance && above <= height;
        }
    }
}
