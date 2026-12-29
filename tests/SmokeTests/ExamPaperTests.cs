using nzart_quiz.Models;
using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Checks practice-exam scoring against the pass mark.</summary>
static class ExamPaperTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var questions = new ExamBuilder(seed: 99).Build(context.Bank);
        var paper = new ExamPaper(questions);

        runner.Group("Exam scoring", () =>
        {
            runner.Check("new paper has no answers", paper.AnsweredCount == 0 && paper.UnansweredCount == 60);
            runner.Check("new paper scores zero", paper.Score == 0 && !paper.Passed);

            // Answer the first 45 correctly and leave the rest blank.
            for (var i = 0; i < 45; i++)
                paper.SetAnswer(i, questions[i].Answer);
            runner.Check("answered count tracks answers", paper.AnsweredCount == 45 && paper.UnansweredCount == 15);
            runner.Check("score counts correct answers", paper.Score == 45);
            runner.Check("45 of 60 is a pass", paper.Passed);

            // Change one answer to wrong, then clear it.
            paper.SetAnswer(0, questions[0].Answer == 1 ? 2 : 1);
            runner.Check("changing an answer updates the score", paper.Score == 44);
            paper.SetAnswer(0, null);
            runner.Check("clearing an answer updates the counts", paper.AnswerAt(0) is null && paper.AnsweredCount == 44);

            // Exactly the pass mark passes; one fewer does not.
            var boundary = new ExamPaper(questions);
            for (var i = 0; i < ExamRules.PassMark; i++)
                boundary.SetAnswer(i, questions[i].Answer);
            runner.Check("exactly the pass mark passes", boundary.Score == 40 && boundary.Passed);
            boundary.SetAnswer(0, null);
            runner.Check("one below the pass mark fails", boundary.Score == 39 && !boundary.Passed);
        });
    }
}
