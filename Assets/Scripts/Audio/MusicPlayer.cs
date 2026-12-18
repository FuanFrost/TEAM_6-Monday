using UnityEngine;
using UnityEngine.SceneManagement;

namespace CookingGame
{
    /// <summary>
    /// Loops the track that fits the current scene (see <see cref="MusicSettings"/>) and follows the player's
    /// volume sliders. Survives scene loads, so restarting a match does not restart its music.
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        private MusicSettings settings;
        private AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var settings = Resources.Load<MusicSettings>("MusicSettings");
            if (settings == null) return;
            var player = new GameObject("Music Player").AddComponent<MusicPlayer>();
            DontDestroyOnLoad(player.gameObject);
            player.settings = settings;
            player.source = player.gameObject.AddComponent<AudioSource>();
            player.source.loop = true;
            player.source.playOnAwake = false;
            player.source.ignoreListenerPause = true;
            SceneManager.sceneLoaded += player.OnSceneLoaded;
            GameAudioSettings.Changed += player.ApplyVolume;
            player.ApplyVolume();
            player.PlayFor(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            GameAudioSettings.Changed -= ApplyVolume;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) PlayFor(scene);
        }

        private void PlayFor(Scene scene)
        {
            AudioClip clip = scene.name != settings.matchScene ? settings.menu
                : CoopSession.Active ? settings.multiplayer : settings.singlePlayer;
            if (source.clip == clip && source.isPlaying) return;
            source.clip = clip;
            if (clip != null) source.Play();
        }

        private void ApplyVolume() =>
            source.volume = settings.volume * GameAudioSettings.Master * GameAudioSettings.Music;
    }
}
