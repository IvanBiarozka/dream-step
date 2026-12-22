using System;
using UnityEngine;
using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Match;
using DreamDuelArena.Presentation;
using DreamDuelArena.Server;
using FishNet.Managing;
using FishNet.Transporting;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// One client connection started from the menu: connect or host, the connecting and waiting screen, and the
    /// reason it ended. The session ends exactly once; leaving on purpose ends it without a notice.
    /// </summary>
    [RequireComponent(typeof(NetworkManager))]
    public sealed class ClientSessionComponent : MonoBehaviour, IMatchSession
    {
        // Training listens on loopback only and on its own port, so nobody joins and a real server is not hit.
        private const ushort TrainingPort = 7790;

        private NetworkManager manager;
        private HandshakeAuthenticator authenticator;
        private MatchNetworkComponent match;
        private ConnectionHudComponent connectionHud;
        private ResultsHudComponent results;
        private PauseHudComponent pause;
        private HandshakeResult rejection = HandshakeResult.Accepted;
        private bool isStarted;
        private bool isAccepted;
        private bool isHosting;
        private bool isTraining;
        private bool isLeaving;
        private bool hasEnded;

        public event Action<ClientNotice> Ended;

        private void Awake()
        {
            manager = GetComponent<NetworkManager>();
            authenticator = GetComponent<HandshakeAuthenticator>();
            match = GetComponent<MatchNetworkComponent>();
            connectionHud = FindAnyObjectByType<ConnectionHudComponent>(FindObjectsInactive.Include);
            results = FindAnyObjectByType<ResultsHudComponent>(FindObjectsInactive.Include);
            pause = FindAnyObjectByType<PauseHudComponent>(FindObjectsInactive.Include);

            manager.ClientManager.OnClientConnectionState += OnClientConnectionState;

            if (authenticator != null)
                authenticator.ResponseReceived += OnHandshake;

            if (match != null)
                match.ClientPhaseChanged += OnPhaseChanged;

            if (connectionHud != null)
                connectionHud.CancelRequested += Leave;

            if (results != null)
                results.LeaveRequested += Leave;

            if (pause != null)
                pause.LeaveRequested += Leave;
        }

        private void OnDestroy()
        {
            manager.ClientManager.OnClientConnectionState -= OnClientConnectionState;

            if (authenticator != null)
                authenticator.ResponseReceived -= OnHandshake;

            if (match != null)
                match.ClientPhaseChanged -= OnPhaseChanged;

            if (connectionHud != null)
                connectionHud.CancelRequested -= Leave;

            if (results != null)
                results.LeaveRequested -= Leave;

            if (pause != null)
                pause.LeaveRequested -= Leave;
        }

        public void UseSettings(ClientSettings settings)
        {
            SettingsComponent screen = FindAnyObjectByType<SettingsComponent>(FindObjectsInactive.Include);

            if (screen != null)
                screen.Bind(settings);

            ClientControlComponent control = GetComponent<ClientControlComponent>();

            if (control != null)
                control.UseSettings(settings);

            ClientCameraComponent view = GetComponent<ClientCameraComponent>();

            if (view != null)
                view.UseSettings(settings);
        }

        public void Connect(ServerAddress address)
        {
            Transport transport = manager.TransportManager.Transport;
            transport.SetClientAddress(address.Host);
            transport.SetPort(address.Port);
            Begin(address.ToString());
            manager.ClientManager.StartConnection();
        }

        public void Host(ushort port, string mapId)
        {
            MapLoadCoordinatorComponent maps = GetComponent<MapLoadCoordinatorComponent>();

            if (maps != null)
                maps.RequestedMapId = mapId;

            isHosting = true;
            manager.TransportManager.Transport.SetPort(port);
            manager.ServerManager.StartConnection();
            Begin($"{ServerAddress.LocalHost}:{port}");
            manager.ClientManager.StartConnection(ServerAddress.LocalHost);
        }

        public void Train(string mapId)
        {
            isTraining = true;
            MatchNetworkComponent rules = GetComponent<MatchNetworkComponent>();

            if (rules != null)
                rules.IsMatchEnabled = false;

            manager.TransportManager.Transport.SetServerBindAddress(ServerAddress.LocalHost, IPAddressType.IPv4);
            Host(TrainingPort, mapId);
        }

        /// <summary>Leaves the server on purpose: from the connecting, pause or results screen.</summary>
        public void Leave()
        {
            isLeaving = true;

            if (manager.IsClientStarted)
                manager.ClientManager.StopConnection();
            else
                End(ClientNotice.None);
        }

        private void Begin(string address)
        {
            isStarted = true;
            Debug.Log($"[Session] connecting to {address} host={isHosting} training={isTraining}");

            if (connectionHud != null)
                connectionHud.ShowConnecting(address);
        }

        private void OnHandshake(HandshakeResult result)
        {
            if (result != HandshakeResult.Accepted)
            {
                rejection = result;
                return;
            }

            isAccepted = true;
            bool isRunning = match != null && match.ClientPhase != MatchPhase.Waiting;

            // Training has no opponent to wait for: the arena opens at once.
            if (connectionHud != null && isTraining)
                connectionHud.Hide();
            else if (connectionHud != null && !isRunning)
                connectionHud.ShowWaiting();
        }

        private void OnPhaseChanged(MatchPhase phase)
        {
            if (connectionHud == null || isTraining)
                return;

            if (phase == MatchPhase.Waiting)
                connectionHud.ShowWaiting();
            else
                connectionHud.Hide();
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (isStarted && args.ConnectionState == LocalConnectionState.Stopped)
                End(Classify());
        }

        private ClientNotice Classify()
        {
            if (isLeaving)
                return ClientNotice.None;

            if (rejection == HandshakeResult.ServerFull)
                return ClientNotice.ServerFull;

            if (rejection != HandshakeResult.Accepted)
                return ClientNotice.VersionMismatch;

            if (!isAccepted)
                return ClientNotice.ConnectFailed;

            bool isMatchOver = match != null && match.ClientPhase == MatchPhase.Finished;

            return isMatchOver ? ClientNotice.MatchOver : ClientNotice.ConnectionLost;
        }

        private void End(ClientNotice notice)
        {
            if (hasEnded)
                return;

            hasEnded = true;

            if (isHosting && manager.IsServerStarted)
                manager.ServerManager.StopConnection(true);

            Debug.Log($"[Session] ended notice={notice}");
            Ended?.Invoke(notice);
        }
    }
}
