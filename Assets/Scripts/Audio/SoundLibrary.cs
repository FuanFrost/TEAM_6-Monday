using System;
using UnityEngine;

/// <summary>Every sound effect in the game. Add a new one here and give it a slot below.</summary>
public enum Sound
{
    Jump,
    WallJump,
    Dash,
    Land,
    FallOut,
    ButtonClick,
    PauseOpen,
    Collect,
    Checkpoint,
    Fruit,
    Question,
    AnswerClick,
    Dying,
    Win
}

/// <summary>
/// The list of sound effects. DRAG AUDIO CLIPS into the asset at
/// Assets/Settings/Resources/SoundLibrary. An empty slot is simply silent.
///
/// The asset must stay in a folder called "Resources" with that name, so the game can find it
/// without every scene needing a reference to it.
/// </summary>
[CreateAssetMenu(menuName = "Platformer/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    /// <summary>One slot: the clip and how loud it plays.</summary>
    [Serializable]
    public class Entry
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("General")]
    public Entry jump = new Entry();
    public Entry wallJump = new Entry();
    public Entry dash = new Entry();
    public Entry land = new Entry();
    [Tooltip("Falling into a pit or out of bounds.")]
    public Entry fallOut = new Entry();

    public Entry collect = new Entry();

    [Header("Pickups")]
    public Entry checkpoint = new Entry();
    public Entry fruit = new Entry();
    [Tooltip("A question panel opens.")]
    public Entry question = new Entry();
    [Tooltip("An answer is chosen in a question panel.")]
    public Entry answerClick = new Entry();

    [Header("Match")]
    [Tooltip("A player runs out of lives.")]
    public Entry dying = new Entry();
    [Tooltip("Someone wins the match.")]
    public Entry win = new Entry();

    [Header("Menu")]
    public Entry buttonClick = new Entry();
    public Entry pauseOpen = new Entry();

    public Entry Get(Sound sound)
    {
        switch (sound)
        {
            case Sound.Jump: return jump;
            case Sound.WallJump: return wallJump;
            case Sound.Dash: return dash;
            case Sound.Land: return land;
            case Sound.FallOut: return fallOut;
            case Sound.ButtonClick: return buttonClick;
            case Sound.PauseOpen: return pauseOpen;
            case Sound.Collect: return collect;
            case Sound.Checkpoint: return checkpoint;
            case Sound.Fruit: return fruit;
            case Sound.Question: return question;
            case Sound.AnswerClick: return answerClick;
            case Sound.Dying: return dying;
            case Sound.Win: return win;
            default: return null;
        }
    }
}
