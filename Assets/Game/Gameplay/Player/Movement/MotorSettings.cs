using System;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Tunable motor numbers. Tick counts assume the 60 Hz simulation rate.</summary>
    [Serializable]
    public sealed class MotorSettings
    {
        [Header("Capsule")]
        public float Radius = 0.4f;
        public float Height = 1.8f;
        public float SkinWidth = 0.03f;
        public LayerMask CollisionMask = 1;

        [Header("Movement")]
        public float GroundSpeed = 8f;
        public float GroundAcceleration = 60f;
        public float AirAcceleration = 20f;
        public float Gravity = -25f;
        public float MaxFallSpeed = -40f;
        public float JumpSpeed = 9f;

        [Header("Ground")]
        public float StepHeight = 0.4f;
        public float MaxSlopeAngle = 50f;
        public ushort CoyoteTicks = 6;
        public ushort JumpBufferTicks = 6;
    }
}
