using System;
using UnityEngine;

/// <summary>
/// Telepathy bolt fired by the alien. It flies straight to where the target was when
/// it was fired, so a moving player can dodge it. Touching a player asks the alien's question.
/// </summary>
public class AlienTelepathyProjectile : MonoBehaviour
{
    [SerializeField, Min(0f)] private float pulseSpeed = 12f;
    [SerializeField, Min(0f)] private float pulseAmount = 0.2f;

    private Vector2 direction;
    private float speed;
    private float timeLeft;
    private float hitRadius;
    private Player[] players;
    private Action<Player> onHit;
    private Vector3 baseScale;

    public void Launch(Vector2 target, float projectileSpeed, float lifetime, float radius, Player[] candidates, Action<Player> hitCallback)
    {
        Vector2 toTarget = target - (Vector2)transform.position;
        direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;
        speed = projectileSpeed;
        timeLeft = lifetime;
        hitRadius = radius;
        players = candidates;
        onHit = hitCallback;
        baseScale = transform.localScale;
    }

    private void Update()
    {
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount);

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (players == null)
            return;

        foreach (Player player in players)
        {
            if (player == null)
                continue;

            if (Vector2.Distance(player.transform.position, transform.position) <= hitRadius)
            {
                Action<Player> callback = onHit;
                Destroy(gameObject);
                callback?.Invoke(player);
                return;
            }
        }
    }
}
