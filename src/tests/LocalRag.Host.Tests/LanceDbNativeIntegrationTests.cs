using LocalRag.Domain;
using LocalRag.Infrastructure.LanceDb;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class LanceDbNativeIntegrationTests
{
    [Fact]
    [Trait("Category", "NativeIntegration")]
    public void ManagedAbiPerformsCrudSearchOptimizeOwnershipAndReset()
    {
        var manifest = Environment.GetEnvironmentVariable("LOCALRAG_LANCEDB_NATIVE_MANIFEST");
        if (string.IsNullOrWhiteSpace(manifest)) return;
        Assert.True(File.Exists(manifest), $"Native manifest was not found: {manifest}");
        var root = Path.Combine(Path.GetTempPath(), "localrag-managed-native-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            using var api = new LanceDbNativeApi(manifest);
            using var database = api.Open(root, "rag_chunks_v1", "managed-integration-owner");
            var codec = new LanceDbIpcCodec();
            api.EnsureReady(database, CancellationToken.None);
            api.Upsert(database, codec.EncodeDocuments([Document()]), CancellationToken.None);
            api.Optimize(database, CancellationToken.None);

            var resultBytes = api.Search(
                database,
                new LanceDbSearchWireRequest(
                    "embedded database",
                    "csharp",
                    "src/",
                    codec.EncodeChunkIds(["source-1"]),
                    Vector(),
                    5,
                    0.65f,
                    0),
                CancellationToken.None);
            var result = Assert.Single(codec.DecodeResults(resultBytes));
            Assert.Equal("chunk-1", result.ChunkId);
            Assert.True(api.VerifyOwnership(database, "managed-integration-owner", CancellationToken.None));
            Assert.False(api.VerifyOwnership(database, "different-owner", CancellationToken.None));

            api.DeleteChunks(database, codec.EncodeChunkIds(["chunk-1"]), CancellationToken.None);
            Assert.Empty(codec.DecodeResults(api.Search(
                database,
                new LanceDbSearchWireRequest(
                    "embedded database",
                    null,
                    null,
                    codec.EncodeChunkIds([]),
                    Vector(),
                    5,
                    1f,
                    1),
                CancellationToken.None)));
            api.ResetOwned(database, "managed-integration-owner", CancellationToken.None);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    private static VectorDocument Document() =>
        new(
            new ChunkRecord(
                "chunk-1",
                "source-1",
                "file-1",
                "src/example.cs",
                "csharp",
                "Run",
                1,
                4,
                0,
                "The embedded database can search locally.",
                "hash-1",
                8,
                "embedding-v1",
                new DateTimeOffset(2026, 7, 26, 12, 0, 0, TimeSpan.Zero),
                "symbol",
                "Example.Run",
                "symbol:Example.Run",
                "csharp",
                "1",
                "profile-1"),
            Vector());

    private static float[] Vector()
    {
        var vector = new float[LanceDbIpcCodec.VectorDimensions];
        vector[0] = 1f;
        return vector;
    }
}
