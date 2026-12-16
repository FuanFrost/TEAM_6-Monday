using UnityEditor;
using UnityEditor.Events;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Menu entries under Tools/UIStarter for the optional parts of the kit.</summary>
public static class StarterKitMenu
{
    private const string YarnUrl =
        "https://github.com/YarnSpinnerTool/YarnSpinner-Unity.git#bfc5b6a2e8bc8978e777caeea3a827a0d408cc7d";

    [MenuItem("Tools/UIStarter/Add Settings To Open Scene")]
    public static void AddSettings()
    {
        if (Object.FindFirstObjectByType<SettingsMenu>(FindObjectsInactive.Include) != null)
        {
            Debug.Log("This scene already has a settings menu.");
            return;
        }

        // The new button is a copy of "Resume" (pause menu) or "Start Game" (title screen).
        Button template = null;
        foreach (Button b in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b.name.Contains("Resume") || (template == null && b.name.Contains("Start")))
                template = b;
        }
        if (template == null)
        {
            Debug.LogWarning("No Resume or Start button found. Run Tools/UIStarter/Setup Main Menu And Start Menu first.");
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/SettingsMenu.prefab");
        var menu = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, template.gameObject.scene))
            .GetComponentInChildren<SettingsMenu>(true);

        Button button = Object.Instantiate(template, template.transform.parent);
        button.name = "Settings Button";
        button.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
        button.GetComponentInChildren<TMPro.TMP_Text>(true).text = "Settings";
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, 0);
        UnityEventTools.AddPersistentListener(button.onClick, menu.Open);

        EditorSceneManager.MarkSceneDirty(button.gameObject.scene);
        Debug.Log("Settings menu added. Save the scene.");
    }

    [MenuItem("Tools/UIStarter/Install Yarn Spinner")]
    public static void InstallYarn()
    {
        Client.Add(YarnUrl);
        Debug.Log("Installing Yarn Spinner. When it finishes, import the Dialogue unitypackage.");
    }
}
