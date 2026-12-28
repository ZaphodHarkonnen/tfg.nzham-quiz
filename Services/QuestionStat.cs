namespace nzart_quiz.Services;

/// <summary>Per-question running totals.</summary>
public sealed class QuestionStat
{
    public required string Qid { get; init; }
    public int Correct { get; init; }
    public int Wrong { get; init; }

    /// <summary>Times this question was skipped without answering.</summary>
    public int Skipped { get; init; }

    public DateTimeOffset? LastSeen { get; init; }
    public bool? LastWasCorrect { get; init; }

    /// <summary>Times the question was answered (correct or wrong, not skipped).</summary>
    public int Answered => Correct + Wrong;

    /// <summary>Times the question was presented and either answered or skipped.</summary>
    public int Attempts => Correct + Wrong + Skipped;

    /// <summary>Success rate in [0,1], or null when the question has not been answered.</summary>
    public double? SuccessRate => Answered == 0 ? null : (double)Correct / Answered;
}

/// <summary>Aggregate statistics over the whole bank, one topic, or a filtered set.</summary>
public sealed class StatsSummary
{
    public int Correct { get; init; }
    public int Wrong { get; init; }
    public int Skipped { get; init; }

    /// <summary>Number of distinct questions that appear in the statistics.</summary>
    public int QuestionsAttempted { get; init; }

    /// <summary>Total answers given (correct or wrong, not counting skips).</summary>
    public int Answered => Correct + Wrong;

    /// <summary>Total presentations recorded (answers plus skips).</summary>
    public int Attempts => Correct + Wrong + Skipped;

    /// <summary>Success rate in [0,1], or null when nothing has been answered.</summary>
    public double? SuccessRate => Answered == 0 ? null : (double)Correct / Answered;
}
