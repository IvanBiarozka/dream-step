using DreamDuelArena.Gameplay.Maps;

namespace DreamDuelArena.Editor
{
    /// <summary>How a map-test route is driven and judged; see MapRouteComponent.</summary>
    public sealed class RouteInput
    {
        public float MoveX;
        public float MoveY = 1f;
        public float JumpAfterMetres = MapRouteComponent.Never;
        public float DashAfterMetres = MapRouteComponent.Never;
        public float SlideAfterMetres = MapRouteComponent.Never;
        public int Ticks = 120;
        public int MinWallRunTicks;
        public float Tolerance = 1.5f;
        public bool IsEndHeightChecked = true;
        public bool IsReachExpected = true;
    }
}
