namespace nzart_quiz.tests;

/// <summary>
/// A tiny dependency-free test runner. Groups keep related checks together and
/// each group prints a heading and a pass or fail count, so a failure is easy to
/// place. The process exits non-zero when any check fails.
/// </summary>
sealed class TestRunner
{
    private int _failures;

    /// <summary>Total checks run so far.</summary>
    public int Checks { get; private set; }

    /// <summary>Total checks that failed so far.</summary>
    public int Failures => _failures;

    /// <summary>Runs a named group of checks, with a heading and a summary line.</summary>
    public void Group(string name, Action body)
    {
        Console.WriteLine();
        Console.WriteLine($"== {name} ==");

        var failuresBefore = _failures;
        body();
        var failed = _failures - failuresBefore;

        Console.WriteLine(failed == 0 ? $"   {name}: all passed" : $"   {name}: {failed} FAILED");
    }

    /// <summary>Records one check, printing PASS or FAIL.</summary>
    public void Check(string label, bool ok)
    {
        Checks++;
        Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {label}");
        if (!ok)
            _failures++;
    }

    /// <summary>Checks that an action throws the expected exception type.</summary>
    public void CheckThrows<TException>(string label, Action action)
        where TException : Exception
    {
        try
        {
            action();
            Check($"{label} throws {typeof(TException).Name}", false);
        }
        catch (TException)
        {
            Check($"{label} throws {typeof(TException).Name}", true);
        }
        catch (Exception ex)
        {
            Check($"{label} throws {typeof(TException).Name} (got {ex.GetType().Name})", false);
        }
    }
}
