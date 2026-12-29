using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace nzart_quiz.Views;

/// <summary>
/// A small modal yes/no dialog shared by the screens. The safe answer is the
/// default button (Enter) and cancels the dialog (Escape), and it takes focus when
/// the dialog opens, so a keyboard user can answer without tabbing.
/// </summary>
internal static class ConfirmationDialog
{
    public static async Task<bool> ShowAsync(
        Window owner,
        string title,
        string message,
        string confirmLabel,
        string cancelLabel)
    {
        var result = false;

        var dialog = new Window
        {
            Title = title,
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

        var cancelButton = MakeButton(cancelLabel, value: false);
        cancelButton.IsDefault = true;
        cancelButton.IsCancel = true;

        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 10,
        };
        buttons.Children.Add(cancelButton);
        buttons.Children.Add(MakeButton(confirmLabel, value: true));

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16,
            Children =
            {
                new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                buttons,
            },
        };

        dialog.Opened += (_, _) => cancelButton.Focus();

        await dialog.ShowDialog(owner);
        return result;
    }
}
