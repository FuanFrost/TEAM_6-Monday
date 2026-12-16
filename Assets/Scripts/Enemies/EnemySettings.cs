using UnityEngine;

/// <summary>
/// All the tunable numbers, sounds and taunt lines of one kind of enemy (Copper Cop, Copper Copper,
/// Which Witch). One asset per kind, shared by every enemy of that kind.
///
/// Why: the team tunes difficulty by dragging values in the Inspector, never by editing code or prefabs.
/// Where to edit: Assets/Settings/Enemies/CopperCop.asset, CopperCopper.asset, WhichWitch.asset.
/// Create a new one with Create > Platformer > Enemy Settings. Used by <see cref="Enemy"/>.
/// </summary>
[CreateAssetMenu(menuName = "Platformer/Enemy Settings", fileName = "EnemySettings")]
public class EnemySettings : ScriptableObject
{
    [Header("Movement")]
    [Tooltip("Patrol speed in units per second. Cop 5, Copper Copper 3, Witch 3.")]
    [Min(0f)] public float patrolSpeed = 5f;

    [Tooltip("Floating enemies (the witch) bob up and down by this many units. 0 = walks on the ground without bobbing.")]
    [Min(0f)] public float bobAmplitude = 0f;

    [Tooltip("How many bob cycles per second for floating enemies.")]
    [Min(0f)] public float bobFrequency = 0.5f;

    [Tooltip("Turn on if the sprite artwork faces left. The enemy flips the sprite to face where it walks or aims.")]
    public bool spriteFacesLeft = false;

    [Header("Detection")]
    [Tooltip("The enemy notices Ted when he is within this many units sideways. Cop 18, witch 22.")]
    [Min(0f)] public float detectRangeX = 18f;

    [Tooltip("The enemy notices Ted when he is within this many units vertically. 0 = any height (witch).")]
    [Min(0f)] public float detectRangeY = 6f;

    [Header("Attack")]
    [Tooltip("Seconds between the warning flash starting and the attack. Always telegraph: this is what makes hits fair. Cop 0.6, witch 0.8.")]
    [Min(0.05f)] public float telegraphTime = 0.6f;

    [Tooltip("Sprite tint shown while the enemy warns Ted (red for cops, purple for the witch).")]
    public Color telegraphColor = new Color(1f, 0.25f, 0.25f, 1f);

    [Tooltip("Seconds the enemy rests after an attack before it can warn again. Cop 1.8, Copper Copper 1.6, witch 2.5 (S2 3.0, S4 2.0).")]
    [Min(0.1f)] public float attackCooldown = 1.8f;

    [Tooltip("Speed of the thrown cuffs or hex in units per second. Cop 14, witch 10.")]
    [Min(0.1f)] public float projectileSpeed = 14f;

    [Tooltip("How long a projectile lives before it disappears, in seconds.")]
    [Min(0.1f)] public float projectileLifetime = 3f;

    [Tooltip("Height of the projectile above the enemy's origin. Cop: 3.2 (standing head height, a ducked Ted passes under). Witch: 0.")]
    public float projectileHeight = 3.2f;

    [Tooltip("ON: the projectile flies toward where Ted was when the warning started (witch). OFF: it flies straight ahead at head height toward Ted's side (cop).")]
    public bool aimAtPlayer = false;

    [Header("Bark")]
    [Tooltip("ON: the bark blast cannot defeat this enemy (Copper Copper). It is only knocked back.")]
    public bool barkProof = false;

    [Tooltip("Distance an enemy is pushed away when a bark-proof enemy is caught in the blast.")]
    [Min(0f)] public float knockbackDistance = 2f;

    [Tooltip("Seconds a defeated enemy spins and falls before it disappears.")]
    [Min(0.1f)] public float defeatedFallTime = 1.5f;

    [Header("Sounds (slots in the SoundLibrary asset)")]
    [Tooltip("Played when the warning starts. Cop: CopTalk, witch: WitchGrumble.")]
    public Sound talkSound = Sound.CopTalk;

    [Tooltip("Played when the projectile is thrown. Cop: CopAttack, witch: WitchAttack.")]
    public Sound attackSound = Sound.CopAttack;

    [Tooltip("Played when the enemy is hit by a bark. Cop: CopHurt, witch: WitchHurt.")]
    public Sound hurtSound = Sound.CopHurt;

    [Tooltip("Played when the enemy is defeated. Cop: CopDeath, witch: WitchDeath (slots may be empty, then it is silent).")]
    public Sound deathSound = Sound.CopDeath;

    [Header("Taunts (world-space text above the enemy)")]
    [Tooltip("Random lines said when the warning starts. Leave empty for a silent enemy.")]
    public string[] taunts;

    [Tooltip("Line shown when a bark-proof enemy shrugs off a bark.")]
    public string barkProofLine = "Bark-proof, pal!";

    [Tooltip("Chance (0 to 1) that a warning also shows a taunt.")]
    [Range(0f, 1f)] public float tauntChance = 0.5f;

    [Tooltip("Minimum seconds between two taunts.")]
    [Min(0f)] public float tauntInterval = 4f;

    [Tooltip("Seconds a taunt stays on screen.")]
    [Min(0.1f)] public float tauntDuration = 1.5f;
}
