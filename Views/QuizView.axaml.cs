using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class QuizView : UserControl
{
    private QuizViewModel? _viewModel;

    public QuizView()
    {
        InitializeComponent();
        // Handle keys at the control level so a number press answers the
        // current question regardless of which child has focus.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += OnDataContextChanged;
    }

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
        if (e.PropertyName == nameof(QuizViewModel.ImageBytes))
            UpdateImage();
    }

    /// <summary>Converts the current question's image bytes into a bitmap for display.</summary>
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

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not QuizViewModel vm)
            return;

        // Number keys 1..9 (top row and numpad) or letter keys A..F select the
        // matching choice.
        var index = KeyToChoiceIndex(e.Key);
        if (index is not null)
        {
            if (vm.SelectByIndex(index.Value))
                e.Handled = true;
            return;
        }

        // "S" skips the current question.
        if (e.Key == Key.S)
        {
            if (vm.Skip())
                e.Handled = true;
            return;
        }

        // Enter or Space advances to the next question once answered.
        if (e.Key is Key.Enter or Key.Space && vm.HasAnswered)
        {
            if (vm.NextQuestionCommand.CanExecute(null))
            {
                vm.NextQuestionCommand.Execute(null);
                e.Handled = true;
            }
        }
    }

    private static int? KeyToChoiceIndex(Key key) => key switch
    {
        // Number keys (top row and numpad).
        Key.D1 or Key.NumPad1 => 1,
        Key.D2 or Key.NumPad2 => 2,
        Key.D3 or Key.NumPad3 => 3,
        Key.D4 or Key.NumPad4 => 4,
        Key.D5 or Key.NumPad5 => 5,
        Key.D6 or Key.NumPad6 => 6,
        Key.D7 or Key.NumPad7 => 7,
        Key.D8 or Key.NumPad8 => 8,
        Key.D9 or Key.NumPad9 => 9,
        // Letter keys matching the answer labels (a, b, c ...).
        Key.A => 1,
        Key.B => 2,
        Key.C => 3,
        Key.D => 4,
        Key.E => 5,
        Key.F => 6,
        _ => null,
    };
}
