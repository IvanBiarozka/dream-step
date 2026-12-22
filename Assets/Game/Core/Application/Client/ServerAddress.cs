using System.Globalization;

namespace DreamDuelArena.Application
{
    /// <summary>A game server as the player types it: "host" or "host:port".</summary>
    public readonly struct ServerAddress
    {
        public const ushort DefaultPort = 7770;
        public const string LocalHost = "127.0.0.1";

        public readonly string Host;
        public readonly ushort Port;

        public ServerAddress(string host, ushort port)
        {
            Host = host;
            Port = port;
        }

        public override string ToString() => $"{Host}:{Port}";

        public static bool TryParse(string text, out ServerAddress address)
        {
            address = default;
            string trimmed = text == null ? string.Empty : text.Trim();
            int colon = trimmed.LastIndexOf(':');
            string host = colon < 0 ? trimmed : trimmed.Substring(0, colon);
            ushort port = DefaultPort;

            if (host.Length == 0 || host.IndexOf(' ') >= 0)
                return false;

            if (colon >= 0 && !TryParsePort(trimmed.Substring(colon + 1), out port))
                return false;

            address = new ServerAddress(host, port);

            return true;
        }

        private static bool TryParsePort(string text, out ushort port)
        {
            bool isNumber = ushort.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out port);

            return isNumber && port > 0;
        }
    }
}
