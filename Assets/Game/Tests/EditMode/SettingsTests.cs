using System;
using System.IO;
using UnityEngine;
using UnityEngine.TestTools;
using DreamDuelArena.Application;
using DreamDuelArena.Infrastructure.Content;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>settings.json: missing, broken and half-written files, old versions, values out of range.</summary>
    public sealed class SettingsTests
    {
        private string directory;
        private LocalSettingsStore store;

        private string MainPath => Path.Combine(directory, LocalSettingsStore.FileName);
        private string BackupPath => Path.Combine(directory, "settings.backup.json");
        private string TemporaryPath => Path.Combine(directory, "settings.json.tmp");

        [SetUp]
        public void SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "dda-settings-" + Guid.NewGuid().ToString("N"));
            store = new LocalSettingsStore(directory);
            LogAssert.ignoreFailingMessages = true;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;

            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }

        [Test]
        public void WithoutAFileTheDefaultsApply()
        {
            SettingsService service = Service();

            Assert.That(service.LoadedFrom, Is.EqualTo(SettingsSource.Defaults));
            Assert.That(service.Settings.Sensitivity, Is.EqualTo(ClientSettings.DefaultSensitivity));
            Assert.That(service.LastAddress, Is.EqualTo(ServerAddress.LocalHost));
        }

        [Test]
        public void SavedSettingsComeBackOnTheNextStart()
        {
            store.Save(Data(2.5f, 105f, "{\"bindings\":[]}", "10.0.0.5", "ring"));

            SettingsService service = Service();

            Assert.That(service.LoadedFrom, Is.EqualTo(SettingsSource.File));
            Assert.That(service.Settings.Sensitivity, Is.EqualTo(2.5f));
            Assert.That(service.Settings.FieldOfView, Is.EqualTo(105f));
            Assert.That(service.Settings.BindingOverrides, Is.EqualTo("{\"bindings\":[]}"));
            Assert.That(service.LastAddress, Is.EqualTo("10.0.0.5"));
            Assert.That(service.LastMapId, Is.EqualTo("ring"));
        }

        [Test]
        public void ABrokenFileFallsBackToTheLastValidCopy()
        {
            store.Save(Data(1.5f, 80f));
            store.Save(Data(3f, 100f));
            File.WriteAllText(MainPath, "{ broken");

            SettingsService service = Service();

            Assert.That(service.LoadedFrom, Is.EqualTo(SettingsSource.Backup));
            Assert.That(service.Settings.Sensitivity, Is.EqualTo(1.5f));
        }

        [Test]
        public void WhenBothFilesAreBrokenTheDefaultsApply()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(MainPath, "not json");
            File.WriteAllText(BackupPath, "");

            SettingsService service = Service();

            Assert.That(service.LoadedFrom, Is.EqualTo(SettingsSource.Defaults));
            Assert.That(service.Settings.FieldOfView, Is.EqualTo(ClientSettings.DefaultFieldOfView));
        }

        [Test]
        public void AWriteCutShortKeepsTheOldSettings()
        {
            store.Save(Data(2f, 95f));
            File.WriteAllText(TemporaryPath, "{\"Sensitivity\": 4");

            SettingsService service = Service();

            Assert.That(service.LoadedFrom, Is.EqualTo(SettingsSource.File));
            Assert.That(service.Settings.Sensitivity, Is.EqualTo(2f));
        }

        [Test]
        public void ASaveLeavesNoTemporaryFileBehind()
        {
            store.Save(Data(2f, 95f));
            store.Save(Data(2.2f, 96f));

            Assert.That(File.Exists(MainPath), Is.True);
            Assert.That(File.Exists(TemporaryPath), Is.False);
        }

        [Test]
        public void ValuesOutOfRangeAreBroughtBackIntoIt()
        {
            Directory.CreateDirectory(directory);
            string outOfRange = "{\"SchemaVersion\":1,\"Sensitivity\":1000,\"FieldOfView\":-5,\"LastAddress\":\"\"}";
            File.WriteAllText(MainPath, outOfRange);

            SettingsService service = Service();

            Assert.That(service.Settings.Sensitivity, Is.EqualTo(ClientSettings.MaxSensitivity));
            Assert.That(service.Settings.FieldOfView, Is.EqualTo(ClientSettings.MinFieldOfView));
            Assert.That(service.LastAddress, Is.EqualTo(ServerAddress.LocalHost));
        }

        [Test]
        public void AnOlderFileWithoutNewerFieldsKeepsWhatItHasAndGetsDefaultsForTheRest()
        {
            Directory.CreateDirectory(directory);
            File.WriteAllText(MainPath, "{\"SchemaVersion\":0,\"Sensitivity\":3}");

            SettingsData upgraded = SettingsMigration.Upgrade(store.Load().Data);

            Assert.That(upgraded.SchemaVersion, Is.EqualTo(SettingsMigration.CurrentVersion));
            Assert.That(upgraded.Sensitivity, Is.EqualTo(3f));
            Assert.That(upgraded.FieldOfView, Is.EqualTo(ClientSettings.DefaultFieldOfView));
            Assert.That(upgraded.LastMapId, Is.Empty);
        }

        [Test]
        public void ChangesWaitForTheEndOfEditingAndAreFlushedOnExit()
        {
            SettingsService service = Service();

            service.Settings.SetSensitivity(4f);
            bool isWrittenWhileEditing = File.Exists(MainPath);
            service.Dispose();

            Assert.That(isWrittenWhileEditing, Is.False);
            Assert.That(Service().Settings.Sensitivity, Is.EqualTo(4f));
        }

        private SettingsService Service()
        {
            SettingsService service = new SettingsService(store);
            service.Load();

            return service;
        }

        private static SettingsData Data(
            float sensitivity,
            float fieldOfView,
            string bindings = "",
            string address = "127.0.0.1",
            string map = "") =>
            new SettingsData
            {
                Sensitivity = sensitivity,
                FieldOfView = fieldOfView,
                BindingOverrides = bindings,
                LastAddress = address,
                LastMapId = map,
            };
    }
}
