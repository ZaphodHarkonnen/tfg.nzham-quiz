using nzart_quiz.Services;
using nzart_quiz.tests;

// Runs every test group against the bundled question bank. Each group is a small
// static class with a Run method, so the suite reads as a list of what is
// covered. See docs/developer-guide.md for how to add a check.

var dataPath = Path.Combine(AppContext.BaseDirectory, "data", "nzart.json");
var bank = QuestionBankLoader.Load(dataPath);
var context = new TestContext(bank);
var runner = new TestRunner();

LoaderTests.Run(runner, context);
FigureTests.Run(runner, context);
FigurePresenterTests.Run(runner, context);
StoreTests.Run(runner, context);
MigrationTests.Run(runner, context);
QuizEngineTests.Run(runner, context);
ExamBuilderTests.Run(runner, context);
ExamPaperTests.Run(runner, context);
ExamViewModelTests.Run(runner, context);
QuizViewModelTests.Run(runner, context);
ChoiceOptionTests.Run(runner, context);
StatsViewModelTests.Run(runner, context);
MainViewModelTests.Run(runner, context);

Console.WriteLine();
Console.WriteLine(runner.Failures == 0
    ? $"ALL TESTS PASSED ({runner.Checks} checks)"
    : $"{runner.Failures} TEST(S) FAILED ({runner.Checks} checks)");
return runner.Failures == 0 ? 0 : 1;
