using UnityEngine;

namespace DreamDuelArena.Gameplay.Maps
{
    /// <summary>
    /// A route the map promises, as data for the map tests: from this object's position and facing, hold the
    /// move input, jump, dash or slide after so many metres, and the player must (or must not) end near End. A
    /// wall route also needs this many ticks of wall running. It has no renderer and does nothing in a match.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapRouteComponent : MonoBehaviour
    {
        public const float Never = -1f;

        // Tighter than the horizontal tolerance: a platform 1.2 m up must not pass for the floor.
        private const float HeightTolerance = 0.5f;

        [SerializeField] private string description;
        [SerializeField] private Vector3 end;
        [SerializeField] private float tolerance = 1.5f;
        [SerializeField] private bool isEndHeightChecked = true;
        [SerializeField] private bool isReachExpected = true;
        [SerializeField] private float moveX;
        [SerializeField] private float moveY = 1f;
        [SerializeField] private float jumpAfterMetres = Never;
        [SerializeField] private float dashAfterMetres = Never;
        [SerializeField] private float slideAfterMetres = Never;
        [SerializeField] private int ticks = 120;
        [SerializeField] private int minWallRunTicks;

        public string Description => description;
        public Vector3 End => end;
        public float Tolerance => tolerance;
        public bool IsEndHeightChecked => isEndHeightChecked;
        public bool IsReachExpected => isReachExpected;
        public float MoveX => moveX;
        public float MoveY => moveY;
        public float JumpAfterMetres => jumpAfterMetres;
        public float DashAfterMetres => dashAfterMetres;
        public float SlideAfterMetres => slideAfterMetres;
        public int Ticks => ticks;
        public int MinWallRunTicks => minWallRunTicks;

        /// <summary>Whether a run that ended at this position (feet) counts as having reached the end.</summary>
        public bool IsAtEnd(Vector3 feet)
        {
            Vector2 apart = new Vector2(feet.x - end.x, feet.z - end.z);
            bool isLevel = !isEndHeightChecked || Mathf.Abs(feet.y - end.y) <= HeightTolerance;

            return apart.magnitude <= tolerance && isLevel;
        }
    }
}
