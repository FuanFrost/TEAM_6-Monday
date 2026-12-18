using System;
using System.Collections.Generic;
using Platformer;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame
{
    /// <summary>
    /// Reads item input, checks nearby targets and asks KitchenRound to collect or drop.
    /// Prompts use the same sorted target list as Interact, so they cannot choose a different target.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public sealed class KitchenInteraction : MonoBehaviour
    {
        [Tooltip("Kitchen session receiving collect and drop commands. Use the host that lists this scene's ingredient boxes. An unassigned or disabled host prevents interaction.")]
        public KitchenRoundHost host;
        [Tooltip("Shared Player/Interact action, normally E. Reassigning it changes the action used for collection and the prompt binding. Configure it as a Button without a Hold interaction.")]
        public InputActionReference interactAction;
        [Tooltip("Shared Player/DropItem action, normally Q. Reassigning it changes the action used to drop the held item. Use a Button action; holding it does not repeat drops.")]
        public InputActionReference dropAction;
        [Tooltip("Maximum distance from the player to a target's interaction point, in world units. Higher values allow collection from farther away and show more prompts; lower values require closer contact.")]
        [Min(0.1f)] public float interactionRange = 1.8f;
        [Tooltip("Distance in front of the player where a dropped item is placed, in world units. Higher values place it farther away, but walls along the whole path still block the drop. This does not set throwing speed.")]
        [Min(0.1f)] public float dropDistance = 1.1f;
        [Tooltip("Layers whose solid colliders block a drop. Including more layers rejects more placements; removing layers can allow items to overlap that geometry. Triggers and this player's colliders are ignored. Other world items are checked separately.")]
        public LayerMask dropObstacles = ~0;
        [Tooltip("Shows target prompts, held-item information and blocked-action feedback. Turn off to hide this UI without disabling collection or dropping.")]
        public bool showPrompts = true;
        [Tooltip("Draws the plain debug text box (held item and blocked-action message) in the top-left corner. Off by default: it overlaps the HUD and is only meant for development.")]
        public bool showDebugOverlay = false;
        [Tooltip("0 for the first cook, 1 for the second. Decides whose hands this component moves items in.")]
        [Range(0, 1)] public int playerIndex;

        private InputAction interactOverride;
        private InputAction dropOverride;

        /// <summary>Uses private copies of the actions (the second player's keys). Call before this component is enabled.</summary>
        public void UseActions(InputAction interactCopy, InputAction dropCopy)
        {
            interactOverride = interactCopy;
            dropOverride = dropCopy;
        }

        /// <summary>One eligible target with its distance and presentation data for the current frame.</summary>
        public readonly struct TargetPreview
        {
            public string Id { get; }
            public Vector2 Position { get; }
            public string Label { get; }
            public float SquaredDistance { get; }
            public InteractionPromptAnchor PromptAnchor { get; }

            public TargetPreview(string id, Vector2 position, string label, float squaredDistance, InteractionPromptAnchor promptAnchor)
            {
                Id = id;
                Position = position;
                Label = label;
                SquaredDistance = squaredDistance;
                PromptAnchor = promptAnchor;
            }
        }

        private readonly List<TargetPreview> nearbyTargets = new List<TargetPreview>();
        public IReadOnlyList<TargetPreview> NearbyTargets => nearbyTargets;
        public string FocusedTargetId => focusedId;
        private InputDevice lastInputDevice;

        /// <summary>Resolve a control from the same action map and device as this cook's gameplay input.</summary>
        public string ControllerBinding(string actionName, Gamepad pad)
        {
            var action = interact?.actionMap?.FindAction(actionName);
            if (action == null || pad == null || !pad.added) return string.Empty;
            foreach (var control in action.controls)
                if (control.device == pad)
                    return string.IsNullOrEmpty(control.shortDisplayName) ? control.displayName : control.shortDisplayName;
            return string.Empty;
        }

        public InputDevice ControlsGuideDevice => PlayerJoin.IsFilled(playerIndex)
            ? PlayerJoin.DeviceOf(playerIndex) : lastInputDevice ?? Keyboard.current;

        /// <summary>Describes a cook's current binding, including any active kitchen scramble.</summary>
        public string GuideBinding(string actionName)
        {
            if (ControlsGuideDevice is Gamepad pad) return ControllerBinding(actionName, pad);
            var action = interact?.actionMap?.FindAction(actionName);
            if (action == null) return string.Empty;
            if (actionName != "Move") return KeyboardGuideKey(action, null);

            var keys = new[] { KeyboardGuideKey(action, "up"), KeyboardGuideKey(action, "left"),
                KeyboardGuideKey(action, "down"), KeyboardGuideKey(action, "right") };
            if (KeyboardGuideKey(action, "up", 1) != string.Empty)
            {
                var alternate = new[] { KeyboardGuideKey(action, "up", 1), KeyboardGuideKey(action, "left", 1),
                    KeyboardGuideKey(action, "down", 1), KeyboardGuideKey(action, "right", 1) };
                return string.Join(" ", keys) + "\n        <size=72%>" + string.Join(" / ", alternate) + "</size>";
            }
            return string.Join(" / ", keys);
        }

        private static string KeyboardGuideKey(InputAction action, string part, int skip = 0)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (part != null && (!binding.isPartOfComposite || binding.name != part)) continue;
                if (binding.effectivePath?.StartsWith("<Keyboard>/", System.StringComparison.OrdinalIgnoreCase) == true && skip-- == 0)
                    return action.GetBindingDisplayString(i);
            }
            return string.Empty;
        }

        /// <summary>The resolved interaction control for this cook, including current binding overrides.</summary>
        public InputControl InteractBindingControl
        {
            get
            {
                if (interact == null) return null;
                bool assigned = CoopSession.Active && PlayerJoin.IsFilled(playerIndex);
                var preferred = assigned ? PlayerJoin.DeviceOf(playerIndex) : lastInputDevice ?? Keyboard.current;
                foreach (var control in interact.controls)
                    if (control.device == preferred) return control;
                return !assigned && interact.controls.Count > 0 ? interact.controls[0] : null;
            }
        }

        public string InteractBindingDisplay
        {
            get
            {
                var control = InteractBindingControl;
                int index = control != null ? interact.GetBindingIndexForControl(control) : -1;
                return index >= 0 ? interact.GetBindingDisplayString(index) : "";
            }
        }
        public bool PromptsAvailable => showPrompts && Available && !suppressUntilReleased;

        private PlayerMovement movement;
        private InputAction interact;
        private InputAction drop;
        private bool enabledInteract;
        private bool enabledDrop;
        private bool suppressUntilReleased = true;
        private bool wasAvailable;
        private string focusedId;
        private string feedback;
        private float feedbackUntil;

        // The current ingredient session uses timeScale == 0 for pauses, including the brief dash pause.
        // Losing focus or pausing requires key release before accepting another press.
        private bool Available => Application.isFocused && Time.timeScale > 0f && (movement == null || !movement.IsRecoveringFromPush)
            && host != null && host.Round != null && host.enabled && host.Round.IsPlaying;

        private void OnEnable()
        {
            movement = GetComponent<PlayerMovement>();
            interact = interactOverride ?? (interactAction != null ? interactAction.action : null);
            drop = dropOverride ?? (dropAction != null ? dropAction.action : null);
            if (interact == null || drop == null)
            {
                Debug.LogError("Assign shared Player/Interact and Player/DropItem actions on Kitchen Interaction.", this);
                enabled = false;
                return;
            }
            // Shared actions belong to the input asset. Disable only actions enabled by this component;
            // do not dispose the shared asset or disable unrelated movement/camera actions.
            enabledInteract = !interact.enabled;
            enabledDrop = !drop.enabled;
            if (enabledInteract) interact.Enable();
            if (enabledDrop) drop.Enable();
            InputSystem.onActionChange += OnActionChange;
            suppressUntilReleased = true;
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
            lastInputDevice = null;
            if (enabledInteract) interact?.Disable();
            if (enabledDrop) drop?.Disable();
            enabledInteract = enabledDrop = false;
            focusedId = null;
            nearbyTargets.Clear();
            wasAvailable = false;
            suppressUntilReleased = true;
        }

        private void OnActionChange(object changed, InputActionChange change)
        {
            if (change == InputActionChange.BoundControlsChanged)
                suppressUntilReleased = true;
            if (change == InputActionChange.ActionPerformed && changed is InputAction action
                && action.actionMap == interact?.actionMap)
                lastInputDevice = action.activeControl?.device;
        }

        private void OnApplicationFocus(bool focused)
        {
            suppressUntilReleased = true;
            focusedId = null;
            nearbyTargets.Clear();
        }

        private void Update()
        {
            bool available = Available;
            if (!available)
            {
                focusedId = null;
                nearbyTargets.Clear();
                wasAvailable = false;
                suppressUntilReleased = true;
                return;
            }
            if (!wasAvailable)
                suppressUntilReleased = true;
            wasAvailable = true;
            FindFocus();
            if (suppressUntilReleased)
            {
                if (!interact.IsPressed() && !drop.IsPressed())
                    suppressUntilReleased = false;
                return;
            }
            // Never execute two transfers from simultaneous keys in the same frame.
            if (drop.WasPressedThisFrame())
                TryDrop();
            else if (interact.WasPressedThisFrame())
                TryInteract();
        }

        private void FindFocus()
        {
            focusedId = null;
            nearbyTargets.Clear();

            var held = host.Round.Snapshot.HeldItemFor(playerIndex);

            foreach (var dispenser in host.dispensers)
            {
                if (dispenser != null && dispenser.isActiveAndEnabled && dispenser.ingredient != null)
                    Consider(dispenser.targetId, dispenser.Position, (held is PlateItem ? "Add " : "Collect ") + dispenser.ingredient.displayName, dispenser.GetComponent<InteractionPromptAnchor>());
            }

            foreach (var station in host.stations)
            {
                if (station == null || !station.isActiveAndEnabled) continue;
                string verb = station.input != null && held is IngredientItem ? "Cook " + station.input.displayName : "Take " + (station.output != null ? station.output.displayName : "food");
                Consider(station.targetId, station.Position, verb, station.GetComponent<InteractionPromptAnchor>());
            }

            var trash = host.trashBin;
            if (trash != null && trash.isActiveAndEnabled)
                Consider(trash.targetId, trash.Position, held is PlateItem ? "Empty plate" : "Throw away", trash.GetComponent<InteractionPromptAnchor>());

            var submission = host.submissionStation;
            if (submission != null && submission.isActiveAndEnabled)
                Consider(submission.targetId, submission.Position, "Serve plate", submission.GetComponent<InteractionPromptAnchor>());
            var secondSubmission = host.submissionStation2;
            if (secondSubmission != null && secondSubmission.isActiveAndEnabled)
                Consider(secondSubmission.targetId, secondSubmission.Position, "Serve plate", secondSubmission.GetComponent<InteractionPromptAnchor>());

            foreach (var world in host.Round.Snapshot.WorldItems)
            {
                string label;
                if (held is IngredientItem && world.Item is PlateItem plate && host.Round.PreviewInteraction(world.Item.InstanceId, playerIndex))
                {
                    label = "Deposit " + host.GetDisplayName(held) + " onto Plate";
                }
                else if (held == null)
                {
                    label = "Pick up " + host.GetDisplayName(world.Item);
                }
                else
                {
                    continue; // Incompatible holding state for this world item
                }
                Consider(world.Item.InstanceId, new Vector2(world.X, world.Y), label, host.WorldItemPromptAnchor(world.Item.InstanceId));
            }

            // Squared distances give the same ordering as distances without calculating square roots.
            // Stable IDs make exact ties deterministic, regardless of scene object search order.
            nearbyTargets.Sort(CompareTargets);
            if (nearbyTargets.Count > 0)
                focusedId = nearbyTargets[0].Id;
        }

        private static int CompareTargets(TargetPreview left, TargetPreview right)
        {
            int distanceOrder = left.SquaredDistance.CompareTo(right.SquaredDistance);
            return distanceOrder != 0 ? distanceOrder : string.CompareOrdinal(left.Id, right.Id);
        }

        private void Consider(string id, Vector2 position, string label, InteractionPromptAnchor promptAnchor)
        {
            if (!host.Round.PreviewInteraction(id, playerIndex))
                return;
            float distance = ((Vector2)transform.position - position).sqrMagnitude;
            if (distance <= interactionRange * interactionRange)
                nearbyTargets.Add(new TargetPreview(id, position, label, distance, promptAnchor));
        }

        /// <summary>Collects from the nearest currently valid target. Rejected attempts leave items unchanged.</summary>
        public bool TryInteract()
        {
            if (!Available)
                return false;
            FindFocus(); // Revalidate proximity and eligibility at execution, not just when drawing the prompt.
            if (focusedId == null)
            {
                RejectAction(host.Round.Snapshot.HeldItemFor(playerIndex) != null ? "Hands full — drop the held item first." : "No ingredient in reach.", RejectReason.HandsFull);
                return false;
            }
            bool accepted = host.Round.Interact(focusedId, playerIndex);
            FindFocus(); // Prompts reflect the committed ownership change in the same frame.
            return accepted;
        }

        /// <summary>Checks a placement and requests a drop. Blocked placement leaves the item held.</summary>
        public bool TryDrop()
        {
            if (!Available || host.Round.Snapshot.HeldItemFor(playerIndex) == null)
                return false;
            var held = host.Round.Snapshot.HeldItemFor(playerIndex);
            // Plates rest on counters: put it on the nearest free one, never on the floor.
            if (held is PlateItem && host.Round.HasCounters)
            {
                float reach = host.carrySettings != null ? host.carrySettings.counterReach : interactionRange;
                if (host.Round.TryFindFreeCounter(transform.position.x, transform.position.y, reach, out float cx, out float cy)
                    && host.Round.Drop(cx, cy, true, playerIndex))
                {
                    FindFocus();
                    return true;
                }
                if (host.carrySettings == null || !host.carrySettings.allowPlateOnFloor)
                {
                    RejectAction("Put the plate on a free counter.", RejectReason.NoFloorForPlate);
                    return false;
                }
            }
            float radius = host.GetWorldSize(held) * 0.5f;
            Vector2 direction = movement.IsFacingRight ? Vector2.right : Vector2.left;
            bool clear = KitchenDropPlacement.TryFind(transform, radius, direction, dropDistance, dropObstacles, out Vector2 placement);
            // World items have no colliders, so compare their sizes separately to prevent overlapping drops.
            foreach (var world in host.Round.Snapshot.WorldItems)
            {
                float separation = radius + host.GetWorldSize(world.Item) * 0.5f;
                if (Vector2.Distance(placement, new Vector2(world.X, world.Y)) < separation)
                    clear = false;
            }
            // Rest the drawn artwork on the floor instead of hovering above it.
            if (clear)
                placement.y = KitchenDropPlacement.SnapToGround(transform, placement, host.GetVisibleHalfHeight(held, radius), dropObstacles);
            bool accepted = host.Round.Drop(placement.x, placement.y, clear, playerIndex);
            if (!accepted)
                RejectAction("Drop blocked — move to a clear space.", RejectReason.NoTarget);
            FindFocus();
            return accepted;
        }

        /// <summary>Knock the held item onto reachable ground, preserving the same plate and contents.</summary>
        public bool DropFromPush(float direction)
        {
            if (host == null || host.Round == null || !host.Round.IsPlaying) return false;
            var held = host.Round.Snapshot.HeldItemFor(playerIndex);
            if (held == null) return false;

            float halfHeight = host.GetVisibleHalfHeight(held, host.GetWorldSize(held) * 0.5f);
            Vector2 origin = transform.position;
            foreach (float offset in new[] { direction * 0.85f, -direction * 0.85f, 0f })
            {
                Vector2 start = origin + new Vector2(offset, 0.1f);
                bool blocked = false;
                foreach (var hit in Physics2D.LinecastAll(origin, start, dropObstacles))
                    if (IsDropSurface(hit.collider)) { blocked = true; break; }
                if (blocked) continue;
                foreach (var hit in Physics2D.RaycastAll(start, Vector2.down, 20f, dropObstacles))
                {
                    if (!IsDropSurface(hit.collider)) continue;
                    Vector2 position = hit.point + Vector2.up * (halfHeight + 0.02f);
                    bool occupied = false;
                    foreach (var world in host.Round.Snapshot.WorldItems)
                        if (Vector2.Distance(position, new Vector2(world.X, world.Y)) < 0.35f) { occupied = true; break; }
                    if (!occupied) return host.Round.Drop(position.x, position.y, true, playerIndex);
                    break;
                }
            }

            if (host.Round.TryFindFreeCounter(origin.x, origin.y, float.MaxValue, out float x, out float y))
                return host.Round.Drop(x, y, true, playerIndex);
            return host.Round.Drop(origin.x, origin.y, true, playerIndex);
        }

        private static bool IsDropSurface(Collider2D collider) => collider != null && !collider.isTrigger
            && collider.GetComponentInParent<PlayerMovement>() == null;

        /// <summary>Why the last command was refused, for icon feedback.</summary>
        public enum RejectReason { HandsFull, PlateFull, NoTarget, NoFloorForPlate }

        /// <summary>An available command was rejected; independent of prompt visibility.</summary>
        public event Action ActionRejected;
        /// <summary>Same event with the reason attached.</summary>
        public event Action<RejectReason> ActionRejectedWithReason;

        private void RejectAction(string message, RejectReason reason = RejectReason.NoTarget)
        {
            feedback = message;
            feedbackUntil = Time.unscaledTime + 2f;
            ActionRejected?.Invoke();
            ActionRejectedWithReason?.Invoke(reason);
        }

        private void OnGUI()
        {
            if (!showDebugOverlay || !showPrompts || host == null || host.Round == null || interact == null || drop == null)
                return;
            string dropKey = drop.GetBindingDisplayString();
            var held = host.Round.Snapshot.HeldItemFor(playerIndex);
            string message = held != null
                ? "Holding: " + host.GetDisplayName(held) + "  |  [" + dropKey + "] Drop"
                : "Approach an ingredient box or dropped item.";
            GUI.Box(new Rect(15, 15, 540, 36), message);
            if (Time.unscaledTime < feedbackUntil)
                GUI.Box(new Rect(15, 55, 540, 30), feedback);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactionRange);
        }
    }
}
