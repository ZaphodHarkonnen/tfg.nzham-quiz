using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks practice-exam paper generation.</summary>
static class ExamBuilderTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Exam building", () =>
        {
            var paper = new ExamBuilder(seed: 99).Build(bank);
            runner.Check("exam has 60 questions", paper.Count == 60);
            runner.Check("exam has no duplicate questions", paper.Select(q => q.Qid).Distinct().Count() == 60);
            runner.Check("every topic is represented in the exam",
                bank.Topics.All(t => paper.Any(q => q.TopicSlug == t.Slug)));
            runner.Check("each topic contributes its weight",
                bank.Topics.All(t => paper.Count(q => q.TopicSlug == t.Slug) == t.Weight));
            runner.Check("exam contains only real bank questions",
                paper.All(q => bank.Questions.Contains(q)));

            // The builder is deterministic for a fixed seed.
            var samePaper = new ExamBuilder(seed: 99).Build(bank);
            runner.Check("exam build is deterministic for a seed",
                paper.Select(q => q.Qid).SequenceEqual(samePaper.Select(q => q.Qid)));
        });
    }
}
