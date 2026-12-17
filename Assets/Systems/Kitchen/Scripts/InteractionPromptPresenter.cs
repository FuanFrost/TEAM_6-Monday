using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Places one prompt above the nearest valid target supplied by KitchenInteraction.
    /// Uses a screen-space overlay so scene sprites cannot cover the prompts.
    /// The view is reused and never receives clicks or changes item ownership.
    /// </summary>
    // Run after normal scene updates and camera following so prompts use the latest camera position.
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(KitchenInteraction))]
    public sealed class InteractionPromptPresenter : MonoBehaviour
    {
        [Tooltip("Default reusable prompt view. Required. Each target can override it through InteractionPromptAnchor. Edit this prefab's UI layout to change default prompt size and artwork.")]
        public InteractPrompt promptPrefab;
        [Tooltip("Camera used to convert world positions into screen positions. Assign the camera displaying the kitchen; a different camera can misalign prompts. Leave empty to use the camera tagged MainCamera.")]
        public Camera outputCamera;
        [Tooltip("Default prompt offset, in world units, for targets without an InteractionPromptAnchor. Positive X moves right; positive Y moves up. A target anchor overrides this value. Does not change reach.")]
        public Vector2 worldOffset = new Vector2(0f, 1.1f);
        [Tooltip("Canvas draw order relative to other overlay canvases. Higher values draw over lower-order UI. Scene sprites are already behind the overlay. This does not change which target is selected.")]
        public int sortingOrder = 1000;

        private KitchenInteraction interaction;
        private RectTransform canvasRect;
        private InteractPrompt view;
        private InteractPrompt viewPrefab;

        private void OnEnable()
        {
            interaction = GetComponent<KitchenInteraction>();
            if (promptPrefab == null)
            {
                Debug.LogError("Assign the reusable Interact Prompt prefab on Interaction Prompt Presenter.", this);
                enabled = false;
                return;
            }
            var root = new GameObject("Interaction Prompts", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            canvasRect = root.GetComponent<RectTransform>();
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            // Keep text readable across window sizes. The reference resolution defines the UI's design size.
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = root.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            // No GraphicRaycaster or EventSystem: these are informational, never clickable buttons.
        }

        private void OnDisable()
        {
            if (canvasRect != null)
            {
                canvasRect.gameObject.SetActive(false);
                Destroy(canvasRect.gameObject);
            }
            canvasRect = null;
            view = null;
            viewPrefab = null;
        }

        private void LateUpdate()
        {
            if (canvasRect == null)
                return;
            var camera = outputCamera != null ? outputCamera : Camera.main;
            var coop = CoopSplitCamera.Instance;
            bool coopActive = coop != null && coop.Active;
            if (coopActive) camera = coop.CameraFor(transform);
            if (!interaction.isActiveAndEnabled || !interaction.PromptsAvailable || camera == null)
            {
                HidePrompt();
                return;
            }
            var targets = interaction.NearbyTargets;
            if (targets.Count == 0)
            {
                HidePrompt();
                return;
            }

            // KitchenInteraction sorts by distance, then stable ID. Use only its first target,
            // even if that target is off-screen, so the prompt never suggests a different interaction.
            var target = targets[0];
            var anchor = target.PromptAnchor;
            var prefab = anchor != null && anchor.promptPrefab != null ? anchor.promptPrefab : promptPrefab;
            if (view == null || viewPrefab != prefab)
            {
                if (view != null)
                {
                    view.gameObject.SetActive(false);
                    Destroy(view.gameObject);
                }
                view = Instantiate(prefab, canvasRect);
                viewPrefab = prefab;
            }

            Vector2 offset = anchor != null ? anchor.worldOffset : worldOffset;
            Vector3 viewport = camera.WorldToViewportPoint(target.Position + offset);
            Vector3 screen = new Vector3(viewport.x * Screen.width, viewport.y * Screen.height, viewport.z);
            bool visible = screen.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
            // In split screen, hide a prompt that falls on the other cook's half.
            if (visible && coopActive && !coop.IsOnPlayerSide(transform, new Vector2(screen.x, screen.y))) visible = false;
            view.gameObject.SetActive(visible);
            if (!visible)
                return;
            // Overlay canvases use a null camera when converting screen coordinates to canvas coordinates.
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local);
            view.Present(interaction.InteractBindingDisplay, true, local, interaction.InteractBindingControl);
        }

        private void HidePrompt()
        {
            if (view != null)
                view.gameObject.SetActive(false);
        }
    }
}
