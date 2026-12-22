using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using FishNet;
using FishNet.Managing;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Server only: once every player has stepped this tick, spawns the new shurikens, moves the flying ones,
    /// resolves the sword hits of all players together, applies all the damage at once and publishes the health.
    /// There is no Update; it rides the network post-tick.
    /// </summary>
    public sealed class ServerCombatComponent : MonoBehaviour
    {
        private readonly List<PlayerNetworkAdapter> adapters = new List<PlayerNetworkAdapter>();
        private readonly List<PlayerCombatComponent> players = new List<PlayerCombatComponent>();
        private readonly List<Combatant> combatants = new List<Combatant>();
        private readonly List<DamageEvent> events = new List<DamageEvent>();
        private readonly List<ProjectileEnd> ended = new List<ProjectileEnd>();
        private NetworkManager manager;
        private MeleeSystem melee;
        private ProjectileSystem projectiles;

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
                CreateSystems(adapters[0].Move.Settings);

            combatants.Clear();
            events.Clear();
            ended.Clear();

            for (int i = 0; i < adapters.Count; i++)
            {
                PlayerNetworkAdapter adapter = adapters[i];
                combatants.Add(adapter.Combat.ToCombatant(adapter.Move.State, adapter.Action.State));
            }

            SpawnThrows();
            projectiles.Step(combatants, (float)manager.TimeManager.TickDelta, events, ended);
            melee.Collect(combatants, events);
            PublishEnded();

            if (events.Count > 0)
                Apply();
        }

        private void CreateSystems(MotorSettings settings)
        {
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            melee = new MeleeSystem(settings, physics);
            projectiles = new ProjectileSystem(settings, physics);
        }

        private void SpawnThrows()
        {
            for (int i = 0; i < adapters.Count; i++)
            {
                PlayerNetworkAdapter adapter = adapters[i];
                ushort throwId = adapter.Action.State.ThrowId;

                if (!adapter.Combat.TakeNewThrow(throwId))
                    continue;

                if (!projectiles.TrySpawn(combatants[i], throwId, out ProjectileState spawned))
                {
                    Debug.LogWarning($"[Combat] shuriken refused owner={adapter.OwnerId}: too many in flight");
                    continue;
                }

                adapter.PublishProjectileSpawned(spawned, manager.TimeManager.Tick);
                Debug.Log(
                    $"[Combat] shuriken thrown owner={adapter.OwnerId} throw={throwId} " +
                    $"left={adapter.Action.State.Shurikens}");
            }
        }

        private void PublishEnded()
        {
            for (int i = 0; i < ended.Count; i++)
            {
                ProjectileEnd end = ended[i];
                PlayerNetworkAdapter owner = Find(end.OwnerId);

                if (owner != null)
                    owner.PublishProjectileEnded(end);

                if (end.Reason != ProjectileEndReason.Player && end.Reason != ProjectileEndReason.Blocked)
                    Debug.Log($"[Combat] shuriken {end.Reason} owner={end.OwnerId} throw={end.ThrowId}");
            }
        }

        private void Apply()
        {
            for (int i = 0; i < events.Count; i++)
            {
                if (events[i].Kind == DamageKind.Sword)
                    Find(events[i].AttackerId).Combat.RecordHit(events[i].AttackId);
            }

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
            string weapon = damage.Kind == DamageKind.Sword ? "sword" : "shuriken";

            Debug.Log(
                $"[Combat] {weapon} {result} attacker={damage.AttackerId} victim={damage.VictimId} " +
                $"attack={damage.AttackId} damage={damage.Amount} health={victim.Combat.Health}");
        }
    }
}
