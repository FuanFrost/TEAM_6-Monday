using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CookingGame.Editor
{
    public static class RoundScoringValidation
    {
        [MenuItem("Tools/Kitchen/Validate Timer and Scoring")]
        public static void Validate()
        {
            ValidateClock();
            ValidateScore();
            ValidateDeadline();
            ValidateVersusScore();
            ExpectInvalid(() => new RoundRules(0));
            ExpectInvalid(() => new RoundRules(float.NaN));
            ExpectInvalid(() => new ScoringRules(multiplierThresholds: new[] { 0, 2, 2 }));
            ExpectInvalid(() => new ScoringRules.TimeBonusBand(2f, 1));
            Check(RoundHud.FormatTime(60.1f) == "01:01" && RoundHud.FormatTime(0) == "00:00", "Timer rounds up without going negative");
            Debug.Log("Timer/scoring validation passed: countdown, pause/resume, time rewards, streak thresholds/cap/reset, deadline precedence, results freeze, penalty restoration, restart defaults, input guards and invalid tuning.");
        }

        [MenuItem("Tools/Kitchen/Validate Live Timer and Scoring")]
        public static void ValidateLive()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode in TestScene first. This check restarts and exercises the current round.");
            var host = UnityEngine.Object.FindFirstObjectByType<KitchenRoundHost>();
            var hud = UnityEngine.Object.FindFirstObjectByType<RoundHud>();
            Check(host != null && hud != null && hud.host == host, "Canvas HUD is wired to the scene host");
            host.RestartRound();
            var round = host.Round;
            if (round.Snapshot.CountdownSeconds > 0) round.Tick(round.Snapshot.CountdownSeconds);
            Check(round.IsPlaying, "Countdown starts gameplay in scene");
            ServeScene(host);
            long first = host.roundSettings.Build().Scoring.Reward(1, 1);
            Check(round.Snapshot.Score == first && round.Snapshot.LastReward == first, "Scene first-order score uses designer rules");
            ActivateSceneCustomer(host);
            round.Tick(host.serviceSettings.patience * 0.5f);
            ServeScene(host);
            long second = host.roundSettings.Build().Scoring.Reward(2, 0.5f);
            Check(round.Snapshot.Score == first + second && round.Snapshot.LastReward == second, "Scene slower second order uses time bonus and streak multiplier");
            hud.Present(round.Snapshot);
            Check(hud.scoreText.text.Contains((first + second).ToString()), "Canvas displays authoritative score");
            ActivateSceneCustomer(host);
            round.Interact(PlateId(round));
            round.Interact(host.submissionStation.targetId);
            Check(round.Snapshot.Score == first + second && round.Snapshot.Streak == 0 && Input.GameInput.IsPenaltyActive, "Scene failure keeps points, resets streak and swaps controls");
            host.PauseRound();
            float time = round.Snapshot.RemainingSeconds;
            round.Tick(1);
            Check(round.Snapshot.RemainingSeconds == time, "Scene pause freezes timer");
            host.ResumeRound();
            round.Tick(round.Snapshot.RemainingSeconds + 1);
            hud.Present(round.Snapshot);
            Check(round.Snapshot.Phase == RoundPhase.Results && hud.timerText.text == "Time 00:00"
                && round.Snapshot.Score == first + second && !Input.GameInput.IsPenaltyActive, "Round end shows final score/time and restores controls");
            host.RestartRound();
            hud.Present(host.Round.Snapshot);
            Check(host.Round.Snapshot.Score == 0 && host.Round.Snapshot.FailedOrders == 0
                && host.Round.Snapshot.CompletedOrders == 0 && host.Round.Snapshot.RemainingSeconds == host.roundSettings.roundDurationSeconds,
                "Scene restart resets score, counts and timer");
            Debug.Log($"Live timer/scoring checks passed: rewards +{first}/+{second}, HUD, failure, pause, results and restart.");
        }

        private static void ActivateSceneCustomer(KitchenRoundHost host)
        {
            host.Round.Tick(host.serviceSettings.advanceDelay + host.serviceSettings.initialArrivalInterval + 0.1f);
            var front = host.Round.Snapshot.Customers.Single(c => c.QueuePosition == 0);
            host.Round.CustomerArrived(front.CustomerId);
            Check(host.Round.Snapshot.ActiveOrder != null, "Scene customer activates");
        }

        private static void ServeScene(KitchenRoundHost host)
        {
            var round = host.Round;
            string plate = PlateId(round);
            foreach (string ingredient in round.Snapshot.ActiveOrder.Recipe)
            {
                var dispenser = host.dispensers.First(d => d.ingredient.ingredientId == ingredient);
                Check(round.Interact(dispenser.targetId) && round.Interact(plate), "Scene assembles correct recipe");
            }
            Check(round.Interact(plate) && round.Interact(host.submissionStation.targetId), "Scene serves correct plate");
        }

        private static KitchenRound Create(RoundRules rules) => new KitchenRound(
            new Dictionary<string, string> { { "apple", "apple" }, { "carrot", "carrot" } },
            sandwich: new SandwichRecipeConfig(new[] { "apple", "carrot" }),
            service: new CustomerServiceConfig(patience: 10f, advanceDelay: 0f, initialArrivalInterval: 0.1f), rules: rules);

        private static void ValidateClock()
        {
            var round = Create(new RoundRules(20, 3));
            Check(round.Snapshot.Phase == RoundPhase.Countdown && round.Snapshot.ActiveOrder == null, "Countdown precedes order activation");
            Check(!round.Interact("apple"), "Countdown blocks commands");
            round.Tick(1);
            Check(round.Snapshot.CountdownSeconds == 2 && round.Snapshot.RemainingSeconds == 20, "Countdown does not consume round time");
            round.Pause();
            var paused = round.Snapshot;
            Check(!round.Tick(100) && ReferenceEquals(paused, round.Snapshot), "Pause freezes countdown");
            round.Resume();
            round.Tick(3);
            Check(round.IsPlaying && round.Snapshot.RemainingSeconds == 19 && round.Snapshot.ActiveOrder.RemainingPatience == 9, "Countdown overshoot advances only playable remainder");
            round.Pause();
            paused = round.Snapshot;
            Check(!round.Tick(1) && ReferenceEquals(paused, round.Snapshot) && !round.Interact("apple"), "Playing pause freezes time/patience/commands");
            round.Resume();
            round.Tick(19);
            Check(round.Snapshot.Phase == RoundPhase.Results && round.Snapshot.RemainingSeconds == 0, "Duration ends round");
            var results = round.Snapshot;
            Check(!round.Tick(100) && !round.Interact("apple") && !round.Drop(0, 0, true)
                && !round.Pause() && !round.CustomerArrived("customer-2") && ReferenceEquals(results, round.Snapshot), "Results freeze commands and timers");
            Check(round.Snapshot.WorldItems.Count(w => w.Item is PlateItem) == 1, "End retains one plate");
            var restarted = Create(new RoundRules(20, 3));
            Check(restarted.Snapshot.Score == 0 && restarted.Snapshot.CompletedOrders == 0 && restarted.Snapshot.FailedOrders == 0
                && !restarted.Snapshot.PenaltyActive && restarted.Snapshot.RemainingSeconds == 20, "Fresh round resets all totals/time/penalty");
        }

        private static void ValidateScore()
        {
            var scoring = new ScoringRules(50, new[] { 0, 2, 3 }, new[]
            {
                new ScoringRules.TimeBonusBand(0, 0), new ScoringRules.TimeBonusBand(0.5f, 7), new ScoringRules.TimeBonusBand(0.8f, 13)
            });
            Check(scoring.Reward(2, 0.8f) == 113 && scoring.Multiplier(100) == 3, "Explicit bonus-band boundary and multiplier cap");
            var round = Create(new RoundRules(200, scoring: scoring));
            Serve(round);
            Check(round.Snapshot.Score == 63 && round.Snapshot.LastReward == 63 && round.Snapshot.Multiplier == 1, "Fast first order receives authored time bonus");
            Check(!round.Interact("submission") && round.Snapshot.Score == 63, "Terminal order cannot score twice");
            ActivateNext(round);
            round.Tick(4);
            Serve(round);
            Check(round.Snapshot.Score == 170 && round.Snapshot.LastReward == 107 && round.Snapshot.Multiplier == 2, "Second streak threshold and mid-patience bonus");
            ActivateNext(round);
            round.Tick(7);
            Serve(round);
            Check(round.Snapshot.Score == 320 && round.Snapshot.LastReward == 150 && round.Snapshot.Multiplier == 3, "Slower delivery gets less bonus");
            ActivateNext(round);
            string plate = PlateId(round);
            round.Interact(plate);
            round.Interact("submission");
            Check(round.Snapshot.Score == 320 && round.Snapshot.Streak == 0 && round.Snapshot.Multiplier == 1 && round.Snapshot.FailedOrders == 1, "Failure resets streak without point deduction");
            ActivateNext(round);
            Serve(round);
            Check(round.Snapshot.Score == 383 && round.Snapshot.CompletedOrders == 4 && !round.Snapshot.PenaltyActive, "Success after failure starts at x1 and restores bindings eligibility");
            var multipliedTip = new ScoringRules(50, new[] { 0, 2 }, new[] { new ScoringRules.TimeBonusBand(0, 7) }, true);
            Check(multipliedTip.Reward(2, 1) == 114, "Designer can choose multiplier application");
        }

        private static void ValidateVersusScore()
        {
            var round = Create(new RoundRules(200));
            round.ConfigureCoop(2f, 2f);
            ServeAs(round, 1);
            var s = round.Snapshot;
            Check(s.ScoreFor(1).Score > 0 && s.ScoreFor(1).Streak == 1 && s.ScoreFor(0).Score == 0 && s.Score == 0,
                "Versus: the player who delivers gets the points, the other keeps zero");
            ActivateNext(round);
            round.Interact(FirstPlateId(round), 0);
            round.Interact("submission", 0);
            s = round.Snapshot;
            Check(s.ScoreFor(0).FailedOrders == 1 && s.ScoreFor(1).FailedOrders == 0 && s.ScoreFor(1).Streak == 1,
                "Versus: a wrong delivery only breaks the streak of the player who made it");
            ActivateNext(round);
            round.Tick(11);
            s = round.Snapshot;
            Check(s.ScoreFor(0).Streak == 0 && s.ScoreFor(1).Streak == 0 && s.ScoreFor(1).FailedOrders == 1 && s.ScoreFor(1).Score > 0,
                "Versus: an expired order resets both streaks but keeps the points");
        }

        private static string FirstPlateId(KitchenRound round) => round.Snapshot.WorldItems.First(w => w.Item is PlateItem).Item.InstanceId;
        private static void ServeAs(KitchenRound round, int player)
        {
            string plate = FirstPlateId(round);
            foreach (string ingredient in round.Snapshot.ActiveOrder.Recipe)
                Check(round.Interact(ingredient, player) && round.Interact(plate, player), "Versus: assemble recipe");
            Check(round.Interact(plate, player) && round.Interact("submission", player), "Versus: correct delivery accepted");
        }

        private static void ValidateDeadline()
        {
            var round = Create(new RoundRules(10)); // Patience also ten: round end wins the tie.
            round.Tick(100);
            Check(round.Snapshot.Phase == RoundPhase.Results && round.Snapshot.FailedOrders == 0
                && round.Snapshot.ActiveOrder == null && !round.Snapshot.PenaltyActive, "Round end cancels order without a failure penalty");
            Check(round.Snapshot.Outcomes.Count(o => o.Kind == KitchenOutcomeKind.RoundEnded) == 1, "RoundEnded occurs once");
            round = Create(new RoundRules(12));
            round.Tick(10.1f);
            Check(round.Snapshot.PenaltyActive && round.Snapshot.FailedOrders == 1, "Pre-deadline expiration is a genuine failure");
            round.Tick(2);
            Check(!round.Snapshot.PenaltyActive && round.Snapshot.FailedOrders == 1
                && round.Snapshot.Outcomes.Any(o => o.Kind == KitchenOutcomeKind.PenaltyRestored), "Results restore penalty without another failure");
            var small = Create(new RoundRules(12));
            for (int i = 0; i < 48; i++) small.Tick(0.25f);
            Check(small.Snapshot.RemainingSeconds == round.Snapshot.RemainingSeconds && small.Snapshot.FailedOrders == round.Snapshot.FailedOrders, "Large and partitioned ticks agree");
        }

        private static string PlateId(KitchenRound round) => round.Snapshot.WorldItems.Single(w => w.Item is PlateItem).Item.InstanceId;
        private static void Serve(KitchenRound round)
        {
            string plate = PlateId(round);
            foreach (string ingredient in round.Snapshot.ActiveOrder.Recipe)
                Check(round.Interact(ingredient) && round.Interact(plate), "Assemble recipe");
            Check(round.Interact(plate) && round.Interact("submission"), "Correct delivery accepted");
        }

        private static void ActivateNext(KitchenRound round)
        {
            round.Tick(0.11f);
            var front = round.Snapshot.Customers.Single(c => c.QueuePosition == 0);
            round.CustomerArrived(front.CustomerId);
            Check(round.Snapshot.ActiveOrder != null, "Front customer activates");
        }

        private static void ExpectInvalid(Action action)
        {
            try { action(); } catch (ArgumentException) { return; }
            throw new InvalidOperationException("Invalid round/scoring tuning was accepted.");
        }

        private static void Check(bool result, string message)
        {
            if (!result) throw new InvalidOperationException("Round validation failed: " + message);
        }
    }
}
