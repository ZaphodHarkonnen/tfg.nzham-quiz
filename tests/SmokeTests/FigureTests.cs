using nzart_quiz.Services;
using nzart_quiz.ViewModels;

namespace nzart_quiz.tests;

/// <summary>Checks the embedded resources and the figure presentation.</summary>
static class FigureTests
{
    public static void Run(TestRunner runner, TestContext context)
    {
        var bank = context.Bank;
        var figures = bank.Questions
            .Where(q => q.Img is not null)
            .Select(q => q.Img!)
            .Distinct()
            .ToList();

        runner.Group("Embedded resources", () =>
        {
            runner.Check("question bank is embedded in the binary", EmbeddedResources.HasQuestionBank);

            using var stream = EmbeddedResources.OpenQuestionBank();
            runner.Check("embedded question bank opens", stream is not null);
            var embeddedBank = QuestionBankLoader.Load(stream!, "embedded");
            runner.Check("embedded bank loads 600 questions", embeddedBank.Questions.Count == 600);

            runner.Check("every question's figure is readable from embedded resources",
                figures.All(img => PathResolver.ReadImage(img) is { Length: > 0 }));

            var light = PathResolver.ReadImage("npn.jpg", FigureTheme.Light);
            var dark = PathResolver.ReadImage("npn.jpg", FigureTheme.Dark);
            runner.Check("a figure with an SVG master resolves to a rendered PNG for each theme",
                IsPng(light) && IsPng(dark));
            runner.Check("the light and dark renderings are different images",
                light is not null && dark is not null && !light.SequenceEqual(dark));
            runner.Check("the original JPEG scan is still bundled",
                IsJpeg(EmbeddedResources.ReadImage("npn.jpg")));
            runner.Check("every figure resolves to a themed rendering for both themes",
                figures.All(img => IsPng(PathResolver.ReadImage(img, FigureTheme.Light)) &&
                                   IsPng(PathResolver.ReadImage(img, FigureTheme.Dark))));
            runner.Check("unknown image returns null", PathResolver.ReadImage("does-not-exist.png") is null);
            runner.Check("embedded image lookup is case-insensitive", PathResolver.ReadImage("NPN.JPG") is { Length: > 0 });
        });

        runner.Group("Figure descriptions", () =>
        {
            runner.Check("a figure description is available for the recreated figure",
                FigureDescriptions.For("npn.jpg").Contains("NPN", StringComparison.Ordinal));
            runner.Check("figure descriptions match on base name too", FigureDescriptions.For("npn").Length > 0);
            runner.Check("every figure has a description",
                figures.All(img => FigureDescriptions.For(img).Length > 0));
            runner.Check("an unknown figure returns an empty description",
                FigureDescriptions.For("does-not-exist.jpg") == "" && FigureDescriptions.For(null) == "");
        });

        runner.Group("Figure presentation", () =>
        {
            using var store = new StatsStore(context.NewDatabasePath());

            // A figure question must surface its description and both themed
            // renderings through the view model. Seed the engine until the first
            // question is a figure, so the check stays deterministic.
            string? description = null;
            for (var seed = 1; seed <= 600 && description is null; seed++)
            {
                var probe = new QuizViewModel(bank, new QuizEngine(seed), store);
                if (probe.Figure.HasImage && probe.Figure.Description.Length > 0 &&
                    probe.Figure.LightImageBytes is not null && probe.Figure.DarkImageBytes is not null)
                    description = probe.Figure.Description;
            }

            runner.Check("a figure question exposes its screen-reader description",
                description is not null && description.Length > 0);
        });
    }

    private static bool IsPng(byte[]? bytes) =>
        bytes is { Length: > 3 } && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;

    private static bool IsJpeg(byte[]? bytes) =>
        bytes is { Length: > 3 } && bytes[0] == 0xFF && bytes[1] == 0xD8;
}
