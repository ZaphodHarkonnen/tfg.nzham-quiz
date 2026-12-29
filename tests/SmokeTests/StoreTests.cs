using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks the SQLite statistics store and its exam history.</summary>
static class StoreTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Store", () =>
        {
            var dbPath = context.NewDatabasePath();
            using var store = new StatsStore(dbPath);

            var q = bank.Questions[0];
            store.RecordAttempt(q.Qid, q.Answer, isCorrect: true);
            store.RecordAttempt(q.Qid, 1, isCorrect: false);
            store.RecordAttempt(q.Qid, q.Answer, isCorrect: true);

            var stats = store.GetAllStats();
            runner.Check("stats has the attempted question", stats.ContainsKey(q.Qid));
            var s = stats[q.Qid];
            runner.Check("correct count = 2", s.Correct == 2);
            runner.Check("wrong count = 1", s.Wrong == 1);
            runner.Check("success rate ≈ 0.667", Math.Abs((s.SuccessRate ?? 0) - 2.0 / 3.0) < 1e-9);

            // Skips are tracked separately and do not affect the success rate.
            store.RecordSkip(q.Qid);
            var afterSkip = store.GetAllStats()[q.Qid];
            runner.Check("skip count = 1", afterSkip.Skipped == 1);
            runner.Check("skip does not change correct/wrong", afterSkip.Correct == 2 && afterSkip.Wrong == 1);
            runner.Check("skip does not change success rate", Math.Abs((afterSkip.SuccessRate ?? 0) - 2.0 / 3.0) < 1e-9);
            runner.Check("skip counts as an attempt", afterSkip.Attempts == 4 && afterSkip.Answered == 3);

            var overall = store.GetOverallSummary();
            runner.Check("overall attempts includes skips = 4", overall.Attempts == 4);
            runner.Check("overall answered excludes skips = 3", overall.Answered == 3);
            runner.Check("overall correct = 2", overall.Correct == 2);
            runner.Check("overall skipped = 1", overall.Skipped == 1);
            // "Seen" counts distinct questions, so one question answered several
            // times is still one question seen.
            runner.Check("overall questions seen counts distinct questions = 1", overall.QuestionsSeen == 1);

            // Persistence across reopen.
            store.Dispose();
            using var reopened = new StatsStore(dbPath);
            runner.Check("stats persist after reopen", reopened.GetAllStats()[q.Qid].Correct == 2);
            runner.Check("skips persist after reopen", reopened.GetAllStats()[q.Qid].Skipped == 1);

            reopened.Reset();
            runner.Check("reset clears stats", reopened.GetOverallSummary().Attempts == 0);
        });

        runner.Group("Exam attempt storage", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());
            runner.Check("no exam attempts recorded yet", store.GetExamAttempts().Count == 0);
            store.RecordExamAttempt(total: 60, correct: 47, duration: TimeSpan.FromMinutes(38));
            store.RecordExamAttempt(total: 60, correct: 33, duration: TimeSpan.FromMinutes(52));

            var attempts = store.GetExamAttempts();
            runner.Check("two exam attempts recorded", attempts.Count == 2);
            // Most recent first.
            runner.Check("most recent attempt is first", attempts[0].Correct == 33);
            runner.Check("attempt keeps its score", attempts[1].Correct == 47 && attempts[1].Total == 60);
            runner.Check("attempt keeps its duration", attempts[1].Duration == TimeSpan.FromMinutes(38));
            runner.Check("attempt pass flag follows the pass mark", attempts[1].Passed && !attempts[0].Passed);

            store.Reset();
            runner.Check("reset clears exam attempts", store.GetExamAttempts().Count == 0);
        });

        runner.Group("Single-stat lookup", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());
            runner.Check("an unknown question has no stat", !store.TryGetStat("does-not-exist", out _));

            var q = bank.Questions[0];
            store.RecordAttempt(q.Qid, q.Answer, isCorrect: true);
            runner.Check("a known question returns its stat",
                store.TryGetStat(q.Qid, out var stat) && stat.Correct == 1);
        });
    }
}
