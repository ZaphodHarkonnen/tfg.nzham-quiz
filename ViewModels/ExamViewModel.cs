using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using nzart_quiz.Models;
using nzart_quiz.Services;

namespace nzart_quiz.ViewModels;

/// <summary>Which part of the practice exam is on screen.</summary>
public enum ExamPhase
{
    Start,
    InProgress,
    Results,
}

/// <summary>One row of the results review.</summary>
public sealed class ExamReviewRow
{
    public required int Number { get; init; }

    /// <summary>Heading line, for example "3. What is the unit of power?".</summary>
    public required string Heading { get; init; }

    public required string Topic { get; init; }

    /// <summary>For example "Your answer: b) watt", or "Your answer: not answered".</summary>
    public required string YourAnswerLine { get; init; }

    /// <summary>For example "Correct answer: c) ohm".</summary>
    public required string CorrectAnswerLine { get; init; }

    public required bool WasCorrect { get; init; }

    /// <summary>True when the correct answer should be shown (anything but a correct answer).</summary>
    public required bool ShowCorrectAnswer { get; init; }
}

/// <summary>
/// Drives the practice exam: a fixed 60-question paper worked through one
/// question at a time, with answers that can be changed until the exam is
/// submitted. On submission the answers count towards the normal per-question
/// statistics and the score and duration are recorded.
/// </summary>
public partial class ExamViewModel : ViewModelBase
{
    private static readonly string[] Letters = { "a", "b", "c", "d", "e", "f" };

    private readonly QuestionBank _bank;
    private readonly ExamBuilder _builder;
    private readonly StatsStore _store;

    private ExamPaper _paper = new(Array.Empty<Question>());
    private DateTimeOffset _startedAt;
    private int _index;

    public ExamViewModel(QuestionBank bank, ExamBuilder builder, StatsStore store)
    {
        _bank = bank;
        _builder = builder;
        _store = store;
        Phase = ExamPhase.Start;
    }

    public ObservableCollection<ChoiceOption> Choices { get; } = new();
    public ObservableCollection<ExamReviewRow> Review { get; } = new();

    /// <summary>The questions in the current paper, in order (read-only).</summary>
    public IReadOnlyList<Question> Questions => _paper.Questions;

    [ObservableProperty]
    public partial ExamPhase Phase { get; set; }

    public bool IsStart => Phase == ExamPhase.Start;
    public bool IsInProgress => Phase == ExamPhase.InProgress;
    public bool IsResults => Phase == ExamPhase.Results;

    // --- current question ---
    [ObservableProperty]
    public partial string TopicName { get; set; } = "";

    [ObservableProperty]
    public partial string QuestionText { get; set; } = "";

    /// <summary>Figure image for the current question, light-theme rendering, or null.</summary>
    [ObservableProperty]
    public partial byte[]? LightImageBytes { get; set; }

    /// <summary>Figure image for the current question, dark-theme rendering, or null.</summary>
    [ObservableProperty]
    public partial byte[]? DarkImageBytes { get; set; }

    [ObservableProperty]
    public partial bool HasImage { get; set; }

    /// <summary>
    /// Screen-reader description of the current figure (empty when there is
    /// none), bound to the figure's automation name.
    /// </summary>
    [ObservableProperty]
    public partial string FigureDescription { get; set; } = "";

    [ObservableProperty]
    public partial string ProgressText { get; set; } = "";

    [ObservableProperty]
    public partial int AnsweredCount { get; set; }

    [ObservableProperty]
    public partial int UnansweredCount { get; set; }

    [ObservableProperty]
    public partial bool HasUnanswered { get; set; }

    [ObservableProperty]
    public partial bool CanGoPrevious { get; set; }

    [ObservableProperty]
    public partial bool CanGoNext { get; set; }

    // --- results ---
    [ObservableProperty]
    public partial string ScoreText { get; set; } = "";

    [ObservableProperty]
    public partial bool Passed { get; set; }

    [ObservableProperty]
    public partial string ResultHeading { get; set; } = "";

    public int TotalQuestions => _paper.Count;
    public int PassMark => ExamPaper.PassMark;

    /// <summary>Raised when the user asks to leave the exam and return to practice.</summary>
    public event Action? ExitRequested;

    partial void OnPhaseChanged(ExamPhase value)
    {
        OnPropertyChanged(nameof(IsStart));
        OnPropertyChanged(nameof(IsInProgress));
        OnPropertyChanged(nameof(IsResults));
    }

    [RelayCommand]
    private void Start()
    {
        _paper = new ExamPaper(_builder.Build(_bank));
        _startedAt = DateTimeOffset.UtcNow;
        _index = 0;
        Phase = ExamPhase.InProgress;
        LoadQuestion();
    }

    [RelayCommand]
    private void SelectChoice(ChoiceOption choice)
    {
        if (Phase != ExamPhase.InProgress)
            return;

        _paper.SetAnswer(_index, choice.Index);
        foreach (var c in Choices)
            c.IsSelected = ReferenceEquals(c, choice);

        AnsweredCount = _paper.AnsweredCount;
        UnansweredCount = _paper.UnansweredCount;
        HasUnanswered = _paper.UnansweredCount > 0;
    }

