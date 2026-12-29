namespace nzart_quiz.Services;

/// <summary>
/// Resolves bundled data and figure paths, preferring the copy next to the
/// executable (published builds) and falling back to the source tree (dev runs).
///
/// Figure images are usually compiled into the binary, so <see cref="ReadImage"/>
/// first tries embedded resources and only then falls back to files on disk.
/// </summary>
public static class PathResolver
{
    private static string? _imagesOverride;
    private static string? _devImagesFallback;

    /// <summary>Root directory containing the running executable.</summary>
    public static string AppDirectory => AppContext.BaseDirectory;

    public static string DefaultDataPath => Path.Combine(AppDirectory, "data", "nzart.json");

    /// <summary>
    /// Returns the bytes of a figure image for the given theme, preferring the
    /// embedded copy and falling back to a file on disk. A themed rendering
    /// <c>&lt;name&gt;.light.png</c> or <c>&lt;name&gt;.dark.png</c> is preferred
    /// over the original <c>&lt;name&gt;.jpg</c> scan. Returns null when the image
    /// is missing.
    /// </summary>
    public static byte[]? ReadImage(string fileName, FigureTheme theme = FigureTheme.Light)
    {
        foreach (var candidate in Candidates(fileName, theme))
        {
            var embedded = EmbeddedResources.ReadImage(candidate);
            if (embedded is not null)
                return embedded;

            foreach (var dir in ImageSearchDirectories())
            {
                var path = Path.Combine(dir, candidate);
                if (File.Exists(path))
                    return File.ReadAllBytes(path);
            }
        }

        return null;
    }

    /// <summary>Absolute path to a figure file, or the bundled filename when not found.</summary>
    public static string ResolveImage(string fileName, FigureTheme theme = FigureTheme.Light)
    {
        foreach (var candidate in Candidates(fileName, theme))
        {
            foreach (var dir in ImageSearchDirectories())
            {
                var path = Path.Combine(dir, candidate);
                if (File.Exists(path))
                    return Path.GetFullPath(path);
            }
        }
        return Path.Combine(AppDirectory, "images", fileName);
    }

    /// <summary>
    /// Figure files to try, in order of preference: a themed rendering
    /// (<c>&lt;name&gt;.light.png</c> or <c>&lt;name&gt;.dark.png</c>, from the
    /// SVG master) first, then the given name (usually the original <c>.jpg</c>
    /// scan).
    /// </summary>
    private static IEnumerable<string> Candidates(string fileName, FigureTheme theme)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName);
        var suffix = theme == FigureTheme.Dark ? "dark" : "light";
        yield return $"{baseName}.{suffix}.png";
        yield return fileName;
    }

    private static IEnumerable<string> ImageSearchDirectories()
    {
        if (_imagesOverride is not null)
            yield return _imagesOverride;

        yield return Path.Combine(AppDirectory, "images");
        yield return Path.Combine(AppDirectory, "public"); // legacy layout

        // Walk up from the executable to find a source-tree images/ folder,
        // covering the case where the app is run from bin/Debug/net10.0.
        var dir = new DirectoryInfo(AppDirectory);
        for (var depth = 0; dir is not null && depth < 6; depth++, dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "images");
            if (Directory.Exists(candidate))
                yield return candidate;
        }

        if (_devImagesFallback is not null)
            yield return _devImagesFallback;
    }

    public static void OverrideImages(string? directory) => _imagesOverride = directory;

    public static void SetDevFallback(string? directory) => _devImagesFallback = directory;
}
