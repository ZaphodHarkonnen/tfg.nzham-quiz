using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks question selection and filtering.</summary>
static class QuizEngineTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Quiz engine", () =>
        {
            var engine = new QuizEngine(seed: 42);

            // Filter by topic.
            var regSlugs = new HashSet<string> { "regulations" };
            var regFilter = new QuestionFilter { TopicSlugs = regSlugs };
            var regPool = engine.Eligible(bank.Questions, regFilter);
            runner.Check("regulations filter = 70 questions", regPool.Count == 70);
            runner.Check("filter only returns the topic", regPool.All(q => q.TopicSlug == "regulations"));

            // Unseen-only filter.
            var seen = new HashSet<string>(regPool.Take(10).Select(q => q.Qid), StringComparer.Ordinal);
            var unseenFilter = new QuestionFilter { TopicSlugs = regSlugs, UnseenOnly = true, SeenQids = seen };
            var unseenPool = engine.Eligible(bank.Questions, unseenFilter);
            runner.Check("unseen filter excludes seen qids",
                unseenPool.Count == 60 && !unseenPool.Any(q => seen.Contains(q.Qid)));

            // No immediate repeat.
            var pick1 = engine.Next(bank.Questions, new QuestionFilter());
            var pick2 = engine.Next(bank.Questions, new QuestionFilter(), avoidQid: pick1!.Qid);
            runner.Check("next avoids immediate repeat", pick2 is not null && pick2.Qid != pick1.Qid);
            runner.Check("next returns null for empty filter", engine.Next(bank.Questions,
                new QuestionFilter { TopicSlugs = new HashSet<string> { "does-not-exist" } }) is null);
        });
    }
}
