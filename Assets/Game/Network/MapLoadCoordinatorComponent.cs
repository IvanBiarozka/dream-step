using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Server;
using FishNet;
using FishNet.Component.Spawning;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Loads the map and decides when everybody has it. The server loads the chosen map as a global network
    /// scene before it lets players in; Fish-Net makes every joining client load it too, and spawns the player
    /// only after that. Each client then reports the map's collision fingerprint; a client with different
    /// geometry is refused, and the match starts only when both players have reported the server's map.
    /// </summary>
    public sealed class MapLoadCoordinatorComponent : MonoBehaviour
    {
        [SerializeField] private MapCatalog catalog;

        private readonly HashSet<int> readyClients = new HashSet<int>();
        private NetworkManager manager;
        private ServerLifecycleComponent lifecycle;
        private PlayerSpawner spawner;
        private MatchNetworkComponent match;
        private PickupSyncComponent pickups;
        private MapComponent map;
        private uint collisionHash;
        private bool isLoadRequested;

        /// <summary>A map was found in a loaded scene and the arena now uses it (server and clients).</summary>
        public event Action<MapComponent> MapBound;

        /// <summary>Server: the map to load (an id of the catalog); empty means the catalog's default.</summary>
        public string RequestedMapId { get; set; }

        public MapCatalog Catalog => catalog;
        public MapComponent Map => map;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            lifecycle = GetComponent<ServerLifecycleComponent>();
            spawner = GetComponent<PlayerSpawner>();
            match = GetComponent<MatchNetworkComponent>();
            pickups = GetComponent<PickupSyncComponent>();

            if (manager == null)
                return;

            manager.SceneManager.OnLoadEnd += OnLoadEnd;
            manager.ServerManager.OnServerConnectionState += OnServerConnectionState;
            manager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            manager.ServerManager.RegisterBroadcast<MapReadyBroadcast>(OnMapReady);

            if (manager.ServerManager.Started)
                LoadMap();
        }

        private void OnDestroy()
        {
            if (manager == null)
                return;

            manager.SceneManager.OnLoadEnd -= OnLoadEnd;
            manager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            manager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            manager.ServerManager.UnregisterBroadcast<MapReadyBroadcast>(OnMapReady);
        }

        /// <summary>Server: whether this client has the server's map; the host's own client always has it.</summary>
        public bool IsReady(int clientId)
        {
            if (map == null)
                return false;

            bool isHostClient = manager.IsClientStarted && manager.ClientManager.Connection.ClientId == clientId;

            return isHostClient || readyClients.Contains(clientId);
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
                LoadMap();
        }

        private void LoadMap()
        {
            if (isLoadRequested || catalog == null)
                return;

            isLoadRequested = true;
            bool isKnown = catalog.TryFind(RequestedMapId, out MapDefinition chosen);

            if (!isKnown)
                chosen = catalog.Default;

            if (!isKnown && !string.IsNullOrEmpty(RequestedMapId))
                Debug.LogWarning($"[Map] unknown map {RequestedMapId}, loading {chosen.Id}");

            Debug.Log($"[Map] server loads map {chosen.Id} ({chosen.SceneAddress})");
            manager.SceneManager.LoadGlobalScenes(new SceneLoadData(chosen.SceneAddress));
        }

        private void OnLoadEnd(SceneLoadEndEventArgs args)
        {
            MapComponent loaded = FindMap(args.LoadedScenes);

            if (loaded == null)
                return;

            if (loaded != map)
                Bind(loaded);

            if (args.QueueData.AsServer)
                OpenServer();
            else if (!manager.IsServerStarted)
                ReportReady();
        }

        private void Bind(MapComponent loaded)
        {
            map = loaded;
            collisionHash = map.CollisionHash();

            if (spawner != null && map.Spawns.Length > 0)
                spawner.Spawns = map.Spawns;

            if (pickups != null)
                pickups.UseMap();

            if (match != null)
                match.UseMap(map);

            Debug.Log($"[Map] bound {map.MapId} hash={collisionHash:X8} spawns={map.Spawns.Length}");
            MapBound?.Invoke(map);
        }

        // Players are admitted only once the map exists on the server.
        private void OpenServer()
        {
            if (lifecycle != null)
                lifecycle.Lifecycle.Open();
        }

        private void ReportReady()
        {
            manager.ClientManager.Broadcast(new MapReadyBroadcast { MapId = map.MapId, CollisionHash = collisionHash });
        }

        private void OnMapReady(NetworkConnection connection, MapReadyBroadcast message, Channel channel)
        {
            if (map == null)
                return;

            if (message.MapId != map.MapId || message.CollisionHash != collisionHash)
            {
                Debug.LogWarning(
                    $"[Map] client {connection.ClientId} has {message.MapId} hash={message.CollisionHash:X8}, " +
                    $"server has {map.MapId} hash={collisionHash:X8}: refused");
                Refuse(connection);
                return;
            }

            readyClients.Add(connection.ClientId);
            Debug.Log($"[Map] client {connection.ClientId} ready on {map.MapId}");
        }

        // The client reads the same verdict as for a version mismatch at the handshake, then is dropped.
        private void Refuse(NetworkConnection connection)
        {
            HandshakeResponseBroadcast response = new HandshakeResponseBroadcast
            {
                Result = (byte)HandshakeResult.ContentMismatch,
            };
            manager.ServerManager.Broadcast(connection, response, false);
            connection.Disconnect(false);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
                readyClients.Remove(args.ConnectionId);
        }

        private static MapComponent FindMap(Scene[] scenes)
        {
            foreach (Scene scene in scenes)
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    MapComponent found = root.GetComponentInChildren<MapComponent>();

                    if (found != null)
                        return found;
                }
            }

            return null;
        }
    }
}
