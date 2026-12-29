using System.Reflection;

namespace nzart_quiz.Services;

/// <summary>
/// Provides the question bank and figure images that are compiled into the
/// application binary. Bundling them as embedded resources means an installed
/// copy works no matter where the program files are placed, with no sibling
/// data folder required.
///
/// All resources live under the "nzart_quiz.Resources" namespace, for example
/// "nzart_quiz.Resources.data.nzart.json" and "nzart_quiz.Resources.images.npn.jpg".
/// </summary>
public static class EmbeddedResources
{
    private const string ResourceRoot = "nzart_quiz.Resources";

    private static readonly Assembly Assembly = typeof(EmbeddedResources).Assembly;

    private static readonly Lazy<IReadOnlyDictionary<string, string>> ImageMap = new(BuildImageMap);

    /// <summary>Resource name of the bundled question bank.</summary>
    public static string QuestionBankResourceName => $"{ResourceRoot}.data.nzart.json";

    /// <summary>Resource name of the bundled figure descriptions.</summary>
    public static string FigureDescriptionsResourceName => $"{ResourceRoot}.data.figure-descriptions.json";

    /// <summary>True when the question bank is compiled into the binary.</summary>
    public static bool HasQuestionBank => Assembly.GetManifestResourceInfo(QuestionBankResourceName) is not null;

    /// <summary>Opens the embedded question bank, or null when it is not bundled.</summary>
    public static Stream? OpenQuestionBank()
        => Assembly.GetManifestResourceStream(QuestionBankResourceName);

    /// <summary>Opens the embedded figure descriptions, or null when not bundled.</summary>
    public static Stream? OpenFigureDescriptions()
        => Assembly.GetManifestResourceStream(FigureDescriptionsResourceName);

    /// <summary>
    /// Returns the figure image with the given file name (for example "npn.jpg")
    /// as bytes, or null when it is not bundled. Matching ignores case.
    /// </summary>
    public static byte[]? ReadImage(string fileName)
    {
        if (!ImageMap.Value.TryGetValue(fileName, out var resourceName))
            return null;

        using var stream = Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return null;

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static IReadOnlyDictionary<string, string> BuildImageMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var prefix = $"{ResourceRoot}.images.";

        foreach (var name in Assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(prefix, StringComparison.Ordinal))
                continue;

            // Resource names use dots as separators; recover the file name.
            var fileName = name[prefix.Length..];
            map[fileName] = name;
        }

        return map;
    }
}
