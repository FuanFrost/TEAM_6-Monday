using System.Collections;
using UnityEngine;

public class KillArea : MonoBehaviour
{
    [Header("Settings")]
    public GameObject objectToActivate;
    public string playerTag = "Player";
    public string objTag = "Block";

    [Tooltip("Real seconds between the player disappearing and the end panel showing.")]
    [SerializeField] private float deathPanelDelay = 0.6f;

    private bool playerDying;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check tag if one is specified
        if (other.CompareTag(playerTag) && !playerDying)
        {
            playerDying = true;
            StartCoroutine(KillPlayer(other.gameObject));
        }
        if (other.CompareTag(objTag))
        {
            Destroy(other.gameObject);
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
