using UnityEngine;

namespace DreamDuelArena.Editor
{
    /// <summary>What a layout hands to the map saver besides geometry: starts, items, point, boundary.</summary>
    public sealed class MapLayout
    {
        public Vector3[] Spawns;
        public float[] SpawnYaws;
        public Vector3[] Medkits;
        public Vector3[] Ammo;
        public Vector3 CapturePoint;
        public Vector3 BoundsSize;
    }
}
