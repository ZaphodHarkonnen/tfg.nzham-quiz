using nzart_quiz.Models;

namespace nzart_quiz.Services;

/// <summary>
/// Chooses which question to present next.
///
/// Filtering by topic is intentionally supported from day one (see
/// <see cref="QuestionFilter"/>) so the planned "focus on a section" feature
/// is a UI change rather than a data-layer change.
/// </summary>
public sealed class QuizEngine
{
    private readonly Random _random;

    public QuizEngine(int? seed = null)
    {
        _random = seed is null ? new Random() : new Random(seed.Value);
    }

    /// <summary>All questions (or a filtered subset) eligible to be asked.</summary>
    public IReadOnlyList<Question> Eligible(IReadOnlyList<Question> all, QuestionFilter filter)
        => all.Where(filter.Matches).ToList();

    /// <summary>
    /// Picks a random question from <paramref name="all"/> matching the filter.
    /// Avoids <paramref name="avoidQid"/> when any other question is available,
    /// so the same question is not shown twice in a row.
    /// </summary>
    public Question? Next(IReadOnlyList<Question> all, QuestionFilter filter, string? avoidQid = null)
    {
        var pool = Eligible(all, filter);
        if (pool.Count == 0)
            return null;

        if (pool.Count > 1 && avoidQid is not null)
        {
            var withoutPrevious = pool.Where(q => !string.Equals(q.Qid, avoidQid, StringComparison.Ordinal)).ToList();
            if (withoutPrevious.Count > 0)
                pool = withoutPrevious;
        }

        return pool[_random.Next(pool.Count)];
    }
}

/// <summary>
/// Selects a subset of the bank by topic and/or "not yet seen" status.
/// An empty filter matches everything.
/// </summary>
public sealed class QuestionFilter
{
    /// <summary>Topic slugs to include; empty means "all topics".</summary>
    public IReadOnlySet<string> TopicSlugs { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    /// <summary>When true, only questions with no recorded attempts are eligible.</summary>
    public bool UnseenOnly { get; init; }

    /// <summary>Qids known to have been attempted; used when <see cref="UnseenOnly"/> is set.</summary>
    public IReadOnlySet<string> SeenQids { get; init; } = new HashSet<string>(StringComparer.Ordinal);

    public bool Matches(Question q)
    {
        if (TopicSlugs.Count > 0 && !TopicSlugs.Contains(q.TopicSlug))
            return false;

        if (UnseenOnly && SeenQids.Contains(q.Qid))
            return false;

        return true;
    }
}
