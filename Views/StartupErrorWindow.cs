using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace nzart_quiz.Views;

/// <summary>Minimal window shown when the app cannot start (e.g. missing data).</summary>
internal static class StartupErrorWindow
{
    public static Window Create(string message)
    {
        return new Window
        {
            Title = "NZART Quiz — startup error",
            Width = 560,
            Height = 240,
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Spacing = 12,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Could not start the quiz.",
                        FontSize = 18,
                        FontWeight = FontWeight.SemiBold,
                    },
                    new TextBlock
                    {
                        Text = message,
                        TextWrapping = TextWrapping.Wrap,
                    },
                    new TextBlock
                    {
                        Text = "Expected the question bank at: " +
                               Services.PathResolver.DefaultDataPath,
                        TextWrapping = TextWrapping.Wrap,
                        Opacity = 0.7,
                        FontSize = 12,
                    },
                },
            },
        };
    }
}
