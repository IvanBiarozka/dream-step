using UnityEngine;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Gameplay.Player;
using UnityEditor;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// Greybox pieces on a 1 m grid for map scenes (docs/research/2026-12-22-duel-map-design.md): floor, solid
    /// raised levels, wedge ramps, wall-run walls in the accent colour, columns, low cover, start screens, a
    /// solid boundary with an invisible ceiling, and route markers for the map tests. Everything goes under root.
    /// </summary>
    public sealed class GreyboxBuilder
    {
        public const float UpperLevel = 3f;
        public const float WallRunHeight = 5f;
        public const float BoundaryHeight = 8f;
        public const float CeilingHeight = 12f;

        private const float WallThickness = 0.6f;
        private const float RampExtraDepth = 0.2f;
        private const float ColumnSize = 2f;
        private const float ColumnHeight = 5f;
        private const float LowCoverHeight = 1.1f;
        private const float LowCoverWidth = 2f;
        private const float LowCoverDepth = 0.6f;
        private const float ScreenHeight = 4f;

        public static readonly Color Base = new Color(0.62f, 0.62f, 0.64f);
        public static readonly Color Warm = new Color(0.8f, 0.58f, 0.42f);
        public static readonly Color Cool = new Color(0.45f, 0.6f, 0.8f);
        public static readonly Color Accent = new Color(0.1f, 0.78f, 0.72f);
        public static readonly Color Boundary = new Color(0.27f, 0.27f, 0.32f);
        public static readonly Color Solid = new Color(0.5f, 0.5f, 0.53f);
        public static readonly Color Light = new Color(0.78f, 0.78f, 0.76f);

        private readonly Transform root;
        private readonly string prefix;

        public GreyboxBuilder(Transform root, string prefix)
        {
            this.root = root;
            this.prefix = prefix;
        }

        public GameObject Box(string name, Vector3 center, Vector3 size, Color color, float yaw = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Material(color);

            return go;
        }

        /// <summary>A raised level standing on the floor: its top is walkable at the given height.</summary>
        public void Level(string name, Vector3 corner, Vector3 opposite, float height, Color color)
        {
            // Corners may come in either order (a turned or mirrored half), so the size is always positive.
            Vector3 center = new Vector3((corner.x + opposite.x) * 0.5f, height * 0.5f, (corner.z + opposite.z) * 0.5f);
            Vector3 size = new Vector3(Mathf.Abs(opposite.x - corner.x), height, Mathf.Abs(opposite.z - corner.z));
            Box(name, center, size, color);
        }

        /// <summary>
        /// A ramp whose walking surface runs from bottom to top (both points on the surface, at its centre line).
        /// It is thick enough to reach the floor under its upper end, so nobody can walk under it.
        /// </summary>
        public void Ramp(string name, Vector3 bottom, Vector3 top, float width, Color color)
        {
            Vector3 along = top - bottom;
            float run = new Vector2(along.x, along.z).magnitude;
            float pitch = Mathf.Atan2(along.y, run) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            float depth = along.y / Mathf.Cos(pitch * Mathf.Deg2Rad) + RampExtraDepth;
            Quaternion rotation = Quaternion.Euler(-pitch, yaw, 0f);
            Vector3 center = (bottom + top) * 0.5f - rotation * Vector3.up * (depth * 0.5f);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(center, rotation);
            go.transform.localScale = new Vector3(width, depth, along.magnitude);
            go.GetComponent<Renderer>().sharedMaterial = Material(color);
        }

        /// <summary>A wall to run along: from one end to the other on the floor, accent coloured.</summary>
        public void RunWall(string name, Vector3 from, Vector3 to)
        {
            Wall(name, from, to, WallRunHeight, Accent).AddComponent<WallRunSurfaceComponent>();
        }

        public GameObject Wall(string name, Vector3 from, Vector3 to, float height, Color color)
        {
            Vector3 along = to - from;
            float yaw = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg;
            Vector3 center = (from + to) * 0.5f + Vector3.up * (height * 0.5f);

            return Box(name, center, new Vector3(WallThickness, height, along.magnitude), color, yaw);
        }

        public void Column(string name, Vector3 at)
        {
            Vector3 size = new Vector3(ColumnSize, ColumnHeight, ColumnSize);
            Box(name, at + Vector3.up * (ColumnHeight * 0.5f), size, Solid);
        }

        /// <summary>Low cover: hides a sliding player from shurikens and can be jumped onto.</summary>
        public void LowCover(string name, Vector3 at, float yaw)
        {
            Vector3 size = new Vector3(LowCoverWidth, LowCoverHeight, LowCoverDepth);
            Box(name, at + Vector3.up * (LowCoverHeight * 0.5f), size, Light, yaw);
        }

        /// <summary>The screen in front of a start: blocks the view from the centre and from the other start.</summary>
        public void Screen(string name, Vector3 at, float width, float yaw)
        {
            Vector3 size = new Vector3(width, ScreenHeight, WallThickness);
            Box(name, at + Vector3.up * (ScreenHeight * 0.5f), size, Solid, yaw);
        }

        /// <summary>
        /// The floor in two halves (warm on +z, cool on -z, so a player knows the side at a glance), a solid wall
        /// round the edge higher than anyone can reach, and an invisible ceiling above it.
        /// </summary>
        public void Enclosure(float sizeX, float sizeZ)
        {
            float halfX = sizeX * 0.5f;
            float halfZ = sizeZ * 0.5f;
            Box("FloorWarm", new Vector3(0f, -0.5f, halfZ * 0.5f), new Vector3(sizeX, 1f, halfZ), Tint(Warm));
            Box("FloorCool", new Vector3(0f, -0.5f, -halfZ * 0.5f), new Vector3(sizeX, 1f, halfZ), Tint(Cool));
            float x = halfX + WallThickness * 0.5f;
            float z = halfZ + WallThickness * 0.5f;
            BoundaryWall("BoundaryNorth", new Vector3(-halfX, 0f, z), new Vector3(halfX, 0f, z));
            BoundaryWall("BoundarySouth", new Vector3(-halfX, 0f, -z), new Vector3(halfX, 0f, -z));
            BoundaryWall("BoundaryEast", new Vector3(x, 0f, -halfZ), new Vector3(x, 0f, halfZ));
            BoundaryWall("BoundaryWest", new Vector3(-x, 0f, -halfZ), new Vector3(-x, 0f, halfZ));

            Vector3 ceilingSize = new Vector3(sizeX, 1f, sizeZ);
            GameObject ceiling = Box("Ceiling", new Vector3(0f, CeilingHeight, 0f), ceilingSize, Boundary);
            Object.DestroyImmediate(ceiling.GetComponent<MeshRenderer>());
        }

        /// <summary>A route for the map tests (MapRouteComponent); invisible and inert in a match.</summary>
        public void Route(string description, Vector3 start, float yaw, Vector3 end, RouteInput input)
        {
            GameObject go = new GameObject("Route " + description, typeof(MapRouteComponent));
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(start, Quaternion.Euler(0f, yaw, 0f));

            SerializedObject fields = new SerializedObject(go.GetComponent<MapRouteComponent>());
            fields.FindProperty("description").stringValue = description;
            fields.FindProperty("end").vector3Value = end;
            fields.FindProperty("tolerance").floatValue = input.Tolerance;
            fields.FindProperty("isEndHeightChecked").boolValue = input.IsEndHeightChecked;
            fields.FindProperty("isReachExpected").boolValue = input.IsReachExpected;
            fields.FindProperty("moveX").floatValue = input.MoveX;
            fields.FindProperty("moveY").floatValue = input.MoveY;
            fields.FindProperty("jumpAfterMetres").floatValue = input.JumpAfterMetres;
            fields.FindProperty("dashAfterMetres").floatValue = input.DashAfterMetres;
            fields.FindProperty("slideAfterMetres").floatValue = input.SlideAfterMetres;
            fields.FindProperty("ticks").intValue = input.Ticks;
            fields.FindProperty("minWallRunTicks").intValue = input.MinWallRunTicks;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        private void BoundaryWall(string name, Vector3 from, Vector3 to) =>
            Wall(name, from, to, BoundaryHeight, Boundary);

        // Floors are the base grey pulled towards the side's colour, so the halves read as tints, not paint.
        private static Color Tint(Color side) => Color.Lerp(Base, side, 0.35f);

        private Material Material(Color color)
        {
            string name = $"{prefix}_{ColorUtility.ToHtmlStringRGB(color)}";

            return PlaygroundTools.ColorMaterial(name, color);
        }
    }
}
