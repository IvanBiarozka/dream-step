using System.Collections.Generic;
using UnityEngine;

namespace DreamDuelArena.Diagnostics
{
    /// <summary>The named bad-network profiles a run can pick with -net-profile; editing them needs no code.</summary>
    [CreateAssetMenu(menuName = "Dream Duel Arena/Network Profiles", fileName = "NetworkProfiles")]
    public sealed class NetworkProfileSet : ScriptableObject
    {
        [SerializeField] private List<NetworkProfile> profiles = new List<NetworkProfile>();

        public IReadOnlyList<NetworkProfile> Profiles => profiles;

        public bool TryFind(string profileName, out NetworkProfile profile)
        {
            foreach (NetworkProfile candidate in profiles)
            {
                if (candidate.Name == profileName)
                {
                    profile = candidate;
                    return true;
                }
            }

            profile = null;
            return false;
        }

        public void Replace(IEnumerable<NetworkProfile> values)
        {
            profiles.Clear();
            profiles.AddRange(values);
        }
    }
}
