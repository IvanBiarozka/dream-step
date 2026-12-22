using UnityEngine;
using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Player;
using FishNet;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// The first-person camera of the local player in the network arena. It follows the predicted motor state
    /// between ticks on Fish-Net's frame callback (no Update of its own) and only moves the camera. Without a
    /// local player the scene's overview camera stays where it is.
    /// </summary>
    public sealed class ClientCameraComponent : MonoBehaviour
    {
        private NetworkManager manager;
        private Camera view;
        private PlayerMoveComponent followed;
        private ClientSettings settings;

        public bool IsFollowing => followed != null;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            view = Camera.main;

            if (manager != null)
                manager.TimeManager.OnUpdate += OnFrame;
        }

        private void OnDestroy()
        {
            if (manager != null)
                manager.TimeManager.OnUpdate -= OnFrame;

            if (settings != null)
                settings.Changed -= ApplyFieldOfView;
        }

        /// <summary>The player's settings; the field of view follows them.</summary>
        public void UseSettings(ClientSettings value)
        {
            settings = value;
            settings.Changed += ApplyFieldOfView;
            ApplyFieldOfView();
        }

        /// <summary>The local player's motor; the camera starts looking through its eyes.</summary>
        public void Follow(PlayerMoveComponent move)
        {
            followed = move;

            if (view == null)
                view = Camera.main;

            ApplyFieldOfView();
        }

        private void ApplyFieldOfView()
        {
            float degrees = settings != null ? settings.FieldOfView : ClientSettings.DefaultFieldOfView;

            if (view != null && followed != null)
                view.fieldOfView = degrees;
        }

        private void OnFrame()
        {
            if (followed == null || view == null)
                return;

            float alpha = (float)manager.TimeManager.GetTickPercentAsDouble();
            Vector3 eyes = followed.RenderPosition(alpha) + Vector3.up * PlayerCameraSystem.EyeHeight;
            view.transform.SetPositionAndRotation(eyes, PlayerCameraSystem.ViewRotation(followed));
        }
    }
}
