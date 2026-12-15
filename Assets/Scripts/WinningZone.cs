using UnityEngine;

public class WinningZone : MonoBehaviour
{
    [Header("Settings")]
    public GameObject objectToActivate;
    public string requiredTag = "Player";

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check tag if one is specified
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
        {
            return;
        }

        // 1. Activate the target object
        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);
        }

        // 2. Freeze time
        Time.timeScale = 0f;
    }

}
