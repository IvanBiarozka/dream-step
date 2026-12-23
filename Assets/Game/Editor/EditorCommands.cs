using System.IO;
using UnityEngine;
using UnityEditor;
using Application = UnityEngine.Application;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// Local automation hook: runs a fixed whitelist of menu actions when a command name is written to
    /// Temp/dda-command.txt, so tests and spike builds can be started without clicking while the Editor stays
    /// open. Unknown text is ignored.
    /// </summary>
    [InitializeOnLoad]
    public static class EditorCommands
    {
        private const double PollSeconds = 1.0;
        private static readonly string CommandFile = Path.Combine("Temp", "dda-command.txt");
        private static double nextPoll;

        static EditorCommands()
        {
            if (Application.isBatchMode)
                return;

            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll)
                return;

            nextPoll = EditorApplication.timeSinceStartup + PollSeconds;

            if (IsEditorBusy())
                return;

            if (!File.Exists(CommandFile))
                return;

            string command;

            try
            {
                command = File.ReadAllText(CommandFile).Trim();
                File.Delete(CommandFile);
            }
            catch (IOException)
            {
                return;
            }

            Debug.Log("[Commands] " + command);
            Execute(command);
        }

        private static bool IsEditorBusy() =>
            EditorApplication.isCompiling
            || EditorApplication.isUpdating
            || EditorApplication.isPlayingOrWillChangePlaymode;

        private static void Execute(string command)
        {
            switch (command)
            {
                case "refresh":
                    AssetDatabase.Refresh();
                    break;
                case "run-editmode":
                    BootstrapPlayMode.RunEditModeTests();
                    break;
                case "run-playmode":
                    BootstrapPlayMode.RunPlayModeTests();
                    break;
                case "create-playground":
                    PlaygroundTools.Create();
                    break;
                case "spike-create-scene":
                    SpikeTools.CreateSpikeScene();
                    break;
                case "spike-build-linux-server":
                    BuildEntry.BuildServerLinuxX64();
                    break;
                case "spike-build-mac":
                    BuildEntry.BuildSpikeMac();
                    break;
                default:
                    Debug.LogWarning("[Commands] unknown command ignored: " + command);
                    break;
            }
        }
    }
}
