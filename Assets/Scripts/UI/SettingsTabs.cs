using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The tab bar of the Settings panel (Sound / Screen / Controls). One tab content is visible at a time.
    /// Moving the focus onto a tab with left/right switches to it; pressing it also moves the focus into its first row.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsTabs : MonoBehaviour
    {
        [Serializable]
        public sealed class Tab
        {
            public Button button;
            [Tooltip("Optional icon on the tab button. Hidden when the settings asset has no sprite for it.")]
            public Image icon;
            public TMP_Text label;
            [Tooltip("The rows of this tab.")]
            public GameObject content;
            [Tooltip("Control selected when the focus moves into the tab.")]
            public Selectable firstRow;
        }

        [Tooltip("Colours and tab icons.")]
        public SettingsMenuSettings settings;
        public Tab[] tabs = new Tab[0];

        private int current = -1;

        public int Current => current;

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i]?.button == null) continue;
                var relay = tabs[i].button.GetComponent<SettingsTabButton>();
                if (relay == null) relay = tabs[i].button.gameObject.AddComponent<SettingsTabButton>();
                relay.owner = this;
                relay.index = i;
            }
        }

        private void OnEnable()
        {
            ApplyIcons();
            Show(0);
        }

        private void ApplyIcons()
        {
            if (settings == null || tabs.Length < 3) return;
            SetIcon(tabs[0], settings.soundTabIcon);
            SetIcon(tabs[1], settings.screenTabIcon);
            SetIcon(tabs[2], settings.controlsTabIcon);
        }

        private static void SetIcon(Tab tab, Sprite sprite)
        {
            if (tab?.icon == null) return;
            tab.icon.sprite = sprite;
            tab.icon.gameObject.SetActive(sprite != null);
        }

        /// <summary>Shows one tab's rows. The focus stays where it is.</summary>
        public void Show(int index)
        {
            if (tabs.Length == 0) return;
            index = Mathf.Clamp(index, 0, tabs.Length - 1);
            current = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tab = tabs[i];
                if (tab == null) continue;
                bool selected = i == index;
                if (tab.content != null) tab.content.SetActive(selected);
                Color color = settings != null ? (selected ? settings.selectedTabColor : settings.dimTabColor) : Color.white;
                if (tab.button != null && tab.button.targetGraphic != null) tab.button.targetGraphic.color = color;
                if (tab.label != null) tab.label.color = color;
                if (tab.icon != null) tab.icon.color = color;
            }
        }

        /// <summary>Wired to each tab button's click: show the tab and move the focus to its first row.</summary>
        public void ShowAndFocus(int index)
        {
            Show(index);
            var row = tabs[Mathf.Clamp(index, 0, tabs.Length - 1)].firstRow;
            if (row != null && row.gameObject.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(row.gameObject);
        }
    }

    /// <summary>Added to each tab button at runtime start: selecting the button (focus) switches to its tab.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsTabButton : MonoBehaviour, ISelectHandler
    {
        [NonSerialized] public SettingsTabs owner;
        [NonSerialized] public int index;

        public void OnSelect(BaseEventData eventData)
        {
            if (owner != null) owner.Show(index);
        }
    }
}
