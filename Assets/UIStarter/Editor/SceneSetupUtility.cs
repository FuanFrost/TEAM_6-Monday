using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>Editor tool: Tools > UIStarter. Builds the start, pause, win and lose screens.
/// It only runs in the editor and is not part of the game.</summary>
public static class SceneSetupUtility
{
    private const string HomeScenePath = "Assets/Scenes/StartScene.unity";
    private const string GameScenePath = "Assets/Scenes/MainScene.unity";
    private const string WinScenePath = "Assets/Scenes/YouWinScene.unity";
    private const string LoseScenePath = "Assets/Scenes/YouLoseScene.unity";
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
    private const string DefaultTmpFontResourcePath = "Fonts & Materials/LiberationSans SDF";

    [MenuItem("Tools/UIStarter/Setup Main Menu And Start Menu")]
    public static void SetupMainMenuAndPause()
    {
        // Menu screens are rebuilt from scratch, so never overwrite edits silently.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(HomeScenePath) != null &&
            !EditorUtility.DisplayDialog("UIStarter",
                "The start, win and lose screens and the pause panel will be rebuilt. Your edits to them will be lost.",
                "Rebuild", "Cancel"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        BuildAll();
        EditorUtility.DisplayDialog("UIStarter", "Main menu, pause menu and result scenes are ready.", "OK");
    }

    public static void SetupMainMenuAndPauseBatch()
    {
        BuildAll();
        EditorApplication.Exit(0);
    }

    // Build every screen and register the scenes.
    public static void BuildAll()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        SetupHomeScene();
        SetupGameScene();
        SetupResultScenes();
        SetupBuildSettings();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    // Title screen with Start and Quit.
    private static void SetupHomeScene()
    {
        Scene scene = OpenOrCreateScene(HomeScenePath);
        RemoveRootObjectIfPresent("Result Canvas");
        RemoveRootObjectIfPresent("Gameplay Canvas");

        EnsureMainCamera();
        EventSystem eventSystem = EnsureEventSystem();
        ConfigureEventSystem(eventSystem);
        Canvas canvas = GetOrCreateCanvas("Home Canvas", 0);

        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        ClearChildren(canvasRect);

        CreateFullscreenImage("Background", canvasRect, new Color(0.1f, 0.12f, 0.17f, 1f));

        RectTransform contentRoot = CreateUIObject("Content", canvasRect).GetComponent<RectTransform>();
        contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
        contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
        contentRoot.pivot = new Vector2(0.5f, 0.5f);
        contentRoot.sizeDelta = new Vector2(720f, 540f);
        contentRoot.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.padding = new RectOffset(48, 48, 48, 48);

        AddLayoutSpace(contentRoot, 24f);
        CreateText("Title", contentRoot, "Title", 58, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, 80f);
        CreateText("Subtitle", contentRoot, "Sub Title", 24, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.78f, 0.82f, 0.9f, 1f), 36f);
        AddLayoutSpace(contentRoot, 14f);

        GameObject controllerObject = GetOrCreateRootObject("MainMenuController");
        MainMenuController menuController = GetOrAddComponent<MainMenuController>(controllerObject);

        Button startButton = CreateButton("Start Game", contentRoot, new Color(0.82f, 0.49f, 0.19f, 1f));
        Button quitButton = CreateButton("Quit", contentRoot, new Color(0.29f, 0.33f, 0.39f, 1f));

        startButton.onClick.RemoveAllListeners();
        quitButton.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(startButton.onClick, menuController.LoadGameScene);
        UnityEventTools.AddPersistentListener(quitButton.onClick, menuController.QuitGame);

        ControllerUINavigationController navigationController = GetOrAddComponent<ControllerUINavigationController>(canvas.gameObject);
        ConfigureSelectableNavigation(contentRoot);

        UICanvasSelectionFrame selectionFrame = EnsureSelectionFrame(canvas.transform);
        ConfigureMenuSelectionFrame(selectionFrame, canvas, contentRoot);
        ConfigureNavigationController(navigationController, startButton, contentRoot);

        eventSystem.SetSelectedGameObject(startButton.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Adds the pause panel and a hint label to the level. The level itself is not touched.
    private static void SetupGameScene()
    {
        Scene scene = OpenOrCreateScene(GameScenePath);

        EnsureMainCamera();
        EventSystem eventSystem = EnsureEventSystem();
        ConfigureEventSystem(eventSystem);
        Canvas canvas = GetOrCreateCanvas("Gameplay Canvas", 10);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        CreateOrUpdateHudLabel(canvasRect);

        BuildPauseMenu(canvas, eventSystem);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Shared by the scene builder and AddPauseMenuToGameplay.
    private static void BuildPauseMenu(Canvas canvas, EventSystem eventSystem)
    {
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        GameObject menuControllerObject = GetOrCreateRootObject("SceneMenuController");
        MainMenuController menuController = GetOrAddComponent<MainMenuController>(menuControllerObject);

        RectTransform pausePanel = GetOrCreatePausePanel(canvasRect, menuController);
        Button resumeButton = pausePanel.Find("Buttons/Resume Button").GetComponent<Button>();
        Button restartButton = pausePanel.Find("Buttons/Restart Button").GetComponent<Button>();

        BattlePauseMenuController pauseController = GetOrAddComponent<BattlePauseMenuController>(menuControllerObject);
        SerializedObject pauseControllerObject = new SerializedObject(pauseController);
        pauseControllerObject.FindProperty("pauseUiRoot").objectReferenceValue = pausePanel.gameObject;
        pauseControllerObject.FindProperty("navigationRoot").objectReferenceValue = pausePanel.Find("Buttons");
        pauseControllerObject.FindProperty("initialSelection").objectReferenceValue = resumeButton;

        ControllerUINavigationController navigationController = GetOrAddComponent<ControllerUINavigationController>(canvas.gameObject);
        UICanvasSelectionFrame selectionFrame = EnsureSelectionFrame(pausePanel, canvas.transform);

        pauseControllerObject.FindProperty("selectionFrame").objectReferenceValue = selectionFrame;
        pauseControllerObject.FindProperty("navigationController").objectReferenceValue = navigationController;
        pauseControllerObject.FindProperty("hidePauseUiRootWhenClosed").boolValue = true;
        pauseControllerObject.ApplyModifiedPropertiesWithoutUndo();

        resumeButton.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(resumeButton.onClick, pauseController.ClosePauseMenu);
        restartButton.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(restartButton.onClick, menuController.RestartCurrentScene);

        ConfigureSelectableNavigation(pausePanel.Find("Buttons") as RectTransform);
        ConfigureGameplaySelectionFrame(selectionFrame, canvas, pausePanel.Find("Buttons"));
        ConfigureNavigationController(navigationController, resumeButton, pausePanel.Find("Buttons"));

        pausePanel.gameObject.SetActive(false);
        eventSystem.SetSelectedGameObject(null);
    }

    // Adds the starter pause menu (with Settings) to the team's Gameplay scene.
    // Leaves Build Settings and the other scenes alone.
    [MenuItem("Tools/UIStarter/Add Pause Menu To Gameplay")]
    public static void AddPauseMenuToGameplay()
    {
        Scene scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.name == "MainCanvas (1)")
                canvas = c;
        }
        if (canvas == null)
        {
            Debug.LogError("AddPauseMenuToGameplay: MainCanvas (1) not found in Gameplay.");
            return;
        }

        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
        // Gameplay's EventSystem uses the old module; this project reads input only through the Input System.
        ConfigureEventSystem(eventSystem);
        BuildPauseMenu(canvas, eventSystem);

        // Gameplay uses its own scene names, not the starter defaults.
        SerializedObject menu = new SerializedObject(Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include));
        menu.FindProperty("homeSceneName").stringValue = "MainMenuScene";
        menu.FindProperty("gameSceneName").stringValue = "Gameplay";
        menu.ApplyModifiedPropertiesWithoutUndo();

        // The starter pause replaces the team's SceneUIFlowManager pause input, so the two do not fight over Time.timeScale.
        SceneUIFlowManager flow = Object.FindFirstObjectByType<SceneUIFlowManager>(FindObjectsInactive.Include);
        if (flow != null)
        {
            SerializedObject flowObject = new SerializedObject(flow);
            flowObject.FindProperty("listenForPauseInput").boolValue = false;
            flowObject.ApplyModifiedPropertiesWithoutUndo();
        }

        StarterKitMenu.AddSettings();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Pause menu added to Gameplay and saved.");
    }

