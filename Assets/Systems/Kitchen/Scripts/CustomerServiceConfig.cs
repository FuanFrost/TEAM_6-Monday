using System;

namespace CookingGame
{
    public enum CustomerMood { Happy, Neutral, Angry }

    /// <summary>Explicit placeholder tuning, not verified Overcooked scoring rules.</summary>
    public sealed class CustomerServiceConfig
    {
        public float Patience { get; }
        public float AdvanceDelay { get; }
        public float ReplacementDelay { get; }
        public float InitialArrivalInterval { get; }
        public float NeutralThreshold { get; }
        public float AngryThreshold { get; }
        public int BaseReward { get; }
        public int MaximumMultiplier { get; }

        public CustomerServiceConfig(float patience = 60f, float advanceDelay = 1f, float replacementDelay = 2f,
            float neutralThreshold = 0.6f, float angryThreshold = 0.25f, int baseReward = 100, int maximumMultiplier = 4, float initialArrivalInterval = 2f)
        {
            if (!Finite(patience) || patience <= 0 || !Finite(advanceDelay) || advanceDelay < 0
                || !Finite(replacementDelay) || replacementDelay < 0 || !Finite(neutralThreshold) || !Finite(angryThreshold)
                || angryThreshold < 0 || angryThreshold >= neutralThreshold || neutralThreshold > 1
                || baseReward <= 0 || maximumMultiplier < 1 || !Finite(initialArrivalInterval) || initialArrivalInterval <= 0f)
                throw new ArgumentException("Invalid service tuning: positive patience/reward/initial arrival interval, nonnegative delays and 0 <= angry < neutral <= 1 are required.");
            Patience = patience;
            AdvanceDelay = advanceDelay;
            ReplacementDelay = replacementDelay;
            InitialArrivalInterval = initialArrivalInterval;
            NeutralThreshold = neutralThreshold;
            AngryThreshold = angryThreshold;
            BaseReward = baseReward;
            MaximumMultiplier = maximumMultiplier;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public sealed class KitchenCustomer
    {
        public string CustomerId { get; }
        public int QueuePosition { get; }
        public bool Arrived { get; }
        public bool IsDeparting => QueuePosition < 0;
        public CustomerMood Mood { get; }
        public OrderFailureReason DepartureReason { get; }

        internal KitchenCustomer(string customerId, int queuePosition, bool arrived, CustomerMood mood = CustomerMood.Happy,
            OrderFailureReason departureReason = OrderFailureReason.None)
        {
            CustomerId = customerId;
            QueuePosition = queuePosition;
            Arrived = arrived;
            Mood = mood;
            DepartureReason = departureReason;
        }
    }
}
