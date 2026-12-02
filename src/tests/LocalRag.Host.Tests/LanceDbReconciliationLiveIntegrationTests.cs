using LocalRag.Application;
using LocalRag.Configuration;
using LocalRag.Domain;
using LocalRag.Infrastructure.Diagnostics;
using LocalRag.Infrastructure.Embeddings;
using LocalRag.Infrastructure.Indexing;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;
using LocalRag.Infrastructure.LanceDb;
using LocalRag.Infrastructure.Management;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class LanceDbReconciliationLiveIntegrationTests
{
    [AllEnvironmentFact("LOCALRAG_LANCEDB_NATIVE_MANIFEST", "LOCALRAG_ONNX_TESTS=1")]
    public async Task OverflowRestartRecoveryConvergesRealOnnxAndLanceDbWithoutReembeddingUnchangedFiles()
    {
        var root = Path.Combine(Environment.GetEnvironmentVariable("LOCALRAG_NATIVE_RUN_DIRECTORY") ?? Path.Combine(Environment.CurrentDirectory, "artifacts", "runs", "native-recovery"), Guid.NewGuid().ToString("N"));
        var sourceRoot = Path.Combine(root, "source");
        Directory.CreateDirectory(sourceRoot);
        using var onnx = new BgeOnnxEmbeddingService(Options.Create(new LocalRagOptions()));
        SourceWatcherRegistry? watchers = null;
        var succeeded = false;
        try
        {
            await WorkIndexTests.GitAsync(root, "init");
            var options = Options.Create(new LocalRagOptions
            {
                DataDirectory = Path.Combine(root, "data"),
                Indexing = new IndexingOptions { StabilityIntervalMilliseconds = 0 },
                VectorStore = new VectorStoreOptions { Provider = VectorStoreProvider.LanceDb }
            });
            var metrics = new OperationalMetrics();
            var database = new SqliteDatabase(options);
            var sources = new SqliteSourceRegistry(database, options);
            var indexState = new SqliteIndexStateStore(database, options);
            var profileGate = new ChunkProfileOperationGate();
            var profiles = new SqliteChunkProfileStateStore(database, profileGate);
            var store = new SqliteReconciliationStore(database);
            await sources.InitializeAsync(CancellationToken.None);
            await indexState.InitializeAsync(CancellationToken.None);
            await profiles.InitializeAsync(CancellationToken.None);
            await store.InitializeAsync(CancellationToken.None);

            await File.WriteAllTextAsync(
                Path.Combine(sourceRoot, "retry.txt"),
                "Retry backoff is configured by the durable reconciliation scheduler.");
            await File.WriteAllTextAsync(
                Path.Combine(sourceRoot, "obsolete.txt"),
                "This obsolete recovery marker must be deleted from the index.");
            var source = await sources.RegisterAsync(sourceRoot, "live recovery", CancellationToken.None);
            var embeddings = new CountingEmbeddingService(onnx);
            using var ownership = new InstallationOwnershipStore(options);
            using var vectorStore = new LanceDbVectorStore(
                new LanceDbOptions { Path = Path.Combine(root, "vectors"), Table = "rag_chunks_v1", BatchSize = 100 },
                ownership, new LanceDbIpcCodec(),
                () => new LanceDbNativeApi(Environment.GetEnvironmentVariable("LOCALRAG_LANCEDB_NATIVE_MANIFEST")!));
            var extraction = new ContentExtractionService([new PlainTextContentExtractor()]);
            var profile = new ChunkProfileProvider(options);
            var scheduler = new ReconciliationScheduler(store, new IndexWorkChannel(), metrics);
            watchers = new SourceWatcherRegistry(scheduler, options, NullLogger<SourceWatcherRegistry>.Instance);
            var coordinator = new IndexCoordinator(
                sources,
                indexState,
                vectorStore,
                new FileIndexingService(
                    indexState,
                    embeddings,
                    new GenericChunker(options, profile),
                    vectorStore,
                    extraction,
                    options,
                    metrics),
                new FilePolicy(options, extraction),
                watchers,
                scheduler,
                store,
                new SourceOperationGate(),
                profile,
                profiles,
                NullLogger<IndexCoordinator>.Instance);

            await coordinator.QueueInitialIndexAsync(source.SourceId, CancellationToken.None);
            var initialLease = Assert.IsType<ReconciliationLease>(await store.TryLeaseAsync(
                source.SourceId,
                TimeSpan.FromMinutes(2),
                CancellationToken.None));
            var initial = await coordinator.ProcessAsync(initialLease, CancellationToken.None);
            Assert.Equal(2, initial.Result.ChangedFiles);
            Assert.True((await store.CompleteAsync(initialLease, initial.Result, CancellationToken.None)).Applied);

            await File.WriteAllTextAsync(
                Path.Combine(sourceRoot, "retry.txt"),
                "Durable retry recovery resumes an expired lease and converges successfully.");
            File.Delete(Path.Combine(sourceRoot, "obsolete.txt"));
            await File.WriteAllTextAsync(
                Path.Combine(sourceRoot, "created.txt"),
                "Watcher overflow recovery indexes newly created content.");
            await watchers.NotifyErrorAsync(
                source.SourceId,
                new InternalBufferOverflowException(),
                CancellationToken.None);

            var staleLease = Assert.IsType<ReconciliationLease>(await store.TryLeaseAsync(
                source.SourceId,
                TimeSpan.FromMilliseconds(1),
                CancellationToken.None));
            await Task.Delay(20);
            var restartedStore = new SqliteReconciliationStore(database);
            await restartedStore.InitializeAsync(CancellationToken.None);
            Assert.Contains(source.SourceId, await restartedStore.RecoverExpiredLeasesAsync(
                DateTimeOffset.UtcNow,
                CancellationToken.None));
            var recoveredLease = Assert.IsType<ReconciliationLease>(await restartedStore.TryLeaseAsync(
                source.SourceId,
                TimeSpan.FromMinutes(2),
                CancellationToken.None));
            Assert.NotEqual(staleLease.LeaseId, recoveredLease.LeaseId);

            embeddings.ResetPassageCalls();
            var recovery = await coordinator.ProcessAsync(recoveredLease, CancellationToken.None);
            Assert.Equal(2, recovery.Result.ChangedFiles);
            Assert.Equal(1, recovery.Result.DeletedFiles);
            Assert.True(embeddings.PassageCalls > 0);
            Assert.True((await restartedStore.CompleteAsync(
                recoveredLease,
                recovery.Result,
                CancellationToken.None)).Applied);
            Assert.False((await restartedStore.CompleteAsync(
                staleLease,
                new ReconciliationResult(99, 99, 99),
                CancellationToken.None)).Applied);

            var queryVector = await embeddings.EmbedQueryAsync("How does recovery resume after an expired lease?", CancellationToken.None);
            var results = await vectorStore.SearchAsync(
                new SearchRequest("durable retry recovery", [source.SourceId], 10),
                queryVector,
                CancellationToken.None);
            Assert.Contains(results, result => result.RelativePath == "retry.txt");
            Assert.DoesNotContain(results, result => result.RelativePath == "obsolete.txt");

            File.Move(Path.Combine(sourceRoot, "created.txt"), Path.Combine(sourceRoot, "renamed.txt"));
            await watchers.NotifyErrorAsync(source.SourceId, new InternalBufferOverflowException(), CancellationToken.None);
            var renameLease = Assert.IsType<ReconciliationLease>(await restartedStore.TryLeaseAsync(
                source.SourceId, TimeSpan.FromMinutes(2), CancellationToken.None));
            var renamed = await coordinator.ProcessAsync(renameLease, CancellationToken.None);
            Assert.Equal(1, renamed.Result.ChangedFiles);
            Assert.Equal(1, renamed.Result.DeletedFiles);
            Assert.True((await restartedStore.CompleteAsync(renameLease, renamed.Result, CancellationToken.None)).Applied);
            var renamedResults = await vectorStore.SearchAsync(
                new SearchRequest("Watcher overflow recovery", [source.SourceId], 10), queryVector, CancellationToken.None);
            Assert.Contains(renamedResults, result => result.RelativePath == "renamed.txt");
            Assert.DoesNotContain(renamedResults, result => result.RelativePath == "created.txt");

            await watchers.NotifyErrorAsync(
                source.SourceId,
                new InternalBufferOverflowException(),
                CancellationToken.None);
            var unchangedLease = Assert.IsType<ReconciliationLease>(await restartedStore.TryLeaseAsync(
                source.SourceId,
                TimeSpan.FromMinutes(2),
                CancellationToken.None));
            embeddings.ResetPassageCalls();
            var unchanged = await coordinator.ProcessAsync(unchangedLease, CancellationToken.None);
            Assert.Equal(0, unchanged.Result.ChangedFiles);
            Assert.Equal(0, unchanged.Result.DeletedFiles);
            Assert.Equal(2, unchanged.Result.UnchangedFiles);
            Assert.Equal(0, unchanged.EmbeddingCount);
            Assert.Equal(0, unchanged.UpsertCount);
            Assert.Equal(0, embeddings.PassageCalls);
            Assert.True((await restartedStore.CompleteAsync(
                unchangedLease,
                unchanged.Result,
                CancellationToken.None)).IsClean);

            var finalState = Assert.IsType<SourceReconciliation>(await restartedStore.GetAsync(
                source.SourceId,
                CancellationToken.None));
            Assert.Equal(ReconciliationState.Clean, finalState.State);
            Assert.Equal(finalState.DesiredGeneration, finalState.CompletedGeneration);
            Assert.Equal(SourceStatus.Ready, (await sources.GetAsync(source.SourceId, CancellationToken.None))?.Status);
            succeeded = true;
        }
        catch (Exception exception)
        {
            var chain = new List<object>();
            for (Exception? current = exception; current is not null; current = current.InnerException)
                chain.Add(new { type = current.GetType().FullName, message = current.Message[..Math.Min(current.Message.Length, 8192)], status = current is LanceDbNativeException native ? (int?)native.Status : null });
            var nativeManifest = Environment.GetEnvironmentVariable("LOCALRAG_LANCEDB_NATIVE_MANIFEST");
            await File.WriteAllTextAsync(Path.Combine(root, "failure-diagnostics.json"), System.Text.Json.JsonSerializer.Serialize(new
            {
                root, sourceRoot, vectorPath = Path.Combine(root, "vectors"), vectorPathLength = Path.Combine(root, "vectors").Length,
                nativeManifest, nativeManifestSha256 = nativeManifest is not null && File.Exists(nativeManifest) ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(nativeManifest))) : null,
                exceptions = chain, capturedUtc = DateTimeOffset.UtcNow, retained = true
            }));
            throw;
        }
        finally
        {
            watchers?.Dispose();
            SqliteConnection.ClearAllPools();
            if (succeeded) Directory.Delete(root, recursive: true);
        }
    }

    private sealed class CountingEmbeddingService(IEmbeddingService inner) : IEmbeddingService
    {
        public string ProfileId => inner.ProfileId;
        public int PassageCalls { get; private set; }

        public Task<IReadOnlyList<float>> EmbedQueryAsync(string input, CancellationToken cancellationToken) =>
            inner.EmbedQueryAsync(input, cancellationToken);

        public async Task<IReadOnlyList<float>> EmbedPassageAsync(string input, CancellationToken cancellationToken)
        {
            PassageCalls++;
            return await inner.EmbedPassageAsync(input, cancellationToken);
        }

        public Task ValidateAsync(CancellationToken cancellationToken) => inner.ValidateAsync(cancellationToken);

        public void ResetPassageCalls() => PassageCalls = 0;
    }
}
