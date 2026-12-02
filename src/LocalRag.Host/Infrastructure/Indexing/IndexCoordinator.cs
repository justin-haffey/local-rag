using LocalRag.Application;
using LocalRag.Domain;
using LocalRag.Infrastructure.Processing;
using LocalRag.Infrastructure.Sqlite;

namespace LocalRag.Infrastructure.Indexing;

public sealed partial class IndexCoordinator(
    ISourceRegistry sources,
    IIndexStateStore indexState,
    IVectorStore vectors,
    FileIndexingService fileIndexing,
    FilePolicy filePolicy,
    SourceWatcherRegistry watchers,
    ReconciliationScheduler scheduler,
    IReconciliationStore reconciliations,
    SourceOperationGate operationGate,
    IChunkProfileProvider chunkProfile,
    IChunkProfileStateStore chunkProfiles,
    ILogger<IndexCoordinator> logger,
    SourceIndexingStateStore? indexingStates = null) : IIndexCoordinator
{
    public Task QueueInitialIndexAsync(string sourceId, CancellationToken cancellationToken) =>
        QueueAsync(sourceId, ReconciliationCause.Initial, cancellationToken);

    public Task ReindexAsync(string sourceId, CancellationToken cancellationToken) =>
        QueueAsync(sourceId, ReconciliationCause.Manual, cancellationToken);

    internal Task QueueStartupAsync(string sourceId, CancellationToken cancellationToken) =>
        QueueAsync(sourceId, ReconciliationCause.Startup, cancellationToken);

    private async Task QueueAsync(
        string sourceId,
        ReconciliationCause cause,
        CancellationToken cancellationToken)
    {
        if (indexingStates is not null && !(await indexingStates.GetAsync(sourceId, cancellationToken)).AllowsWork)
            throw new InvalidOperationException("Source is paused; resume before reindexing.");
        var existingChunks = await indexState.GetChunksForSourceAsync(sourceId, cancellationToken);
        var state = await chunkProfiles.GetOrCreateAsync(
            sourceId,
            chunkProfile.Fingerprint,
            existingChunks.Count > 0,
            cancellationToken);
        var transitionRequired = state.ActiveFingerprint != chunkProfile.Fingerprint ||
            state.Status != ChunkProfileStatus.Ready || state.PendingFingerprint is not null;
        if (transitionRequired)
        {
            await chunkProfiles.BeginTransitionAsync(sourceId, chunkProfile.Fingerprint, cancellationToken);
        }

        await scheduler.RequestAsync(
            sourceId,
            cause,
            chunkProfile.Fingerprint,
            transitionRequired,
            cancellationToken);
    }

    public async Task RemoveSourceAsync(string sourceId, CancellationToken cancellationToken)
    {
        var tombstone = await reconciliations.TombstoneAsync(sourceId, cancellationToken);
        if (tombstone is null) return;

        operationGate.CancelActive(sourceId);
        await using var removal = await operationGate.AcquireAsync(sourceId, cancellationToken);
        var current = await sources.GetAsync(sourceId, removal.CancellationToken);
        if (current is null ||
            current.LifecycleState != SourceLifecycleState.Removing ||
            current.LifecycleEpoch != tombstone.Epoch)
        {
            throw new InvalidOperationException("The source removal fence changed before cleanup completed.");
        }

        watchers.Untrack(sourceId);
        await vectors.DeleteSourceAsync(sourceId, removal.CancellationToken);
        await sources.RemoveAsync(sourceId, removal.CancellationToken);
        if (indexingStates is not null) await indexingStates.RemoveAsync(sourceId, removal.CancellationToken);
    }

    internal async Task<bool> ProcessAsync(string sourceId, CancellationToken cancellationToken)
    {
        try
        {
            await ProcessCoreAsync(sourceId, lease: null, cancellationToken);
            await sources.SetStatusAsync(sourceId, SourceStatus.Ready, null, cancellationToken);
            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return false;
        }
    }

    internal Task<ReconciliationExecutionResult> ProcessAsync(
        ReconciliationLease lease,
        CancellationToken cancellationToken) =>
        ProcessCoreAsync(lease.SourceId, lease, cancellationToken);

    private async Task<ReconciliationExecutionResult> ProcessCoreAsync(
        string sourceId,
        ReconciliationLease? lease,
        CancellationToken cancellationToken)
    {
        var source = await sources.GetAsync(sourceId, cancellationToken);
        if (source is null)
        {
            throw new ReconciliationProcessingException(ReconciliationFailureCode.Cancelled);
        }
        if (source.Status == SourceStatus.Paused || (indexingStates is not null && !(await indexingStates.GetAsync(sourceId, cancellationToken)).AllowsWork))
        {
            throw new OperationCanceledException("Paused sources cannot be reconciled.");
        }

        var forceContentProcessing = lease?.ForceContentProcessing ?? false;
        var targetFingerprint = lease?.TargetChunkProfileFingerprint;
        if (forceContentProcessing && targetFingerprint is not null)
        {
            var profileState = await chunkProfiles.GetAsync(sourceId, cancellationToken);
            if (profileState is not
                {
                    Status: ChunkProfileStatus.Ready,
                    PendingFingerprint: null
                } || profileState.ActiveFingerprint != targetFingerprint)
            {
                await chunkProfiles.BeginTransitionAsync(sourceId, targetFingerprint, cancellationToken);
            }
            else
            {
                forceContentProcessing = false;
            }
        }

        if (!Directory.Exists(source.CanonicalRootPath))
        {
            var failure = new ReconciliationFailure(ReconciliationFailureCode.SourceMissing);
            if (forceContentProcessing && targetFingerprint is not null)
            {
                await chunkProfiles.FailTransitionAsync(sourceId, targetFingerprint, failure.SafeSummary, cancellationToken);
            }
            await sources.SetStatusAsync(sourceId, SourceStatus.Degraded, MissingSourcePolicy.MissingRootMessage, cancellationToken);
            throw new ReconciliationProcessingException(failure.Code);
        }

        await sources.SetStatusAsync(sourceId, SourceStatus.Indexing, null, cancellationToken);
        try
        {
            var writeIntents = indexState as IVectorWriteIntentStore ??
                throw new InvalidOperationException("Index state must support durable vector write intents before reconciliation.");
            await EnsureLifecycleCurrentAsync(lease, cancellationToken);
            await vectors.EnsureReadyAsync(cancellationToken);
            var pendingWrites = await writeIntents.GetPendingVectorWritesAsync(sourceId, cancellationToken);
            if (pendingWrites.Count > 0)
            {
                var committedIds = (await indexState.GetChunksForSourceAsync(sourceId, cancellationToken)).Select(chunk => chunk.ChunkId).ToHashSet(StringComparer.Ordinal);
                var unmanifestedIds = pendingWrites.Select(write => write.ChunkId).Where(id => !committedIds.Contains(id)).Distinct(StringComparer.Ordinal).ToArray();
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                if (unmanifestedIds.Length > 0) await vectors.DeleteAsync(unmanifestedIds, cancellationToken);
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                // If deletion or this acknowledgement is interrupted, the durable snapshot is safe to replay.
                await writeIntents.ClearPendingVectorWritesAsync(sourceId, pendingWrites.Select(write => write.ChunkId).ToArray(), cancellationToken);
            }
            watchers.Track(source);
            var observed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var changed = 0;
            var unchanged = 0;
            var embeddings = 0;
            var upserts = 0;
            var enumeration = CreateEnumerationOptions();
            var gitFiles = await GitFileSnapshot.ReadAsync(source.CanonicalRootPath, cancellationToken);
            foreach (var path in gitFiles ?? Directory.EnumerateFiles(source.CanonicalRootPath, "*", enumeration))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var info = new FileInfo(path);
                if (!filePolicy.IsEligible(source.CanonicalRootPath, path, info)) continue;
                var relativePath = Path.GetRelativePath(source.CanonicalRootPath, path);
                // Chunk provenance uses '/' while file identities retain native separators.
                observed.Add(relativePath.Replace('\\', '/'));
                var outcome = await fileIndexing.IndexAsync(
                    source,
                    path,
                    relativePath,
                    info,
                    cancellationToken,
                    forceContentProcessing,
                    lease);
                if (outcome.Changed) changed++;
                else unchanged++;
                embeddings += outcome.EmbeddingCount;
                upserts += outcome.UpsertCount;
            }

            var deleted = 0;
            var existing = await indexState.GetChunksForSourceAsync(sourceId, cancellationToken);
            var indexedFiles = indexState is SqliteIndexStateStore sqlite
                ? await sqlite.GetFilesForSourceAsync(sourceId, cancellationToken)
                : existing.GroupBy(chunk => chunk.FileId).Select(group => new IndexedFile(group.Key, sourceId, group.First().RelativePath, "", 0, DateTimeOffset.MinValue)).ToArray();
            foreach (var removed in indexedFiles.Where(file => !observed.Contains(file.RelativePath.Replace('\\', '/'))))
            {
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                var removedIds = existing.Where(chunk => chunk.FileId == removed.FileId).Select(chunk => chunk.ChunkId).ToArray();
                await writeIntents.StageVectorWritesAsync(sourceId, removed.FileId, removedIds, cancellationToken);
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                await indexState.DeleteFileAsync(sourceId, removed.RelativePath.Replace('/', Path.DirectorySeparatorChar), cancellationToken);
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                await vectors.DeleteAsync(removedIds, cancellationToken);
                await EnsureLifecycleCurrentAsync(lease, cancellationToken);
                await writeIntents.ClearPendingVectorWritesAsync(sourceId, removedIds, cancellationToken);
                deleted++;
            }

            if (forceContentProcessing && targetFingerprint is not null)
            {
                await chunkProfiles.CompleteTransitionAsync(sourceId, targetFingerprint, cancellationToken);
            }
            if (lease is not null && !await chunkProfiles.IsQueryVisibleAsync(sourceId, cancellationToken))
            {
                throw new ReconciliationProcessingException(ReconciliationFailureCode.StateCorrupt);
            }

            return new ReconciliationExecutionResult(
                new ReconciliationResult(changed, deleted, unchanged),
                embeddings,
                upserts);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (ReconciliationProcessingException)
        {
            throw;
        }
        catch (Exception exception)
        {
            var code = Classify(exception);
            var failure = new ReconciliationFailure(code);
            LogIndexingFailed(logger, sourceId, code);
            if (forceContentProcessing && targetFingerprint is not null)
            {
                await chunkProfiles.FailTransitionAsync(sourceId, targetFingerprint, failure.SafeSummary, cancellationToken);
            }
            await sources.SetStatusAsync(sourceId, SourceStatus.Degraded, failure.SafeSummary, cancellationToken);
            throw new ReconciliationProcessingException(code, exception);
        }
    }

    private async Task EnsureLifecycleCurrentAsync(
        ReconciliationLease? lease,
        CancellationToken cancellationToken)
    {
        if (lease is null) return;
        if (!await reconciliations.IsLifecycleCurrentAsync(lease.SourceId, lease.LifecycleEpoch, cancellationToken))
        {
            throw new OperationCanceledException("The source lifecycle changed during reconciliation.");
        }
    }

    internal static EnumerationOptions CreateEnumerationOptions() => new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = false,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    private static ReconciliationFailureCode Classify(Exception exception) => exception switch
    {
        DirectoryNotFoundException => ReconciliationFailureCode.SourceMissing,
        UnauthorizedAccessException => ReconciliationFailureCode.FileUnstable,
        IOException => ReconciliationFailureCode.FileUnstable,
        HttpRequestException or TimeoutException => ReconciliationFailureCode.DependencyUnavailable,
        _ => ReconciliationFailureCode.Unexpected
    };

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "Indexing failed for source {SourceId} with {FailureCode}")]
    private static partial void LogIndexingFailed(
        ILogger logger,
        string sourceId,
        ReconciliationFailureCode failureCode);
}

internal sealed record ReconciliationExecutionResult(
    ReconciliationResult Result,
    int EmbeddingCount,
    int UpsertCount);

internal sealed class ReconciliationProcessingException : Exception
{
    public ReconciliationProcessingException(ReconciliationFailureCode code, Exception? innerException = null)
        : base(new ReconciliationFailure(code).SafeSummary, innerException)
    {
        Code = code;
    }

    public ReconciliationFailureCode Code { get; }
}
