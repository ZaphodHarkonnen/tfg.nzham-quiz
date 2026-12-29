using nzart_quiz.Services;
using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the practice-exam view model flow.</summary>
static class ExamViewModelTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;

        runner.Group("Exam view model", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());
            var exam = new ExamViewModel(bank, new ExamBuilder(seed: 5), store);
            runner.Check("exam starts on the start screen", exam.IsStart && exam.Phase == ExamPhase.Start);

            exam.StartCommand.Execute(null);
            runner.Check("starting the exam moves to in progress", exam.IsInProgress);
            runner.Check("exam has 60 questions", exam.TotalQuestions == 60);
            runner.Check("exam opens on the first question", exam.ProgressText == "Question 1 of 60");
            runner.Check("cannot go previous on the first question", !exam.CanGoPrevious);
            runner.Check("can go next on the first question", exam.CanGoNext);
            runner.Check("all questions start unanswered", exam.AnsweredCount == 0 && exam.UnansweredCount == 60);
            runner.Check("unanswered warning shows", exam.HasUnanswered);
            runner.Check("exam choices carry an accessible name of letter and text",
                exam.Choices.All(c => c.AutomationName == $"{c.Letter}) {c.Text}"));

            exam.SelectChoiceCommand.Execute(exam.Choices[0]);
            runner.Check("selecting a choice records an answer", exam.AnsweredCount == 1);
            runner.Check("the chosen choice is marked selected", exam.Choices[0].IsSelected);

            exam.SelectChoiceCommand.Execute(exam.Choices[2]);
            runner.Check("changing the answer keeps one answer", exam.AnsweredCount == 1);
            runner.Check("the new choice is selected", exam.Choices[2].IsSelected && !exam.Choices[0].IsSelected);

            exam.ClearChoiceCommand.Execute(null);
            runner.Check("clearing the answer removes it", exam.AnsweredCount == 0 && exam.Choices.All(c => !c.IsSelected));

            exam.PreviousCommand.Execute(null);
            runner.Check("previous does nothing on the first question", exam.ProgressText == "Question 1 of 60");
            exam.NextCommand.Execute(null);
            runner.Check("next advances", exam.ProgressText == "Question 2 of 60");
            runner.Check("can go previous on the second question", exam.CanGoPrevious);

            // Answer every question correctly.
            while (exam.CanGoPrevious)
                exam.PreviousCommand.Execute(null);
            for (var i = 0; i < exam.TotalQuestions; i++)
            {
                var correctIndex = exam.Questions[i].Answer;
                exam.SelectChoiceCommand.Execute(exam.Choices.First(c => c.Index == correctIndex));
                exam.NextCommand.Execute(null);
            }
            runner.Check("all questions answered", exam.AnsweredCount == 60 && !exam.HasUnanswered);

            exam.SubmitCommand.Execute(null);
            runner.Check("submitting shows the results", exam.IsResults);
            runner.Check("a perfect paper scores 60", exam.ScoreText.Contains("60 out of 60"));
            runner.Check("a perfect paper passes", exam.Passed);
            runner.Check("review has one row per question", exam.Review.Count == 60);
            runner.Check("review rows are all correct", exam.Review.All(r => r.WasCorrect && !r.ShowCorrectAnswer));
            runner.Check("exam answers feed the per-question statistics",
                store.GetOverallSummary().Correct == 60);

            var attempts = store.GetExamAttempts();
            runner.Check("one exam attempt recorded", attempts.Count == 1);
            runner.Check("recorded attempt keeps the score", attempts[0].Correct == 60 && attempts[0].Total == 60);
            runner.Check("recorded attempt passes", attempts[0].Passed);

            // Retry clears the answers but keeps the same questions.
            var firstQid = exam.Questions[0].Qid;
            exam.RetryCommand.Execute(null);
            runner.Check("retry returns to the exam", exam.IsInProgress);
            runner.Check("retry clears the answers", exam.AnsweredCount == 0);
            runner.Check("retry keeps the same paper", exam.Questions[0].Qid == firstQid);

            // Submitting a blank paper records skips and fails.
            exam.SubmitCommand.Execute(null);
            runner.Check("a blank paper scores zero", exam.ScoreText.Contains("0 out of 60"));
            runner.Check("a blank paper does not pass", !exam.Passed);
            runner.Check("blank answers are recorded as skips", store.GetOverallSummary().Skipped >= 60);
            runner.Check("a failing attempt is recorded", store.GetExamAttempts()[0].Correct == 0);
        });
    }
}
