using System;

namespace DreamDuelArena.Application
{
    /// <summary>Command-line wishes of a client: "-connect host:port" skips the menu once (tests, shortcuts).</summary>
    public readonly struct ClientLaunch
    {
        public const string ConnectArgument = "-connect";

        public readonly string ConnectTo;

        public bool HasConnect => !string.IsNullOrEmpty(ConnectTo);

        public ClientLaunch(string connectTo)
        {
            ConnectTo = connectTo;
        }

        public static ClientLaunch Parse(string[] args)
        {
            int index = Array.IndexOf(args, ConnectArgument);

            if (index < 0 || index + 1 >= args.Length)
                return default;

            return new ClientLaunch(args[index + 1]);
        }
    }
}
