using System.Text.Json;

namespace LocalRag.Domain;

public sealed record WorkDiagnostic(string Code, string Message, string? SourceId = null, string? RelativePath = null, int? Line = null);
public sealed record WorkRelationship(string Type, string Target, string? ResolvedItemId = null);
public sealed record WorkList(string ListId, string Name, string HeadingPath, string? ParentListId, int StartLine, int EndLine);

/// <summary>A source-bound observation. Explicit IDs support links; file hashes guard edits.</summary>
public sealed record WorkItem(
    string ItemId, string DocumentId, string SourceId, string RelativePath, string Title,
    string Kind, string State, bool? Checked, string? ListId, string? ListName,
    string HeadingPath, string? ParentItemId, string? ExplicitId, int StartLine, int EndLine,
    string FileHash, bool CanToggle, string? Lifecycle, string? Verification, string? Approval,
    IReadOnlyList<WorkRelationship> Relationships, int? MarkerByteOffset = null, string DocumentKind = "document");

/// <summary>Canonical parsed Markdown; project filename conventions are applied only on reads.</summary>
public sealed record WorkDocument(
    string DocumentId, string FileId, string SourceId, string RelativePath, string Title,
    string? ExplicitId, string? DeclaredKind, IReadOnlyDictionary<string, JsonElement> Metadata,
    IReadOnlyList<WorkList> Lists, IReadOnlyList<WorkItem> Items, IReadOnlyList<WorkDiagnostic> Diagnostics,
    string Content, string FileHash, string ParserVersion, DateTimeOffset IndexedUtc, bool SupportedEncoding = true);

public sealed record WorkScopeRequest(string ProjectRoot, string[]? SourceIds = null, string? ProjectConfiguration = null);
public sealed record WorkItemsRequest(string ProjectRoot, string[]? SourceIds = null, string? ProjectConfiguration = null,
    string? Kind = null, string? State = null, string? ListName = null, string? PathPrefix = null,
    string? Text = null, int Offset = 0, int Limit = 50);
public sealed record WorkItemRequest(string ProjectRoot, string ItemId, string[]? SourceIds = null, string? ProjectConfiguration = null);
public sealed record WorkCheckRequest(string ProjectRoot, string ItemId, string ExpectedFileHash, bool Checked,
    string[]? SourceIds = null, string? ProjectConfiguration = null, string? ExpectedWorkConfigurationFingerprint = null);
public sealed record WorkCheckResponse(string ItemId, bool Checked, string FileHash, bool PendingRefresh);
public sealed record WorkSourceState(string SourceId, string DisplayName, string Status, bool QueryVisible,
    DateTimeOffset? LastSuccessfulIndexUtc, string? Reason, long? CompletedGeneration = null);
public sealed record WorkTotals(int Documents, int Lists, int Items, int Tasks, int Checked, int Unchecked);
public sealed record WorkGroup(string Name, int Count, int Checked, int Unchecked);
public sealed record WorkAttention(IReadOnlyList<WorkItem> Blocked, IReadOnlyList<WorkItem> Review, IReadOnlyList<WorkItem> Verification);
public sealed record WorkOverview(string ProjectRoot, string WorkspaceType, bool Complete, DateTimeOffset GeneratedUtc,
    WorkTotals Totals, IReadOnlyList<WorkGroup> ByKind, IReadOnlyList<WorkGroup> ByFile, IReadOnlyList<WorkGroup> ByList,
    WorkAttention Attention, IReadOnlyList<WorkSourceState> Sources, IReadOnlyList<WorkDiagnostic> Diagnostics, string WorkConfigurationFingerprint = "defaults-1");
public sealed record WorkItemsResponse(IReadOnlyList<WorkItem> Items, int Total, int Offset, int Limit, bool HasMore,
    bool Complete, IReadOnlyList<WorkSourceState> Sources, IReadOnlyList<WorkDiagnostic> Diagnostics, string WorkConfigurationFingerprint = "defaults-1");
public sealed record WorkItemResponse(WorkItem Item, WorkDocument Document, string Content, IReadOnlyList<WorkItem> RelatedItems, string WorkConfigurationFingerprint = "defaults-1");
