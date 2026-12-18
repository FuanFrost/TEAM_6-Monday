using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Two-player camera. It shares one view and zooms out while the cooks move apart; once it cannot
    /// fit them both, the screen splits along a line perpendicular to the direction between them and each
    /// half follows its own cook. Player 1 is drawn by the main camera, Player 2 by a second camera into a
    /// render texture that a full-screen image shows only on Player 2's side. Ported from the split-screen
    /// camera of the previous game; ledge and question handling were left out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoopSplitCamera : MonoBehaviour
    {
        public CoopSettings settings;
        [Tooltip("The scene's main camera. Player 1's half and the shared view.")]
        public Camera primaryCamera;
        [Tooltip("Second camera. Must be disabled and have no audio listener.")]
        public Camera player2Camera;
        [Tooltip("Full-screen RawImage with the SplitScreenComposite material, under an overlay canvas below the HUD.")]
        public RawImage compositeImage;
        [Tooltip("Optional. The camera never shows beyond these bounds.")]
        public Collider2D cameraBounds;

        private static readonly int SplitDirId = Shader.PropertyToID("_SplitDir");
        private static readonly int ScreenSizeId = Shader.PropertyToID("_ScreenSizePx");
        private static readonly int DividerWidthId = Shader.PropertyToID("_DividerWidth");
        private static readonly int DividerColorId = Shader.PropertyToID("_DividerColor");
        private static readonly int DividerAlphaId = Shader.PropertyToID("_DividerAlpha");

        public static CoopSplitCamera Instance { get; private set; }
        public bool Active { get; private set; }
        public bool IsSplit { get; private set; }
        public Vector2 SplitDirection { get; private set; } = Vector2.right;

        private Transform playerOne;
        private Transform playerTwo;
        private RenderTexture texture;
        private Material material;
        private int textureWidth, textureHeight;
        private bool merging, initialised;
        private float baseOrtho = 5f;
        private float zoom = 1f, zoomVelocity;
        private float dividerAlpha;
        private Vector2 mid, midVelocity, offset, offsetVelocity;
        private float cameraZ;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            ReleaseTexture();
            if (material != null) Destroy(material);
        }

        /// <summary>Starts driving the main camera. Call once, with both players in the scene.</summary>
        public void Activate(Transform one, Transform two)
        {
            if (settings == null || primaryCamera == null) { Debug.LogError("CoopSplitCamera needs Settings and a Primary Camera.", this); return; }
            playerOne = one;
            playerTwo = two;
            baseOrtho = primaryCamera.orthographicSize;
            cameraZ = primaryCamera.transform.position.z;
            zoom = 1f;
            Active = true;
            if (player2Camera != null && compositeImage != null && compositeImage.material != null)
            {
                player2Camera.CopyFrom(primaryCamera);
                player2Camera.enabled = false;
                player2Camera.targetTexture = null;
                var listener = player2Camera.GetComponent<AudioListener>();
                if (listener != null) listener.enabled = false;
                material = new Material(compositeImage.material);
                compositeImage.material = material;
                compositeImage.gameObject.SetActive(false);
            }
            else Debug.LogWarning("CoopSplitCamera: Player 2 Camera or Composite Image missing; using one shared view.", this);
        }

        public Camera CameraFor(Transform player) => IsSplit && player == playerTwo && player2Camera != null ? player2Camera : primaryCamera;

        /// <summary>True when a screen point (pixels) is on this player's side of the divider, or the screen is not split.</summary>
        public bool IsOnPlayerSide(Transform player, Vector2 screenPixels)
        {
            if (!IsSplit) return true;
            Vector2 p = screenPixels - new Vector2(Screen.width, Screen.height) * 0.5f;
            float s = Vector2.Dot(p, SplitDirection);
            float margin = settings != null ? settings.dividerWidthPixels * 0.5f : 3f;
            return player == playerTwo ? s > margin : s < -margin;
        }

        private float DistanceCovered(float atZoom)
        {
            float halfHeight = baseOrtho * atZoom;
            float halfWidth = halfHeight * primaryCamera.aspect;
            float along = float.MaxValue;
            // The vertical reach is shorter: the HUD covers the top and bottom, so a cook above the other must not hide under it.
            if (Mathf.Abs(SplitDirection.x) > 0.0001f) along = Mathf.Min(along, halfWidth * settings.maxScreenFraction / Mathf.Abs(SplitDirection.x));
            if (Mathf.Abs(SplitDirection.y) > 0.0001f) along = Mathf.Min(along, halfHeight * settings.maxScreenFractionVertical / Mathf.Abs(SplitDirection.y));
            return 2f * along;
        }

        private float ZoomToFit(float distance)
        {
            float covered = DistanceCovered(1f);
            return covered > 0.0001f ? distance / covered : 1f;
        }

        private void LateUpdate()
        {
            if (!Active || playerOne == null || playerTwo == null) return;

            Vector2 p1 = playerOne.position, p2 = playerTwo.position;
            Vector2 between = p2 - p1;
            float distance = between.magnitude;
            if (distance > 0.01f) SplitDirection = between / distance;

            bool canSplit = material != null;
            float maxZoom = settings.maxZoomOut;
            float needed = ZoomToFit(distance);
            UpdateSplitState(canSplit, distance, needed, maxZoom);

            float target = IsSplit && !merging ? settings.splitZoomOut : Mathf.Clamp(needed, 1f, maxZoom);
            float smooth = target < zoom ? settings.zoomInSmoothTime : settings.zoomOutSmoothTime;
            zoom = initialised ? Mathf.SmoothDamp(zoom, target, ref zoomVelocity, smooth, float.MaxValue, Time.deltaTime) : target;

            // Each camera sits on the middle point, pushed apart only by the part the current zoom cannot cover.
            float covered = DistanceCovered(zoom);
            // A split camera only contributes half its image. Keep cooks and their nearby order bubbles inside that half.
            float usableCoverage = IsSplit && !merging ? covered * 0.5f * settings.splitViewSafety : covered;
            Vector2 targetOffset = canSplit && IsSplit ? SplitDirection * Mathf.Max(0f, distance * 0.5f - usableCoverage * 0.5f) : Vector2.zero;
            Vector2 targetMid = (p1 + p2) * 0.5f + Vector2.up * settings.verticalOffset;
            if (!initialised)
            {
                mid = targetMid;
                offset = targetOffset;
                initialised = true;
            }
            else
            {
                float follow = settings.followSmoothTime;
                mid = follow <= 0f ? targetMid : Vector2.SmoothDamp(mid, targetMid, ref midVelocity, follow);
                offset = follow <= 0f ? targetOffset : Vector2.SmoothDamp(offset, targetOffset, ref offsetVelocity, follow);
            }

            float ortho = baseOrtho * zoom;
            primaryCamera.orthographicSize = ortho;
            primaryCamera.transform.position = Clamp(mid - offset, ortho, primaryCamera.aspect);
            if (!canSplit) return;
            UpdateComposite(ortho);
        }

        private Vector3 Clamp(Vector2 center, float ortho, float aspect)
        {
            if (cameraBounds != null)
            {
                Bounds b = cameraBounds.bounds;
                b.min = new Vector3(b.min.x - settings.leftCameraMargin, b.min.y, b.min.z);
                float halfW = ortho * aspect;
                center.x = b.size.x <= halfW * 2f ? b.center.x : Mathf.Clamp(center.x, b.min.x + halfW, b.max.x - halfW);
                center.y = b.size.y <= ortho * 2f ? b.center.y : Mathf.Clamp(center.y, b.min.y + ortho, b.max.y - ortho);
            }
            return new Vector3(center.x, center.y, cameraZ);
        }

        private void UpdateSplitState(bool canSplit, float distance, float needed, float maxZoom)
        {
            if (!canSplit) return;
            if (!IsSplit)
            {
                if (needed > maxZoom && zoom >= maxZoom - 0.02f) SetSplit(true);
                return;
            }
            float coveredAtMax = DistanceCovered(maxZoom);
            if (!merging && distance < coveredAtMax - settings.mergeHysteresis) merging = true;
            else if (merging && distance > coveredAtMax) merging = false;
            if (merging && offset.sqrMagnitude < 0.0025f && zoom >= Mathf.Clamp(needed, 1f, maxZoom) - 0.02f) SetSplit(false);
        }

        private void SetSplit(bool split)
        {
            IsSplit = split;
            merging = false;
            if (split)
            {
                EnsureTexture();
                player2Camera.targetTexture = texture;
                player2Camera.enabled = true;
                compositeImage.texture = texture;
                compositeImage.gameObject.SetActive(true);
            }
            else
            {
                player2Camera.enabled = false;
                player2Camera.targetTexture = null;
                compositeImage.gameObject.SetActive(false);
            }
        }

        private void UpdateComposite(float ortho)
        {
            // The fade uses real time so the divider still animates while the game is paused.
            float step = settings.blendDuration <= 0f ? 1f : Time.unscaledDeltaTime / settings.blendDuration;
            dividerAlpha = Mathf.MoveTowards(dividerAlpha, IsSplit ? 1f : 0f, step);
            if (!IsSplit) return;
            EnsureTexture();
            player2Camera.orthographicSize = ortho;
            player2Camera.transform.position = Clamp(mid + offset, ortho, player2Camera.aspect);
            material.SetVector(SplitDirId, new Vector4(SplitDirection.x, SplitDirection.y, 0f, 0f));
            material.SetVector(ScreenSizeId, new Vector4(Screen.width, Screen.height, 0f, 0f));
            material.SetFloat(DividerWidthId, settings.dividerWidthPixels);
            material.SetColor(DividerColorId, settings.dividerColor);
            material.SetFloat(DividerAlphaId, dividerAlpha);
        }

        private void EnsureTexture()
        {
            int width = Mathf.Max(16, Mathf.RoundToInt(Screen.width * settings.renderTextureScale));
            int height = Mathf.Max(16, Mathf.RoundToInt(Screen.height * settings.renderTextureScale));
            if (texture != null && width == textureWidth && height == textureHeight) return;
            bool wasTarget = player2Camera.targetTexture == texture;
            ReleaseTexture();
            texture = new RenderTexture(width, height, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default)
            { name = "Player2View", useMipMap = false, antiAliasing = 1, filterMode = FilterMode.Bilinear };
            texture.Create();
            textureWidth = width;
            textureHeight = height;
            if (wasTarget || IsSplit) player2Camera.targetTexture = texture;
            compositeImage.texture = texture;
        }

        private void ReleaseTexture()
        {
            if (texture == null) return;
            if (player2Camera != null && player2Camera.targetTexture == texture) player2Camera.targetTexture = null;
            texture.Release();
            Destroy(texture);
            texture = null;
        }
    }
}
