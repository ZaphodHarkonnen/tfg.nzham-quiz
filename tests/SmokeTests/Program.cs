using Microsoft.Data.Sqlite;
using nzart_quiz.Models;
using nzart_quiz.Services;
using nzart_quiz.ViewModels;

var failures = 0;

void Check(string label, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {label}");
    if (!ok) failures++;
}

static bool IsPng(byte[]? bytes) =>
    bytes is { Length: > 3 } && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;

static bool IsJpeg(byte[]? bytes) =>
    bytes is { Length: > 3 } && bytes[0] == 0xFF && bytes[1] == 0xD8;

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
var npnLight = PathResolver.ReadImage("npn.jpg", FigureTheme.Light);
var npnDark = PathResolver.ReadImage("npn.jpg", FigureTheme.Dark);
Check("a figure with an SVG master resolves to a rendered PNG for each theme",
    IsPng(npnLight) && IsPng(npnDark));
Check("the light and dark renderings are different images",
    npnLight is not null && npnDark is not null && !npnLight.SequenceEqual(npnDark));
var npnJpg = EmbeddedResources.ReadImage("npn.jpg");
Check("the original JPEG scan is still bundled", IsJpeg(npnJpg));
Check("every figure resolves to a themed rendering for both themes",
    bank.Questions.Where(q => q.Img is not null).Select(q => q.Img!).Distinct()
        .All(img => IsPng(PathResolver.ReadImage(img, FigureTheme.Light)) &&
                    IsPng(PathResolver.ReadImage(img, FigureTheme.Dark))));
Check("unknown image returns null", PathResolver.ReadImage("does-not-exist.png") is null);
Check("embedded image lookup is case-insensitive", PathResolver.ReadImage("NPN.JPG") is { Length: > 0 });
Check("a figure description is available for the recreated figure",
    FigureDescriptions.For("npn.jpg").Contains("NPN", StringComparison.Ordinal));
Check("figure descriptions match on base name too", FigureDescriptions.For("npn").Length > 0);
Check("every figure has a description",
    bank.Questions.Where(q => q.Img is not null).Select(q => q.Img!).Distinct()
        .All(img => FigureDescriptions.For(img).Length > 0));
Check("an unknown figure returns an empty description",
    FigureDescriptions.For("does-not-exist.jpg") == "" && FigureDescriptions.For(null) == "");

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

// --- exam building --------------------------------------------------------
var examBuilder = new ExamBuilder(seed: 99);
var paperQuestions = examBuilder.Build(bank);
Check("exam has 60 questions", paperQuestions.Count == 60);
Check("exam has no duplicate questions", paperQuestions.Select(q => q.Qid).Distinct().Count() == 60);
Check("every topic is represented in the exam",
    bank.Topics.All(t => paperQuestions.Any(q => q.TopicSlug == t.Slug)));
Check("each topic contributes its weight",
    bank.Topics.All(t => paperQuestions.Count(q => q.TopicSlug == t.Slug) == t.Weight));
Check("exam contains only real bank questions",
    paperQuestions.All(q => bank.Questions.Contains(q)));

// The builder is deterministic for a fixed seed.
var samePaper = new ExamBuilder(seed: 99).Build(bank);
Check("exam build is deterministic for a seed",
    paperQuestions.Select(q => q.Qid).SequenceEqual(samePaper.Select(q => q.Qid)));

// --- exam paper scoring ---------------------------------------------------
var paper = new ExamPaper(paperQuestions);
Check("new paper has no answers", paper.AnsweredCount == 0 && paper.UnansweredCount == 60);
Check("new paper scores zero", paper.Score == 0 && !paper.Passed);

// Answer the first 45 correctly and leave the rest blank.
for (var i = 0; i < 45; i++)
    paper.SetAnswer(i, paperQuestions[i].Answer);
Check("answered count tracks answers", paper.AnsweredCount == 45 && paper.UnansweredCount == 15);
Check("score counts correct answers", paper.Score == 45);
Check("45 of 60 is a pass", paper.Passed);

// Change one answer to wrong, then clear it.
paper.SetAnswer(0, paperQuestions[0].Answer == 1 ? 2 : 1);
Check("changing an answer updates the score", paper.Score == 44);
paper.SetAnswer(0, null);
Check("clearing an answer updates the counts", paper.AnswerAt(0) is null && paper.AnsweredCount == 44);

// Exactly the pass mark passes; one fewer does not.
var boundary = new ExamPaper(paperQuestions);
for (var i = 0; i < ExamRules.PassMark; i++)
    boundary.SetAnswer(i, paperQuestions[i].Answer);
