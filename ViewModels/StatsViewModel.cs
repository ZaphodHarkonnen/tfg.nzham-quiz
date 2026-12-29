using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using nzart_quiz.Services;

namespace nzart_quiz.ViewModels;

/// <summary>One row in the per-question statistics grid.</summary>
public sealed class QuestionStatRow
{
    public required string Topic { get; init; }
    public required string Question { get; init; }
    public required int Correct { get; init; }
    public required int Wrong { get; init; }
    public required int Skipped { get; init; }
    public required string SuccessRate { get; init; }
    public required string LastSeen { get; init; }

    /// <summary>Numeric success rate in [0,1]; -1 when never answered (for sorting).</summary>
    public required double SuccessRateValue { get; init; }
}

/// <summary>One row in the per-topic rollup.</summary>
public sealed class TopicStatRow
{
    public required string Topic { get; init; }
    public required int Correct { get; init; }
    public required int Wrong { get; init; }
    public required int Skipped { get; init; }
    public required string SuccessRate { get; init; }

    /// <summary>Distinct questions in the topic that have any recorded result.</summary>
    public required int QuestionsSeen { get; init; }

    /// <summary>Total questions in the topic.</summary>
    public required int QuestionsTotal { get; init; }
}

/// <summary>One row in the exam history.</summary>
public sealed class ExamAttemptRow
{
    public required string When { get; init; }
    public required string Score { get; init; }
    public required string Percentage { get; init; }
    public required string Duration { get; init; }
    public required string Result { get; init; }
    public required bool Passed { get; init; }
}

/// <summary>
/// Presents aggregate statistics: overall totals, a per-question table, a
/// per-topic rollup and a history of practice exams, all derived from the
/// SQLite stats store.
/// </summary>
public partial class StatsViewModel : ViewModelBase
{
    private const string DateDisplayFormat = "yyyy-MM-dd HH:mm";

    private readonly QuestionBank _bank;
    private readonly StatsStore _store;

    public StatsViewModel(QuestionBank bank, StatsStore store)
    {
        _bank = bank;
        _store = store;
        Rows = new ObservableCollection<QuestionStatRow>();
        TopicRows = new ObservableCollection<TopicStatRow>();
        ExamRows = new ObservableCollection<ExamAttemptRow>();
        Refresh();
    }

    public ObservableCollection<QuestionStatRow> Rows { get; }
    public ObservableCollection<TopicStatRow> TopicRows { get; }
    public ObservableCollection<ExamAttemptRow> ExamRows { get; }

    [ObservableProperty]
    public partial string OverallSummaryText { get; set; } = "";

    [ObservableProperty]
    public partial bool HasData { get; set; }

    [ObservableProperty]
    public partial bool HasExamAttempts { get; set; }

    [ObservableProperty]
    public partial string DatabasePath { get; set; } = "";

    [RelayCommand]
    public void Refresh()
    {
        var byQid = _store.GetAllStats();
        var overall = _store.GetOverallSummary();

        DatabasePath = _store.DatabasePath;
        HasData = overall.Attempts > 0;
        OverallSummaryText = BuildOverallSummaryText(overall);

        BuildQuestionRows(byQid);
        BuildTopicRows(byQid);
        BuildExamRows();
    }

    private string BuildOverallSummaryText(StatsSummary overall)
        => overall.Attempts == 0
            ? "No questions answered yet."
            : $"{overall.Answered} answered ({overall.Correct} correct, {overall.Wrong} wrong) · " +
              $"{overall.Skipped} skipped · " +
              $"{overall.QuestionsSeen} of {_bank.Questions.Count} questions seen · " +
              $"success rate {FormatRate(overall.SuccessRate)}";

    private void BuildQuestionRows(IReadOnlyDictionary<string, QuestionStat> byQid)
    {
        Rows.Clear();
        foreach (var q in _bank.Questions)
        {
            byQid.TryGetValue(q.Qid, out var s);
            Rows.Add(new QuestionStatRow
            {
                Topic = q.TopicName,
                Question = q.Prompt,
                Correct = s?.Correct ?? 0,
                Wrong = s?.Wrong ?? 0,
                Skipped = s?.Skipped ?? 0,
                SuccessRate = FormatRate(s?.SuccessRate),
                SuccessRateValue = s?.SuccessRate ?? -1,
                LastSeen = s?.LastSeen is { } ts ? ts.ToLocalTime().ToString(DateDisplayFormat) : "—",
            });
        }
    }

    private void BuildTopicRows(IReadOnlyDictionary<string, QuestionStat> byQid)
    {
        TopicRows.Clear();
        foreach (var topic in _bank.Topics)
        {
            var topicQids = _bank.Questions
                .Where(q => q.TopicSlug == topic.Slug)
                .Select(q => q.Qid)
                .ToHashSet(StringComparer.Ordinal);

            var correct = 0;
            var wrong = 0;
            var skipped = 0;
            var seen = 0;
            foreach (var qid in topicQids)
            {
                if (!byQid.TryGetValue(qid, out var s))
                    continue;
                correct += s.Correct;
                wrong += s.Wrong;
                skipped += s.Skipped;
                seen++;
            }

            var answered = correct + wrong;
            var rate = answered == 0 ? (double?)null : (double)correct / answered;
            TopicRows.Add(new TopicStatRow
            {
                Topic = topic.Name,
                Correct = correct,
                Wrong = wrong,
                Skipped = skipped,
                SuccessRate = FormatRate(rate),
                QuestionsSeen = seen,
                QuestionsTotal = topic.QuestionCount,
            });
        }
    }

    private void BuildExamRows()
    {
        ExamRows.Clear();
        foreach (var attempt in _store.GetExamAttempts())
        {
            ExamRows.Add(new ExamAttemptRow
            {
                When = attempt.Timestamp.ToLocalTime().ToString(DateDisplayFormat),
                Score = $"{attempt.Correct} / {attempt.Total}",
                Percentage = attempt.Percentage.ToString("P0"),
                Duration = FormatDuration(attempt.Duration),
                Result = attempt.Passed ? "Pass" : "Not yet",
                Passed = attempt.Passed,
            });
        }
        HasExamAttempts = ExamRows.Count > 0;
    }

    private static string FormatDuration(TimeSpan duration)
    {
        var minutes = (int)Math.Round(duration.TotalMinutes);
        return minutes <= 0 ? "under a minute" : $"{minutes} min";
    }

    [RelayCommand]
    private void Reset()
        => ResetRequested?.Invoke();

    /// <summary>Raised when the user asks to clear statistics; the view confirms first.</summary>
    public event Action? ResetRequested;

    public void PerformReset()
    {
        _store.Reset();
        Refresh();
    }

    private static string FormatRate(double? rate) => rate is { } r ? r.ToString("P0") : "—";
}
