using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using DreamDuelArena.Editor;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Gameplay.Match;
using DreamDuelArena.Gameplay.Pickups;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEditor.SceneManagement;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>
    /// The duel maps against the rules of the map research: fair starts and items, the point in the middle,
    /// starts hidden from each other and from the point, wall-run walls of a usable size, nothing outside the
    /// boundary, and test routes present. The maps are opened as scenes, nothing is played.
    /// </summary>
    public sealed class MapLayoutTests
    {
        private const float EyeHeight = 1.6f;
        private const float FairnessMetres = 0.05f;
        private const float MinRunWall = 8f;
        private const float MaxRunWall = 16f;
        private const float MinRunWallHeight = 4f;

        // Beside the start screens of both maps, where nothing stands between the two players.
        private const float OpenGroundX = -6f;

        private static readonly string[] DuelMaps = { "MapRing", "MapCanyons" };

        private Scene scene;
        private MapComponent map;

        [TearDown]
        public void TearDown()
        {
            if (scene.IsValid())
                EditorSceneManager.CloseScene(scene, true);
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void BothStartsAreEquallyFarFromEveryKindOfItem(string sceneName)
        {
            Open(sceneName);
            Vector3 a = map.Spawns[0].position;
            Vector3 b = map.Spawns[1].position;

            foreach (PickupKind kind in new[] { PickupKind.Medkit, PickupKind.Shurikens })
            {
                float[] fromA = Distances(a, kind);
                float[] fromB = Distances(b, kind);

                Assert.That(fromA.Length, Is.GreaterThan(0), kind.ToString());

                for (int i = 0; i < fromA.Length; i++)
                    Assert.That(fromB[i], Is.EqualTo(fromA[i]).Within(FairnessMetres), kind.ToString());
            }
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void ThePointIsInTheMiddleAndBigEnoughForTwo(string sceneName)
        {
            Open(sceneName);
            CapturePointComponent point = Find<CapturePointComponent>().Single();
            Vector3 a = map.Spawns[0].position;
            Vector3 b = map.Spawns[1].position;

            Assert.That(Flat(point.transform.position), Is.EqualTo(Vector2.zero));
            Assert.That(point.Radius, Is.InRange(3f, 3.5f));
            float toA = Flat(a - point.transform.position).magnitude;
            float toB = Flat(b - point.transform.position).magnitude;
            Assert.That(toB, Is.EqualTo(toA).Within(FairnessMetres));
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void NeitherStartCanBeSeenFromTheOtherOrFromThePoint(string sceneName)
        {
            Open(sceneName);
            Vector3 eyes = Vector3.up * EyeHeight;
            Vector3 a = map.Spawns[0].position + eyes;
            Vector3 b = map.Spawns[1].position + eyes;
            Vector3 point = Find<CapturePointComponent>().Single().transform.position + eyes;

            Assert.That(Physics.Linecast(a, b), Is.True, "start to start");
            Assert.That(Physics.Linecast(point, a), Is.True, "point to A");
            Assert.That(Physics.Linecast(point, b), Is.True, "point to B");
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void WallRunWallsAreLongAndTallEnough(string sceneName)
        {
            Open(sceneName);
            List<WallRunSurfaceComponent> walls = Find<WallRunSurfaceComponent>().ToList();

            Assert.That(walls.Count, Is.GreaterThanOrEqualTo(2));

            foreach (WallRunSurfaceComponent wall in walls)
            {
                Vector3 size = wall.transform.lossyScale;
                Assert.That(size.z, Is.InRange(MinRunWall, MaxRunWall), wall.name);
                Assert.That(size.y, Is.GreaterThanOrEqualTo(MinRunWallHeight), wall.name);
            }
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void EverythingSolidIsInsideTheBoundaryAndClosedAbove(string sceneName)
        {
            Open(sceneName);
            Bounds boundary = map.Bounds;

            foreach (Collider solid in Find<Collider>().Where(IsSolid))
            {
                Assert.That(boundary.Contains(solid.bounds.min), Is.True, solid.name);
                Assert.That(boundary.Contains(solid.bounds.max), Is.True, solid.name);
            }

            Assert.That(Physics.Raycast(Vector3.up, Vector3.up, 30f), Is.True, "a ceiling over the arena");
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void AStartScreenStopsASwordThatHitsInTheOpen(string sceneName)
        {
            Open(sceneName);
            MotorSettings settings = new MotorSettings();
            MeleeSystem melee = new MeleeSystem(settings, scene.GetPhysicsScene());
            float screenZ = Find<Transform>().Single(IsStartScreen).position.z;
            List<DamageEvent> open = Swing(melee, new Vector3(OpenGroundX, 0.03f, screenZ));
            List<DamageEvent> behindScreen = Swing(melee, new Vector3(0f, 0.03f, screenZ));

            Assert.That(open.Count, Is.EqualTo(1), "the same swing in the open");
            Assert.That(behindScreen, Is.Empty, "through the screen");
        }

        [TestCaseSource(nameof(DuelMaps))]
        public void TheMapCarriesTestRoutes(string sceneName)
        {
            Open(sceneName);

            Assert.That(Find<MapRouteComponent>().Count(), Is.GreaterThanOrEqualTo(4));
        }

        // Attacker 1.5 m north of the line, target 1 m south of it, facing it: well within reach of the sword.
        private static List<DamageEvent> Swing(MeleeSystem melee, Vector3 onLine)
        {
            Vector3 attackerAt = onLine + Vector3.forward * 1.5f;
            PlayerMoveState attackerMove = new PlayerMoveState { Position = attackerAt, Yaw = 180f };
            PlayerActionState swinging = new PlayerActionState { AttackPhase = AttackPhase.Active, AttackId = 1 };
            PlayerMoveState targetMove = new PlayerMoveState { Position = onLine + Vector3.back * 1f, Yaw = 0f };
            Combatant attacker = new Combatant(1, attackerMove, swinging, true, false);
            Combatant target = new Combatant(2, targetMove, default, true, false);
            List<DamageEvent> events = new List<DamageEvent>();
            melee.CollectFor(attacker, new[] { attacker, target }, events);

            return events;
        }

        private static bool IsSolid(Collider collider) => !collider.isTrigger;

        private static bool IsStartScreen(Transform item) => item.name == "ScreenA";

        private static Vector2 Flat(Vector3 value) => new Vector2(value.x, value.z);

        private void Open(string sceneName)
        {
            scene = EditorSceneManager.OpenScene($"{MapTools.MapFolder}/{sceneName}.unity", OpenSceneMode.Additive);
            map = Find<MapComponent>().Single();
            Physics.SyncTransforms();
        }

        private IEnumerable<T> Find<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>());

        private float[] Distances(Vector3 from, PickupKind kind) =>
            Find<PickupComponent>()
                .Where(pickup => pickup.Kind == kind)
                .Select(pickup => Vector3.Distance(from, pickup.transform.position))
                .OrderBy(distance => distance)
                .ToArray();
    }
}
