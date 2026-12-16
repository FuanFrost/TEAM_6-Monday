
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class QuestionPickup : MonoBehaviour
{
    [Header("Question and panel")]
    [SerializeField] private QuestionsManager questionData;
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private TMP_Text questionText;

    [Header("Answer selection")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color selectedColor = Color.yellow;

    [Header("Pop-out animation")]
    [SerializeField, Min(0.01f)] private float popInDuration = 0.22f;

    [Header("Pickup Respawn")]
    [SerializeField] private bool respawnPickup = true;
    [SerializeField, Min(0f)] private float respawnTime = 5f;
    [SerializeField] private bool onlyShowOnce = false;

    // Shared state across all pickups.
    private static bool isQuestionOpen;
    private static QuestionPickup activePickup;

    public static QuestionPickup ActivePickup => activePickup;

    private RectTransform panelRectTransform;
    private Vector3 panelShownScale = Vector3.one;

    private bool hasShownQuestion;
    private bool isCollected;

    private Coroutine popInRoutine;
    private Coroutine respawnRoutine;

    private readonly List<TMP_Text> answerTexts =
        new List<TMP_Text>();

    private int selectedAnswerIndex;
    private Player currentPlayer;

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
                panelShownScale = panelRectTransform.localScale;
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
        if (activePickup == null && questionPanel != null)
            questionPanel.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (isCollected)
            return;

        Player player = collision.GetComponentInParent<Player>();

        if (player != null)
            ShowQuestion(player);
    }

    public void ShowQuestion()
    {
        ShowQuestion(FindObjectOfType<Player>());
    }

    public void ShowQuestion(Player player)
    {
        if (isQuestionOpen)
            return;

        if (isCollected)
            return;

        if (onlyShowOnce && hasShownQuestion)
            return;

        if (player == null)
            return;

        ResolvePanelReferences();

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

        isQuestionOpen = true;
        activePickup = this;

        currentPlayer = player;

        PopulateQuestionAndAnswers();

        if (answerTexts.Count == 0)
        {
            Debug.LogWarning("No answer texts found.");

            isQuestionOpen = false;
            activePickup = null;
            currentPlayer = null;

            return;
        }

        selectedAnswerIndex = 0;

        UpdateAnswerHighlight();

        hasShownQuestion = true;

        currentPlayer.SetControlEnabled(false);

        questionPanel.SetActive(true);

        if (panelRectTransform != null)
        {
            if (popInRoutine != null)
                StopCoroutine(popInRoutine);

            panelRectTransform.localScale = Vector3.zero;

            popInRoutine = StartCoroutine(PopInPanel());
        }
    }

    // Closes the open question if this player is the one answering it (e.g. they died).
    public static void CloseQuestionFor(Player player)
    {
        // The caller decides when control comes back (respawn), so don't restore it here.
        if (activePickup != null && activePickup.currentPlayer == player)
            activePickup.CloseQuestionInternal(false);
    }

    // Closes whatever question is open (e.g. the match ended) and leaves players locked.
    public static void CloseActiveQuestion()
    {
        if (activePickup != null)
            activePickup.CloseQuestionInternal(false);
    }

    public bool IsPlayerAnswering(Player player)
    {
        return isQuestionOpen &&
               activePickup == this &&
               currentPlayer == player;
    }

    public void NavigateAnswers(int direction)
    {
        if (!isQuestionOpen || activePickup != this)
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
        if (!isQuestionOpen || activePickup != this)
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

        currentPlayer.AddScore(score);

        Debug.Log(
            $"Player {currentPlayer.PlayerNumber} earned {score} points!"
        );

        CloseQuestion();

        // Collect and hide this pickup after answering.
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
    }

    public void CloseQuestion()
    {
        CloseQuestionInternal(true);
    }

    private void CloseQuestionInternal(bool restoreControl)
    {
        if (activePickup != this)
            return;

        if (popInRoutine != null)
        {
            StopCoroutine(popInRoutine);
            popInRoutine = null;
        }

        if (questionPanel != null)
        {
            questionPanel.SetActive(false);

            if (panelRectTransform != null)
                panelRectTransform.localScale = panelShownScale;
        }

        if (currentPlayer != null)
        {
            if (restoreControl)
                currentPlayer.SetControlEnabled(true);

            currentPlayer = null;
        }

        isQuestionOpen = false;
        activePickup = null;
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

        if (panelRectTransform != null)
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
        if (activePickup == this)
            CloseQuestion();
    }

    private void OnDestroy()
    {
        if (activePickup == this)
        {
            if (currentPlayer != null)
                currentPlayer.SetControlEnabled(true);

            activePickup = null;
            isQuestionOpen = false;
        }
    }
}