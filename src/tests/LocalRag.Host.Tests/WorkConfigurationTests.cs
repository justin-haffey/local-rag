using System.Diagnostics;
using System.Text;
using LocalRag.Application;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class WorkConfigurationTests
{
    [Theory]
    [InlineData("TODO.md", "docs/TODO.md", true)]
    [InlineData("plans/*.md", "plans/one.md", true)]
    [InlineData("plans/*.md", "plans/deep/one.md", false)]
    [InlineData("plans/**/*.md", "plans/one.md", true)]
    [InlineData("plans/**/*.md", "plans/deep/one.md", true)]
    [InlineData("**/TASK?.markdown", "TASK1.markdown", true)]
    [InlineData("**/TASK?.markdown", "Deep/TASK2.markdown", true)]
    [InlineData("**/TASK?.markdown", "TASK22.markdown", false)]
    [InlineData("plans/**", "plans/deep/TASKS.md", true)]
    [InlineData("TODO.md", "TODO.txt", false)]
    public void FilePatternsHaveExplicitDepthAndMarkdownSemantics(string pattern, string path, bool expected)
    {
        var configuration = WorkConfiguration.Parse(System.Text.Json.JsonSerializer.Serialize(new { schemaVersion = 1, checklistInclude = new[] { pattern } }));
        Assert.Equal(expected, configuration.Includes(path));
        Assert.True(new WorkConfiguration().Includes("unconventional.markdown"));
        Assert.False(new WorkConfiguration(ChecklistInclude: []).Includes("TODO.md"));
        Assert.False(new WorkConfiguration(ChecklistInclude: ["*.md"], ChecklistExclude: ["archive/**"]).Includes("archive/TODO.md"));
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{\"schemaVersion\":1,\"unknown\":true}")]
    [InlineData("{\"schemaVersion\":1,\"schemaVersion\":1}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[null]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[\"../*.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[\"/docs/*.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[\"docs//*.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[\"C:*.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistInclude\":[\"ab**cd.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"checklistExclude\":[\"TODO.md\",\"todo.md\"]}")]
    [InlineData("{\"schemaVersion\":1,\"useDefaultFilenameKinds\":null}")]
    public void InvalidConfigurationNeverBroadensSelection(string content) => Assert.Throws<ArgumentException>(() => WorkConfiguration.Parse(content));

    [Fact]
    public async Task ConfigurationRoundTripPreservesRevisionAndRejectsStaleOrMalformedWrites()
    {
        var root = WorkIndexTests.Scratch();
        var service = new WorkConfigurationService();
        var absent = await service.ReadAsync(root, CancellationToken.None);
        Assert.Null(absent.Revision); Assert.Null(absent.Content);
        const string content = "{\"schemaVersion\":1,\"checklistInclude\":[],\"filenameKinds\":{\"SHOT-*.md\":\"shot\"}}";
        var saved = await service.SaveAsync(new(root, content), CancellationToken.None);
        Assert.Equal(content, saved.Content); Assert.NotNull(saved.Revision); Assert.Empty(saved.Configuration.ChecklistInclude!);
        await Assert.ThrowsAsync<CatalogConflictException>(() => service.SaveAsync(new(root, "{\"schemaVersion\":1}"), CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(new(root, "{broken", saved.Revision), CancellationToken.None));
        Assert.Equal(content, await File.ReadAllTextAsync(Path.Combine(root, ".localrag-work.json")));
        await File.WriteAllTextAsync(Path.Combine(root, ".localrag-work.json"), "{\"schemaVersion\":1,\"workspaceType\":\"external\"}");
        await Assert.ThrowsAsync<CatalogConflictException>(() => service.SaveAsync(new(root, content, saved.Revision), CancellationToken.None));
        var external = await service.ReadAsync(root, CancellationToken.None);
        Assert.Equal("external", external.Configuration.WorkspaceType);
        Assert.NotEqual(saved.Revision, external.Revision);
        await service.SaveAsync(new(root, content, external.Revision), CancellationToken.None);
        Assert.False(File.Exists(Path.Combine(root, ".localrag-work.json.lock")));
        Assert.Empty(Directory.GetFiles(root, "*.tmp"));
    }

    [Fact]
    public async Task OversizedMalformedInvalidUtf8AndLockFilesRemainUntouched()
    {
        var root = WorkIndexTests.Scratch(); var path = Path.Combine(root, ".localrag-work.json"); var service = new WorkConfigurationService();
        foreach (var bytes in new[] { Encoding.UTF8.GetBytes("{broken"), new byte[65537], new byte[] { 0xff, 0xfe } })
        {
            await File.WriteAllBytesAsync(path, bytes);
            await Assert.ThrowsAsync<ArgumentException>(() => service.ReadAsync(root, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(new(root, "{\"schemaVersion\":1}"), CancellationToken.None));
            Assert.Equal(bytes, await File.ReadAllBytesAsync(path));
        }
        await File.WriteAllTextAsync(path, "{\"schemaVersion\":1}");
        var snapshot = await service.ReadAsync(root, CancellationToken.None);
        await File.WriteAllTextAsync(path + ".lock", "existing lock must not be truncated");
        await Assert.ThrowsAsync<IOException>(() => service.SaveAsync(new(root, "{\"schemaVersion\":1}", snapshot.Revision), CancellationToken.None));
        Assert.Equal("existing lock must not be truncated", await File.ReadAllTextAsync(path + ".lock"));
    }

    [Fact]
    public async Task ProjectReparseTraversalCannotReadOrWriteOutsideTheSelectedRoot()
    {
        var root = WorkIndexTests.Scratch(); var outside = Path.Combine(root, "outside"); Directory.CreateDirectory(outside);
        var target = Path.Combine(outside, ".localrag-work.json"); await File.WriteAllTextAsync(target, "{\"schemaVersion\":1}");
        var link = Path.Combine(root, "linked-project");
        if (OperatingSystem.IsWindows())
        {
            using var process = new Process { StartInfo = new("cmd.exe") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true } };
            foreach (var argument in new[] { "/d", "/c", "mklink", "/J", link, outside }) process.StartInfo.ArgumentList.Add(argument);
            Assert.True(process.Start()); await process.WaitForExitAsync(); Assert.Equal(0, process.ExitCode);
        }
        else Directory.CreateSymbolicLink(link, outside);
        var service = new WorkConfigurationService();
        await Assert.ThrowsAsync<ArgumentException>(() => service.ReadAsync(link, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => service.SaveAsync(new(link, "{\"schemaVersion\":1}"), CancellationToken.None));
        Assert.Equal("{\"schemaVersion\":1}", await File.ReadAllTextAsync(target));
    }
}
