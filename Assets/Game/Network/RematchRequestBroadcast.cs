using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>A client asks to play the finished match again; the server counts it once per player.</summary>
    public struct RematchRequestBroadcast : IBroadcast
    {
    }
}
