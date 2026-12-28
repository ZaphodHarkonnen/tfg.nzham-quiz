using Microsoft.Data.Sqlite;
using nzart_quiz.Services;
using nzart_quiz.ViewModels;

var failures = 0;

void Check(string label, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {label}");
    if (!ok) failures++;
}

var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "nzart.json");

// --- loader ---------------------------------------------------------------
var bank = QuestionBankLoader.Load(dataPath);
Check("600 questions loaded", bank.Questions.Count == 600);
Check("30 topics loaded", bank.Topics.Count == 30);
Check("no duplicate qids", bank.Questions.Select(q => q.Qid).Distinct().Count() == 600);
Check("all answers in range", bank.Questions.All(q => q.Answer >= 1 && q.Answer <= q.Choices.Count));
Check("qid format", bank.Questions.All(q => q.Qid == $"{q.TopicSlug}-{q.LocalId}"));
Check("every topic contributes questions", bank.Topics.All(t => bank.Questions.Any(q => q.TopicSlug == t.Slug)));
var withImg = bank.Questions.Count(q => q.Img is not null);
Check("image questions present", withImg > 0);
Check("an image question resolves to an existing file",
    bank.Questions.Where(q => q.Img is not null).All(q => File.Exists(PathResolver.ResolveImage(q.Img!))));

// --- embedded resources ---------------------------------------------------
Check("question bank is embedded in the binary", EmbeddedResources.HasQuestionBank);
using (var embeddedBankStream = EmbeddedResources.OpenQuestionBank())
{
    Check("embedded question bank opens", embeddedBankStream is not null);
    var embeddedBank = QuestionBankLoader.Load(embeddedBankStream!, "embedded");
    Check("embedded bank loads 600 questions", embeddedBank.Questions.Count == 600);
}
Check("every question's figure is readable from embedded resources",
    bank.Questions.Where(q => q.Img is not null).All(q => PathResolver.ReadImage(q.Img!) is { Length: > 0 }));
var npn = PathResolver.ReadImage("npn.jpg");
Check("embedded image has JPEG magic bytes", npn is { Length: > 3 } && npn[0] == 0xFF && npn[1] == 0xD8);
Check("unknown image returns null", PathResolver.ReadImage("does-not-exist.png") is null);
Check("embedded image lookup is case-insensitive", PathResolver.ReadImage("NPN.JPG") is { Length: > 0 });

// --- store ----------------------------------------------------------------
var dbPath = Path.Combine(Path.GetTempPath(), $"nzart-quiz-test-{Guid.NewGuid():N}.db");
using (var store = new StatsStore(dbPath))
{
    var q = bank.Questions[0];
    store.RecordAttempt(q.Qid, q.Answer, isCorrect: true);
    store.RecordAttempt(q.Qid, 1, isCorrect: false);
    store.RecordAttempt(q.Qid, q.Answer, isCorrect: true);

    var stats = store.GetAllStats();
    Check("stats has the attempted question", stats.ContainsKey(q.Qid));
    var s = stats[q.Qid];
    Check("correct count = 2", s.Correct == 2);
    Check("wrong count = 1", s.Wrong == 1);
    Check("success rate ≈ 0.667", Math.Abs((s.SuccessRate ?? 0) - 2.0 / 3.0) < 1e-9);

    // skips are tracked separately and do not affect the success rate
    store.RecordSkip(q.Qid);
    var afterSkip = store.GetAllStats()[q.Qid];
    Check("skip count = 1", afterSkip.Skipped == 1);
    Check("skip does not change correct/wrong", afterSkip.Correct == 2 && afterSkip.Wrong == 1);
    Check("skip does not change success rate", Math.Abs((afterSkip.SuccessRate ?? 0) - 2.0 / 3.0) < 1e-9);
    Check("skip counts as an attempt", afterSkip.Attempts == 4 && afterSkip.Answered == 3);

    var overall = store.GetOverallSummary();
    Check("overall attempts includes skips = 4", overall.Attempts == 4);
    Check("overall answered excludes skips = 3", overall.Answered == 3);
    Check("overall correct = 2", overall.Correct == 2);
    Check("overall skipped = 1", overall.Skipped == 1);
    // "seen" counts distinct questions, so one question answered several times
    // is still one question seen. This is why answer totals can exceed seen.
    Check("overall questions seen counts distinct questions = 1", overall.QuestionsSeen == 1);

    // persistence across reopen
    store.Dispose();
    using var reopened = new StatsStore(dbPath);
    Check("stats persist after reopen", reopened.GetAllStats()[q.Qid].Correct == 2);
    Check("skips persist after reopen", reopened.GetAllStats()[q.Qid].Skipped == 1);

    reopened.Reset();
    Check("reset clears stats", reopened.GetOverallSummary().Attempts == 0);
}

