using Ami.BroAudio;
using GameAudio;
using UnityEngine;

namespace Platformer
{
    /// <summary>Throttled wheel feedback; confinement/following changes remain silent.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BoundedCameraZoom))]
    public sealed class CameraAudioFeedback : MonoBehaviour
    {
        public SoundID zoom;
        [Min(0.05f)] public float cooldown = 0.12f;
        private BoundedCameraZoom cameraZoom;
        private float nextSound;

        private void OnEnable()
        {
            cameraZoom = GetComponent<BoundedCameraZoom>();
            cameraZoom.ZoomChanged += OnZoom;
            nextSound = 0f;
        }

        private void OnDisable()
        {
            if (cameraZoom != null) cameraZoom.ZoomChanged -= OnZoom;
        }

        private void OnZoom()
        {
            if (Time.timeScale <= 0f || Time.unscaledTime < nextSound) return;
            nextSound = Time.unscaledTime + cooldown;
            FeedbackAudio.Play(zoom);
        }
    }
}
