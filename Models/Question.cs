namespace nzart_quiz.Models;

/// <summary>
/// A single multiple-choice question flattened out of the NZART question bank.
/// <see cref="Qid"/> is globally unique across the whole bank (topic slug + local id)
/// because question ids restart at 1 inside every topic.
/// </summary>
public sealed class Question
{
    /// <summary>Stable global identifier, e.g. "regulations-3". Used as the stats key.</summary>
    public required string Qid { get; init; }

    public required int TopicId { get; init; }
    public required string TopicName { get; init; }
    public required string TopicSlug { get; init; }

    /// <summary>Question id local to the topic (1..count).</summary>
    public required int LocalId { get; init; }

    /// <summary>Optional figure filename, e.g. "npn.jpg", or null.</summary>
    public string? Img { get; init; }

    public required string Prompt { get; init; }
    public required IReadOnlyList<string> Choices { get; init; }

    /// <summary>1-based index of the correct choice (matches the source data).</summary>
    public required int Answer { get; init; }

    /// <summary>0-based index of the correct choice.</summary>
    public int AnswerIndex => Answer - 1;

    public string CorrectChoice => Choices[AnswerIndex];
}
