using System;
using UnityEngine;

/// <summary>
/// Every sound effect in the game, grouped Player / World / Enemies / UI.
/// Add a new one here, give it a slot in SoundLibrary and a case in Get().
/// </summary>
public enum Sound
{
    // Player
    BatSqueak,
    BatWings,
    BatSwing,
    FloatDenied,
    DogBark,
    BarkFuseTick,
    BarkExplode,
    BlockBreak,
    DuckDown,
    DuckUp,
    ActionDenied,
    PlayerHurt,
    PlayerDeath,
    Footstep,
    Respawn,

    // World
    Checkpoint,
    BellCollect,
    BatteryPickup,
    SinkGurgle,
    GateOpen,
    Win,

    // Enemies
    CopTalk,
    CopAttack,
    CopHurt,
    CopDeath,
    WitchGrumble,
    WitchAttack,
    WitchHurt,
    WitchDeath,

    // UI
    ButtonClick,
    PauseOpen,
    DialogueBlip,
    DialogueNext
}

/// <summary>
/// The list of sound effects. DRAG AUDIO CLIPS into the asset at
/// Assets/Settings/Resources/SoundLibrary. An empty slot is simply silent
/// (or falls back to the old clip fields on the AudioManager).
///
/// The asset must stay in a folder called "Resources" with that name, so the game can find it
/// without every scene needing a reference to it. Play a sound from any script: Sfx.Play(Sound.DogBark);
/// </summary>
[CreateAssetMenu(menuName = "Platformer/Sound Library")]
public class SoundLibrary : ScriptableObject
{
    /// <summary>One slot: the clip and how loud it plays.</summary>
    [Serializable]
    public class Entry
    {
        [Tooltip("The sound to play. Leave empty for silence.")]
        public AudioClip clip;
        [Tooltip("Loudness of this clip before the player's SFX volume is applied.")]
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Player")]
    [Tooltip("Bat button pressed.")] public Entry batSqueak = new Entry();
    [Tooltip("Wings while floating.")] public Entry batWings = new Entry();
    [Tooltip("Bat swing / start of the float.")] public Entry batSwing = new Entry();
    [Tooltip("Float refused (no charge left or already floating).")] public Entry floatDenied = new Entry();
    [Tooltip("Dog bark.")] public Entry dogBark = new Entry();
    [Tooltip("Bark fuse ticking before the blast.")] public Entry barkFuseTick = new Entry();
    [Tooltip("Bark blast.")] public Entry barkExplode = new Entry();
    [Tooltip("A barkable block breaks.")] public Entry blockBreak = new Entry();
    [Tooltip("Ted ducks.")] public Entry duckDown = new Entry();
    [Tooltip("Ted stands up.")] public Entry duckUp = new Entry();
    [Tooltip("An action was refused (bark on cooldown, no room to stand).")] public Entry actionDenied = new Entry();
    [Tooltip("Ted is hit.")] public Entry playerHurt = new Entry();
    [Tooltip("Ted is defeated.")] public Entry playerDeath = new Entry();
    [Tooltip("A footstep.")] public Entry footstep = new Entry();
    [Tooltip("Ted comes back at the checkpoint.")] public Entry respawn = new Entry();

    [Header("World")]
    [Tooltip("Checkpoint flag raised.")] public Entry checkpoint = new Entry();
    [Tooltip("A bell is collected.")] public Entry bellCollect = new Entry();
    [Tooltip("A bat battery is picked up.")] public Entry batteryPickup = new Entry();
    [Tooltip("A sink starts sinking.")] public Entry sinkGurgle = new Entry();
    [Tooltip("The belfry gate opens.")] public Entry gateOpen = new Entry();
    [Tooltip("Level won.")] public Entry win = new Entry();

    [Header("Enemies")]
    [Tooltip("Cop warning before an attack.")] public Entry copTalk = new Entry();
    [Tooltip("Cop throws the cuffs.")] public Entry copAttack = new Entry();
    [Tooltip("Cop is hit.")] public Entry copHurt = new Entry();
    [Tooltip("Cop is defeated.")] public Entry copDeath = new Entry();
    [Tooltip("Witch warning before a spell.")] public Entry witchGrumble = new Entry();
    [Tooltip("Witch casts the hex.")] public Entry witchAttack = new Entry();
    [Tooltip("Witch is hit.")] public Entry witchHurt = new Entry();
    [Tooltip("Witch is defeated.")] public Entry witchDeath = new Entry();

    [Header("UI")]
    [Tooltip("Any menu button click.")] public Entry buttonClick = new Entry();
    [Tooltip("Pause menu opens.")] public Entry pauseOpen = new Entry();
    [Tooltip("Short blip while dialogue text types out.")] public Entry dialogueBlip = new Entry();
    [Tooltip("Advance to the next dialogue line.")] public Entry dialogueNext = new Entry();

    /// <summary>Returns the slot for a sound, or null if the enum value has no slot.</summary>
    public Entry Get(Sound sound)
    {
        switch (sound)
        {
            case Sound.BatSqueak: return batSqueak;
            case Sound.BatWings: return batWings;
            case Sound.BatSwing: return batSwing;
            case Sound.FloatDenied: return floatDenied;
            case Sound.DogBark: return dogBark;
            case Sound.BarkFuseTick: return barkFuseTick;
            case Sound.BarkExplode: return barkExplode;
            case Sound.BlockBreak: return blockBreak;
            case Sound.DuckDown: return duckDown;
            case Sound.DuckUp: return duckUp;
            case Sound.ActionDenied: return actionDenied;
            case Sound.PlayerHurt: return playerHurt;
            case Sound.PlayerDeath: return playerDeath;
            case Sound.Footstep: return footstep;
            case Sound.Respawn: return respawn;
            case Sound.Checkpoint: return checkpoint;
            case Sound.BellCollect: return bellCollect;
            case Sound.BatteryPickup: return batteryPickup;
            case Sound.SinkGurgle: return sinkGurgle;
            case Sound.GateOpen: return gateOpen;
            case Sound.Win: return win;
            case Sound.CopTalk: return copTalk;
            case Sound.CopAttack: return copAttack;
            case Sound.CopHurt: return copHurt;
            case Sound.CopDeath: return copDeath;
            case Sound.WitchGrumble: return witchGrumble;
            case Sound.WitchAttack: return witchAttack;
            case Sound.WitchHurt: return witchHurt;
            case Sound.WitchDeath: return witchDeath;
            case Sound.ButtonClick: return buttonClick;
            case Sound.PauseOpen: return pauseOpen;
            case Sound.DialogueBlip: return dialogueBlip;
            case Sound.DialogueNext: return dialogueNext;
            default: return null;
        }
    }
}
