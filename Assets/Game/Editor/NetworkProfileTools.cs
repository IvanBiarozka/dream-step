using System.Collections.Generic;
using DreamDuelArena.Diagnostics;
using UnityEditor;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// The profile set of bad networks: the T12a profiles by their names, the whole T07b grid as
    /// rtt{R}-j{J}-l{L}, and loss bursts. Created once; later edits in the asset are kept.
    /// </summary>
    public static class NetworkProfileTools
    {
        public const string AssetPath = "Assets/Game/Network/NetworkProfiles.asset";

        private static readonly int[] Rtts = { 0, 50, 100, 150 };
        private static readonly int[] Jitters = { 0, 10, 30 };
        private static readonly int[] Losses = { 0, 1, 3 };

        public static NetworkProfileSet LoadOrCreate()
        {
            NetworkProfileSet existing = AssetDatabase.LoadAssetAtPath<NetworkProfileSet>(AssetPath);

            if (existing != null)
                return existing;

            NetworkProfileSet set = UnityEngine.ScriptableObject.CreateInstance<NetworkProfileSet>();
            set.Replace(DefaultProfiles());
            AssetDatabase.CreateAsset(set, AssetPath);
            AssetDatabase.SaveAssets();

            return set;
        }

        private static IEnumerable<NetworkProfile> DefaultProfiles()
        {
            yield return Profile("rtt0", 0, 0, 0f);
            yield return Profile("rtt50", 50, 10, 1f);
            yield return Profile("rtt100", 100, 10, 1f);
            yield return Profile("rtt150", 150, 10, 1f);
            yield return Profile("rtt100-clean", 100, 0, 0f);
            yield return Profile("rtt100-jitter30", 100, 30, 1f);
            yield return Profile("rtt100-loss3", 100, 10, 3f);

            foreach (int rtt in Rtts)
            {
                foreach (int jitter in Jitters)
                {
                    foreach (int loss in Losses)
                        yield return Profile($"rtt{rtt}-j{jitter}-l{loss}", rtt, jitter, loss);
                }
            }

            yield return Burst("rtt50-burst", 50);
            yield return Burst("rtt100-burst", 100);
        }

        private static NetworkProfile Profile(string name, int rtt, int jitter, float loss) =>
            new NetworkProfile { Name = name, RttMs = rtt, JitterMs = jitter, LossPercent = loss };

        // A 300 ms blackout every 5 seconds on top of jitter 10 and 1 % loss.
        private static NetworkProfile Burst(string name, int rtt)
        {
            NetworkProfile profile = Profile(name, rtt, 10, 1f);
            profile.BurstPeriodSeconds = 5f;
            profile.BurstSeconds = 0.3f;

            return profile;
        }
    }
}
