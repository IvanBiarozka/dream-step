using System.Collections.Generic;
using DreamDuelArena.Server;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Fish-Net glue for ServerLifecycle: opens it when the server starts, frees a slot when a client leaves
    /// and moves time forward on the network tick. It has no Update; with quitOnExit the process ends once
    /// the finished match has lingered.
    /// </summary>
    public sealed class ServerLifecycleComponent : MonoBehaviour
    {
        [SerializeField] private bool quitOnExit;

        private readonly Dictionary<int, uint> lastHeardTick = new Dictionary<int, uint>();
        private NetworkManager manager;

        public ServerLifecycle Lifecycle { get; } = new ServerLifecycle();

        public bool QuitOnExit
        {
            get => quitOnExit;
            set => quitOnExit = value;
        }

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;

            if (manager == null)
                return;

            manager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            manager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            manager.TimeManager.OnTick += OnTick;
            manager.ServerManager.RegisterBroadcast<ClientHeartbeatBroadcast>(OnHeartbeat, false);
            Lifecycle.StateChanged += OnStateChanged;

            if (manager.ServerManager.Started && !WaitsForMap())
                Lifecycle.Open();
        }

        private void OnDestroy()
        {
            Lifecycle.StateChanged -= OnStateChanged;

            if (manager == null)
                return;

            manager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            manager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            manager.TimeManager.OnTick -= OnTick;
            manager.ServerManager.UnregisterBroadcast<ClientHeartbeatBroadcast>(OnHeartbeat);
        }

        /// <summary>Server ticks since the client last sent a heartbeat; large if it never did.</summary>
        public uint TicksSinceHeard(int connectionId)
        {
            if (!lastHeardTick.TryGetValue(connectionId, out uint heard))
                return uint.MaxValue;

            return manager.TimeManager.Tick - heard;
        }

        /// <summary>A silent client: in a running match a technical loss, before it a dropped connection.</summary>
        public void ReportTimeout(NetworkConnection connection)
        {
            if (Lifecycle.State == LifecycleState.InMatch)
                Lifecycle.ReportTimeout(connection.ClientId);
            else
                connection.Disconnect(true);
        }

        private void OnHeartbeat(NetworkConnection connection, ClientHeartbeatBroadcast message, Channel channel)
        {
            if (connection.IsAuthenticated)
                lastHeardTick[connection.ClientId] = manager.TimeManager.Tick;
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started && !WaitsForMap())
                Lifecycle.Open();
        }

        // With a map loader, players are let in only once the map has loaded (MapLoadCoordinatorComponent opens).
        private bool WaitsForMap() => GetComponent<MapLoadCoordinatorComponent>() != null;

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped)
                return;

            lastHeardTick.Remove(args.ConnectionId);
            Lifecycle.Remove(args.ConnectionId);
        }

        private void OnTick()
        {
            if (manager.IsServerStarted)
                Lifecycle.Tick((float)manager.TimeManager.TickDelta);
        }

        private void OnStateChanged(LifecycleState state)
        {
            Debug.Log($"[Server] lifecycle {state} reason={Lifecycle.Reason} loser={Lifecycle.LoserId}");

            if (state == LifecycleState.Exited && quitOnExit)
                Application.Quit();
        }
    }
}
