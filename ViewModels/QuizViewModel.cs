using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using nzart_quiz.Models;
using nzart_quiz.Services;

namespace nzart_quiz.ViewModels;

/// <summary>A selectable choice in the quiz view.</summary>
public partial class ChoiceOption : ObservableObject
{
    /// <summary>Labels for the first choices ("a".."f"); later choices use their number.</summary>
    private static readonly string[] Letters = { "a", "b", "c", "d", "e", "f" };

    public required int Index { get; init; }     // 1-based, matches source data
    public required string Text { get; init; }
    public required string Letter { get; init; } // a, b, c, d ...

    /// <summary>
    /// The accessible name announced for this choice, for example "a) A
    /// resistor". The button content is a panel of a letter and text rather than
    /// a plain string, so the name is supplied explicitly instead of relying on
    /// the automation peer to derive it from the content.
    /// </summary>
    public string AutomationName => $"{Letter}) {Text}";

    /// <summary>
    /// The label for a 1-based choice number: "a".."f" for the first six, then the
    /// number itself. Keeps the letter shown and the letter announced in step.
    /// </summary>
    public static string LetterFor(int choiceNumber)
        => choiceNumber >= 1 && choiceNumber <= Letters.Length
            ? Letters[choiceNumber - 1]
            : choiceNumber.ToString();

    /// <summary>
    /// Builds the choice list for a question, marking the chosen option (1-based)
    /// or leaving every choice unselected when it is null. Shared by the quiz and
    /// the practice exam so the two lists cannot drift apart.
    /// </summary>
    public static IReadOnlyList<ChoiceOption> Build(Question question, int? selectedChoice)
    {
        var options = new List<ChoiceOption>(question.Choices.Count);
        for (var i = 0; i < question.Choices.Count; i++)
        {
            options.Add(new ChoiceOption
            {
                Index = i + 1,
                Letter = LetterFor(i + 1),
                Text = question.Choices[i],
                IsSelected = selectedChoice == i + 1,
            });
        }
        return options;
    }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>True when this choice is the correct one and feedback is being shown.</summary>
    [ObservableProperty]
    public partial bool IsCorrectChoice { get; set; }

    /// <summary>True when the user picked this choice and it was wrong.</summary>
    [ObservableProperty]
    public partial bool IsWrongChoice { get; set; }
}

/// <summary>
/// Drives the quiz screen: presents one random question, evaluates the answer,
/// shows feedback, and records statistics.
/// </summary>
public partial class QuizViewModel : ViewModelBase
{
    private readonly QuestionBank _bank;
    private readonly QuizEngine _engine;
    private readonly StatsStore _store;

    private Question? _current;
    private bool _awaitingAnswer = true;

    public QuizViewModel(QuestionBank bank, QuizEngine engine, StatsStore store)
    {
        _bank = bank;
        _engine = engine;
        _store = store;

        Filter = new QuestionFilter();
        LoadNextQuestion();
    }

    public QuestionBank Bank => _bank;

    public QuestionFilter Filter { get; set; }

    public ObservableCollection<ChoiceOption> Choices { get; } = new();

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
    /// none). Bound to the figure's automation name so assistive technology can
    /// announce what the diagram shows.
    /// </summary>
    [ObservableProperty]
    public partial string FigureDescription { get; set; } = "";

    [ObservableProperty]
    public partial string ProgressText { get; set; } = "";

