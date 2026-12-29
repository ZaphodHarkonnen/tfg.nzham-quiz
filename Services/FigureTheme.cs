namespace nzart_quiz.Services;

/// <summary>
/// Which themed rendering of a figure to load. Figures are rendered twice, on a
/// transparent background — black ink for light themes and white ink for dark
/// themes — so the diagram reads cleanly on either theme. See
/// <c>packaging/build-figures.sh</c>.
/// </summary>
public enum FigureTheme
{
    Light,
    Dark,
}
