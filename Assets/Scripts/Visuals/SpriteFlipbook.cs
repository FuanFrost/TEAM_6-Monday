using UnityEngine;

namespace CookingGame
{
    /// <summary>Plays a looping sprite sequence on a SpriteRenderer, e.g. the oven fire.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteFlipbook : MonoBehaviour
    {
        [Tooltip("Frames played in order, then repeated.")]
        public Sprite[] frames;
        [Tooltip("Frames per second.")]
        [Min(0.1f)] public float framesPerSecond = 8f;
        [Tooltip("Start each instance at a different point so neighbouring flames do not flicker in sync.")]
        public bool randomStart = true;

        private SpriteRenderer target;
        private float offset;

        private void Awake()
        {
            target = GetComponent<SpriteRenderer>();
            if (randomStart) offset = Random.value * 10f;
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            // Real time, so the fire keeps burning while the pause menu freezes the game.
            int index = Mathf.FloorToInt((Time.unscaledTime + offset) * framesPerSecond) % frames.Length;
            target.sprite = frames[index];
        }
    }
}
