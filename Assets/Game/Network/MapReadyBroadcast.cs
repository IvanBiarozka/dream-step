using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>A client has loaded the map: which one, and the fingerprint of its collision geometry.</summary>
    public struct MapReadyBroadcast : IBroadcast
    {
        public string MapId;
        public uint CollisionHash;
    }
}
