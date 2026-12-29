using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class ExamView : UserControl
{
    private ExamViewModel? _viewModel;
    private TopLevel? _topLevel;

    public ExamView()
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

        _viewModel = DataContext as ExamViewModel;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateImage();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ExamViewModel.LightImageBytes) or nameof(ExamViewModel.DarkImageBytes))
            UpdateImage();
        else if (e.PropertyName is nameof(ExamViewModel.QuestionText))
            FocusQuestion();
    }

    /// <summary>
    /// Moves focus to the question heading when the exam moves to a new question,
    /// so a keyboard or screen-reader user starts at the question rather than on
    /// a control that has just been replaced.
    /// </summary>
    private void FocusQuestion()
    {
        if (QuestionHeading.IsEffectivelyVisible)
            QuestionHeading.Focus();
    }

    /// <summary>
    /// Shows the current question's figure using the rendering that matches the
    /// theme in use.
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

    private async void OnSubmitClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ExamViewModel vm)
            return;

        // Ask before submitting if any questions are still blank.
        if (vm.UnansweredCount > 0)
        {
            var confirmed = await ConfirmSubmitAsync(vm.UnansweredCount);
            if (!confirmed)
                return;
        }

        if (vm.SubmitCommand.CanExecute(null))
            vm.SubmitCommand.Execute(null);
    }

    private async Task<bool> ConfirmSubmitAsync(int unanswered)
    {
        var result = false;

        var dialog = new Window
        {
            Title = "Submit exam",
            Width = 420,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
        };

        Button MakeButton(string label, bool value)
        {
            var button = new Button { Content = label };
            button.Click += (_, _) =>
            {
                result = value;
                dialog.Close();
            };
            return button;
        }

        // Keep working is the safe default and answers Escape; it also takes focus
        // so a keyboard user can dismiss the dialog without tabbing.
        var keepWorkingButton = MakeButton("Keep working", false);
        keepWorkingButton.IsDefault = true;
        keepWorkingButton.IsCancel = true;

        var buttons = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 10,
        };
        buttons.Children.Add(keepWorkingButton);
        buttons.Children.Add(MakeButton("Submit anyway", true));

        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock
                {
                    Text = $"{unanswered} question{(unanswered == 1 ? "" : "s")} " +
                           "still have no answer. Submit the exam anyway?",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                },
                buttons,
            },
        };

        dialog.Opened += (_, _) => keepWorkingButton.Focus();

        var owner = TopLevel.GetTopLevel(this) as Window;
        if (owner is not null)
            await dialog.ShowDialog(owner);
        else
            dialog.Show();

        return result;
    }
}
