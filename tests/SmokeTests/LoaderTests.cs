using System.Text;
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

        runner.Group("Loader validation", () =>
        {
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects an empty bank",
                () => Load("""{"questionBank":[]}"""));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects a topic without a slug",
                () => Load("""
                    {"questionBank":[{"id":1,"topic":"Regulations","slug":"","weight":1,
                     "questionSet":[{"id":1,"question":"Q?","choices":["a","b"],"answer":1}]}]}
                    """));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects a question with one choice",
                () => Load("""
                    {"questionBank":[{"id":1,"topic":"Regulations","slug":"regulations","weight":1,
                     "questionSet":[{"id":1,"question":"Q?","choices":["a"],"answer":1}]}]}
                    """));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects an out-of-range answer",
                () => Load("""
                    {"questionBank":[{"id":1,"topic":"Regulations","slug":"regulations","weight":1,
                     "questionSet":[{"id":1,"question":"Q?","choices":["a","b"],"answer":3}]}]}
                    """));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects a question with no text",
                () => Load("""
                    {"questionBank":[{"id":1,"topic":"Regulations","slug":"regulations","weight":1,
                     "questionSet":[{"id":1,"question":"","choices":["a","b"],"answer":1}]}]}
                    """));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("rejects a duplicate question id",
                () => Load("""
                    {"questionBank":[{"id":1,"topic":"Regulations","slug":"regulations","weight":1,
                     "questionSet":[{"id":1,"question":"Q1","choices":["a","b"],"answer":1},
                                    {"id":1,"question":"Q2","choices":["a","b"],"answer":1}]}]}
                    """));
            runner.CheckThrows<QuestionBankLoader.QuestionBankException>("reports malformed JSON",
                () => Load("{ not json"));
        });
    }

    private static void Load(string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        QuestionBankLoader.Load(stream, "test bank");
    }
}

