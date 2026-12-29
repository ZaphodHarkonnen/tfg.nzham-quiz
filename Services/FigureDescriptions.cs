using System.Text.Json;

namespace nzart_quiz.Services;

/// <summary>
/// Screen-reader descriptions of the question figures, keyed by the figure's
/// base name (for example "npn"). They are taken from the <c>&lt;desc&gt;</c>
/// element of the SVG master in <c>figures/</c> and written to
/// <c>data/figure-descriptions.json</c> by <c>packaging/build-figures.sh</c>,
/// which keeps the SVG the single source of truth for each figure.
/// </summary>
public static class FigureDescriptions
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Descriptions = new(Load);

    /// <summary>
    /// Returns the description for a figure file name such as "npn.jpg", or an
    /// empty string when there is none, so the result can be bound directly to
    /// <c>AutomationProperties.Name</c>.
    /// </summary>
    public static string For(string? figureFileName)
    {
        if (string.IsNullOrEmpty(figureFileName))
            return "";

        var key = Path.GetFileNameWithoutExtension(figureFileName);
        return Descriptions.Value.TryGetValue(key, out var text) ? text : "";
    }

    private static IReadOnlyDictionary<string, string> Load()
    {
        try
        {
            using var stream = OpenStream();
            if (stream is null)
                return Empty();

            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
            return map is null ? Empty() : new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            // A missing or malformed descriptions file must never break the quiz.
            return Empty();
        }
    }

    private static IReadOnlyDictionary<string, string> Empty()
        => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static Stream? OpenStream()
    {
        var embedded = EmbeddedResources.OpenFigureDescriptions();
        if (embedded is not null)
            return embedded;

        var path = Path.Combine(AppContext.BaseDirectory, "data", "figure-descriptions.json");
        return File.Exists(path) ? File.OpenRead(path) : null;
    }
}
