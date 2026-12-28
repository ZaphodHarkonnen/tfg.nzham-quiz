namespace nzart_quiz.Services;

/// <summary>Per-question running totals.</summary>
public sealed class QuestionStat
{
    public required string Qid { get; init; }
    public int Correct { get; init; }
    public int Wrong { get; init; }
    public DateTimeOffset? LastSeen { get; init; }
    public bool? LastWasCorrect { get; init; }

    public int Attempts => Correct + Wrong;

    /// <summary>Success rate in [0,1], or null when the question has never been attempted.</summary>
    public double? SuccessRate => Attempts == 0 ? null : (double)Correct / Attempts;
}

/// <summary>Aggregate statistics over the whole bank, one topic, or a filtered set.</summary>
public sealed class StatsSummary
{
    public int Correct { get; init; }
    public int Wrong { get; init; }
    public int QuestionsAttempted { get; init; }

    public int Attempts => Correct + Wrong;

    public double? SuccessRate => Attempts == 0 ? null : (double)Correct / Attempts;
}
