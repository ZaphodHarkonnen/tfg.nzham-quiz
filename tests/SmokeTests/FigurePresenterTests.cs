using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the shared figure presenter's loading and clearing.</summary>
static class FigurePresenterTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        runner.Group("FigurePresenter", () =>
        {
            var presenter = new FigurePresenter();
            runner.Check("starts with no figure", !presenter.HasImage &&
                presenter.LightImageBytes is null && presenter.DarkImageBytes is null && presenter.Description == "");

            presenter.Load("npn.jpg");
            runner.Check("loads both themes and a description",
                presenter.HasImage &&
                presenter.LightImageBytes is { Length: > 0 } &&
                presenter.DarkImageBytes is { Length: > 0 } &&
                presenter.Description.Length > 0);

            presenter.Load(null);
            runner.Check("clears the figure and description", !presenter.HasImage &&
                presenter.LightImageBytes is null && presenter.DarkImageBytes is null && presenter.Description == "");
        });
    }
}
