using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LocalRag.Domain;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Management;

namespace LocalRag.Application;

public sealed record ProjectFolderRequest(string ProjectRoot, string Content, string? ExpectedRevision, string? PreviewFingerprint = null);
public sealed record ProjectFolderAction(string Action, string Path, string? SourceId, string Name);
public sealed record ProjectFolderPreview(string ProjectRoot, string Fingerprint, IReadOnlyList<ProjectFolderAction> Actions);
public sealed record ProjectFolderApplied(ProjectConfigurationSnapshot Configuration, IReadOnlyList<ProjectFolderAction> Completed);
public sealed class ProjectFolderApplyException(string message, IReadOnlyList<ProjectFolderAction> completed, Exception inner)
    : Exception(message, inner)
{
    public IReadOnlyList<ProjectFolderAction> Completed { get; } = completed;
}

/// <summary>Explicit desired-folder application. Reads never create sources; mutations retain recoverable per-source boundaries.</summary>
public sealed class ProjectFolderService(ProjectConfigurationService projects, ISourceRegistry sources,
    SourceCatalogService catalog, SourceLifecycleService lifecycle, SourceIndexingStateStore states,
    HostMaintenanceCoordinator maintenance) : IDisposable
{
    private readonly SemaphoreSlim _applications = new(1, 1);
    public void Dispose() => _applications.Dispose();

    public async Task<ProjectFolderPreview> PreviewAsync(ProjectFolderRequest request, CancellationToken ct) => (await PlanAsync(request, ct)).Preview;

    public async Task<ProjectFolderApplied> ApplyAsync(ProjectFolderRequest request, CancellationToken ct)
    {
        await using var operation = maintenance.TryAcquireOperational(ct) ?? throw new InvalidOperationException("Maintenance is in progress.");
        await _applications.WaitAsync(operation.CancellationToken);
        try
        {
            var plan = await PlanAsync(request, operation.CancellationToken);
            if (request.PreviewFingerprint is null || request.PreviewFingerprint != plan.Preview.Fingerprint)
                throw new CatalogConflictException("The folder preview is stale or missing. Preview the current project and draft again.");
            var completed = new List<ProjectFolderAction>();
            try
            {
                foreach (var action in plan.Preview.Actions)
                {
                    if (action.Action == "Create")
                    {
                        var path = ProjectFolderPaths.Resolve(plan.Preview.ProjectRoot, action.Path);
                        var registered = await catalog.RegisterAsync(new(path, action.Name, "", "local", plan.Preview.ProjectRoot), operation.CancellationToken);
                        if (registered.AlreadyRegistered) throw new CatalogConflictException("The catalog changed during Apply. Preview again.");
                        completed.Add(action with { SourceId = registered.Source.SourceId });
                    }
                    else if (action.Action is "Pause" or "Resume")
                    {
                        await lifecycle.SetProjectPausedAsync(plan.Sources.Single(source => source.SourceId == action.SourceId), action.Action == "Pause", operation.CancellationToken);
                        completed.Add(action);
                    }
                }
                await EnsureAppliedAsync(request, operation.CancellationToken);
                // Save checks the on-disk revision again; interrupted application is retried from a new plan.
                var saved = await projects.SaveAsync(plan.Preview.ProjectRoot, request.Content, request.ExpectedRevision, operation.CancellationToken);
                completed.Add(new("Saved configuration", ".localrag.json", null, "Project configuration"));
                await EnsureAppliedAsync(request with { ExpectedRevision = saved.Revision }, operation.CancellationToken);
                return new(saved, completed);
            }
            catch (Exception error) when (error is ArgumentException or IOException or UnauthorizedAccessException or InvalidOperationException or CatalogConflictException or OperationCanceledException)
            {
                var detail = completed.Count == 0 ? "No action was confirmed complete; the attempted action may have begun." :
                    "Completed: " + string.Join(", ", completed.Select(action => $"{action.Action} {action.Path}")) + ".";
                throw new ProjectFolderApplyException($"Apply did not complete. {detail} Original files are preserved. Reload the project and preview again before retrying. {error.Message}", completed, error);
            }
        }
        finally { _applications.Release(); }
    }

    private async Task EnsureAppliedAsync(ProjectFolderRequest request, CancellationToken ct)
    {
        // Registration, metadata edits and manual lifecycle actions can interleave with per-source
        // application. A fresh plan detects newly owned or paused sources before claiming success.
        var current = await PlanAsync(request, ct);
        if (current.Preview.Actions.Any(action => action.Action != "Reuse"))
            throw new CatalogConflictException("Project membership or indexing state changed during Apply. Some actions may have completed; preview the current state again.");
    }

    private async Task<Plan> PlanAsync(ProjectFolderRequest request, CancellationToken ct)
    {
        if (request.Content is null || Encoding.UTF8.GetByteCount(request.Content) > 65536) throw new ArgumentException("Project configuration must be at most 64 KiB.");
        var config = ProjectConfigurationService.Parse(request.Content);
        if (config.SchemaVersion != 2) throw new ArgumentException("Folder application requires schemaVersion 2 and indexedFolders.");
        var root = ProjectFolderPaths.ProjectRoot(request.ProjectRoot);
        var previous = await projects.ReadAsync(root, ct);
        if (previous.Revision != request.ExpectedRevision) throw new CatalogConflictException("The project file changed. Read the project again before previewing.");
        if (previous.Content is not null) ProjectConfigurationService.Parse(previous.Content);
        if (!config.InstanceId.Equals(await projects.InstanceIdAsync(ct), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Catalog instance mismatch. Rebind this project explicitly.");
        var all = await sources.ListAsync(ct);
        foreach (var reference in config.KnowledgeBases)
            if (!all.Any(source => source.SourceId == reference.SourceId && source.Scope == "global" && source.LifecycleState == SourceLifecycleState.Active))
                throw new ArgumentException("Version 2 knowledgeBases must reference existing global sources only.");
        var actions = new List<ProjectFolderAction>();
        var desired = config.IndexedFolders!.Select(folder => (Folder: folder, Path: ProjectFolderPaths.Resolve(root, folder))).ToArray();
        var relevant = all.Where(source => (source.Scope == "local" && ProjectFolderPaths.Same(source.OwningProjectRoot, root)) ||
            desired.Any(folder => ProjectFolderPaths.Overlaps(source.CanonicalRootPath, folder.Path, Path.DirectorySeparatorChar)) ||
            config.KnowledgeBases.Any(reference => reference.SourceId == source.SourceId)).OrderBy(source => source.SourceId, StringComparer.Ordinal).ToArray();
        var stateKeys = new List<object>();
        foreach (var source in relevant)
        {
            var state = await states.GetAsync(source.SourceId, ct);
            stateKeys.Add(new { source.SourceId, source.CanonicalRootPath, source.Scope, source.OwningProjectRoot, source.MetadataRevision,
                source.LifecycleState, source.LifecycleEpoch, state.DesiredState, Paused = source.Status == SourceStatus.Paused, Failed = source.Status is SourceStatus.Failed or SourceStatus.Degraded });
        }
        foreach (var folder in desired)
        {
            var overlaps = all.Where(source => ProjectFolderPaths.Overlaps(source.CanonicalRootPath, folder.Path, Path.DirectorySeparatorChar)).ToArray();
            var existing = overlaps.SingleOrDefault(source => ProjectFolderPaths.Same(source.CanonicalRootPath, folder.Path));
            if (overlaps.Any(source => source != existing))
                throw new ArgumentException($"'{folder.Folder}' overlaps an existing source. Remove the broad or nested index through Knowledge bases first; source files are preserved.");
            if (existing is null)
                actions.Add(new("Create", folder.Folder, null, folder.Folder.Length <= 120 ? folder.Folder : folder.Folder[..120]));
            else
            {
                if (existing.Scope != "local" || !ProjectFolderPaths.Same(existing.OwningProjectRoot, root) || existing.LifecycleState != SourceLifecycleState.Active)
                    throw new ArgumentException($"'{folder.Folder}' belongs to another scope/project or is being removed. It will not be adopted.");
                var state = await states.GetAsync(existing.SourceId, ct);
                actions.Add(new(state.DesiredState == "Paused" || existing.Status is SourceStatus.Paused or SourceStatus.Failed or SourceStatus.Degraded ? "Resume" : "Reuse", folder.Folder, existing.SourceId, existing.DisplayName));
            }
        }
        foreach (var source in all.Where(source => source.Scope == "local" && ProjectFolderPaths.Same(source.OwningProjectRoot, root) && !desired.Any(folder => ProjectFolderPaths.Same(folder.Path, source.CanonicalRootPath))))
        {
            if (source.LifecycleState != SourceLifecycleState.Active) throw new CatalogConflictException("A project source is being removed. Wait and preview again.");
            var state = await states.GetAsync(source.SourceId, ct);
            if (state.State != "Paused" || source.Status != SourceStatus.Paused)
                actions.Add(new("Pause", source.CanonicalRootPath, source.SourceId, source.DisplayName));
        }
        var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { Root = root, request.Content, request.ExpectedRevision, stateKeys, actions }))));
        return new(new(root, fingerprint, actions), all);
    }

    private sealed record Plan(ProjectFolderPreview Preview, IReadOnlyList<SourceRecord> Sources);
}