    [RelayCommand]
    private void ClearChoice()
    {
        if (Phase != ExamPhase.InProgress)
            return;

        _paper.SetAnswer(_index, null);
        foreach (var c in Choices)
            c.IsSelected = false;

        AnsweredCount = _paper.AnsweredCount;
        UnansweredCount = _paper.UnansweredCount;
        HasUnanswered = _paper.UnansweredCount > 0;
    }

    [RelayCommand]
    private void Next()
    {
        if (_index < _paper.Count - 1)
        {
            _index++;
            LoadQuestion();
        }
    }

    [RelayCommand]
    private void Previous()
    {
        if (_index > 0)
        {
            _index--;
            LoadQuestion();
        }
    }

    [RelayCommand]
    private void Submit()
    {
        if (Phase != ExamPhase.InProgress)
            return;

        RecordAnswers();

        var duration = DateTimeOffset.UtcNow - _startedAt;
        _store.RecordExamAttempt(_paper.Count, _paper.Score, duration);

        Passed = _paper.Passed;
        ScoreText = $"You scored {_paper.Score} out of {_paper.Count}";
        ResultHeading = Passed
            ? "Pass"
            : $"Not yet a pass — {ExamPaper.PassMark} correct is needed";

        BuildReview();
        Phase = ExamPhase.Results;
    }

    /// <summary>Re-sits the same paper.</summary>
    [RelayCommand]
    private void Retry()
    {
        _paper = new ExamPaper(_paper.Questions);
        _startedAt = DateTimeOffset.UtcNow;
        _index = 0;
        Review.Clear();
        Phase = ExamPhase.InProgress;
        LoadQuestion();
    }

    /// <summary>Generates a fresh paper and starts again.</summary>
    [RelayCommand]
    private void NewExam()
    {
        Review.Clear();
        Start();
    }

    [RelayCommand]
    private void Exit() => ExitRequested?.Invoke();

    /// <summary>
    /// Records each question's answer against the per-question statistics.
    /// Answered questions count as a correct or wrong attempt; questions left
    /// blank count as a skip, matching the practice screen.
    /// </summary>
    private void RecordAnswers()
    {
        for (var i = 0; i < _paper.Count; i++)
        {
            var question = _paper.Questions[i];
            var answer = _paper.AnswerAt(i);
            if (answer is { } chosen)
                _store.RecordAttempt(question.Qid, chosen, chosen == question.Answer);
            else
                _store.RecordSkip(question.Qid);
        }
    }

    private void BuildReview()
    {
        Review.Clear();
        for (var i = 0; i < _paper.Count; i++)
        {
            var question = _paper.Questions[i];
            var answer = _paper.AnswerAt(i);
            var wasCorrect = answer == question.Answer;
            Review.Add(new ExamReviewRow
            {
                Number = i + 1,
                Heading = $"{i + 1}. {question.Prompt}",
                Topic = question.TopicName,
                YourAnswerLine = answer is { } a
                    ? $"Your answer: {Format(question, a)}"
                    : "Your answer: not answered",
                CorrectAnswerLine = $"Correct answer: {Format(question, question.Answer)}",
                WasCorrect = wasCorrect,
                ShowCorrectAnswer = !wasCorrect,
            });
        }
    }

    private static string Format(Question question, int choice)
    {
        var letter = choice >= 1 && choice <= Letters.Length
            ? Letters[choice - 1]
            : choice.ToString();
        var text = choice >= 1 && choice <= question.Choices.Count
            ? question.Choices[choice - 1]
            : "";
        return $"{letter}) {text}";
    }

    private void LoadQuestion()
    {
        var question = _paper.Questions[_index];

        TopicName = question.TopicName;
        QuestionText = question.Prompt;
        LoadImage(question.Img);

        Choices.Clear();
        for (var i = 0; i < question.Choices.Count; i++)
        {
            Choices.Add(new ChoiceOption
            {
                Index = i + 1,
                Letter = i < Letters.Length ? Letters[i] : (i + 1).ToString(),
                Text = question.Choices[i],
                IsSelected = _paper.AnswerAt(_index) == i + 1,
            });
        }

        ProgressText = $"Question {_index + 1} of {_paper.Count}";
        AnsweredCount = _paper.AnsweredCount;
        UnansweredCount = _paper.UnansweredCount;
        HasUnanswered = _paper.UnansweredCount > 0;
        CanGoPrevious = _index > 0;
        CanGoNext = _index < _paper.Count - 1;
    }

    private void LoadImage(string? fileName)
    {
        FigureDescription = FigureDescriptions.For(fileName);

        if (fileName is null)
        {
            SetFigure(null, null);
            return;
        }

        try
        {
            SetFigure(
                PathResolver.ReadImage(fileName, FigureTheme.Light),
                PathResolver.ReadImage(fileName, FigureTheme.Dark));
        }
        catch (Exception)
        {
            SetFigure(null, null);
        }
    }

    private void SetFigure(byte[]? light, byte[]? dark)
    {
        LightImageBytes = light;
        DarkImageBytes = dark;
        HasImage = light is not null || dark is not null;
    }
}
