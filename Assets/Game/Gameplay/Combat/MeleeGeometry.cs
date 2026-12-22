using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>Pure geometry of the sword: a swept sphere along the aim against a player's capsule.</summary>
    public static class MeleeGeometry
    {
        private const float Epsilon = 1e-6f;

        /// <summary>The unit aim direction for a yaw and a pitch in degrees (positive pitch looks up).</summary>
        public static Vector3 Aim(float yaw, float pitch) => Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;

        /// <summary>
        /// True when the sphere of sweepRadius moved from origin along direction for range touches the capsule;
        /// distance is how far along the aim the closest approach lies.
        /// </summary>
        public static bool TrySweep(
            Vector3 origin,
            Vector3 direction,
            float range,
            float sweepRadius,
            Vector3 capsuleBottom,
            Vector3 capsuleTop,
            float capsuleRadius,
            out float distance)
        {
            Vector3 end = origin + direction * range;
            float squared = ClosestPoints(origin, end, capsuleBottom, capsuleTop, out float onRay, out float onAxis);
            float reach = sweepRadius + capsuleRadius;
            distance = onRay * range;

            return squared <= reach * reach;
        }

        /// <summary>Squared distance between segments p1-q1 and p2-q2; s and t place the closest points.</summary>
        public static float ClosestPoints(
            Vector3 p1,
            Vector3 q1,
            Vector3 p2,
            Vector3 q2,
            out float s,
            out float t)
        {
            Vector3 d1 = q1 - p1;
            Vector3 d2 = q2 - p2;
            Vector3 r = p1 - p2;
            float a = Vector3.Dot(d1, d1);
            float e = Vector3.Dot(d2, d2);
            float f = Vector3.Dot(d2, r);

            if (a <= Epsilon && e <= Epsilon)
            {
                s = 0f;
                t = 0f;
            }
            else if (a <= Epsilon)
            {
                s = 0f;
                t = Mathf.Clamp01(f / e);
            }
            else
            {
                float c = Vector3.Dot(d1, r);

                if (e <= Epsilon)
                {
                    t = 0f;
                    s = Mathf.Clamp01(-c / a);
                }
                else
                {
                    float b = Vector3.Dot(d1, d2);
                    float denominator = a * e - b * b;
                    s = denominator > Epsilon ? Mathf.Clamp01((b * f - c * e) / denominator) : 0f;
                    t = (b * s + f) / e;

                    if (t < 0f)
                    {
                        t = 0f;
                        s = Mathf.Clamp01(-c / a);
                    }
                    else if (t > 1f)
                    {
                        t = 1f;
                        s = Mathf.Clamp01((b - c) / a);
                    }
                }
            }

            Vector3 closest1 = p1 + d1 * s;
            Vector3 closest2 = p2 + d2 * t;

            return (closest1 - closest2).sqrMagnitude;
        }
    }
}
