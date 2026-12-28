namespace nzart_quiz.Services;

/// <summary>
/// Resolves bundled data and figure paths, preferring the copy next to the
/// executable (published builds) and falling back to the source tree (dev runs).
/// </summary>
public static class PathResolver
{
    private static string? _imagesOverride;
    private static string? _devImagesFallback;

    /// <summary>Root directory containing the running executable.</summary>
    public static string AppDirectory => AppContext.BaseDirectory;

    public static string DefaultDataPath => Path.Combine(AppDirectory, "data", "nzart.json");

    /// <summary>Absolute path to a figure file, or the bundled filename when not found.</summary>
    public static string ResolveImage(string fileName)
    {
        foreach (var dir in ImageSearchDirectories())
        {
            var candidate = Path.Combine(dir, fileName);
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }
        return Path.Combine(AppDirectory, "images", fileName);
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
