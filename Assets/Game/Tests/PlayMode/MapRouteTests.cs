using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Infrastructure.Content;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    /// <summary>
    /// Plays every route a map promises (MapRouteComponent) with the real motor on the loaded map: ramps lead up,
    /// walls can be run along, the training room's gaps, ledges and slide opening behave as its signs say.
    /// </summary>
    public sealed class MapRouteTests
    {
        private const float Dt = 1f / 60f;

        private static readonly string[] Maps = { "MapRing", "MapCanyons", "MapTraining" };

        private readonly ContentLoader loader = new ContentLoader();

        [UnityTest]
        public IEnumerator EveryRouteOfTheMapBehavesAsPromised([ValueSource(nameof(Maps))] string sceneName) =>
            UniTask.ToCoroutine(async () =>
            {
                MapLease lease = await loader.LoadMapAsync(sceneName, CancellationToken.None);
                Physics.SyncTransforms();
                List<string> failures = new List<string>();
                int routes = 0;

                foreach (MapRouteComponent route in Routes(lease.Scene))
                {
                    routes++;
                    string failure = Play(route, lease.Scene.GetPhysicsScene());

                    if (failure != null)
                        failures.Add(failure);
                }

                lease.Dispose();

                Assert.That(routes, Is.GreaterThan(0));
                Assert.That(failures, Is.Empty, string.Join("\n", failures));
            });

        /// <summary>Drives one route; returns why it failed, or null.</summary>
        private static string Play(MapRouteComponent route, PhysicsScene physics)
        {
            MotorSettings settings = new MotorSettings();
            PlayerMoveSystem motor = new PlayerMoveSystem(settings, physics);
            PlayerActionSystem actionSystem = new PlayerActionSystem(settings);
            PlayerActionState actions = default;
            Vector3 start = route.transform.position;
            PlayerMoveState state = new PlayerMoveState { Position = start, Yaw = route.transform.eulerAngles.y };
            bool hasJumped = false;
            bool hasDashed = false;
            bool hasSlid = false;
            int wallRunTicks = 0;

            for (uint tick = 1; tick <= route.Ticks; tick++)
            {
                float travelled = new Vector2(state.Position.x - start.x, state.Position.z - start.z).magnitude;
                InputButtons pressed = InputButtons.None;
                pressed |= Once(ref hasJumped, route.JumpAfterMetres, travelled, InputButtons.Jump);
                pressed |= Once(ref hasDashed, route.DashAfterMetres, travelled, InputButtons.Dash);
                pressed |= Once(ref hasSlid, route.SlideAfterMetres, travelled, InputButtons.Slide);
                PlayerInputFrame frame = new PlayerInputFrame(
                    tick,
                    1,
                    tick,
                    route.MoveX,
                    route.MoveY,
                    0f,
                    0f,
                    InputButtons.None,
                    pressed,
                    InputButtons.None);
                actionSystem.Step(ref actions, state, frame);
                motor.Step(ref state, frame, new TickContext(tick, 1, Dt), actions);

                if (state.IsWallRunning)
                    wallRunTicks++;

            }

            bool isAtEnd = route.IsAtEnd(state.Position);

            if (isAtEnd != route.IsReachExpected)
            {
                string expected = route.IsReachExpected ? "should reach" : "should not reach";
                return $"{route.Description}: {expected} {route.End}, ended at {state.Position}";
            }

            if (wallRunTicks < route.MinWallRunTicks)
                return $"{route.Description}: ran on the wall {wallRunTicks} ticks, needs {route.MinWallRunTicks}";

            return null;
        }

        private static InputButtons Once(ref bool isDone, float afterMetres, float travelled, InputButtons button)
        {
            if (isDone || afterMetres < 0f || travelled < afterMetres)
                return InputButtons.None;

            isDone = true;
            return button;
        }

        private static IEnumerable<MapRouteComponent> Routes(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (MapRouteComponent route in root.GetComponentsInChildren<MapRouteComponent>())
                    yield return route;
            }
        }
    }
}
