using nzart_quiz.Models;

namespace nzart_quiz.Services;

/// <summary>A topic (section) of the question bank.</summary>
public sealed class Topic
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Slug { get; init; }
    public required int QuestionCount { get; init; }

    /// <summary>Exam weighting from the source data; also used to order sections.</summary>
    public required int Weight { get; init; }
}

/// <summary>The fully loaded question bank.</summary>
public sealed class QuestionBank
{
    public required string SourcePath { get; init; }
    public required IReadOnlyList<Topic> Topics { get; init; }
    public required IReadOnlyList<Question> Questions { get; init; }
}
