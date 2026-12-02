using LocalRag.Api;

namespace LocalRag.Application;

/// <summary>Portable child-folder declarations; filesystem containment is checked again at use time.</summary>
public static class ProjectFolderPaths
{
    public static IReadOnlyList<string> Normalize(IReadOnlyList<string>? folders)
    {
        if (folders is null || folders.Count > 64) throw new ArgumentException("indexedFolders must be an array of at most 64 relative child folders.");
        var result = new List<string>();
        foreach (var value in folders)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Length > 512) throw new ArgumentException("Indexed folder paths must contain 1–512 characters.");
            var path = value.Replace('\\', '/');
            var segments = path.Split('/');
            if (segments.Any(segment => string.IsNullOrWhiteSpace(segment) || segment is "." or ".." || segment.EndsWith('.') || segment.EndsWith(' ') ||
                segment.Any(c => c < 32 || "<>:\"|?*".Contains(c)) || IsDeviceName(segment)))
                throw new ArgumentException("Use relative child folder paths without traversal, absolute roots, wildcards, device names or empty segments.");
            if (result.Any(other => Overlaps(other, path, '/'))) throw new ArgumentException("Indexed folders must be distinct and must not overlap.");
            result.Add(path);
        }
        return result;
    }

    private static bool IsDeviceName(string segment)
    {
        var name = segment.Split('.')[0].ToUpperInvariant();
        return name is "CON" or "PRN" or "AUX" or "NUL" ||
            name.Length == 4 && (name.StartsWith("COM", StringComparison.Ordinal) || name.StartsWith("LPT", StringComparison.Ordinal)) && name[3] is >= '1' and <= '9';
    }

    public static string ProjectRoot(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value) || !Directory.Exists(value))
            throw new ArgumentException("Choose an existing absolute project folder explicitly for version 2.");
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(value));
        HostFolderPicker.EnsureNoReparsePoints(root);
        return root;
    }

    public static string Resolve(string root, string folder)
    {
        var normalized = Normalize([folder])[0];
        var path = Path.GetFullPath(Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Indexed folders must remain inside the selected project.");
        if (!Directory.Exists(path)) throw new ArgumentException($"Indexed folder '{folder}' does not exist. Restore it or edit the declaration.");
        HostFolderPicker.EnsureNoReparsePoints(path);
        return Path.TrimEndingDirectorySeparator(path);
    }

    public static bool Same(string? left, string? right) => left is not null && right is not null &&
        Path.TrimEndingDirectorySeparator(left).Equals(Path.TrimEndingDirectorySeparator(right), StringComparison.OrdinalIgnoreCase);
    public static bool Overlaps(string left, string right, char separator) => left.Equals(right, StringComparison.OrdinalIgnoreCase) ||
        left.StartsWith(right + separator, StringComparison.OrdinalIgnoreCase) || right.StartsWith(left + separator, StringComparison.OrdinalIgnoreCase);
}
