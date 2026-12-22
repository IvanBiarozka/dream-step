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
        public float SlideHeight = 1.0f;
        public float SkinWidth = 0.03f;
        public LayerMask CollisionMask = 1;

        [Header("Movement")]
        public float GroundSpeed = 8f;
        public float GroundAcceleration = 60f;
        public float AirAcceleration = 20f;
        public float Gravity = -25f;
        public float MaxFallSpeed = -40f;
        public float JumpSpeed = 9f;
        public float AirExcessSpeedDrag = 3f;

        [Header("Ground")]
        public float StepHeight = 0.4f;
        public float MaxSlopeAngle = 50f;
        public ushort CoyoteTicks = 6;
        public ushort JumpBufferTicks = 6;

        [Header("Slide")]
        public float SlideMinSpeed = 6f;
        public float SlideDeceleration = 5f;
        public float CrouchSpeedFactor = 0.5f;
        public ushort SlideTicks = 48;
        public ushort SlideCooldownTicks = 30;

        [Header("Dash")]
        public float DashSpeed = 22f;
        public float DashBlockedFraction = 0.5f;
        public ushort DashTicks = 10;
        public ushort DashRechargeTicks = 180;

        [Header("Wall run")]
        public float WallProbeDistance = 0.15f;
        public float WallMaxNormalY = 0.3f;
        public float WallRunMinSpeed = 7f;
        public float WallRunExitSpeed = 3f;
        public float WallStickSpeed = 1f;
        public float WallAlongDotMax = 0.5f;
        public float WallSameFaceDotMin = 0.7f;
        public float WallJumpAwaySpeed = 6f;
        public float WallJumpUpSpeed = 8f;
        public float WallJumpSpeedBonus = 1.5f;
        public float WallJumpSpeedCap = 13f;
        public float WallRunLookTowardWallDegrees = 15f;
        public float WallRunLookAwayDegrees = 40f;
        public float WallRunLookPitchDegrees = 30f;
        public float WallRunLookCorrectionDegreesPerSecond = 720f;

        [Header("Actions")]
        public ushort AttackWindupTicks = 6;
        public ushort AttackActiveTicks = 6;
        public ushort AttackRecoveryTicks = 18;
        public ushort AttackIntervalTicks = 30; // 0.5 s between the starts of two swings
        public float BlockSpeedFactor = 0.5f;

        [Header("Melee and health")]
        [Tooltip("Sword reach in metres, measured from the eyes along the aim.")]
        public float MeleeRange = 2.5f;

        [Tooltip("Thickness of the sword hit area in metres (radius of the swept sphere). Larger forgives aim.")]
        public float MeleeRadius = 0.3f;

        [Tooltip("Health lost by one unblocked sword hit.")]
        public int MeleeDamage = 20;

        public int MaxHealth = 100;

        [Tooltip("Half of the blocked sector in degrees; 60 blocks the 120 degrees in front of the player.")]
        [Range(0f, 180f)]
        public float BlockHalfAngleDegrees = 60f;

        [Header("Shurikens")]
        [Tooltip("Shurikens a player has at the start of a round.")]
        public int ShurikenStartCount = 3;

        [Tooltip("Most shurikens a player can carry; pickups stop here.")]
        public int ShurikenMaxCount = 3;

        [Tooltip("Health lost by one unblocked shuriken.")]
        public int ShurikenDamage = 10;

        [Tooltip("Flight speed in metres per second; constant, no gravity. Lower leaves more time to dodge.")]
        public float ShurikenSpeed = 20f;

        [Tooltip("Radius of the shuriken hit sphere in metres.")]
        public float ShurikenRadius = 0.15f;

        [Tooltip("Ticks a shuriken flies before it vanishes (60 ticks = 1 s).")]
        public ushort ShurikenLifetimeTicks = 120;

        [Tooltip("Ticks between two throws (60 ticks = 1 s).")]
        public ushort ThrowIntervalTicks = 20;

        [Header("Pickups")]
        [Tooltip("Health one medkit restores, never above the maximum.")]
        public int MedkitHealAmount = 40;

        [Tooltip("A player picks an item up when its body comes this close to the item, in metres.")]
        public float PickupRadius = 0.5f;

        [Header("Presentation")]
        public float WallRunTiltDegrees = 30f;
        public float TiltDegreesPerSecond = 240f;
        public float CameraTiltFactor = 0.4f; // the camera rolls 2.5 times less than the body
    }
}
