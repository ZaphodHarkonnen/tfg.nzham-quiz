using nzart_quiz.Services;
using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the statistics screen's summary, rows and exam history.</summary>
static class StatsViewModelTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Stats view model", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());

            var vm = new StatsViewModel(bank, store);
            runner.Check("starts with no data", !vm.HasData);
            runner.Check("shows the empty summary", vm.OverallSummaryText == "No questions answered yet.");
            runner.Check("lists every question", vm.Rows.Count == bank.Questions.Count);
            runner.Check("lists every topic", vm.TopicRows.Count == bank.Topics.Count);
            runner.Check("no exam attempts yet", !vm.HasExamAttempts);

            var question = bank.Questions[0];
            store.RecordAttempt(question.Qid, question.Answer, isCorrect: true);
            store.RecordSkip(bank.Questions[1].Qid);
            store.RecordExamAttempt(total: 60, correct: 50, duration: TimeSpan.FromMinutes(40));
            vm.Refresh();

            var row = vm.Rows.First(r => r.Question == question.Prompt);
            runner.Check("the answered question's row shows the result",
                row.Correct == 1 && row.Wrong == 0 && Math.Abs(row.SuccessRateValue - 1.0) < 1e-9);
            runner.Check("has data after an attempt", vm.HasData);
            runner.Check("summary reports answered, skipped and seen",
                vm.OverallSummaryText.Contains("1 answered") &&
                vm.OverallSummaryText.Contains("1 skipped") &&
                vm.OverallSummaryText.Contains($"2 of {bank.Questions.Count} questions seen"));
            runner.Check("the topic rollup counts the question",
                vm.TopicRows.First(t => t.Topic == question.TopicName).Correct == 1);
            runner.Check("exam history is listed", vm.HasExamAttempts && vm.ExamRows.Count == 1);
        });
    }
}
