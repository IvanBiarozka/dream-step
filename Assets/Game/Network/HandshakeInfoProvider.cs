using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Server;
using UnityEngine;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// The numbers client and server compare. The content hash is the build version until Addressables
    /// catalogs exist (T13); the config hash covers every motor setting that the replay depends on.
    /// </summary>
    public static class HandshakeInfoProvider
    {
        public const int ProtocolVersion = 1;

        public static HandshakeInfo Build(MovementConfig config)
        {
            MotorSettings settings = config != null ? config.Settings : new MotorSettings();
            uint contentHash = StableHash.Of(Application.version);
            uint configHash = StableHash.Of(JsonUtility.ToJson(settings));

            return new HandshakeInfo(ProtocolVersion, contentHash, configHash);
        }
    }
}
