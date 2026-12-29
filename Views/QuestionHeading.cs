using Avalonia;
using Avalonia.Controls;

namespace nzart_quiz.Views;

/// <summary>
/// A focusable, non-tab-stop question heading that moves keyboard focus to itself
/// whenever its text changes. The quiz and the practice exam both use it, so a
/// keyboard or screen-reader user starts on each new question rather than on a
/// control that has just been replaced.
/// </summary>
public class QuestionHeading : TextBlock
{
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TextProperty && IsEffectivelyVisible)
            Focus();
    }
}
