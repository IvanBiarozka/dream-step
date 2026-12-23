using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Menu, arena and back: the client flow with scenes that load at once.</summary>
    public sealed class ClientFlowTests
    {
        private FakeScenes scenes;
        private MemorySettingsStore store;
        private ClientFlow flow;
        private int settingsChanges;

        [SetUp]
        public void SetUp()
        {
            scenes = new FakeScenes();
            store = new MemorySettingsStore();
        }

        [TearDown]
        public void TearDown()
        {
            flow?.Dispose();
        }

        [Test]
        public void TheClientStartsInTheMenuWithoutANotice()
        {
            Start(default);

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Menu));
            Assert.That(scenes.Menu.Shown, Is.EqualTo(new[] { ClientNotice.None }));
        }

        [Test]
        public void PlayLeavesTheMenuAndConnectsToTheTypedServer()
        {
            Start(default);

            scenes.Menu.Play("10.0.0.5:7800");

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Arena));
            Assert.That(scenes.Log, Is.EqualTo(new[] { "load menu", "unload menu", "load arena" }));
            Assert.That(scenes.Session.ConnectedTo.Host, Is.EqualTo("10.0.0.5"));
            Assert.That(scenes.Session.ConnectedTo.Port, Is.EqualTo(7800));
        }

        [Test]
        public void ABadAddressStaysInTheMenuAndSaysWhy()
        {
            Start(default);

            scenes.Menu.Play("10.0.0.5:port");

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Menu));
            Assert.That(scenes.Menu.Shown[scenes.Menu.Shown.Count - 1], Is.EqualTo(ClientNotice.InvalidAddress));
            Assert.That(scenes.Session, Is.Null);
        }

        [Test]
        public void ALostConnectionReturnsToTheMenuWithTheReasonAndTheAddress()
        {
            Start(default);
            scenes.Menu.Play("10.0.0.5");

            scenes.Session.End(ClientNotice.ConnectionLost);

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Menu));
            Assert.That(flow.LastNotice, Is.EqualTo(ClientNotice.ConnectionLost));
            Assert.That(scenes.Menu.LastAddress, Is.EqualTo("10.0.0.5"));
            Assert.That(scenes.Log[scenes.Log.Count - 2], Is.EqualTo("unload arena"));
        }

        [Test]
        public void HostRunsTheServerOnTheDefaultPortWithTheChosenMap()
        {
            Start(default);

            scenes.Menu.Host("flat");

            Assert.That(scenes.Session.HostedPort, Is.EqualTo(ServerAddress.DefaultPort));
            Assert.That(scenes.Session.HostedMap, Is.EqualTo("flat"));
        }

        [Test]
        public void TrainingRunsAClosedSessionOnTheChosenMap()
        {
            Start(default);

            scenes.Menu.Train("training");

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Arena));
            Assert.That(scenes.Session.TrainedMap, Is.EqualTo("training"));
            Assert.That(scenes.Session.HostedPort, Is.Zero);
        }

        [Test]
        public void TheTrainArgumentStartsTrainingOnThatMap()
        {
            Start(ClientLaunch.Parse(new[] { "game", "-train", "canyons" }));

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Arena));
            Assert.That(scenes.Session.TrainedMap, Is.EqualTo("canyons"));
        }

        [Test]
        public void TheConnectArgumentSkipsTheMenuOnce()
        {
            Start(ClientLaunch.Parse(new[] { "game", "-connect", "127.0.0.1:7770" }));

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Arena));

            scenes.Session.End(ClientNotice.MatchOver);

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Menu));
        }

        [Test]
        public void AnEndedSessionCannotEndTwice()
        {
            Start(default);
            scenes.Menu.Play("10.0.0.5");
            FakeSession first = scenes.Session;
            first.End(ClientNotice.None);

            first.End(ClientNotice.ConnectionLost);

            Assert.That(flow.LastNotice, Is.EqualTo(ClientNotice.None));
            Assert.That(scenes.Log.FindAll(IsMenuLoad).Count, Is.EqualTo(2));
        }

        [Test]
        public void DisposingUnloadsBothScenes()
        {
            Start(default);
            scenes.Menu.Play("10.0.0.5");

            flow.Dispose();

            Assert.That(flow.State, Is.EqualTo(ClientFlowState.Stopped));
            Assert.That(scenes.Log, Does.Contain("unload arena"));
        }

        [Test]
        public void TheMenuAndTheArenaShareOneSettingsObject()
        {
            Start(default);
            ClientSettings inMenu = scenes.Menu.Settings;

            scenes.Menu.Play("10.0.0.5");
            scenes.Session.End(ClientNotice.None);

            Assert.That(inMenu, Is.SameAs(flow.Settings));
            Assert.That(scenes.Session.Settings, Is.SameAs(flow.Settings));
            Assert.That(scenes.Menu.Settings, Is.SameAs(flow.Settings));
        }

        [Test]
        public void SettingsAreClampedAndAnnounceOnlyRealChanges()
        {
            ClientSettings settings = new ClientSettings();
            settings.Changed += OnSettingsChanged;

            settings.SetSensitivity(100f);
            settings.SetSensitivity(100f);
            settings.SetFieldOfView(float.NaN);
            settings.SetBindingOverrides(null);

            Assert.That(settings.Sensitivity, Is.EqualTo(ClientSettings.MaxSensitivity));
            Assert.That(settings.FieldOfView, Is.EqualTo(ClientSettings.MinFieldOfView));
            Assert.That(settings.BindingOverrides, Is.Empty);
            Assert.That(settingsChanges, Is.EqualTo(2));
        }

        [Test]
        public void TheAddressAndMapOfTheLastGameComeBackAfterARestart()
        {
            Start(default);
            scenes.Menu.Play("10.0.0.7:7800");
            scenes.Session.End(ClientNotice.None);
            scenes.Menu.Host("canyons");
            flow.Dispose();

            scenes = new FakeScenes();
            Start(default);

            Assert.That(scenes.Menu.LastAddress, Is.EqualTo("10.0.0.7:7800"));
            Assert.That(scenes.Menu.LastMapId, Is.EqualTo("canyons"));
        }

        [Test]
        public void ClosingTheSettingsScreenSavesOnceAndOnlyAfterAChange()
        {
            Start(default);
            int before = store.Saves;

            flow.Settings.Commit();
            flow.Settings.SetSensitivity(2f);
            flow.Settings.SetFieldOfView(100f);
            int whileEditing = store.Saves;
            flow.Settings.Commit();

            Assert.That(whileEditing, Is.EqualTo(before));
            Assert.That(store.Saves, Is.EqualTo(before + 1));
            Assert.That(store.Saved.Sensitivity, Is.EqualTo(2f));
            Assert.That(store.Saved.FieldOfView, Is.EqualTo(100f));
        }

        [TestCase("127.0.0.1", "127.0.0.1", 7770)]
        [TestCase(" game.local:9000 ", "game.local", 9000)]
        public void AddressesParseWithAnOptionalPort(string text, string host, int port)
        {
            bool isParsed = ServerAddress.TryParse(text, out ServerAddress address);

            Assert.That(isParsed, Is.True);
            Assert.That(address.Host, Is.EqualTo(host));
            Assert.That(address.Port, Is.EqualTo(port));
        }

        [TestCase("")]
        [TestCase(":7770")]
        [TestCase("host:0")]
        [TestCase("host:70000")]
        [TestCase("two words")]
        public void BrokenAddressesAreRefused(string text)
        {
            Assert.That(ServerAddress.TryParse(text, out ServerAddress _), Is.False);
        }

        private static bool IsMenuLoad(string entry) => entry == "load menu";

        private void OnSettingsChanged() => settingsChanges++;

        private void Start(ClientLaunch launch)
        {
            SettingsService saved = new SettingsService(store);
            saved.Load();
            flow = new ClientFlow(scenes, launch, saved);
            flow.StartAsync(CancellationToken.None).Forget();
        }

        private sealed class MemorySettingsStore : ISettingsStore
        {
            public SettingsData Saved { get; private set; }
            public int Saves { get; private set; }

            public SettingsLoad Load() =>
                new SettingsLoad(Saved, Saved != null ? SettingsSource.File : SettingsSource.Defaults);

            public void Save(SettingsData data)
            {
                Saved = data;
                Saves++;
            }
        }

        private sealed class FakeScenes : IClientScenes
        {
            public readonly List<string> Log = new List<string>();

            public FakeMenu Menu { get; private set; }
            public FakeSession Session { get; private set; }

            public UniTask<IMenuView> LoadMenuAsync(CancellationToken cancellation)
            {
                Log.Add("load menu");
                FakeMenu previous = Menu;
                Menu = new FakeMenu();

                if (previous != null)
                    Menu.Shown.AddRange(previous.Shown);

                return UniTask.FromResult<IMenuView>(Menu);
            }

            public UniTask UnloadMenuAsync()
            {
                Log.Add("unload menu");
                return UniTask.CompletedTask;
            }

            public UniTask<IMatchSession> LoadArenaAsync(CancellationToken cancellation)
            {
                Log.Add("load arena");
                Session = new FakeSession();
                return UniTask.FromResult<IMatchSession>(Session);
            }

            public UniTask UnloadArenaAsync()
            {
                Log.Add("unload arena");
                return UniTask.CompletedTask;
            }

            public void Quit() => Log.Add("quit");
        }

        private sealed class FakeMenu : IMenuView
        {
            public readonly List<ClientNotice> Shown = new List<ClientNotice>();

            public event Action<string> PlayRequested;
            public event Action<string> HostRequested;
            public event Action<string> TrainingRequested;
            public event Action QuitRequested;

            public string LastAddress { get; private set; }
            public ClientSettings Settings { get; private set; }

            public void UseSettings(ClientSettings settings) => Settings = settings;

            public string LastMapId { get; private set; }

            public void Show(string address, string mapId, ClientNotice notice)
            {
                LastAddress = address;
                LastMapId = mapId;
                Shown.Add(notice);
            }

            public void Play(string address) => PlayRequested?.Invoke(address);

            public void Host(string mapId) => HostRequested?.Invoke(mapId);

            public void Train(string mapId) => TrainingRequested?.Invoke(mapId);

            public void Quit() => QuitRequested?.Invoke();
        }

        private sealed class FakeSession : IMatchSession
        {
            public event Action<ClientNotice> Ended;

            public ServerAddress ConnectedTo { get; private set; }
            public int HostedPort { get; private set; }
            public ClientSettings Settings { get; private set; }

            public void UseSettings(ClientSettings settings) => Settings = settings;

            public void Connect(ServerAddress address) => ConnectedTo = address;

            public string HostedMap { get; private set; }
            public string TrainedMap { get; private set; }

            public void Train(string mapId) => TrainedMap = mapId;

            public void Host(ushort port, string mapId)
            {
                HostedPort = port;
                HostedMap = mapId;
            }

            public void End(ClientNotice notice) => Ended?.Invoke(notice);
        }
    }
}
