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
            if (TopLevel.GetTopLevel(this) is not Window owner)
                return;

            var confirmed = await ConfirmationDialog.ShowAsync(
                owner,
                title: "Submit exam",
                message: $"{vm.UnansweredCount} question{(vm.UnansweredCount == 1 ? "" : "s")} " +
                         "still have no answer. Submit the exam anyway?",
                confirmLabel: "Submit anyway",
                cancelLabel: "Keep working");

            if (!confirmed)
                return;
        }

        if (vm.SubmitCommand.CanExecute(null))
            vm.SubmitCommand.Execute(null);
    }
}
