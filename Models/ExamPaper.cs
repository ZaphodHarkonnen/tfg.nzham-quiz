using nzart_quiz.Services;

namespace nzart_quiz.Models;

/// <summary>
/// A generated exam paper: a fixed list of questions plus the answers chosen so
/// far. Answers are 1-based choice numbers, or null when a question is left
/// blank. The user may change or clear an answer until the paper is submitted.
/// </summary>
public sealed class ExamPaper
{
    private readonly int?[] _answers;

    public ExamPaper(IReadOnlyList<Question> questions)
    {
        Questions = questions;
        _answers = new int?[questions.Count];
    }

    public IReadOnlyList<Question> Questions { get; }

    public int Count => Questions.Count;

    /// <summary>Number of questions needed to pass.</summary>
    public static int PassMark => ExamRules.PassMark;

    /// <summary>The chosen answer for a question (1-based), or null if blank.</summary>
    public int? AnswerAt(int index) => _answers[index];

    /// <summary>Sets or clears the answer for a question.</summary>
    public void SetAnswer(int index, int? choice) => _answers[index] = choice;

    /// <summary>How many questions have an answer.</summary>
    public int AnsweredCount => _answers.Count(a => a is not null);

    /// <summary>How many questions are still blank.</summary>
    public int UnansweredCount => Count - AnsweredCount;

    /// <summary>Number of correct answers.</summary>
    public int Score
    {
        get
        {
            var score = 0;
            for (var i = 0; i < Count; i++)
            {
                if (_answers[i] == Questions[i].Answer)
                    score++;
            }
            return score;
        }
    }

    public bool Passed => Score >= PassMark;
}
