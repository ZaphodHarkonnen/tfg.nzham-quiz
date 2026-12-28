using nzart_quiz.Models;

namespace nzart_quiz.Services;

/// <summary>Fixed rules for the NZART practice exam.</summary>
public static class ExamRules
{
    /// <summary>Number of correct answers needed to pass the exam.</summary>
    public const int PassMark = 40;
}

/// <summary>
/// Builds a practice exam paper.
///
/// For each topic it draws a random sample of <see cref="Topic.Weight"/>
/// questions, so the paper always holds the same number of questions as the real
/// exam (the topic weights sum to that number). The finished paper is shuffled so
/// questions from different topics are mixed rather than grouped.
/// </summary>
public sealed class ExamBuilder
{
    private readonly Random _random;

    public ExamBuilder(int? seed = null)
        => _random = seed is null ? new Random() : new Random(seed.Value);

    /// <summary>Builds a new paper from the whole question bank.</summary>
    public IReadOnlyList<Question> Build(QuestionBank bank)
    {
        var paper = new List<Question>();

        foreach (var topic in bank.Topics)
        {
            var pool = bank.Questions
                .Where(q => q.TopicSlug == topic.Slug)
                .ToList();

            // A topic can never contribute more questions than it holds.
            var take = Math.Min(topic.Weight, pool.Count);
            AppendSample(paper, pool, take);
        }

        Shuffle(paper);
        return paper;
    }

    /// <summary>Moves <paramref name="count"/> randomly chosen items to the front.</summary>
    private void AppendSample(List<Question> into, List<Question> pool, int count)
    {
        for (var i = 0; i < count && i < pool.Count; i++)
        {
            var j = _random.Next(i, pool.Count);
            (pool[i], pool[j]) = (pool[j], pool[i]);
            into.Add(pool[i]);
        }
    }

    private void Shuffle<T>(IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
