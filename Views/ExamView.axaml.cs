using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class ExamView : UserControl
{
    public ExamView()
    {
        InitializeComponent();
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
