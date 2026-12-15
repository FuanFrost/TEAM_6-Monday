using UnityEngine;

public class KillArea : MonoBehaviour
{
    [Header("Settings")]
    public GameObject objectToActivate;
    public string playerTag = "Player";
    public string objTag = "Block";


    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check tag if one is specified
        if (other.CompareTag(playerTag))
        {
            // 1. Activate the target object
            if (objectToActivate != null)
            {
                objectToActivate.SetActive(true);
            }

            // 2. Destroy Player 
            Destroy(other.gameObject);
            // 3. Freeze time
            Time.timeScale = 0f;

        }
        if (other.CompareTag(objTag))
        {
            Destroy(other.gameObject);
        }
    }

}
