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

    var overall = store.GetOverallSummary();
    Check("overall attempts = 3", overall.Attempts == 3);
    Check("overall correct = 2", overall.Correct == 2);

    // persistence across reopen
    store.Dispose();
    using var reopened = new StatsStore(dbPath);
    Check("stats persist after reopen", reopened.GetAllStats()[q.Qid].Correct == 2);

    reopened.Reset();
    Check("reset clears stats", reopened.GetOverallSummary().Attempts == 0);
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