// --- schema migration from v1 (pre-skip) to v2 ----------------------------
{
    var legacyPath = Path.Combine(Path.GetTempPath(), $"nzart-quiz-legacy-{Guid.NewGuid():N}.db");
    using (var legacy = new SqliteConnection(new SqliteConnectionStringBuilder
    {
        DataSource = legacyPath,
        Mode = SqliteOpenMode.ReadWriteCreate,
    }.ToString()))
    {
        legacy.Open();
        using var create = legacy.CreateCommand();
        create.CommandText = """
            CREATE TABLE meta (key TEXT PRIMARY KEY, value TEXT NOT NULL);
            CREATE TABLE question_stats (
                qid TEXT PRIMARY KEY, correct INTEGER NOT NULL DEFAULT 0,
                wrong INTEGER NOT NULL DEFAULT 0, last_seen TEXT, last_result INTEGER);
            CREATE TABLE attempts (
                id INTEGER PRIMARY KEY AUTOINCREMENT, qid TEXT NOT NULL,
                ts TEXT NOT NULL, chosen INTEGER NOT NULL, correct INTEGER NOT NULL);
            INSERT INTO meta(key, value) VALUES ('schema_version', '1');
            INSERT INTO question_stats(qid, correct, wrong, last_seen, last_result)
                VALUES ('regulations-1', 5, 2, '2026-01-01T00:00:00+00:00', 1);
            """;
        create.ExecuteNonQuery();
    }

    using var migrated = new StatsStore(legacyPath);
    var migratedStat = migrated.GetAllStats()["regulations-1"];
    Check("migration keeps existing data", migratedStat.Correct == 5 && migratedStat.Wrong == 2);
    Check("migration adds skipped column defaulting to 0", migratedStat.Skipped == 0);
    migrated.RecordSkip("regulations-1");
    Check("skip works on a migrated database", migrated.GetAllStats()["regulations-1"].Skipped == 1);
    File.Delete(legacyPath);
}

// --- quiz engine ----------------------------------------------------------
var engine = new QuizEngine(seed: 42);

// filter by topic
var regSlugs = new HashSet<string> { "regulations" };
var regFilter = new QuestionFilter { TopicSlugs = regSlugs };
var regPool = engine.Eligible(bank.Questions, regFilter);
Check("regulations filter = 70 questions", regPool.Count == 70);
Check("filter only returns the topic", regPool.All(q => q.TopicSlug == "regulations"));

// unseen-only filter
var seen = new HashSet<string>(regPool.Take(10).Select(q => q.Qid), StringComparer.Ordinal);
var unseenFilter = new QuestionFilter { TopicSlugs = regSlugs, UnseenOnly = true, SeenQids = seen };
var unseenPool = engine.Eligible(bank.Questions, unseenFilter);
Check("unseen filter excludes seen qids", unseenPool.Count == 60 && !unseenPool.Any(q => seen.Contains(q.Qid)));

// no-immediate-repeat
var pick1 = engine.Next(bank.Questions, new QuestionFilter());
var pick2 = engine.Next(bank.Questions, new QuestionFilter(), avoidQid: pick1!.Qid);
Check("next avoids immediate repeat", pick2 is not null && pick2.Qid != pick1.Qid);
Check("next returns null for empty filter", engine.Next(bank.Questions,
    new QuestionFilter { TopicSlugs = new HashSet<string> { "does-not-exist" } }) is null);

