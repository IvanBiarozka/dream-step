using UnityEngine;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// Puts the visible body of a remote player at the interpolated pose. Only the body child moves: the root and
    /// the motor state stay where the simulation put them.
    /// </summary>
    public static class RemoteVisualSystem
    {
        /// <param name="localOffset">Where the body sits under the root when nothing moves it.</param>
        public static void Apply(Transform body, Vector3 localOffset, Vector3 position, float yaw)
        {
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            body.SetPositionAndRotation(position + facing * localOffset, facing);
        }
    }
}
