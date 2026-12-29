using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace nzart_quiz.Views;

/// <summary>Minimal window shown when the app cannot start (e.g. missing data).</summary>
internal static class StartupErrorWindow
{
    public static Window Create(string message)
    {
        var window = new Window
        {
            Title = "NZART Quiz — startup error",
            Width = 560,
            Height = 280,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            CanResize = false,
        };

        // A Close button that also answers Enter and Escape, and takes focus, so
        // the window can be dismissed without reaching for the mouse.
        var closeButton = new Button
        {
            Content = "Close",
            IsDefault = true,
            IsCancel = true,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        closeButton.Click += (_, _) => window.Close();

        var heading = new TextBlock
        {
            Text = "Could not start the quiz.",
            FontSize = 18,
            FontWeight = FontWeight.SemiBold,
        };
        AutomationProperties.SetHeadingLevel(heading, 1);

        var messageText = new TextBlock
        {
            Text = message,
            TextWrapping = TextWrapping.Wrap,
        };
        AutomationProperties.SetLiveSetting(messageText, AutomationLiveSetting.Assertive);

        window.Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 12,
            Children =
            {
                heading,
                messageText,
                new TextBlock
                {
                    Text = "Expected the question bank at: " +
                           Services.PathResolver.DefaultDataPath,
                    TextWrapping = TextWrapping.Wrap,
                    Opacity = 0.7,
                    FontSize = 12,
                },
                closeButton,
            },
        };

        window.Opened += (_, _) => closeButton.Focus();
        return window;
    }
}