Check("exactly the pass mark passes", boundary.Score == 40 && boundary.Passed);
boundary.SetAnswer(0, null);
Check("one below the pass mark fails", boundary.Score == 39 && !boundary.Passed);

// --- exam attempt storage -------------------------------------------------
using (var store = new StatsStore(dbPath))
{
    Check("no exam attempts recorded yet", store.GetExamAttempts().Count == 0);
    store.RecordExamAttempt(total: 60, correct: 47, duration: TimeSpan.FromMinutes(38));
    store.RecordExamAttempt(total: 60, correct: 33, duration: TimeSpan.FromMinutes(52));

    var attempts = store.GetExamAttempts();
    Check("two exam attempts recorded", attempts.Count == 2);
    // Most recent first.
    Check("most recent attempt is first", attempts[0].Correct == 33);
    Check("attempt keeps its score", attempts[1].Correct == 47 && attempts[1].Total == 60);
    Check("attempt keeps its duration", attempts[1].Duration == TimeSpan.FromMinutes(38));
    Check("attempt pass flag follows the pass mark", attempts[1].Passed && !attempts[0].Passed);

    store.Reset();
    Check("reset clears exam attempts", store.GetExamAttempts().Count == 0);
}

// --- exam view model flow -------------------------------------------------
using (var store = new StatsStore(dbPath))
{
    store.Reset();
    var exam = new ExamViewModel(bank, new ExamBuilder(seed: 5), store);
    Check("exam starts on the start screen", exam.IsStart && exam.Phase == ExamPhase.Start);

    exam.StartCommand.Execute(null);
    Check("starting the exam moves to in progress", exam.IsInProgress);
    Check("exam has 60 questions", exam.TotalQuestions == 60);
    Check("exam opens on the first question", exam.ProgressText == "Question 1 of 60");
    Check("cannot go previous on the first question", !exam.CanGoPrevious);
    Check("can go next on the first question", exam.CanGoNext);
    Check("all questions start unanswered", exam.AnsweredCount == 0 && exam.UnansweredCount == 60);
    Check("unanswered warning shows", exam.HasUnanswered);
    Check("exam choices carry an accessible name of letter and text",
        exam.Choices.All(c => c.AutomationName == $"{c.Letter}) {c.Text}"));

    exam.SelectChoiceCommand.Execute(exam.Choices[0]);
    Check("selecting a choice records an answer", exam.AnsweredCount == 1);
    Check("the chosen choice is marked selected", exam.Choices[0].IsSelected);

    exam.SelectChoiceCommand.Execute(exam.Choices[2]);
    Check("changing the answer keeps one answer", exam.AnsweredCount == 1);
    Check("the new choice is selected", exam.Choices[2].IsSelected && !exam.Choices[0].IsSelected);

    exam.ClearChoiceCommand.Execute(null);
    Check("clearing the answer removes it", exam.AnsweredCount == 0 && exam.Choices.All(c => !c.IsSelected));

    exam.PreviousCommand.Execute(null);
    Check("previous does nothing on the first question", exam.ProgressText == "Question 1 of 60");
    exam.NextCommand.Execute(null);
    Check("next advances", exam.ProgressText == "Question 2 of 60");
    Check("can go previous on the second question", exam.CanGoPrevious);

    // Answer every question correctly.
    while (exam.CanGoPrevious)
        exam.PreviousCommand.Execute(null);
    for (var i = 0; i < exam.TotalQuestions; i++)
    {
        var correctIndex = exam.Questions[i].Answer;
        exam.SelectChoiceCommand.Execute(exam.Choices.First(c => c.Index == correctIndex));
        exam.NextCommand.Execute(null);
    }
    Check("all questions answered", exam.AnsweredCount == 60 && !exam.HasUnanswered);

    exam.SubmitCommand.Execute(null);
    Check("submitting shows the results", exam.IsResults);
    Check("a perfect paper scores 60", exam.ScoreText.Contains("60 out of 60"));
    Check("a perfect paper passes", exam.Passed);
    Check("review has one row per question", exam.Review.Count == 60);
    Check("review rows are all correct", exam.Review.All(r => r.WasCorrect && !r.ShowCorrectAnswer));
    Check("exam answers feed the per-question statistics",
        store.GetOverallSummary().Correct == 60);

    var attempts = store.GetExamAttempts();
    Check("one exam attempt recorded", attempts.Count == 1);
    Check("recorded attempt keeps the score", attempts[0].Correct == 60 && attempts[0].Total == 60);
    Check("recorded attempt passes", attempts[0].Passed);

    // Retry clears the answers but keeps the same questions.
    var firstQid = exam.Questions[0].Qid;
    exam.RetryCommand.Execute(null);
    Check("retry returns to the exam", exam.IsInProgress);
    Check("retry clears the answers", exam.AnsweredCount == 0);
    Check("retry keeps the same paper", exam.Questions[0].Qid == firstQid);

    // Submitting a blank paper records skips and fails.
    exam.SubmitCommand.Execute(null);
    Check("a blank paper scores zero", exam.ScoreText.Contains("0 out of 60"));
    Check("a blank paper does not pass", !exam.Passed);
    Check("blank answers are recorded as skips",
        store.GetOverallSummary().Skipped >= 60);
    Check("a failing attempt is recorded", store.GetExamAttempts()[0].Correct == 0);
}

