namespace CookingGame
{
    public enum KitchenOutcomeKind { OrderCompleted, OrderFailed, PlateRespawned, PenaltyActivated, PenaltyRestored, RoundEnded }
    public enum OrderFailureReason { None, IncorrectDelivery, Expiration }

    /// <summary>Committed result; the sequence lets presentation consume each outcome only once.</summary>
    public sealed class KitchenOutcome
    {
        public long Sequence { get; }
        public KitchenOutcomeKind Kind { get; }
        public string OrderId { get; }
        public OrderFailureReason FailureReason { get; }

        internal KitchenOutcome(long sequence, KitchenOutcomeKind kind, string orderId, OrderFailureReason reason = OrderFailureReason.None)
        {
            Sequence = sequence;
            Kind = kind;
            OrderId = orderId;
            FailureReason = reason;
        }
    }
}
