using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CookingGame.Editor
{
    /// <summary>Deterministic regression coverage for two serving windows and their shared loss condition.</summary>
    public static class CompetitiveServiceValidation
    {
        [MenuItem("Tools/Kitchen/Validate Competitive Service")]
        public static void Validate()
        {
            var round = NewRound();
            Check(round.Snapshot.ActiveOrder != null && round.Snapshot.SecondaryActiveOrder != null, "Both windows have orders");
            Check(round.Snapshot.ActiveOrder.CustomerId != round.Snapshot.SecondaryActiveOrder.CustomerId, "Customer IDs are unique across windows");
            var rightOrder = round.Snapshot.ActiveOrder;
            Serve(round, 1, 1);
            Check(round.Snapshot.ScoreFor(1).CompletedOrders == 1 && round.Snapshot.ScoreFor(0).CompletedOrders == 0, "Delivery credits the delivering cook");
            Check(round.Snapshot.WorldItems.Any(w => w.Item is PlateItem && w.X == 2), "Second cook's plate returns to the nearest free home counter");
            Check(round.Snapshot.ActiveOrder.OrderId == rightOrder.OrderId && round.Snapshot.SecondaryActiveOrder == null, "Serving left preserves right order");
            Serve(round, 0, 0);
            Check(round.Snapshot.ScoreFor(0).CompletedOrders == 1 && round.Snapshot.LostCustomers == 0, "Serving both windows keeps shared budget");
            round = NewRound(limit: 2);
            var frozen = round.Snapshot;
            round.Pause();
            Check(!round.Tick(50) && round.Snapshot.LostCustomers == 0, "Pause freezes both queues");
            round.Resume();
            round.Tick(10);
            Check(round.Snapshot.LostCustomers == 2 && round.Snapshot.TeamFailed && round.Snapshot.Phase == RoundPhase.Results, "Simultaneous expirations cause shared defeat at limit");
            Check(round.Snapshot.ActiveOrder == null && round.Snapshot.SecondaryActiveOrder == null && !round.Snapshot.PenaltyActive, "Defeat cancels both orders and restores penalty");
            Check(round.Snapshot.Outcomes.Count(o => o.Kind == KitchenOutcomeKind.RoundEnded) == 1, "Results event is emitted once");
            Check(frozen.LostCustomers == 0 && frozen.ActiveOrder != null, "Earlier snapshots stay immutable");
            Check(!round.Interact("a") && !round.Tick(100), "Defeat blocks further play");
            round = NewRound(limit: 2);
            round.ConfigureStations(new[] { new StationConfig("oven", "a", "c", 50) });
            Check(round.Interact("a") && round.Interact("oven"), "Start cooking before a shared defeat");
            round.Tick(20);
            Check(round.Snapshot.TeamFailed && Math.Abs(round.Snapshot.Stations[0].Progress - .2f) < .0001f,
                "Cooking stops at the shared-defeat deadline inside a large tick");
            round = NewRound(limit: 1, duration: 10);
            round.Tick(10);
            Check(!round.Snapshot.TeamFailed && round.Snapshot.LostCustomers == 0, "Round deadline wins ties over both patience deadlines");
            round = NewRound(limit: 1);
            Check(round.Interact("plate-1"), "Pick up empty plate");
            Check(round.Interact("left"), "Submit wrong plate to left window");
            Check(round.Snapshot.TeamFailed && PlateCount(round.Snapshot) == 2, "Incorrect service counts one lost customer and still respawns plate");
            var large = NewRound();
            var small = NewRound();
            large.Tick(11);
            for (int i = 0; i < 44; i++) small.Tick(.25f);
            Check(large.Snapshot.LostCustomers == small.Snapshot.LostCustomers
                && large.Snapshot.Customers.Count == small.Snapshot.Customers.Count
                && large.Snapshot.SecondaryCustomers.Count == small.Snapshot.SecondaryCustomers.Count,
                "Large and small ticks agree across both queues");
            round = NewRound();
            round.Tick(1);
            foreach (var c in round.Snapshot.SecondaryCustomers.Where(c => !c.Arrived).ToArray()) round.CustomerArrived(c.CustomerId);
            Check(round.Snapshot.Customers[0].CustomerId != round.Snapshot.SecondaryCustomers[0].CustomerId, "Arrival routing keeps queues isolated");
            Check(PlateCount(round.Snapshot) == 2, "Both plates remain in play");
            Debug.Log("Competitive service validation passed: independent orders, player scoring, dual expiry, shared defeat, pause, deadline ties, wrong delivery, plate invariant and tick equivalence.");
        }

        private static KitchenRound NewRound(int limit = 5, float duration = 100)
        {
            var round = new KitchenRound(new Dictionary<string, string> { { "a", "a" }, { "b", "b" }, { "c", "c" } },
                sandwich: new SandwichRecipeConfig(new[] { "a", "b", "c" }), seed: 11, submissionTargetId: "right",
                service: new CustomerServiceConfig(patience: 10, advanceDelay: .1f, replacementDelay: .2f, initialArrivalInterval: .25f),
                rules: new RoundRules(duration, 0));
            round.ConfigureCarry(true, new[] { (0f, 0f), (2f, 0f) }, null);
            round.ConfigureCoop(2, 0);
            round.ConfigureSecondService("left", limit);
            return round;
        }

        private static void Serve(KitchenRound round, int player, int lane)
        {
            var recipe = round.Snapshot.OrderAt(lane).Recipe.ToArray();
            string plate = round.Snapshot.WorldItems.First(w => w.Item is PlateItem && w.X == (player == 1 ? 2 : 0)).Item.InstanceId;
            Check(round.Interact(plate, player), "Take plate");
            foreach (string id in recipe) Check(round.Interact(id, player), "Fill tray");
            Check(round.Interact(lane == 1 ? "left" : "right", player), "Serve selected window");
        }

        private static int PlateCount(KitchenSnapshot snapshot) => snapshot.WorldItems.Count(w => w.Item is PlateItem)
            + (snapshot.HeldItem is PlateItem ? 1 : 0) + (snapshot.HeldItem2 is PlateItem ? 1 : 0);

        private static void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException("Competitive service: " + message);
        }
    }
}
