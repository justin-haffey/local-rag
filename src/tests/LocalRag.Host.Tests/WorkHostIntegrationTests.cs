using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using LocalRag.Application;
using LocalRag.Configuration;
using LocalRag.Domain;
using LocalRag.Infrastructure.Indexing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class WorkHostIntegrationTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private const string NormalToken = "workbench-fixture-local-token";
    private const string ManagementToken = "workbench-fixture-management-token";

    [AllEnvironmentFact("LOCALRAG_LANCEDB_NATIVE_MANIFEST", "LOCALRAG_ONNX_TESTS=1")]
    public async Task ProductionLanceDbIngestionMcpCookieEditAndRestartPreserveWorkBoundaries()
    {
        var root = WorkIndexTests.Scratch();
        var project = Path.Combine(root, "creative"); Directory.CreateDirectory(project);
        await WorkIndexTests.GitAsync(project, "init");
        var document = Path.Combine(project, "BRIEF.md");
        await File.WriteAllTextAsync(document, "---\nid: BRIEF-001\nstatus: review\n---\n# Studio launch\n## Artwork\n- [ ] Paint launch cover <!-- work:id=TASK-001 -->\n- [x] Select palette\n");
        string sourceId;
        string taskId;
        await using (var app = Build(root, "http://127.0.0.1:0"))
        {
            await app.StartAsync();
            using var bearer = Client(app, NormalToken);
            var registered = await bearer.PostAsJsonAsync("/api/v1/catalog/sources", new { rootPath = project, name = "Creative studio", description = "Work integration fixture", scope = "local", owningProjectRoot = project });
            registered.EnsureSuccessStatusCode();
            sourceId = (await registered.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("source").GetProperty("sourceId").GetString()!;
            await UntilAsync(async () => (await app.Services.GetRequiredService<IReconciliationStore>().GetAsync(sourceId, CancellationToken.None))?.State == ReconciliationState.Clean);
            var overview = await OverviewAsync(bearer, project);
            Assert.True(overview.Complete); Assert.Equal(2, overview.Totals.Tasks);
            using var transportHttp = Client(app, NormalToken);
            await using var transport = new HttpClientTransport(new() { Endpoint = new(bearer.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp }, transportHttp, ownsHttpClient: false);
            await using var mcp = await McpClient.CreateAsync(transport);
            var names = (await mcp.ListToolsAsync()).Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);
            Assert.True(names.SetEquals(["rag_search", "rag_get_chunk", "rag_list_sources", "rag_get_source_status", "work_get_overview", "work_list_items", "work_get_item"]));
            var mcpOverview = await mcp.CallToolAsync("work_get_overview", new Dictionary<string, object?> { ["projectRoot"] = project });
            Assert.False(mcpOverview.IsError == true);
            var fromMcp = JsonSerializer.Deserialize<WorkOverview>(Assert.Single(mcpOverview.Content.OfType<TextContentBlock>()).Text, Json)!;
            Assert.Equal(overview.Totals, fromMcp.Totals);
            var listResult = await mcp.CallToolAsync("work_list_items", new Dictionary<string, object?> { ["projectRoot"] = project, ["state"] = "unchecked" });
            var task = Assert.Single(JsonSerializer.Deserialize<WorkItemsResponse>(Assert.Single(listResult.Content.OfType<TextContentBlock>()).Text, Json)!.Items);
            taskId = task.ItemId;
            var detailResult = await mcp.CallToolAsync("work_get_item", new Dictionary<string, object?> { ["projectRoot"] = project, ["itemId"] = taskId });
            Assert.False(detailResult.IsError == true);
            Assert.Contains("Paint launch cover", Assert.Single(detailResult.Content.OfType<TextContentBlock>()).Text, StringComparison.Ordinal);
            var check = new WorkCheckRequest(project, taskId, task.FileHash, true);
            Assert.Equal(HttpStatusCode.Unauthorized, (await bearer.PostAsJsonAsync("/api/v1/work/check", check)).StatusCode);
            using var management = Client(app, ManagementToken);
            Assert.Equal(HttpStatusCode.Unauthorized, (await management.PostAsJsonAsync("/api/v1/work/check", check)).StatusCode);
            using var browser = Client(app);
            await BrowserLoginAsync(browser, NormalToken);
            browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
            Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("/api/v1/work/check", check)).StatusCode);
            var page = await browser.GetStringAsync("/workbench");
            browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", Csrf(page));
            browser.DefaultRequestHeaders.Remove("Origin"); browser.DefaultRequestHeaders.Add("Origin", "http://127.0.0.1:6553");
            Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("/api/v1/work/check", check)).StatusCode);
            browser.DefaultRequestHeaders.Remove("Origin"); browser.DefaultRequestHeaders.Add("Origin", browser.BaseAddress!.GetLeftPart(UriPartial.Authority));
            var before = await File.ReadAllBytesAsync(document);
            var update = await browser.PostAsJsonAsync("/api/v1/work/check", check); update.EnsureSuccessStatusCode();
            var after = await File.ReadAllBytesAsync(document);
            Assert.Single(before.Select((value, index) => (value, index)), pair => pair.value != after[pair.index]);
            await UntilAsync(async () => (await OverviewAsync(bearer, project)) is { Complete: true, Totals.Checked: 2 });
            (await bearer.PostAsJsonAsync($"/api/v1/sources/{sourceId}/pause", new { })).EnsureSuccessStatusCode();
            var paused = await OverviewAsync(bearer, project); Assert.False(paused.Complete); Assert.Equal(0, paused.Totals.Items);
            Assert.Equal(HttpStatusCode.NotFound, (await bearer.PostAsJsonAsync("/api/v1/work/item", new WorkItemRequest(project, taskId))).StatusCode);
            (await bearer.PostAsJsonAsync($"/api/v1/sources/{sourceId}/resume", new { })).EnsureSuccessStatusCode();
            await UntilAsync(async () => (await OverviewAsync(bearer, project)).Complete);
            await app.StopAsync();
        }
        await using (var restarted = Build(root, "http://127.0.0.1:0"))
        {
            await restarted.StartAsync(); using var client = Client(restarted, NormalToken);
            await UntilAsync(async () => (await OverviewAsync(client, project)).Complete);
            var detail = await client.PostAsJsonAsync("/api/v1/work/item", new WorkItemRequest(project, taskId));
            detail.EnsureSuccessStatusCode();
            Assert.True((await detail.Content.ReadFromJsonAsync<WorkItemResponse>())!.Item.Checked);
            await appRemoveAsync();
            Assert.True(File.Exists(document));
            await restarted.StopAsync();
            async Task appRemoveAsync() => await restarted.Services.GetRequiredService<IIndexCoordinator>().RemoveSourceAsync(sourceId, CancellationToken.None);
        }
        await File.WriteAllTextAsync(Path.Combine(root, "work-runtime-outcome.json"), JsonSerializer.Serialize(new { passed = true, provider = "LanceDb", actualOnnx = true, sourceId, taskId, mcp = "official SDK Streamable HTTP", sourceFilePreserved = File.Exists(document), completedUtc = DateTimeOffset.UtcNow }, Json));
    }

    [Fact]
    public async Task ProductionWeaviateRetainsRetrievalToolsAndRejectsWorkApis()
    {
        var root = WorkIndexTests.Scratch();
        await using var app = HostApplication.Create([
            "--contentRoot", Path.Combine(WorkIndexTests.Repository(), "src", "LocalRag.Host"), "--urls", "http://127.0.0.1:0", "--environment", "Production",
            "--LocalRag:DataDirectory", Path.Combine(root, "data"), "--LocalRag:Authentication:Token", NormalToken,
            "--LocalRag:VectorStore:Provider", "Weaviate", "--LocalRag:VectorStore:Weaviate:Endpoint", "http://127.0.0.1:1",
            "--LocalRag:Embedding:ModelDirectory", Path.Combine(root, "missing-model")
        ]);
        await app.StartAsync(); using var http = Client(app, NormalToken);
        var response = await http.PostAsJsonAsync("/api/v1/work/overview", new WorkScopeRequest(root));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("requires LanceDB", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        await using var transport = new HttpClientTransport(new() { Endpoint = new(http.BaseAddress!, "/mcp"), TransportMode = HttpTransportMode.StreamableHttp }, http, ownsHttpClient: false);
        await using var mcp = await McpClient.CreateAsync(transport);
        var names = (await mcp.ListToolsAsync()).Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);
        Assert.True(names.SetEquals(["rag_search", "rag_get_chunk", "rag_list_sources", "rag_get_source_status"]));
        var emptySearch = await mcp.CallToolAsync("rag_search", new Dictionary<string, object?> { ["query"] = "reference", ["sourceIds"] = Array.Empty<string>(), ["mode"] = "Lexical" });
        Assert.False(emptySearch.IsError == true);
        await app.StopAsync();
    }

    [Fact]
    public async Task ChecklistConfigurationHttpRequiresBrowserProtectionAndPreservesStaleWrites()
    {
        var root = WorkIndexTests.Scratch(); var project = Path.Combine(root, "project"); Directory.CreateDirectory(project);
        await using var app = HostApplication.Create([
            "--contentRoot", Path.Combine(WorkIndexTests.Repository(), "src", "LocalRag.Host"), "--urls", "http://127.0.0.1:0", "--environment", "Production",
            "--LocalRag:DataDirectory", Path.Combine(root, "data"), "--LocalRag:Authentication:Token", NormalToken,
            "--LocalRag:VectorStore:Provider", "Weaviate", "--LocalRag:VectorStore:Weaviate:Endpoint", "http://127.0.0.1:1",
            "--LocalRag:Embedding:ModelDirectory", Path.Combine(root, "missing-model")
        ]);
        await app.StartAsync(); using var bearer = Client(app, NormalToken); using var browser = Client(app); using var anonymous = Client(app);
        const string content = "{\"schemaVersion\":1,\"checklistInclude\":[\"TODO.md\"],\"useDefaultFilenameKinds\":false}";
        var request = new WorkConfigurationRequest(project, content);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/v1/work/configuration/read", request)).StatusCode);
        (await bearer.PostAsJsonAsync("/api/v1/work/configuration/read", request)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await bearer.PostAsJsonAsync("/api/v1/work/configuration/save", request)).StatusCode);
        await BrowserLoginAsync(browser, NormalToken);
        var csrf = browser.DefaultRequestHeaders.GetValues("X-CSRF-TOKEN").Single(); browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("/api/v1/work/configuration/save", request)).StatusCode);
        browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrf);
        browser.DefaultRequestHeaders.Remove("Origin"); browser.DefaultRequestHeaders.Add("Origin", "https://foreign.invalid");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("/api/v1/work/configuration/save", request)).StatusCode);
        browser.DefaultRequestHeaders.Remove("Origin"); browser.DefaultRequestHeaders.Add("Origin", browser.BaseAddress!.GetLeftPart(UriPartial.Authority));
        var response = await browser.PostAsJsonAsync("/api/v1/work/configuration/save", request); response.EnsureSuccessStatusCode();
        var saved = (await response.Content.ReadFromJsonAsync<WorkConfigurationSnapshot>())!;
        Assert.Equal(content, saved.Content); Assert.NotNull(saved.Revision);
        Assert.Equal(HttpStatusCode.Conflict, (await browser.PostAsJsonAsync("/api/v1/work/configuration/save", request)).StatusCode);
        Assert.Equal(content, await File.ReadAllTextAsync(Path.Combine(project, ".localrag-work.json")));
        Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsJsonAsync("/api/v1/work/configuration/save", request with { Content = "{broken", ExpectedRevision = saved.Revision })).StatusCode);
        Assert.Equal(content, await File.ReadAllTextAsync(Path.Combine(project, ".localrag-work.json")));
        Assert.Contains("checklistSettings", await browser.GetStringAsync("/workbench"), StringComparison.Ordinal);
        await app.StopAsync();
    }

    [AllEnvironmentFact("LOCALRAG_LANCEDB_NATIVE_MANIFEST", "LOCALRAG_ONNX_TESTS=1")]
    public async Task ProductionProjectFoldersApplyIndexesOnlyDeclaredChildrenAndPreservesProjectScope()
    {
        var root = WorkIndexTests.Scratch(); var project = Path.Combine(root, "project"); Directory.CreateDirectory(project);
        await WorkIndexTests.GitAsync(project, "init");
        foreach (var folder in new[] { "docs", ".swe", "assets" })
        {
            Directory.CreateDirectory(Path.Combine(project, folder));
            await File.WriteAllTextAsync(Path.Combine(project, folder, "TASKS.md"), $"# {folder}\n- [ ] {folder} task\n");
        }
        await using var app = Build(root, "http://127.0.0.1:0"); await app.StartAsync();
        using var bearer = Client(app, NormalToken); using var browser = Client(app); using var anonymous = Client(app);
        var projects = app.Services.GetRequiredService<ProjectConfigurationService>();
        var configuration = new ProjectConfiguration(2, new("Selective project", ""), await projects.InstanceIdAsync(CancellationToken.None), [], ["docs", ".swe"]);
        var content = JsonSerializer.Serialize(configuration, ProjectConfigurationService.Json);
        var request = new ProjectFolderRequest(project, content, null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/v1/project-config/folders/preview", request)).StatusCode);
        var previewResponse = await bearer.PostAsJsonAsync("/api/v1/project-config/folders/preview", request); previewResponse.EnsureSuccessStatusCode();
        var preview = (await previewResponse.Content.ReadFromJsonAsync<ProjectFolderPreview>())!;
        request = request with { PreviewFingerprint = preview.Fingerprint };
        Assert.Equal(HttpStatusCode.Unauthorized, (await bearer.PostAsJsonAsync("/api/v1/project-config/folders/apply", request)).StatusCode);
        await BrowserLoginAsync(browser, NormalToken);
        var csrfToken = browser.DefaultRequestHeaders.GetValues("X-CSRF-TOKEN").Single(); browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        Assert.Equal(HttpStatusCode.Forbidden, (await browser.PostAsJsonAsync("/api/v1/project-config/folders/apply", request)).StatusCode);
        browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", csrfToken);
        var appliedResponse = await browser.PostAsJsonAsync("/api/v1/project-config/folders/apply", request); appliedResponse.EnsureSuccessStatusCode();
        await UntilAsync(async () => (await OverviewAsync(bearer, project)) is { Complete: true, Totals.Tasks: 2 });
        var registered = await app.Services.GetRequiredService<ISourceRegistry>().ListAsync(CancellationToken.None);
        Assert.Equal(2, registered.Count); Assert.DoesNotContain(registered, source => source.CanonicalRootPath.EndsWith("assets", StringComparison.Ordinal));
        var scoped = await bearer.PostAsJsonAsync("/api/v1/work/overview", new WorkScopeRequest(project, ProjectConfiguration: content)); scoped.EnsureSuccessStatusCode();
        Assert.Equal(2, (await scoped.Content.ReadFromJsonAsync<WorkOverview>())!.Totals.Tasks);
        configuration = configuration with { IndexedFolders = ["docs"] }; content = JsonSerializer.Serialize(configuration, ProjectConfigurationService.Json);
        request = new(project, content, (await projects.ReadAsync(project, CancellationToken.None)).Revision);
        preview = (await (await bearer.PostAsJsonAsync("/api/v1/project-config/folders/preview", request)).Content.ReadFromJsonAsync<ProjectFolderPreview>())!;
        (await browser.PostAsJsonAsync("/api/v1/project-config/folders/apply", request with { PreviewFingerprint = preview.Fingerprint })).EnsureSuccessStatusCode();
        scoped = await bearer.PostAsJsonAsync("/api/v1/work/overview", new WorkScopeRequest(project, ProjectConfiguration: content)); scoped.EnsureSuccessStatusCode();
        var overview = (await scoped.Content.ReadFromJsonAsync<WorkOverview>())!; Assert.True(overview.Complete); Assert.Equal(1, overview.Totals.Tasks);
        var automatic = await OverviewAsync(bearer, project); Assert.True(automatic.Complete); Assert.Equal(1, automatic.Totals.Tasks);
        Assert.True(File.Exists(Path.Combine(project, ".swe", "TASKS.md"))); Assert.True(File.Exists(Path.Combine(project, "assets", "TASKS.md")));
        Assert.Single(await app.Services.GetRequiredService<ISourceRegistry>().ListAsync(CancellationToken.None), source => source.Status == SourceStatus.Paused);
        await app.StopAsync();
    }

    [EnvironmentFact("LOCALRAG_WORKBENCH_REVIEW", "1")]
    public async Task ProductionWorkbenchHumanReviewHarness()
    {
        var repository = WorkIndexTests.Repository();
        var root = Environment.GetEnvironmentVariable("LOCALRAG_WORKBENCH_REVIEW_ROOT") ?? Path.Combine(repository, "artifacts", "wb-review");
        Directory.CreateDirectory(root);
        var stopFile = Path.Combine(root, "stop-review.txt");
        if (File.Exists(stopFile)) throw new InvalidOperationException("The review stop marker already exists. Choose a fresh review root; do not silently restart a completed review.");
        var projectRoots = await CreateReviewFixturesAsync(root);
        var port = Environment.GetEnvironmentVariable("LOCALRAG_WORKBENCH_REVIEW_PORT") ?? "5199";
        await using var app = Build(root, "http://127.0.0.1:" + port);
        await app.StartAsync();
        using var client = Client(app, NormalToken);
        var catalog = app.Services.GetRequiredService<SourceCatalogService>();
        foreach (var project in projectRoots)
            await catalog.RegisterAsync(new(project, Path.GetFileName(project), "Local Workbench review fixture", "local", project), CancellationToken.None);
        foreach (var project in projectRoots) await UntilAsync(async () => (await OverviewAsync(client, project)).Complete);
        var ticket = app.Services.GetRequiredService<LocalRag.Authentication.BrowserLaunchTicketStore>().Issue(true);
        var connection = new
        {
            url = new Uri(client.BaseAddress!, "/workbench#ticket=" + ticket).ToString(),
            baseUrl = client.BaseAddress!.ToString(), root, projects = projectRoots, provider = "LanceDb", realOnnx = true,
            installedProduct = false, startedUtc = DateTimeOffset.UtcNow, stopFile,
            lifetime = "Runs until the explicit stop file is created or the owning test process is cancelled."
        };
        await File.WriteAllTextAsync(Path.Combine(root, "review-connection.json"), JsonSerializer.Serialize(connection, Json));
        // The human review is an explicit completion gate, so the review host has no arbitrary expiry.
        while (!File.Exists(stopFile)) await Task.Delay(1000);
        await app.StopAsync();
        await File.WriteAllTextAsync(Path.Combine(root, "review-stopped.json"), JsonSerializer.Serialize(new { stoppedUtc = DateTimeOffset.UtcNow, sourceFilesRetained = true }, Json));
    }

    private static async Task<string[]> CreateReviewFixturesAsync(string root)
    {
        var definitions = new Dictionary<string, (string File, string Content)[]>
        {
            ["Software platform"] = [("FEATURE-012.md", "---\nid: FEATURE-012\ntitle: Offline project navigation\nkind: feature\nstatus: review\nverification: pending\n---\n# Offline project navigation\n## Implementation\n- [x] Build local source catalog\n- [ ] Add project outline <!-- work:id=TASK-012 -->\nAcceptance criteria:\n- [ ] Open an exact source passage\n"), ("BLOCKERS.md", "# Blockers\n- [ ] Choose the release owner\n")],
            ["Creative studio"] = [("BRIEF-003.md", "---\nid: BRIEF-003\ntitle: Autumn launch artwork\nstatus: active\n---\n# Autumn launch artwork\n## Art direction\n- [x] Select an earth tone palette\n- [ ] Paint the hero illustration <!-- work:id=ART-001 -->\nDelivery:\n- [ ] Export the final artwork\n"), ("DELIVERABLE-004.md", "---\nid: DELIVERABLE-004\nstatus: review\napproval: pending\n---\n# Campaign cover\nReview:\n- [ ] Review typography at small sizes\n"), ("MARKUP-EXAMPLE.md", "---\nid: MARKUP-001\ntitle: 'Markup example <script>globalThis.workbenchInjected=true</script>'\n---\n# Markup display safety\n\nLiteral review text:\n- [ ] Review <img src=invalid-workbench-image onerror=globalThis.workbenchInjected=true> as source text <!-- work:id=MARKUP-TASK -->\n\n```html\n<script>globalThis.workbenchInjected=true</script>\n```\n")],
            ["Operations desk"] = [("RUNBOOK-005.md", "---\nid: RUNBOOK-005\nstatus: active\n---\n# Weekly workspace check\n## Routine\n- [x] Review backup health\n- [ ] Check storage capacity <!-- work:id=OPS-001 -->\n## Verification\n- [ ] Record restore drill results\n"), ("DECISIONS.md", "# Decisions\n## ADR-001 Keep local records\nUse Markdown as the editable source.\n")]
        };
        var projects = new List<string>();
        foreach (var (name, files) in definitions)
        {
            var project = Path.Combine(root, "projects", name); Directory.CreateDirectory(project); projects.Add(project);
            if (!Directory.Exists(Path.Combine(project, ".git"))) await WorkIndexTests.GitAsync(project, "init");
            foreach (var (file, content) in files)
            {
                var path = Path.Combine(project, file);
                if (!File.Exists(path)) await File.WriteAllTextAsync(path, content);
            }
            var configuration = Path.Combine(project, ".localrag-work.json");
            if (!File.Exists(configuration)) await File.WriteAllTextAsync(configuration, JsonSerializer.Serialize(new { schemaVersion = 1, workspaceType = name == "Creative studio" ? "creative" : name == "Operations desk" ? "operations" : "software" }, Json));
        }
        return projects.ToArray();
    }

    private static WebApplication Build(string root, string urls)
    {
        var model = Environment.GetEnvironmentVariable("LOCALRAG_WORKBENCH_MODEL_DIRECTORY") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LocalRag", "models", "bge-small-en-v1.5");
        return HostApplication.Create([
            "--contentRoot", Path.Combine(WorkIndexTests.Repository(), "src", "LocalRag.Host"), "--urls", urls, "--environment", "Production",
            "--LocalRag:DataDirectory", Path.Combine(root, "data"), "--LocalRag:Authentication:Token", NormalToken,
            "--LocalRag:Management:Enabled", "true", "--LocalRag:Management:Token", ManagementToken,
            "--LocalRag:VectorStore:Provider", "LanceDb", "--LocalRag:VectorStore:LanceDb:Path", Path.Combine(root, "vectors"),
            "--LocalRag:Embedding:ModelDirectory", model, "--LocalRag:Indexing:StabilityIntervalMilliseconds", "0",
            "--LocalRag:Indexing:DebounceMilliseconds", "150", "--LocalRag:Indexing:ReconciliationDispatchPollSeconds", "1"
        ]);
    }
    private static HttpClient Client(WebApplication app, string? token = null)
    {
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        var client = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = new(address), Timeout = TimeSpan.FromSeconds(30) };
        if (token is not null) client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }
    private static async Task<WorkOverview> OverviewAsync(HttpClient client, string project)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/work/overview", new WorkScopeRequest(project));
        response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<WorkOverview>())!;
    }
    private static async Task BrowserLoginAsync(HttpClient browser, string token)
    {
        var page = await browser.GetStringAsync("/workbench");
        browser.DefaultRequestHeaders.Add("Origin", browser.BaseAddress!.GetLeftPart(UriPartial.Authority));
        browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", Csrf(page));
        (await browser.PostAsJsonAsync("/manage/session", new { token })).EnsureSuccessStatusCode();
        page = await browser.GetStringAsync("/workbench");
        browser.DefaultRequestHeaders.Remove("X-CSRF-TOKEN"); browser.DefaultRequestHeaders.Add("X-CSRF-TOKEN", Csrf(page));
    }
    private static string Csrf(string html) => Regex.Match(html, "name=\"csrf-token\" content=\"([^\"]+)\"", RegexOptions.CultureInvariant).Groups[1].Value;
    private static async Task UntilAsync(Func<Task<bool>> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        while (!await condition()) await Task.Delay(200, timeout.Token);
    }
}
