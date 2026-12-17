
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A pickup (or a code-driven source, like the alien) that opens a multiple-choice question.
///
/// How it works:
/// - Each player can have ONE question open at a time, but both players can have one at the same
///   time. Open questions are tracked in a static list, so any script can ask
///   <see cref="IsOpenFor"/> or <see cref="ActiveFor"/>.
/// - Player 1 uses the panel "PopOutQuestionPanel" and Player 2 the panel "PopOutQuestionPanel P2".
///   If the preferred panel is busy the other one is used; if both are busy the question does not open.
/// - While a question is open the answering player cannot move, and the screen splits so the panel
///   can sit on that player's half (see SplitScreenCameraController).
/// - The score of the chosen answer is added to the player, or sent to listeners through
///   <see cref="AnswerSelected"/> when "Apply Score To Player" is off (the alien does this).
/// </summary>
// After the split screen camera, so the panel follows the player on the same frame.
[DefaultExecutionOrder(50)]
public class QuestionPickup : MonoBehaviour
{
    [Header("Question and panel")]
    [SerializeField] private QuestionsManager questionData;
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private TMP_Text questionText;

    [Header("Answer selection")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;

    [Header("Selector and answer feedback")]
    [Tooltip("Frame that follows the selected answer. Auto-found by the name AnswerSelector.")]
    [SerializeField] private RectTransform answerSelector;
    [SerializeField] private float selectorPadding = 14f;
    [SerializeField, Min(0f)] private float selectorPulseSpeed = 6f;
    [SerializeField] private Color bestAnswerColor = new Color(0.35f, 0.9f, 0.45f, 1f);
    [SerializeField] private Color middleAnswerColor = new Color(1f, 0.85f, 0.25f, 1f);
    [SerializeField] private Color worstAnswerColor = new Color(0.95f, 0.3f, 0.3f, 1f);
    [SerializeField, Min(0f)] private float feedbackDuration = 0.6f;

    [Header("Pop-out animation")]
    [SerializeField, Min(0.01f)] private float popInDuration = 0.22f;

    [Header("Use by other systems (the alien)")]
    [Tooltip("Off: the question only opens when code calls TryShowQuestion.")]
    [SerializeField] private bool openOnTouch = true;
    [Tooltip("Off: the pickup is not hidden after the answer.")]
    [SerializeField] private bool collectAfterAnswer = true;
    [Tooltip("Off: the answer's score is not added to the player (the caller handles it).")]
    [SerializeField] private bool applyScoreToPlayer = true;

    [Header("Panel look")]
    [Tooltip("Off: the panel keeps its normal look. On: tint the panel and swap the portrait (the alien uses this).")]
    [SerializeField] private bool useCustomLook = false;
    [SerializeField] private Color customPanelColor = new Color(1f, 0.3f, 0.3f, 1f);
    [SerializeField] private Sprite customPortrait;

    [Header("Pickup Respawn")]
    [SerializeField] private bool respawnPickup = true;
    [SerializeField, Min(0f)] private float respawnTime = 5f;
    [SerializeField] private bool onlyShowOnce = false;

    [Header("Second panel")]
    [Tooltip("Panel used for Player 2, so both players can have a question open at once. Found by the name 'PopOutQuestionPanel P2' when empty.")]
    [SerializeField] private GameObject secondQuestionPanel;

    // Shared state across all pickups. Each player can have one question open at a time.
    private static readonly List<QuestionPickup> openPickups = new List<QuestionPickup>();
    private static readonly HashSet<GameObject> panelsInUse = new HashSet<GameObject>();
    private static readonly Dictionary<GameObject, (Vector3 scale, Vector2 position)> panelBases =
        new Dictionary<GameObject, (Vector3 scale, Vector2 position)>();

    // The static state above survives between Play sessions when Unity is set to skip the domain
    // reload, so panels from the last run would look "in use" and no question would open.
    // This clears everything every time the game starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        openPickups.Clear();
        panelsInUse.Clear();
        panelBases.Clear();
        normalLookSaved = false;
    }

    // True while THIS pickup has its question open (the static list covers all pickups).
    private bool isOpen;

    // The panel this pickup started with (Player 1's). questionPanel is whichever one is bound now.
    private GameObject mainPanel;

