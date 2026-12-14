using UnityEngine;

/// <summary>
/// One piece of the ship. Touching it collects it. The object needs a trigger collider.
/// Drag the prefab Assets/Prefabs/ShipPart into a level to add more.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ShipPart : MonoBehaviour
{
    [Tooltip("How far the piece floats up and down.")]
    [SerializeField] private float bobHeight = 0.15f;

    [Tooltip("How fast it floats.")]
    [SerializeField] private float bobSpeed = 3f;

    private Vector3 start;
    private bool collected;

    private void Awake() => start = transform.position;

    // A gentle float, so it reads as something to pick up.
    private void Update() => transform.position = start + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Only the player counts, and only once.
        if (collected || !other.TryGetComponent(out PlayerController2D _))
            return;

        collected = true;
        gameObject.SetActive(false);
        Sfx.Play(Sound.Collect);

        ShipPartGoal goal = FindFirstObjectByType<ShipPartGoal>();
        if (goal != null)
            goal.Collect();
    }
}
