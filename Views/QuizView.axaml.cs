using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

public partial class QuizView : UserControl
{
    public QuizView()
    {
        InitializeComponent();
        // Handle keys at the control level so a number press answers the
        // current question regardless of which child has focus.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not QuizViewModel vm)
            return;

        // Number keys 1..9 (top row and numpad) select the matching choice.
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
        Key.D1 or Key.NumPad1 => 1,
        Key.D2 or Key.NumPad2 => 2,
        Key.D3 or Key.NumPad3 => 3,
        Key.D4 or Key.NumPad4 => 4,
        Key.D5 or Key.NumPad5 => 5,
        Key.D6 or Key.NumPad6 => 6,
        Key.D7 or Key.NumPad7 => 7,
        Key.D8 or Key.NumPad8 => 8,
        Key.D9 or Key.NumPad9 => 9,
        _ => null,
    };
}
