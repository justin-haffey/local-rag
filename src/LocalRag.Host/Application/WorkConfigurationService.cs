using System.Security.Cryptography;
using System.Text;

namespace LocalRag.Application;

public sealed record WorkConfigurationRequest(string ProjectRoot, string? Content = null, string? ExpectedRevision = null);
public sealed record WorkConfigurationSnapshot(string? Content, string? Revision, WorkConfiguration Configuration);

/// <summary>Bounded, revision-guarded access to the chosen project's work conventions.</summary>
public sealed class WorkConfigurationService
{
    private static readonly UTF8Encoding Utf8 = new(false, true);

    public Task<WorkConfigurationSnapshot> ReadAsync(string projectRoot, CancellationToken ct) => ReadSnapshotAsync(projectRoot, ct);

    internal static async Task<WorkConfigurationSnapshot> ReadSnapshotAsync(string projectRoot, CancellationToken ct)
    {
        var path = ConfigPath(projectRoot);
        FileStream stream;
        try { stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, FileOptions.Asynchronous); }
        catch (FileNotFoundException) { return new(null, null, new()); }
        await using (stream)
        {
            if (stream.Length > 65536) throw new ArgumentException("Work configuration must be at most 64 KiB.");
            // Read one byte beyond the bound as well: a concurrent growing file must not allocate without limit.
            var bytes = new byte[65537];
            var length = 0;
            while (length < bytes.Length)
            {
                var read = await stream.ReadAsync(bytes.AsMemory(length), ct);
                if (read == 0) break;
                length += read;
            }
            if (length > 65536) throw new ArgumentException("Work configuration must be at most 64 KiB.");
            string content;
            try { content = Utf8.GetString(bytes, 0, length).TrimStart('\uFEFF'); }
            catch (DecoderFallbackException error) { throw new ArgumentException("Work configuration must be valid UTF-8.", error); }
            return new(content, Convert.ToHexString(SHA256.HashData(bytes.AsSpan(0, length))).ToLowerInvariant(), WorkConfiguration.Parse(content));
        }
    }

    public async Task<WorkConfigurationSnapshot> SaveAsync(WorkConfigurationRequest request, CancellationToken ct)
    {
        var content = request.Content ?? throw new ArgumentException("Work configuration content is required.");
        WorkConfiguration.Parse(content);
        var path = ConfigPath(request.ProjectRoot);
        // CreateNew never follows a pre-existing lock, including a link. The OS removes our lock on close/crash.
        await using var fileLock = new FileStream(path + ".lock", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        var previous = await ReadSnapshotAsync(request.ProjectRoot, ct);
        if (previous.Revision != request.ExpectedRevision) throw new CatalogConflictException("Work configuration changed. Reload and review your draft before saving.");
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.Asynchronous))
            {
                await output.WriteAsync(Utf8.GetBytes(content), ct);
                await output.FlushAsync(ct);
                output.Flush(flushToDisk: true);
            }
            ConfigPath(request.ProjectRoot);
            if ((await ReadSnapshotAsync(request.ProjectRoot, ct)).Revision != request.ExpectedRevision)
                throw new CatalogConflictException("Work configuration changed while saving. Reload and review your draft.");
            ct.ThrowIfCancellationRequested();
            File.Move(temporary, path, overwrite: request.ExpectedRevision is not null);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        return await ReadSnapshotAsync(request.ProjectRoot, ct);
    }

    private static string ConfigPath(string projectRoot)
    {
        if (string.IsNullOrWhiteSpace(projectRoot) || !Path.IsPathFullyQualified(projectRoot))
            throw new ArgumentException("Choose an existing absolute project root explicitly.");
        var root = new DirectoryInfo(Path.GetFullPath(projectRoot));
        for (var directory = root; directory is not null; directory = directory.Parent)
        {
            var attributes = File.GetAttributes(directory.FullName);
            if (!attributes.HasFlag(FileAttributes.Directory) || attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new ArgumentException("Work configuration paths cannot traverse symbolic links or non-directories.");
        }
        var path = Path.Combine(root.FullName, ".localrag-work.json");
        try
        {
            if ((File.GetAttributes(path) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != 0)
                throw new ArgumentException("Work configuration must be a regular file, not a symbolic link or directory.");
        }
        catch (FileNotFoundException) { }
        return path;
    }
}
