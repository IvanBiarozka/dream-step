using System;
using System.IO;
using UnityEngine;
using DreamDuelArena.Application;

namespace DreamDuelArena.Infrastructure.Content
{
    /// <summary>
    /// settings.json in the player's data folder. A write goes to a temporary file first and then replaces the
    /// real one, and the previous valid file is kept as a backup, so a crash in the middle of a write leaves
    /// either the old or the new settings, never a broken file. A broken file falls back to the backup, then to
    /// the defaults.
    /// </summary>
    public sealed class LocalSettingsStore : ISettingsStore
    {
        public const string FileName = "settings.json";

        private const string BackupName = "settings.backup.json";
        private const string TemporaryName = "settings.json.tmp";

        private readonly string directory;

        public LocalSettingsStore(string directory)
        {
            this.directory = directory;
        }

        private string MainPath => Path.Combine(directory, FileName);
        private string BackupPath => Path.Combine(directory, BackupName);
        private string TemporaryPath => Path.Combine(directory, TemporaryName);

        /// <summary>The store the game uses: Application.persistentDataPath.</summary>
        public static LocalSettingsStore ForPlayer() =>
            new LocalSettingsStore(UnityEngine.Application.persistentDataPath);

        public SettingsLoad Load()
        {
            if (TryRead(MainPath, out SettingsData data))
                return Loaded(data, SettingsSource.File);

            if (TryRead(BackupPath, out data))
                return Loaded(data, SettingsSource.Backup);

            return Loaded(null, SettingsSource.Defaults);
        }

        public void Save(SettingsData data)
        {
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(TemporaryPath, JsonUtility.ToJson(data, true));

                // Only a file that reads back keeps the job of last valid copy.
                if (TryRead(MainPath, out SettingsData _))
                    File.Copy(MainPath, BackupPath, true);

                if (File.Exists(MainPath))
                    File.Replace(TemporaryPath, MainPath, null);
                else
                    File.Move(TemporaryPath, MainPath);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // A failed save must not take the game down; the settings stay in memory for this run.
                Debug.LogWarning($"[Settings] could not save {MainPath}: {error.Message}");
            }
        }

        private SettingsLoad Loaded(SettingsData data, SettingsSource source)
        {
            Debug.Log($"[Settings] loaded from {source} ({directory})");

            return new SettingsLoad(data, source);
        }

        private static bool TryRead(string path, out SettingsData data)
        {
            data = null;

            if (!File.Exists(path))
                return false;

            try
            {
                string text = File.ReadAllText(path);

                if (string.IsNullOrWhiteSpace(text))
                    return false;

                data = JsonUtility.FromJson<SettingsData>(text);
            }
            catch (Exception error) when (error is ArgumentException || error is IOException)
            {
                Debug.LogWarning($"[Settings] {path} is unreadable: {error.Message}");
                return false;
            }

            return data != null;
        }
    }
}
