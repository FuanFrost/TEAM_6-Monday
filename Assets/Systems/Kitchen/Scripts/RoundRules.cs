using System;
using System.Collections.Generic;

namespace CookingGame
{
    public enum RoundPhase { Countdown, Playing, Paused, Results }

    /// <summary>Designer-authored prototype tuning, NOT verified Overcooked scoring rules.</summary>
    public sealed class ScoringRules
    {
        public readonly struct TimeBonusBand
        {
            public readonly float MinimumPatience;
            public readonly int Bonus;
            public TimeBonusBand(float minimumPatience, int bonus)
            {
                if (float.IsNaN(minimumPatience) || float.IsInfinity(minimumPatience)
                    || minimumPatience < 0 || minimumPatience > 1 || bonus < 0)
                    throw new ArgumentException("Scoring time bands need patience fractions in [0,1] and nonnegative bonuses.");
                MinimumPatience = minimumPatience;
                Bonus = bonus;
            }
        }

        private readonly int baseReward;
        private readonly int[] multiplierThresholds;
        private readonly TimeBonusBand[] timeBands;
        private readonly bool multiplyTimeBonus;

        public ScoringRules(int baseReward = 100, IEnumerable<int> multiplierThresholds = null,
            IEnumerable<TimeBonusBand> timeBands = null, bool multiplyTimeBonus = false)
        {
            if (baseReward <= 0) throw new ArgumentException("Scoring base reward must be positive.");
            this.baseReward = baseReward;
            this.multiplierThresholds = new List<int>(multiplierThresholds ?? new[] { 0, 2, 4, 6 }).ToArray();
            if (this.multiplierThresholds.Length == 0 || this.multiplierThresholds[0] != 0)
                throw new ArgumentException("Multiplier thresholds must start at zero (x1).");
            for (int i = 1; i < this.multiplierThresholds.Length; i++)
                if (this.multiplierThresholds[i] <= this.multiplierThresholds[i - 1])
                    throw new ArgumentException("Multiplier success thresholds must be strictly increasing.");
            this.timeBands = new List<TimeBonusBand>(timeBands ?? Array.Empty<TimeBonusBand>()).ToArray();
            for (int i = 1; i < this.timeBands.Length; i++)
                if (this.timeBands[i].MinimumPatience <= this.timeBands[i - 1].MinimumPatience
                    || this.timeBands[i].Bonus < this.timeBands[i - 1].Bonus)
                    throw new ArgumentException("Time bands must have increasing patience thresholds and nondecreasing bonuses.");
            this.multiplyTimeBonus = multiplyTimeBonus;
        }

        public int Multiplier(int consecutiveSuccesses)
        {
            int multiplier = 1;
            for (int i = 1; i < multiplierThresholds.Length; i++)
                if (consecutiveSuccesses >= multiplierThresholds[i]) multiplier = i + 1;
            return multiplier;
        }

        public long Reward(int consecutiveSuccesses, float remainingPatienceFraction)
        {
            int bonus = 0;
            foreach (var band in timeBands)
                if (remainingPatienceFraction >= band.MinimumPatience) bonus = band.Bonus;
            int multiplier = Multiplier(consecutiveSuccesses);
            return (long)baseReward * multiplier + (long)bonus * (multiplyTimeBonus ? multiplier : 1);
        }
    }

    public sealed class RoundRules
    {
        public float DurationSeconds { get; }
        public float CountdownSeconds { get; }
        public ScoringRules Scoring { get; }

        public RoundRules(float durationSeconds = 180f, float countdownSeconds = 0f, ScoringRules scoring = null)
        {
            if (float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds) || durationSeconds <= 0
                || float.IsNaN(countdownSeconds) || float.IsInfinity(countdownSeconds) || countdownSeconds < 0)
                throw new ArgumentException("Round duration must be positive and countdown nonnegative, in finite seconds.");
            DurationSeconds = durationSeconds;
            CountdownSeconds = countdownSeconds;
            Scoring = scoring ?? new ScoringRules();
        }
    }
}
