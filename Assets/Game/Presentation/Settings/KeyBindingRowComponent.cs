using System;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>One line of the key list: the button that starts listening for a new key, and its caption.</summary>
    public sealed class KeyBindingRowComponent : MonoBehaviour
    {
        [SerializeField] private int row;
        [SerializeField] private Button button;
        [SerializeField] private Text key;

        public event Action<int> Clicked;

        public int Row => row;
        public string DisplayedKey => key.text;

        private void Awake() => button.onClick.AddListener(OnClicked);

        private void OnDestroy() => button.onClick.RemoveListener(OnClicked);

        public void ShowKey(string text) => key.text = text;

        private void OnClicked() => Clicked?.Invoke(row);
    }
}
