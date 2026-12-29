using nzart_quiz.Services;
using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the quiz view model answer flow.</summary>
static class QuizViewModelTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Quiz view model", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());
            var quiz = new QuizViewModel(bank, new QuizEngine(seed: 7), store);

            runner.Check("quiz starts unanswered", !quiz.HasAnswered && quiz.Choices.Count == 4);
            runner.Check("quiz shows a topic and prompt", quiz.TopicName.Length > 0 && quiz.QuestionText.Length > 0);
            runner.Check("quiz choices carry an accessible name of letter and text",
                quiz.Choices.All(c => c.AutomationName == $"{c.Letter}) {c.Text}"));

            // Answer correctly.
            var correctChoice = quiz.Choices.First(c => c.Index == FindAnswer(quiz, bank));
            quiz.SelectChoiceCommand.Execute(correctChoice);

            runner.Check("correct answer registers", quiz.HasAnswered && quiz.WasCorrect);
            runner.Check("correct choice is highlighted", correctChoice.IsCorrectChoice);
            runner.Check("feedback mentions correct", quiz.FeedbackText.Contains("Correct"));
            runner.Check("per-question stat line is shown", quiz.PerQuestionStatText.Contains("This question:"));
            runner.Check("no wrong highlight on success", quiz.Choices.All(c => !c.IsWrongChoice));

            // Next question should reset state.
            var firstQid = FindQid(bank, quiz.QuestionText);
            quiz.NextQuestionCommand.Execute(null);
            runner.Check("next clears feedback", !quiz.HasAnswered && !quiz.WasCorrect);
            runner.Check("next loads a different question",
                quiz.QuestionText != "" && FindQid(bank, quiz.QuestionText) != firstQid);

            // Force a wrong answer: pick any choice that is not correct.
            var answerIdx = FindAnswer(quiz, bank);
            var wrongChoice = quiz.Choices.First(c => c.Index != answerIdx);
            quiz.SelectChoiceCommand.Execute(wrongChoice);
            runner.Check("wrong answer registers", quiz.HasAnswered && !quiz.WasCorrect);
            runner.Check("wrong choice highlighted", wrongChoice.IsWrongChoice);
            runner.Check("correct choice revealed", quiz.Choices.Single(c => c.IsCorrectChoice).Index == answerIdx);
            runner.Check("feedback reveals correct answer", quiz.FeedbackText.Contains("Incorrect"));

            // Re-clicking after answering must not change anything.
            var feedbackBefore = quiz.FeedbackText;
            quiz.SelectChoiceCommand.Execute(correctChoice);
            runner.Check("answer is locked after submit", quiz.FeedbackText == feedbackBefore);

            // Number-key selection: SelectByIndex drives the same submit path.
            quiz.NextQuestionCommand.Execute(null);
            var keyAnswerIdx = FindAnswer(quiz, bank);
            runner.Check("number key selects a valid choice", quiz.SelectByIndex(keyAnswerIdx));
            runner.Check("number key answer registers", quiz.HasAnswered && quiz.WasCorrect);
            runner.Check("number key rejects out-of-range index", !quiz.SelectByIndex(99));
            runner.Check("number key ignored after answering", !quiz.SelectByIndex(1));

            quiz.NextQuestionCommand.Execute(null);
            var wrongIdx = FindAnswer(quiz, bank) == 1 ? 2 : 1;
            runner.Check("number key wrong answer registers", quiz.SelectByIndex(wrongIdx) && !quiz.WasCorrect);
            runner.Check("number key marks wrong choice", quiz.Choices.Single(c => c.IsWrongChoice).Index == wrongIdx);

            // Skipping: reveals the answer, marks the question seen, counts as a skip.
            quiz.NextQuestionCommand.Execute(null);
            var skippedQid = FindQid(bank, quiz.QuestionText);
            var skippedAnswerIdx = FindAnswer(quiz, bank);
            runner.Check("skip succeeds on an unanswered question", quiz.Skip());
            runner.Check("skip marks the question as answered state", quiz.HasAnswered);
            runner.Check("skip is not counted as correct", !quiz.WasCorrect);
            runner.Check("skip is flagged as skipped", quiz.WasSkipped);
            runner.Check("skip reveals the correct answer",
                quiz.Choices.Single(c => c.IsCorrectChoice).Index == skippedAnswerIdx);
            runner.Check("skip feedback says Skipped", quiz.FeedbackText.StartsWith("Skipped"));
            runner.Check("skip is not shown as wrong", quiz.Choices.All(c => !c.IsWrongChoice));
            runner.Check("skip records a skip in the store", store.GetAllStats()[skippedQid].Skipped == 1);
            runner.Check("skip does not record a wrong answer", store.GetAllStats()[skippedQid].Wrong == 0);
            runner.Check("skip cannot be repeated", !quiz.Skip());
            runner.Check("skip ignored after answering", !quiz.Skip());

            // A skipped question still counts as seen for the unseen-only filter.
            var skippedSeen = store.GetAllStats().Keys.ToHashSet(StringComparer.Ordinal);
            runner.Check("skipped question counts as seen", skippedSeen.Contains(skippedQid));

            // Next clears the skipped flag.
            quiz.NextQuestionCommand.Execute(null);
            runner.Check("next clears the skipped flag", !quiz.WasSkipped && !quiz.HasAnswered);

            // Filter to a single topic and confirm it is respected.
            var firstTopicSlug = bank.Topics[0].Slug;
            quiz.ApplyFilter(new QuestionFilter
            {
                TopicSlugs = new HashSet<string> { firstTopicSlug },
            });
            var picksAllCorrectTopic = Enumerable.Range(0, 25).All(_ =>
            {
                quiz.NextQuestionCommand.Execute(null);
                return FindTopic(bank, quiz.QuestionText) == firstTopicSlug;
            });
            runner.Check("topic filter is respected across picks", picksAllCorrectTopic);

            // Key-binding answers: AnswerByNumberCommand parses the string parameter
            // the key bindings pass from XAML, and is gated on the quiz being the
            // active screen and the question being unanswered.
            quiz.NextQuestionCommand.Execute(null);
            runner.Check("key answer is enabled while active and unanswered",
                quiz.AnswerByNumberCommand.CanExecute("1") && quiz.AnswerByNumberCommand.CanExecute("4"));
            runner.Check("key answer rejects a non-numeric parameter", !quiz.AnswerByNumberCommand.CanExecute("x"));

            quiz.AnswerByNumberCommand.Execute("2");
            runner.Check("key answer command answers the question", quiz.HasAnswered);
            runner.Check("key answer command selects the numbered choice",
                quiz.Choices.Single(c => c.IsSelected).Index == 2);
            runner.Check("key answer is disabled once answered", !quiz.AnswerByNumberCommand.CanExecute("1"));

            quiz.NextQuestionCommand.Execute(null);
            runner.Check("next is disabled until the question is answered", !quiz.NextQuestionCommand.CanExecute(null));
            runner.Check("skip is enabled while the question is unanswered", quiz.SkipQuestionCommand.CanExecute(null));
            quiz.AnswerByNumberCommand.Execute("1");
            runner.Check("next is enabled once the question is answered", quiz.NextQuestionCommand.CanExecute(null));
            runner.Check("skip is disabled once the question is answered", !quiz.SkipQuestionCommand.CanExecute(null));

            // The shortcuts live on the window, so the quiz must report them as
            // unusable while another screen is on display.
            quiz.IsActive = false;
            runner.Check("key answer is disabled while another screen is showing",
                !quiz.AnswerByNumberCommand.CanExecute("1"));
            runner.Check("next is disabled while another screen is showing",
                !quiz.NextQuestionCommand.CanExecute(null));
            quiz.IsActive = true;
        });
    }

    // The view model does not expose the current question, so the tests look it up
    // by prompt text. Recommendation 19 will replace this with a direct seam.
    private static int FindAnswer(QuizViewModel quiz, QuestionBank bank)
        => bank.Questions.First(q => q.Prompt == quiz.QuestionText).Answer;

    private static string FindQid(QuestionBank bank, string prompt)
        => bank.Questions.First(q => q.Prompt == prompt).Qid;

    private static string FindTopic(QuestionBank bank, string prompt)
        => bank.Questions.First(q => q.Prompt == prompt).TopicSlug;
}
