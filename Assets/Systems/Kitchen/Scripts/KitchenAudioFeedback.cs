using Ami.BroAudio;
using GameAudio;
using UnityEngine;

namespace CookingGame
{
    /// <summary>Consumes every committed snapshot, including multiple commands in one frame.</summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-50)]
    public sealed class KitchenAudioFeedback : MonoBehaviour
    {
        [Tooltip("Round to observe. Independent of the player/input object; this observer can live on any scene object.")]
        public KitchenRoundHost host;
        [Tooltip("Optional rejection-event source. Leave empty for round-only audio (no input dependency).")]
        public KitchenInteraction interaction;
        public SoundID pickup, drop, deposit, rejected;
        public SoundID newOrder, orderCompleted, incorrectDelivery, orderExpired, plateRespawned, patienceWarning;
        [Min(0f)] public float rejectionCooldown = 0.15f;
        private KitchenInteraction subscribedInteraction;
        private KitchenRound round;
        private KitchenSnapshot previous;
        private float nextRejection;

        private void OnEnable()
        {
            nextRejection = 0f;
            RefreshSubscriptions();
        }

        // Only lifecycle references are polled, never snapshots/outcomes. This also
        // handles late host initialization and replacement without owning either source.
        private void Update() => RefreshSubscriptions();

        private void RefreshSubscriptions()
        {
            if (subscribedInteraction != interaction)
            {
                if (subscribedInteraction != null) subscribedInteraction.ActionRejected -= OnRejected;
                subscribedInteraction = interaction;
                if (subscribedInteraction != null) subscribedInteraction.ActionRejected += OnRejected;
            }

            var nextRound = host != null && host.isActiveAndEnabled ? host.Round : null;
            if (ReferenceEquals(round, nextRound)) return;
            if (round != null) round.SnapshotChanged -= Present;
            round = nextRound;
            previous = round?.Snapshot; // Baseline, never replay transfers/results on attachment.
            if (round != null) round.SnapshotChanged += Present;
        }

        private void OnDisable()
        {
            if (subscribedInteraction != null) subscribedInteraction.ActionRejected -= OnRejected;
            subscribedInteraction = null;
            if (round != null) round.SnapshotChanged -= Present;
            round = null;
            previous = null;
        }

        private void OnRejected()
        {
            if (Time.unscaledTime < nextRejection) return;
            nextRejection = Time.unscaledTime + rejectionCooldown;
            Play(rejected);
        }

        private void Present(KitchenSnapshot current)
        {
            bool served = false;
            foreach (var outcome in current.Outcomes)
            {
                switch (outcome.Kind)
                {
                    case KitchenOutcomeKind.OrderCompleted:
                        Play(orderCompleted);
                        served = true;
                        break;
                    case KitchenOutcomeKind.OrderFailed:
                        bool expired = outcome.FailureReason == OrderFailureReason.Expiration;
                        Play(expired ? orderExpired : incorrectDelivery);
                        served |= !expired;
                        break;
                    case KitchenOutcomeKind.PlateRespawned:
                        Play(plateRespawned);
                        break;
                }
            }
            if (previous.HeldItem == null && current.HeldItem != null) Play(pickup);
            else if (previous.HeldItem != null && current.HeldItem == null && !served)
            {
                bool placedInWorld = false;
                foreach (var item in current.WorldItems)
                    placedInWorld |= item.Item.InstanceId == previous.HeldItem.InstanceId;
                Play(placedInWorld ? drop : deposit);
            }

            var order = current.ActiveOrder;
            if (order != null)
            {
                if (previous.ActiveOrder?.OrderId != order.OrderId) Play(newOrder);
                else if (order.Mood == CustomerMood.Angry && previous.ActiveOrder.Mood != CustomerMood.Angry)
                    Play(patienceWarning);
            }
            previous = current;
        }

        private static void Play(SoundID sound)
        {
            FeedbackAudio.Play(sound);
        }
    }
}
