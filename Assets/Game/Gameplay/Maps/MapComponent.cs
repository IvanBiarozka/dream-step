using UnityEngine;

namespace DreamDuelArena.Gameplay.Maps
{
    /// <summary>
    /// The root of a map scene: its id, the two spawn points and the technical boundary. Items and the capture
    /// point are ordinary components in the same scene; the map loader finds them there.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MapComponent : MonoBehaviour
    {
        [SerializeField] private string mapId;
        [SerializeField] private Transform[] spawns = new Transform[0];

        [Tooltip("Technical boundary of the map: leaving this box loses the round.")]
        [SerializeField] private Vector3 boundsCenter = new Vector3(0f, 10f, 0f);

        [SerializeField] private Vector3 boundsSize = new Vector3(60f, 40f, 60f);

        public string MapId => mapId;
        public Transform[] Spawns => spawns;
        public Bounds Bounds => new Bounds(boundsCenter, boundsSize);

        /// <summary>
        /// A fingerprint of the map's solid geometry. Server and clients compute it after loading; different
        /// numbers mean different collision, and that client may not play.
        /// </summary>
        public uint CollisionHash()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>();
            Bounds[] solid = new Bounds[colliders.Length];
            int count = 0;

            foreach (Collider collider in colliders)
            {
                if (!collider.isTrigger)
                    solid[count++] = collider.bounds;
            }

            return MapHashSystem.Hash(mapId, solid, count);
        }
    }
}
