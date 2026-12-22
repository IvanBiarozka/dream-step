using System.Collections.Generic;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Maps
{
    /// <summary>The maps the game knows; the first one is the default.</summary>
    [CreateAssetMenu(menuName = "Dream Duel Arena/Map Catalog", fileName = "MapCatalog")]
    public sealed class MapCatalog : ScriptableObject
    {
        [SerializeField] private List<MapDefinition> maps = new List<MapDefinition>();

        public IReadOnlyList<MapDefinition> Maps => maps;

        public MapDefinition Default => maps.Count > 0 ? maps[0] : null;

        public bool TryFind(string id, out MapDefinition map)
        {
            foreach (MapDefinition candidate in maps)
            {
                if (candidate.Id == id)
                {
                    map = candidate;
                    return true;
                }
            }

            map = null;
            return false;
        }

        /// <summary>The map after the given one, wrapping round; the menu cycles through them.</summary>
        public MapDefinition Next(string id)
        {
            for (int i = 0; i < maps.Count; i++)
            {
                if (maps[i].Id == id)
                    return maps[(i + 1) % maps.Count];
            }

            return Default;
        }

        public void Replace(IEnumerable<MapDefinition> values)
        {
            maps.Clear();
            maps.AddRange(values);
        }
    }
}
