using System.Text.Json;
using LocalRag.Application;
using LocalRag.Configuration;
using LocalRag.Domain;
using LocalRag.Infrastructure.Diagnostics;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Management;
using LocalRag.Infrastructure.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class ProjectFolderTests
{
    [Theory]
    [InlineData("")][InlineData(".")][InlineData("..")][InlineData("../docs")][InlineData("docs/../src")]
    [InlineData("/docs")][InlineData("C:\\docs")][InlineData("docs//notes")][InlineData("docs/")]
    [InlineData("docs/*")][InlineData("docs ")][InlineData("docs.")][InlineData("CON")][InlineData("notes/COM1.md")]
    public void RejectsNonChildOrAmbiguousPaths(string path) => Assert.Throws<ArgumentException>(() => ProjectFolderPaths.Normalize([path]));

    [Fact]
    public void V2IsStrictAndNormalizesSeparatorsWithoutChangingV1()
    {
        var config = new ProjectConfiguration(2, new("Project", ""), Guid.NewGuid().ToString(), [], ["docs\\plans", ".swe"]);
        var text = JsonSerializer.Serialize(config, ProjectConfigurationService.Json);
        Assert.Collection(ProjectConfigurationService.Parse(text).IndexedFolders!, folder => Assert.Equal("docs/plans", folder), folder => Assert.Equal(".swe", folder));
        Assert.Throws<ArgumentException>(() => ProjectFolderPaths.Normalize(["docs", "DOCS/plans"]));
        Assert.Throws<ArgumentException>(() => ProjectFolderPaths.Normalize(["docs", "DOCS"]));
        Assert.Throws<ArgumentException>(() => ProjectConfigurationService.Parse(text.Replace("\"schemaVersion\": 2", "\"schemaVersion\": 1", StringComparison.Ordinal)));
        Assert.Throws<ArgumentException>(() => ProjectConfigurationService.Parse(text[..^1] + ",\"indexedFolders\":[]}"));
        Assert.Throws<ArgumentException>(() => ProjectConfigurationService.Parse(text[..^1] + ",\"secret\":true}"));
        Assert.Throws<ArgumentException>(() => ProjectFolderPaths.Normalize(Enumerable.Range(0, 65).Select(i => "folder" + i).ToArray()));
        Assert.Empty(ProjectFolderPaths.Normalize([]));
    }

    [Fact]
    public async Task ApplyTwoFoldersRepeatAndNarrowKeepsOneProjectAndOriginalFiles()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.Request("docs", ".swe");
        await Assert.ThrowsAsync<ArgumentException>(() => f.Projects.ValidateAsync(ProjectConfigurationService.Parse(request.Content), CancellationToken.None, f.Project));
        var preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        Assert.Equal(2, preview.Actions.Count(action => action.Action == "Create"));
        Assert.Empty(await f.Sources.ListAsync(CancellationToken.None));
        var applied = await f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None);
        var originalIds = (await f.Sources.ListAsync(CancellationToken.None)).Select(source => source.SourceId).Order().ToArray();
        Assert.Equal(2, originalIds.Length); Assert.Equal(2, f.Coordinator.Queued);
        Assert.All(await f.Sources.ListAsync(CancellationToken.None), source => Assert.Equal(f.Project, source.OwningProjectRoot));
        var selected = await f.Projects.ValidateAsync(ProjectConfigurationService.Parse(request.Content), CancellationToken.None, f.Project);
        Assert.Equal(originalIds, selected.Sources.Select(source => source.SourceId).Order().ToArray());
        await Assert.ThrowsAsync<ArgumentException>(() => f.Projects.ValidateAsync(ProjectConfigurationService.Parse(request.Content), CancellationToken.None));
        var repeated = request with { ExpectedRevision = applied.Configuration.Revision };
        var repeatPreview = await f.Service.PreviewAsync(repeated, CancellationToken.None);
        Assert.All(repeatPreview.Actions, action => Assert.Equal("Reuse", action.Action));
        await f.Service.ApplyAsync(repeated with { PreviewFingerprint = repeatPreview.Fingerprint }, CancellationToken.None);
        Assert.Equal(2, f.Coordinator.Queued); Assert.Equal(0, f.Coordinator.Resumed);
        var narrowed = await f.Request("docs");
        var narrowPreview = await f.Service.PreviewAsync(narrowed, CancellationToken.None);
        Assert.Single(narrowPreview.Actions, action => action.Action == "Pause");
        await f.Service.ApplyAsync(narrowed with { PreviewFingerprint = narrowPreview.Fingerprint }, CancellationToken.None);
        var paused = Assert.Single(await f.Sources.ListAsync(CancellationToken.None), source => source.Status == SourceStatus.Paused);
        Assert.Equal(Path.Combine(f.Project, ".swe"), paused.CanonicalRootPath);
        Assert.Equal("keep", await File.ReadAllTextAsync(Path.Combine(paused.CanonicalRootPath, "keep.md")));
        Assert.Equal(originalIds, (await f.Sources.ListAsync(CancellationToken.None)).Select(source => source.SourceId).Order().ToArray());
        var empty = await f.Request(); var emptyPreview = await f.Service.PreviewAsync(empty, CancellationToken.None);
        await f.Service.ApplyAsync(empty with { PreviewFingerprint = emptyPreview.Fingerprint }, CancellationToken.None);
        Assert.Empty((await f.Projects.ValidateAsync(ProjectConfigurationService.Parse(empty.Content), CancellationToken.None, f.Project)).Sources);
        var restore = await f.Request("docs"); var restorePreview = await f.Service.PreviewAsync(restore, CancellationToken.None);
        Assert.Equal("Resume", Assert.Single(restorePreview.Actions).Action);
        await f.Service.ApplyAsync(restore with { PreviewFingerprint = restorePreview.Fingerprint }, CancellationToken.None);
        Assert.Equal(1, f.Coordinator.Resumed);
    }

    [Fact]
    public async Task InvalidPreviewAndForeignOwnershipNeverMutateCatalog()
    {
        await using var f = await Fixture.CreateAsync();
        var foreign = (await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, "docs"), "Foreign", "", "global", null), CancellationToken.None)).Source;
        var foreignRequest = await f.Request("docs");
        await Assert.ThrowsAsync<ArgumentException>(() => f.Service.PreviewAsync(foreignRequest, CancellationToken.None));
        var missing = await f.Request("missing");
        await Assert.ThrowsAsync<ArgumentException>(() => f.Service.PreviewAsync(missing, CancellationToken.None));
        var empty = await f.Request(); var preview = await f.Service.PreviewAsync(empty, CancellationToken.None);
        Assert.Empty(preview.Actions);
        await f.Service.ApplyAsync(empty with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None);
        Assert.Equal(foreign, await f.Sources.GetAsync(foreign.SourceId, CancellationToken.None));
    }

    [Fact]
    public async Task BroadRootRemainsAnExplicitOverlapConflictEvenWhenPaused()
    {
        await using var f = await Fixture.CreateAsync();
        var broad = (await f.Catalog.RegisterAsync(new(f.Project, "Broad", "", "local", f.Project), CancellationToken.None)).Source;
        await f.Lifecycle.SetPausedAsync(broad.SourceId, true, CancellationToken.None);
        var request = await f.Request("docs");
        var error = await Assert.ThrowsAsync<ArgumentException>(() => f.Service.PreviewAsync(request, CancellationToken.None));
        Assert.Contains("overlaps", error.Message, StringComparison.Ordinal);
        Assert.Single(await f.Sources.ListAsync(CancellationToken.None));
    }

    [Fact]
    public async Task StaleFileAndCatalogPreviewsFailBeforeApplying()
    {
        await using var f = await Fixture.CreateAsync();
        var request = await f.Request("docs"); var preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(f.Project, ".localrag.json"), request.Content);
        await Assert.ThrowsAsync<CatalogConflictException>(() => f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None));
        Assert.Empty(await f.Sources.ListAsync(CancellationToken.None));
        request = await f.Request("docs"); preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, "docs"), "New registration", "", "local", f.Project), CancellationToken.None);
        await Assert.ThrowsAsync<CatalogConflictException>(() => f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None));
        Assert.Equal(1, f.Coordinator.Queued);
    }

    [Fact]
    public async Task ReassignmentWhileWaitingForSourceGateCannotPauseForeignSource()
    {
        await using var f = await Fixture.CreateAsync();
        var source = (await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, "docs"), "Docs", "", "local", f.Project), CancellationToken.None)).Source;
        await using (var held = await f.Gate.AcquireAsync(source.SourceId, CancellationToken.None))
        {
            var pausing = f.Lifecycle.SetProjectPausedAsync(source, true, CancellationToken.None);
            Assert.False(pausing.IsCompleted);
            await f.Sources.UpdateMetadataAsync(source.SourceId, "Moved", "", "global", null, source.MetadataRevision, CancellationToken.None);
            await held.DisposeAsync();
            await Assert.ThrowsAsync<CatalogConflictException>(() => pausing);
        }
        Assert.Equal("Running", (await f.States.GetAsync(source.SourceId, CancellationToken.None)).State);
        Assert.Equal("global", (await f.Sources.GetAsync(source.SourceId, CancellationToken.None))!.Scope);
    }

    [Fact]
    public async Task PartialQueueFailureIsReportedAndFreshPreviewRetriesWithoutDuplicateSources()
    {
        await using var f = await Fixture.CreateAsync();
        f.Coordinator.FailOnInitial = 2;
        var request = await f.Request("docs", ".swe"); var preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        var failure = await Assert.ThrowsAsync<ProjectFolderApplyException>(() => f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None));
        Assert.Single(failure.Completed); Assert.Null((await f.Projects.ReadAsync(f.Project, CancellationToken.None)).Content);
        Assert.Equal(2, (await f.Sources.ListAsync(CancellationToken.None)).Count);
        var retry = await f.Service.PreviewAsync(request, CancellationToken.None);
        Assert.Contains(retry.Actions, action => action.Action == "Resume");
        await f.Service.ApplyAsync(request with { PreviewFingerprint = retry.Fingerprint }, CancellationToken.None);
        Assert.Equal(2, (await f.Sources.ListAsync(CancellationToken.None)).Count); Assert.Equal(1, f.Coordinator.Resumed);
    }

    [Fact]
    public async Task GlobalReferencesAreExplicitAndFolderResolutionIsRootSpecific()
    {
        await using var f = await Fixture.CreateAsync();
        var globalPath = Path.Combine(f.Root, "global"); Directory.CreateDirectory(globalPath);
        var global = (await f.Catalog.RegisterAsync(new(globalPath, "References", "", "global", null), CancellationToken.None)).Source;
        var request = await f.Request("docs"); var parsed = ProjectConfigurationService.Parse(request.Content) with { KnowledgeBases = [new(global.SourceId)] };
        request = request with { Content = JsonSerializer.Serialize(parsed, ProjectConfigurationService.Json) };
        var preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        await f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None);
        var selected = await f.Projects.ValidateAsync(parsed, CancellationToken.None, f.Project);
        Assert.Equal(2, selected.Sources.Count);
        var second = Path.Combine(f.Root, "other"); Directory.CreateDirectory(Path.Combine(second, "docs"));
        await Assert.ThrowsAsync<ArgumentException>(() => f.Projects.ValidateAsync(parsed, CancellationToken.None, second));
        Assert.Equal(global, await f.Sources.GetAsync(global.SourceId, CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task InterveningMembershipOrPauseCannotReturnSuccessfulApply(bool addSource)
    {
        await using var f = await Fixture.CreateAsync();
        var docs = (await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, "docs"), "Docs", "", "local", f.Project), CancellationToken.None)).Source;
        await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, ".swe"), "Old", "", "local", f.Project), CancellationToken.None);
        var foreign = (await f.Catalog.RegisterAsync(new(Path.Combine(f.Project, "assets"), "Other project", "", "local", f.Root), CancellationToken.None)).Source;
        Directory.CreateDirectory(Path.Combine(f.Project, "new"));
        var request = await f.Request("docs", "new"); var preview = await f.Service.PreviewAsync(request, CancellationToken.None);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Coordinator.OnInitial = async () => { entered.SetResult(); await release.Task; };
        try
        {
            var applying = f.Service.ApplyAsync(request with { PreviewFingerprint = preview.Fingerprint }, CancellationToken.None);
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            if (addSource)
                await f.Catalog.UpdateAsync(foreign.SourceId, new("Now project-owned", "", "local", f.Project, foreign.MetadataRevision), CancellationToken.None);
            else await f.Lifecycle.SetPausedAsync(docs.SourceId, true, CancellationToken.None);
            release.SetResult();
            var error = await Assert.ThrowsAsync<ProjectFolderApplyException>(() => applying);
            Assert.Contains(error.Completed, action => action.Action == "Create");
            Assert.Null((await f.Projects.ReadAsync(f.Project, CancellationToken.None)).Content);
        }
        finally { release.TrySetResult(); }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public string Root { get; } = ManagerHostIntegrationTests.NewRoot();
        public string Project => Path.Combine(Root, "project");
        public SqliteSourceRegistry Sources { get; private set; } = null!;
        public SourceIndexingStateStore States { get; private set; } = null!;
        public SourceOperationGate Gate { get; } = new();
        public Coordinator Coordinator { get; } = new();
        public SourceCatalogService Catalog { get; private set; } = null!;
        public ProjectConfigurationService Projects { get; private set; } = null!;
        public SourceLifecycleService Lifecycle { get; private set; } = null!;
        public ProjectFolderService Service { get; private set; } = null!;
        private SourceWatcherRegistry _watchers = null!;
        public static async Task<Fixture> CreateAsync()
        {
            var f = new Fixture();
            foreach (var folder in new[] { "docs", ".swe", "assets" }) { Directory.CreateDirectory(Path.Combine(f.Project, folder)); await File.WriteAllTextAsync(Path.Combine(f.Project, folder, "keep.md"), "keep"); }
            var options = Options.Create(new LocalRagOptions { DataDirectory = Path.Combine(f.Root, "data") });
            var database = new SqliteDatabase(options); f.Sources = new(database, options); await f.Sources.InitializeAsync(CancellationToken.None);
            f.States = new(database); var maintenance = new HostMaintenanceCoordinator();
            var reconciliations = new SqliteReconciliationStore(database); await reconciliations.InitializeAsync(CancellationToken.None);
            var scheduler = new ReconciliationScheduler(reconciliations, new(), new OperationalMetrics(), indexingStates: f.States);
            f._watchers = new(scheduler, options, NullLogger<SourceWatcherRegistry>.Instance);
            f.Catalog = new(f.Sources, f.Coordinator, f.Gate); f.Projects = new(database, f.Sources, new Search());
            f.Lifecycle = new(f.Sources, f.States, f.Gate, f._watchers, f.Coordinator, maintenance);
            f.Service = new(f.Projects, f.Sources, f.Catalog, f.Lifecycle, f.States, maintenance); return f;
        }
        public async Task<ProjectFolderRequest> Request(params string[] folders) => new(Project,
            JsonSerializer.Serialize(new ProjectConfiguration(2, new("Project", ""), await Projects.InstanceIdAsync(CancellationToken.None), [], folders), ProjectConfigurationService.Json),
            (await Projects.ReadAsync(Project, CancellationToken.None)).Revision);
        public ValueTask DisposeAsync() { _watchers.Dispose(); Catalog.Dispose(); Service.Dispose(); ManagerHostIntegrationTests.RecordManifest(Root); return ValueTask.CompletedTask; }
    }
    private sealed class Coordinator : IIndexCoordinator
    {
        public int Queued { get; private set; }
        public int Resumed { get; private set; }
        public int FailOnInitial { get; set; }
        public Func<Task>? OnInitial { get; set; }
        public async Task QueueInitialIndexAsync(string sourceId, CancellationToken cancellationToken) { Queued++; if (Queued == FailOnInitial) throw new IOException("Synthetic queue failure"); if (OnInitial is not null) await OnInitial(); }
        public Task ReindexAsync(string sourceId, CancellationToken cancellationToken) { Resumed++; return Task.CompletedTask; }
        public Task RemoveSourceAsync(string sourceId, CancellationToken cancellationToken) => Task.CompletedTask;
    }
    private sealed class Search : IRagSearchService
    {
        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) => Task.FromResult(new SearchResponse(request.Query, [], 0, 0, false));
        public Task<ChunkRecord?> GetChunkAsync(string chunkId, CancellationToken cancellationToken) => Task.FromResult<ChunkRecord?>(null);
    }
}
