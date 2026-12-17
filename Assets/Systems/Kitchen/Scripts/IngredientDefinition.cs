using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Stores an ingredient's identity and artwork. Multiple boxes and items can use the same asset.
    /// Runtime item ownership is stored in KitchenRound, not in this shared asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Cooking Game/Ingredient")]
    public sealed class IngredientDefinition : ScriptableObject
    {
        [Tooltip("Unique ID used by gameplay, such as apple. Keep it unchanged after other content references it. Changing the display name does not require changing this ID.")]
        public string ingredientId;
        [Tooltip("Name shown on box labels and interaction prompts. Changing it updates those labels without changing the ingredient's identity.")]
        public string displayName;
        [Tooltip("Artwork used by the box icon and dropped item. Replacing it changes appearance, not gameplay identity or preparation. Required for collection.")]
        public Sprite worldSprite;
        [Tooltip("Optional artwork shown only while held. Leave empty to use World Sprite. Changing this does not change the box icon or dropped-item artwork.")]
        public Sprite followerSprite;
        [Tooltip("Size of the artwork's longest side, in world units before parent scaling. Larger values make items bigger and require more clear space for dropping. Smaller values allow closer placement.")]
        [Min(0.1f)] public float worldSize = 0.55f;
        [Tooltip("Color multiplied with the ingredient sprite on boxes, dropped items and the follower. White preserves the original colors; lower alpha makes it more transparent. Does not affect interaction.")]
        public Color tint = Color.white;

        /// <summary>Applies artwork and size to a view. Does not create, move or transfer an item.</summary>
        public void Present(SpriteRenderer renderer, bool held)
        {
            renderer.sprite = held && followerSprite != null ? followerSprite : worldSprite;
            renderer.color = tint;
            // Normalize by the sprite's longest side so different source image sizes use the same authored size.
            float extent = renderer.sprite != null
                ? Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y) : 1f;
            renderer.transform.localScale = Vector3.one * (worldSize / Mathf.Max(0.001f, extent));
        }
    }
}
