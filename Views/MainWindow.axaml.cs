using Avalonia.Controls;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, System.EventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.Stats.ResetRequested -= OnResetRequested;
            vm.Stats.ResetRequested += OnResetRequested;
        }
    }

    private async void OnResetRequested()
    {
        var confirmed = await ConfirmationDialog.ShowAsync(
            this,
            title: "Reset statistics",
            message: "Delete all recorded statistics? This cannot be undone.",
            confirmLabel: "Delete",
            cancelLabel: "Cancel");

        if (confirmed && DataContext is MainViewModel vm)
            vm.Stats.PerformReset();
    }
}
