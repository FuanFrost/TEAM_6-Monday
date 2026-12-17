using UnityEngine;

namespace CookingGame
{
    /// <summary>Tuning for how players carry plates and ingredients.</summary>
    [CreateAssetMenu(menuName = "Cookery/Carry Settings", fileName = "CarrySettings")]
    public sealed class CarrySettings : ScriptableObject
    {
        [Tooltip("A carried plate collects ingredients straight from crates, like a tray.")]
        public bool heldPlateCollects = true;
        [Tooltip("When counters exist, plates may only be put down on a counter.")]
        public bool allowPlateOnFloor = false;
        [Tooltip("How far from the player a free counter can be to accept a plate, in world units.")]
        [Min(0.5f)] public float counterReach = 1.9f;
    }
}
