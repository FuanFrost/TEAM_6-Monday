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
    [Tooltip("Turn on for pits and the bottom of the level: plays the fell-into-the-void sound.")]
    [SerializeField] private bool playFallSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player player = collision.gameObject.GetComponent<Player>();

        if (player == null)
            return;

        if (playFallSound && triggerType == TriggerType.DamagePlayer)
            Sfx.Play(Sound.FallOut);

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
