using System.Text.Json;
using LocalRag.Api;
using LocalRag.Application;
using LocalRag.Authentication;
using LocalRag.Configuration;
using LocalRag.Health;
using LocalRag.Infrastructure.Embeddings;
using LocalRag.Infrastructure.Diagnostics;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Management;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;
using LocalRag.Infrastructure.Weaviate;
using LocalRag.Infrastructure.VectorStore;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ModelContextProtocol.AspNetCore;


namespace LocalRag;

/// <summary>Build the production host without starting a second process; shared by the executable and integration tests.</summary>
public static class HostApplication
{
    public static WebApplication Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ApplicationName = typeof(HostApplication).Assembly.FullName });
        ConfigureLocalOverridePrecedence(builder.Configuration);
        builder.Services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<LocalRagOptions>, LocalRagOptionsValidator>();
        builder.Services.AddSingleton<Microsoft.Extensions.Options.IPostConfigureOptions<LocalRagOptions>, LocalRagOptionsCompatibilityPostConfigure>();
        builder.Services.AddOptions<LocalRagOptions>()
            .Bind(builder.Configuration.GetSection(LocalRagOptions.SectionName))
            .ValidateOnStart();
        LocalHostingPolicy.ValidateConfiguredBindings(builder.Configuration);
        var configuredOptions = builder.Configuration.GetSection(LocalRagOptions.SectionName).Get<LocalRagOptions>() ?? new LocalRagOptions();
        if (string.IsNullOrWhiteSpace(configuredOptions.Authentication.Token))
        {
            throw new InvalidOperationException("LocalRag:Authentication:Token must be supplied by the extension or local host configuration.");
        }
        builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 1_048_576);

        var keyProtection = builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(Environment.ExpandEnvironmentVariables(configuredOptions.DataDirectory), "browser-keys")))
            .SetApplicationName("LocalRag.Manager");
        if (OperatingSystem.IsWindows()) keyProtection.ProtectKeysWithDpapi();
        builder.Services.AddRazorPages(options =>
        {
            options.Conventions.AddPageRoute("/Manage", "/workbench");
            options.Conventions.AddPageRoute("/Manage", "/");
        });
        builder.Services.AddSingleton<BrowserLaunchTicketStore>();
        builder.Services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        builder.Services.AddCatalogServices();
        builder.Services.AddSingleton<SourceIndexingStateStore>();
        builder.Services.AddSingleton<SourceLifecycleService>();
        builder.Services.AddSingleton<SqliteDatabase>();
        builder.Services.AddSingleton<HostMaintenanceCoordinator>();
        builder.Services.AddSingleton<ManagementConfirmationStore>();
        builder.Services.AddSingleton<InstallationOwnershipStore>();
        builder.Services.AddSingleton<ResetStateStore>();
        builder.Services.AddSingleton<SqliteSourceRegistry>();
        builder.Services.AddSingleton<ISourceRegistry>(services => services.GetRequiredService<SqliteSourceRegistry>());
        builder.Services.AddSingleton<SqliteIndexStateStore>();
        builder.Services.AddSingleton<IIndexStateStore>(services => services.GetRequiredService<SqliteIndexStateStore>());
        builder.Services.AddSingleton<SqliteVectorStoreIdentityStore>();
        builder.Services.AddSingleton<IVectorStoreIdentityStore>(services => services.GetRequiredService<SqliteVectorStoreIdentityStore>());
        builder.Services.AddSingleton<ChunkProfileOperationGate>();
        builder.Services.AddSingleton<IChunkProfileOperationGate>(services => services.GetRequiredService<ChunkProfileOperationGate>());
        builder.Services.AddSingleton<SqliteChunkProfileStateStore>(services => new SqliteChunkProfileStateStore(
            services.GetRequiredService<SqliteDatabase>(),
            services.GetRequiredService<IChunkProfileOperationGate>()));
        builder.Services.AddSingleton<IChunkProfileStateStore>(services => services.GetRequiredService<SqliteChunkProfileStateStore>());
        builder.Services.AddSingleton<IContentExtractor, PlainTextContentExtractor>();
        builder.Services.AddSingleton<IContentExtractor, WordDocumentContentExtractor>();
        builder.Services.AddSingleton<IPdfOcrService, TesseractPdfOcrService>();
        builder.Services.AddSingleton<IContentExtractor, PdfContentExtractor>();
        builder.Services.AddSingleton<ContentExtractionService>();
        builder.Services.AddSingleton<FilePolicy>();
        builder.Services.AddSingleton<SmartMarkdownParser>();
        builder.Services.AddSingleton<WorkService>();
        builder.Services.AddSingleton<WorkConfigurationService>();
        builder.Services.AddSingleton<IStructuralChunker, CSharpStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, TypeScriptJavaScriptStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, PythonStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, MarkdownStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, JsonStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, YamlStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, TomlStructuralChunker>();
        builder.Services.AddSingleton<IStructuralChunker, XmlStructuralChunker>();
        builder.Services.AddSingleton<ChunkProfileProvider>(services => new ChunkProfileProvider(
            services.GetServices<IStructuralChunker>(),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalRagOptions>>()));
        builder.Services.AddSingleton<IChunkProfileProvider>(services => services.GetRequiredService<ChunkProfileProvider>());
        builder.Services.AddSingleton<BertWordPieceTokenizer>(services =>
        {
            var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalRagOptions>>().Value;
            var modelDirectory = Environment.ExpandEnvironmentVariables(options.Embedding.ModelDirectory);
            return new BertWordPieceTokenizer(Path.Combine(modelDirectory, "vocab.txt"));
        });
        builder.Services.AddSingleton<IChunkTokenCounter>(services => new DeferredChunkTokenCounter(() => services.GetRequiredService<BertWordPieceTokenizer>()));
        builder.Services.AddSingleton<GenericChunker>(services => new GenericChunker(
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalRagOptions>>(),
            services.GetRequiredService<IChunkProfileProvider>(),
            services.GetRequiredService<IChunkTokenCounter>()));
        builder.Services.AddSingleton<IChunker>(services => new CompositeChunker(
            services.GetServices<IStructuralChunker>(),
            services.GetRequiredService<GenericChunker>(),
            services.GetRequiredService<IChunkProfileProvider>(),
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalRagOptions>>(),
            services.GetRequiredService<IChunkTokenCounter>(),
            services.GetRequiredService<ILogger<CompositeChunker>>()));
        builder.Services.AddSingleton<FileIndexingService>();
        builder.Services.AddSingleton<BgeOnnxEmbeddingService>(services => new BgeOnnxEmbeddingService(
            services.GetRequiredService<Microsoft.Extensions.Options.IOptions<LocalRagOptions>>()));
        builder.Services.AddSingleton<IEmbeddingService>(services => services.GetRequiredService<BgeOnnxEmbeddingService>());
        builder.Services.AddSelectedVectorStore();
        builder.Services.AddSingleton<IndexWorkChannel>();
        builder.Services.AddSingleton<OperationalMetrics>();
        builder.Services.AddSingleton<IndexJobStore>();
        builder.Services.AddSingleton<SqliteReconciliationStore>();
        builder.Services.AddSingleton<IReconciliationStore>(services => services.GetRequiredService<SqliteReconciliationStore>());
        builder.Services.AddSingleton<SourceOperationGate>();
        builder.Services.AddSingleton<ReconciliationDispatchSignal>();
        builder.Services.AddSingleton<ReconciliationScheduler>();
        builder.Services.AddSingleton<SourceWatcherRegistry>();
        builder.Services.AddSingleton<MissingSourcePolicy>();
        builder.Services.AddSingleton<IndexCoordinator>();
        builder.Services.AddSingleton<IIndexCoordinator>(services => services.GetRequiredService<IndexCoordinator>());
        builder.Services.AddSingleton<IRagSearchService, RagSearchService>();
        builder.Services.AddSingleton<ILocalRagManagementService, LocalRagManagementService>();
        builder.Services.AddHostedService<StartupInitializationService>();
        builder.Services.AddHostedService<ReconciliationDispatcher>();
        builder.Services.AddHostedService<IndexWorker>();
        builder.Services.AddHostedService<ReconciliationService>();
        builder.Services.AddHealthChecks()
            .AddCheck<SqliteHealthCheck>("sqlite", failureStatus: HealthStatus.Unhealthy)
            .AddCheck<VectorStoreHealthCheck>("vector-store", failureStatus: HealthStatus.Degraded)
            .AddCheck<MaintenanceHealthCheck>("maintenance", failureStatus: HealthStatus.Unhealthy)
            .AddCheck<EmbeddingAssetsHealthCheck>("embedding-assets", failureStatus: HealthStatus.Degraded);
        builder.Services.AddManagerSecurity();
        builder.Services.AddMcpServer()
            .WithHttpTransport(options =>
            {
                options.Stateless = true;
                options.ConfigureSessionOptions = (context, serverOptions, _) =>
                {
                    var management = context.Request.Path.StartsWithSegments("/management/mcp");
                    string[] allowedNames = management
                        ? ["rag_index", "rag_remove_index", "rag_reset"]
                        : configuredOptions.VectorStore.Provider.ToString() == "LanceDb"
                            ? ["rag_search", "rag_get_chunk", "rag_list_sources", "rag_get_source_status", "work_get_overview", "work_list_items", "work_get_item"]
                            : ["rag_search", "rag_get_chunk", "rag_list_sources", "rag_get_source_status"];
                    serverOptions.ToolCollection =
                    [
                        .. (serverOptions.ToolCollection ?? []).Where(tool =>
                            allowedNames.Contains(tool.ProtocolTool.Name, StringComparer.Ordinal))
                    ];
                    return Task.CompletedTask;
                };
            })
            .WithTools<RagMcpTools>()
            .WithTools<WorkMcpTools>()
            .WithTools<RagManagementMcpTools>();

        var app = builder.Build();
        app.Use(async (context, next) =>
        {
            if (!LocalHostingPolicy.IsLoopbackRequest(context))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsync("Only loopback Host headers are accepted.");
                return;
            }
            await next();
        });
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseManagerSecurity();
        app.UseStaticFiles();
        app.MapRazorPages();

        app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Name is "sqlite" or "vector-store" or "embedding-assets" or "maintenance",
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] = StatusCodes.Status200OK,
                [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
            },
            ResponseWriter = async (context, report) =>
            {
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    status = report.Status.ToString(),
                    checks = report.Entries.ToDictionary(entry => entry.Key, entry => new { status = entry.Value.Status.ToString(), description = entry.Value.Description })
                }));
            }
        });

        var api = app.MapGroup("/api/v1").RequireAuthorization();
        var managementApi = app.MapGroup("/api/v1/management")
            .RequireAuthorization(ManagementTokenAuthenticationHandler.PolicyName);
        api.MapCatalogEndpoints();
        api.MapWorkEndpoints();
        app.MapManagerEndpoints(api, managementApi);
        app.MapGet("/metrics", (OperationalMetrics metrics) => Results.Ok(metrics.Snapshot())).RequireAuthorization();
        api.MapPost("/sources", async (RegisterSourceRequest request, SourceCatalogService catalog, IReconciliationStore reconciliations, HostMaintenanceCoordinator maintenance, CancellationToken cancellationToken) =>
        {
            var operational = maintenance.TryAcquireOperational(cancellationToken);
            if (operational is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            await using var lease = operational;
            try
            {
                var registration = await catalog.RegisterLegacyAsync(request.RootPath, request.DisplayName, lease.CancellationToken);
                var source = registration.Source;
                return Results.Created($"/api/v1/sources/{source.SourceId}", source.ToResponse(await reconciliations.GetAsync(source.SourceId, lease.CancellationToken)));
            }
            catch (ArgumentException error) { return Results.BadRequest(new { error = error.Message }); }
            catch (InvalidOperationException error) { return Results.Conflict(new { error = error.Message }); }
        });
        api.MapGet("/sources", async (ISourceRegistry sources, IReconciliationStore reconciliations, CancellationToken cancellationToken) =>
        {
            var recoveryBySource = (await reconciliations.ListAsync(cancellationToken))
                .ToDictionary(recovery => recovery.SourceId, StringComparer.Ordinal);
            return (await sources.ListAsync(cancellationToken))
                .Select(source => source.ToResponse(recoveryBySource.GetValueOrDefault(source.SourceId)));
        });
        api.MapGet("/sources/{sourceId}", async (string sourceId, ISourceRegistry sources, IReconciliationStore reconciliations, CancellationToken cancellationToken) =>
            await sources.GetAsync(sourceId, cancellationToken) is { } source
                ? Results.Ok(source.ToResponse(await reconciliations.GetAsync(sourceId, cancellationToken)))
                : Results.NotFound());
        api.MapGet("/sources/{sourceId}/status", async (string sourceId, ISourceRegistry sources, IReconciliationStore reconciliations, CancellationToken cancellationToken) =>
            await sources.GetAsync(sourceId, cancellationToken) is { } source
                ? Results.Ok(source.ToResponse(await reconciliations.GetAsync(sourceId, cancellationToken)))
                : Results.NotFound());
        api.MapDelete("/sources/{sourceId}", async (string sourceId, ISourceRegistry sources, IIndexCoordinator coordinator, HostMaintenanceCoordinator maintenance, CancellationToken cancellationToken) =>
        {
            var operational = maintenance.TryAcquireOperational(cancellationToken);
            if (operational is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
            await using var lease = operational;
            if (await sources.GetAsync(sourceId, lease.CancellationToken) is null) return Results.NotFound();
            await coordinator.RemoveSourceAsync(sourceId, lease.CancellationToken);
            return Results.NoContent();
        });
        api.MapPost("/sources/{sourceId}/reindex", async (string sourceId, ISourceRegistry sources, IIndexCoordinator coordinator, CancellationToken cancellationToken) =>
        {
            if (await sources.GetAsync(sourceId, cancellationToken) is null) return Results.NotFound();
            try { await coordinator.ReindexAsync(sourceId, cancellationToken); }
            catch (InvalidOperationException error) { return Results.Conflict(new { error = error.Message }); }
            return Results.Accepted($"/api/v1/sources/{sourceId}/status");
        });
        api.MapPost("/search", async (SearchApiRequest request, IRagSearchService search, CancellationToken cancellationToken) =>
            await SearchEndpoints.ExecuteAsync(request, search, cancellationToken));
        api.MapGet("/chunks/{chunkId}", async (string chunkId, IRagSearchService search, CancellationToken cancellationToken) =>
            await search.GetChunkAsync(chunkId, cancellationToken) is { } chunk ? Results.Ok(chunk) : Results.NotFound());

        app.MapMcp("/mcp").RequireAuthorization();
        app.MapMcp("/management/mcp").RequireAuthorization(ManagementTokenAuthenticationHandler.PolicyName);
        managementApi.MapPost("/index", async (
            ManagementIndexRequest request,
            ILocalRagManagementService management,
            CancellationToken cancellationToken) =>
            Results.Ok(await management.IndexAsync(request.RootPath, request.DisplayName, "local-management", cancellationToken)));
        managementApi.MapPost("/remove-index", async (
            ManagementRemoveRequest request,
            ILocalRagManagementService management,
            CancellationToken cancellationToken) =>
            Results.Ok(await management.RemoveAsync(request.RootPath, request.ConfirmationToken, "local-management", cancellationToken)));
        managementApi.MapPost("/reset", async (
            ManagementResetRequest request,
            ILocalRagManagementService management,
            CancellationToken cancellationToken) =>
            Results.Ok(await management.ResetAsync(request.ConfirmationToken, "local-management", cancellationToken)));
        return app;


    }

    static void ConfigureLocalOverridePrecedence(ConfigurationManager configuration)
    {
        var lateSources = configuration.Sources.Where(source => source is Microsoft.Extensions.Configuration.EnvironmentVariables.EnvironmentVariablesConfigurationSource || source is Microsoft.Extensions.Configuration.CommandLine.CommandLineConfigurationSource).ToArray();
        foreach (var source in lateSources) configuration.Sources.Remove(source);
        configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
        foreach (var source in lateSources) configuration.Sources.Add(source);
    }

}
