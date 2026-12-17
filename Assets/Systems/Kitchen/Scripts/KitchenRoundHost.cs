using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Checks scene setup, starts the ingredient session and displays its current state.
    /// KitchenRound owns the items; scene objects are only their visible representations.
    /// Plates use a dedicated prefab with PlatePresentation that manages their own ingredient display.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)] // Expirations precede input at the same frame boundary.
    public sealed class KitchenRoundHost : MonoBehaviour
    {
        [Tooltip("Player position used by the held-item follower. Assign the same player that has KitchenInteraction. Reassigning this does not move the player or change which object reads input.")]
        public Transform player;
        [Header("Two players")]
        [Tooltip("Second cook. Leave empty for one-player scenes. The round runs in two-player mode when this object is active at startup.")]
        public Transform player2;
        [Tooltip("Held-item visual that follows Player 2. A copy of the first follower.")]
        public FollowerPresentation follower2;
        [Tooltip("Where Player 2's plate rests at round start. Leave empty to place it beside the first plate.")]
        public Transform plateSpawn2;
        [Tooltip("Optional first cook plate position for two-window rounds. Solo keeps Plate Spawn.")]
        public Transform plateSpawnCoop;
        public bool CoopActive { get; private set; }
        [Tooltip("Boxes registered for this session. Add each usable box once. Boxes omitted from this list cannot supply ingredients. The list is read at startup; restart Play Mode after editing it.")]
        public IngredientDispenser[] dispensers = Array.Empty<IngredientDispenser>();
        [Tooltip("Visual that displays the one held item. Replacing it changes the follower presentation, not carrying capacity. Required for session startup.")]
        public FollowerPresentation follower;
        [Tooltip("Prefab created for each dropped ingredient. Its SpriteRenderer shows the ingredient and its InteractionPromptAnchor configures the prompt. Replacing it changes all newly created world-item views, not ownership rules. Required.")]
        public SpriteRenderer worldItemPrefab;
        [Tooltip("Prefab used for the plate when placed in the world. Must have SpriteRenderer, PlatePresentation and InteractionPromptAnchor. The PlatePresentation owns ingredient display.")]
        public GameObject platePrefab;
        [Tooltip("Location where the single empty plate spawns at round start. Leave empty to spawn at (0,0).")]
        public Transform plateSpawn;
        [Tooltip("Artwork used by the empty plate on the follower. The world plate uses its prefab sprite. Required so the follower plate is visible.")]
        public Sprite plateSprite;
        [Tooltip("Size of the plate artwork's longest side, in world units before parent scaling. Used for drop collision checks.")]
        [Min(0.1f)] public float plateSize = 1.4f;

        [Header("Orders")]
        public SandwichTemplate sandwichTemplate;
        public int seed = 42;
        public SubmissionStation submissionStation;
        [Tooltip("Optional opposite-side serving window, active only in two-player rounds.")]
        public SubmissionStation submissionStation2;
        public CustomerLinePresentation customerLine2;
        public CoopSettings coopSettings;
        [Header("Carry")]
        [Tooltip("Optional. Surfaces where plates rest; with at least one, plates never lie on the floor.")]
        public KitchenCounter[] counters = Array.Empty<KitchenCounter>();
        [Tooltip("Optional cooking stations, e.g. the oven. Their ingredients are added to the order pool.")]
        public CookingStation[] stations = Array.Empty<CookingStation>();
        [Tooltip("Optional bin that empties the held plate or destroys the held ingredient.")]
        public TrashBin trashBin;
        [Tooltip("Optional carry rules. Empty keeps the original behaviour (plate on the floor, hands hold one thing).")]
        public CarrySettings carrySettings;
        public CustomerServiceSettings serviceSettings;
        public CustomerLinePresentation customerLine;
        public ScorePresentation scoreboard;
        [Header("Round timer and scoring")]
        [Tooltip("Designer-owned round duration, countdown, rewards, time-bonus bands and streak thresholds. Read at startup/restart; does not edit player bindings.")]
        public KitchenRoundSettings roundSettings;
        public GameObject endPanel;

        /// <summary>Raised once when the round reaches the results phase (the end panel opens).</summary>
        public event Action<KitchenSnapshot> RoundEnded;
        private bool resultsShown;

        public KitchenRound Round { get; private set; }

        private readonly Dictionary<string, IngredientDefinition> ingredients = new Dictionary<string, IngredientDefinition>();
        private readonly Dictionary<string, SpriteRenderer> worldViews = new Dictionary<string, SpriteRenderer>();
        private readonly Dictionary<string, IItem> presentedItems = new Dictionary<string, IItem>();
        private KitchenSnapshot presentedSnapshot;
        private Transform worldRoot;
        private Dictionary<string, string> dispenserAssignments;

        // Follower content change detection
        private string lastFollowerItemId;
        private int lastFollowerIngredientCount = -1;
        private string lastFollower2ItemId;
        private int lastFollower2Count = -1;

        private void Awake()
        {
            try
            {
                if (player == null || follower == null || worldItemPrefab == null)
                    throw new InvalidOperationException("Assign Player, Follower and World Item Prefab on Kitchen Round Host.");
                if (platePrefab == null)
                    throw new InvalidOperationException("Assign Plate Prefab on Kitchen Round Host.");
                if (plateSprite == null)
                    throw new InvalidOperationException("Assign Plate Sprite on Kitchen Round Host.");
                if (platePrefab.GetComponent<SpriteRenderer>() == null)
                    throw new InvalidOperationException("Plate Prefab must have a SpriteRenderer component.");
                if (platePrefab.GetComponent<PlatePresentation>() == null)
                    throw new InvalidOperationException("Plate Prefab must have a PlatePresentation component.");

                if (sandwichTemplate != null)
                {
                    if (submissionStation == null || serviceSettings == null || customerLine == null || scoreboard == null || scoreboard.label == null)
                        throw new InvalidOperationException("Sandwich service needs Submission Station, Service Settings, Customer Line and Scoreboard prefabs.");
                    customerLine.ValidateConfiguration();
                }
                var assignments = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var dispenser in dispensers)
                {
                    if (dispenser == null || dispenser.ingredient == null)
                        throw new InvalidOperationException("Every dispenser needs an Ingredient reference.");
                    var definition = dispenser.ingredient;
                    if (string.IsNullOrWhiteSpace(definition.ingredientId) || string.IsNullOrWhiteSpace(definition.displayName)
                        || definition.worldSprite == null || definition.worldSize < 0.1f)
                        throw new InvalidOperationException("Ingredient " + definition.name + " needs a stable ID, display name, world sprite and positive World Size.");
                    if (ingredients.TryGetValue(definition.ingredientId, out var existing) && existing != definition)
                        throw new InvalidOperationException("Duplicate ingredient ID: " + definition.ingredientId);
                    ingredients[definition.ingredientId] = definition;
                    if (string.IsNullOrWhiteSpace(dispenser.targetId) || assignments.ContainsKey(dispenser.targetId))
                        throw new InvalidOperationException("Dispenser " + dispenser.name + " needs a unique Target ID.");
                    assignments.Add(dispenser.targetId, definition.ingredientId);
                }
                foreach (var station in stations)
                {
                    if (station == null) continue;
                    if (station.input == null || station.output == null || string.IsNullOrWhiteSpace(station.targetId))
                        throw new InvalidOperationException("Station " + station.name + " needs a target ID, input and output ingredient.");
                    foreach (var definition in new[] { station.input, station.output })
                    {
                        if (ingredients.TryGetValue(definition.ingredientId, out var known) && known != definition)
                            throw new InvalidOperationException("Duplicate ingredient ID: " + definition.ingredientId);
                        ingredients[definition.ingredientId] = definition;
                    }
                    station.Host = this;
                }
                CoopActive = player2 != null && follower2 != null && player2.gameObject.activeInHierarchy;
                if (submissionStation2 != null) submissionStation2.gameObject.SetActive(CoopActive);
                if (customerLine2 != null)
                {
                    customerLine2.gameObject.SetActive(CoopActive);
                    if (CoopActive) customerLine2.ValidateConfiguration();
                }
                dispenserAssignments = assignments;
                Round = BuildRound();
                worldRoot = new GameObject("World Items").transform;
                worldRoot.SetParent(transform, false);
                follower.ResetHistory(player.position);
                if (CoopActive) follower2.ResetHistory(player2.position);

                if (follower.GetComponent<PlatePresentation>() == null)
                    throw new InvalidOperationException("Follower prefab needs PlatePresentation and authored Contents references.");
            }
            catch (Exception exception)
            {
                Debug.LogError("Kitchen setup: " + exception.Message, this);
                enabled = false;
            }
        }

        private KitchenRound BuildRound()
        {
            var firstPlateSpawn = CoopActive && plateSpawnCoop != null ? plateSpawnCoop : plateSpawn;
            var round = new KitchenRound(dispenserAssignments,
                firstPlateSpawn != null ? firstPlateSpawn.position.x : 0f, firstPlateSpawn != null ? firstPlateSpawn.position.y : 0f,
                sandwich: sandwichTemplate != null ? sandwichTemplate.Build() : null, seed: seed,
                submissionTargetId: submissionStation != null ? submissionStation.targetId : "submission",
                service: serviceSettings != null ? serviceSettings.Build() : null,
                rules: roundSettings != null ? roundSettings.Build() : null,
                extraRecipeIngredients: ActiveStationOutputs());
            var stationConfigs = new List<StationConfig>();
            foreach (var station in stations)
                if (station != null && station.gameObject.activeInHierarchy)
                    stationConfigs.Add(new StationConfig(station.targetId, station.input.ingredientId, station.output.ingredientId, station.cookSeconds));
            if (stationConfigs.Count > 0) round.ConfigureStations(stationConfigs);
            var positions = new List<(float x, float y)>();
            foreach (var counter in counters)
                if (counter != null && counter.gameObject.activeInHierarchy) positions.Add((counter.Position.x, counter.Position.y));
            bool collects = carrySettings != null && carrySettings.heldPlateCollects;
            string trashId = trashBin != null && trashBin.gameObject.activeInHierarchy ? trashBin.targetId : null;
            if (carrySettings != null || positions.Count > 0 || trashId != null)
                round.ConfigureCarry(collects, positions, trashId);
            if (CoopActive)
            {
                Vector2 second = plateSpawn2 != null ? (Vector2)plateSpawn2.position
                    : (plateSpawn != null ? (Vector2)plateSpawn.position : Vector2.zero) + Vector2.right * 1.5f;
                round.ConfigureCoop(second.x, second.y);
                if (submissionStation2 != null && customerLine2 != null && coopSettings != null)
                    round.ConfigureSecondService(submissionStation2.targetId, coopSettings.lostCustomerLimit, coopSettings.twoWindowPatienceMultiplier);
            }
            return round;
        }

        private List<string> ActiveStationOutputs()
        {
            var outputs = new List<string>();
            foreach (var station in stations)
                if (station != null && station.output != null && station.gameObject.activeInHierarchy) outputs.Add(station.output.ingredientId);
            return outputs;
        }

        public void PauseRound() => Round?.Pause();
        public void ResumeRound() => Round?.Resume();

        [ContextMenu("Restart Round (Play Mode)")]
        public void RestartRound()
        {
            if (!Application.isPlaying || dispenserAssignments == null) return;
            var next = BuildRound(); // Validate before disturbing the current session.
            Round.SnapshotChanged -= SyncInputPenalty;
            Input.GameInput.RestorePenalty();
            GameplayPause.ResetAll();
            resultsShown = false;
            if (endPanel != null) endPanel.SetActive(false);
            foreach (var view in worldViews.Values)
                if (view != null) { view.gameObject.SetActive(false); Destroy(view.gameObject); }
            worldViews.Clear();
            presentedItems.Clear();
            presentedSnapshot = null;
            lastFollowerItemId = null;
            lastFollowerIngredientCount = -1;
            follower.GetComponent<PlatePresentation>().ClearContents();
            follower.ResetHistory(player.position);
            if (CoopActive)
            {
                follower2.GetComponent<PlatePresentation>()?.ClearContents();
                follower2.ResetHistory(player2.position);
                lastFollower2ItemId = null;
                lastFollower2Count = -1;
            }
            if (customerLine != null) customerLine.ResetPresentation();
            if (customerLine2 != null) customerLine2.ResetPresentation();
            Round = next;
            if (isActiveAndEnabled) Round.SnapshotChanged += SyncInputPenalty;
            SyncInputPenalty(Round.Snapshot);
        }

        private void OnEnable()
        {
            if (Round == null) return;
            Round.SnapshotChanged += SyncInputPenalty;
            SyncInputPenalty(Round.Snapshot);
        }

        private void OnDisable()
        {
            if (Round != null) Round.SnapshotChanged -= SyncInputPenalty;
            Input.GameInput.RestorePenalty();
            GameplayPause.ResetAll();
        }

        // Subscribe to committed changes, not LateUpdate polling: customer commands may publish
        // several snapshots in one frame. The round owns eligibility; input owns the actual paths.
        private void SyncInputPenalty(KitchenSnapshot snapshot)
        {
            if (snapshot.PenaltyActive) Input.GameInput.ActivatePenalty();
            else Input.GameInput.RestorePenalty();
        }

        public IngredientDefinition Definition(string ingredientId)
        {
            return ingredientId != null && ingredients.TryGetValue(ingredientId, out var definition) ? definition : null;
        }

        public IngredientDefinition Definition(IItem item)
        {
            if (item is IngredientItem ingredient)
                return ingredient != null && ingredients.TryGetValue(ingredient.IngredientId, out var definition) ? definition : null;
            return null;
        }

        public string GetDisplayName(IItem item)
        {
            if (item is IngredientItem ingredient)
            {
                var def = Definition(ingredient);
                return def != null ? def.displayName : ingredient.IngredientId;
            }
            if (item is PlateItem)
                return "Plate";
            return "Item";
        }

        public float GetWorldSize(IItem item)
        {
            if (item is IngredientItem ingredient)
            {
                var def = Definition(ingredient);
                return def != null ? def.worldSize : 0.55f;
            }
            if (item is PlateItem)
                return plateSize;
            return 0.55f;
        }

        private SpriteRenderer measureRenderer;

        /// <summary>
        /// Distance from an item's centre to the lowest drawn pixel when it lies in the world, measured from the
        /// sprite's physics outline (which follows the opaque pixels). Falls back to <paramref name="fallback"/>.
        /// </summary>
        public float GetVisibleHalfHeight(IItem item, float fallback)
        {
            if (measureRenderer == null)
            {
                // A hidden helper renderer lets us ask the same presentation code the world view uses.
                var helper = new GameObject("Item Measure (hidden)") { hideFlags = HideFlags.HideAndDontSave };
                helper.transform.SetParent(transform, false);
                measureRenderer = helper.AddComponent<SpriteRenderer>();
                measureRenderer.enabled = false;
            }
            measureRenderer.sprite = null;
            PresentItem(item, measureRenderer, false);
            Sprite sprite = measureRenderer.sprite;
            if (sprite == null || sprite.GetPhysicsShapeCount() == 0) return fallback;
            float minY = float.PositiveInfinity;
            var points = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, points);
                foreach (var p in points) minY = Mathf.Min(minY, p.y);
            }
            return float.IsPositiveInfinity(minY) ? fallback : -minY * Mathf.Abs(measureRenderer.transform.lossyScale.y);
        }

        public void PresentItem(IItem item, SpriteRenderer renderer, bool held)
        {
            if (item is IngredientItem ingredient)
            {
                var def = Definition(ingredient);
                if (def != null)
                    def.Present(renderer, held);
            }
            else if (item is PlateItem)
                PresentPlate(renderer);
        }

        /// <summary>Shared plate artwork/size for world items, followers and visual-only order previews.</summary>
        public void PresentPlate(SpriteRenderer renderer)
        {
            renderer.sprite = plateSprite;
            renderer.color = Color.white;
            if (plateSprite != null)
            {
                float extent = Mathf.Max(plateSprite.bounds.size.x, plateSprite.bounds.size.y);
                renderer.transform.localScale = Vector3.one * (plateSize / Mathf.Max(0.001f, extent));
            }
        }

        public InteractionPromptAnchor WorldItemPromptAnchor(string instanceId)
        {
            if (worldViews.TryGetValue(instanceId, out var existing) && existing != null)
                return existing.GetComponent<InteractionPromptAnchor>();

            if (Round?.Snapshot != null)
            {
                foreach (var world in Round.Snapshot.WorldItems)
                {
                    if (world.Item.InstanceId == instanceId)
                    {
                        if (world.Item is PlateItem && platePrefab != null)
                            return platePrefab.GetComponent<InteractionPromptAnchor>();
                        break;
                    }
                }
            }
            return worldItemPrefab != null ? worldItemPrefab.GetComponent<InteractionPromptAnchor>() : null;
        }

        private void Update()
        {
            if (Round != null)
            {
                Round.Tick(Time.deltaTime);
                // The end panel opens once, only when the round has really ended (not while paused or counting down).
                if (!resultsShown && Round.Snapshot.Phase == RoundPhase.Results)
                {
                    resultsShown = true;
                    if (endPanel != null) endPanel.SetActive(true);
                    GameplayPause.SetResults(true); // Stops the player and everything else behind the panel.
                    RoundEnded?.Invoke(Round.Snapshot);
                }
            }
        }

        private void LateUpdate()
        {
            if (Round == null)
                return;
            var snapshot = Round.Snapshot;
            if (scoreboard != null) scoreboard.Present(snapshot);
            float gameplayDelta = Round.IsPlaying ? Time.deltaTime : 0f;
            if (customerLine != null) customerLine.Present(this, gameplayDelta);
            if (CoopActive && customerLine2 != null) customerLine2.Present(this, gameplayDelta);
            if (presentedSnapshot != snapshot)
            {
                var removed = new List<string>();
                foreach (var view in worldViews)
                {
                    bool exists = false;
                    foreach (var world in snapshot.WorldItems)
                        exists |= world.Item.InstanceId == view.Key;
                    if (!exists)
                    {
                        view.Value.gameObject.SetActive(false);
                        Destroy(view.Value.gameObject);
                        removed.Add(view.Key);
                    }
                }
                foreach (var id in removed)
                {
                    worldViews.Remove(id);
                    presentedItems.Remove(id);
                }

                foreach (var world in snapshot.WorldItems)
                {
                    if (!worldViews.TryGetValue(world.Item.InstanceId, out var view))
                    {
                        if (world.Item is PlateItem)
                        {
                            var go = Instantiate(platePrefab, worldRoot);
                            view = go.GetComponent<SpriteRenderer>();
                            go.name = world.Item.InstanceId;
                        }
                        else
                        {
                            view = Instantiate(worldItemPrefab, worldRoot);
                            view.name = world.Item.InstanceId;
                        }
                        worldViews.Add(world.Item.InstanceId, view);
                    }
                    view.transform.position = new Vector3(world.X, world.Y, 0f);
                    // Patience publishes a new snapshot each frame, but immutable item artwork changes only on transfer/deposit.
                    if (!presentedItems.TryGetValue(world.Item.InstanceId, out var previous) || !ReferenceEquals(previous, world.Item))
                    {
                        PresentItem(world.Item, view, false);
                        if (world.Item is PlateItem plate)
                            view.GetComponent<PlatePresentation>().Refresh(plate, this, false);
                        presentedItems[world.Item.InstanceId] = world.Item;
                    }
                }
                presentedSnapshot = snapshot;
            }

            // Follower base sprite updated every frame; contents only on change.
            follower.Present(
                snapshot.HeldItem,
                renderer => PresentItem(snapshot.HeldItem, renderer, true),
                player.position,
                gameplayDelta);
            RefreshFollowerContents(follower, snapshot.HeldItem, ref lastFollowerItemId, ref lastFollowerIngredientCount);
            if (CoopActive)
            {
                var second = snapshot.HeldItem2;
                follower2.Present(second, renderer => PresentItem(second, renderer, true), player2.position, gameplayDelta);
                RefreshFollowerContents(follower2, second, ref lastFollower2ItemId, ref lastFollower2Count);
            }
        }

        private void RefreshFollowerContents(FollowerPresentation owner, IItem heldItem, ref string lastFollowerItemId, ref int lastFollowerIngredientCount)
        {
            var followerPlatePresentation = owner != null ? owner.GetComponent<PlatePresentation>() : null;
            if (followerPlatePresentation == null)
                return;

            string currentId = heldItem?.InstanceId ?? "";
            int currentCount = 0;
            if (heldItem is PlateItem plate && plate.Contents is AssemblyPlateContents assembly)
                currentCount = assembly.Ingredients.Count;

            bool changed = currentId != lastFollowerItemId || currentCount != lastFollowerIngredientCount;
            lastFollowerItemId = currentId;
            lastFollowerIngredientCount = currentCount;

            if (changed)
            {
                if (heldItem is PlateItem p)
                    followerPlatePresentation.Refresh(p, this, true);
                else
                    followerPlatePresentation.ClearContents();
            }
        }
    }
}
