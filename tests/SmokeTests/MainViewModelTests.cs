using nzart_quiz.Services;
using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks switching between the quiz, exam and statistics screens.</summary>
static class MainViewModelTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        using var store = new StatsStore(context.NewDatabasePath());
        var main = new MainViewModel(context.Bank, store);

        runner.Group("Main view model", () =>
        {
            runner.Check("the quiz starts as the active screen", main.Quiz.IsActive);

            main.ShowStatsCommand.Execute(null);
            runner.Check("switching to statistics deactivates the quiz", !main.Quiz.IsActive);
            main.ShowExamCommand.Execute(null);
            runner.Check("switching to the exam leaves the quiz inactive", !main.Quiz.IsActive);
            main.ShowQuizCommand.Execute(null);
            runner.Check("switching back to the quiz reactivates it", main.Quiz.IsActive);
        });
    }
}
