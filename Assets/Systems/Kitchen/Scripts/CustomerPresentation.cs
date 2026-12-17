using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>Moves the root; only the body bobs and waddles, so the recipe remains upright.</summary>
    public sealed class CustomerPresentation : MonoBehaviour
    {
        [Tooltip("Image stretched to the Body Bounds rectangle. Preserve Aspect is enabled when assigning a customer sprite.")]
        public Image bodyImage;
        [Tooltip("Draw each distinct sprite once before refilling the pool. Duplicate entries are ignored; the first draw of a new pool cannot repeat the previous sprite.")]
        public Sprite[] customerSprites = Array.Empty<Sprite>();
        public SpriteRenderer emoji;
        public Sprite happyEmoji;
        public Sprite neutralEmoji;
        public Sprite angryEmoji;
        public OrderCardPresentation orderCard;
        [Min(0.1f)] public float movementSpeed = 4f;
        public float wiggleAmplitude = 0.07f;
        public float wiggleFrequency = 10f;
        [Tooltip("Maximum side-to-side body rotation in degrees while walking. The order card does not rotate.")]
        [Range(0f, 30f)] public float waddleAngle = 8f;
        private float phase;
        private bool bodyInitialized;
        private Vector3 restingBodyPosition;
        private Quaternion restingBodyRotation;

        public void ValidateConfiguration()
        {
            if (customerSprites == null || customerSprites.Length == 0)
                throw new InvalidOperationException("Customer prefab needs at least one sprite in Customer Sprites.");
            foreach (var sprite in customerSprites)
                if (sprite == null) throw new InvalidOperationException("Customer prefab contains an unassigned Customer Sprites entry.");
            if (bodyImage == null || emoji == null || happyEmoji == null || neutralEmoji == null || angryEmoji == null
                || orderCard == null || orderCard.plateView == null || orderCard.plateView.contents == null
                || orderCard.plateView.ingredientPrefab == null || movementSpeed <= 0f)
                throw new InvalidOperationException("Customer prefab needs a body Image, emoji artwork, a nested Plate recipe preview and positive movement speed.");
        }

        public AppearancePool CreateAppearancePool(System.Random random) => new AppearancePool(customerSprites, random);

        // One pool per prefab per line: customers share a cycle without changing the prefab asset.
        public sealed class AppearancePool
        {
            private readonly Sprite[] sprites;
            private readonly System.Random random;
            private readonly List<Sprite> remaining = new List<Sprite>();
            private Sprite previous;

            internal AppearancePool(Sprite[] sprites, System.Random random)
            {
                this.sprites = sprites;
                this.random = random;
            }

            public void ApplyTo(CustomerPresentation customer)
            {
                if (remaining.Count == 0)
                    foreach (var sprite in sprites)
                        if (!remaining.Contains(sprite)) remaining.Add(sprite);
                int excluded = remaining.Count > 1 ? remaining.IndexOf(previous) : -1;
                int index = random.Next(remaining.Count - (excluded >= 0 ? 1 : 0));
                if (excluded >= 0 && index >= excluded) index++;
                previous = remaining[index];
                remaining.RemoveAt(index);
                customer.bodyImage.sprite = previous;
                customer.bodyImage.preserveAspect = true;
            }
        }

        public bool Present(KitchenCustomer customer, KitchenOrder order, Vector3 destination, KitchenRoundHost host, float deltaTime)
        {
            var body = bodyImage.rectTransform;
            if (!bodyInitialized)
            {
                restingBodyPosition = body.localPosition;
                restingBodyRotation = body.localRotation;
                bodyInitialized = true;
            }
            transform.position = Vector3.MoveTowards(transform.position, destination, movementSpeed * deltaTime);
            bool arrived = Vector3.Distance(transform.position, destination) <= 0.001f;
            phase += deltaTime;
            float sway = arrived ? 0f : Mathf.Sin(phase * wiggleFrequency);
            float unitsPerPixel = body.parent != null ? body.parent.TransformVector(Vector3.up).magnitude : 1f;
            body.localPosition = restingBodyPosition + Vector3.up * (sway * wiggleAmplitude / Mathf.Max(0.001f, unitsPerPixel));
            body.localRotation = restingBodyRotation * Quaternion.Euler(0f, 0f, sway * waddleAngle);
            bool isActive = order != null && order.CustomerId == customer.CustomerId;
            CustomerMood mood = isActive ? order.Mood : customer.Mood;
            emoji.sprite = mood == CustomerMood.Angry ? angryEmoji : mood == CustomerMood.Neutral ? neutralEmoji : happyEmoji;
            emoji.enabled = isActive || customer.IsDeparting;
            orderCard.Present(isActive ? order : null, host);
            return arrived;
        }
    }
}
