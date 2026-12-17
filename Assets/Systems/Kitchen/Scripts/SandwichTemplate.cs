using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookingGame
{
    [CreateAssetMenu(menuName = "Cooking Game/Sandwich Template")]
    public sealed class SandwichTemplate : ScriptableObject
    {
        [Tooltip("Choose one available ingredient for both ends and 1–3 distinct middle ingredients from the remaining pool. Only the matching ends repeat. Small pools use fewer middle slots; at least two available ingredients are required.")]
        public IngredientDefinition[] ingredientPool = Array.Empty<IngredientDefinition>();

        public SandwichRecipeConfig Build()
        {
            var ids = new List<string>();
            foreach (var ingredient in ingredientPool)
            {
                if (ingredient == null) throw new InvalidOperationException("Sandwich Template contains an unassigned pool entry.");
                ids.Add(ingredient.ingredientId);
            }
            return new SandwichRecipeConfig(ids);
        }
    }
}
