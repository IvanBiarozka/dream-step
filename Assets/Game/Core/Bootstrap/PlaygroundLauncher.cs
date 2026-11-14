using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Loop;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Bootstrap
{
    /// <summary>
    /// Starts the offline training session when the Playground scene is loaded over Bootstrap. It only builds the session
    /// once; all per-frame work runs through the application loop registered below, so it has no Update.
    /// </summary>
    public sealed class PlaygroundLauncher : MonoBehaviour
    {
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Camera viewCamera;

        private SessionScopeHost host;

        private void Start()
        {
            var root = FindAnyObjectByType<AppLifetimeScope>();
            if (root == null || root.Container == null)
            {
                Debug.LogError("Playground: start the game from the Bootstrap scene (Tools > Dream Duel Arena > Play Playground).");
                return;
            }
            host = root.Container.Resolve<SessionScopeHost>();
            var match = host.BeginSession().CreateMatch();
            var container = match.Container;
            var registry = container.Resolve<PlayerRegistry>();
            var inputSystem = container.Resolve<InputCollectSystem>();

            var player = container.Resolve<PlayerEntityFactory>().Spawn(playerPrefab, new EntityId(1), true, controls);
            player.GameObject.GetComponent<PlayerMoveComponent>().Initialize(spawnPoint.position, spawnPoint.eulerAngles.y);
            inputSystem.SetContext(InputContext.Gameplay);

            var simulation = new LocalSimulationSystem(registry, inputSystem);
            var frame = container.Resolve<FrameSystemGroup>();
            frame.Add(simulation);
            frame.Add(new PlayerCameraSystem(registry, simulation, viewCamera.transform));
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            host?.EndSession();
        }
    }
}
