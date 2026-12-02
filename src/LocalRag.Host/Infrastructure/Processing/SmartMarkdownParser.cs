using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using LocalRag.Domain;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace LocalRag.Infrastructure.Processing;

/// <summary>Derives source-bound work observations from one immutable Markdown byte snapshot.</summary>
public sealed partial class SmartMarkdownParser
{
    public const string Version = "2";
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseTaskLists().Build();

    public static bool Supports(string path) => Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase) ||
        Path.GetExtension(path).Equals(".markdown", StringComparison.OrdinalIgnoreCase);

    public WorkDocument Parse(IndexedFile file, byte[] rawBytes)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(rawBytes);
        var hash = Convert.ToHexString(SHA256.HashData(rawBytes)).ToLowerInvariant();
        var diagnostics = new List<WorkDiagnostic>();
        var metadata = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        var bomBytes = rawBytes.AsSpan().StartsWith(new byte[] { 0xef, 0xbb, 0xbf }) ? 3 : 0;
        string content;
        try { content = StrictUtf8.GetString(rawBytes, bomBytes, rawBytes.Length - bomBytes); }
        catch (DecoderFallbackException)
        {
            diagnostics.Add(Diagnostic("unsupported-encoding", "Smart Markdown requires valid UTF-8; no task edits are available.", file));
            return new(Id(file.SourceId, file.RelativePath), file.FileId, file.SourceId, file.RelativePath,
                Path.GetFileNameWithoutExtension(file.RelativePath), null, null, metadata, [], [], diagnostics,
                "", hash, Version, DateTimeOffset.UtcNow, false);
        }
        if (content.Contains('\0'))
        {
            diagnostics.Add(Diagnostic("unsupported-encoding", "NUL-containing Markdown is not supported for work indexing.", file));
            return new(Id(file.SourceId, file.RelativePath), file.FileId, file.SourceId, file.RelativePath,
                Path.GetFileNameWithoutExtension(file.RelativePath), null, null, metadata, [], [], diagnostics,
                "", hash, Version, DateTimeOffset.UtcNow, false);
        }

        var lines = SplitLines(content);
        var masked = ReadFrontMatter(content, lines, metadata, diagnostics, file);
        var markdown = Markdown.Parse(masked, Pipeline);
        var topHeadings = markdown.OfType<HeadingBlock>().ToArray();
        var headingTitle = topHeadings.FirstOrDefault(heading => heading.Level == 1);
        var title = StringValue(metadata, "title") ?? StringValue(metadata, "name") ??
            (headingTitle is null ? null : InlineText(headingTitle.Inline)) ?? Path.GetFileNameWithoutExtension(file.RelativePath);
        if (StringValue(metadata, "title") is { } declaredTitle && StringValue(metadata, "name") is { } declaredName && declaredTitle != declaredName)
            diagnostics.Add(Diagnostic("metadata-conflict", "Front matter title and name differ; title takes precedence.", file, 1));
        var explicitId = StringValue(metadata, "id");
        var documentId = Id(file.SourceId, explicitId ?? file.RelativePath);
        var declaredKind = StringValue(metadata, "kind");
        var documentKind = declaredKind ?? DefaultKind(file.RelativePath);
        var lifecycle = StringValue(metadata, "status");
        var verification = Declaration(metadata, "verification") ?? Declaration(metadata, "verified");
        var approval = Declaration(metadata, "approval") ?? Declaration(metadata, "approved");
        var relationships = ReadRelationships(metadata);
        ValidateMetadata(metadata, diagnostics, file);
        var items = new List<WorkItem>();
        var lists = new List<WorkList>();
        var documentItemId = documentId;
        items.Add(new(documentItemId, documentId, file.SourceId, file.RelativePath, title, documentKind,
            lifecycle ?? "unknown", null, null, null, "", null, explicitId, 1, lines.Count,
            hash, false, lifecycle, verification, approval, relationships, null, documentKind));
        var headings = new List<(int Level, string Name)>();
        Walk(markdown, null, null, documentItemId);

        var duplicateIds = items.Where(item => item.ExplicitId is not null).GroupBy(item => item.ExplicitId!, StringComparer.Ordinal)
            .Where(group => group.Count() > 1).Select(group => group.Key).ToArray();
        foreach (var duplicateId in duplicateIds)
            diagnostics.Add(Diagnostic("duplicate-id", $"Explicit work ID '{duplicateId}' is repeated in this document; task editing is disabled.", file));
        if (diagnostics.Count > 0)
            items = items.Select(item => item with { CanToggle = false }).ToList();
        return new(documentId, file.FileId, file.SourceId, file.RelativePath, title, explicitId, declaredKind,
            metadata, lists, items, diagnostics, content, hash, Version, DateTimeOffset.UtcNow);

        void Walk(ContainerBlock container, string? parentListId, string? parentTaskId, string currentEntityId)
        {
            var currentEntityLevel = 0;
            for (var index = 0; index < container.Count; index++)
            {
                var block = container[index];
                if (block is QuoteBlock or CodeBlock or HtmlBlock) continue;
                if (block is HeadingBlock heading)
                {
                    var name = InlineText(heading.Inline);
                    if (currentEntityLevel > 0 && heading.Level <= currentEntityLevel)
                    {
                        currentEntityId = documentItemId;
                        currentEntityLevel = 0;
                    }
                    headings.RemoveAll(item => item.Level >= heading.Level);
                    headings.Add((heading.Level, name));
                    var headingExplicitId = ExplicitIdRegex().Match(Source(block));
                    var prefixId = HeadingIdRegex().Match(name);
                    var entityExplicitId = headingExplicitId.Success ? headingExplicitId.Groups["id"].Value : prefixId.Success ? prefixId.Groups["id"].Value : null;
                    if (heading.Level >= 2 && entityExplicitId is not null)
                    {
                        currentEntityId = Id(documentId, "entry", entityExplicitId);
                        currentEntityLevel = heading.Level;
                        items.Add(new(currentEntityId, documentId, file.SourceId, file.RelativePath, RemoveIdComment(name),
                            EntryKind(documentKind), "unknown", null, null, null, HeadingPath(), documentItemId,
                            entityExplicitId, heading.Line + 1, EndLine(heading), hash, false, null, null, null, [], null, documentKind));
                    }
                    continue;
                }
                if (block is not ListBlock list) continue;
                var label = index > 0 && container[index - 1] is ParagraphBlock preceding ? InlineText(preceding.Inline).Trim() : "";
                if (!label.EndsWith(':') || label.Contains('\n')) label = "";
                var listName = label.Length > 1 ? label[..^1].Trim() : headings.LastOrDefault().Name ?? "Tasks";
                var listId = Id(documentId, "list", list.Line.ToString(CultureInfo.InvariantCulture), listName);
                lists.Add(new(listId, listName, HeadingPath(), parentListId, list.Line + 1, EndLine(list)));
                foreach (var listChild in list)
                {
                    if (listChild is not ListItemBlock listItem) continue;
                    var taskId = parentTaskId;
                    var line = lines[Math.Clamp(listItem.Line, 0, lines.Count - 1)];
                    var match = TaskMarkerRegex().Match(line.Text);
                    if (match.Success && listItem.FirstOrDefault() is ParagraphBlock)
                    {
                        var directParagraphs = listItem.OfType<ParagraphBlock>().ToArray();
                        var text = string.Join("\n", directParagraphs.Select(paragraph => InlineText(paragraph.Inline)).Where(text => text.Length > 0));
                        text = TaskPrefixRegex().Replace(text, "").Trim();
                        if (text.Length == 0) text = match.Groups["title"].Value;
                        var idMatch = ExplicitIdRegex().Match(string.Join("\n", directParagraphs.Select(Source)));
                        var taskExplicitId = idMatch.Success ? idMatch.Groups["id"].Value : null;
                        text = RemoveIdComment(text);
                        taskId = Id(documentId, "task", taskExplicitId ?? $"{listItem.Line}:{text}");
                        var checkedValue = match.Groups["state"].Value != " ";
                        var markerCharacterOffset = line.Start + match.Groups["state"].Index;
                        var markerByteOffset = bomBytes + StrictUtf8.GetByteCount(content.AsSpan(0, markerCharacterOffset));
                        var kind = listName.Contains("acceptance", StringComparison.OrdinalIgnoreCase) ? "criterion" : "task";
                        items.Add(new(taskId, documentId, file.SourceId, file.RelativePath, text, kind,
                            checkedValue ? "checked" : "unchecked", checkedValue, listId, listName, HeadingPath(),
                            parentTaskId ?? currentEntityId, taskExplicitId, listItem.Line + 1, EndLine(listItem), hash,
                            true, null, null, null, [], markerByteOffset, documentKind));
                    }
                    Walk(listItem, listId, taskId, currentEntityId);
                }
            }
        }

        string HeadingPath() => string.Join(" / ", headings.Select(heading => heading.Name));
        string Source(Block block) => content.Substring(Math.Clamp(block.Span.Start, 0, content.Length),
            Math.Max(0, Math.Min(content.Length - Math.Clamp(block.Span.Start, 0, content.Length), block.Span.Length)));
        int EndLine(Block block)
        {
            var offset = Math.Clamp(block.Span.End, 0, Math.Max(0, content.Length - 1));
            var last = lines.FindLastIndex(line => line.Start <= offset);
            return Math.Max(block.Line + 1, last + 1);
        }
    }

    public static string DefaultKind(string path)
    {
        var stem = Path.GetFileNameWithoutExtension(path).ToUpperInvariant();
        string[] collections = ["EPICS", "FEATURES", "TASKS", "TODO", "REQUIREMENTS", "DECISIONS", "RISKS", "BLOCKERS", "DELIVERABLES", "CAMPAIGNS", "BRIEFS", "CHECKLISTS"];
        if (collections.Contains(stem, StringComparer.Ordinal)) return stem == "TODO" ? "tasks" : stem.ToLowerInvariant();
        (string Name, string Kind)[] singular = [("TEST-PLAN", "test-plan"), ("VERIFICATION", "verification"), ("ACCEPTANCE", "acceptance"),
            ("REQUIREMENT", "requirement"), ("DELIVERABLE", "deliverable"), ("CAMPAIGN", "campaign"), ("CHECKLIST", "checklist"),
            ("RUNBOOK", "runbook"), ("FEATURE", "feature"), ("BRIEF", "brief"), ("EPIC", "epic"), ("PLAN", "plan"),
            ("ADR", "decision"), ("DECISION", "decision"), ("BLOCKER", "blocker"), ("RISK", "risk"), ("REQ", "requirement")];
        foreach (var candidate in singular)
            if (stem == candidate.Name || stem.StartsWith(candidate.Name + "-", StringComparison.Ordinal)) return candidate.Kind;
        return "document";
    }

    public static bool IsCollectionKind(string kind) => kind is "epics" or "features" or "tasks" or "requirements" or "decisions" or "risks" or "blockers" or "deliverables" or "campaigns" or "briefs" or "checklists";
    public static string EntryKind(string kind) => IsCollectionKind(kind) ? kind.TrimEnd('s') : "entry";

    private static string ReadFrontMatter(string content, List<SourceLine> lines, Dictionary<string, JsonElement> metadata,
        List<WorkDiagnostic> diagnostics, IndexedFile file)
    {
        if (lines[0].Text.Trim() != "---") return content;
        var end = lines.FindIndex(1, line => line.Text.Trim() is "---" or "...");
        if (end < 0)
        {
            diagnostics.Add(Diagnostic("invalid-front-matter", "Front matter has no closing delimiter.", file, 1));
            return new string(content.Select(character => character is '\r' or '\n' ? character : ' ').ToArray());
        }
        var yaml = content[lines[0].End..lines[end].Start];
        var blanked = content.ToCharArray();
        for (var i = 0; i < lines[end].End; i++) if (blanked[i] is not ('\r' or '\n')) blanked[i] = ' ';
        if (string.IsNullOrWhiteSpace(yaml)) return new string(blanked);
        try
        {
            if (StrictUtf8.GetByteCount(yaml) > 65_536) throw new FormatException("Front matter exceeds 64 KiB.");
            var events = new Parser(new StringReader(yaml));
            var depth = 0;
            var nodes = 0;
            while (events.MoveNext())
            {
                if (++nodes > 4096) throw new FormatException("Front matter exceeds the node limit.");
                if (events.Current is AnchorAlias) throw new FormatException("YAML aliases are not supported.");
                if (events.Current is NodeEvent node && (!node.Anchor.IsEmpty || !node.Tag.IsEmpty))
                    throw new FormatException("YAML anchors and explicit tags are not supported.");
                if (events.Current is MappingStart or SequenceStart && ++depth > 16) throw new FormatException("Front matter exceeds the nesting limit.");
                if (events.Current is MappingEnd or SequenceEnd) depth--;
            }
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            if (stream.Documents.Count != 1 || stream.Documents[0].RootNode is not YamlMappingNode mapping)
                throw new FormatException("Front matter must be one YAML mapping.");
            var converted = ConvertYaml(mapping, 0) as Dictionary<string, object?> ?? throw new FormatException("Front matter must be a mapping.");
            foreach (var pair in converted) metadata.Add(pair.Key, JsonSerializer.SerializeToElement(pair.Value));
        }
        catch (Exception exception) when (exception is YamlException or FormatException or ArgumentException)
        {
            metadata.Clear();
            diagnostics.Add(Diagnostic("invalid-front-matter", "Invalid front matter: " + exception.Message[..Math.Min(exception.Message.Length, 200)], file, 1));
        }
        return new string(blanked);
    }

    private static object? ConvertYaml(YamlNode node, int depth)
    {
        if (depth > 16) throw new FormatException("Front matter exceeds the nesting limit.");
        if (node is YamlScalarNode scalar)
        {
            if (scalar.Style is ScalarStyle.Plain)
            {
                if (scalar.Value is null or "null" or "~") return null;
                if (bool.TryParse(scalar.Value, out var boolean)) return boolean;
                if (long.TryParse(scalar.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer)) return integer;
                if (double.TryParse(scalar.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number)) return number;
            }
            return scalar.Value;
        }
        if (node is YamlSequenceNode sequence) return sequence.Children.Select(child => ConvertYaml(child, depth + 1)).ToArray();
        if (node is YamlMappingNode mapping)
        {
            var result = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in mapping.Children)
            {
                if (entry.Key is not YamlScalarNode key || string.IsNullOrWhiteSpace(key.Value)) throw new FormatException("Metadata keys must be nonblank strings.");
                if (!result.TryAdd(key.Value, ConvertYaml(entry.Value, depth + 1))) throw new FormatException("Duplicate metadata key: " + key.Value);
            }
            return result;
        }
        throw new FormatException("Unsupported YAML node.");
    }

    private static void ValidateMetadata(Dictionary<string, JsonElement> metadata, List<WorkDiagnostic> diagnostics, IndexedFile file)
    {
        foreach (var name in new[] { "id", "title", "name", "kind", "status" })
            if (metadata.TryGetValue(name, out var value) && (value.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(value.GetString())))
                diagnostics.Add(Diagnostic("invalid-metadata", $"Metadata '{name}' must be a nonblank string.", file, 1));
        if (metadata.TryGetValue("description", out var description) && description.ValueKind != JsonValueKind.String)
            diagnostics.Add(Diagnostic("invalid-metadata", "Metadata 'description' must be a string.", file, 1));
        foreach (var name in new[] { "parent", "depends_on", "evidence" })
            if (metadata.TryGetValue(name, out var relation) && relation.ValueKind != JsonValueKind.String &&
                (relation.ValueKind != JsonValueKind.Array || relation.EnumerateArray().Any(value => value.ValueKind != JsonValueKind.String)))
                diagnostics.Add(Diagnostic("invalid-metadata", $"Metadata '{name}' must be a reference string or list of strings.", file, 1));
        foreach (var pair in metadata.Where(pair => pair.Key is "date" or "created" or "updated" or "due" || pair.Key.EndsWith("_date", StringComparison.OrdinalIgnoreCase)))
            if (pair.Value.ValueKind != JsonValueKind.String || !IsoDateRegex().IsMatch(pair.Value.GetString() ?? "") ||
                !DateTimeOffset.TryParse(pair.Value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                diagnostics.Add(Diagnostic("invalid-date", $"Metadata '{pair.Key}' must contain an explicit valid date.", file, 1));
    }

    private static List<WorkRelationship> ReadRelationships(Dictionary<string, JsonElement> metadata)
    {
        var result = new List<WorkRelationship>();
        foreach (var name in new[] { "parent", "depends_on", "evidence" })
        {
            if (!metadata.TryGetValue(name, out var value)) continue;
            var values = value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : new[] { value };
            foreach (var target in values)
                if (target.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(target.GetString())) result.Add(new(name, target.GetString()!));
        }
        return result;
    }

    private static string? StringValue(Dictionary<string, JsonElement> metadata, string key) =>
        metadata.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString()) ? value.GetString()!.Trim() : null;

    private static string? Declaration(Dictionary<string, JsonElement> metadata, string key) =>
        metadata.TryGetValue(key, out var value) && value.ValueKind != JsonValueKind.Null ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.GetRawText() : null;

    private static string InlineText(ContainerInline? inline)
    {
        if (inline is null) return "";
        var result = new StringBuilder();
        Append(inline);
        return result.ToString().Trim();
        void Append(ContainerInline container)
        {
            for (var current = container.FirstChild; current is not null; current = current.NextSibling)
            {
                if (current is LiteralInline literal) result.Append(literal.Content.ToString());
                else if (current is CodeInline code) result.Append(code.Content);
                else if (current is LineBreakInline) result.Append('\n');
                else if (current is ContainerInline nested) Append(nested);
            }
        }
    }

    private static List<SourceLine> SplitLines(string content)
    {
        var result = new List<SourceLine>();
        var start = 0;
        for (var i = 0; i < content.Length; i++)
        {
            if (content[i] is not ('\r' or '\n')) continue;
            var textEnd = i;
            if (content[i] == '\r' && i + 1 < content.Length && content[i + 1] == '\n') i++;
            result.Add(new(start, i + 1, content[start..textEnd]));
            start = i + 1;
        }
        result.Add(new(start, content.Length, content[start..]));
        return result;
    }

    private static string RemoveIdComment(string value) => ExplicitIdRegex().Replace(value, "").Trim();
    private static string Id(params string[] values) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', values)))).ToLowerInvariant();
    private static WorkDiagnostic Diagnostic(string code, string message, IndexedFile file, int? line = null) => new(code, message, file.SourceId, file.RelativePath, line);
    private sealed record SourceLine(int Start, int End, string Text);

    [GeneratedRegex(@"^\s*(?:[-+*]|\d+[.)])\s+\[(?<state>[ xX])\](?:\s+|$)(?<title>.*)$")]
    private static partial Regex TaskMarkerRegex();
    [GeneratedRegex(@"^\[[ xX]\]\s*")]
    private static partial Regex TaskPrefixRegex();
    [GeneratedRegex(@"<!--\s*work:id=(?<id>[A-Za-z0-9][A-Za-z0-9._:-]{0,119})\s*-->")]
    private static partial Regex ExplicitIdRegex();
    [GeneratedRegex(@"^(?<id>[A-Za-z][A-Za-z0-9_]*-\d[A-Za-z0-9._-]*)(?:\s|:|$)")]
    private static partial Regex HeadingIdRegex();
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}(?:$|T)")]
    private static partial Regex IsoDateRegex();
}
