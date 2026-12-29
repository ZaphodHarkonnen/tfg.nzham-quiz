using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class QuizView : UserControl
{
    private QuizViewModel? _viewModel;
    private TopLevel? _topLevel;

    public QuizView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        AttachedToVisualTree += OnAttachedToVisualTree;
        DetachedFromVisualTree += OnDetachedFromVisualTree;
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
            _topLevel.ActualThemeVariantChanged += OnThemeChanged;
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
            _topLevel.ActualThemeVariantChanged -= OnThemeChanged;
        _topLevel = null;
    }

    /// <summary>Re-picks the figure rendering when the light/dark theme changes.</summary>
    private void OnThemeChanged(object? sender, EventArgs e) => UpdateImage();

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = DataContext as QuizViewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateImage();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(QuizViewModel.LightImageBytes) or nameof(QuizViewModel.DarkImageBytes))
            UpdateImage();
        else if (e.PropertyName is nameof(QuizViewModel.QuestionText))
            FocusQuestion();
    }

    /// <summary>
    /// Moves focus to the question heading when a new question is shown, so a
    /// keyboard or screen-reader user starts at the question rather than on a
    /// control that has just been replaced.
    /// </summary>
    private void FocusQuestion()
    {
        if (QuestionHeading.IsEffectivelyVisible)
            QuestionHeading.Focus();
    }

    /// <summary>
    /// Shows the current question's figure using the rendering that matches the
    /// theme in use, so the diagram reads cleanly on both light and dark
    /// backgrounds.
    /// </summary>
    private void UpdateImage()
    {
        var dark = _topLevel?.ActualThemeVariant == ThemeVariant.Dark;
        var bytes = dark ? _viewModel?.DarkImageBytes : _viewModel?.LightImageBytes;
        if (bytes is null || bytes.Length == 0)
        {
            QuestionImage.Source = null;
            return;
        }

        using var memory = new MemoryStream(bytes);
        QuestionImage.Source = new Bitmap(memory);
    }
}
