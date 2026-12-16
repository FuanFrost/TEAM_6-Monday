using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tuning for the alien that follows the players and asks them questions.
/// All numbers are in seconds or world units unless noted.
/// </summary>
[CreateAssetMenu(menuName = "Zero IQ/Alien Settings", fileName = "AlienSettings")]
public class AlienSettings : ScriptableObject
{
    [Header("Timing")]
    [Tooltip("Seconds after the match starts before the alien first appears.")]
    [Min(0f)] public float startDelay = 8f;

    [Tooltip("The alien repeats the player's moves this many seconds late when it appears.")]
    [Min(0.1f)] public float followDelay = 3f;

    [Tooltip("The delay shrinks until it reaches this value, so the alien slowly catches up.")]
    [Min(0.1f)] public float minFollowDelay = 1.2f;

    [Tooltip("How many seconds of delay the alien gains back each second.")]
    [Min(0f)] public float catchUpPerSecond = 0.1f;

    [Tooltip("Seconds the alien stays away after a question is answered.")]
    [Min(0f)] public float cooldownAfterQuestion = 6f;

    [Tooltip("Seconds of blinking warning before the alien starts chasing again.")]
    [Min(0.1f)] public float reappearDuration = 1.2f;

    [Header("Contact")]
    [Tooltip("Distance at which the alien counts as touching a player.")]
    [Min(0.1f)] public float contactRadius = 0.9f;

    [Header("Penalty")]
    [Tooltip("Points removed per point of the chosen answer's score. A 0 answer removes nothing.")]
    [Min(0)] public int pointsLostPerScoreUnit = 1;
    public bool allowNegativeScore = false;

    [Header("Telepathy attack")]
    public bool telepathyEnabled = true;
    [Tooltip("Seconds of chasing between telepathy attacks.")]
    [Min(1f)] public float telepathyInterval = 14f;
    [Tooltip("Seconds the alien charges up before firing, as a warning.")]
    [Min(0.1f)] public float telepathyWindup = 1f;
    [Min(1f)] public float projectileSpeed = 9f;
    [Min(0.5f)] public float projectileLifetime = 3f;
    [Min(0.1f)] public float projectileHitRadius = 0.6f;

    [Header("Look")]
    public Color bodyColor = Color.white;
    public Color warningColor = new Color(1f, 0.35f, 0.9f, 1f);
    [Min(1f)] public float blinkSpeed = 14f;

    [Header("Questions the alien asks")]
    public List<QuestionsManager> questions = new List<QuestionsManager>();
}