// --- view-model answer flow ----------------------------------------------
using (var store = new StatsStore(dbPath))
{
    var quiz = new QuizViewModel(bank, new QuizEngine(seed: 7), store);

    Check("quiz starts unanswered", !quiz.HasAnswered && quiz.Choices.Count == 4);
    Check("quiz shows a topic and prompt", quiz.TopicName.Length > 0 && quiz.QuestionText.Length > 0);
    Check("quiz choices carry an accessible name of letter and text",
        quiz.Choices.All(c => c.AutomationName == $"{c.Letter}) {c.Text}"));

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

    // Key-binding answers: AnswerByNumberCommand parses the string parameter the
    // key bindings pass from XAML, and is gated on the quiz being the active
    // screen and the question being unanswered.
    quiz.NextQuestionCommand.Execute(null);
    Check("key answer is enabled while active and unanswered",
        quiz.AnswerByNumberCommand.CanExecute("1") && quiz.AnswerByNumberCommand.CanExecute("4"));
    Check("key answer rejects a non-numeric parameter", !quiz.AnswerByNumberCommand.CanExecute("x"));

    quiz.AnswerByNumberCommand.Execute("2");
    Check("key answer command answers the question", quiz.HasAnswered);
    Check("key answer command selects the numbered choice",
        quiz.Choices.Single(c => c.IsSelected).Index == 2);
    Check("key answer is disabled once answered", !quiz.AnswerByNumberCommand.CanExecute("1"));

    quiz.NextQuestionCommand.Execute(null);
    Check("next is disabled until the question is answered", !quiz.NextQuestionCommand.CanExecute(null));
    Check("skip is enabled while the question is unanswered", quiz.SkipQuestionCommand.CanExecute(null));
    quiz.AnswerByNumberCommand.Execute("1");
    Check("next is enabled once the question is answered", quiz.NextQuestionCommand.CanExecute(null));
    Check("skip is disabled once the question is answered", !quiz.SkipQuestionCommand.CanExecute(null));

    // The shortcuts live on the window, so the quiz must report them as unusable
    // while another screen is on display.
    quiz.IsActive = false;
    Check("key answer is disabled while another screen is showing",
        !quiz.AnswerByNumberCommand.CanExecute("1"));
    Check("next is disabled while another screen is showing",
        !quiz.NextQuestionCommand.CanExecute(null));
    quiz.IsActive = true;
}

// --- figure accessibility -------------------------------------------------
using (var store = new StatsStore(dbPath))
{
    // A figure question must surface its description and both themed renderings
    // through the view model. Seed the engine until the first question is a
    // figure, so the check stays deterministic.
    string? description = null;
    for (var seed = 1; seed <= 600 && description is null; seed++)
    {
        var probe = new QuizViewModel(bank, new QuizEngine(seed), store);
        if (probe.Figure.HasImage && probe.Figure.Description.Length > 0 &&
            probe.Figure.LightImageBytes is not null && probe.Figure.DarkImageBytes is not null)
            description = probe.Figure.Description;
    }

    Check("a figure question exposes its screen-reader description",
        description is not null && description.Length > 0);
}

// --- main view model screen switching -------------------------------------
using (var store = new StatsStore(dbPath))
{
    store.Reset();
    var main = new MainViewModel(bank, store);
    Check("the quiz starts as the active screen", main.Quiz.IsActive);

    main.ShowStatsCommand.Execute(null);
    Check("switching to statistics deactivates the quiz", !main.Quiz.IsActive);
    main.ShowExamCommand.Execute(null);
    Check("switching to the exam leaves the quiz inactive", !main.Quiz.IsActive);
    main.ShowQuizCommand.Execute(null);
    Check("switching back to the quiz reactivates it", main.Quiz.IsActive);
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