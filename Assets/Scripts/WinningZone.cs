using System.Collections;
using UnityEngine;

public class WinningZone : MonoBehaviour
{
    [Header("Settings")]
    public GameObject objectToActivate;
    public string requiredTag = "Player";

    [Tooltip("Real seconds before the end panel shows, so the win does not cut the action.")]
    [SerializeField] private float winPanelDelay = 0.3f;

    private bool fired;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Check tag if one is specified
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag))
        {
            return;
        }

        if (fired) return;
        fired = true;
        StartCoroutine(ShowWin());
    }

    private IEnumerator ShowWin()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayWin();

        yield return new WaitForSecondsRealtime(winPanelDelay);

        // 1. Activate the target object
        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);
        }

        // 2. Freeze time
        Time.timeScale = 0f;
    }

}
