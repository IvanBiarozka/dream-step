using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// The one place every player is built from, by hand (menu), by Tools/build.sh and by CI:
    /// -executeMethod DreamDuelArena.Editor.BuildEntry.BuildFromCommandLine -ddaTarget NAME [-ddaRelease].
    /// The editor must already run on the target platform (-buildTarget): Addressables builds the map content for
    /// the active platform. From the command line the process exits with 0 only when the build succeeded.
    /// </summary>
    public static class BuildEntry
    {
        public const string ServerLinuxArm64 = "server-linux-arm64";
        public const string ServerLinuxX64 = "server-linux-x64";
        public const string SpikeMac = "spike-mac";
        public const string GameMac = "game-mac";
        public const string GameWindows = "game-windows";

        private const string TargetArgument = "-ddaTarget";
        private const string ReleaseArgument = "-ddaRelease";
        private const string ArenaScene = "Assets/Game/Scenes/Spike.unity";
        private const long BytesPerMegabyte = 1024 * 1024;

        private static readonly BuildRecipe[] Recipes =
        {
            new BuildRecipe(
                ServerLinuxArm64,
                BuildTarget.StandaloneLinux64,
                StandaloneBuildSubtarget.Server,
                OSArchitecture.ARM64,
                "Builds/Server/linux-arm64/DreamDuelArenaServer",
                false),
            new BuildRecipe(
                ServerLinuxX64,
                BuildTarget.StandaloneLinux64,
                StandaloneBuildSubtarget.Server,
                OSArchitecture.x64,
                "Builds/Server/linux-x64/DreamDuelArenaServer",
                false),
            new BuildRecipe(
                SpikeMac,
                BuildTarget.StandaloneOSX,
                StandaloneBuildSubtarget.Player,
                OSArchitecture.x64,
                "Builds/Spike/mac/spike.app",
                false),
            new BuildRecipe(
                GameMac,
                BuildTarget.StandaloneOSX,
                StandaloneBuildSubtarget.Player,
                OSArchitecture.x64,
                "Builds/Game/mac/DreamDuelArena.app",
                true),
            new BuildRecipe(
                GameWindows,
                BuildTarget.StandaloneWindows64,
                StandaloneBuildSubtarget.Player,
                OSArchitecture.x64,
                "Builds/Game/windows/DreamDuelArena.exe",
                true),
        };

        [MenuItem("Tools/Dream Duel Arena/Build/Server Linux ARM64 (IL2CPP)")]
        public static void BuildServerLinuxArm64() => Build(ServerLinuxArm64, false);

        [MenuItem("Tools/Dream Duel Arena/Build/Server Linux x64 (IL2CPP)")]
        public static void BuildServerLinuxX64() => Build(ServerLinuxX64, false);

        [MenuItem("Tools/Dream Duel Arena/Build/Spike Player macOS")]
        public static void BuildSpikeMac() => Build(SpikeMac, false);

        [MenuItem("Tools/Dream Duel Arena/Build/Game macOS")]
        public static void BuildGameMac() => Build(GameMac, false);

        [MenuItem("Tools/Dream Duel Arena/Build/Game Windows")]
        public static void BuildGameWindows() => Build(GameWindows, false);

        public static void BuildFromCommandLine()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, TargetArgument);
            string target = index >= 0 && index + 1 < args.Length ? args[index + 1] : string.Empty;
            bool isRelease = Array.IndexOf(args, ReleaseArgument) >= 0;
            bool isBuilt = Build(target, isRelease);

            EditorApplication.Exit(isBuilt ? 0 : 1);
        }

        /// <summary>Builds one recipe; returns whether the player was written.</summary>
        public static bool Build(string name, bool isRelease)
        {
            BuildRecipe recipe = Find(name);

            if (recipe == null)
            {
                Debug.LogError($"Build: unknown target '{name}'");
                return false;
            }

            if (!CanBuild(recipe))
                return false;

            return BuildWithSettings(recipe, isRelease);
        }

        private static bool CanBuild(BuildRecipe recipe)
        {
            // Without the module Unity cannot even switch to the platform, so this is checked first.
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, recipe.Target))
            {
                Debug.LogError($"Build: the {recipe.Target} build support module is not installed (Unity Hub).");
                return false;
            }

            if (EditorUserBuildSettings.activeBuildTarget != recipe.Target)
            {
                BuildTarget active = EditorUserBuildSettings.activeBuildTarget;
                Debug.LogError(
                    $"Build: the active platform is {active}, not {recipe.Target}. " +
                    "Build with Tools/build.sh, or switch the platform in Build Profiles first.");
                return false;
            }

            return true;
        }

        // Servers are IL2CPP, so IL2CPP, stripping and Fish-Net code generation problems show at every build;
        // players stay on Mono. The changed settings are put back afterwards.
        private static bool BuildWithSettings(BuildRecipe recipe, bool isRelease)
        {
            NamedBuildTarget named = recipe.IsServer ? NamedBuildTarget.Server : NamedBuildTarget.Standalone;
            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(named);
            OSArchitecture architecture = UnityEditor.LinuxStandalone.UserBuildSettings.architecture;
            StandaloneBuildSubtarget subtarget = EditorUserBuildSettings.standaloneBuildSubtarget;

            try
            {
                EditorUserBuildSettings.standaloneBuildSubtarget = recipe.Subtarget;

                if (recipe.IsServer)
                {
                    PlayerSettings.SetScriptingBackend(named, ScriptingImplementation.IL2CPP);
                    UnityEditor.LinuxStandalone.UserBuildSettings.architecture = recipe.Architecture;
                }

                // The map scenes travel as Addressables content, not as build scenes.
                if (!MapTools.BuildContent())
                    return false;

                return Run(recipe, isRelease);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(named, backend);
                UnityEditor.LinuxStandalone.UserBuildSettings.architecture = architecture;
                EditorUserBuildSettings.standaloneBuildSubtarget = subtarget;
            }
        }

        private static bool Run(BuildRecipe recipe, bool isRelease)
        {
            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = recipe.IsGame ? MenuTools.GameScenes() : new[] { ArenaScene },
                locationPathName = recipe.Output,
                target = recipe.Target,
                subtarget = (int)recipe.Subtarget,
                options = isRelease ? BuildOptions.None : BuildOptions.Development,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            string kind = isRelease ? "release" : "development";
            Debug.Log(
                $"Build {recipe.Name} ({kind}): {summary.result}, {summary.totalSize / BytesPerMegabyte} MB, " +
                $"errors={summary.totalErrors}, {recipe.Output}");
            LogErrors(report);

            bool isWritten = File.Exists(recipe.Output) || Directory.Exists(recipe.Output);

            return summary.result == BuildResult.Succeeded && isWritten;
        }

        private static void LogErrors(BuildReport report)
        {
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        Debug.Log("Build error in '" + step.name + "': " + message.content);
                }
            }
        }

        private static BuildRecipe Find(string name)
        {
            foreach (BuildRecipe recipe in Recipes)
            {
                if (recipe.Name == name)
                    return recipe;
            }

            return null;
        }

        private sealed class BuildRecipe
        {
            public string Name { get; }
            public BuildTarget Target { get; }
            public StandaloneBuildSubtarget Subtarget { get; }
            public OSArchitecture Architecture { get; }
            public string Output { get; }

            // The game starts in Bootstrap and the menu; the spike player and the servers start in the arena.
            public bool IsGame { get; }

            public bool IsServer => Subtarget == StandaloneBuildSubtarget.Server;

            public BuildRecipe(
                string name,
                BuildTarget target,
                StandaloneBuildSubtarget subtarget,
                OSArchitecture architecture,
                string output,
                bool isGame)
            {
                Name = name;
                Target = target;
                Subtarget = subtarget;
                Architecture = architecture;
                Output = output;
                IsGame = isGame;
            }
        }
    }
}