// --- view-model answer flow ----------------------------------------------
using (var store = new StatsStore(dbPath))
{
    var quiz = new QuizViewModel(bank, new QuizEngine(seed: 7), store);

    Check("quiz starts unanswered", !quiz.HasAnswered && quiz.Choices.Count == 4);
    Check("quiz shows a topic and prompt", quiz.TopicName.Length > 0 && quiz.QuestionText.Length > 0);

    // Find and click the correct choice.
    var correctChoice = quiz.Choices.First(c => c.Index == FindAnswer(quiz, bank));
    quiz.SelectChoiceCommand.Execute(correctChoice);

    Check("correct answer registers", quiz.HasAnswered && quiz.WasCorrect);
    Check("correct choice is highlighted", correctChoice.IsCorrectChoice);
    Check("feedback mentions correct", quiz.FeedbackText.Contains("Correct"));
    Check("no wrong highlight on success", quiz.Choices.All(c => !c.IsWrongChoice));

    // Next question should reset state.
    var firstQid = FindQid(bank, quiz.QuestionText);
    quiz.NextQuestionCommand.Execute(null);
    Check("next clears feedback", !quiz.HasAnswered && !quiz.WasCorrect);
    Check("next loads a different question", quiz.QuestionText != "" && FindQid(bank, quiz.QuestionText) != firstQid);

    // Force a wrong answer: pick any choice that is not correct.
    var answerIdx = FindAnswer(quiz, bank);
    var wrongChoice = quiz.Choices.First(c => c.Index != answerIdx);
    quiz.SelectChoiceCommand.Execute(wrongChoice);
    Check("wrong answer registers", quiz.HasAnswered && !quiz.WasCorrect);
    Check("wrong choice highlighted", wrongChoice.IsWrongChoice);
    Check("correct choice revealed", quiz.Choices.Single(c => c.IsCorrectChoice).Index == answerIdx);
    Check("feedback reveals correct answer", quiz.FeedbackText.Contains("Incorrect"));

    // Re-clicking after answering must not change anything.
    var feedbackBefore = quiz.FeedbackText;
    quiz.SelectChoiceCommand.Execute(correctChoice);
    Check("answer is locked after submit", quiz.FeedbackText == feedbackBefore);

    // Number-key selection: SelectByIndex drives the same submit path.
    quiz.NextQuestionCommand.Execute(null);
    var keyAnswerIdx = FindAnswer(quiz, bank);
    Check("number key selects a valid choice", quiz.SelectByIndex(keyAnswerIdx));
    Check("number key answer registers", quiz.HasAnswered && quiz.WasCorrect);
    Check("number key rejects out-of-range index", !quiz.SelectByIndex(99));
    Check("number key ignored after answering", !quiz.SelectByIndex(1));

    quiz.NextQuestionCommand.Execute(null);
    var wrongIdx = FindAnswer(quiz, bank) == 1 ? 2 : 1;
    Check("number key wrong answer registers", quiz.SelectByIndex(wrongIdx) && !quiz.WasCorrect);
    Check("number key marks wrong choice", quiz.Choices.Single(c => c.IsWrongChoice).Index == wrongIdx);

    // Skipping: reveals the answer, marks the question seen, counts as a skip.
    quiz.NextQuestionCommand.Execute(null);
    var skippedQid = FindQid(bank, quiz.QuestionText);
    var skippedAnswerIdx = FindAnswer(quiz, bank);
    Check("skip succeeds on an unanswered question", quiz.Skip());
    Check("skip marks the question as answered state", quiz.HasAnswered);
    Check("skip is not counted as correct", !quiz.WasCorrect);
    Check("skip is flagged as skipped", quiz.WasSkipped);
    Check("skip reveals the correct answer", quiz.Choices.Single(c => c.IsCorrectChoice).Index == skippedAnswerIdx);
    Check("skip feedback says Skipped", quiz.FeedbackText.StartsWith("Skipped"));
    Check("skip is not shown as wrong", quiz.Choices.All(c => !c.IsWrongChoice));
    Check("skip records a skip in the store", store.GetAllStats()[skippedQid].Skipped == 1);
    Check("skip does not record a wrong answer", store.GetAllStats()[skippedQid].Wrong == 0);
    Check("skip cannot be repeated", !quiz.Skip());
    Check("skip ignored after answering", !quiz.Skip());

    // A skipped question still counts as seen for the unseen-only filter.
    var skippedSeen = store.GetAllStats().Keys.ToHashSet(StringComparer.Ordinal);
    Check("skipped question counts as seen", skippedSeen.Contains(skippedQid));

    // Next clears the skipped flag.
    quiz.NextQuestionCommand.Execute(null);
    Check("next clears the skipped flag", !quiz.WasSkipped && !quiz.HasAnswered);

    // Filter to a single topic and confirm it is respected.
    var firstTopicSlug = bank.Topics[0].Slug;
    quiz.ApplyFilter(new QuestionFilter
    {
        TopicSlugs = new HashSet<string> { firstTopicSlug },
    });
    var picksAllCorrectTopic = Enumerable.Range(0, 25)
        .All(_ => { quiz.NextQuestionCommand.Execute(null); return FindTopic(bank, quiz.QuestionText) == firstTopicSlug; });
    Check("topic filter is respected across picks", picksAllCorrectTopic);
}

Console.WriteLine();
Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;

static int FindAnswer(QuizViewModel quiz, QuestionBank bank)
    => bank.Questions.First(q => q.Prompt == quiz.QuestionText).Answer;

static string FindQid(QuestionBank bank, string prompt)
    => bank.Questions.First(q => q.Prompt == prompt).Qid;

static string FindTopic(QuestionBank bank, string prompt)
    => bank.Questions.First(q => q.Prompt == prompt).TopicSlug;