    // Adds the two join labels and the Start lock to the main menu. Leaves the other scenes alone.
    [MenuItem("Tools/UIStarter/Add Player Join To Main Menu")]
    public static void AddPlayerJoinToMainMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.name == "Canvas")
                canvas = c;
        }
        if (canvas == null)
        {
            Debug.LogError("AddPlayerJoinToMainMenu: Canvas not found in MainMenuScene.");
            return;
        }

        Transform startTransform = canvas.transform.Find("StartGameBTTN");
        Button startButton = startTransform != null ? startTransform.GetComponent<Button>() : null;
        if (startButton == null)
        {
            Debug.LogError("AddPlayerJoinToMainMenu: StartGameBTTN not found in MainMenuScene.");
            return;
        }

        GameObject joinRoot = GetOrCreateRootObject("PlayerJoin");
        PlayerJoinMenu joinMenu = GetOrAddComponent<PlayerJoinMenu>(joinRoot);

        // Between the Start and Exit buttons, centred on the canvas.
        if (canvas.transform.Find("P1 Status") == null)
            CreateAbsoluteText("P1 Status", canvas.transform, "P1: press a key or a button", 36, FontStyles.Bold, TextAlignmentOptions.Center, Color.gray, new Vector2(0f, -160f), new Vector2(700f, 50f));
        if (canvas.transform.Find("P2 Status") == null)
            CreateAbsoluteText("P2 Status", canvas.transform, "P2: press a key or a button", 36, FontStyles.Bold, TextAlignmentOptions.Center, Color.gray, new Vector2(0f, -210f), new Vector2(700f, 50f));

        SerializedObject joinObject = new SerializedObject(joinMenu);
        SerializedProperty labels = joinObject.FindProperty("slotLabels");
        labels.arraySize = 2;
        labels.GetArrayElementAtIndex(0).objectReferenceValue = canvas.transform.Find("P1 Status").GetComponent<TMP_Text>();
        labels.GetArrayElementAtIndex(1).objectReferenceValue = canvas.transform.Find("P2 Status").GetComponent<TMP_Text>();
        joinObject.FindProperty("startButton").objectReferenceValue = startButton;
        joinObject.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Player join added to MainMenuScene and saved.");
    }

    // Win and lose screens.
    private static void SetupResultScenes()
    {
        SetupResultScene(WinScenePath, "You Win", "Level complete.");
        SetupResultScene(LoseScenePath, "You Lose", "Try again.");
    }

    private static void SetupResultScene(string scenePath, string title, string subtitle)
    {
        Scene scene = OpenOrCreateScene(scenePath);
        RemoveRootObjectIfPresent("Home Canvas");
        RemoveRootObjectIfPresent("Gameplay Canvas");

        EnsureMainCamera();
        EventSystem eventSystem = EnsureEventSystem();
        ConfigureEventSystem(eventSystem);
        Canvas canvas = GetOrCreateCanvas("Result Canvas", 0);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        ClearChildren(canvasRect);

        CreateFullscreenImage("Background", canvasRect, new Color(0.1f, 0.12f, 0.17f, 1f));

        RectTransform contentRoot = CreateUIObject("Content", canvasRect).GetComponent<RectTransform>();
        contentRoot.anchorMin = new Vector2(0.5f, 0.5f);
        contentRoot.anchorMax = new Vector2(0.5f, 0.5f);
        contentRoot.pivot = new Vector2(0.5f, 0.5f);
        contentRoot.sizeDelta = new Vector2(720f, 540f);
        contentRoot.anchoredPosition = Vector2.zero;

        VerticalLayoutGroup layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 18f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        layout.padding = new RectOffset(48, 48, 48, 48);

        AddLayoutSpace(contentRoot, 24f);
        CreateText("Title", contentRoot, title, 58, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, 80f);
        CreateText("Subtitle", contentRoot, subtitle, 24, FontStyles.Normal, TextAlignmentOptions.Center, new Color(0.78f, 0.82f, 0.9f, 1f), 36f);
        AddLayoutSpace(contentRoot, 14f);

        GameObject controllerObject = GetOrCreateRootObject("ResultMenuController");
        MainMenuController menuController = GetOrAddComponent<MainMenuController>(controllerObject);

        Button restartButton = CreateButton("Restart", contentRoot, new Color(0.82f, 0.49f, 0.19f, 1f));
        Button mainMenuButton = CreateButton("Main Menu", contentRoot, new Color(0.25f, 0.54f, 0.73f, 1f));
        Button quitButton = CreateButton("Quit", contentRoot, new Color(0.29f, 0.33f, 0.39f, 1f));

        restartButton.onClick.RemoveAllListeners();
        mainMenuButton.onClick.RemoveAllListeners();
        quitButton.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(restartButton.onClick, menuController.LoadGameScene);
        UnityEventTools.AddPersistentListener(mainMenuButton.onClick, menuController.LoadHomeScene);
        UnityEventTools.AddPersistentListener(quitButton.onClick, menuController.QuitGame);

        ControllerUINavigationController navigationController = GetOrAddComponent<ControllerUINavigationController>(canvas.gameObject);
        ConfigureSelectableNavigation(contentRoot);

        UICanvasSelectionFrame selectionFrame = EnsureSelectionFrame(canvas.transform);
        ConfigureMenuSelectionFrame(selectionFrame, canvas, contentRoot);
        ConfigureNavigationController(navigationController, restartButton, contentRoot);

        eventSystem.SetSelectedGameObject(restartButton.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Add the scenes to the Build Settings so they can be loaded.
    private static void SetupBuildSettings()
    {
        // Our four first, then whatever the project already had.
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
        foreach (string path in new[] { HomeScenePath, GameScenePath, WinScenePath, LoseScenePath })
            scenes.Add(new EditorBuildSettingsScene(path, true));

        foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
        {
            if (System.IO.File.Exists(existing.path) && !scenes.Exists(s => s.path == existing.path))
                scenes.Add(existing);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // Open the scene, or create it if it does not exist yet.
    private static Scene OpenOrCreateScene(string scenePath)
    {
        SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        if (sceneAsset != null)
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(scene, scenePath);
        return scene;
    }

    // Every scene needs a camera.
    private static void EnsureMainCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            camera = cameraObject.GetComponent<Camera>();
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        }

        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.12f, 0.15f, 0.2f, 1f);
    }

    private static EventSystem EnsureEventSystem()
    {
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
        if (eventSystem != null)
            return eventSystem;

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
        return eventSystemObject.GetComponent<EventSystem>();
    }

    // The EventSystem lets UI receive input from the new Input System.
    private static void ConfigureEventSystem(EventSystem eventSystem)
    {
        if (eventSystem == null)
            return;

        BaseInputModule[] modules = eventSystem.gameObject.GetComponents<BaseInputModule>();
        for (int i = 0; i < modules.Length; i++)
        {
            if (modules[i] != null)
                Object.DestroyImmediate(modules[i]);
        }

        InputSystemUIInputModule inputModule = GetOrAddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
        // Found by type, so it works wherever the template put the asset.
        string[] found = AssetDatabase.FindAssets("InputSystem_Actions t:InputActionAsset", new[] { "Assets" });
        InputActionAsset actions = found.Length > 0
            ? AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetDatabase.GUIDToAssetPath(found[0]))
            : null;
        if (actions != null)
            inputModule.actionsAsset = actions;
    }

    private static void RemoveRootObjectIfPresent(string rootName)
    {
        GameObject existing = GameObject.Find(rootName);
        if (existing != null)
            Object.DestroyImmediate(existing);
    }

    private static Canvas GetOrCreateCanvas(string canvasName, int sortingOrder)
    {
        GameObject canvasObject = GetOrCreateRootObject(canvasName);
        Canvas canvas = GetOrAddComponent<Canvas>(canvasObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = GetOrAddComponent<CanvasScaler>(canvasObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        GetOrAddComponent<GraphicRaycaster>(canvasObject);

        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return canvas;
    }

    private static void CreateOrUpdateHudLabel(RectTransform canvasRect)
    {
        TextMeshProUGUI hudText = GetOrCreateText("HUD Label", canvasRect);
        hudText.text = "Esc / Start: Pause";
        hudText.fontSize = 18;
        hudText.fontStyle = FontStyles.Normal;
        hudText.alignment = TextAlignmentOptions.TopLeft;
        hudText.color = Color.white;

        RectTransform rect = hudText.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(540f, 72f);
        rect.anchoredPosition = new Vector2(28f, -28f);
    }

    private static RectTransform GetOrCreatePausePanel(RectTransform canvasRect, MainMenuController menuController)
    {
        RectTransform panel = GetOrCreateRectTransform("Pause Panel", canvasRect);
        panel.anchorMin = new Vector2(0.5f, 0.5f);
        panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.pivot = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(560f, 430f);
        panel.anchoredPosition = Vector2.zero;

        Image panelImage = GetOrAddComponent<Image>(panel.gameObject);
        panelImage.color = new Color(0.08f, 0.11f, 0.16f, 0.95f);

        Canvas panelCanvas = GetOrAddComponent<Canvas>(panel.gameObject);
        panelCanvas.overrideSorting = true;
        panelCanvas.sortingOrder = 1000;
        GetOrAddComponent<GraphicRaycaster>(panel.gameObject);

        ClearChildren(panel);

        CreateAbsoluteText("Pause Title", panel, "Paused", 40, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, new Vector2(0f, 145f), new Vector2(360f, 64f));

        RectTransform buttonRoot = CreateUIObject("Buttons", panel).GetComponent<RectTransform>();
        buttonRoot.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRoot.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRoot.pivot = new Vector2(0.5f, 0.5f);
        buttonRoot.sizeDelta = new Vector2(360f, 210f);
        buttonRoot.anchoredPosition = new Vector2(0f, -10f);

        VerticalLayoutGroup layout = buttonRoot.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.spacing = 14f;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Button resumeButton = CreateButton("Resume", buttonRoot, new Color(0.82f, 0.49f, 0.19f, 1f));
        resumeButton.name = "Resume Button";
        Button homeButton = CreateButton("Main Menu", buttonRoot, new Color(0.25f, 0.54f, 0.73f, 1f));
        homeButton.name = "Home Button";
        Button restartButton = CreateButton("Restart", buttonRoot, new Color(0.44f, 0.58f, 0.25f, 1f));
        restartButton.name = "Restart Button";
        Button quitButton = CreateButton("Quit", buttonRoot, new Color(0.29f, 0.33f, 0.39f, 1f));
        quitButton.name = "Quit Button";

        homeButton.onClick.RemoveAllListeners();
        quitButton.onClick.RemoveAllListeners();
        UnityEventTools.AddPersistentListener(homeButton.onClick, menuController.LoadHomeScene);
        UnityEventTools.AddPersistentListener(quitButton.onClick, menuController.QuitGame);

        return panel;
    }

    private static void ConfigureMenuSelectionFrame(UICanvasSelectionFrame selectionFrame, Canvas canvas, Transform navigationRoot)
    {
        ConfigureSelectionFrame(selectionFrame, canvas, navigationRoot, new Vector2(1f, 1f));
    }

    private static void ConfigureGameplaySelectionFrame(UICanvasSelectionFrame selectionFrame, Canvas canvas, Transform navigationRoot)
    {
        ConfigureSelectionFrame(selectionFrame, canvas, navigationRoot, new Vector2(1.35f, 1f));
    }

    private static void ConfigureSelectionFrame(UICanvasSelectionFrame selectionFrame, Canvas canvas, Transform navigationRoot, Vector2 sizeMultiplier)
    {
        RectTransform frameRect = selectionFrame.transform as RectTransform;
        if (frameRect != null)
        {
            frameRect.anchorMin = new Vector2(0.5f, 0.5f);
            frameRect.anchorMax = new Vector2(0.5f, 0.5f);
            frameRect.pivot = new Vector2(0.5f, 0.5f);
            frameRect.sizeDelta = Vector2.zero;
        }

        SerializedObject selectionFrameObject = new SerializedObject(selectionFrame);
        selectionFrameObject.FindProperty("frameRoot").objectReferenceValue = frameRect;
        selectionFrameObject.FindProperty("targetCanvas").objectReferenceValue = canvas;
        selectionFrameObject.FindProperty("navigationRoot").objectReferenceValue = navigationRoot;
        selectionFrameObject.FindProperty("useSceneWideFallbackNavigation").boolValue = false;
        selectionFrameObject.FindProperty("frameColor").colorValue = new Color(0.88f, 0.62f, 0.18f, 1f);
        selectionFrameObject.FindProperty("offset").vector2Value = new Vector2(0.52f, 0f);
        selectionFrameObject.FindProperty("sizeMultiplier").vector2Value = sizeMultiplier;
        selectionFrameObject.FindProperty("padding").vector2Value = new Vector2(15.8f, 14.5f);
        selectionFrameObject.FindProperty("clampSizeToRoot").boolValue = true;
        selectionFrameObject.FindProperty("clampRootPadding").vector2Value = new Vector2(-14.16f, 4f);
        selectionFrameObject.FindProperty("cornerLength").floatValue = 36f;
        selectionFrameObject.FindProperty("cornerThickness").floatValue = 7f;
        selectionFrameObject.FindProperty("keepOnTop").boolValue = true;
        selectionFrameObject.FindProperty("hideWhenNoSelection").boolValue = true;
        selectionFrameObject.FindProperty("snapInstantly").boolValue = false;
        selectionFrameObject.FindProperty("followSpeed").floatValue = 18f;
        selectionFrameObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureNavigationController(ControllerUINavigationController navigationController, Selectable initialSelection, Transform navigationRoot)
    {
        SerializedObject navigationObject = new SerializedObject(navigationController);
        navigationObject.FindProperty("initialSelection").objectReferenceValue = initialSelection;
        navigationObject.FindProperty("navigationRoot").objectReferenceValue = navigationRoot;
        navigationObject.FindProperty("selectFirstOnEnable").boolValue = true;
        navigationObject.FindProperty("keepSelectionAlive").boolValue = true;
        navigationObject.ApplyModifiedPropertiesWithoutUndo();
    }

    private static UICanvasSelectionFrame EnsureSelectionFrame(Transform parentTransform)
    {
        return EnsureSelectionFrame(parentTransform, parentTransform);
    }

    private static UICanvasSelectionFrame EnsureSelectionFrame(Transform parentTransform, Transform searchRoot)
    {
        Transform existing = searchRoot.Find("Selection Frame");
        GameObject frameObject = existing != null
            ? existing.gameObject
            : new GameObject("Selection Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(UICanvasSelectionFrame));

        frameObject.transform.SetParent(parentTransform, false);
        frameObject.transform.SetAsLastSibling();

        return GetOrAddComponent<UICanvasSelectionFrame>(frameObject);
    }

    private static void ConfigureSelectableNavigation(RectTransform root)
    {
        if (root == null)
            return;

        Selectable[] selectables = root.GetComponentsInChildren<Selectable>(true);
        for (int i = 0; i < selectables.Length; i++)
        {
            Navigation navigation = selectables[i].navigation;
            navigation.mode = Navigation.Mode.Automatic;
            selectables[i].navigation = navigation;
        }
    }

    // A coloured button with a text label.
    private static Button CreateButton(string label, Transform parent, Color color)
    {
        GameObject buttonObject = CreateUIObject(label + " Button", parent);
        Image image = buttonObject.AddComponent<Image>();
        image.color = color;

        Button button = buttonObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = color * 1.08f;
        colors.selectedColor = color * 1.08f;
        colors.pressedColor = color * 0.92f;
        button.colors = colors;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0f, 58f);

        LayoutElement layoutElement = buttonObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = 58f;
        layoutElement.minHeight = 58f;

        TextMeshProUGUI labelText = CreateText("Label", buttonObject.transform, label, 24, FontStyles.Bold, TextAlignmentOptions.Center, Color.white, 58f);
        labelText.raycastTarget = false;

        return button;
    }

    private static void CreateFullscreenImage(string name, Transform parent, Color color)
    {
        RectTransform rectTransform = GetOrCreateRectTransform(name, parent);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = Vector2.zero;

        Image image = GetOrAddComponent<Image>(rectTransform.gameObject);
        image.color = color;
        image.raycastTarget = false;
    }

    private static TextMeshProUGUI GetOrCreateText(string name, Transform parent)
    {
        Transform existing = parent.Find(name);
        GameObject textObject = existing != null ? existing.gameObject : null;
        TextMeshProUGUI text = textObject != null ? textObject.GetComponent<TextMeshProUGUI>() : null;

        if (textObject == null || text == null)
        {
            if (textObject != null)
                Object.DestroyImmediate(textObject);

            textObject = CreateUIObject(name, parent);
            text = textObject.AddComponent<TextMeshProUGUI>();
        }

        Graphic[] graphics = textObject.GetComponents<Graphic>();
        for (int i = 0; i < graphics.Length; i++)
        {
            if (!(graphics[i] is TextMeshProUGUI))
                Object.DestroyImmediate(graphics[i]);
        }

        TMP_FontAsset defaultFont = GetDefaultTmpFont();
        if (defaultFont != null)
            text.font = defaultFont;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static TMP_FontAsset GetDefaultTmpFont()
    {
        TMP_FontAsset defaultFont = null;

        try
        {
            defaultFont = TMP_Settings.defaultFontAsset;
        }
        catch
        {
            defaultFont = null;
        }

        if (defaultFont != null)
            return defaultFont;

        return Resources.Load<TMP_FontAsset>(DefaultTmpFontResourcePath);
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, string content, float fontSize, FontStyles fontStyle, TextAlignmentOptions anchor, Color color, float preferredHeight)
    {
        TextMeshProUGUI text = GetOrCreateText(name, parent);
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = anchor;
        text.color = color;

        LayoutElement layoutElement = GetOrAddComponent<LayoutElement>(text.gameObject);
        layoutElement.preferredHeight = preferredHeight;

        RectTransform rect = text.rectTransform;
        rect.sizeDelta = new Vector2(0f, preferredHeight);
        return text;
    }

    private static void CreateAbsoluteText(string name, Transform parent, string content, float fontSize, FontStyles fontStyle, TextAlignmentOptions anchor, Color color, Vector2 anchoredPosition, Vector2 size)
    {
        TextMeshProUGUI text = GetOrCreateText(name, parent);
        text.text = content;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle;
        text.alignment = anchor;
        text.color = color;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void AddLayoutSpace(Transform parent, float height)
    {
        GameObject spacer = CreateUIObject("Spacer", parent);
        LayoutElement layout = spacer.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
    }

    private static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(parent.GetChild(i).gameObject);
    }

    private static GameObject GetOrCreateRootObject(string name)
    {
        GameObject existing = GameObject.Find(name);
        return existing != null ? existing : new GameObject(name);
    }

    private static RectTransform GetOrCreateRectTransform(string name, Transform parent)
    {
        return CreateOrReuseObject(name, parent).GetComponent<RectTransform>();
    }

    private static GameObject CreateOrReuseObject(string name, Transform parent)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        return CreateUIObject(name, parent);
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject gameObject = new GameObject(name, typeof(RectTransform));
        gameObject.transform.SetParent(parent, false);
        return gameObject;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject) where T : Component
    {
        T component = gameObject.GetComponent<T>();
        if (component == null)
            component = gameObject.AddComponent<T>();

        return component;
    }
}
