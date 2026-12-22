using DreamDuelArena.Application;

namespace DreamDuelArena.Presentation
{
    /// <summary>What the menu and the connection screen say.</summary>
    public static class MenuSystem
    {
        public const string WaitingText = "Ожидание соперника…";

        public static string NoticeText(ClientNotice notice)
        {
            switch (notice)
            {
                case ClientNotice.InvalidAddress:
                    return "Неверный адрес. Пример: 192.168.0.10 или 192.168.0.10:7770";
                case ClientNotice.ConnectFailed:
                    return "Не удалось подключиться к серверу";
                case ClientNotice.ServerFull:
                    return "Сервер занят: матч уже идёт";
                case ClientNotice.VersionMismatch:
                    return "Версия игры не совпадает с сервером";
                case ClientNotice.ConnectionLost:
                    return "Связь с сервером потеряна";
                case ClientNotice.MatchOver:
                    return "Матч завершён";
                default:
                    return string.Empty;
            }
        }

        public static bool IsError(ClientNotice notice) =>
            notice != ClientNotice.None && notice != ClientNotice.MatchOver;

        public static string ConnectingText(string address) => $"Подключение к {address}…";

        /// <summary>The map the Host button will create the game on.</summary>
        public static string MapText(string displayName) =>
            string.IsNullOrEmpty(displayName) ? "Карта: нет карт" : $"Карта: {displayName}";
    }
}
