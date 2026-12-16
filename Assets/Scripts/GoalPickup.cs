using UnityEngine;

public class GoalPickup : MonoBehaviour
{
    [SerializeField] private bool disableAfterTrigger = true;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.GetComponent<Player>();

        if (player == null)
            return;

        if (GameFlow.Instance != null)
            GameFlow.Instance.HandlePlayerReachedGoal(player);

        if (disableAfterTrigger)
            gameObject.SetActive(false);
    }
}
