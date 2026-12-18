using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// The background music of the game. To change a track, drag another clip into one of these fields.
    /// The asset lives in Assets/Resources so <see cref="MusicPlayer"/> finds it without any scene setup.
    /// </summary>
    [CreateAssetMenu(menuName = "Cooking Game/Music Settings", fileName = "MusicSettings")]
    public sealed class MusicSettings : ScriptableObject
    {
        [Tooltip("Plays on the main menu.")]
        public AudioClip menu;
        [Tooltip("Plays during a one-player match.")]
        public AudioClip singlePlayer;
        [Tooltip("Plays during a two-player match.")]
        public AudioClip multiplayer;
        [Tooltip("Scene that counts as a match; every other scene plays the menu track.")]
        public string matchScene = "LayoutScene";
        [Range(0f, 1f), Tooltip("Level of the music before the player's Master and Music sliders.")]
        public float volume = 0.5f;
    }
}
