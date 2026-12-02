using System.IO.Enumeration;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using LocalRag.Domain;
using LocalRag.Infrastructure.Processing;

namespace LocalRag.Application;

public sealed record WorkConfiguration(int SchemaVersion = 1, string WorkspaceType = "general", Dictionary<string, string>? FilenameKinds = null,
    string[]? ChecklistInclude = null, string[]? ChecklistExclude = null, bool UseDefaultFilenameKinds = true)
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Regex> _patterns = new(StringComparer.Ordinal);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static async Task<(WorkConfiguration Configuration, string Fingerprint)> ReadAsync(string projectRoot, CancellationToken ct)
    {
        var snapshot = await WorkConfigurationService.ReadSnapshotAsync(projectRoot, ct);
        return (snapshot.Configuration, snapshot.Revision ?? "defaults-1");
    }

    public static WorkConfiguration Parse(string content)
    {
        if (content is null || Encoding.UTF8.GetByteCount(content) > 65536) throw new ArgumentException("Work configuration must be at most 64 KiB.");
        try
        {
            using var parsed = JsonDocument.Parse(content);
            if (parsed.RootElement.ValueKind != JsonValueKind.Object) throw new ArgumentException("Work configuration must be an object.");
            ValidateUnique(parsed.RootElement);
            var value = JsonSerializer.Deserialize<WorkConfiguration>(content, Json) ?? throw new ArgumentException("Work configuration is empty.");
            if (value.SchemaVersion != 1 || !parsed.RootElement.TryGetProperty("schemaVersion", out _)) throw new ArgumentException("Work configuration requires schemaVersion 1.");
            if (string.IsNullOrWhiteSpace(value.WorkspaceType) || value.WorkspaceType.Length > 80 || value.FilenameKinds?.Count > 100)
                throw new ArgumentException("Work configuration workspace type or filename map exceeds supported bounds.");
            foreach (var (pattern, kind) in value.FilenameKinds ?? [])
                if (string.IsNullOrWhiteSpace(pattern) || pattern.Length > 120 || pattern.IndexOfAny(['/', '\\', ':']) >= 0 || string.IsNullOrWhiteSpace(kind) || kind.Length > 80)
                    throw new ArgumentException("Filename conventions require basename patterns and nonblank kinds of at most 80 characters.");
            ValidatePatterns(value.ChecklistInclude);
            ValidatePatterns(value.ChecklistExclude);
            return value;
        }
        catch (JsonException error) { throw new ArgumentException("Malformed work configuration. Repair .localrag-work.json before querying work.", error); }
    }

    public string Classify(WorkDocument document)
    {
        if (!string.IsNullOrWhiteSpace(document.DeclaredKind)) return document.DeclaredKind;
        var name = Path.GetFileName(document.RelativePath);
        foreach (var (pattern, kind) in FilenameKinds ?? [])
            if (FileSystemName.MatchesSimpleExpression(pattern, name, ignoreCase: true)) return kind;
        return UseDefaultFilenameKinds ? SmartMarkdownParser.DefaultKind(document.RelativePath) : "document";
    }

    public bool Includes(string relativePath) => SmartMarkdownParser.Supports(relativePath) &&
        (ChecklistInclude is null || ChecklistInclude.Any(pattern => Matches(pattern, relativePath))) &&
        !(ChecklistExclude?.Any(pattern => Matches(pattern, relativePath)) ?? false);

    private static void ValidatePatterns(string[]? patterns)
    {
        if (patterns is null) return;
        if (patterns.Length > 100) throw new ArgumentException("Checklist rules allow at most 100 patterns per list.");
        foreach (var pattern in patterns)
        {
            if (string.IsNullOrWhiteSpace(pattern) || pattern.Length > 512 || pattern != pattern.Trim() ||
                pattern.IndexOfAny(['\\', ':', '<', '>', '|', '"', '[', ']']) >= 0 || pattern.Any(char.IsControl) ||
                pattern.Split('/').Any(segment => segment is "" or "." or ".." || (segment.Contains("**", StringComparison.Ordinal) && segment != "**")))
                throw new ArgumentException("Checklist patterns must be relative filenames or paths using /, *, ? and complete ** segments; absolute paths and traversal are not allowed.");
        }
        if (patterns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != patterns.Length)
            throw new ArgumentException("Checklist patterns must be distinct, ignoring case.");
    }

    private bool Matches(string pattern, string relativePath)
    {
        var path = relativePath.Replace('\\', '/');
        if (!pattern.Contains('/')) return FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(path), ignoreCase: true);
        return _patterns.GetOrAdd(pattern, CreatePattern).IsMatch(path);
    }

    private static Regex CreatePattern(string pattern)
    {
        // Generated expressions only; non-backtracking matching bounds work for user-supplied globs.
        var expression = new StringBuilder("\\A");
        var segments = pattern.Split('/');
        for (var index = 0; index < segments.Length; index++)
        {
            var segment = segments[index];
            if (segment == "**") expression.Append(index == segments.Length - 1 ? ".*" : "(?:[^/]+/)*");
            else
            {
                foreach (var character in segment)
                    expression.Append(character == '*' ? "[^/]*" : character == '?' ? "[^/]" : Regex.Escape(character.ToString()));
                if (index != segments.Length - 1) expression.Append('/');
            }
        }
        expression.Append("\\z");
        return new Regex(expression.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }

    private static void ValidateUnique(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!keys.Add(property.Name)) throw new ArgumentException("Duplicate work configuration keys are not supported.");
                ValidateUnique(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array) foreach (var child in element.EnumerateArray()) ValidateUnique(child);
    }
}
