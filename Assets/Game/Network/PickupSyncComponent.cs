using System;
using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Gameplay.Pickups;
using FishNet;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Holds the server's item points and shows the clients what is left. Server and clients find the same points
    /// in the scene and sort them by position, so an index means the same point everywhere. Only the server
    /// changes the counts (ServerCombatComponent resolves the pickups); a client request cannot take an item.
    /// The points are collected on first use, after every Start, so a launcher may still move them.
    /// </summary>
    public sealed class PickupSyncComponent : MonoBehaviour
    {
        private readonly List<PickupState> states = new List<PickupState>();
        private NetworkManager manager;
        private PickupComponent[] points;

        public List<PickupState> States
        {
            get
            {
                CollectPoints();

                return states;
            }
        }

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;

            if (manager != null)
                manager.ClientManager.RegisterBroadcast<PickupStateBroadcast>(OnPickupState);
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.ClientManager.UnregisterBroadcast<PickupStateBroadcast>(OnPickupState);
        }

        /// <summary>The scene's item points in the order every process agrees on: by position.</summary>
        public static PickupComponent[] FindSorted()
        {
            PickupComponent[] found = FindObjectsByType<PickupComponent>();
            Array.Sort(found, ComparePositions);

            return found;
        }

        /// <summary>A new map was loaded: its item points replace whatever was known before.</summary>
        public void UseMap()
        {
            points = null;
            states.Clear();
            CollectPoints();
        }

        /// <summary>Server: shows the new counts here and on every client.</summary>
        public void Publish()
        {
            CollectPoints();
            Show(states);

            if (manager != null && manager.IsServerStarted)
                manager.ServerManager.Broadcast(CreateMessage());
        }

        /// <summary>Server: a new round puts every item back and shows it.</summary>
        public void ResetRound()
        {
            CollectPoints();
            PickupSystem.ResetRound(states);
            Publish();
        }

        /// <summary>Server: brings a client that has just joined up to date.</summary>
        public void SendTo(NetworkConnection connection)
        {
            CollectPoints();

            if (manager != null && manager.IsServerStarted)
                manager.ServerManager.Broadcast(connection, CreateMessage());
        }

        private void CollectPoints()
        {
            if (points != null)
                return;

            points = FindSorted();

            for (int i = 0; i < points.Length; i++)
                states.Add(points[i].ToState());
        }

        private PickupStateBroadcast CreateMessage()
        {
            byte[] remaining = new byte[states.Count];

            for (int i = 0; i < states.Count; i++)
                remaining[i] = (byte)Mathf.Clamp(states[i].Remaining, 0, byte.MaxValue);

            return new PickupStateBroadcast { Remaining = remaining };
        }

        private void OnPickupState(PickupStateBroadcast message, Channel channel)
        {
            CollectPoints();
            int count = Mathf.Min(message.Remaining.Length, points.Length);

            for (int i = 0; i < count; i++)
                points[i].ShowRemaining(message.Remaining[i]);

            Debug.Log($"[Net] pickups left={string.Join(",", message.Remaining)}");
        }

        private void Show(List<PickupState> current)
        {
            for (int i = 0; i < points.Length; i++)
                points[i].ShowRemaining(current[i].Remaining);
        }

        private static int ComparePositions(PickupComponent a, PickupComponent b)
        {
            Vector3 first = a.transform.position;
            Vector3 second = b.transform.position;
            int byX = first.x.CompareTo(second.x);

            if (byX != 0)
                return byX;

            int byZ = first.z.CompareTo(second.z);

            if (byZ != 0)
                return byZ;

            int byY = first.y.CompareTo(second.y);

            // Two items may share a spot; the kind keeps their order the same in every process.
            return byY != 0 ? byY : a.Kind.CompareTo(b.Kind);
        }
    }
}
