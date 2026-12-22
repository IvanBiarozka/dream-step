namespace DreamDuelArena.Server
{
    /// <summary>FNV-1a over UTF-16 chars: the same text gives the same hash on every platform and run.</summary>
    public static class StableHash
    {
        private const uint OffsetBasis = 2166136261u;
        private const uint Prime = 16777619u;

        public static uint Of(string text)
        {
            uint hash = OffsetBasis;

            foreach (char character in text)
            {
                hash ^= (byte)(character & 0xFF);
                hash *= Prime;
                hash ^= (byte)(character >> 8);
                hash *= Prime;
            }

            return hash;
        }
    }
}
