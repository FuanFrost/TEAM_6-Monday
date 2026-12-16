using System.Collections;
using UnityEngine;

/// <summary>
/// Trigger floor that kills the player and clears fallen blocks.
/// Why: with a PlayerRespawn on the player, falling sends Ted back to the last checkpoint; without
/// one the old end panel path still runs. Blocks that fall in are hidden (not destroyed) so
/// SegmentReset can restore them. Where to edit: the KillArea object in MainGame.
/// </summary>
public class KillArea : MonoBehaviour
{
    [Header("Settings")]
    /// <summary>Fallback end panel for players without a respawn component.</summary>
    [Tooltip("Fallback end panel; players with PlayerRespawn return to a checkpoint instead.")]
    public GameObject objectToActivate;
    /// <summary>Tag used to identify the player collider.</summary>
    [Tooltip("Tag of the player collider.")]
    public string playerTag = "Player";
    /// <summary>Tag of fallen blocks hidden so segment resets can restore them.</summary>
    [Tooltip("Tag of resettable blocks that should be hidden on contact.")]
    public string objTag = "Block";

    [Tooltip("Real seconds between the player disappearing and the end panel showing.")]
    [SerializeField] private float deathPanelDelay = 0.6f;

    private bool playerDying;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check tag if one is specified
        if (other.CompareTag(playerTag))
        {
            // New path: the player respawns at the last checkpoint (pits are always lethal).
            PlayerRespawn respawn = other.GetComponentInParent<PlayerRespawn>();
            if (respawn != null)
            {
                respawn.Hit(true);
            }
            else if (!playerDying)
            {
                // Fallback for scenes without PlayerRespawn: the old end-of-run path.
                playerDying = true;
                StartCoroutine(KillPlayer(other.gameObject));
            }
        }
        if (other.CompareTag(objTag))
        {
            // Hidden instead of destroyed so a SegmentReset can bring the block back after a respawn.
            other.gameObject.SetActive(false);
        }
    }

    private IEnumerator KillPlayer(GameObject player)
    {
        // Make the player vanish at once so the death reads, then show the panel
        PlayerControls controls = player.GetComponent<PlayerControls>();
        if (controls != null) controls.enabled = false;

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;

        foreach (SpriteRenderer sprite in player.GetComponentsInChildren<SpriteRenderer>())
        {
            sprite.enabled = false;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlayPlayerDeath();

        yield return new WaitForSecondsRealtime(deathPanelDelay);

        // 1. Activate the target object
        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);
        }

        // 2. Destroy Player
        Destroy(player);
        // 3. Freeze time
        Time.timeScale = 0f;
    }

}
