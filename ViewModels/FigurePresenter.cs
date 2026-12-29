using CommunityToolkit.Mvvm.ComponentModel;
using nzart_quiz.Services;

namespace nzart_quiz.ViewModels;

/// <summary>
/// Presents a question's figure for both themes: the light and dark renderings,
/// whether there is a figure at all, and its screen-reader description. The quiz
/// and the practice exam both own one, so the loading and fall-back rules live in
/// one place. It carries only byte arrays, so it has no Avalonia dependency.
/// </summary>
public partial class FigurePresenter : ObservableObject
{
    /// <summary>Light-theme rendering of the current figure, or null.</summary>
    [ObservableProperty]
    public partial byte[]? LightImageBytes { get; set; }

    /// <summary>Dark-theme rendering of the current figure, or null.</summary>
    [ObservableProperty]
    public partial byte[]? DarkImageBytes { get; set; }

    [ObservableProperty]
    public partial bool HasImage { get; set; }

    /// <summary>
    /// Screen-reader description of the current figure (empty when there is
    /// none). Bound to the figure's automation name so assistive technology can
    /// announce what the diagram shows.
    /// </summary>
    [ObservableProperty]
    public partial string Description { get; set; } = "";

    /// <summary>
    /// Loads the figure for a question, or clears it when there is none. A missing
    /// or unreadable figure never throws, so the quiz keeps working.
    /// </summary>
    public void Load(string? fileName)
    {
        Description = FigureDescriptions.For(fileName);

        if (fileName is null)
        {
            Set(null, null);
            return;
        }

        try
        {
            Set(
                PathResolver.ReadImage(fileName, FigureTheme.Light),
                PathResolver.ReadImage(fileName, FigureTheme.Dark));
        }
        catch (Exception)
        {
            Set(null, null);
        }
    }

    private void Set(byte[]? light, byte[]? dark)
    {
        LightImageBytes = light;
        DarkImageBytes = dark;
        HasImage = light is not null || dark is not null;
    }
}
