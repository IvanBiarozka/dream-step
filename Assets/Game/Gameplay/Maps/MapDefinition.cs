using System;

namespace DreamDuelArena.Gameplay.Maps
{
    /// <summary>
    /// One playable map: a stable id (what servers, clients and saved results use), a name for the menu and the
    /// Addressables address of its scene, which is also the scene's name.
    /// </summary>
    [Serializable]
    public sealed class MapDefinition
    {
        public string Id;
        public string DisplayName;
        public string SceneAddress;
    }
}
