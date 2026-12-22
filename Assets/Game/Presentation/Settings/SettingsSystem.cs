using System.Globalization;
using UnityEngine.InputSystem;
using DreamDuelArena.Application;

namespace DreamDuelArena.Presentation
{
    /// <summary>The rows of the settings screen and how their values read.</summary>
    public static class SettingsSystem
    {
        // The slider ranges; the editor builds the screen from these without seeing the application layer.
        public const float MinSensitivity = ClientSettings.MinSensitivity;
        public const float MaxSensitivity = ClientSettings.MaxSensitivity;
        public const float MinFieldOfView = ClientSettings.MinFieldOfView;
        public const float MaxFieldOfView = ClientSettings.MaxFieldOfView;
        public const int NoBinding = -1;
        public const string WaitingForKey = "Нажмите клавишу…";

        private const string PlayerMap = "Player";

        public static readonly KeyBindingRow[] Rows =
        {
            new KeyBindingRow("Вперёд", "Move", "up"),
            new KeyBindingRow("Назад", "Move", "down"),
            new KeyBindingRow("Влево", "Move", "left"),
            new KeyBindingRow("Вправо", "Move", "right"),
            new KeyBindingRow("Прыжок", "Jump", ""),
            new KeyBindingRow("Подкат", "Slide", ""),
            new KeyBindingRow("Рывок", "Dash", ""),
            new KeyBindingRow("Меч", "Attack", ""),
            new KeyBindingRow("Сюрикен", "Throw", ""),
            new KeyBindingRow("Блок", "Block", ""),
        };

        /// <summary>The binding a row edits: a part of the composite for the move keys, else the only one.</summary>
        public static int BindingIndex(InputActionAsset controls, KeyBindingRow row, out InputAction action)
        {
            action = controls.FindActionMap(PlayerMap, true).FindAction(row.Action, true);

            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding binding = action.bindings[i];
                bool isWanted = row.Part.Length == 0 ? !binding.isComposite : binding.isPartOfComposite;

                if (isWanted && (row.Part.Length == 0 || binding.name == row.Part))
                    return i;
            }

            return NoBinding;
        }

        /// <summary>The physical key whatever the keyboard layout: a Russian layout still reads W, not Ц.</summary>
        public static string KeyText(InputActionAsset controls, KeyBindingRow row)
        {
            int index = BindingIndex(controls, row, out InputAction action);

            if (index == NoBinding)
                return "—";

            string path = action.bindings[index].effectivePath;

            return InputControlPath.ToHumanReadableString(
                path,
                InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        public static string SensitivityText(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        public static string FieldOfViewText(float value) => $"{value:0}°";
    }
}