    /// <summary>The first open question, or null. Use ActiveFor to ask about one player.</summary>
    public static QuestionPickup ActivePickup => openPickups.Count > 0 ? openPickups[0] : null;

    public static IReadOnlyList<QuestionPickup> OpenQuestions => openPickups;

    /// <summary>The player this question is open for, or null.</summary>
    public Player AnsweringPlayer => currentPlayer;
    public static bool IsAnyQuestionOpen => openPickups.Count > 0;

    /// <summary>The question open for this player, or null.</summary>
    public static QuestionPickup ActiveFor(Player player)
    {
        if (player == null)
            return null;

        foreach (QuestionPickup pickup in openPickups)
        {
            if (pickup.currentPlayer == player)
                return pickup;
        }

        return null;
    }

    public static bool IsOpenFor(Player player) => ActiveFor(player) != null;

    /// <summary>Raised when an answer is chosen: player and the answer's score.</summary>
    public event System.Action<Player, int> AnswerSelected;

    /// <summary>Raised when this pickup's question closes: player and whether an answer was chosen.</summary>
    public event System.Action<Player, bool> QuestionClosed;

    private bool answeredThisQuestion;

    /// <summary>Opens a question for the player. Returns false if one is already open.</summary>
    public bool TryShowQuestion(Player player, QuestionsManager question)
    {
        if (isOpen || player == null || IsOpenFor(player))
            return false;

        if (question != null)
            questionData = question;

        ShowQuestion(player);
        return isOpen;
    }

    private RectTransform panelRectTransform;
    private Vector3 panelShownScale = Vector3.one;
    private Vector3 baseShownScale = Vector3.one;
    private Vector2 basePanelPosition;

    private bool hasShownQuestion;
    private bool isCollected;

    private Coroutine popInRoutine;
    private Coroutine respawnRoutine;

    private readonly List<TMP_Text> answerTexts =
        new List<TMP_Text>();

    private int selectedAnswerIndex;
    private Player currentPlayer;

    // While the answer feedback plays, input is ignored.
    private bool resolving;
    private Coroutine feedbackRoutine;
    private Image selectorImage;
    private Color selectorBaseColor = Color.white;
    private readonly List<Image> answerImages = new List<Image>();
    private readonly List<Color> answerImageColors = new List<Color>();

    private Collider2D pickupCollider;
    private SpriteRenderer[] spriteRenderers;
    private bool[] originalRendererStates;

