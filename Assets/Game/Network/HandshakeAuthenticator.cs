using System;
using System.Collections.Generic;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Server;
using FishNet.Authenticating;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// A client is let in only after it proves it runs the same protocol, content and motor config and the
    /// match has room. A repeated handshake from a connection that already has a verdict is ignored. While the
    /// server is still loading its map (lifecycle not open yet), handshakes wait and are answered when it opens.
    /// </summary>
    public sealed class HandshakeAuthenticator : Authenticator
    {
        [SerializeField] private MovementConfig config;

        // A refused client gets the reason first; the disconnect follows a few ticks later, or the immediate kick
        // can overtake the reply on a busy server.
        private const int RefusalDelayTicks = 10;

        private readonly List<PendingHandshake> pending = new List<PendingHandshake>();
        private readonly List<PendingRefusal> refusals = new List<PendingRefusal>();
        private ServerLifecycleComponent lifecycle;

        public override event Action<NetworkConnection, bool> OnAuthenticationResult;

        /// <summary>Client: the server's verdict on this client's handshake.</summary>
        public event Action<HandshakeResult> ResponseReceived;

        public override void InitializeOnce(NetworkManager networkManager)
        {
            base.InitializeOnce(networkManager);

            NetworkManager.ClientManager.OnClientConnectionState += OnClientConnectionState;
            NetworkManager.ServerManager.RegisterBroadcast<HandshakeBroadcast>(OnHandshake, false);
            NetworkManager.ClientManager.RegisterBroadcast<HandshakeResponseBroadcast>(OnResponse);
        }

        private void OnDestroy()
        {
            if (lifecycle != null)
                lifecycle.Lifecycle.StateChanged -= OnLifecycleChanged;

            if (refusals.Count > 0 && NetworkManager != null)
                NetworkManager.TimeManager.OnTick -= OnTick;
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Started)
                return;

            HandshakeInfo info = HandshakeInfoProvider.Build(config);
            HandshakeBroadcast message = new HandshakeBroadcast
            {
                ProtocolVersion = info.ProtocolVersion,
                ContentHash = info.ContentHash,
                ConfigHash = info.ConfigHash,
            };

            NetworkManager.ClientManager.Broadcast(message);
        }

        private void OnHandshake(NetworkConnection connection, HandshakeBroadcast message, Channel channel)
        {
            if (connection.IsAuthenticated)
                return;

            if (lifecycle == null)
                FindLifecycle();

            if (lifecycle != null && lifecycle.Lifecycle.State == LifecycleState.Idle)
            {
                pending.Add(new PendingHandshake(connection, message));
                return;
            }

            Judge(connection, message);
        }

        private void FindLifecycle()
        {
            lifecycle = GetComponent<ServerLifecycleComponent>();

            if (lifecycle != null)
                lifecycle.Lifecycle.StateChanged += OnLifecycleChanged;
        }

        private void OnLifecycleChanged(LifecycleState state)
        {
            if (state != LifecycleState.WaitingPlayers)
                return;

            foreach (PendingHandshake waiting in pending)
            {
                if (waiting.Connection.IsActive)
                    Judge(waiting.Connection, waiting.Message);
            }

            pending.Clear();
        }

        private void Judge(NetworkConnection connection, HandshakeBroadcast message)
        {
            HandshakeInfo server = HandshakeInfoProvider.Build(config);
            HandshakeInfo client = new HandshakeInfo(message.ProtocolVersion, message.ContentHash, message.ConfigHash);
            bool acceptsPlayers = lifecycle == null || lifecycle.Lifecycle.AcceptsPlayers
                || lifecycle.Lifecycle.Contains(connection.ClientId);
            HandshakeResult result = HandshakeChecker.Check(server, client, acceptsPlayers);

            if (result == HandshakeResult.Accepted && lifecycle != null)
                lifecycle.Lifecycle.TryAdmit(connection.ClientId);

            HandshakeResponseBroadcast response = new HandshakeResponseBroadcast { Result = (byte)result };
            NetworkManager.ServerManager.Broadcast(connection, response, false);

            if (result == HandshakeResult.Accepted)
            {
                OnAuthenticationResult?.Invoke(connection, true);
                return;
            }

            if (refusals.Count == 0)
                NetworkManager.TimeManager.OnTick += OnTick;

            refusals.Add(new PendingRefusal(connection, NetworkManager.TimeManager.Tick + RefusalDelayTicks));
        }

        private void OnTick()
        {
            uint now = NetworkManager.TimeManager.Tick;

            for (int i = refusals.Count - 1; i >= 0; i--)
            {
                if (refusals[i].AtTick > now)
                    continue;

                NetworkConnection connection = refusals[i].Connection;
                refusals.RemoveAt(i);

                if (connection.IsActive)
                    OnAuthenticationResult?.Invoke(connection, false);
            }

            if (refusals.Count == 0)
                NetworkManager.TimeManager.OnTick -= OnTick;
        }

        private void OnResponse(HandshakeResponseBroadcast message, Channel channel)
        {
            HandshakeResult result = (HandshakeResult)message.Result;

            if (result == HandshakeResult.Accepted)
                Debug.Log("[Net] handshake accepted");
            else
                Debug.LogError("[Net] handshake rejected: " + result);

            ResponseReceived?.Invoke(result);
        }

        private readonly struct PendingHandshake
        {
            public readonly NetworkConnection Connection;
            public readonly HandshakeBroadcast Message;

            public PendingHandshake(NetworkConnection connection, HandshakeBroadcast message)
            {
                Connection = connection;
                Message = message;
            }
        }

        private readonly struct PendingRefusal
        {
            public readonly NetworkConnection Connection;
            public readonly uint AtTick;

            public PendingRefusal(NetworkConnection connection, uint atTick)
            {
                Connection = connection;
                AtTick = atTick;
            }
        }
    }
}
