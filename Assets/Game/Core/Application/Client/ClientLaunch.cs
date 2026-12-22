using System;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// Command-line wishes of a client that skip the menu once (tests, shortcuts): "-connect host:port" joins a
    /// server, "-train mapId" starts training on that map.
    /// </summary>
    public readonly struct ClientLaunch
    {
        public const string ConnectArgument = "-connect";
        public const string TrainArgument = "-train";

        public readonly string ConnectTo;
        public readonly string TrainOn;

        public bool HasConnect => !string.IsNullOrEmpty(ConnectTo);
        public bool HasTraining => !string.IsNullOrEmpty(TrainOn);

        public ClientLaunch(string connectTo, string trainOn = null)
        {
            ConnectTo = connectTo;
            TrainOn = trainOn;
        }

        public static ClientLaunch Parse(string[] args) =>
            new ClientLaunch(ValueAfter(args, ConnectArgument), ValueAfter(args, TrainArgument));

        private static string ValueAfter(string[] args, string name)
        {
            int index = Array.IndexOf(args, name);

            return index < 0 || index + 1 >= args.Length ? null : args[index + 1];
        }
    }
}
