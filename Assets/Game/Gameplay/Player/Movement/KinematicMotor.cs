using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Sweep-and-slide capsule mover on one PhysicsScene. No Rigidbody and no hidden state: the capsule
    /// always rests SkinWidth away from geometry, so casts never start in contact.
    /// </summary>
    public sealed class KinematicMotor
    {
        private const int MaxSlideIterations = 4;
        private const float MinDistance = 1e-5f;
        private const float StepProgressTolerance = 1e-3f; // metres of horizontal progress that count as a real gain
        private const float FloorProbeSkins = 2f; // settle cast reaches this many skin widths below the lifted capsule
        private const float SurfaceRaySkins = 3f; // length of the ray that resolves the true surface normal

        private readonly MotorSettings settings;
        private readonly PhysicsScene scene;
        private readonly float minGroundNormalY;

        public KinematicMotor(MotorSettings settings, PhysicsScene scene)
        {
            this.settings = settings;
            this.scene = scene;
            CapsuleHeight = settings.Height;
            minGroundNormalY = Mathf.Cos(settings.MaxSlopeAngle * Mathf.Deg2Rad);
        }

        /// <summary>Height of the capsule in every query; set from the stance each tick.</summary>
        public float CapsuleHeight { get; set; }

        public bool IsWalkable(Vector3 normal) => normal.y >= minGroundNormalY;

        /// <summary>Casts the capsule standing at feet position; hit.distance is the travel of the capsule.</summary>
        public bool Cast(Vector3 feet, Vector3 direction, float distance, out RaycastHit hit)
        {
            Vector3 bottom = feet + Vector3.up * settings.Radius;
            Vector3 top = feet + Vector3.up * (CapsuleHeight - settings.Radius);

            return scene.CapsuleCast(
                bottom,
                top,
                settings.Radius,
                direction,
                out hit,
                distance,
                settings.CollisionMask,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when the standing capsule fits at feet: nothing within the extra height above.</summary>
        public bool CanStandUp(Vector3 feet)
        {
            float extraHeight = settings.Height - CapsuleHeight;

            return extraHeight <= 0f || !Cast(feet, Vector3.up, extraHeight + settings.SkinWidth, out RaycastHit _);
        }

        /// <summary>Walkable ground within probeDistance below feet.</summary>
        public bool ProbeGround(Vector3 feet, float probeDistance, out RaycastHit hit)
        {
            return Cast(feet, Vector3.down, settings.SkinWidth + probeDistance, out hit) && IsWalkable(hit.normal);
        }

        /// <summary>Moves by delta, sliding along what it touches; velocity loses the part pushing in.</summary>
        public void Slide(ref Vector3 position, ref Vector3 velocity, Vector3 delta)
        {
            for (int i = 0; i < MaxSlideIterations; i++)
            {
                float distance = delta.magnitude;

                if (distance < MinDistance)
                    return;

                Vector3 direction = delta / distance;

                if (!Cast(position, direction, distance + settings.SkinWidth, out RaycastHit hit))
                {
                    position += delta;
                    return;
                }

                float travel = Mathf.Max(hit.distance - settings.SkinWidth, 0f);
                position += direction * travel;
                delta = Vector3.ProjectOnPlane(direction * (distance - travel), hit.normal);

                if (Vector3.Dot(velocity, hit.normal) < 0f)
                    velocity = Vector3.ProjectOnPlane(velocity, hit.normal);
            }
        }

        /// <summary>Slide that tries to climb a low obstacle. Only the horizontal delta is stepped.</summary>
        public void SlideWithStep(ref Vector3 position, ref Vector3 velocity, Vector3 delta)
        {
            Vector3 plainPosition = position;
            Vector3 plainVelocity = velocity;
            Slide(ref plainPosition, ref plainVelocity, delta);

            Vector3 horizontal = new Vector3(delta.x, 0f, delta.z);
            float wanted = horizontal.magnitude;

            if (settings.StepHeight <= 0f
                || wanted < MinDistance
                || Progress(plainPosition - position, horizontal) > wanted - StepProgressTolerance)
            {
                position = plainPosition;
                velocity = plainVelocity;
                return;
            }

            // Blocked: lift by the free height (at most StepHeight), move, then settle back on walkable ground.
            float lift = settings.StepHeight;

            if (Cast(position, Vector3.up, lift + settings.SkinWidth, out RaycastHit ceiling))
                lift = Mathf.Max(ceiling.distance - settings.SkinWidth, 0f);

            Vector3 stepPosition = position + Vector3.up * lift;
            Vector3 stepVelocity = velocity;
            Slide(ref stepPosition, ref stepVelocity, horizontal);

            if (Cast(stepPosition, Vector3.down, lift + settings.SkinWidth * FloorProbeSkins, out RaycastHit floor)
                && IsWalkable(SurfaceNormal(floor)))
            {
                stepPosition.y -= floor.distance - settings.SkinWidth;

                float stepProgress = Progress(stepPosition - position, horizontal);
                float plainProgress = Progress(plainPosition - position, horizontal);

                if (stepProgress > plainProgress + StepProgressTolerance)
                {
                    position = stepPosition;
                    velocity = new Vector3(stepVelocity.x, Mathf.Max(velocity.y, 0f), stepVelocity.z);
                    return;
                }
            }

            position = plainPosition;
            velocity = plainVelocity;
        }

        /// <summary>A capsule landing on an edge reports a tilted normal, so a ray under the hit decides.</summary>
        private Vector3 SurfaceNormal(in RaycastHit capsuleHit)
        {
            Vector3 origin = capsuleHit.point + Vector3.up * settings.SkinWidth;
            bool hasRay = scene.Raycast(
                origin,
                Vector3.down,
                out RaycastHit ray,
                settings.SkinWidth * SurfaceRaySkins,
                settings.CollisionMask,
                QueryTriggerInteraction.Ignore);

            return hasRay ? ray.normal : capsuleHit.normal;
        }

        private static float Progress(Vector3 moved, Vector3 horizontal)
        {
            float length = horizontal.magnitude;

            return length < MinDistance ? 0f : Vector3.Dot(new Vector3(moved.x, 0f, moved.z), horizontal / length);
        }
    }
}
