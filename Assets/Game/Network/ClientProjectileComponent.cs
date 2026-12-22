using UnityEngine;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using FishNet;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Client side of the shurikens: owns the view pool and moves it every frame from the TimeManager frame event
    /// (there is no Update). A view stops at the first wall on its line, so it does not fly through a wall while the
    /// server's end message is on its way. The views never decide a hit.
    /// </summary>
    public sealed class ClientProjectileComponent : MonoBehaviour
    {
        // A remote shuriken that arrives late is moved ahead by its age, but never by more than this.
        private const float MaxCatchUpSeconds = 0.5f;

        [SerializeField] private GameObject shurikenPrefab;

        private NetworkManager manager;
        private ProjectileViewPool pool;

        private float TickSeconds => (float)manager.TimeManager.TickDelta;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            pool = new ProjectileViewPool(shurikenPrefab, transform);

            if (manager != null)
                manager.TimeManager.OnUpdate += OnFrame;
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.TimeManager.OnUpdate -= OnFrame;

            pool?.Clear();
        }

        public void ShowPreview(int ownerId, ushort throwId, Vector3 origin, Vector3 direction, MotorSettings settings)
        {
            if (pool == null)
                return;

            float distance = VisibleDistance(origin, direction, settings);
            pool.ShowPreview(ownerId, throwId, origin, direction, settings.ShurikenSpeed, distance);
        }

        public void ShowConfirmed(
            int ownerId,
            ushort throwId,
            Vector3 origin,
            Vector3 direction,
            uint spawnTick,
            MotorSettings settings)
        {
            if (pool == null)
                return;

            float distance = VisibleDistance(origin, direction, settings);
            float late = TicksSince(spawnTick) * TickSeconds;
            float age = Mathf.Clamp(late, 0f, MaxCatchUpSeconds);
            pool.ShowConfirmed(ownerId, throwId, origin, direction, settings.ShurikenSpeed, distance, age);
        }

        public void Hide(int ownerId, ushort throwId) => pool?.Hide(ownerId, throwId);

        private float VisibleDistance(Vector3 origin, Vector3 direction, MotorSettings settings)
        {
            float range = settings.ShurikenSpeed * settings.ShurikenLifetimeTicks * TickSeconds;
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();

            bool hitsWall = physics.SphereCast(
                origin,
                settings.ShurikenRadius,
                direction,
                out RaycastHit hit,
                range,
                settings.CollisionMask,
                QueryTriggerInteraction.Ignore);

            return hitsWall ? hit.distance : range;
        }

        private long TicksSince(uint tick) => (long)manager.TimeManager.Tick - tick;

        private void OnFrame() => pool.Advance(Time.deltaTime);
    }
}
