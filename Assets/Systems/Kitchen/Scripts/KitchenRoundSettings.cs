using System;
using UnityEngine;

namespace CookingGame
{
    [CreateAssetMenu(menuName = "Cooking Game/Round and Scoring Settings")]
    public sealed class KitchenRoundSettings : ScriptableObject
    {
        [Header("Round clock")]
        [Tooltip("Playable round length in seconds, excluding countdown and pauses. Read when starting/restarting a round.")]
        [Min(0.1f)] public float roundDurationSeconds = 180f;
        [Tooltip("Get-ready time before gameplay. Zero starts immediately. Patience and round time do not advance during countdown.")]
        [Min(0f)] public float countdownSeconds = 3f;

        [Header("Project scoring tuning — NOT verified Overcooked rules")]
        [Tooltip("Base points per correct order. Incorrect/expired orders never deduct points.")]
        [Min(1)] public int baseReward = 100;
        [Tooltip("Consecutive successes needed for x1, x2, etc. Start at 0; strictly increasing. Failure resets to x1. Last entry is the multiplier cap.")]
        public int[] multiplierSuccessThresholds = { 0, 2, 4, 6 };
        [Tooltip("Sorted patience-fraction thresholds. Select the highest reached bonus; these are designer-authored project values, not official Overcooked rules.")]
        public TimeBonusBand[] timeBonusBands =
        {
            new TimeBonusBand { minimumPatienceFraction = 0f, bonus = 0 },
            new TimeBonusBand { minimumPatienceFraction = 0.33f, bonus = 10 },
            new TimeBonusBand { minimumPatienceFraction = 0.66f, bonus = 20 }
        };
        [Tooltip("Off: base x multiplier + time bonus. On: (base + time bonus) x multiplier. This is project tuning, not a claim about Overcooked scoring.")]
        public bool multiplyTimeBonus;

        [Serializable]
        public struct TimeBonusBand
        {
            [Range(0, 1)] public float minimumPatienceFraction;
            [Min(0)] public int bonus;
        }

        public RoundRules Build()
        {
            if (timeBonusBands == null) throw new ArgumentException(name + ": Time Bonus Bands cannot be null.");
            var bands = new ScoringRules.TimeBonusBand[timeBonusBands.Length];
            for (int i = 0; i < bands.Length; i++)
                bands[i] = new ScoringRules.TimeBonusBand(timeBonusBands[i].minimumPatienceFraction, timeBonusBands[i].bonus);
            return new RoundRules(roundDurationSeconds, countdownSeconds,
                new ScoringRules(baseReward, multiplierSuccessThresholds, bands, multiplyTimeBonus));
        }
    }
}
