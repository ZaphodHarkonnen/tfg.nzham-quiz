using System.Threading.Tasks;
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
        var confirmed = await ConfirmResetAsync();
        if (confirmed && DataContext is MainViewModel vm)
            vm.Stats.PerformReset();
    }

    private async Task<bool> ConfirmResetAsync()
    {
        var result = false;

        var dialogRef = new Window
        {
            Title = "Reset statistics",
            Width = 400,
            Height = 190,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
        };

        Button MakeButton(string label, bool value)
        {
            var button = new Button { Content = label };
            button.Click += (_, _) =>
            {
                result = value;
                dialogRef.Close();
            };
            return button;
        }

        // Cancel is the safe default and answers Escape; it also takes focus so a
        // keyboard user can dismiss the dialog without tabbing.
        var cancelButton = MakeButton("Cancel", false);
        cancelButton.IsDefault = true;
        cancelButton.IsCancel = true;

        var buttons = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 10,
        };
        buttons.Children.Add(cancelButton);
        buttons.Children.Add(MakeButton("Delete", true));

        dialogRef.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock
                {
                    Text = "Delete all recorded statistics? This cannot be undone.",
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                },
                buttons,
            },
        };

        dialogRef.Opened += (_, _) => cancelButton.Focus();

        await dialogRef.ShowDialog(this);
        return result;
    }
}
