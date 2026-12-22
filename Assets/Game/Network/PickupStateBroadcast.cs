using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>What is left on every item point, in the order both sides sort the points by position.</summary>
    public struct PickupStateBroadcast : IBroadcast
    {
        public byte[] Remaining;
    }
}
