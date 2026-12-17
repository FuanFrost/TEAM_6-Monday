using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Platformer
{
    /// <summary>
    /// Changes orthographic zoom from wheel input and keeps the whole visible area inside CameraBounds.
    /// Cinemachine Position Composer controls following; Confiner 2D controls the final camera position.
    /// Orthographic Size measures half the visible height in world units: larger means zoomed farther out.
    /// </summary>
    // Update zoom before Cinemachine selects and applies the camera view later in the frame.
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineCamera), typeof(CinemachineConfiner2D))]
    public sealed class BoundedCameraZoom : MonoBehaviour
    {
        [Tooltip("Region that must contain the whole camera view. A larger region allows more movement and zoom-out. Leave empty to find the single active CameraBounds in this scene; assign one when there are several.")]
        [SerializeField] private CameraBounds bounds;
        [Tooltip("Camera that displays the game and has a Cinemachine Brain. Its width-to-height ratio affects how far zoom-out can go. Leave empty to use the camera tagged MainCamera.")]
        [SerializeField] private Camera outputCamera;
        [Header("Zoom Limits (Orthographic Size)")]
        [Tooltip("Smallest normal view size, measured from screen center to the top in world units. Lower values allow a closer zoom; higher values prevent close zooming. Very small bounds may force a smaller size to keep the whole view inside.")]
        [InspectorName("Min Zoom Size"), SerializeField, Min(0.01f)] private float minimumSize = 2.5f;
        [Tooltip("Largest allowed view size, measured from screen center to the top in world units. Higher values show more of the level; lower values limit zoom-out. Bounds may lower this limit further.")]
        [InspectorName("Max Zoom Size"), SerializeField, Min(0.01f)] private float maximumSize = 8f;
        [Tooltip("Zoom change per wheel notch. Higher values zoom faster; lower values give finer control. At 0.18, one upward notch reduces view size by about 16.5%. Scroll up zooms in; scroll down zooms out.")]
        [SerializeField, Range(0.01f, 0.5f)] private float zoomSensitivity = 0.18f;

        [Header("Input System")]
        [Tooltip("Input action that supplies vertical wheel movement. Use Player/Zoom in Assets/Settings/InputSystem_Actions.inputactions. Changing that binding changes the zoom control. An empty reference disables wheel zoom and reports an error.")]
        [SerializeField] private InputActionReference zoomAction;

        public event System.Action ZoomChanged;

        private InputAction activeZoomAction;
        private bool enabledZoomAction;

        private CinemachineCamera virtualCamera;
        private CinemachineConfiner2D confiner;
        // Remember the last bounds and lens settings. Rebuild Cinemachine calculations only when those inputs change.
        private BoxCollider2D previousShape;
        private Matrix4x4 previousMatrix;
        private Vector2 previousSize;
        private Vector2 previousOffset;
        private float previousAspect;
        private float previousLensSize;
        private bool reportedMissingBounds;

        private void OnEnable()
        {
            virtualCamera = GetComponent<CinemachineCamera>();
            confiner = GetComponent<CinemachineConfiner2D>();
            activeZoomAction = zoomAction != null ? zoomAction.action : null;
            enabledZoomAction = activeZoomAction != null && !activeZoomAction.enabled;
            if (enabledZoomAction)
                activeZoomAction.Enable();
            if (activeZoomAction == null)
                Debug.LogError("Assign Player/Zoom from InputSystem_Actions to the camera's Zoom Action.", this);
            RefreshConfinement();
        }

        private void OnDisable()
        {
            // Do not dispose an action owned by the shared asset. Disable it only if this component
            // initially enabled it. Additional consumers of this action need coordinated lifetime management.
            if (enabledZoomAction)
                activeZoomAction?.Disable();
            enabledZoomAction = false;
            activeZoomAction = null;
        }

        private void Update()
        {
            // Read once per frame: wheel input is a delta, not a speed, so no deltaTime factor.
            float scroll = Application.isFocused && activeZoomAction != null
                ? activeZoomAction.ReadValue<float>() : 0f;
            if (scroll != 0f)
                ProcessScroll(scroll);
            else
                RefreshConfinement();
        }

        /// <summary>Converts Input System scroll values to wheel notches, then applies zoom.</summary>
        /// <param name="scrollDelta">Positive zooms in; negative zooms out. Use the action value without extra scaling.</param>
        public void ProcessScroll(float scrollDelta)
        {
            // Normalized Input System values already use about 1 per notch. Native Windows uses about 120.
            // Dividing normalized values by 120 again makes zoom almost unnoticeable.
            bool nativeWindowsRange = InputSystem.settings.scrollDeltaBehavior
                == InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange
                && (Application.platform == RuntimePlatform.WindowsPlayer
                    || Application.platform == RuntimePlatform.WindowsEditor);
            Zoom(nativeWindowsRange ? scrollDelta / 120f : scrollDelta);
        }

        /// <summary>Applies signed wheel notches directly. Fractional notches support small input changes.</summary>
        public void Zoom(float wheelNotches)
        {
            if (virtualCamera == null)
                virtualCamera = GetComponent<CinemachineCamera>();
            var lens = virtualCamera.Lens;
            float previousSize = lens.OrthographicSize;
            // Use a percentage change so the rate stays consistent at different zoom sizes.
            // Limit one update to 20 notches to prevent very large input values from overflowing the calculation.
            lens.OrthographicSize *= Mathf.Exp(-Mathf.Clamp(wheelNotches, -20f, 20f) * zoomSensitivity);
            virtualCamera.Lens = lens;
            RefreshConfinement();
            if (!Mathf.Approximately(previousSize, virtualCamera.Lens.OrthographicSize))
                ZoomChanged?.Invoke();
        }

        /// <summary>
        /// Finds missing references and restricts zoom to the designer limits and the available bounds.
        /// Call after changing bounds or camera settings through another script. Update also calls this each frame.
        /// </summary>
        public void RefreshConfinement()
        {
            if (virtualCamera == null)
                virtualCamera = GetComponent<CinemachineCamera>();
            if (confiner == null)
                confiner = GetComponent<CinemachineConfiner2D>();
            if (outputCamera == null)
                outputCamera = Camera.main;
            if (bounds == null)
            {
                // Resolve once when available, never silently pick between multiple level regions.
                CameraBounds candidate = null;
                foreach (var region in FindObjectsByType<CameraBounds>(FindObjectsSortMode.None))
                {
                    if (region.gameObject.scene != gameObject.scene)
                        continue;
                    if (candidate != null)
                    {
                        candidate = null;
                        break;
                    }
                    candidate = region;
                }
                bounds = candidate;
            }
            if (bounds == null || outputCamera == null)
            {
                if (!reportedMissingBounds)
                {
                    Debug.LogError("Bounded camera requires an output Camera and one CameraBounds in its scene (or an explicit Bounds reference).", this);
                    reportedMissingBounds = true;
                }
                return;
            }
            reportedMissingBounds = false;

            // Keep the whole visible rectangle inside the bounds, not just the camera's center.
            var shape = bounds.Shape;
            confiner.BoundingShape2D = shape;
            // Confiner damping can temporarily overshoot. Position Composer already smooths following.
            confiner.Damping = 0f;
            confiner.SlowingDistance = 0f;
            var matrix = shape.transform.localToWorldMatrix;
            if (previousShape != shape || previousMatrix != matrix
                || previousSize != shape.size || previousOffset != shape.offset)
            {
                // Recalculate the valid camera positions after a shape change. Remove old follow history
                // so moving or shrinking bounds cannot leave the camera easing from an invalid previous position.
                confiner.InvalidateBoundingShapeCache();
                virtualCamera.PreviousStateIsValid = false;
                previousShape = shape;
                previousMatrix = matrix;
                previousSize = shape.size;
                previousOffset = shape.offset;
            }

            // A wider window needs more horizontal space at the same orthographic size.
            // Recheck every frame so window resizing cannot reveal space outside the bounds.
            float aspect = Mathf.Max(0.01f, outputCamera.aspect);
            float limit = Mathf.Min(maximumSize, bounds.GetMaximumOrthographicSize(aspect));
            // If bounds are smaller than minimum zoom, fitting the viewport takes precedence.
            float min = Mathf.Min(minimumSize, limit);
            var lens = virtualCamera.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
            lens.OrthographicSize = Mathf.Clamp(lens.OrthographicSize, min, limit);
            virtualCamera.Lens = lens;
            if (!Mathf.Approximately(previousLensSize, lens.OrthographicSize)
                || !Mathf.Approximately(previousAspect, aspect))
            {
                // Cinemachine does not automatically update confinement for a changed zoom or aspect ratio.
                confiner.InvalidateLensCache();
                previousLensSize = lens.OrthographicSize;
                previousAspect = aspect;
            }
        }

        private void OnValidate()
        {
            minimumSize = Mathf.Max(0.01f, minimumSize);
            maximumSize = Mathf.Max(minimumSize, maximumSize);
        }
    }
}
