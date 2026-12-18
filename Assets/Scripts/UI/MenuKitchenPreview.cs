using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>Loops a silent ingredient run behind the title controls.</summary>
    public sealed class MenuKitchenPreview : MonoBehaviour
    {
        public Image redCook;
        public Image blueCook;
        public Image redTray;
        public Image blueTray;
        public Image redOrder;
        public Image blueOrder;
        public Sprite[] runFrames;
        public CoopSettings colors;
        public Vector2 redPickup = new Vector2(-5.2f, -2.55f);
        public Vector2 redWindow = new Vector2(-11.4f, -2.55f);
        public Vector2 bluePickup = new Vector2(7f, -2.55f);
        public Vector2 blueWindow = new Vector2(13f, -2.55f);
        public SpriteRenderer redPickupIcon;
        public SpriteRenderer bluePickupIcon;

        private const float PickupStart = .32f;
        private const float ReturnStart = .38f;
        private const float ReturnEnd = .72f;
        private const float DeliveryEnd = .75f;
        private const float HandReach = .85f;

        private RectTransform area;
        private Camera worldCamera;

        private void Awake()
        {
            area = (RectTransform)transform;
            worldCamera = Camera.main;
        }

        private void Update()
        {
            if (worldCamera == null) return;
            if (colors != null)
            {
                if (redCook != null) redCook.color = colors.player1Tint;
                if (blueCook != null) blueCook.color = colors.player2Tint;
            }
            float time = Time.unscaledTime;
            Pose(redCook, redTray, redOrder, Mathf.Repeat(time, 8f) / 8f, redPickup, redWindow, redPickupIcon);
            Pose(blueCook, blueTray, blueOrder, Mathf.Repeat(time + 2.3f, 8f) / 8f, bluePickup, blueWindow, bluePickupIcon);
        }

        private void OnDisable()
        {
            if (redPickupIcon != null) redPickupIcon.enabled = true;
            if (bluePickupIcon != null) bluePickupIcon.enabled = true;
        }

        private void Pose(Image cook, Image tray, Image order, float phase, Vector2 pickup, Vector2 window,
            SpriteRenderer pickupIcon)
        {
            if (cook == null) return;
            Vector2 source = pickupIcon != null ? (Vector2)pickupIcon.transform.position : pickup;
            float side = Mathf.Sign(window.x - source.x);
            if (pickupIcon != null) pickup.x = source.x + side * HandReach;
            bool returning = phase >= ReturnStart;
            bool moving = phase < PickupStart || returning && phase < ReturnEnd;
            float walk = returning ? 1f - Mathf.InverseLerp(ReturnStart, ReturnEnd, phase) : Mathf.InverseLerp(0f, PickupStart, phase);
            float facing = returning ? side : -side;
            bool carrying = phase >= PickupStart && phase < DeliveryEnd;
            Vector2 position = Vector2.Lerp(window, pickup, walk);
            Place(cook, position, 2.5f);
            cook.rectTransform.localScale = new Vector3(facing, 1f, 1f);
            if (runFrames != null && runFrames.Length > 0)
                cook.sprite = runFrames[moving ? (int)(phase * 80f) % runFrames.Length : 0];
            if (tray != null)
            {
                if (pickupIcon != null && tray.sprite != pickupIcon.sprite) tray.sprite = pickupIcon.sprite;
                tray.enabled = carrying && tray.sprite != null;
                Vector2 hand = position + new Vector2(facing * HandReach, .05f);
                float lift = pickupIcon != null ? Mathf.InverseLerp(PickupStart, ReturnStart, phase) : 1f;
                if (tray.enabled) Place(tray, Vector2.Lerp(source, hand, lift), Mathf.Lerp(.55f, .8f, lift));
            }
            if (pickupIcon != null) pickupIcon.enabled = tray == null || !tray.enabled || phase >= .48f;
            if (order != null)
            {
                if (pickupIcon != null && order.sprite != pickupIcon.sprite) order.sprite = pickupIcon.sprite;
                order.enabled = order.sprite != null && (phase < DeliveryEnd || phase > .92f);
                Place(order, window + new Vector2(side * 3.6f, 1.9f), .85f);
            }
        }

        private void Place(Image image, Vector2 worldPosition, float worldSize)
        {
            var rect = image.rectTransform;
            Vector2 screen = worldCamera.WorldToScreenPoint(worldPosition);
            Vector2 screenTop = worldCamera.WorldToScreenPoint(worldPosition + Vector2.up * worldSize);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out var local);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenTop, null, out var localTop);
            rect.anchoredPosition = local;
            rect.sizeDelta = Vector2.one * (localTop.y - local.y);
        }
    }
}
