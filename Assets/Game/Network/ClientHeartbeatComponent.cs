using DreamDuelArena.Server;
using FishNet;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>Client side: tells the server every few ticks that this client is alive. It rides the tick.</summary>
    public sealed class ClientHeartbeatComponent : MonoBehaviour
    {
        private NetworkManager manager;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;

            if (manager != null)
                manager.TimeManager.OnTick += OnTick;
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.TimeManager.OnTick -= OnTick;
        }

        private void OnTick()
        {
            uint tick = manager.TimeManager.LocalTick;

            if (!manager.IsClientStarted || tick % ClientWatchdog.HeartbeatIntervalTicks != 0)
                return;

            ClientHeartbeatBroadcast message = new ClientHeartbeatBroadcast { Tick = tick };
            manager.ClientManager.Broadcast(message, Channel.Unreliable);
        }
    }
}
