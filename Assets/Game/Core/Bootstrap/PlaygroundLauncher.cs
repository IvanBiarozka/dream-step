using UnityEngine;
using UnityEngine.InputSystem;
using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Loop;
using VContainer;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Bootstrap
{
    /// <summary>
    /// Starts the offline training session when the Playground scene is loaded over Bootstrap. It only builds
    /// the session once; all per-frame work runs through the application loop registered below, so it has no Update.
    /// </summary>
    public sealed class PlaygroundLauncher : MonoBehaviour
    {
        private const string MissingBootstrapMessage =
            "Playground: start the game from the Bootstrap scene (Tools > Dream Duel Arena > Play Playground).";

        private const int LocalPlayerId = 1;

        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Camera viewCamera;

        private SessionScopeHost host;

        private void Start()
        {
            AppLifetimeScope root = FindAnyObjectByType<AppLifetimeScope>();

            if (root == null || root.Container == null)
            {
                Debug.LogError(MissingBootstrapMessage);
                return;
            }

            host = root.Container.Resolve<SessionScopeHost>();
            MatchLifetimeScope match = host.BeginSession().CreateMatch();
            IObjectResolver container = match.Container;
            PlayerRegistry registry = container.Resolve<PlayerRegistry>();
            InputCollectSystem inputSystem = container.Resolve<InputCollectSystem>();

            SpawnLocalPlayer(container);
            inputSystem.SetContext(InputContext.Gameplay);

            LocalSimulationSystem simulation = new LocalSimulationSystem(registry, inputSystem);
            FrameSystemGroup frame = container.Resolve<FrameSystemGroup>();
            frame.Add(simulation);
            frame.Add(new PlayerCameraSystem(registry, simulation, viewCamera.transform));
            frame.Add(new PlayerBodyTiltSystem(registry));

            Cursor.lockState = CursorLockMode.Locked;
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            host?.EndSession();
        }

        private void SpawnLocalPlayer(IObjectResolver container)
        {
            PlayerEntityFactory factory = container.Resolve<PlayerEntityFactory>();
            PlayerEntityFactory.SpawnedPlayer player =
                factory.Spawn(playerPrefab, new EntityId(LocalPlayerId), true, controls);
            PlayerMoveComponent move = player.GameObject.GetComponent<PlayerMoveComponent>();
            move.Initialize(spawnPoint.position, spawnPoint.eulerAngles.y);
            player.GameObject.GetComponent<PlayerActionComponent>().Initialize(move.Settings);
            player.GameObject.GetComponent<PlayerCombatComponent>().Initialize(LocalPlayerId, move.Settings);
        }
    }
}
