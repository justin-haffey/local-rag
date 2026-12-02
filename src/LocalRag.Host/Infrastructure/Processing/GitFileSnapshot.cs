using System.Diagnostics;
using System.Text;

namespace LocalRag.Infrastructure.Processing;

/// <summary>One authoritative Git eligibility listing per scan, including nested ignore rules and tracked files.</summary>
public static class GitFileSnapshot
{
    public static async Task<IReadOnlyList<string>?> ReadAsync(string sourceRoot, CancellationToken ct)
    {
        var directory = new DirectoryInfo(sourceRoot);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, ".git")) && !File.Exists(Path.Combine(directory.FullName, ".git"))) directory = directory.Parent;
        if (directory is null) return null;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = sourceRoot, UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var argument in new[] { "-c", "core.quotepath=false", "ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", "." }) start.ArgumentList.Add(argument);
        using var process = new Process { StartInfo = start };
        var started = false;
        try
        {
            if (!process.Start()) throw new IOException("Git eligibility discovery could not start.");
            started = true;
            var stdout = ReadBoundedAsync(process.StandardOutput, timeout.Token);
            var stderr = ReadBoundedAsync(process.StandardError, timeout.Token);
            await Task.WhenAll(stdout, stderr, process.WaitForExitAsync(timeout.Token));
            if (process.ExitCode != 0) throw new IOException("Git eligibility discovery failed; the previous index is retained.");
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(sourceRoot));
            var paths = new List<string>();
            foreach (var relative in (await stdout).Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
            {
                var full = Path.GetFullPath(Path.Combine(root, relative));
                if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Git returned a path outside the registered source.");
                if (File.Exists(full)) paths.Add(full);
            }
            return paths;
        }
        catch (Exception exception) when (exception is System.ComponentModel.Win32Exception or OperationCanceledException)
        {
            if (!ct.IsCancellationRequested) throw new IOException("Git eligibility discovery is unavailable or timed out; the previous index is retained.", exception);
            throw;
        }
        finally
        {
            if (started && !process.HasExited) process.Kill(entireProcessTree: true);
        }
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationToken ct)
    {
        var result = new StringBuilder();
        var buffer = new char[4096];
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), ct)) != 0)
        {
            if (result.Length + count > 16 * 1024 * 1024) throw new IOException("Git eligibility output exceeded the supported scan bound.");
            result.Append(buffer, 0, count);
        }
        return result.ToString();
    }
}
