using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CookingGame
{
    /// <summary>Read-only pool for unique random picks; only the matching first/last slots repeat.</summary>
    public sealed class SandwichRecipeConfig
    {
        public ReadOnlyCollection<string> IngredientPool { get; }

        public SandwichRecipeConfig(IEnumerable<string> ingredientPool)
        {
            if (ingredientPool == null) throw new ArgumentNullException(nameof(ingredientPool));
            var pool = new List<string>();
            foreach (string id in ingredientPool)
            {
                if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Sandwich pool contains an empty ingredient ID.");
                if (!pool.Contains(id)) pool.Add(id);
            }
            IngredientPool = pool.AsReadOnly();
        }
    }

    internal sealed class SandwichRecipeGenerator
    {
        private readonly List<string> pool = new List<string>();
        private readonly Random random;

        internal SandwichRecipeGenerator(SandwichRecipeConfig config, IEnumerable<string> availableIngredients, int capacity, int seed)
        {
            var available = new HashSet<string>(availableIngredients, StringComparer.Ordinal);
            foreach (string id in config.IngredientPool)
                if (available.Contains(id)) pool.Add(id);
            if (pool.Count < 2 || capacity < 5)
                throw new ArgumentException("Sandwich needs at least two distinct available pool ingredients and plate capacity of at least five.");
            random = new Random(seed);
        }

        internal List<string> Generate()
        {
            int count = random.Next(1, Math.Min(3, pool.Count - 1) + 1);
            var choices = new List<string>(pool);
            int index = random.Next(choices.Count);
            string outerIngredient = choices[index];
            choices.RemoveAt(index);
            var recipe = new List<string> { outerIngredient };
            for (int i = 0; i < count; i++)
            {
                index = random.Next(choices.Count);
                recipe.Add(choices[index]);
                choices.RemoveAt(index);
            }
            recipe.Add(outerIngredient);
            return recipe;
        }
    }

    public sealed class KitchenOrder
    {
        public string OrderId { get; }
        public ReadOnlyCollection<string> Recipe { get; }
        public string CustomerId { get; }
        public float RemainingPatience { get; }
        public float TotalPatience { get; }
        public CustomerMood Mood { get; }

        internal KitchenOrder(string orderId, IList<string> recipe, string customerId = "customer-1", float remainingPatience = 60f,
            float totalPatience = 60f, CustomerMood mood = CustomerMood.Happy)
        {
            OrderId = orderId;
            CustomerId = customerId;
            RemainingPatience = remainingPatience;
            TotalPatience = totalPatience;
            Mood = mood;
            Recipe = new List<string>(recipe).AsReadOnly();
        }
    }
}
