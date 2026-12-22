using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DreamDuelArena.Application;
using DreamDuelArena.Editor;
using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEditor;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>The settings screen: rows find their bindings, values and the player's keys show up.</summary>
    public sealed class SettingsScreenTests
    {
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const int ForwardRow = 0;
        private const int JumpRow = 4;

        private readonly List<Object> created = new List<Object>();
        private InputActionAsset controls;

        [SetUp]
        public void SetUp()
        {
            controls = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath));
            created.Add(controls);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created)
                Object.DestroyImmediate(item);

            created.Clear();
        }

        [Test]
        public void EveryRowFindsItsBinding()
        {
            foreach (KeyBindingRow row in SettingsSystem.Rows)
            {
                int index = SettingsSystem.BindingIndex(controls, row, out InputAction _);

                Assert.That(index, Is.Not.EqualTo(SettingsSystem.NoBinding), row.Caption);
            }
        }

        [Test]
        public void MoveRowsPointAtTheirCompositeParts()
        {
            KeyBindingRow forward = SettingsSystem.Rows[ForwardRow];

            int index = SettingsSystem.BindingIndex(controls, forward, out InputAction action);

            Assert.That(action.bindings[index].name, Is.EqualTo("up"));
            Assert.That(action.bindings[index].path, Is.EqualTo("<Keyboard>/w"));
        }

        [Test]
        public void TheScreenShowsTheValuesAndTheDefaultKeys()
        {
            SettingsComponent screen = NewScreen();

            screen.Bind(new ClientSettings());
            screen.Open();

            Assert.That(screen.IsShown, Is.True);
            Assert.That(screen.DisplayedKey(ForwardRow), Is.EqualTo("W"));
            Assert.That(screen.DisplayedKey(JumpRow), Is.EqualTo("Space"));
        }

        [Test]
        public void SavedOverridesShowTheNewKey()
        {
            SettingsComponent screen = NewScreen();
            ClientSettings settings = new ClientSettings();
            controls.FindAction("Player/Jump", true).ApplyBindingOverride(0, "<Keyboard>/j");
            settings.SetBindingOverrides(controls.SaveBindingOverridesAsJson());

            screen.Bind(settings);

            Assert.That(screen.DisplayedKey(JumpRow), Is.EqualTo("J"));
        }

        [Test]
        public void ClosingHidesTheScreen()
        {
            SettingsComponent screen = NewScreen();
            screen.Open();

            screen.Close();

            Assert.That(screen.IsShown, Is.False);
        }

        [TestCase(1f, "1.0")]
        [TestCase(2.26f, "2.3")]
        public void SensitivityReadsWithOneDecimal(float value, string expected)
        {
            Assert.That(SettingsSystem.SensitivityText(value), Is.EqualTo(expected));
        }

        private SettingsComponent NewScreen()
        {
            SettingsComponent screen = HudTools.CreateSettingsHud();
            created.Add(screen.transform.root.gameObject);

            return screen;
        }
    }
}
