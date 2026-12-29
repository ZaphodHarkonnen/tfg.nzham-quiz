using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class QuizView : UserControl
{
    private QuizViewModel? _viewModel;

    public QuizView()
    {
        InitializeComponent();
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
}
