using System;
using System.Collections.Generic;

namespace CookingGame
{
    /// <summary>Independent serving windows share inventory, player scores and one customer-loss budget.</summary>
    public sealed partial class KitchenRound
    {
        private sealed class ServiceLane
        {
            public string SubmissionId;
            public KitchenOrder Order;
            public readonly List<KitchenCustomer> Customers = new List<KitchenCustomer>();
            public readonly List<double> Arrivals = new List<double>();
            public double Deadline;
            public double Activation;
        }

        private readonly ServiceLane primaryService = new ServiceLane();
        private ServiceLane secondaryService;
        private ServiceLane selectedService;
        private ServiceLane Service => selectedService ?? primaryService;
        private int lostCustomers, lostCustomerLimit;
        private bool teamFailed;
        private float servicePatienceMultiplier = 1f;
        private float OrderPatience => serviceConfig.Patience * servicePatienceMultiplier;

        /// <summary>Adds a second independently timed queue. Existing single-window rounds keep their behaviour.</summary>
        public void ConfigureSecondService(string targetId, int sharedLostCustomerLimit, float patienceMultiplier = 1f)
        {
            if (secondaryService != null) throw new InvalidOperationException("Second service already configured.");
            if (string.IsNullOrWhiteSpace(targetId) || targetId == primaryService.SubmissionId
                || dispensers.ContainsKey(targetId) || targetId.StartsWith("item-", StringComparison.Ordinal)
                || targetId.StartsWith("plate-", StringComparison.Ordinal))
                throw new ArgumentException("Second service needs a unique non-item target ID.");
            if (sharedLostCustomerLimit < 1) throw new ArgumentOutOfRangeException(nameof(sharedLostCustomerLimit));
            if (float.IsNaN(patienceMultiplier) || float.IsInfinity(patienceMultiplier) || patienceMultiplier <= 0f)
                throw new ArgumentOutOfRangeException(nameof(patienceMultiplier));
            secondaryService = new ServiceLane { SubmissionId = targetId };
            lostCustomerLimit = sharedLostCustomerLimit;
            servicePatienceMultiplier = patienceMultiplier;
            // Rebuild the original first order with the same patience as the new window.
            if (primaryService.Order != null)
            {
                var order = primaryService.Order;
                primaryService.Order = new KitchenOrder(order.OrderId, order.Recipe, order.CustomerId, OrderPatience, OrderPatience);
                primaryService.Deadline = clock + OrderPatience;
            }
            if (recipes != null)
            {
                secondaryService.Customers.Add(new KitchenCustomer("customer-" + (++nextCustomerId), 0, true));
                for (int i = 1; i < 5; i++) secondaryService.Arrivals.Add(clock + i * (double)serviceConfig.InitialArrivalInterval);
                TryActivateAllOrders();
            }
            PublishSnapshot();
        }

        private ServiceLane LaneForTarget(string id) => secondaryService != null && id == secondaryService.SubmissionId
            ? secondaryService : primaryService;

        private ServiceLane LaneForCustomer(string id) => secondaryService != null && secondaryService.Customers.Exists(c => c.CustomerId == id)
            ? secondaryService : primaryService;

        private void TryActivateAllOrders()
        {
            var previous = selectedService;
            try
            {
                selectedService = primaryService;
                TryActivateOrder();
                if (secondaryService != null) { selectedService = secondaryService; TryActivateOrder(); }
            }
            finally { selectedService = previous; }
        }

        private double NextServiceEvent()
        {
            double next = double.PositiveInfinity;
            for (int i = 0; i < (secondaryService == null ? 1 : 2); i++)
            {
                var lane = i == 0 ? primaryService : secondaryService;
                if (lane.Order != null) next = Math.Min(next, lane.Deadline);
                foreach (double arrival in lane.Arrivals) next = Math.Min(next, arrival);
                if (lane.Order == null && lane.Customers.Exists(c => c.QueuePosition == 0 && c.Arrived))
                    next = Math.Min(next, Math.Max(clock, lane.Activation));
            }
            return next;
        }

        private void ProcessServiceEvents(List<KitchenOutcome> outcomes)
        {
            var previous = selectedService;
            try
            {
                for (int lane = 0; lane < (secondaryService == null ? 1 : 2); lane++)
                {
                    selectedService = lane == 0 ? primaryService : secondaryService;
                    if (activeOrder != null && orderDeadline <= clock)
                    {
                        string id = activeOrder.OrderId;
                        FinishOrder(false, -1);
                        AddOrderOutcomes(outcomes, false, id, OrderFailureReason.Expiration);
                        if (phase == RoundPhase.Results) return;
                    }
                    for (int i = arrivalTimes.Count - 1; i >= 0; i--)
                    {
                        if (arrivalTimes[i] > clock) continue;
                        arrivalTimes.RemoveAt(i);
                        int position = customers.FindAll(c => !c.IsDeparting).Count;
                        customers.Add(new KitchenCustomer("customer-" + (++nextCustomerId), position, false));
                    }
                    TryActivateOrder();
                }
            }
            finally { selectedService = previous; }
        }

        private void RefreshAllPatience()
        {
            var previous = selectedService;
            try
            {
                selectedService = primaryService;
                RefreshPatience();
                if (secondaryService != null) { selectedService = secondaryService; RefreshPatience(); }
            }
            finally { selectedService = previous; }
        }

        private void EndServiceRound(List<KitchenOutcome> outcomes, bool failed)
        {
            phase = RoundPhase.Results;
            teamFailed = failed;
            primaryService.Order = null;
            primaryService.Arrivals.Clear();
            if (secondaryService != null) { secondaryService.Order = null; secondaryService.Arrivals.Clear(); }
            if (penaltyActive)
            {
                penaltyActive = false;
                outcomes.Add(new KitchenOutcome(++nextOutcomeSequence, KitchenOutcomeKind.PenaltyRestored, null));
            }
            outcomes.Add(new KitchenOutcome(++nextOutcomeSequence, KitchenOutcomeKind.RoundEnded, null));
        }
    }
}
