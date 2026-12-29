using System.Collections;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace nzart_quiz.Views;

/// <summary>
/// The list of answer choices, shared by the quiz and the practice exam. The
/// hosting view supplies the choice collection and the command to run when a
/// choice is clicked; the row template and highlight styles live here, so the two
/// screens cannot drift apart.
/// </summary>
public partial class ChoiceList : UserControl
{
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<ChoiceList, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<ChoiceList, ICommand?>(nameof(Command));

    public ChoiceList() => InitializeComponent();

    /// <summary>The choices to show, usually the host view model's collection.</summary>
    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>Run with the clicked choice as its parameter.</summary>
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }
}
