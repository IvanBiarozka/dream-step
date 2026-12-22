using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Pickups;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Server;
using FishNet;
using FishNet.Managing;
using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Server only: once every player has stepped this tick, spawns the new shurikens, moves the flying ones,
    /// resolves the sword hits of all players together, applies all the damage at once, then lets the survivors take
    /// items and publishes the health. There is no Update; it rides the network post-tick. A sword is judged against
    /// the target as the attacker saw it, within the rewind limit (docs/decisions/lag-policy.md).
    /// </summary>
    public sealed class ServerCombatComponent : MonoBehaviour
    {
        [Tooltip("How far back the server may judge a sword against what the attacker saw.")]
        [SerializeField] private float maxRewindSeconds = 0.4f;

        private readonly List<PlayerNetworkAdapter> adapters = new List<PlayerNetworkAdapter>();
        private readonly List<PlayerCombatComponent> players = new List<PlayerCombatComponent>();
        private readonly List<Combatant> combatants = new List<Combatant>();
        private readonly List<DamageEvent> events = new List<DamageEvent>();
        private readonly List<ProjectileEnd> ended = new List<ProjectileEnd>();
        private readonly List<PickupTaker> takers = new List<PickupTaker>();
        private readonly List<PickupEvent> taken = new List<PickupEvent>();
        private readonly List<Combatant> seen = new List<Combatant>();
        private readonly Dictionary<int, double> rewinds = new Dictionary<int, double>();
        private readonly CombatHistory history = new CombatHistory();
        private NetworkManager manager;
        private MeleeSystem melee;
        private ProjectileSystem projectiles;
        private PickupSystem pickupRules;
        private PickupSyncComponent pickups;
        private MatchNetworkComponent match;

        /// <summary>False judges every sword against the present (the T12a baseline, -lag-policy current).</summary>
        public bool IsRewindEnabled { get; set; } = true;

        public float MaxRewindSeconds
        {
            get => maxRewindSeconds;
            set => maxRewindSeconds = value;
        }

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;

            pickups = GetComponent<PickupSyncComponent>();
            match = GetComponent<MatchNetworkComponent>();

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
            history.Forget(adapter.Combat.Id);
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

            RecordHistory();
            SpawnThrows();
            projectiles.Step(combatants, (float)manager.TimeManager.TickDelta, events, ended);
            CollectSwings();
            PublishEnded();

            if (events.Count > 0)
                Apply();

            // Damage first: a player killed this tick takes nothing, and the match sees deaths before a capture.
            if (pickups != null)
                ResolvePickups();

            if (match != null)
                match.Step(adapters, this);
        }

        /// <summary>A new round: shurikens still flying from the last one vanish and the items come back.</summary>
        public void ResetRound()
        {
            if (projectiles != null)
            {
                for (int i = 0; i < projectiles.Projectiles.Count; i++)
                {
                    ProjectileState flying = projectiles.Projectiles[i];
                    ProjectileEnd end = new ProjectileEnd(flying, flying.Position, ProjectileEndReason.Expired);
                    PlayerNetworkAdapter owner = Find(flying.OwnerId);

                    if (owner != null)
                        owner.PublishProjectileEnded(end);
                }

                projectiles.Clear();
            }

            if (pickups != null)
                pickups.ResetRound();
        }

        private void RecordHistory()
        {
            uint tick = manager.TimeManager.Tick;
            uint epoch = CurrentEpoch();

            for (int i = 0; i < combatants.Count; i++)
                history.Record(combatants[i].Id, tick, epoch, combatants[i].ToPose());
        }

        /// <summary>
        /// Each swing meets the other players where its attacker saw them: at the tick its client drew them,
        /// clamped into the rewind limit and the current round. Alive or dead is always taken from the present.
        /// </summary>
        private void CollectSwings()
        {
            uint tick = manager.TimeManager.Tick;
            uint epoch = CurrentEpoch();
            int maxRewind = HistoricalHitQuery.ToTicks(maxRewindSeconds, manager.TimeManager.TickRate);

            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant attacker = combatants[i];

                if (!MeleeSystem.IsSwinging(attacker))
                    continue;

                if (!IsRewindEnabled)
                {
                    rewinds[attacker.Id] = 0d;
                    melee.CollectFor(attacker, combatants, events);
                    continue;
                }

                double agreed = HistoricalHitQuery.AgreedTick(adapters[i].ViewTick, tick, maxRewind);
                rewinds[attacker.Id] = tick - agreed;
                FillSeen(i, agreed, epoch);
                melee.CollectFor(attacker, seen, events);
            }
        }

        private void FillSeen(int attackerIndex, double agreedTick, uint epoch)
        {
            seen.Clear();

            for (int j = 0; j < combatants.Count; j++)
            {
                Combatant target = combatants[j];
                bool isOther = j != attackerIndex;

                if (isOther && history.TryQuery(target.Id, agreedTick, epoch, out CombatPose pose))
                    target = HistoricalHitQuery.AsSeen(target, pose);

                seen.Add(target);
            }
        }

        private uint CurrentEpoch() => match != null ? match.Epoch : 0u;

        private void CreateSystems(MotorSettings settings)
        {
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            melee = new MeleeSystem(settings, physics);
            projectiles = new ProjectileSystem(settings, physics);
            pickupRules = new PickupSystem(settings);
        }

        private void ResolvePickups()
        {
            takers.Clear();
            taken.Clear();

            for (int i = 0; i < adapters.Count; i++)
                takers.Add(adapters[i].ToPickupTaker());

            pickupRules.Resolve(pickups.States, takers, taken);

            if (taken.Count == 0)
                return;

            for (int i = 0; i < taken.Count; i++)
                GiveItem(taken[i]);

            pickups.Publish();
        }

        private void GiveItem(in PickupEvent item)
        {
            PlayerNetworkAdapter taker = Find(item.TakerId);

            if (item.Kind == PickupKind.Medkit)
            {
                taker.Combat.Heal(item.Amount);
                taker.PublishHealth();
            }
            else
            {
                taker.Action.AddShurikens(item.Amount);
            }

            Debug.Log(
                $"[Pickup] {item.Kind} point={item.PickupIndex} owner={item.TakerId} amount={item.Amount} " +
                $"health={taker.Combat.Health} shurikens={taker.Action.State.Shurikens} " +
                $"left={pickups.States[item.PickupIndex].Remaining}");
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

            rewinds.TryGetValue(damage.AttackerId, out double rewind);
            string judged = damage.Kind == DamageKind.Sword ? $" rewind={rewind:F1}" : string.Empty;

            Debug.Log(
                $"[Combat] {weapon} {result} attacker={damage.AttackerId} victim={damage.VictimId} " +
                $"attack={damage.AttackId} damage={damage.Amount} health={victim.Combat.Health}{judged}");
        }
    }
}
