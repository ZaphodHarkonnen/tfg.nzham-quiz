using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks the question bank loads and its shape is valid.</summary>
static class LoaderTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Loader", () =>
        {
            runner.Check("600 questions loaded", bank.Questions.Count == 600);
            runner.Check("30 topics loaded", bank.Topics.Count == 30);
            runner.Check("no duplicate qids", bank.Questions.Select(q => q.Qid).Distinct().Count() == 600);
            runner.Check("all answers in range", bank.Questions.All(q => q.Answer >= 1 && q.Answer <= q.Choices.Count));
            runner.Check("qid format", bank.Questions.All(q => q.Qid == $"{q.TopicSlug}-{q.LocalId}"));
            runner.Check("every topic contributes questions",
                bank.Topics.All(t => bank.Questions.Any(q => q.TopicSlug == t.Slug)));
            runner.Check("image questions present", bank.Questions.Any(q => q.Img is not null));
            runner.Check("an image question resolves to an existing file",
                bank.Questions.Where(q => q.Img is not null).All(q => File.Exists(PathResolver.ResolveImage(q.Img!))));
        });
    }
}
