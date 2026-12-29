using nzart_quiz.Services;

namespace nzart_quiz.tests;

/// <summary>Shared state for the test groups: the loaded question bank and helpers.</summary>
sealed class TestContext(QuestionBank bank)
{
    public QuestionBank Bank { get; } = bank;

    /// <summary>A unique temporary database path, so groups never share state.</summary>
    public string NewDatabasePath()
        => Path.Combine(Path.GetTempPath(), $"nzart-quiz-test-{Guid.NewGuid():N}.db");
}
