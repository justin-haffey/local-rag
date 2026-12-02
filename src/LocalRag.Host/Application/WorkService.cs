using System.Security.Cryptography;
using LocalRag.Domain;
using LocalRag.Configuration;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Management;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;
using Microsoft.Extensions.Options;

namespace LocalRag.Application;

/// <summary>Exact project work queries and guarded browser task edits over the canonical Markdown projection.</summary>
public sealed class WorkService(
    ISourceRegistry sources, SqliteIndexStateStore store, IReconciliationStore reconciliations,
    SourceIndexingStateStore indexingStates, IChunkProfileStateStore profiles, SourceOperationGate sourceGate,
    HostMaintenanceCoordinator maintenance, ProjectConfigurationService projects, ReconciliationScheduler scheduler,
    FilePolicy filePolicy, IOptions<LocalRagOptions> options)
{
    public async Task<WorkOverview> GetOverviewAsync(WorkScopeRequest request, CancellationToken ct)
    {
        var snapshot = await ReadAsync(request, ct);
        var items = snapshot.Items;
        var tasks = items.Where(item => item.Checked is not null).ToArray();
        return new(snapshot.ProjectRoot, snapshot.Configuration.WorkspaceType, snapshot.Complete, DateTimeOffset.UtcNow,
            new(snapshot.Documents.Count, snapshot.Documents.Sum(document => document.Lists.Count), items.Count, tasks.Length,
                tasks.Count(item => item.Checked == true), tasks.Count(item => item.Checked == false)),
            Group(items, item => item.Kind), Group(items, item => $"{item.SourceId}/{item.RelativePath}"),
            Group(items.Where(item => item.ListName is not null), item => item.ListName!),
            new(items.Where(item => IsDeclared(item, "blocked", "blocker", "blockers")).Take(12).ToArray(),
                items.Where(item => IsDeclared(item, "review", "in-review", "awaiting-review")).Take(12).ToArray(),
                items.Where(item => item.Verification is not null || IsDeclared(item, "verification", "acceptance", "acceptance criteria")).Take(12).ToArray()),
            snapshot.Sources, snapshot.Diagnostics, snapshot.ConfigurationFingerprint);
    }

    public async Task<WorkItemsResponse> ListItemsAsync(WorkItemsRequest request, CancellationToken ct)
    {
        if (request.Limit is < 1 or > 100 || request.Offset is < 0 or > 1_000_000) throw new ArgumentException("Work pages require limit 1–100 and offset 0–1,000,000.");
        if (request.PathPrefix is { Length: > 512 } || request.Text is { Length: > 1000 } || request.Kind is { Length: > 80 } || request.State is { Length: > 80 } || request.ListName is { Length: > 300 })
            throw new ArgumentException("Work filters exceed supported lengths.");
        if (request.PathPrefix is { } prefix && (Path.IsPathRooted(prefix) || prefix.Split('/', '\\').Contains("..", StringComparer.Ordinal)))
            throw new ArgumentException("Work path filter must be source-relative.");
        var snapshot = await ReadAsync(new(request.ProjectRoot, request.SourceIds, request.ProjectConfiguration), ct);
        var filtered = snapshot.Items.Where(item =>
            (request.Kind is null || string.Equals(item.Kind, request.Kind, StringComparison.OrdinalIgnoreCase)) &&
            (request.State is null || string.Equals(item.State, request.State, StringComparison.OrdinalIgnoreCase)) &&
            (request.ListName is null || string.Equals(item.ListName, request.ListName, StringComparison.OrdinalIgnoreCase)) &&
            (request.PathPrefix is null || item.RelativePath.Replace('\\', '/').StartsWith(request.PathPrefix.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase)) &&
            (request.Text is null || item.Title.Contains(request.Text, StringComparison.OrdinalIgnoreCase) || item.RelativePath.Contains(request.Text, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        return new(filtered.Skip(request.Offset).Take(request.Limit).ToArray(), filtered.Length, request.Offset, request.Limit,
            request.Offset + request.Limit < filtered.Length, snapshot.Complete, snapshot.Sources, snapshot.Diagnostics, snapshot.ConfigurationFingerprint);
    }

    public async Task<WorkItemResponse?> GetItemAsync(WorkItemRequest request, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(request.ItemId);
        var snapshot = await ReadAsync(new(request.ProjectRoot, request.SourceIds, request.ProjectConfiguration), ct);
        var matching = snapshot.Items.Where(item => item.ItemId == request.ItemId).ToArray();
        if (matching.Length == 0) return null;
        if (matching.Length > 1) throw new CatalogConflictException("Work item identity is ambiguous. Repair duplicate IDs before opening it.");
        var item = matching[0];
        var document = snapshot.Documents.Single(document => document.DocumentId == item.DocumentId && document.SourceId == item.SourceId && document.RelativePath == item.RelativePath);
        document = document with { Items = snapshot.Items.Where(candidate => candidate.DocumentId == document.DocumentId && candidate.SourceId == document.SourceId && candidate.RelativePath == document.RelativePath).ToArray() };
        var related = snapshot.Items.Where(other => other.ParentItemId == item.ItemId || item.ParentItemId == other.ItemId ||
            item.Relationships.Any(relation => relation.ResolvedItemId == other.ItemId) ||
            other.Relationships.Any(relation => relation.ResolvedItemId == item.ItemId)).Take(100).ToArray();
        return new(item, document, document.Content, related, snapshot.ConfigurationFingerprint);
    }

    public async Task<WorkCheckResponse> SetCheckedAsync(WorkCheckRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.ExpectedFileHash) || request.ExpectedFileHash.Length != 64)
            throw new ArgumentException("The indexed raw file SHA-256 is required.");
        var selected = await GetItemAsync(new(request.ProjectRoot, request.ItemId, request.SourceIds, request.ProjectConfiguration), ct)
            ?? throw new CatalogConflictException("Work item is unavailable. Refresh the project before editing.");
        if (!selected.Item.CanToggle || selected.Item.Checked is null || selected.Item.MarkerByteOffset is null)
            throw new CatalogConflictException("This item is not an unambiguous editable task in a current source.");
        var operational = maintenance.TryAcquireOperational(ct) ?? throw new InvalidOperationException("Maintenance is in progress.");
        await using var operation = operational;
        await using var sourceLease = await sourceGate.AcquireAsync(selected.Item.SourceId, operational.CancellationToken);
        var token = sourceLease.CancellationToken;
        var source = await sources.GetAsync(selected.Item.SourceId, token) ?? throw new CatalogConflictException("Source was removed.");
        EnsureProjectMembership(source, CanonicalProject(request.ProjectRoot));
        if (request.SourceIds is null && request.ProjectConfiguration is null)
        {
            var declared = await DefaultFolderSelectionAsync(CanonicalProject(request.ProjectRoot), token);
            if (declared is not null ? !declared.Any(candidate => candidate.SourceId == source.SourceId) : source.Scope != "local")
                throw new CatalogConflictException("Project membership changed; refresh the explicit selection for this project.");
        }
        if (await VisibilityReasonAsync(source, token) is { } unavailable) throw new CatalogConflictException(unavailable);
        var currentDocument = await store.GetWorkDocumentAsync(selected.Document.FileId, token);
        var item = currentDocument?.Items.SingleOrDefault(candidate => candidate.ItemId == request.ItemId);
        if (currentDocument is null || item is null || !item.CanToggle || item.MarkerByteOffset is null || currentDocument.FileHash != request.ExpectedFileHash)
            throw new CatalogConflictException("The task projection changed. Refresh before editing.");
        var (currentConfiguration, currentFingerprint) = await WorkConfiguration.ReadAsync(request.ProjectRoot, token);
        if (!currentConfiguration.Includes(currentDocument.RelativePath) ||
            (request.ExpectedWorkConfigurationFingerprint is not null && request.ExpectedWorkConfigurationFingerprint != currentFingerprint))
            throw new CatalogConflictException("Checklist file rules changed. Refresh the work view before editing.");
        var path = SafeSourcePath(source.CanonicalRootPath, currentDocument.RelativePath);
        if (!filePolicy.IsEligible(source.CanonicalRootPath, path, new FileInfo(path))) throw new CatalogConflictException("The task file is no longer eligible.");
        var gitFiles = await GitFileSnapshot.ReadAsync(source.CanonicalRootPath, token);
        if (gitFiles is not null && !gitFiles.Contains(path, StringComparer.OrdinalIgnoreCase)) throw new CatalogConflictException("The task file is excluded by repository ignore rules.");
        string newHash;
        await using (var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 4096, FileOptions.Asynchronous))
        {
            if (stream.Length > 16 * 1024 * 1024) throw new CatalogConflictException("Task source exceeds the supported edit bound.");
            var bytes = new byte[checked((int)stream.Length)];
            await stream.ReadExactlyAsync(bytes, token);
            var hash = RawHash(bytes);
            if (!string.Equals(hash, request.ExpectedFileHash, StringComparison.OrdinalIgnoreCase)) throw new CatalogConflictException("The Markdown file changed in another editor. Refresh and review the new contents.");
            var offset = item.MarkerByteOffset.Value;
            if (offset < 1 || offset + 1 >= bytes.Length || bytes[offset - 1] != '[' || bytes[offset + 1] != ']' || bytes[offset] is not ((byte)' ' or (byte)'x' or (byte)'X'))
                throw new CatalogConflictException("The indexed task marker no longer matches the file.");
            var replacement = request.Checked ? (byte)'x' : (byte)' ';
            token.ThrowIfCancellationRequested();
            bytes[offset] = replacement;
            stream.Position = offset;
            await stream.WriteAsync(new[] { replacement }, token);
            await stream.FlushAsync(token);
            stream.Flush(flushToDisk: true);
            newHash = RawHash(bytes);
        }
        // Persist the reconciliation obligation before returning; the index remains pending until a clean scan.
        await scheduler.RequestAsync(source.SourceId, ReconciliationCause.FileHint, token);
        return new(request.ItemId, request.Checked, newHash, true);
    }

    private async Task<IReadOnlyList<SourceRecord>?> DefaultFolderSelectionAsync(string root, CancellationToken ct)
    {
        var saved = await projects.ReadAsync(root, ct);
        if (saved.Content is null) return null;
        var config = ProjectConfigurationService.Parse(saved.Content);
        return config.SchemaVersion == 2 ? (await projects.ValidateAsync(config, ct, root)).Sources : null;
    }

    private async Task<Snapshot> ReadAsync(WorkScopeRequest request, CancellationToken ct)
    {
        if (options.Value.VectorStore.Provider.ToString() != "LanceDb")
            throw new InvalidOperationException("The work add-on currently requires LanceDB. Existing retrieval remains available with the configured provider.");
        var root = CanonicalProject(request.ProjectRoot);
        var (configuration, configurationFingerprint) = await WorkConfiguration.ReadAsync(root, ct);
        var catalog = await sources.ListAsync(ct);
        IReadOnlyList<SourceRecord> selected;
        if (request.ProjectConfiguration is not null)
        {
            if (request.SourceIds is not null) throw new ArgumentException("Choose either project configuration or explicit source IDs.");
            selected = (await projects.ValidateAsync(ProjectConfigurationService.Parse(request.ProjectConfiguration), ct, root)).Sources;
        }
        else if (request.SourceIds is not null)
        {
            if (request.SourceIds.Length > 1000 || request.SourceIds.Any(string.IsNullOrWhiteSpace) || request.SourceIds.Distinct(StringComparer.Ordinal).Count() != request.SourceIds.Length)
                throw new ArgumentException("Work source IDs must be distinct, nonblank and bounded to 1,000.");
            var byId = catalog.ToDictionary(source => source.SourceId, StringComparer.Ordinal);
            if (request.SourceIds.Any(id => !byId.ContainsKey(id))) throw new ArgumentException("A selected work source is unknown or removed. Rebind the selection explicitly.");
            selected = request.SourceIds.Select(id => byId[id]).ToArray();
        }
        else selected = await DefaultFolderSelectionAsync(root, ct) ?? catalog.Where(source => source.Scope == "local" && SamePath(source.OwningProjectRoot, root)).ToArray();
        foreach (var source in selected) EnsureProjectMembership(source, root);
        var states = new List<WorkSourceState>();
        var documents = new List<WorkDocument>();
        var diagnostics = new List<WorkDiagnostic>();
        await using var operational = maintenance.TryAcquireOperational(ct) ?? throw new InvalidOperationException("Maintenance is in progress.");
        foreach (var selection in selected.OrderBy(source => source.SourceId, StringComparer.Ordinal))
        {
            await using var lease = await sourceGate.AcquireAsync(selection.SourceId, operational.CancellationToken);
            var token = lease.CancellationToken;
            var source = await sources.GetAsync(selection.SourceId, token);
            var reason = source is null ? "Source was removed." : await VisibilityReasonAsync(source, token);
            if (source is not null && (source.MetadataRevision != selection.MetadataRevision || source.Scope != selection.Scope || !SamePath(source.OwningProjectRoot, selection.OwningProjectRoot))) reason = "Source membership changed; refresh the project selection.";
            var before = source is null ? null : await reconciliations.GetAsync(source.SourceId, token);
            IReadOnlyList<WorkDocument> parsed = [];
            if (source is not null && reason is null)
            {
                parsed = await store.GetWorkDocumentsAsync(source.SourceId, token);
                var markdownFiles = (await store.GetFilesForSourceAsync(source.SourceId, token)).Where(file => configuration.Includes(file.RelativePath)).ToArray();
                if (markdownFiles.Any(file => !parsed.Any(document => document.FileId == file.FileId && document.ParserVersion == SmartMarkdownParser.Version))) reason = "Smart Markdown backfill has not completed.";
                var after = await reconciliations.GetAsync(source.SourceId, token);
                if (before != after || await VisibilityReasonAsync(source, token) is not null) reason = "Source generation changed while reading; refresh after reconciliation.";
            }
            states.Add(new(selection.SourceId, source?.DisplayName ?? selection.DisplayName, source?.Status.ToString() ?? "Removed", reason is null,
                source?.LastSuccessfulIndexUtc, reason, before?.CompletedGeneration));
            if (reason is not null)
            {
                diagnostics.Add(new("source-unavailable", reason, selection.SourceId));
                continue;
            }
            foreach (var document in parsed)
            {
                if (!configuration.Includes(document.RelativePath)) continue;
                var kind = configuration.Classify(document);
                var collection = SmartMarkdownParser.IsCollectionKind(kind);
                var headingCandidates = document.Items.Where(item => item.ItemId != document.DocumentId && item.Checked is null).Select(item => item.ItemId).ToHashSet(StringComparer.Ordinal);
                var projectedItems = document.Items.Where(item => collection || !headingCandidates.Contains(item.ItemId)).Select(item => item with
                {
                    Kind = item.ItemId == document.DocumentId ? kind : item.Checked is null ? SmartMarkdownParser.EntryKind(kind) : item.Kind,
                    ParentItemId = !collection && item.ParentItemId is not null && headingCandidates.Contains(item.ParentItemId) ? document.DocumentId : item.ParentItemId,
                    DocumentKind = kind,
                    CanToggle = item.CanToggle && document.SupportedEncoding && document.Diagnostics.Count == 0
                }).ToArray();
                documents.Add(document with { Items = projectedItems });
                diagnostics.AddRange(document.Diagnostics);
            }
        }
        // A later source read must not certify an earlier source after its generation changes.
        for (var index = 0; index < states.Count; index++)
        {
            var state = states[index];
            if (!state.QueryVisible) continue;
            var source = await sources.GetAsync(state.SourceId, operational.CancellationToken);
            var current = await reconciliations.GetAsync(state.SourceId, operational.CancellationToken);
            var original = selected.Single(selection => selection.SourceId == state.SourceId);
            if (source is null || source.MetadataRevision != original.MetadataRevision || source.Scope != original.Scope || !SamePath(source.OwningProjectRoot, original.OwningProjectRoot) ||
                current?.CompletedGeneration != state.CompletedGeneration || await VisibilityReasonAsync(source, operational.CancellationToken) is not null)
            {
                const string reason = "Source generation or project membership changed while reading; refresh the project selection.";
                states[index] = state with { QueryVisible = false, Reason = reason };
                documents.RemoveAll(document => document.SourceId == state.SourceId);
                diagnostics.Add(new("source-generation-changed", reason, state.SourceId));
            }
        }
        var allItems = documents.SelectMany(document => document.Items).ToArray();
        var explicitGroups = allItems.Where(item => !string.IsNullOrWhiteSpace(item.ExplicitId)).GroupBy(item => item.ExplicitId!, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
        foreach (var group in explicitGroups.Values.Where(group => group.Length > 1))
            diagnostics.Add(new("duplicate-id", $"Explicit ID '{group[0].ExplicitId}' occurs more than once in the selected project."));
        var ambiguousDocuments = documents.Where(document => document.ExplicitId is not null && explicitGroups.TryGetValue(document.ExplicitId, out var group) && group.Length > 1)
            .Select(document => document.DocumentId).ToHashSet(StringComparer.Ordinal);
        var resolved = allItems.Select(item => item with
        {
            CanToggle = item.CanToggle && !ambiguousDocuments.Contains(item.DocumentId) && (item.ExplicitId is null || explicitGroups[item.ExplicitId].Length == 1),
            Relationships = item.Relationships.Select(relation => relation with
            {
                ResolvedItemId = explicitGroups.TryGetValue(relation.Target, out var targets) && targets.Length == 1 ? targets[0].ItemId : null
            }).ToArray()
        }).OrderBy(item => item.SourceId, StringComparer.Ordinal).ThenBy(item => item.RelativePath, StringComparer.Ordinal).ThenBy(item => item.StartLine).ThenBy(item => item.ItemId, StringComparer.Ordinal).ToArray();
        foreach (var item in resolved)
            foreach (var relation in item.Relationships.Where(relation => relation.ResolvedItemId is null && relation.Type != "evidence"))
                diagnostics.Add(new("unresolved-reference", $"{relation.Type} reference '{relation.Target}' is unresolved or ambiguous.", item.SourceId, item.RelativePath, item.StartLine));
        return new(root, configuration, documents, resolved, states, diagnostics, states.All(state => state.QueryVisible) && diagnostics.Count == 0, configurationFingerprint);
    }

    private async Task<string?> VisibilityReasonAsync(SourceRecord source, CancellationToken ct)
    {
        if (source.LifecycleState != SourceLifecycleState.Active || source.Status != SourceStatus.Ready) return $"Source is {source.Status}; work totals exclude it until indexing is ready.";
        if (!(await indexingStates.GetAsync(source.SourceId, ct)).QueryVisible) return "Source is paused or resuming.";
        if (!await profiles.IsQueryVisibleAsync(source.SourceId, ct)) return "Source is changing retrieval profiles.";
        var state = await reconciliations.GetAsync(source.SourceId, ct);
        if (state is null || state.State != ReconciliationState.Clean || state.DesiredGeneration != state.CompletedGeneration || state.CompletedGeneration < 1)
            return "Source has not completed its current reconciliation generation.";
        return null;
    }

    internal static string SafeSourcePath(string root, string relative)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        if (Path.IsPathRooted(relative)) throw new ArgumentException("Work source path must be relative.");
        var full = Path.GetFullPath(Path.Combine(root, relative));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Work path is outside its registered source.");
        var cursor = new DirectoryInfo(root);
        while (cursor is not null)
        {
            if (cursor.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new ArgumentException("Work paths cannot traverse symbolic links.");
            cursor = cursor.Parent;
        }
        var current = root;
        foreach (var segment in Path.GetRelativePath(root, full).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
        {
            current = Path.Combine(current, segment);
            if (File.GetAttributes(current).HasFlag(FileAttributes.ReparsePoint)) throw new ArgumentException("Work paths cannot traverse symbolic links.");
        }
        return full;
    }

    private static string CanonicalProject(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Path.IsPathFullyQualified(path) || !Directory.Exists(path)) throw new ArgumentException("Choose an existing absolute project root explicitly.");
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
    }
    private static bool SamePath(string? left, string? right) => left is null || right is null ? left == right : string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(left)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(right)), StringComparison.OrdinalIgnoreCase);
    private static void EnsureProjectMembership(SourceRecord source, string root)
    {
        if (source.Scope != "global" && (source.Scope != "local" || !SamePath(source.OwningProjectRoot, root))) throw new ArgumentException("Selected work source belongs to a different project or has no explicit project scope.");
    }
    private static string RawHash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    private static WorkGroup[] Group(IEnumerable<WorkItem> items, Func<WorkItem, string> key) => items.GroupBy(key, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => new WorkGroup(group.Key, group.Count(), group.Count(item => item.Checked == true), group.Count(item => item.Checked == false))).ToArray();
    private static bool IsDeclared(WorkItem item, params string[] values) => values.Any(value => string.Equals(item.Lifecycle, value, StringComparison.OrdinalIgnoreCase) || string.Equals(item.Kind, value, StringComparison.OrdinalIgnoreCase) || string.Equals(item.ListName, value, StringComparison.OrdinalIgnoreCase));
    private sealed record Snapshot(string ProjectRoot, WorkConfiguration Configuration, IReadOnlyList<WorkDocument> Documents,
        IReadOnlyList<WorkItem> Items, IReadOnlyList<WorkSourceState> Sources, IReadOnlyList<WorkDiagnostic> Diagnostics, bool Complete, string ConfigurationFingerprint);
}
