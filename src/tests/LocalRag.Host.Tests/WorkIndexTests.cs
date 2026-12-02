using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using LocalRag.Application;
using LocalRag.Configuration;
using LocalRag.Domain;
using LocalRag.Infrastructure.Diagnostics;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Management;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class WorkIndexTests
{
    [Fact]
    public async Task GitSnapshotHonorsNestedNegationTrackedFilesAndNestedSourceRoots()
    {
        var root = Scratch();
        await GitAsync(root, "init");
        Directory.CreateDirectory(Path.Combine(root, "docs", "drafts"));
        await File.WriteAllTextAsync(Path.Combine(root, ".gitignore"), "*.tmp\ndocs/drafts/*\n!docs/drafts/keep.md\n");
        await File.WriteAllTextAsync(Path.Combine(root, "tracked.tmp"), "tracked");
        await GitAsync(root, "add", "-f", "tracked.tmp");
        await File.WriteAllTextAsync(Path.Combine(root, "hidden.tmp"), "ignored");
        await File.WriteAllTextAsync(Path.Combine(root, "docs", "drafts", "keep.md"), "keep");
        await File.WriteAllTextAsync(Path.Combine(root, "docs", "drafts", "hidden.md"), "ignored");
        await File.WriteAllTextAsync(Path.Combine(root, "docs", ".gitignore"), "local.md\n");
        await File.WriteAllTextAsync(Path.Combine(root, "docs", "local.md"), "ignored nested");
        var snapshot = Assert.IsAssignableFrom<IReadOnlyList<string>>(await GitFileSnapshot.ReadAsync(root, CancellationToken.None));
        Assert.Contains(Path.Combine(root, "tracked.tmp"), snapshot);
        Assert.Contains(Path.Combine(root, "docs", "drafts", "keep.md"), snapshot);
        Assert.DoesNotContain(Path.Combine(root, "hidden.tmp"), snapshot);
        Assert.DoesNotContain(Path.Combine(root, "docs", "local.md"), snapshot);
        Assert.DoesNotContain(Path.Combine(root, "docs", "drafts", "hidden.md"), snapshot);
        var nested = (await GitFileSnapshot.ReadAsync(Path.Combine(root, "docs"), CancellationToken.None))!;
        Assert.All(nested, path => Assert.StartsWith(Path.Combine(root, "docs") + Path.DirectorySeparatorChar, path, StringComparison.OrdinalIgnoreCase));
        await File.WriteAllTextAsync(Path.Combine(root, "docs", ".gitignore"), "");
        Assert.Contains(Path.Combine(root, "docs", "local.md"), (await GitFileSnapshot.ReadAsync(root, CancellationToken.None))!);
    }

    [Fact]
    public async Task BackfillsUnchangedMarkdownWithoutEmbeddingAndPersistsThroughRestartAndCascadeDeletion()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "FEATURE.md");
        await File.WriteAllTextAsync(path, "# Same content\n- [ ] Backfill this task\n");
        await fixture.IndexAsync(path);
        var calls = fixture.Embeddings.Calls;
        var file = (await fixture.Store.GetFileAsync(fixture.Source.SourceId, "FEATURE.md", CancellationToken.None))!;
        await using (var connection = await fixture.Database.OpenAsync(CancellationToken.None))
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "DELETE FROM WorkDocuments;";
            await command.ExecuteNonQueryAsync();
        }
        await fixture.IndexAsync(path);
        Assert.Equal(calls, fixture.Embeddings.Calls);
        var restarted = new SqliteIndexStateStore(fixture.Database, fixture.Options);
        await restarted.InitializeAsync(CancellationToken.None);
        var document = await restarted.GetWorkDocumentAsync(file.FileId, CancellationToken.None);
        Assert.NotNull(document);
        Assert.Equal(SmartMarkdownParser.Version, document.ParserVersion);
        Assert.Single(document.Items, item => item.Checked is not null);
        await fixture.Store.DeleteFileAsync(fixture.Source.SourceId, "FEATURE.md", CancellationToken.None);
        Assert.Empty(await restarted.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None));
        var emptyPath = Path.Combine(fixture.Source.CanonicalRootPath, "BRIEF.md");
        await File.WriteAllBytesAsync(emptyPath, []);
        await fixture.IndexAsync(emptyPath);
        var emptyFile = (await fixture.Store.GetFileAsync(fixture.Source.SourceId, "BRIEF.md", CancellationToken.None))!;
        Assert.Empty(await fixture.Store.GetChunksForFileAsync(emptyFile.FileId, CancellationToken.None));
        Assert.NotNull(await fixture.Store.GetWorkDocumentAsync(emptyFile.FileId, CancellationToken.None));
        Assert.Contains(await fixture.Store.GetFilesForSourceAsync(fixture.Source.SourceId, CancellationToken.None), row => row.RelativePath == "BRIEF.md");
        await fixture.Sources.RemoveAsync(fixture.Source.SourceId, CancellationToken.None);
        Assert.Empty(await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None));
    }

    [Fact]
    public async Task ExactScopeFiltersPaginationAndCurrentGenerationsNeverBroaden()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "BRIEF.md");
        await File.WriteAllTextAsync(path, "---\nid: BRIEF-001\nstatus: review\napproved: false\n---\n# Launch art\n## Delivery\n- [ ] Paint cover\n- [x] Export sketch\n");
        await fixture.IndexAsync(path); await fixture.CleanAsync();
        var overview = await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        Assert.True(overview.Complete); Assert.Equal(2, overview.Totals.Tasks); Assert.Equal(1, overview.Totals.Checked);
        var uncheckedItems = await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked", Limit: 1), CancellationToken.None);
        Assert.Equal("Paint cover", Assert.Single(uncheckedItems.Items).Title);
        var first = await fixture.Work.ListItemsAsync(new(fixture.Project, Limit: 1), CancellationToken.None);
        var second = await fixture.Work.ListItemsAsync(new(fixture.Project, Offset: 1, Limit: 1), CancellationToken.None);
        Assert.True(first.HasMore); Assert.NotEqual(first.Items[0].ItemId, second.Items[0].ItemId);
        Assert.Equal(0, (await fixture.Work.GetOverviewAsync(new(fixture.Project, []), CancellationToken.None)).Totals.Items);
        var otherProject = Path.Combine(fixture.Root, "other-project"); Directory.CreateDirectory(otherProject);
        Assert.Equal(0, (await fixture.Work.GetOverviewAsync(new(otherProject), CancellationToken.None)).Totals.Items);
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Work.GetOverviewAsync(new(otherProject, [fixture.Source.SourceId]), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Work.GetOverviewAsync(new(fixture.Project, ["missing"]), CancellationToken.None));
        await fixture.Reconciliations.RequestAsync(new(fixture.Source.SourceId, ReconciliationCause.FileHint), CancellationToken.None);
        var stale = await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        Assert.False(stale.Complete); Assert.Empty(stale.ByKind); Assert.False(Assert.Single(stale.Sources).QueryVisible);
        Assert.Null(await fixture.Work.GetItemAsync(new(fixture.Project, uncheckedItems.Items[0].ItemId), CancellationToken.None));
    }

    [Fact]
    public async Task ProjectConventionsApplyImmediatelyAndInvalidConfigurationNeverFallsBack()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "STORY-01.md");
        await File.WriteAllTextAsync(path, "# Design story\n- [ ] Illustrate\n"); await fixture.IndexAsync(path); await fixture.CleanAsync();
        var config = Path.Combine(fixture.Project, ".localrag-work.json");
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"workspaceType\":\"creative\",\"filenameKinds\":{\"STORY-*.md\":\"story\"}}");
        var overview = await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        Assert.Equal("creative", overview.WorkspaceType); Assert.Contains(overview.ByKind, group => group.Name == "story");
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"filenameKinds\":{\"STORY-*.md\":\"deliverable\"}}");
        Assert.Contains((await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None)).ByKind, group => group.Name == "deliverable");
        await File.WriteAllTextAsync(config, "{bad");
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None));
    }

    [Fact]
    public async Task CheckboxEditPreservesEveryOtherByteAndRejectsConcurrentEdits()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "CHECKLIST.md");
        var original = new byte[] { 0xef, 0xbb, 0xbf }.Concat(Encoding.UTF8.GetBytes("# Café 日本語\r\n- [ ] Open studio <!-- work:id=TASK-01 -->\r\nUnrelated footer\r\n")).ToArray();
        await File.WriteAllBytesAsync(path, original); await fixture.IndexAsync(path); await fixture.CleanAsync();
        var task = Assert.Single((await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked"), CancellationToken.None)).Items);
        var result = await fixture.Work.SetCheckedAsync(new(fixture.Project, task.ItemId, task.FileHash, true), CancellationToken.None);
        Assert.True(result.PendingRefresh);
        var changed = await File.ReadAllBytesAsync(path);
        var differences = original.Select((value, index) => (value, index)).Where(pair => pair.value != changed[pair.index]).ToArray();
        Assert.Single(differences); Assert.Equal(task.MarkerByteOffset, differences[0].index); Assert.Equal((byte)'x', changed[differences[0].index]);
        await fixture.IndexAsync(path); await fixture.CleanAsync();
        var updated = Assert.Single((await fixture.Work.ListItemsAsync(new(fixture.Project, State: "checked"), CancellationToken.None)).Items);
        Assert.Equal(task.ItemId, updated.ItemId);
        await File.AppendAllTextAsync(path, "New external edit\r\n");
        var external = await File.ReadAllBytesAsync(path);
        await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.Work.SetCheckedAsync(new(fixture.Project, updated.ItemId, updated.FileHash, false), CancellationToken.None));
        Assert.Equal(external, await File.ReadAllBytesAsync(path));
        Assert.Throws<ArgumentException>(() => WorkService.SafeSourcePath(fixture.Source.CanonicalRootPath, "../outside.md"));
    }

    [Fact]
    public async Task ChecklistSelectionFiltersEveryWorkViewWithoutReembeddingAndGuardsStaleMutations()
    {
        await using var fixture = await Fixture.CreateAsync();
        foreach (var name in new[] { "TASKS.md", "NOTES.md", "FEATURE.md" })
        {
            var path = Path.Combine(fixture.Source.CanonicalRootPath, name);
            await File.WriteAllTextAsync(path, $"# {name}\n- [ ] Work in {name}\n"); await fixture.IndexAsync(path);
        }
        await fixture.CleanAsync();
        var original = await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked"), CancellationToken.None);
        Assert.Equal(3, original.Total);
        var task = Assert.Single(original.Items, item => item.RelativePath == "TASKS.md");
        var excluded = Assert.Single(original.Items, item => item.RelativePath == "NOTES.md");
        var calls = fixture.Embeddings.Calls;
        var config = Path.Combine(fixture.Project, ".localrag-work.json");
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"checklistInclude\":[\"*.md\"],\"checklistExclude\":[\"NOTES.md\"],\"useDefaultFilenameKinds\":false}");
        var overview = await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        var items = await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked"), CancellationToken.None);
        Assert.Equal(2, overview.Totals.Tasks); Assert.Equal(2, items.Total); Assert.Equal(overview.WorkConfigurationFingerprint, items.WorkConfigurationFingerprint);
        Assert.NotEqual(original.WorkConfigurationFingerprint, items.WorkConfigurationFingerprint);
        Assert.DoesNotContain(overview.ByKind, group => group.Name == "feature");
        Assert.Null(await fixture.Work.GetItemAsync(new(fixture.Project, excluded.ItemId), CancellationToken.None));
        await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.Work.SetCheckedAsync(new(fixture.Project, excluded.ItemId, excluded.FileHash, true), CancellationToken.None));
        await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.Work.SetCheckedAsync(new(fixture.Project, task.ItemId, task.FileHash, true, ExpectedWorkConfigurationFingerprint: original.WorkConfigurationFingerprint), CancellationToken.None));
        var detail = await fixture.Work.GetItemAsync(new(fixture.Project, task.ItemId), CancellationToken.None);
        Assert.Equal(overview.WorkConfigurationFingerprint, detail!.WorkConfigurationFingerprint);
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"checklistInclude\":[]}");
        Assert.Empty((await fixture.Work.ListItemsAsync(new(fixture.Project), CancellationToken.None)).Items);
        Assert.Equal(0, (await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None)).Totals.Documents);
        Assert.Equal(calls, fixture.Embeddings.Calls);
        Assert.Equal(3, (await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task QueryTimeCollectionConventionsShapeCanonicalHeadingsAndReparentSingularTasks()
    {
        await using var fixture = await Fixture.CreateAsync();
        var roadmap = Path.Combine(fixture.Source.CanonicalRootPath, "ROADMAP.md");
        var features = Path.Combine(fixture.Source.CanonicalRootPath, "FEATURES.md");
        await File.WriteAllTextAsync(roadmap, "# Roadmap\n## FEATURE-001 First outcome\n- [ ] Build outcome\n");
        await File.WriteAllTextAsync(features, "# Features\n## FEATURE-002 Second outcome\n- [ ] Illustrate outcome\n");
        await fixture.IndexAsync(roadmap); await fixture.IndexAsync(features); await fixture.CleanAsync();
        var config = Path.Combine(fixture.Project, ".localrag-work.json");
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"filenameKinds\":{\"ROADMAP.md\":\"features\",\"FEATURES.md\":\"briefs\"}}");
        var items = (await fixture.Work.ListItemsAsync(new(fixture.Project), CancellationToken.None)).Items;
        Assert.Equal("feature", Assert.Single(items, item => item.ExplicitId == "FEATURE-001").Kind);
        Assert.Equal("brief", Assert.Single(items, item => item.ExplicitId == "FEATURE-002").Kind);
        await File.WriteAllTextAsync(config, "{\"schemaVersion\":1,\"filenameKinds\":{\"ROADMAP.md\":\"document\",\"FEATURES.md\":\"briefs\"}}");
        items = (await fixture.Work.ListItemsAsync(new(fixture.Project), CancellationToken.None)).Items;
        Assert.DoesNotContain(items, item => item.ExplicitId == "FEATURE-001");
        var task = Assert.Single(items, item => item.Title == "Build outcome");
        Assert.Equal(task.DocumentId, task.ParentItemId);
    }

    [Fact]
    public async Task UnsupportedWorkEncodingPreservesLegacyRetrievalFromTheSameByteSnapshot()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "FEATURE.md");
        const string text = "# Existing UTF16 reference\r\n- [ ] Retrieval must survive\r\n";
        await File.WriteAllBytesAsync(path, Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes(text)).ToArray());
        await fixture.IndexAsync(path);
        var file = (await fixture.Store.GetFileAsync(fixture.Source.SourceId, "FEATURE.md", CancellationToken.None))!;
        var chunks = await fixture.Store.GetChunksForFileAsync(file.FileId, CancellationToken.None);
        Assert.NotEmpty(chunks); Assert.Contains(chunks, chunk => chunk.Content.Contains("Retrieval must survive", StringComparison.Ordinal));
        var work = (await fixture.Store.GetWorkDocumentAsync(file.FileId, CancellationToken.None))!;
        Assert.False(work.SupportedEncoding); Assert.Empty(work.Items);
        Assert.Contains(work.Diagnostics, diagnostic => diagnostic.Code == "unsupported-encoding");
        var calls = fixture.Embeddings.Calls;
        await using (var connection = await fixture.Database.OpenAsync(CancellationToken.None))
        await using (var command = connection.CreateCommand()) { command.CommandText = "DELETE FROM WorkDocuments;"; await command.ExecuteNonQueryAsync(); }
        await fixture.IndexAsync(path);
        Assert.Equal(calls, fixture.Embeddings.Calls);
        Assert.Equal(chunks, await fixture.Store.GetChunksForFileAsync(file.FileId, CancellationToken.None));
    }

    [Fact]
    public async Task MultipleLocalSourcesGlobalOptInAndPerProjectClassificationRemainExplicit()
    {
        await using var fixture = await Fixture.CreateAsync();
        var second = await fixture.AddSourceAsync("second-local", "local", fixture.Project);
        var global = await fixture.AddSourceAsync("global", "global", null);
        foreach (var source in new[] { fixture.Source, second, global })
        {
            var path = Path.Combine(source.CanonicalRootPath, "REFERENCE.md");
            await File.WriteAllTextAsync(path, "# Reference\n- [ ] Follow up\n");
            await fixture.IndexForAsync(source, path); await fixture.CleanAsync(source);
        }
        var local = await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        Assert.Equal(2, local.Sources.Count); Assert.Equal(2, local.Totals.Tasks);
        var explicitGlobal = await fixture.Work.GetOverviewAsync(new(fixture.Project, [fixture.Source.SourceId, second.SourceId, global.SourceId]), CancellationToken.None);
        Assert.Equal(3, explicitGlobal.Totals.Tasks);
        var another = Path.Combine(fixture.Root, "another-project"); Directory.CreateDirectory(another);
        await File.WriteAllTextAsync(Path.Combine(fixture.Project, ".localrag-work.json"), "{\"schemaVersion\":1,\"filenameKinds\":{\"REFERENCE.md\":\"creative-reference\"}}");
        await File.WriteAllTextAsync(Path.Combine(another, ".localrag-work.json"), "{\"schemaVersion\":1,\"filenameKinds\":{\"REFERENCE.md\":\"operations-reference\"}}");
        Assert.Contains((await fixture.Work.GetOverviewAsync(new(fixture.Project, [global.SourceId]), CancellationToken.None)).ByKind, group => group.Name == "creative-reference");
        Assert.Contains((await fixture.Work.GetOverviewAsync(new(another, [global.SourceId]), CancellationToken.None)).ByKind, group => group.Name == "operations-reference");
        var instance = await fixture.Projects.InstanceIdAsync(CancellationToken.None);
        var empty = System.Text.Json.JsonSerializer.Serialize(new ProjectConfiguration(1, new("Empty", "Explicit empty"), instance, []), ProjectConfigurationService.Json);
        Assert.Equal(0, (await fixture.Work.GetOverviewAsync(new(fixture.Project, ProjectConfiguration: empty), CancellationToken.None)).Totals.Items);
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Work.GetOverviewAsync(new(fixture.Project, ProjectConfiguration: "{broken"), CancellationToken.None));
        var foreign = System.Text.Json.JsonSerializer.Serialize(new ProjectConfiguration(1, new("Foreign", "Explicit foreign"), instance, [new(fixture.Source.SourceId)]), ProjectConfigurationService.Json);
        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Work.GetOverviewAsync(new(another, ProjectConfiguration: foreign), CancellationToken.None));
    }

    [Fact]
    public async Task MetadataOwnershipChangeDuringFinalReadCannotLeakOldProjectScope()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "TASKS.md");
        await File.WriteAllTextAsync(path, "# Tasks\n- [ ] Private project task\n"); await fixture.IndexAsync(path); await fixture.CleanAsync();
        var foreign = Path.Combine(fixture.Root, "new-owner"); Directory.CreateDirectory(foreign);
        using var catalog = new SourceCatalogService(fixture.Sources, new NoCoordinator(), fixture.Gate);
        var reads = 0;
        var registry = new ReadHookRegistry(fixture.Sources, async sourceId =>
        {
            if (sourceId == fixture.Source.SourceId && ++reads == 2)
                await catalog.UpdateAsync(sourceId, new("Moved source", "", "local", foreign, 0), CancellationToken.None);
        });
        var result = await fixture.WithRegistry(registry).GetOverviewAsync(new(fixture.Project), CancellationToken.None);
        Assert.False(result.Complete); Assert.Equal(0, result.Totals.Items); Assert.False(Assert.Single(result.Sources).QueryVisible);
        Assert.Equal(0, (await fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None)).Totals.Items);
        Assert.Equal(1, (await fixture.Work.GetOverviewAsync(new(foreign), CancellationToken.None)).Totals.Tasks);
    }

    [Fact]
    public async Task CrossFileDuplicateIdsNonTaskEditsAndSymbolicLinkTraversalAreRejected()
    {
        await using var fixture = await Fixture.CreateAsync();
        foreach (var name in new[] { "FIRST.md", "SECOND.md" })
        {
            var path = Path.Combine(fixture.Source.CanonicalRootPath, name);
            await File.WriteAllTextAsync(path, "---\nid: SAME-DOC\n---\n# Duplicate identity\n- [ ] Ambiguous task\n"); await fixture.IndexAsync(path);
        }
        await fixture.CleanAsync();
        var listing = await fixture.Work.ListItemsAsync(new(fixture.Project), CancellationToken.None);
        Assert.Contains(listing.Diagnostics, diagnostic => diagnostic.Code == "duplicate-id");
        Assert.All(listing.Items, item => Assert.False(item.CanToggle));
        var pathOnly = Path.Combine(fixture.Source.CanonicalRootPath, "RUNBOOK.md");
        await File.WriteAllTextAsync(pathOnly, "# Runbook\nDocumentation only\n"); await fixture.IndexAsync(pathOnly); await fixture.CleanAsync();
        var entity = Assert.Single((await fixture.Work.ListItemsAsync(new(fixture.Project, Kind: "runbook"), CancellationToken.None)).Items);
        await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.Work.SetCheckedAsync(new(fixture.Project, entity.ItemId, entity.FileHash, true), CancellationToken.None));
        var outside = Path.Combine(fixture.Root, "outside"); Directory.CreateDirectory(outside);
        await File.WriteAllTextAsync(Path.Combine(outside, "TASKS.md"), "- [ ] Outside\n");
        var link = Path.Combine(fixture.Source.CanonicalRootPath, "link");
        // Junction creation on Windows does not require the optional symbolic-link privilege.
        if (OperatingSystem.IsWindows())
        {
            using var process = new Process { StartInfo = new("cmd.exe") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true } };
            foreach (var argument in new[] { "/d", "/c", "mklink", "/J", link, outside }) process.StartInfo.ArgumentList.Add(argument);
            Assert.True(process.Start()); await process.WaitForExitAsync(); Assert.Equal(0, process.ExitCode);
        }
        else Directory.CreateSymbolicLink(link, outside);
        Assert.Throws<ArgumentException>(() => WorkService.SafeSourcePath(fixture.Source.CanonicalRootPath, Path.Combine("link", "TASKS.md")));
    }

    [Fact]
    public async Task LocalToGlobalChangeAfterCheckboxSelectionRequiresNewExplicitOptInAndPreservesBytes()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "TASKS.md");
        await File.WriteAllTextAsync(path, "# Tasks\n- [ ] Keep project ownership explicit\n"); await fixture.IndexAsync(path); await fixture.CleanAsync();
        var task = Assert.Single((await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked"), CancellationToken.None)).Items);
        var before = await File.ReadAllBytesAsync(path);
        using var catalog = new SourceCatalogService(fixture.Sources, new NoCoordinator(), fixture.Gate);
        var reads = 0;
        var registry = new ReadHookRegistry(fixture.Sources, async sourceId =>
        {
            if (sourceId == fixture.Source.SourceId && ++reads == 2)
                await catalog.UpdateAsync(sourceId, new("Now global", "", "global", null, 0), CancellationToken.None);
        }, afterRead: true);
        var error = await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.WithRegistry(registry).SetCheckedAsync(new(fixture.Project, task.ItemId, task.FileHash, true), CancellationToken.None));
        Assert.Contains("explicit selection", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task MetadataUpdatesWaitForTheSourceMutationLease()
    {
        await using var fixture = await Fixture.CreateAsync();
        using var catalog = new SourceCatalogService(fixture.Sources, new NoCoordinator(), fixture.Gate);
        Task<SourceRecord> update;
        await using (var mutation = await fixture.Gate.AcquireAsync(fixture.Source.SourceId, CancellationToken.None))
        {
            update = catalog.UpdateAsync(fixture.Source.SourceId, new("Renamed", "", "local", fixture.Project, 0), CancellationToken.None);
            Assert.False(update.IsCompleted);
        }
        Assert.Equal("Renamed", (await update.WaitAsync(TimeSpan.FromSeconds(10))).DisplayName);
    }

    [Fact]
    public async Task FileRulesChangedAfterSelectionAreRecheckedUnderTheMutationGuard()
    {
        await using var fixture = await Fixture.CreateAsync();
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "TASKS.md");
        await File.WriteAllTextAsync(path, "- [ ] Preserve this task\n"); await fixture.IndexAsync(path); await fixture.CleanAsync();
        var task = Assert.Single((await fixture.Work.ListItemsAsync(new(fixture.Project, State: "unchecked"), CancellationToken.None)).Items);
        var before = await File.ReadAllBytesAsync(path); var reads = 0;
        var registry = new ReadHookRegistry(fixture.Sources, async sourceId =>
        {
            if (sourceId == fixture.Source.SourceId && ++reads == 2)
                await File.WriteAllTextAsync(Path.Combine(fixture.Project, ".localrag-work.json"), "{\"schemaVersion\":1,\"checklistInclude\":[]}");
        }, afterRead: true);
        var error = await Assert.ThrowsAsync<CatalogConflictException>(() => fixture.WithRegistry(registry).SetCheckedAsync(new(fixture.Project, task.ItemId, task.FileHash, true), CancellationToken.None));
        Assert.Contains("Checklist file rules changed", error.Message, StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task WorkAddonRejectsWeaviateWithoutChangingRetrievalProvider()
    {
        await using var fixture = await Fixture.CreateAsync();
        fixture.Options.Value.VectorStore = new() { Provider = VectorStoreProvider.Weaviate };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Work.GetOverviewAsync(new(fixture.Project), CancellationToken.None));
        Assert.Contains("requires LanceDB", error.Message, StringComparison.Ordinal);
        var path = Path.Combine(fixture.Source.CanonicalRootPath, "TASKS.md");
        await File.WriteAllTextAsync(path, "# Legacy retrieval\n- [ ] No work add-on projection\n");
        await fixture.IndexAsync(path);
        Assert.Empty(await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None));
        Assert.NotEmpty(await fixture.Store.GetChunksForSourceAsync(fixture.Source.SourceId, CancellationToken.None));
    }

    [Fact]
    public async Task ReconciliationRetiresIgnoredRenamedAndZeroChunkFilesAndResetRecreatesProjectionSchema()
    {
        await using var fixture = await Fixture.CreateAsync();
        var source = fixture.Source.CanonicalRootPath;
        await File.WriteAllTextAsync(Path.Combine(source, "TASKS.md"), "# Tasks\n- [ ] Keep current\n");
        await File.WriteAllBytesAsync(Path.Combine(source, "BRIEF.md"), []);
        await File.WriteAllTextAsync(Path.Combine(source, "draft.md"), "# Draft\n- [ ] Hidden first\n");
        await File.WriteAllTextAsync(Path.Combine(source, ".gitignore"), "draft.md\n");
        Assert.True(await fixture.Coordinator.ProcessAsync(fixture.Source.SourceId, CancellationToken.None));
        Assert.Equal(2, (await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None)).Count);
        File.Move(Path.Combine(source, "TASKS.md"), Path.Combine(source, "PLAN.md"));
        Assert.True(await fixture.Coordinator.ProcessAsync(fixture.Source.SourceId, CancellationToken.None));
        Assert.Null(await fixture.Store.GetFileAsync(fixture.Source.SourceId, "TASKS.md", CancellationToken.None));
        Assert.Contains(await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None), document => document.RelativePath == "PLAN.md");
        await File.WriteAllTextAsync(Path.Combine(source, ".gitignore"), "draft.md\nPLAN.md\n");
        Assert.True(await fixture.Coordinator.ProcessAsync(fixture.Source.SourceId, CancellationToken.None));
        Assert.Single(await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None));
        await File.WriteAllTextAsync(Path.Combine(source, ".gitignore"), "");
        File.Delete(Path.Combine(source, "BRIEF.md"));
        Assert.True(await fixture.Coordinator.ProcessAsync(fixture.Source.SourceId, CancellationToken.None));
        var remaining = await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None);
        Assert.Equal(2, remaining.Count); Assert.DoesNotContain(remaining, document => document.RelativePath == "BRIEF.md");
        Assert.Null(await fixture.Store.GetFileAsync(fixture.Source.SourceId, "BRIEF.md", CancellationToken.None));
        fixture.StopWatchers();
        await fixture.Database.ResetAsync(CancellationToken.None);
        await fixture.Sources.InitializeAsync(CancellationToken.None); await fixture.Store.InitializeAsync(CancellationToken.None);
        Assert.Empty(await fixture.Store.GetWorkDocumentsAsync(fixture.Source.SourceId, CancellationToken.None));
        Assert.True(File.Exists(Path.Combine(source, "PLAN.md")));
    }

    internal static string Scratch()
    {
        var root = Path.Combine(Repository(), "artifacts", "workbench-verification", "test-scratch", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root); return root;
    }
    internal static string Repository()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "LocalRag.sln"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
    internal static async Task GitAsync(string root, params string[] arguments)
    {
        using var process = new Process { StartInfo = new("git") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true } };
        foreach (var argument in arguments) process.StartInfo.ArgumentList.Add(argument);
        Assert.True(process.Start()); await process.WaitForExitAsync(); Assert.Equal(0, process.ExitCode);
    }
    internal static void InitializeGitFixture(string root)
    {
        using var process = new Process { StartInfo = new("git") { WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true } };
        process.StartInfo.ArgumentList.Add("init"); Assert.True(process.Start()); process.WaitForExit(); Assert.Equal(0, process.ExitCode);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public string Root { get; } = Scratch();
        public string Project { get; private set; } = "";
        public IOptions<LocalRagOptions> Options { get; private set; } = null!;
        public SqliteDatabase Database { get; private set; } = null!;
        public SqliteSourceRegistry Sources { get; private set; } = null!;
        public SqliteIndexStateStore Store { get; private set; } = null!;
        public SqliteReconciliationStore Reconciliations { get; private set; } = null!;
        public SourceRecord Source { get; private set; } = null!;
        public WorkService Work { get; private set; } = null!;
        public SourceOperationGate Gate { get; } = new();
        public ProjectConfigurationService Projects { get; private set; } = null!;
        public CountingEmbeddings Embeddings { get; } = new();
        public IndexCoordinator Coordinator { get; private set; } = null!;
        private SourceWatcherRegistry? _watchers;
        private FileIndexingService _indexing = null!;
        private SqliteChunkProfileStateStore _profiles = null!;
        private ReconciliationScheduler _scheduler = null!;
        private ContentExtractionService _extraction = null!;
        public static async Task<Fixture> CreateAsync()
        {
            var fixture = new Fixture(); fixture.Project = Path.Combine(fixture.Root, "project"); Directory.CreateDirectory(fixture.Project);
            var sourceRoot = Path.Combine(fixture.Root, "source"); Directory.CreateDirectory(sourceRoot);
            await GitAsync(sourceRoot, "init");
            fixture.Options = Microsoft.Extensions.Options.Options.Create(new LocalRagOptions { DataDirectory = Path.Combine(fixture.Root, "data"), VectorStore = new() { Provider = VectorStoreProvider.LanceDb }, Indexing = new() { StabilityIntervalMilliseconds = 0 } });
            fixture.Database = new(fixture.Options); fixture.Sources = new(fixture.Database, fixture.Options); fixture.Store = new(fixture.Database, fixture.Options);
            await fixture.Sources.InitializeAsync(CancellationToken.None); await fixture.Store.InitializeAsync(CancellationToken.None);
            fixture.Reconciliations = new(fixture.Database); await fixture.Reconciliations.InitializeAsync(CancellationToken.None);
            fixture.Source = await fixture.Sources.RegisterCatalogAsync(sourceRoot, "Fixture", "", "local", fixture.Project, CancellationToken.None);
            var profiles = new SqliteChunkProfileStateStore(fixture.Database); fixture._profiles = profiles; await profiles.InitializeAsync(CancellationToken.None);
            await profiles.GetOrCreateAsync(fixture.Source.SourceId, "test", false, CancellationToken.None);
            var extraction = new ContentExtractionService([new PlainTextContentExtractor()]);
            fixture._extraction = extraction;
            var metrics = new OperationalMetrics();
            fixture._indexing = new(fixture.Store, fixture.Embeddings, new GenericChunker(fixture.Options), new NullVectors(), extraction, fixture.Options, metrics);
            var scheduler = new ReconciliationScheduler(fixture.Reconciliations, new IndexWorkChannel(), metrics);
            fixture._scheduler = scheduler;
            fixture._watchers = new(scheduler, fixture.Options, NullLogger<SourceWatcherRegistry>.Instance);
            fixture.Coordinator = new(fixture.Sources, fixture.Store, new NullVectors(), fixture._indexing,
                new(fixture.Options, extraction), fixture._watchers, scheduler, fixture.Reconciliations, new(),
                new ChunkProfileProvider(fixture.Options), profiles, NullLogger<IndexCoordinator>.Instance);
            fixture.Projects = new(fixture.Database, fixture.Sources, new EmptySearch());
            fixture.Work = fixture.WithRegistry(fixture.Sources);
            return fixture;
        }
        public Task<FileIndexingOutcome> IndexAsync(string path) => _indexing.IndexAsync(Source, path, Path.GetRelativePath(Source.CanonicalRootPath, path), new(path), CancellationToken.None);
        public Task<FileIndexingOutcome> IndexForAsync(SourceRecord source, string path) => _indexing.IndexAsync(source, path, Path.GetRelativePath(source.CanonicalRootPath, path), new(path), CancellationToken.None);
        public WorkService WithRegistry(ISourceRegistry registry) => new(registry, Store, Reconciliations, new(Database), _profiles, Gate, new(), Projects, _scheduler, new(Options, _extraction), Options);
        public async Task<SourceRecord> AddSourceAsync(string name, string scope, string? project)
        {
            var path = Path.Combine(Root, name); Directory.CreateDirectory(path); await GitAsync(path, "init");
            var source = await Sources.RegisterCatalogAsync(path, name, "", scope, project, CancellationToken.None);
            await _profiles.GetOrCreateAsync(source.SourceId, "test", false, CancellationToken.None); return source;
        }
        public async Task CleanAsync(SourceRecord? source = null)
        {
            var sourceId = (source ?? Source).SourceId;
            await Reconciliations.RequestAsync(new(sourceId, ReconciliationCause.Manual), CancellationToken.None);
            var lease = await Reconciliations.TryLeaseAsync(sourceId, TimeSpan.FromMinutes(1), CancellationToken.None);
            Assert.NotNull(lease);
            await Reconciliations.CompleteAsync(lease, new(1, 0, 0), CancellationToken.None);
            await Sources.SetStatusAsync(sourceId, SourceStatus.Ready, null, CancellationToken.None);
        }
        public void StopWatchers() { _watchers?.Dispose(); _watchers = null; }
        public ValueTask DisposeAsync() { StopWatchers(); SqliteConnection.ClearAllPools(); return ValueTask.CompletedTask; }
    }
    private sealed class CountingEmbeddings : IEmbeddingService
    {
        public int Calls { get; private set; }
        public string ProfileId => "test";
        public Task<IReadOnlyList<float>> EmbedQueryAsync(string input, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<float>>(new float[384]);
        public Task<IReadOnlyList<float>> EmbedPassageAsync(string input, CancellationToken cancellationToken) { Calls++; return Task.FromResult<IReadOnlyList<float>>(new float[384]); }
        public Task ValidateAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
    private sealed class NullVectors : IVectorStore
    {
        public Task EnsureReadyAsync(CancellationToken cancellationToken) => Task.CompletedTask;
        public Task UpsertAsync(IReadOnlyList<VectorDocument> documents, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeleteAsync(IReadOnlyList<string> chunkIds, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task DeleteSourceAsync(string sourceId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<SearchResult>> SearchAsync(SearchRequest request, IReadOnlyList<float> queryVector, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SearchResult>>([]);
    }
    private sealed class EmptySearch : IRagSearchService
    {
        public Task<SearchResponse> SearchAsync(SearchRequest request, CancellationToken cancellationToken) => Task.FromResult(new SearchResponse(request.Query, [], 0, 0, false));
        public Task<ChunkRecord?> GetChunkAsync(string chunkId, CancellationToken cancellationToken) => Task.FromResult<ChunkRecord?>(null);
    }
    private sealed class NoCoordinator : IIndexCoordinator
    {
        public Task QueueInitialIndexAsync(string sourceId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task ReindexAsync(string sourceId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task RemoveSourceAsync(string sourceId, CancellationToken cancellationToken) => Task.CompletedTask;
    }
    private sealed class ReadHookRegistry(ISourceRegistry inner, Func<string, Task> hook, bool afterRead = false) : ISourceRegistry
    {
        public Task InitializeAsync(CancellationToken cancellationToken) => inner.InitializeAsync(cancellationToken);
        public Task<SourceRecord> RegisterAsync(string rootPath, string? displayName, CancellationToken cancellationToken) => inner.RegisterAsync(rootPath, displayName, cancellationToken);
        public Task<IReadOnlyList<SourceRecord>> ListAsync(CancellationToken cancellationToken) => inner.ListAsync(cancellationToken);
        public async Task<SourceRecord?> GetAsync(string sourceId, CancellationToken cancellationToken)
        {
            if (!afterRead) { await hook(sourceId); return await inner.GetAsync(sourceId, cancellationToken); }
            var observed = await inner.GetAsync(sourceId, cancellationToken);
            await hook(sourceId); return observed;
        }
        public Task RemoveAsync(string sourceId, CancellationToken cancellationToken) => inner.RemoveAsync(sourceId, cancellationToken);
        public Task SetStatusAsync(string sourceId, SourceStatus status, string? failureMessage, CancellationToken cancellationToken) => inner.SetStatusAsync(sourceId, status, failureMessage, cancellationToken);
    }
}
