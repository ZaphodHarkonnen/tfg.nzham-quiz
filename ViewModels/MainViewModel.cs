using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using nzart_quiz.Services;

namespace nzart_quiz.ViewModels;

/// <summary>An entry in the topic filter dropdown ("All topics" plus one per topic).</summary>
public sealed class TopicOption
{
    public required string Slug { get; init; }   // "" means all topics
    public required string Name { get; init; }
    public override string ToString() => Name;
}

/// <summary>
/// Top-level view model. Owns the shared services and switches between the
/// quiz screen and the statistics screen.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly StatsStore _store;

    public MainViewModel(QuestionBank bank, StatsStore store)
    {
        _store = store;
        Bank = bank;
        Quiz = new QuizViewModel(bank, new QuizEngine(), store);
        Stats = new StatsViewModel(bank, store);
        Exam = new ExamViewModel(bank, new ExamBuilder(), store);
        Exam.ExitRequested += ShowQuiz;

        TopicOptions = new ObservableCollection<TopicOption>
        {
            new() { Slug = "", Name = "All topics" },
        };
        foreach (var t in bank.Topics)
            TopicOptions.Add(new TopicOption { Slug = t.Slug, Name = t.Name });

        SelectedTopic = TopicOptions[0];
        CurrentView = Quiz;
    }

    public QuestionBank Bank { get; }
    public QuizViewModel Quiz { get; }
    public StatsViewModel Stats { get; }
    public ExamViewModel Exam { get; }
    public ObservableCollection<TopicOption> TopicOptions { get; }

    [ObservableProperty]
    public partial ViewModelBase CurrentView { get; set; }

    [ObservableProperty]
    public partial bool IsQuizActive { get; set; } = true;

    [ObservableProperty]
    public partial bool IsStatsActive { get; set; }

    [ObservableProperty]
    public partial bool IsExamActive { get; set; }

    [ObservableProperty]
    public partial bool UnseenOnly { get; set; }

    [ObservableProperty]
    public partial string FilterSummary { get; set; } = "All topics";

    [ObservableProperty]
    public partial TopicOption? SelectedTopic { get; set; }

    public void Initialize() => CurrentView = Quiz;

    [RelayCommand]
    private void ShowQuiz()
    {
        CurrentView = Quiz;
        SetActiveScreen(quiz: true);
    }

    [RelayCommand]
    private void ShowStats()
    {
        Stats.Refresh();
        CurrentView = Stats;
        SetActiveScreen(stats: true);
    }

    [RelayCommand]
    private void ShowExam()
    {
        CurrentView = Exam;
        SetActiveScreen(exam: true);
    }

    private void SetActiveScreen(bool quiz = false, bool stats = false, bool exam = false)
    {
        IsQuizActive = quiz;
        IsStatsActive = stats;
        IsExamActive = exam;
        // The quiz's keyboard shortcuts are defined on the window, so it needs to
        // know whether it is the screen on display before they are used.
        Quiz.IsActive = quiz;
    }

    /// <summary>Pushes the current topic/unseen selections into the quiz filter.</summary>
    [RelayCommand]
    private void ApplyFilter()
    {
        var slug = SelectedTopic?.Slug ?? "";
        var slugs = string.IsNullOrEmpty(slug)
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(new[] { slug }, StringComparer.Ordinal);
        var seen = _store.GetAllStats().Keys.ToHashSet(StringComparer.Ordinal);

        Quiz.ApplyFilter(new QuestionFilter
        {
            TopicSlugs = slugs,
            UnseenOnly = UnseenOnly,
            SeenQids = seen,
        });

        var topicLabel = string.IsNullOrEmpty(slug) ? "All topics" : SelectedTopic!.Name;
        FilterSummary = UnseenOnly ? $"{topicLabel} · unseen only" : topicLabel;
    }

    [RelayCommand]
    private void ResetFilters()
    {
        SelectedTopic = TopicOptions[0];
        UnseenOnly = false;
        ApplyFilter();
    }
}
