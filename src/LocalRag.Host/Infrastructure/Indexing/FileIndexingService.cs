using System.Security.Cryptography;
using System.Text;
using LocalRag.Application;
using LocalRag.Configuration;
using LocalRag.Domain;
using LocalRag.Infrastructure.Diagnostics;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;
using Microsoft.Extensions.Options;

namespace LocalRag.Infrastructure.Indexing;

/// <summary>Extracts, chunks, embeds, and persists one eligible file.</summary>
public sealed class FileIndexingService(
    IIndexStateStore indexState,
    IEmbeddingService embeddings,
    IChunker chunker,
    IVectorStore vectors,
    ContentExtractionService contentExtraction,
    IOptions<LocalRagOptions> options,
    OperationalMetrics metrics,
    IReconciliationStore? reconciliations = null,
    SmartMarkdownParser? workParser = null)
{
    public async Task<FileIndexingOutcome> IndexAsync(
        SourceRecord source,
        string path,
        string relativePath,
        FileInfo info,
        CancellationToken cancellationToken,
        bool forceContentProcessing = false,
        ReconciliationLease? lease = null)
    {
        var writeIntents = indexState as IVectorWriteIntentStore ??
            throw new InvalidOperationException("Index state must support durable vector write intents before indexing.");
        var existingFile = await indexState.GetFileAsync(source.SourceId, relativePath, cancellationToken);
        var workStore = indexState as SqliteIndexStateStore;
        var markdown = SmartMarkdownParser.Supports(path) && workStore is not null && options.Value.VectorStore.Provider.ToString() == "LanceDb";
        var existingWork = markdown && existingFile is not null ? await workStore!.GetWorkDocumentAsync(existingFile.FileId, cancellationToken) : null;
        var backfillWork = markdown && existingWork?.ParserVersion != SmartMarkdownParser.Version;
        if (!forceContentProcessing && !backfillWork && existingFile is not null && existingFile.SizeBytes == info.Length && existingFile.LastModifiedUtc.UtcDateTime == info.LastWriteTimeUtc)
        {
            return FileIndexingOutcome.Unchanged;
        }

        var initialLength = info.Length;
        var initialWriteTime = info.LastWriteTimeUtc;
        if (existingFile is not null)
        {
            await Task.Delay(options.Value.Indexing.StabilityIntervalMilliseconds, cancellationToken);
            info.Refresh();
            if (info.Length != initialLength || info.LastWriteTimeUtc != initialWriteTime)
            {
                throw new IOException($"File '{relativePath}' changed during the configured stability interval.");
            }
        }

        WorkDocument? work = null;
        string content;
        if (markdown)
        {
            var raw = await File.ReadAllBytesAsync(path, cancellationToken);
            var identity = new IndexedFile(existingFile?.FileId ?? Hash($"{source.SourceId}\n{relativePath}"), source.SourceId,
                relativePath, "", raw.Length, new DateTimeOffset(info.LastWriteTimeUtc));
            work = (workParser ?? new SmartMarkdownParser()).Parse(identity, raw);
            // Work editing requires strict UTF-8; retrieval preserves the existing BOM-aware text reader semantics.
            var retrievalText = work.SupportedEncoding ? work.Content : DecodeLegacyText(raw);
            content = retrievalText.TrimStart('\uFEFF').Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        }
        else content = await contentExtraction.ExtractAsync(path, cancellationToken);
        var hash = Hash(content);
        if (!forceContentProcessing && existingFile?.ContentHash == hash)
        {
            var committedChunks = await indexState.GetChunksForFileAsync(existingFile.FileId, cancellationToken);
            var refreshedFile = existingFile with
            {
                SizeBytes = info.Length,
                LastModifiedUtc = new DateTimeOffset(info.LastWriteTimeUtc)
            };
            await EnsureLifecycleCurrentAsync(lease, cancellationToken);
            await EnsureRawSnapshotCurrentAsync(path, work, cancellationToken);
            if (workStore is not null) await workStore.SaveFileAndWorkAsync(refreshedFile, committedChunks, work, cancellationToken);
            else await indexState.SaveFileAndChunksAsync(refreshedFile, committedChunks, cancellationToken);
            return FileIndexingOutcome.Unchanged;
        }

        var file = new IndexedFile(
            existingFile?.FileId ?? Hash($"{source.SourceId}\n{relativePath}"), source.SourceId, relativePath, hash, info.Length, new DateTimeOffset(info.LastWriteTimeUtc));
        var previous = existingFile is null ? Array.Empty<ChunkRecord>() : await indexState.GetChunksForFileAsync(existingFile.FileId, cancellationToken);
        var chunks = chunker.Chunk(source, file, content);
        ChunkRecordValidation.Validate(
            file,
            chunks,
            Math.Min(options.Value.Chunking.MaximumTokens, options.Value.Embedding.MaximumTokens));
        var previousIds = previous.Select(chunk => chunk.ChunkId).ToHashSet(StringComparer.Ordinal);
        var toEmbed = chunks.Where(chunk => !previousIds.Contains(chunk.ChunkId)).ToArray();
        var documents = new List<VectorDocument>(toEmbed.Length);
        foreach (var chunk in toEmbed)
        {
            documents.Add(new VectorDocument(chunk, await embeddings.EmbedPassageAsync(chunk.Content, cancellationToken)));
        }
        var currentIds = chunks.Select(chunk => chunk.ChunkId).ToHashSet(StringComparer.Ordinal);
        var obsoleteIds = previous.Where(chunk => !currentIds.Contains(chunk.ChunkId)).Select(chunk => chunk.ChunkId).ToArray();
        await EnsureLifecycleCurrentAsync(lease, cancellationToken);
        await writeIntents.StageVectorWritesAsync(source.SourceId, file.FileId, documents.Select(document => document.Chunk.ChunkId).Concat(obsoleteIds).ToArray(), cancellationToken);
        await vectors.UpsertAsync(documents, cancellationToken);
        await EnsureLifecycleCurrentAsync(lease, cancellationToken);
        // Publish first so an interrupted delete can never leave a committed manifest pointing at removed vectors.
        // Obsolete IDs remain journaled after publication until their provider deletion is acknowledged.
        await EnsureRawSnapshotCurrentAsync(path, work, cancellationToken);
        if (workStore is not null) await workStore.SaveFileAndWorkAsync(file, chunks, work, cancellationToken);
        else await indexState.SaveFileAndChunksAsync(file, chunks, cancellationToken);
        await EnsureLifecycleCurrentAsync(lease, cancellationToken);
        await vectors.DeleteAsync(obsoleteIds, cancellationToken);
        await EnsureLifecycleCurrentAsync(lease, cancellationToken);
        await writeIntents.ClearPendingVectorWritesAsync(source.SourceId, obsoleteIds, cancellationToken);
        metrics.FileIndexed();
        return new FileIndexingOutcome(Changed: true, EmbeddingCount: documents.Count, UpsertCount: documents.Count);
    }

    private async Task EnsureLifecycleCurrentAsync(ReconciliationLease? lease, CancellationToken cancellationToken)
    {
        if (lease is null || reconciliations is null) return;
        if (!await reconciliations.IsLifecycleCurrentAsync(lease.SourceId, lease.LifecycleEpoch, cancellationToken))
        {
            throw new OperationCanceledException("The source lifecycle changed during reconciliation.");
        }
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    private static string DecodeLegacyText(byte[] raw)
    {
        using var stream = new MemoryStream(raw, writable: false);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static async Task EnsureRawSnapshotCurrentAsync(string path, WorkDocument? work, CancellationToken ct)
    {
        if (work is null) return;
        var current = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(path, ct))).ToLowerInvariant();
        if (!string.Equals(current, work.FileHash, StringComparison.Ordinal))
            throw new IOException("Markdown changed before its indexed snapshot could be published.");
    }
}

public sealed record FileIndexingOutcome(bool Changed, int EmbeddingCount, int UpsertCount)
{
    public static FileIndexingOutcome Unchanged { get; } = new(false, 0, 0);
}
