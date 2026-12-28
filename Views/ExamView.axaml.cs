using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class ExamView : UserControl
{
    private ExamViewModel? _viewModel;

    public ExamView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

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
        if (e.PropertyName == nameof(ExamViewModel.ImageBytes))
            UpdateImage();
    }

    /// <summary>Converts the current question's image bytes into a bitmap.</summary>
    private void UpdateImage()
    {
        var bytes = _viewModel?.ImageBytes;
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

        var buttons = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 10,
        };
        buttons.Children.Add(MakeButton("Keep working", false));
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

        var owner = TopLevel.GetTopLevel(this) as Window;
        if (owner is not null)
            await dialog.ShowDialog(owner);
        else
            dialog.Show();

        return result;
    }
}
