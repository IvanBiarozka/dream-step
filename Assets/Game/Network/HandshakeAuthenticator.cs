using System;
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
    /// match has room. A repeated handshake from a connection that already has a verdict is ignored.
    /// </summary>
    public sealed class HandshakeAuthenticator : Authenticator
    {
        [SerializeField] private MovementConfig config;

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
                lifecycle = GetComponent<ServerLifecycleComponent>();

            HandshakeInfo server = HandshakeInfoProvider.Build(config);
            HandshakeInfo client = new HandshakeInfo(message.ProtocolVersion, message.ContentHash, message.ConfigHash);
            bool acceptsPlayers = lifecycle == null || lifecycle.Lifecycle.AcceptsPlayers
                || lifecycle.Lifecycle.Contains(connection.ClientId);
            HandshakeResult result = HandshakeChecker.Check(server, client, acceptsPlayers);

            if (result == HandshakeResult.Accepted && lifecycle != null)
                lifecycle.Lifecycle.TryAdmit(connection.ClientId);

            HandshakeResponseBroadcast response = new HandshakeResponseBroadcast { Result = (byte)result };
            NetworkManager.ServerManager.Broadcast(connection, response, false);

            // The verdict comes after the response so the client reads the reason before it is disconnected.
            OnAuthenticationResult?.Invoke(connection, result == HandshakeResult.Accepted);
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
    }
}
