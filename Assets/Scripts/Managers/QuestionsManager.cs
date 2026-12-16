using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class QuestionAnswerOption
{
    [TextArea(1, 2)] public string answerText;
    public int score;
}

[CreateAssetMenu(fileName = "New Question", menuName = "Party Game/Question")]
public class QuestionsManager : ScriptableObject
{
    private const int MinimumAnswerCount = 5;

    [SerializeField, TextArea(2, 4)] private string question;
    [SerializeField] private List<QuestionAnswerOption> answers = CreateDefaultAnswers();

    public string Question => question;
    public IReadOnlyList<QuestionAnswerOption> Answers => answers;

    private void OnValidate()
    {
        if (answers == null)
            answers = new List<QuestionAnswerOption>();

        while (answers.Count < MinimumAnswerCount)
            answers.Add(new QuestionAnswerOption());
    }

    private static List<QuestionAnswerOption> CreateDefaultAnswers()
    {
        List<QuestionAnswerOption> defaultAnswers = new List<QuestionAnswerOption>();
        for (int i = 0; i < MinimumAnswerCount; i++)
            defaultAnswers.Add(new QuestionAnswerOption());

        return defaultAnswers;
    }
}
