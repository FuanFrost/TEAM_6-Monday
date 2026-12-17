using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame.Input
{
    /// <summary>One project-wide action asset for gameplay, rebinding and prompts.</summary>
    public static class GameInput
    {
        public const string OverridesKey = "Fall2026GameJam.InputBindingOverrides.v1";
        public static InputActionAsset Actions => InputSystem.actions;
        public static bool IsRebinding { get; internal set; }
        private static InputBindingPenalty penalty;
        public static bool IsPenaltyActive => penalty != null && penalty.IsActive;
        public static bool IsBindingSwapped(string id) => penalty != null && penalty.IsSwapped(id);
        public static event Action BindingStateChanged;
        public static event Action CancelRebindRequested;
        public static event Action PenaltyActivated;

        public static void ActivatePenalty()
        {
            if (Actions == null || IsPenaltyActive) return;
            CancelRebindRequested?.Invoke();
            if (penalty == null)
            {
                penalty = new InputBindingPenalty(Actions);
                penalty.Changed += NotifyBindingStateChanged;
            }
            if (penalty.Activate())
            {
                PenaltyActivated?.Invoke();
            }
        }

        public static void RestorePenalty() => penalty?.Restore();
        private static void NotifyBindingStateChanged() => BindingStateChanged?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            penalty?.Dispose();
            penalty = null;
            BindingStateChanged = null;
            CancelRebindRequested = null;
            IsRebinding = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadOverrides()
        {
            if (Actions == null) return;
            string json = PlayerPrefs.GetString(OverridesKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                Actions.LoadBindingOverridesFromJson(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Could not load saved input bindings; using defaults. {exception.Message}");
                Actions.RemoveAllBindingOverrides();
            }
        }

        public static void SaveOverrides()
        {
            if (Actions == null || IsPenaltyActive) return;
            PlayerPrefs.SetString(OverridesKey, Actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public static void ResetAllBindings()
        {
            if (IsRebinding || IsPenaltyActive || Actions == null) return;
            Actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(OverridesKey);
            PlayerPrefs.Save();
        }
    }
}
