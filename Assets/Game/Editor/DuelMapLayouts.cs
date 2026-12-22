using UnityEngine;
using DreamDuelArena.Gameplay.Maps;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// The two duel maps and the training room as greybox, after the concepts of
    /// docs/research/2026-12-22-duel-map-design.md. "Кольцо" is built as one half and turned 180° about the
    /// centre, "Каньоны" as one quarter mirrored in both axes, so both sides get exactly the same distances.
    /// Centre is (0, 0, 0); the A start is on +z (warm half), B on -z (cool half).
    /// </summary>
    public static class DuelMapLayouts
    {
        public const float RingSize = 44f;
        public const float CanyonsWidth = 40f;
        public const float CanyonsLength = 44f;
        public const float TrainingWidth = 72f;
        public const float TrainingLength = 52f;
        public const float CaptureRadius = 3.5f;

        private const float Feet = 0.03f;
        private const float ItemHeight = 0.5f;
        private const float StartZ = 19f;
        private const float Up = GreyboxBuilder.UpperLevel;

        /// <summary>
        /// Kольцо, 44 x 44 m: L-shaped balconies in two corners, wall-run corners in the other two, columns that
        /// break the long east-west line, medkits on the cross line through the centre.
        /// </summary>
        public static MapLayout BuildRing(GreyboxBuilder b)
        {
            b.Enclosure(RingSize, RingSize);

            foreach (float s in new[] { 1f, -1f })
            {
                string side = s > 0f ? "A" : "B";
                b.Level("Balcony" + side + "Long", Turn(8f, 18f, s), Turn(22f, 22f, s), Up, Upper(s));
                b.Level("Balcony" + side + "Short", Turn(16f, 6f, s), Turn(22f, 18f, s), Up, Upper(s));
                b.Ramp("RampStart" + side, Turn(2f, 20f, s), Raised(Turn(8f, 20f, s)), 4f, Upper(s));
                b.Ramp("RampMedkit" + side, Turn(19f, 2f, s), Raised(Turn(19f, 7f, s)), 4f, Upper(s));
                b.Screen("Screen" + side, Turn(0f, 15f, s), 6f, 0f);
                b.LowCover("CoverStart" + side, Turn(-9f, 15f, s), 0f);
                b.LowCover("CoverWest" + side, Turn(-15f, 4f, s), 90f);
                b.LowCover("CoverPoint" + side, Turn(0f, 5f, s), 0f);
                b.RunWall("RunWallLong" + side, Turn(11f, 6f, s), Turn(11f, 18f, s));
                b.RunWall("RunWallCross" + side, Turn(-17f, 12f, s), Turn(-5f, 12f, s));
                b.Column("Column" + side, Turn(5f, 8f, s));
                b.Column("ColumnMid" + side, Turn(7f, 0f, s));
                RingRoutes(b, s, side);
            }

            return new MapLayout
            {
                Spawns = new[] { new Vector3(0f, Feet, StartZ), new Vector3(0f, Feet, -StartZ) },
                SpawnYaws = new[] { 180f, 0f },
                Medkits = new[] { new Vector3(19f, ItemHeight, 0f), new Vector3(-19f, ItemHeight, 0f) },
                Ammo = new[] { OnBalcony(Turn(19f, 20f, 1f)), OnBalcony(Turn(19f, 20f, -1f)) },
                CapturePoint = new Vector3(0f, 0.01f, 0f),
                BoundsSize = new Vector3(RingSize + 6f, 40f, RingSize + 6f),
            };
        }

        /// <summary>
        /// Каньоны, 40 x 44 m: a courtyard with the point, a balcony over it on each side, and a 4 m canyon along
        /// each long edge between the boundary and a wall-run wall, with a medkit in the middle of it.
        /// </summary>
        public static MapLayout BuildCanyons(GreyboxBuilder b)
        {
            b.Enclosure(CanyonsWidth, CanyonsLength);

            foreach (float sz in new[] { 1f, -1f })
            {
                string side = sz > 0f ? "A" : "B";
                b.Level("Balcony" + side, Mirror(-11f, 10f, 1f, sz), Mirror(11f, 14f, 1f, sz), Up, Upper(sz));
                b.Screen("Screen" + side, Mirror(0f, 16f, 1f, sz), 8f, 0f);

                foreach (float sx in new[] { 1f, -1f })
                {
                    string quarter = side + (sx > 0f ? "East" : "West");
                    Vector3 top = Raised(Mirror(8.5f, 14f, sx, sz));
                    b.Ramp("Ramp" + quarter, Mirror(8.5f, 19.2f, sx, sz), top, 3f, Upper(sz));
                    b.RunWall("CanyonWall" + quarter, Mirror(15.8f, 6f, sx, sz), Mirror(15.8f, 18f, sx, sz));
                    b.LowCover("Cover" + quarter, Mirror(9f, 8f, sx, sz), 0f);
                    b.Column("Column" + quarter, Mirror(5f, 4f, sx, sz));
                }

                CanyonRoutes(b, sz, side);
            }

            return new MapLayout
            {
                Spawns = new[] { new Vector3(0f, Feet, StartZ), new Vector3(0f, Feet, -StartZ) },
                SpawnYaws = new[] { 180f, 0f },
                Medkits = new[] { new Vector3(18f, ItemHeight, 0f), new Vector3(-18f, ItemHeight, 0f) },
                Ammo = new[]
                {
                    new Vector3(0f, Up + ItemHeight, 12f),
                    new Vector3(0f, Up + ItemHeight, -12f),
                    new Vector3(0f, ItemHeight, 0f),
                },
                CapturePoint = new Vector3(0f, 0.01f, 0f),
                BoundsSize = new Vector3(CanyonsWidth + 6f, 40f, CanyonsLength + 6f),
            };
        }

        /// <summary>
        /// The training room: the metrics of the research report as lanes, each with a route the tests run with the
        /// real motor (gaps 4 / 6 / 7 m, ledges 1.2 / 1.5 / 2.5 m, a 1.1 m slide opening, wall-run walls 6 / 8 / 12 /
        /// 16 m, a 4 m bounce corridor, shuriken targets at 10 / 20 / 30 m). Training is played alone, with no match.
        /// </summary>
        public static MapLayout BuildTraining(GreyboxBuilder b)
        {
            b.Enclosure(TrainingWidth, TrainingLength);
            GapLane(b, -30f, 4f, null, true);
            GapLane(b, -24f, 6f, null, false);
            GapLane(b, -18f, 7f, 13.5f, true);
            LedgeLane(b, -8f, 1.2f, true);
            LedgeLane(b, -2f, 1.5f, true);
            LedgeLane(b, 4f, 2.5f, false);
            SlideLane(b, 12f);
            RunWallLane(b, 18f, 6f);
            RunWallLane(b, 22f, 8f);
            RunWallLane(b, 26f, 12f);
            RunWallLane(b, 30f, 16f);
            ShurikenTargets(b);

            return new MapLayout
            {
                Spawns = new[] { new Vector3(-2f, Feet, 20f), new Vector3(2f, Feet, 20f) },
                SpawnYaws = new[] { 180f, 180f },
                Medkits = new[] { new Vector3(-6f, ItemHeight, 16f) },
                Ammo = new[] { new Vector3(6f, ItemHeight, 16f) },
                CapturePoint = new Vector3(0f, 0.01f, 8f),
                BoundsSize = new Vector3(TrainingWidth + 6f, 40f, TrainingLength + 6f),
            };
        }

        private static void RingRoutes(GreyboxBuilder b, float s, string side)
        {
            b.Route(
                "Кольцо " + side + ": рампа у старта на балкон",
                Turn(0f, 20f, s) + Vector3.up * Feet,
                Facing(90f, s),
                Turn(12f, 20f, s) + Vector3.up * (Up + Feet),
                new RouteInput { Ticks = 90, Tolerance = 3f });
            b.Route(
                "Кольцо " + side + ": с балкона по рампе к аптечке",
                Turn(19f, 10f, s) + Vector3.up * (Up + Feet),
                Facing(180f, s),
                Turn(19f, 0.5f, s) + Vector3.up * Feet,
                new RouteInput { Ticks = 75, Tolerance = 2f });
            b.Route(
                "Кольцо " + side + ": бег по длинной стене",
                Turn(Hug(11f), 3f, s) + Vector3.up * Feet,
                Facing(0f, s),
                Turn(Hug(11f), 12f, s),
                new RouteInput
                {
                    MoveX = -0.3f,
                    JumpAfterMetres = 3f,
                    Ticks = 100,
                    MinWallRunTicks = 30,
                    Tolerance = 12f,
                    IsEndHeightChecked = false,
                });
        }

        private static void CanyonRoutes(GreyboxBuilder b, float sz, string side)
        {
            b.Route(
                "Каньоны " + side + ": рампа на балкон",
                Mirror(8.5f, 21f, 1f, sz) + Vector3.up * Feet,
                sz > 0f ? 180f : 0f,
                Mirror(8.5f, 12f, 1f, sz) + Vector3.up * (Up + Feet),
                new RouteInput { Ticks = 65, Tolerance = 2.5f });
            b.Route(
                "Каньоны " + side + ": бег по стене каньона",
                Mirror(Hug(15.8f), 3f, 1f, sz) + Vector3.up * Feet,
                sz > 0f ? 0f : 180f,
                Mirror(Hug(15.8f), 12f, 1f, sz),
                new RouteInput
                {
                    MoveX = sz > 0f ? -0.3f : 0.3f,
                    JumpAfterMetres = 3f,
                    Ticks = 100,
                    MinWallRunTicks = 30,
                    Tolerance = 12f,
                    IsEndHeightChecked = false,
                });
            b.Route(
                "Каньоны " + side + ": каньон проходим насквозь",
                Mirror(18f, -20f, 1f, sz) + Vector3.up * Feet,
                sz > 0f ? 0f : 180f,
                Mirror(18f, 21.3f, 1f, sz) + Vector3.up * Feet,
                new RouteInput { Ticks = 330, Tolerance = 2f });
        }

        // Two platforms 1.2 m high with a gap; the run-up is 12 m, so the jump starts at full speed.
        private static void GapLane(GreyboxBuilder b, float x, float gap, float? dashAfter, bool isReachExpected)
        {
            const float height = 1.2f;
            const float edge = -10f;
            string name = $"Gap{gap:0}m";
            Color color = GreyboxBuilder.Light;
            b.Level(name + "RunUp", new Vector3(x - 2f, 0f, -22f), new Vector3(x + 2f, 0f, edge), height, color);
            Vector3 landing = new Vector3(x - 2f, 0f, edge + gap);
            b.Level(name + "Landing", landing, new Vector3(x + 2f, 0f, edge + gap + 8f), height, color);
            b.Level(name + "Step", new Vector3(x - 2f, 0f, -24f), new Vector3(x + 2f, 0f, -22f), 0.4f, color);
            b.Route(
                $"Тренировка: зазор {gap:0} м" + (dashAfter.HasValue ? " с рывком" : string.Empty),
                new Vector3(x, height + Feet, -21f),
                0f,
                new Vector3(x, height + Feet, edge + gap + 4f),
                new RouteInput
                {
                    JumpAfterMetres = 10.3f,
                    DashAfterMetres = dashAfter ?? MapRouteComponent.Never,
                    Ticks = 150,
                    Tolerance = 3.5f,
                    IsReachExpected = isReachExpected,
                });
        }

        private static void LedgeLane(GreyboxBuilder b, float x, float height, bool isReachExpected)
        {
            const float face = -14f;
            Vector3 near = new Vector3(x - 2f, 0f, face);
            b.Level($"Ledge{height:0.0}m", near, new Vector3(x + 2f, 0f, face + 6f), height, GreyboxBuilder.Light);
            b.Route(
                $"Тренировка: уступ {height:0.0} м",
                new Vector3(x, Feet, -22f),
                0f,
                new Vector3(x, height + Feet, face + 3f),
                new RouteInput
                {
                    JumpAfterMetres = 6.5f,
                    Ticks = 90,
                    Tolerance = 2.5f,
                    IsReachExpected = isReachExpected,
                });
        }

        // A bar from 1.1 m up: walking into it stops a standing player, a slide goes under.
        private static void SlideLane(GreyboxBuilder b, float x)
        {
            const float bottom = 1.1f;
            const float barZ = -10f;
            b.Box("SlideBar", new Vector3(x, bottom + 1f, barZ), new Vector3(4f, 2f, 1f), GreyboxBuilder.Solid);
            foreach (float side in new[] { -2.3f, 2.3f })
            {
                Vector3 from = new Vector3(x + side, 0f, barZ - 3f);
                b.Wall("SlideSide", from, new Vector3(x + side, 0f, barZ + 3f), 3f, GreyboxBuilder.Solid);
            }

            Vector3 start = new Vector3(x, Feet, -20f);
            Vector3 beyond = new Vector3(x, Feet, barZ + 3f);
            RouteInput walk = new RouteInput { Ticks = 120, Tolerance = 2f, IsReachExpected = false };
            RouteInput slide = new RouteInput { SlideAfterMetres = 6f, Ticks = 120, Tolerance = 2.5f };
            b.Route("Тренировка: проём 1,1 м пешком", start, 0f, beyond, walk);
            b.Route("Тренировка: проём 1,1 м подкатом", start, 0f, beyond, slide);
        }

        private static void RunWallLane(GreyboxBuilder b, float x, float length)
        {
            const float startZ = -8f;
            b.RunWall($"RunWall{length:0}m", new Vector3(x, 0f, startZ), new Vector3(x, 0f, startZ + length));
            b.Route(
                $"Тренировка: стена {length:0} м",
                new Vector3(Hug(x), Feet, startZ - 3f),
                0f,
                new Vector3(Hug(x), 0f, startZ + length * 0.5f),
                new RouteInput
                {
                    MoveX = -0.3f,
                    JumpAfterMetres = 3f,
                    Ticks = 100,
                    MinWallRunTicks = length >= 8f ? 30 : 15,
                    Tolerance = length + 8f,
                    IsEndHeightChecked = false,
                });
        }

        // Thin posts at 10, 20 and 30 m from a marked stand, for throwing practice.
        private static void ShurikenTargets(GreyboxBuilder b)
        {
            b.Box("ThrowStand", new Vector3(-20f, 0.05f, 10f), new Vector3(2f, 0.1f, 2f), GreyboxBuilder.Accent);

            foreach (float distance in new[] { 10f, 20f, 30f })
            {
                Vector3 at = new Vector3(-20f + distance, 1f, 10f);
                b.Box($"Target{distance:0}m", at, new Vector3(0.4f, 2f, 0.4f), GreyboxBuilder.Warm);
            }
        }

        // The other half of a 180°-symmetric map: x and z both change sign.
        private static Vector3 Turn(float x, float z, float s) => new Vector3(s * x, 0f, s * z);

        private static Vector3 Mirror(float x, float z, float sx, float sz) => new Vector3(sx * x, 0f, sz * z);

        // A metre east of a wall centred on x. Wall routes start 3 m before the wall and jump there: drifting
        // towards it, the player meets the side of the wall in the air, which is how a wall run starts (touching
        // it on the ground or meeting its end face does not).
        private static float Hug(float wallX) => wallX + 0.3f + 0.4f + 1f;

        private static Vector3 Raised(Vector3 point) => point + Vector3.up * Up;

        private static Vector3 OnBalcony(Vector3 point) => point + Vector3.up * (Up + ItemHeight);

        private static float Facing(float yaw, float s) => s > 0f ? yaw : yaw + 180f;

        private static Color Upper(float side) => side > 0f ? GreyboxBuilder.Warm : GreyboxBuilder.Cool;
    }
}
