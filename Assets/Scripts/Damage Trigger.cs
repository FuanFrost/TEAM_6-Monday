using UnityEngine;

public class DamageTrigger : MonoBehaviour
{
    private enum TriggerType
    {
        DamagePlayer,
        ReachGoal
    }

    [SerializeField] private TriggerType triggerType = TriggerType.DamagePlayer;
    [SerializeField] private bool disableAfterTrigger;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.gameObject.GetComponent<Player>();

        if (player == null)
            return;

        if (GameFlow.Instance == null)
        {
            if (triggerType == TriggerType.DamagePlayer)
                player.Knockback();

            return;
        }

        if (triggerType == TriggerType.DamagePlayer)
            GameFlow.Instance.HandlePlayerDamaged(player);
        else
            GameFlow.Instance.HandlePlayerReachedGoal(player);

        if (disableAfterTrigger)
            gameObject.SetActive(false);

    }
}
