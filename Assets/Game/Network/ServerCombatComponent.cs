using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using FishNet;
using FishNet.Managing;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Server only: once every player has stepped this tick, resolves the sword hits of all of them together,
    /// applies the damage and publishes the new health. There is no Update; it rides the network post-tick.
    /// </summary>
    public sealed class ServerCombatComponent : MonoBehaviour
    {
        private readonly List<PlayerNetworkAdapter> adapters = new List<PlayerNetworkAdapter>();
        private readonly List<PlayerCombatComponent> players = new List<PlayerCombatComponent>();
        private readonly List<Combatant> combatants = new List<Combatant>();
        private readonly List<DamageEvent> events = new List<DamageEvent>();
        private NetworkManager manager;
        private MeleeSystem melee;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;

            if (manager != null)
                manager.TimeManager.OnPostTick += OnPostTick;
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.TimeManager.OnPostTick -= OnPostTick;
        }

        public void Register(PlayerNetworkAdapter adapter)
        {
            adapters.Add(adapter);
            players.Add(adapter.Combat);
        }

        public void Unregister(PlayerNetworkAdapter adapter)
        {
            adapters.Remove(adapter);
            players.Remove(adapter.Combat);
        }

        private void OnPostTick()
        {
            if (!manager.IsServerStarted || adapters.Count == 0)
                return;

            if (melee == null)
                melee = new MeleeSystem(adapters[0].Move.Settings, gameObject.scene.GetPhysicsScene());

            combatants.Clear();
            events.Clear();

            for (int i = 0; i < adapters.Count; i++)
            {
                PlayerNetworkAdapter adapter = adapters[i];
                combatants.Add(adapter.Combat.ToCombatant(adapter.Move.State, adapter.Action.State));
            }

            melee.Collect(combatants, events);

            if (events.Count > 0)
                Apply();
        }

        private void Apply()
        {
            for (int i = 0; i < events.Count; i++)
                Find(events[i].AttackerId).Combat.RecordHit(events[i].AttackId);

            bool[] wasAlive = new bool[adapters.Count];

            for (int i = 0; i < adapters.Count; i++)
                wasAlive[i] = adapters[i].Combat.IsAlive;

            DamageSystem.Resolve(events, players);

            for (int i = 0; i < events.Count; i++)
                Log(events[i]);

            for (int i = 0; i < adapters.Count; i++)
            {
                adapters[i].PublishHealth();

                if (wasAlive[i] && !adapters[i].Combat.IsAlive)
                    Debug.Log($"[Combat] death owner={adapters[i].OwnerId}");
            }
        }

        private PlayerNetworkAdapter Find(int id)
        {
            for (int i = 0; i < adapters.Count; i++)
            {
                if (adapters[i].OwnerId == id)
                    return adapters[i];
            }

            return null;
        }

        private void Log(in DamageEvent damage)
        {
            PlayerNetworkAdapter victim = Find(damage.VictimId);
            string result = damage.Blocked ? "blocked" : "hit";

            Debug.Log(
                $"[Combat] {result} attacker={damage.AttackerId} victim={damage.VictimId} " +
                $"attack={damage.AttackId} damage={damage.Amount} health={victim.Combat.Health}");
        }
    }
}
