using UnityEngine;

namespace CookingGame
{
    [CreateAssetMenu(menuName = "Cooking Game/Customer Service Settings")]
    public sealed class CustomerServiceSettings : ScriptableObject
    {
        [Min(0.1f)] public float patience = 60f;
        [Min(0f)] public float advanceDelay = 1f;
        [Min(0f)] public float replacementDelay = 2f;
        [Tooltip("Seconds between the four initial arrivals. The round starts with one customer and gradually fills the remaining positions.")]
        [Min(0.1f)] public float initialArrivalInterval = 2f;
        [Range(0f, 1f)] public float neutralThreshold = 0.6f;
        [Range(0f, 1f)] public float angryThreshold = 0.25f;
        // Legacy fallback for hosts without Round Settings. New authoring lives on KitchenRoundSettings.
        [HideInInspector, Min(1)] public int baseReward = 100;
        [HideInInspector, Min(1)] public int maximumMultiplier = 4;

        public CustomerServiceConfig Build() => new CustomerServiceConfig(patience, advanceDelay, replacementDelay,
            neutralThreshold, angryThreshold, baseReward, maximumMultiplier, initialArrivalInterval);
    }
}