    private void Awake()
    {
        ResolvePanelReferences();

        if (questionPanel != null)
        {
            panelRectTransform =
                questionPanel.GetComponent<RectTransform>();

            if (panelRectTransform != null)
            {
                panelShownScale = panelRectTransform.localScale;
                baseShownScale = panelShownScale;
                basePanelPosition = panelRectTransform.anchoredPosition;
            }
        }

        pickupCollider = GetComponent<Collider2D>();

        if (pickupCollider != null)
            pickupCollider.isTrigger = true;

        // Cache all sprite renderers belonging to this pickup.
        spriteRenderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        originalRendererStates =
            new bool[spriteRenderers.Length];

        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            originalRendererStates[i] =
                spriteRenderers[i].enabled;
        }
    }

    private void Start()
    {
        if (!IsAnyQuestionOpen && questionPanel != null)
            questionPanel.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (openOnTouch)
            TryOpenFor(collision);
    }

    // A player bounced into the pickup while hurt gets the question once they are back.
    private void OnTriggerStay2D(Collider2D collision)
    {
        if (openOnTouch && !isOpen)
            TryOpenFor(collision);
    }

    private void TryOpenFor(Collider2D collision)
    {
        if (isCollected)
            return;

        Player player = collision.GetComponentInParent<Player>();

        if (player == null)
            return;

        // Never open a question for a player who is being hurt or waiting to respawn.
        if (GameFlow.Instance != null && GameFlow.Instance.IsRespawning(player))
            return;

        ShowQuestion(player);
    }

    public void ShowQuestion()
    {
        ShowQuestion(FindObjectOfType<Player>());
    }

    public void ShowQuestion(Player player)
    {
        if (isOpen)
            return;

        if (isCollected)
            return;

        if (onlyShowOnce && hasShownQuestion)
            return;

        if (player == null || IsOpenFor(player))
            return;

        if (!BindPanelFor(player))
            return;

        if (questionPanel == null || questionData == null)
        {
            Debug.LogWarning(
                $"QuestionPickup on {gameObject.name} is missing references."
            );
            return;
        }

        if (questionData.Answers == null ||
            questionData.Answers.Count == 0)
        {
            Debug.LogWarning(
                $"QuestionPickup on {gameObject.name} has no answers."
            );
            return;
        }

        isOpen = true;
        openPickups.Add(this);
        panelsInUse.Add(questionPanel);
        Sfx.Play(Sound.Question);

        currentPlayer = player;

        PopulateQuestionAndAnswers();

        if (answerTexts.Count == 0)
        {
            Debug.LogWarning("No answer texts found.");

            isOpen = false;
            openPickups.Remove(this);
            panelsInUse.Remove(questionPanel);
            currentPlayer = null;

            return;
        }

        selectedAnswerIndex = 0;

        UpdateAnswerHighlight();

        hasShownQuestion = true;

        currentPlayer.SetControlEnabled(false);

        questionPanel.SetActive(true);

        ApplyPanelLook();

        // The layout of an inactive panel is not built yet, so place the frame again now.
        MoveSelector();

        if (panelRectTransform != null)
        {
            if (popInRoutine != null)
                StopCoroutine(popInRoutine);

            // While the screen splits for this question, the panel has to fit in one half.
            panelShownScale = baseShownScale;
            SplitScreenCameraController split = SplitScreenCameraController.Instance;

            if (split != null && panelRectTransform.parent is RectTransform canvasRect)
                panelShownScale = baseShownScale * split.FitScaleForHalf(
                    Vector2.Scale(panelRectTransform.rect.size, baseShownScale), canvasRect.rect.size);

            panelRectTransform.localScale = Vector3.zero;

            popInRoutine = StartCoroutine(PopInPanel());
        }
    }

    // The panel sits on the answering player's half while the screen is split.
    private void LateUpdate()
    {
        if (!isOpen || currentPlayer == null || panelRectTransform == null)
            return;

        SplitScreenCameraController split = SplitScreenCameraController.Instance;

        if (split == null || !(panelRectTransform.parent is RectTransform canvasRect))
            return;

        if (!split.TryGetViewportPosition(currentPlayer, out Vector2 viewport))
        {
            panelRectTransform.anchoredPosition = basePanelPosition;
            return;
        }

        Vector2 canvasSize = canvasRect.rect.size;
        Vector2 half = Vector2.Scale(panelRectTransform.rect.size, panelShownScale) * 0.5f;
        Vector2 target = new Vector2(
            (viewport.x - 0.5f) * canvasSize.x,
            (viewport.y - 0.5f) * canvasSize.y);

        // Keep the whole panel inside this player's half, not over the divider.
        panelRectTransform.anchoredPosition = split.PlacePanelInHalf(currentPlayer, target, half, canvasSize);
    }

    // Closes the open question if this player is the one answering it (e.g. they died).
    public static void CloseQuestionFor(Player player)
    {
        // The caller decides when control comes back (respawn), so don't restore it here.
        ActiveFor(player)?.CloseQuestionInternal(false);
    }

    // Closes whatever question is open (e.g. the match ended) and leaves players locked.
    public static void CloseActiveQuestion()
    {
        foreach (QuestionPickup pickup in new List<QuestionPickup>(openPickups))
            pickup.CloseQuestionInternal(false);
    }

    public bool IsPlayerAnswering(Player player)
    {
        return isOpen && currentPlayer == player;
    }

    public void NavigateAnswers(int direction)
    {
        if (!isOpen || resolving)
            return;

        if (answerTexts.Count == 0)
            return;

        selectedAnswerIndex += direction;

        if (selectedAnswerIndex < 0)
            selectedAnswerIndex = answerTexts.Count - 1;

        if (selectedAnswerIndex >= answerTexts.Count)
            selectedAnswerIndex = 0;

        UpdateAnswerHighlight();
    }

    public void SelectAnswer()
    {
        if (!isOpen || resolving)
            return;

        if (selectedAnswerIndex < 0 ||
            selectedAnswerIndex >= answerTexts.Count)
            return;

        if (currentPlayer == null)
            return;

        IReadOnlyList<QuestionAnswerOption> answers =
            questionData.Answers;

        if (selectedAnswerIndex >= answers.Count)
            return;

        int score = answers[selectedAnswerIndex].score;

        // Keep our own reference: adding the score can end the match, which closes this
        // question and clears currentPlayer before AddScore returns.
        Player answeringPlayer = currentPlayer;

        // Confirmation click for the chosen answer.
        Sfx.Play(Sound.AnswerClick);

        answeredThisQuestion = true;
        AnswerSelected?.Invoke(answeringPlayer, score);

        if (applyScoreToPlayer)
        {
            answeringPlayer.AddScore(score);

            Debug.Log(
                $"Player {answeringPlayer.PlayerNumber} earned {score} points!"
            );
        }

        // The match ended or the player died during the score update: nothing left to show.
        if (!isOpen)
            return;

        // Show whether it was a good answer before the panel closes.
        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);

        feedbackRoutine = StartCoroutine(FinishAnswer(score));
    }

    private IEnumerator FinishAnswer(int score)
    {
        resolving = true;

        int best = int.MinValue;
        int worst = int.MaxValue;
        foreach (QuestionAnswerOption option in questionData.Answers)
        {
            best = Mathf.Max(best, option.score);
            worst = Mathf.Min(worst, option.score);
        }

        Color feedback = score >= best ? bestAnswerColor
                       : score <= worst ? worstAnswerColor
                       : middleAnswerColor;

        if (selectedAnswerIndex >= 0 && selectedAnswerIndex < answerImages.Count && answerImages[selectedAnswerIndex] != null)
            answerImages[selectedAnswerIndex].color = feedback;

        if (selectorImage != null)
            selectorImage.color = feedback;

        // Real time, because the game can be paused by the question flow.
        float elapsed = 0f;
        while (elapsed < feedbackDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        feedbackRoutine = null;

        // The player may have died or the match ended while the feedback played.
        if (!isOpen)
            yield break;

        CloseQuestion();

        // Collect and hide this pickup after answering.
        if (collectAfterAnswer)
            CollectPickup();
    }

    private void CollectPickup()
    {
        if (isCollected)
            return;

        isCollected = true;

        // Disable collision.
        if (pickupCollider != null)
            pickupCollider.enabled = false;

        // Hide all cached sprites.
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderers[i].enabled = false;
        }

        if (respawnPickup)
        {
            if (respawnRoutine != null)
                StopCoroutine(respawnRoutine);

            respawnRoutine = StartCoroutine(RespawnPickup());
        }
    }

    private IEnumerator RespawnPickup()
    {
        yield return new WaitForSeconds(respawnTime);

        // Restore original sprite visibility.
        for (int i = 0; i < spriteRenderers.Length; i++)
        {
            spriteRenderers[i].enabled =
                originalRendererStates[i];
        }

        // Re-enable collision.
        if (pickupCollider != null)
            pickupCollider.enabled = true;

        isCollected = false;
        hasShownQuestion = false;

        respawnRoutine = null;

        Debug.Log($"{gameObject.name} has respawned!");
    }

    private void UpdateAnswerHighlight()
    {
        for (int i = 0; i < answerTexts.Count; i++)
        {
            answerTexts[i].color =
                i == selectedAnswerIndex
                ? selectedColor
                : normalColor;
        }

        MoveSelector();
    }

    // The frame sits behind the selected answer button, same parent so the layout offsets match.
    private void MoveSelector()
    {
        if (answerSelector == null || selectedAnswerIndex < 0 || selectedAnswerIndex >= answerTexts.Count)
            return;

        RectTransform answerRect = answerTexts[selectedAnswerIndex].transform.parent as RectTransform;

        if (answerRect == null)
            return;

        // Layout groups place the answers on the next rebuild; do it now so the frame lands right.
        LayoutRebuilder.ForceRebuildLayoutImmediate(answerRect.parent as RectTransform);

        answerSelector.gameObject.SetActive(true);
        answerSelector.SetParent(answerRect.parent, false);
        answerSelector.SetAsFirstSibling();
        answerSelector.anchorMin = answerSelector.anchorMax = answerRect.anchorMin;
        answerSelector.pivot = answerRect.pivot;
        answerSelector.anchoredPosition = answerRect.anchoredPosition;
        answerSelector.sizeDelta = answerRect.rect.size + Vector2.one * (selectorPadding * 2f);

        if (selectorImage != null)
            selectorImage.color = selectorBaseColor;
    }

    private void Update()
    {
        if (!isOpen || resolving || selectorImage == null)
            return;

        // Gentle pulse so the selected answer reads at a glance.
        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * selectorPulseSpeed);
        Color c = selectorBaseColor;
        c.a = pulse;
        selectorImage.color = c;
    }

    private void PopulateQuestionAndAnswers()
    {
        if (questionText != null)
            questionText.text = questionData.Question;

        answerTexts.Clear();

        if (questionPanel == null)
            return;

        TMP_Text[] panelTexts =
            questionPanel.GetComponentsInChildren<TMP_Text>(true);

        foreach (TMP_Text panelText in panelTexts)
        {
            if (panelText.gameObject.name == "AnswerText")
                answerTexts.Add(panelText);
        }

        IReadOnlyList<QuestionAnswerOption> answers =
            questionData.Answers;

        for (int i = 0; i < answerTexts.Count; i++)
        {
            answerTexts[i].text =
                i < answers.Count
                ? answers[i].answerText
                : string.Empty;

            answerTexts[i].color = normalColor;
        }

        answerTexts.RemoveAll(
            t => string.IsNullOrEmpty(t.text)
        );

        // Remember each answer's button image so the feedback tint can be undone on close.
        answerImages.Clear();
        answerImageColors.Clear();

        foreach (TMP_Text answerText in answerTexts)
        {
            Image image = answerText.transform.parent.GetComponent<Image>();
            answerImages.Add(image);
            answerImageColors.Add(image != null ? image.color : Color.white);
        }

        if (answerSelector == null)
        {
            Transform found = questionPanel.transform.Find("Answers/AnswerSelector");

            if (found != null)
                answerSelector = found as RectTransform;
        }

        if (answerSelector != null && selectorImage == null)
        {
            selectorImage = answerSelector.GetComponent<Image>();

            if (selectorImage != null)
                selectorBaseColor = selectorImage.color;
        }
    }

    // The panel is shared by every pickup, so each question sets its own look (or the normal one).
    private static bool normalLookSaved;
    private static Color normalPanelColor = Color.white;
    private static Sprite normalPortrait;

    private void ApplyPanelLook()
    {
        if (questionPanel == null)
            return;

        Image panelImage = questionPanel.GetComponent<Image>();
        Transform portraitTransform = questionPanel.transform.Find("Image");
        Image portraitImage = portraitTransform != null ? portraitTransform.GetComponent<Image>() : null;

        if (!normalLookSaved)
        {
            normalLookSaved = true;

            if (panelImage != null)
                normalPanelColor = panelImage.color;

            if (portraitImage != null)
                normalPortrait = portraitImage.sprite;
        }

        if (panelImage != null)
            panelImage.color = useCustomLook ? customPanelColor : normalPanelColor;

        if (portraitImage != null)
            portraitImage.sprite = useCustomLook && customPortrait != null ? customPortrait : normalPortrait;
    }

    private void RestoreAnswerVisuals()
    {
        for (int i = 0; i < answerImages.Count; i++)
        {
            if (answerImages[i] != null)
                answerImages[i].color = answerImageColors[i];
        }

        if (selectorImage != null)
            selectorImage.color = selectorBaseColor;

        if (answerSelector != null)
            answerSelector.gameObject.SetActive(false);
    }

    public void CloseQuestion()
    {
        CloseQuestionInternal(true);
    }

    private void CloseQuestionInternal(bool restoreControl)
    {
        if (!isOpen)
            return;

        if (feedbackRoutine != null)
        {
            StopCoroutine(feedbackRoutine);
            feedbackRoutine = null;
        }

        resolving = false;
        RestoreAnswerVisuals();

        if (popInRoutine != null)
        {
            StopCoroutine(popInRoutine);
            popInRoutine = null;
        }

        if (questionPanel != null)
        {
            questionPanel.SetActive(false);

            if (panelRectTransform != null)
            {
                panelShownScale = baseShownScale;
                panelRectTransform.localScale = panelShownScale;
                panelRectTransform.anchoredPosition = basePanelPosition;
            }
        }

        Player closedFor = currentPlayer;
        bool answered = answeredThisQuestion;
        answeredThisQuestion = false;

        if (currentPlayer != null)
        {
            if (restoreControl)
                currentPlayer.SetControlEnabled(true);

            currentPlayer = null;
        }

        isOpen = false;
        openPickups.Remove(this);

        if (questionPanel != null)
            panelsInUse.Remove(questionPanel);

        QuestionClosed?.Invoke(closedFor, answered);
    }

    // The panel's own layout, remembered the first time it is used.
    private void RememberPanelBase(GameObject panel)
    {
        if (panel == null || panelBases.ContainsKey(panel))
            return;

        RectTransform rect = panel.GetComponent<RectTransform>();

        if (rect != null)
            panelBases[panel] = (rect.localScale, rect.anchoredPosition);
    }

    private static GameObject FindPanelByName(string panelName)
    {
        foreach (Transform sceneTransform in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (sceneTransform.gameObject.scene.IsValid() && sceneTransform.gameObject.name == panelName)
                return sceneTransform.gameObject;
        }

        return null;
    }

    // Picks a free panel for this player (Player 2 prefers the second one) and reads its parts.
    private bool BindPanelFor(Player player)
    {
        ResolvePanelReferences();

        if (secondQuestionPanel == null)
            secondQuestionPanel = FindPanelByName("PopOutQuestionPanel P2");

        // questionPanel is whichever panel is bound now; mainPanel stays the original one.
        if (mainPanel == null)
            mainPanel = questionPanel;

        GameObject first = mainPanel;
        GameObject second = secondQuestionPanel;

        RememberPanelBase(first);
        RememberPanelBase(second);

        GameObject preferred = player.PlayerNumber == 2 && second != null ? second : first;
        GameObject other = preferred == first ? second : first;

        GameObject chosen = preferred != null && !panelsInUse.Contains(preferred) ? preferred
                          : other != null && !panelsInUse.Contains(other) ? other
                          : null;

        if (chosen == null)
            return false;

        if (chosen != questionPanel)
        {
            questionPanel = chosen;
            questionText = null;
            answerSelector = null;
            selectorImage = null;
            ResolvePanelReferences();
        }

        if (panelBases.TryGetValue(questionPanel, out var panelBase))
        {
            baseShownScale = panelBase.scale;
            basePanelPosition = panelBase.position;
            panelShownScale = baseShownScale;
        }

        return true;
    }

    private void ResolvePanelReferences()
    {
        if (questionPanel == null)
        {
            Transform[] sceneTransforms =
                Resources.FindObjectsOfTypeAll<Transform>();

            foreach (Transform sceneTransform in sceneTransforms)
            {
                if (sceneTransform.gameObject.scene.IsValid() &&
                    sceneTransform.gameObject.name == "PopOutQuestionPanel")
                {
                    questionPanel = sceneTransform.gameObject;
                    break;
                }
            }
        }

        if (questionPanel == null)
            return;

        if (questionText == null)
        {
            TMP_Text[] panelTexts =
                questionPanel.GetComponentsInChildren<TMP_Text>(true);

            foreach (TMP_Text panelText in panelTexts)
            {
                if (panelText.gameObject.name == "QuestionText")
                {
                    questionText = panelText;
                    break;
                }
            }
        }

        panelRectTransform =
            questionPanel.GetComponent<RectTransform>();

        if (panelRectTransform != null && !panelBases.ContainsKey(questionPanel))
            panelShownScale = panelRectTransform.localScale;
    }

    private IEnumerator PopInPanel()
    {
        float elapsed = 0f;

        while (elapsed < popInDuration)
        {
            float progress = elapsed / popInDuration;

            float easedProgress =
                1f - Mathf.Pow(1f - progress, 3f);

            panelRectTransform.localScale =
                Vector3.LerpUnclamped(
                    Vector3.zero,
                    panelShownScale,
                    easedProgress
                );

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        panelRectTransform.localScale = panelShownScale;

        popInRoutine = null;
    }

    private void OnDisable()
    {
        if (isOpen)
            CloseQuestion();
    }

    private void OnDestroy()
    {
        if (isOpen)
        {
            if (currentPlayer != null)
                currentPlayer.SetControlEnabled(true);

            isOpen = false;
            openPickups.Remove(this);

            if (questionPanel != null)
                panelsInUse.Remove(questionPanel);
        }
    }
}