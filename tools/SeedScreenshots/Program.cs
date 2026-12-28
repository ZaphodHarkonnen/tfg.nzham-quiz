using nzart_quiz.Services;

// Seeds a statistics database with deterministic sample data so documentation
// screenshots show realistic (and identical) numbers on every run.
//
// Usage:
//   dotnet run --project tools/SeedScreenshots -- <database path> <question bank path> [seed]
//
// The attempts are spread across every topic so the "By topic" table looks
// complete rather than showing a few topics with data and the rest at zero.
// Existing rows are cleared rather than the file being deleted, so an already
// running copy of the application can pick up the change with its Refresh
// button.

var dbPath = args.Length > 0 ? args[0] : StatsStore.DefaultDatabasePath();
var bankPath = args.Length > 1 ? args[1] : "data/nzart.json";
var seed = args.Length > 2 ? int.Parse(args[2]) : 20261228;

var bank = QuestionBankLoader.Load(bankPath);

using var store = new StatsStore(dbPath);
store.Reset();

var rng = new Random(seed);

// Aim for a plausible study session: a spread of topics, mostly correct with
// some wrong answers and a few skips. Every topic contributes so the per-topic
// table has no empty rows.
foreach (var topic in bank.Topics)
{
    var questions = bank.Questions
        .Where(q => q.TopicSlug == topic.Slug)
        .ToList();

    foreach (var question in questions)
    {
        // Most questions get one or two attempts, some are left untouched.
        var attempts = rng.Next(0, 3);
        for (var i = 0; i < attempts; i++)
        {
            var roll = rng.NextDouble();
            if (roll < 0.12)
            {
                store.RecordSkip(question.Qid);
            }
            else
            {
                var correct = roll < 0.80;
                var chosen = correct
                    ? question.Answer
                    : question.Answer % question.Choices.Count + 1;
                store.RecordAttempt(question.Qid, chosen, correct);
            }
        }
    }
}

var summary = store.GetOverallSummary();
Console.WriteLine(
    $"Seeded {dbPath}: {summary.Answered} answered " +
    $"({summary.Correct} correct, {summary.Wrong} wrong), {summary.Skipped} skipped, " +
    $"{summary.QuestionsAttempted} questions across {bank.Topics.Count} topics.");
