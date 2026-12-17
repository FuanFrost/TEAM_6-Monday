using System;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Platformer.Editor
{
    /// <summary>Editor-only checks for shared input wiring and the wheel zoom rate. No player input is required.</summary>
    public static class CameraZoomValidation
    {
        // Open the gameplay scene, stay outside Play Mode, and leave room to zoom in before running this menu item.
        // This check verifies zoom rate and input references. It is not a full test of camera bounds or live devices.
        // Success appears in the Unity Console. Failures describe a setup or zoom-rate problem.
        // This command restores the original lens and input settings before returning.
        [MenuItem("Tools/Camera/Validate Scroll Zoom")]
        public static void Validate()
        {
            var zoom = UnityEngine.Object.FindFirstObjectByType<BoundedCameraZoom>();
            if (zoom == null)
                throw new InvalidOperationException("Open a scene with Bounded Camera Zoom.");
            var camera = zoom.GetComponent<CinemachineCamera>();
            // Save state before testing. The finally block restores these settings even if a check fails.
            var savedLens = camera.Lens;
            var savedMode = InputSystem.settings.scrollDeltaBehavior;
            var settings = new SerializedObject(zoom);
            var reference = settings.FindProperty("zoomAction").objectReferenceValue as InputActionReference;
            if (reference == null || reference.action == null
                || reference.action.actionMap.name != "Player" || reference.action.name != "Zoom")
                throw new InvalidOperationException("Camera must reference the shared Player/Zoom action.");
            if (AssetDatabase.GetAssetPath(reference) != "Assets/Settings/InputSystem_Actions.inputactions")
                throw new InvalidOperationException("Zoom must come from the shared InputSystem_Actions asset.");
            // Check the actual shared action so a separate, unused binding cannot make this check pass.
            bool hasWheelBinding = false;
            foreach (var binding in reference.action.bindings)
                hasWheelBinding |= binding.path == "<Mouse>/scroll/y";
            if (!hasWheelBinding)
                throw new InvalidOperationException("Player/Zoom is missing its vertical scroll-wheel binding.");
            float sensitivity = settings.FindProperty("zoomSensitivity").floatValue;
            try
            {
                // A normalized notch is 1, not 120. This catches accidental division by 120 a second time.
                InputSystem.settings.scrollDeltaBehavior = InputSettings.ScrollDeltaBehavior.UniformAcrossAllPlatforms;
                zoom.RefreshConfinement();
                float before = camera.Lens.OrthographicSize;
                zoom.ProcessScroll(1f);
                float after = camera.Lens.OrthographicSize;
                float expected = before * Mathf.Exp(-sensitivity);
                float minimum = settings.FindProperty("minimumSize").floatValue;
                if (expected < minimum)
                    throw new InvalidOperationException("Zoom out before running validation: test needs room above minimum zoom.");
                if (Mathf.Abs(after - expected) > 0.0001f)
                    throw new Exception("Normalized wheel notch has incorrect zoom rate (possible double normalization).");
                zoom.ProcessScroll(-1f);
                if (Mathf.Abs(camera.Lens.OrthographicSize - before) > 0.0001f)
                    throw new Exception("Opposite wheel notches should cancel away from limits.");

                // Native and normalized input should produce the same size change for one physical wheel notch.
                InputSystem.settings.scrollDeltaBehavior = InputSettings.ScrollDeltaBehavior.KeepPlatformSpecificInputRange;
                float nativeNotch = Application.platform == RuntimePlatform.WindowsEditor
                    || Application.platform == RuntimePlatform.WindowsPlayer ? 120f : 1f;
                zoom.ProcessScroll(nativeNotch);
                if (Mathf.Abs(camera.Lens.OrthographicSize - expected) > 0.0001f)
                    throw new Exception("Native and normalized wheel notches should have identical zoom rates.");
                Debug.Log($"Scroll zoom validation passed: one notch changes size {before:F3} -> {after:F3} ({(1f - after / before) * 100f:F1}% zoom-in). Native and normalized ranges agree.", zoom);
            }
            finally
            {
                InputSystem.settings.scrollDeltaBehavior = savedMode;
                camera.Lens = savedLens;
                zoom.RefreshConfinement();
            }
        }
    }
}