    // --- feedback state ---
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnswerByNumberCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextQuestionCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipQuestionCommand))]
    public partial bool HasAnswered { get; set; }

    /// <summary>
    /// True while the quiz screen is the one on display. The keyboard shortcuts
    /// are defined on the window (so that they work whatever has focus), so this
    /// gates them to the quiz screen and stops them firing while another screen
    /// is shown.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnswerByNumberCommand))]
    [NotifyCanExecuteChangedFor(nameof(NextQuestionCommand))]
    [NotifyCanExecuteChangedFor(nameof(SkipQuestionCommand))]
    public partial bool IsActive { get; set; } = true;

    [ObservableProperty]
    public partial bool WasCorrect { get; set; }

    /// <summary>True when the current question was skipped rather than answered.</summary>
    [ObservableProperty]
    public partial bool WasSkipped { get; set; }

    [ObservableProperty]
    public partial string FeedbackText { get; set; } = "";

    [ObservableProperty]
    public partial string PerQuestionStatText { get; set; } = "";

    /// <summary>No eligible questions (e.g. a filter excluding every question).</summary>
    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    [RelayCommand]
    private void SelectChoice(ChoiceOption choice)
    {
        if (!_awaitingAnswer)
            return;

        foreach (var c in Choices)
            c.IsSelected = ReferenceEquals(c, choice);

        Submit();
    }

    /// <summary>
    /// Selects a choice by its 1-based number. Returns false when the index is
    /// out of range or the question is already answered, so the caller can decide
    /// how to handle the key. <see cref="AnswerByNumberCommand"/> is the usual
    /// caller, driven by the key bindings.
    /// </summary>
    public bool SelectByIndex(int index)
    {
        if (!_awaitingAnswer)
            return false;

        var choice = Choices.FirstOrDefault(c => c.Index == index);
        if (choice is null)
            return false;

        foreach (var c in Choices)
            c.IsSelected = ReferenceEquals(c, choice);

        Submit();
        return true;
    }

    /// <summary>
    /// Answers with the choice at the given 1-based number, used by the number
    /// and letter key bindings (defined on the window). The parameter arrives
    /// from XAML as a string.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAnswerByNumber))]
    private void AnswerByNumber(string? number)
    {
        if (int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out var choiceIndex))
            SelectByIndex(choiceIndex);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextQuestion))]
    private void NextQuestion() => LoadNextQuestion();

    /// <summary>Skips the current question; used by the Skip button.</summary>
    [RelayCommand(CanExecute = nameof(CanSkipQuestion))]
    private void SkipQuestion() => Skip();

    private bool CanAnswerByNumber(string? number) =>
        IsActive && !HasAnswered &&
        int.TryParse(number, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

    private bool CanGoToNextQuestion => IsActive && HasAnswered;

    private bool CanSkipQuestion => IsActive && !HasAnswered;

    /// <summary>
    /// Skips the current question without answering it. The correct answer is
    /// revealed so the question still teaches something, and the skip is
    /// recorded separately from a wrong answer.
    /// Returns false when there is nothing to skip.
    /// </summary>
    public bool Skip()
    {
        if (_current is null || !_awaitingAnswer)
            return false;

        _awaitingAnswer = false;
        HasAnswered = true;
        WasCorrect = false;
        WasSkipped = true;

        _store.RecordSkip(_current.Qid);

        foreach (var c in Choices)
            c.IsCorrectChoice = c.Index == _current.Answer;

        FeedbackText =
            $"Skipped — correct answer: {_current.Answer}. {_current.CorrectChoice}";

        var stat = _store.GetAllStats().TryGetValue(_current.Qid, out var s) ? s : null;
        PerQuestionStatText = stat is null
            ? ""
            : $"This question: {stat.Correct} correct / {stat.Wrong} wrong / {stat.Skipped} skipped" +
              (stat.SuccessRate is { } r ? $" ({r:P0})" : "");

        return true;
    }

    /// <summary>Applies a new filter and immediately loads a matching question.</summary>
    public void ApplyFilter(QuestionFilter filter)
    {
        Filter = filter;
        LoadNextQuestion();
    }

    private void Submit()
    {
        if (_current is null || !_awaitingAnswer)
            return;

        var chosen = Choices.FirstOrDefault(c => c.IsSelected);
        if (chosen is null)
            return;

        _awaitingAnswer = false;
        HasAnswered = true;
        WasSkipped = false;

        WasCorrect = chosen.Index == _current.Answer;
        _store.RecordAttempt(_current.Qid, chosen.Index, WasCorrect);

        foreach (var c in Choices)
        {
            c.IsCorrectChoice = c.Index == _current.Answer;
            c.IsWrongChoice = c.Index == chosen.Index && !WasCorrect;
        }

        FeedbackText = WasCorrect
            ? $"✓  Correct — {_current.Answer}. {_current.CorrectChoice}"
            : $"✕  Incorrect — correct answer: {_current.Answer}. {_current.CorrectChoice}";

        var stat = _store.GetAllStats().TryGetValue(_current.Qid, out var s) ? s : null;
        PerQuestionStatText = stat is null
            ? ""
            : $"This question: {stat.Correct} correct / {stat.Wrong} wrong" +
              (stat.Skipped > 0 ? $" / {stat.Skipped} skipped" : "") +
              (stat.SuccessRate is { } r ? $" ({r:P0})" : "");
    }

    private void LoadNextQuestion()
    {
        var previousQid = _current?.Qid;
        var next = _engine.Next(_bank.Questions, Filter, previousQid);

        Choices.Clear();
        HasAnswered = false;
        WasCorrect = false;
        WasSkipped = false;
        FeedbackText = "";
        PerQuestionStatText = "";
        _awaitingAnswer = true;

        if (next is null)
        {
            _current = null;
            IsEmpty = true;
            TopicName = "";
            QuestionText = "";
            SetFigure(null, null);
            FigureDescription = "";
            ProgressText = "No questions match the current filter.";
            return;
        }

        IsEmpty = false;
        _current = next;
        TopicName = next.TopicName;
        QuestionText = next.Prompt;

        LoadImage(next.Img);

        foreach (var option in ChoiceOption.Build(next, selectedChoice: null))
            Choices.Add(option);

        var eligible = _engine.Eligible(_bank.Questions, Filter).Count;
        ProgressText = $"{eligible} question{(eligible == 1 ? "" : "s")} available in the current filter";
    }

    /// <summary>
    /// Loads the current question's figure for both themes from embedded
    /// resources (or a file on disk as a fallback). Also updates
    /// <see cref="FigureDescription"/> and <see cref="HasImage"/>.
    /// </summary>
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
            // A missing or unreadable figure should never break the quiz.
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
