using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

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
        public TMP_Text barkText;
        public YarnProject barkProject;
        [Min(0.5f)] public float barkSeconds = 3.5f;
        [Min(0.1f)] public float movementSpeed = 4f;
        public float wiggleAmplitude = 0.07f;
        public float wiggleFrequency = 10f;
        [Tooltip("Maximum side-to-side body rotation in degrees while walking. The order card does not rotate.")]
        [Range(0f, 30f)] public float waddleAngle = 8f;
        private float phase;
        private bool bodyInitialized;
        private Vector3 restingBodyPosition;
        private Quaternion restingBodyRotation;
        private string previousOrder;
        private bool departing;
        private bool reminded;
        private float barkRemaining;
        public string NewBark { get; private set; }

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

        public bool Present(KitchenCustomer customer, KitchenOrder order, Vector3 destination, KitchenRoundHost host,
            float deltaTime, bool showWorldBark = true)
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
            PresentBark(customer, isActive ? order : null, deltaTime, showWorldBark);
            return arrived && (!customer.IsDeparting || barkRemaining <= 0f);
        }

        private void PresentBark(KitchenCustomer customer, KitchenOrder order, float deltaTime, bool showWorldBark)
        {
            NewBark = null;
            if (barkProject == null || barkProject.baseLocalization == null) return;
            barkRemaining = Mathf.Max(0f, barkRemaining - deltaTime);
            string lineId = null;
            if (customer.IsDeparting && !departing)
            {
                departing = true;
                lineId = customer.DepartureReason switch
                {
                    OrderFailureReason.IncorrectDelivery => "wrong",
                    OrderFailureReason.Expiration => "expired",
                    _ => "correct"
                };
            }
            else if (order != null && order.OrderId != previousOrder)
            {
                previousOrder = order.OrderId;
                reminded = false;
                lineId = QuestionFor(order);
            }
            else if (order != null && order.Mood == CustomerMood.Angry && !reminded)
            {
                reminded = true;
                lineId = "wait";
            }

            if (lineId != null)
            {
                int variants = order == null || lineId == "wait" ? 3 : 2;
                int variant = (StringComparer.Ordinal.GetHashCode(customer.CustomerId) & int.MaxValue) % variants;
                string key = "line:cookery-" + lineId;
                var localization = barkProject.baseLocalization;
                string alternate = variant == 0 ? null : localization.GetLocalizedString(key + "-" + (variant + 1));
                NewBark = string.IsNullOrEmpty(alternate) ? localization.GetLocalizedString(key) : alternate;
                barkRemaining = string.IsNullOrEmpty(NewBark) ? 0f : barkSeconds;
                if (barkText != null && showWorldBark) barkText.text = NewBark;
            }
            if (barkText != null) barkText.gameObject.SetActive(showWorldBark && barkRemaining > 0f);
        }

        private static string QuestionFor(KitchenOrder order)
        {
            foreach (string ingredient in order.Recipe)
                switch (ingredient)
                {
                    case "cheese": case "fish": case "potato": case "egg": case "orange":
                    case "pizza": case "apple": return ingredient;
                }
            return order.OrderId.EndsWith("1", StringComparison.Ordinal) || order.OrderId.EndsWith("3", StringComparison.Ordinal)
                ? "order1" : "order2";
        }
    }
}
