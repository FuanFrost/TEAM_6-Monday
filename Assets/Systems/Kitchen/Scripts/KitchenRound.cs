using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookingGame
{
    // Preparation is separate from ingredient identity.
    public enum IngredientPreparation { Raw, PanCooked }

    /// <summary>Shared identity for anything the player can hold or place: ingredients or the single plate.</summary>
    public interface IItem
    {
        string InstanceId { get; }
    }

    /// <summary>One ingredient instance. Two apples share an IngredientId but have different InstanceIds.</summary>
    public sealed class IngredientItem : IItem
    {
        public string InstanceId { get; }
        public string IngredientId { get; }
        public IngredientPreparation Preparation { get; }

        internal IngredientItem(string instanceId, string ingredientId)
        {
            InstanceId = instanceId;
            IngredientId = ingredientId;
            Preparation = IngredientPreparation.Raw;
        }
    }

    public abstract class PlateContents { }
    public sealed class EmptyPlateContents : PlateContents { }

    /// <summary>Ordered collection of raw or pan-cooked ingredients deposited onto a plate.</summary>
    public sealed class AssemblyPlateContents : PlateContents
    {
        public ReadOnlyCollection<IngredientItem> Ingredients { get; }
        internal AssemblyPlateContents(List<IngredientItem> ingredients)
        {
            if (ingredients == null) throw new ArgumentNullException(nameof(ingredients));
            Ingredients = new List<IngredientItem>(ingredients).AsReadOnly();
        }
    }

    /// <summary>The level's single portable plate, empty or filled.</summary>
    public sealed class PlateItem : IItem
    {
        public string InstanceId { get; }
        public PlateContents Contents { get; }

        internal PlateItem(string instanceId, PlateContents contents = null)
        {
            InstanceId = instanceId;
            Contents = contents ?? new EmptyPlateContents();
        }

        internal static PlateItem CreateWithAssembly(string instanceId, List<IngredientItem> ingredients)
        {
            return new PlateItem(instanceId, new AssemblyPlateContents(ingredients));
        }
    }

    /// <summary>An existing item at a fixed world position. Dropping does not create another item instance.</summary>
    public sealed class WorldItem
    {
        public IItem Item { get; }
        public float X { get; }
        public float Y { get; }

        internal WorldItem(IItem item, float x, float y)
        {
            Item = item;
            X = x;
            Y = y;
        }
    }

    /// <summary>Everything the scoreboard needs about one player. Cooks compete on these in two-player rounds.</summary>
    public readonly struct PlayerScore
    {
        public long Score { get; }
        public int Streak { get; }
        public int BestStreak { get; }
        public int Multiplier { get; }
        public int CompletedOrders { get; }
        public int FailedOrders { get; }
        public long LastReward { get; }

        public PlayerScore(long score, int streak, int bestStreak, int multiplier, int completedOrders, int failedOrders, long lastReward)
        {
            Score = score; Streak = streak; BestStreak = bestStreak; Multiplier = multiplier;
            CompletedOrders = completedOrders; FailedOrders = failedOrders; LastReward = lastReward;
        }
    }

    /// <summary>Read-only item state for presentation. Later commands do not modify earlier snapshots.</summary>
    public sealed class KitchenSnapshot
    {
        public IItem HeldItem { get; }
        /// <summary>What Player 2 holds (always null outside two-player mode).</summary>
        public IItem HeldItem2 { get; internal set; }
        /// <summary>Held item of player 0 or 1.</summary>
        public IItem HeldItemFor(int player) => player == 1 ? HeldItem2 : HeldItem;
        public ReadOnlyCollection<WorldItem> WorldItems { get; }
        public KitchenOrder ActiveOrder { get; }
        public ReadOnlyCollection<KitchenOutcome> Outcomes { get; }
        public ReadOnlyCollection<KitchenCustomer> Customers { get; }
        public int PendingArrivals { get; }
        /// <summary>Cooking stations (empty when the scene has none).</summary>
        public ReadOnlyCollection<StationInfo> Stations { get; internal set; } = new List<StationInfo>().AsReadOnly();
        public long Score { get; }
        public int Streak { get; }
        /// <summary>Longest run of correct orders in a row during this round.</summary>
        public int BestStreak { get; }
        public int Multiplier { get; }
        public int CompletedOrders { get; }
        public int FailedOrders { get; }
        public bool PenaltyActive { get; }
        public RoundPhase Phase { get; }
        public float RemainingSeconds { get; }
        public float CountdownSeconds { get; }
        public long LastReward { get; }
        /// <summary>Scoring split by player: [0] is player 1, [1] is player 2. The plain Score/Streak/... above are player 1's.</summary>
        public ReadOnlyCollection<PlayerScore> Players { get; internal set; } = new List<PlayerScore>(new PlayerScore[2]).AsReadOnly();
        public PlayerScore ScoreFor(int player) => Players[player == 1 ? 1 : 0];
        public ReadOnlyCollection<KitchenCustomer> SecondaryCustomers { get; internal set; } = new List<KitchenCustomer>().AsReadOnly();
        public KitchenOrder SecondaryActiveOrder { get; internal set; }
        public int LostCustomers { get; internal set; }
        public int LostCustomerLimit { get; internal set; }
        public bool TeamFailed { get; internal set; }
        public IReadOnlyList<KitchenCustomer> CustomersAt(int lane) => lane == 1 ? SecondaryCustomers : Customers;
        public KitchenOrder OrderAt(int lane) => lane == 1 ? SecondaryActiveOrder : ActiveOrder;

        internal KitchenSnapshot(IItem heldItem, List<WorldItem> worldItems, KitchenOrder activeOrder, List<KitchenOutcome> outcomes,
            List<KitchenCustomer> customers, int pendingArrivals, long score, int streak, int multiplier, int completedOrders, int failedOrders, bool penaltyActive,
            RoundPhase phase, float remainingSeconds, float countdownSeconds, long lastReward, int bestStreak)
        {
            HeldItem = heldItem;
            ActiveOrder = activeOrder;
            Outcomes = new List<KitchenOutcome>(outcomes).AsReadOnly();
            Customers = new List<KitchenCustomer>(customers).AsReadOnly();
            PendingArrivals = pendingArrivals;
            Score = score;
            Streak = streak;
            BestStreak = bestStreak;
            Multiplier = multiplier;
            CompletedOrders = completedOrders;
            FailedOrders = failedOrders;
            PenaltyActive = penaltyActive;
            Phase = phase;
            RemainingSeconds = remainingSeconds;
            CountdownSeconds = countdownSeconds;
            LastReward = lastReward;
            // Copy the collection so a caller can safely keep an earlier snapshot after another command.
            WorldItems = new List<WorldItem>(worldItems).AsReadOnly();
        }
    }

    /// <summary>
    /// Authoritative item ownership. No scene objects, physics or input are needed.
    /// Owns the single gameplay clock, round lifecycle and scoring; stations remain outside this slice.
    /// Covers the single-plate invariant: exactly one plate exists after every command.
    /// </summary>
    public sealed partial class KitchenRound
    {
        private readonly Dictionary<string, string> dispensers;
        private readonly List<WorldItem> worldItems = new List<WorldItem>();
        private readonly IItem[] heldItems = new IItem[2];
        private int actor;
        private int plateTarget = 1;
        private IItem heldItem { get => heldItems[actor]; set => heldItems[actor] = value; }
        private readonly int plateCapacity;
        private int nextItemId;
        private KitchenOrder activeOrder { get => Service.Order; set => Service.Order = value; }
        private string submissionId { get => Service.SubmissionId; set => Service.SubmissionId = value; }
        private readonly float plateSpawnX;
        private readonly float plateSpawnY;
        private int nextPlateId = 1;
        private long nextOutcomeSequence;
        private readonly CustomerServiceConfig serviceConfig;
        private readonly SandwichRecipeGenerator recipes;
        private List<KitchenCustomer> customers => Service.Customers;
        private List<double> arrivalTimes => Service.Arrivals;
        private double clock;
        private double orderDeadline { get => Service.Deadline; set => Service.Deadline = value; }
        private double activationTime { get => Service.Activation; set => Service.Activation = value; }
        private int nextCustomerId;
        private int nextOrderId;
        // Per-player scoring (index 0 = player 1, index 1 = player 2). In one-player rounds only index 0 is used.
        private readonly long[] scores = new long[2];
        private readonly int[] streaks = new int[2];
        private readonly int[] bestStreaks = new int[2];
        private readonly int[] completedOrders = new int[2];
        private readonly int[] failedOrders = new int[2];
        private readonly long[] lastRewards = new long[2];
        private bool penaltyActive;
        private readonly RoundRules rules;
        private RoundPhase phase;
        private RoundPhase phaseBeforePause;
        private double countdownRemaining;
        private long lastReward;
        private int MultiplierFor(int player) => rules.Scoring.Multiplier(streaks[player]);
        public bool IsPlaying => phase == RoundPhase.Playing;
        public KitchenSnapshot Snapshot { get; private set; }
        public event Action<KitchenSnapshot> SnapshotChanged;

        public bool CustomerArrived(string customerId)
        {
            var previous = selectedService;
            selectedService = LaneForCustomer(customerId);
            try { return CustomerArrivedCore(customerId); }
            finally { selectedService = previous; }
        }

        private bool CustomerArrivedCore(string customerId)
        {
            if (!IsPlaying) return false;
            int index = customers.FindIndex(c => c.CustomerId == customerId && !c.IsDeparting && !c.Arrived);
            if (index < 0) return false;
            var customer = customers[index];
            customers[index] = new KitchenCustomer(customer.CustomerId, customer.QueuePosition, true);
            TryActivateOrder();
            PublishSnapshot();
            return true;
        }

        public bool CustomerDeparted(string customerId)
        {
            var previous = selectedService;
            selectedService = LaneForCustomer(customerId);
            try { return CustomerDepartedCore(customerId); }
            finally { selectedService = previous; }
        }

        private bool CustomerDepartedCore(string customerId)
        {
            if (!IsPlaying) return false;
            int index = customers.FindIndex(c => c.CustomerId == customerId && c.IsDeparting);
            if (index < 0) return false;
            customers.RemoveAt(index);
            PublishSnapshot();
            return true;
        }

        public bool Tick(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f
                || phase == RoundPhase.Paused || phase == RoundPhase.Results) return false;
            double playableDelta = deltaTime;
            if (phase == RoundPhase.Countdown)
            {
                double consumed = Math.Min(playableDelta, countdownRemaining);
                countdownRemaining -= consumed;
                playableDelta -= consumed;
                if (countdownRemaining > 0) { PublishSnapshot(); return true; }
                phase = RoundPhase.Playing;
                TryActivateAllOrders();
            }
            var outcomes = new List<KitchenOutcome>();
            double startClock = clock;
            double end = Math.Min(rules.DurationSeconds, clock + playableDelta);
            // Process deadlines chronologically so one large tick agrees with several small ticks.
            while (true)
            {
                double next = Math.Min(rules.DurationSeconds, NextServiceEvent());
                if (next > end) break;
                clock = next;
                // Round deadline wins ties: cancel outstanding orders, never fail them at round end.
                if (clock >= rules.DurationSeconds)
                {
                    EndServiceRound(outcomes, false);
                    break;
                }
                ProcessServiceEvents(outcomes);
                if (phase == RoundPhase.Results) break;
            }
            AdvanceStations(Math.Max(0, (phase == RoundPhase.Results ? clock : end) - startClock));
            if (phase != RoundPhase.Results) clock = end;
            RefreshAllPatience();
            PublishSnapshot(outcomes);
            return true;
        }

        public bool Pause()
        {
            if (phase == RoundPhase.Paused || phase == RoundPhase.Results) return false;
            phaseBeforePause = phase;
            phase = RoundPhase.Paused;
            PublishSnapshot();
            return true;
        }

        public bool Resume()
        {
            if (phase != RoundPhase.Paused) return false;
            phase = phaseBeforePause;
            PublishSnapshot();
            return true;
        }

        /// <summary>Starts with empty hands, one empty plate in the world, and copies the scene's dispenser assignments.</summary>
        public KitchenRound(IDictionary<string, string> dispenserIngredients, float plateSpawnX = 0f, float plateSpawnY = 0f, int maxPlateIngredients = 8, SandwichRecipeConfig sandwich = null, int seed = 0, string submissionTargetId = "submission", CustomerServiceConfig service = null, RoundRules rules = null, IEnumerable<string> extraRecipeIngredients = null)
        {
            if (dispenserIngredients == null)
                throw new ArgumentNullException(nameof(dispenserIngredients));
            if (maxPlateIngredients < 1)
                throw new ArgumentOutOfRangeException(nameof(maxPlateIngredients), "Plate capacity must be at least 1.");
            if (string.IsNullOrWhiteSpace(submissionTargetId) || submissionTargetId.StartsWith("item-", StringComparison.Ordinal)
                || submissionTargetId.StartsWith("plate-", StringComparison.Ordinal))
                throw new ArgumentException("Submission needs a stable non-item target ID.");
            if (float.IsNaN(plateSpawnX) || float.IsInfinity(plateSpawnX) || float.IsNaN(plateSpawnY) || float.IsInfinity(plateSpawnY))
                throw new ArgumentException("Plate respawn coordinates must be finite.");
            serviceConfig = service ?? new CustomerServiceConfig();
            // Legacy callers keep their explicit service scoring; scene hosts supply a rules asset.
            var thresholds = new List<int> { 0 };
            for (int i = 2; i <= serviceConfig.MaximumMultiplier; i++) thresholds.Add(i);
            this.rules = rules ?? new RoundRules(scoring: new ScoringRules(serviceConfig.BaseReward, thresholds));
            countdownRemaining = this.rules.CountdownSeconds;
            phase = countdownRemaining > 0 ? RoundPhase.Countdown : RoundPhase.Playing;
            submissionId = submissionTargetId;
            this.plateSpawnX = plateSpawnX;
            this.plateSpawnY = plateSpawnY;
            plateCapacity = maxPlateIngredients;
            dispensers = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in dispenserIngredients)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || string.IsNullOrWhiteSpace(pair.Value)
                    || pair.Key.StartsWith("item-", StringComparison.Ordinal)
                    || pair.Key.StartsWith("plate-", StringComparison.Ordinal) || pair.Key == submissionId)
                    throw new ArgumentException("Dispenser IDs and ingredient IDs must be nonempty; dispenser IDs cannot start with item- or plate-.");
                dispensers.Add(pair.Key, pair.Value);
            }

            if (sandwich != null)
            {
                var recipePool = new List<string>(dispensers.Values);
                if (extraRecipeIngredients != null)
                    foreach (var extra in extraRecipeIngredients)
                        if (!recipePool.Contains(extra)) recipePool.Add(extra);
                recipes = new SandwichRecipeGenerator(sandwich, recipePool, plateCapacity, seed);
                customers.Add(new KitchenCustomer("customer-" + (++nextCustomerId), 0, true));
                // Reserve the remaining slots now so initial arrivals and replacements cannot overfill the line.
                for (int i = 1; i < 5; i++)
                    arrivalTimes.Add(i * (double)serviceConfig.InitialArrivalInterval);
                TryActivateOrder();
            }

            // Exactly one plate exists at the start of a round.
            worldItems.Add(new WorldItem(new PlateItem("plate-1"), plateSpawnX, plateSpawnY));

            PublishSnapshot();
        }

        /// <summary>Checks eligibility without creating or moving anything. Scene code also checks distance.</summary>
        public bool PreviewInteraction(string targetId) => PreviewInteraction(targetId, 0);

        /// <summary>Same check for player 0 or 1.</summary>
        public bool PreviewInteraction(string targetId, int player)
        {
            int previous = actor;
            var previousService = selectedService;
            selectedService = LaneForTarget(targetId);
            actor = player == 1 ? 1 : 0;
            try { return PreviewCore(targetId); }
            finally { actor = previous; selectedService = previousService; }
        }

        private bool PreviewCore(string targetId)
        {
            if (!IsPlaying || targetId == null)
                return false;

            if (targetId == submissionId)
                return heldItem is PlateItem && activeOrder != null;

            if (IsStation(targetId))
                return PreviewStation(targetId);

            if (IsTrash(targetId))
                return heldItem is IngredientItem || (heldItem is PlateItem trashPlate && !(trashPlate.Contents is EmptyPlateContents));

            // A carried plate works as a tray: crates add straight onto it.
            if (heldItem is PlateItem tray)
                return heldPlateCollects && dispensers.ContainsKey(targetId) && PlateHasRoom(tray);

            // Two modes: empty hands -> collect from dispenser or pick up world item (including plate)
            if (heldItem == null)
            {
                return dispensers.ContainsKey(targetId)
                    || worldItems.Exists(world => world.Item.InstanceId == targetId);
            }

            // Holding an ingredient -> can deposit onto a placed empty or assembly plate if it has room
            if (heldItem is IngredientItem)
            {
                var plateWorld = worldItems.Find(world => world.Item.InstanceId == targetId);
                if (plateWorld?.Item is PlateItem plate)
                {
                    if (plate.Contents is EmptyPlateContents)
                        return true;
                    if (plate.Contents is AssemblyPlateContents assembly)
                        return assembly.Ingredients.Count < plateCapacity;
                }
            }

            return false;
        }

        /// <summary>
        /// Creates an ingredient from a dispenser, picks up an existing world item,
        /// or deposits a held ingredient onto a placed plate.
        /// </summary>
        public bool Interact(string targetId) => Interact(targetId, 0);

        /// <summary>Same command for player 0 or 1.</summary>
        public bool Interact(string targetId, int player)
        {
            int previous = actor;
            var previousService = selectedService;
            selectedService = LaneForTarget(targetId);
            actor = player == 1 ? 1 : 0;
            try { return InteractCore(targetId); }
            finally { actor = previous; selectedService = previousService; }
        }

        private bool InteractCore(string targetId)
        {
            if (!PreviewCore(targetId))
                return false;
            if (targetId == submissionId)
            {
                var plate = (PlateItem)heldItem;
                bool matches = plate.Contents is AssemblyPlateContents assembly && assembly.Ingredients.Count == activeOrder.Recipe.Count;
                if (matches)
                {
                    var ingredients = ((AssemblyPlateContents)plate.Contents).Ingredients;
                    bool forward = true;
                    bool reverse = true;
                    for (int i = 0; i < ingredients.Count; i++)
                    {
                        bool raw = ingredients[i].Preparation == IngredientPreparation.Raw;
                        forward &= raw && ingredients[i].IngredientId == activeOrder.Recipe[i];
                        reverse &= raw && ingredients[i].IngredientId == activeOrder.Recipe[ingredients.Count - 1 - i];
                    }
                    matches = forward || reverse;
                }
                string orderId = activeOrder.OrderId;
                FinishOrder(matches, actor);
                heldItem = null;
                var respawn = FreeCounterOrSpawn();
                worldItems.Add(new WorldItem(new PlateItem("plate-" + (++nextPlateId)), respawn.x, respawn.y));
                var outcomes = new List<KitchenOutcome>();
                AddOrderOutcomes(outcomes, matches, orderId, matches ? OrderFailureReason.None : OrderFailureReason.IncorrectDelivery);
                outcomes.Add(new KitchenOutcome(++nextOutcomeSequence, KitchenOutcomeKind.PlateRespawned, orderId));
                PublishSnapshot(outcomes);
                return true;
            }

            if (IsStation(targetId))
                return InteractStation(targetId);

            if (IsTrash(targetId))
            {
                heldItem = heldItem is PlateItem dirty ? new PlateItem(dirty.InstanceId) : null;
                PublishSnapshot();
                return true;
            }

            if (heldItem is PlateItem tray && dispensers.TryGetValue(targetId, out var trayIngredientId))
            {
                var onTray = new List<IngredientItem>();
                if (tray.Contents is AssemblyPlateContents existing) onTray.AddRange(existing.Ingredients);
                onTray.Add(new IngredientItem("item-" + (++nextItemId), trayIngredientId));
                heldItem = PlateItem.CreateWithAssembly(tray.InstanceId, onTray);
                PublishSnapshot();
                return true;
            }

            // Empty hands: collect or pick up
            if (heldItem == null)
            {
                if (!PreviewCore(targetId))
                    return false;
                if (dispensers.TryGetValue(targetId, out var ingredientId))
                    heldItem = new IngredientItem("item-" + (++nextItemId), ingredientId);
                else
                {
                    int index = worldItems.FindIndex(world => world.Item.InstanceId == targetId);
                    heldItem = worldItems[index].Item;
                    worldItems.RemoveAt(index);
                }
                PublishSnapshot();
                return true;
            }

            // Holding an ingredient: try to deposit onto plate
            if (heldItem is IngredientItem ingredient)
            {
                int plateIndex = worldItems.FindIndex(world => world.Item.InstanceId == targetId);
                if (plateIndex < 0 || !(worldItems[plateIndex].Item is PlateItem plate))
                    return false;

                if (plate.Contents is EmptyPlateContents)
                {
                    var assemblyList = new List<IngredientItem> { ingredient };
                    worldItems[plateIndex] = new WorldItem(PlateItem.CreateWithAssembly(plate.InstanceId, assemblyList), worldItems[plateIndex].X, worldItems[plateIndex].Y);
                }
                else if (plate.Contents is AssemblyPlateContents assembly)
                {
                    if (assembly.Ingredients.Count >= plateCapacity)
                        return false;
                    var newList = new List<IngredientItem>(assembly.Ingredients);
                    newList.Add(ingredient);
                    worldItems[plateIndex] = new WorldItem(PlateItem.CreateWithAssembly(plate.InstanceId, newList), worldItems[plateIndex].X, worldItems[plateIndex].Y);
                }
                else
                {
                    return false; // Soup plate rejects ingredients in this slice
                }

                heldItem = null;
                PublishSnapshot();
                return true;
            }

            return false;
        }

        /// <summary>The scene validates clearance; rejected placement never changes ownership.</summary>
        public bool Drop(float x, float y, bool placementIsClear) => Drop(x, y, placementIsClear, 0);

        /// <summary>Same command for player 0 or 1.</summary>
        public bool Drop(float x, float y, bool placementIsClear, int player)
        {
            int previous = actor;
            actor = player == 1 ? 1 : 0;
            try { return DropCore(x, y, placementIsClear); }
            finally { actor = previous; }
        }

        private bool DropCore(float x, float y, bool placementIsClear)
        {
            if (!IsPlaying || heldItem == null || !placementIsClear
                || float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(y) || float.IsInfinity(y))
                return false;
            // All checks have passed. Change the item's location and then publish one complete result.
            worldItems.Add(new WorldItem(heldItem, x, y));
            heldItem = null;
            PublishSnapshot();
            return true;
        }

        private void TryActivateOrder()
        {
            if (!IsPlaying || recipes == null || activeOrder != null || clock < activationTime) return;
            var front = customers.Find(c => c.QueuePosition == 0 && c.Arrived);
            if (front == null) return;
            activeOrder = new KitchenOrder("order-" + (++nextOrderId), recipes.Generate(), front.CustomerId,
                OrderPatience, OrderPatience);
            orderDeadline = clock + OrderPatience;
        }

        private void RefreshPatience()
        {
            if (activeOrder == null) return;
            float remaining = (float)Math.Max(0, orderDeadline - clock);
            float ratio = remaining / OrderPatience;
            var mood = ratio <= serviceConfig.AngryThreshold ? CustomerMood.Angry
                : ratio <= serviceConfig.NeutralThreshold ? CustomerMood.Neutral : CustomerMood.Happy;
            activeOrder = new KitchenOrder(activeOrder.OrderId, activeOrder.Recipe, activeOrder.CustomerId,
                remaining, OrderPatience, mood);
        }

        /// <summary>
        /// Settles the active order. <paramref name="player"/> is who delivered it; -1 means it expired,
        /// so every player loses their streak and counts a failed order.
        /// </summary>
        private void FinishOrder(bool success, int player)
        {
            if (success)
            {
                streaks[player]++;
                if (streaks[player] > bestStreaks[player]) bestStreaks[player] = streaks[player];
                completedOrders[player]++;
                float patienceFraction = (float)Math.Max(0, (orderDeadline - clock) / OrderPatience);
                lastReward = rules.Scoring.Reward(streaks[player], patienceFraction);
                scores[player] += lastReward;
                lastRewards[player] = lastReward;
            }
            else
            {
                lostCustomers++;
                lastReward = 0;
                for (int p = 0; p < 2; p++)
                {
                    if (player >= 0 && p != player) continue; // a wrong delivery only hurts the one who made it
                    streaks[p] = 0;
                    lastRewards[p] = 0;
                    failedOrders[p]++;
                }
            }
            for (int i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];
                if (customer.IsDeparting) continue;
                customers[i] = customer.QueuePosition == 0
                    ? new KitchenCustomer(customer.CustomerId, -1, true, success ? CustomerMood.Happy : CustomerMood.Angry,
                        success ? OrderFailureReason.None : player < 0 ? OrderFailureReason.Expiration : OrderFailureReason.IncorrectDelivery)
                    : new KitchenCustomer(customer.CustomerId, customer.QueuePosition - 1, false);
            }
            activeOrder = null;
            activationTime = clock + serviceConfig.AdvanceDelay;
            arrivalTimes.Add(clock + serviceConfig.ReplacementDelay);
        }

        private void AddOrderOutcomes(List<KitchenOutcome> outcomes, bool success, string orderId, OrderFailureReason reason)
        {
            outcomes.Add(new KitchenOutcome(++nextOutcomeSequence,
                success ? KitchenOutcomeKind.OrderCompleted : KitchenOutcomeKind.OrderFailed, orderId, reason));
            if (!success && !penaltyActive)
            {
                penaltyActive = true;
                outcomes.Add(new KitchenOutcome(++nextOutcomeSequence, KitchenOutcomeKind.PenaltyActivated, orderId));
            }
            else if (success && penaltyActive)
            {
                penaltyActive = false;
                outcomes.Add(new KitchenOutcome(++nextOutcomeSequence, KitchenOutcomeKind.PenaltyRestored, orderId));
            }
            if (lostCustomerLimit > 0 && lostCustomers >= lostCustomerLimit)
                EndServiceRound(outcomes, true);
        }

        private void PublishSnapshot(List<KitchenOutcome> outcomes = null)
        {
            int plateCount = (heldItems[0] is PlateItem ? 1 : 0) + (heldItems[1] is PlateItem ? 1 : 0);
            foreach (var world in worldItems)
                if (world.Item is PlateItem) plateCount++;
            if (plateCount != plateTarget)
                throw new InvalidOperationException("A kitchen round must contain exactly " + plateTarget + " live plate(s).");
            Snapshot = new KitchenSnapshot(heldItems[0], worldItems, primaryService.Order, outcomes ?? new List<KitchenOutcome>(),
                primaryService.Customers, primaryService.Arrivals.Count, scores[0], streaks[0], MultiplierFor(0), completedOrders[0], failedOrders[0], penaltyActive,
                phase, (float)Math.Max(0, rules.DurationSeconds - clock), (float)countdownRemaining, lastReward, bestStreaks[0]);
            Snapshot.SecondaryActiveOrder = secondaryService?.Order;
            Snapshot.SecondaryCustomers = new List<KitchenCustomer>(secondaryService?.Customers ?? new List<KitchenCustomer>()).AsReadOnly();
            Snapshot.LostCustomers = lostCustomers;
            Snapshot.LostCustomerLimit = lostCustomerLimit;
            Snapshot.TeamFailed = teamFailed;
            Snapshot.HeldItem2 = heldItems[1];
            Snapshot.Players = new List<PlayerScore>
            {
                new PlayerScore(scores[0], streaks[0], bestStreaks[0], MultiplierFor(0), completedOrders[0], failedOrders[0], lastRewards[0]),
                new PlayerScore(scores[1], streaks[1], bestStreaks[1], MultiplierFor(1), completedOrders[1], failedOrders[1], lastRewards[1]),
            }.AsReadOnly();
            Snapshot.Stations = BuildStationInfos().AsReadOnly();
            SnapshotChanged?.Invoke(Snapshot);
        }
    }
}
