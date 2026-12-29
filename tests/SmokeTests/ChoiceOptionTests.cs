using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the shared choice labels and construction.</summary>
static class ChoiceOptionTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        runner.Group("ChoiceOption", () =>
        {
            runner.Check("letters run a to f", Enumerable.Range(1, 6)
                .Select(ChoiceOption.LetterFor)
                .SequenceEqual(new[] { "a", "b", "c", "d", "e", "f" }));
            runner.Check("a choice beyond f falls back to its number", ChoiceOption.LetterFor(7) == "7");

            var question = context.Bank.Questions.First(q => q.Choices.Count >= 4);
            var options = ChoiceOption.Build(question, selectedChoice: 2);

            runner.Check("builds one option per choice", options.Count == question.Choices.Count);
            runner.Check("indexes are 1-based", options.Select(o => o.Index)
                .SequenceEqual(Enumerable.Range(1, question.Choices.Count)));
            runner.Check("text matches the question's choices",
                options.Select(o => o.Text).SequenceEqual(question.Choices));
            runner.Check("only the chosen option is selected", options.Single(o => o.IsSelected).Index == 2);
            runner.Check("every option has an accessible name",
                options.All(o => o.AutomationName == $"{o.Letter}) {o.Text}"));
        });
    }
}
