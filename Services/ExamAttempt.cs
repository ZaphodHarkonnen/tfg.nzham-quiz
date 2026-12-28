namespace nzart_quiz.Services;

/// <summary>A completed practice exam, as recorded for the statistics screen.</summary>
public sealed class ExamAttempt
{
    public required DateTimeOffset Timestamp { get; init; }
    public required int Total { get; init; }
    public required int Correct { get; init; }

    /// <summary>How long the exam took.</summary>
    public required TimeSpan Duration { get; init; }

    public bool Passed => Correct >= ExamRules.PassMark;

    public double Percentage => Total == 0 ? 0 : (double)Correct / Total;
}
