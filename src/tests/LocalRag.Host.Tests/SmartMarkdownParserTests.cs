using System.Text;
using LocalRag.Domain;
using LocalRag.Infrastructure.Processing;
using Xunit;

namespace LocalRag.Host.Tests;

public sealed class SmartMarkdownParserTests
{
    [Fact]
    public void MarkerOffsetsReferToOriginalBomCrLfAndNonAsciiBytes()
    {
        var text = "# Café 日本語\r\n\r\nChecks:\r\n- [ ] Preserve résumé bytes\r\n";
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray();
        var document = Parse(bytes);
        var task = Assert.Single(document.Items, item => item.Checked is not null);
        Assert.Equal(text, document.Content);
        Assert.Equal("Checks", task.ListName);
        Assert.Equal(4, task.StartLine);
        Assert.NotNull(task.MarkerByteOffset);
        var offset = task.MarkerByteOffset!.Value;
        Assert.Equal((byte)'[', bytes[offset - 1]);
        Assert.Equal((byte)' ', bytes[offset]);
        Assert.Equal((byte)']', bytes[offset + 1]);
        var updated = (byte[])bytes.Clone();
        updated[offset] = (byte)'x';
        var checkedTask = Assert.Single(Parse(updated).Items, item => item.Checked is not null);
        Assert.Equal(task.ItemId, checkedTask.ItemId);
        Assert.NotEqual(task.FileHash, checkedTask.FileHash);
        Assert.True(checkedTask.Checked);
    }

    [Fact]
    public void NestedListsAndMultilineTasksPreserveParentsAndHeadingAncestry()
    {
        var document = Parse("# Launch\n\n## Production\n\n- [ ] Parent\n  continuation\n  - [x] Child <!-- work:id=TASK-002 -->\n\nAcceptance criteria:\n- [ ] Sign off artwork\n");
        var tasks = document.Items.Where(item => item.Checked is not null).ToArray();
        Assert.Equal(3, tasks.Length);
        Assert.Equal("Parent\ncontinuation", tasks[0].Title);
        Assert.Equal(tasks[0].ItemId, tasks[1].ParentItemId);
        Assert.Equal("TASK-002", tasks[1].ExplicitId);
        Assert.Null(tasks[0].ExplicitId);
        Assert.Equal("Launch / Production", tasks[0].HeadingPath);
        Assert.Equal("Production", tasks[0].ListName);
        Assert.Equal("criterion", tasks[2].Kind);
        Assert.Equal("Acceptance criteria", tasks[2].ListName);
        Assert.Contains(document.Lists, list => list.ParentListId == tasks[0].ListId);
    }

    [Fact]
    public void SameNamedListsRemainSeparateInstances()
    {
        var document = Parse("# Project\n\nChecks:\n- [ ] First\n\nA paragraph.\n\nChecks:\n- [ ] Second\n");
        Assert.Equal(2, document.Lists.Count);
        Assert.All(document.Lists, list => Assert.Equal("Checks", list.Name));
        Assert.NotEqual(document.Lists[0].ListId, document.Lists[1].ListId);
    }

    [Fact]
    public void CodeQuotesHtmlAndLiteralCheckboxesDoNotBecomeTasks()
    {
        var document = Parse("# Examples\n\n```markdown\n- [ ] Fenced example\n```\n\n    - [ ] Indented example\n\n> - [ ] Quoted example\n\n<div>\n- [ ] HTML example\n</div>\n\nA literal `[ ]` marker.\n\n- [ ] Actual task\n");
        var task = Assert.Single(document.Items, item => item.Checked is not null);
        Assert.Equal("Actual task", task.Title);
    }

    [Fact]
    public void FrontMatterPreservesMetadataAndSeparateDeclarations()
    {
        var document = Parse("---\nid: FEATURE-012\ntitle: Smart work\nkind: deliverable\nstatus: review\ndue: 2026-11-02\nparent: EPIC-003\ndepends_on: [FEATURE-010, FEATURE-011]\nevidence: [evidence/report.md]\nverified: false\napproval:\n  actor: Justin\n  status: pending\ncustom:\n  channels: [print, web]\n---\n# Fallback\n\n- [x] Implemented\n");
        Assert.Empty(document.Diagnostics);
        Assert.Equal("Smart work", document.Title);
        Assert.Equal("deliverable", document.DeclaredKind);
        var entity = document.Items[0];
        Assert.Equal("review", entity.State);
        Assert.Equal("false", entity.Verification);
        Assert.Contains("pending", entity.Approval!);
        Assert.Equal(4, entity.Relationships.Count);
        Assert.Equal(2, document.Metadata["custom"].GetProperty("channels").GetArrayLength());
        var task = Assert.Single(document.Items, item => item.Checked is not null);
        Assert.True(task.Checked);
        Assert.Null(task.Verification);
        Assert.Null(task.Approval);
    }

    [Theory]
    [InlineData("title: [unfinished")]
    [InlineData("title: First\ntitle: Second")]
    [InlineData("title: First\nTITLE: Second")]
    [InlineData("title: &name First\nname: *name")]
    [InlineData("title: !custom First")]
    public void MalformedOrAmbiguousMetadataProducesDiagnosticAndDisablesEdits(string yaml)
    {
        var document = Parse("---\n" + yaml + "\n---\n\n- [ ] Retained visible task\n");
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "invalid-front-matter");
        Assert.All(document.Items, item => Assert.False(item.CanToggle));
    }

    [Fact]
    public void InvalidTypedValuesAndDatesAreExplicitDiagnostics()
    {
        var document = Parse("---\nid: 42\nkind: [feature]\ndue: tomorrow\n---\n- [ ] Task\n");
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "invalid-metadata");
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "invalid-date");
        Assert.All(document.Items, item => Assert.False(item.CanToggle));
    }

    [Fact]
    public void UnclosedMetadataDoesNotLeakYamlListsIntoTasks()
    {
        var document = Parse("---\ntitle: Missing end\n- [ ] Not a task\n");
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "invalid-front-matter");
        Assert.DoesNotContain(document.Items, item => item.Checked is not null);
    }

    [Fact]
    public void DuplicateExplicitIdsCannotBeEdited()
    {
        var document = Parse("# Tasks\n- [ ] First <!-- work:id=TASK-001 -->\n- [ ] Second <!-- work:id=TASK-001 -->\n");
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "duplicate-id");
        Assert.All(document.Items, item => Assert.False(item.CanToggle));
    }

    [Theory]
    [InlineData("FEATURE-001.md", "feature")]
    [InlineData("BRIEF.md", "brief")]
    [InlineData("CAMPAIGN-002.md", "campaign")]
    [InlineData("RUNBOOK.md", "runbook")]
    [InlineData("CHECKLIST.md", "checklist")]
    [InlineData("custom.md", "document")]
    public void FilenameDefaultsSupportSoftwareCreativeAndOperations(string path, string kind)
    {
        var document = Parse(Encoding.UTF8.GetBytes("# Title\n"), path);
        Assert.Equal(kind, document.Items[0].Kind);
        Assert.Null(document.DeclaredKind);
    }

    [Fact]
    public void CollectionOnlyCreatesEntitiesForExplicitlyIdentifiedHeadings()
    {
        var document = Parse(Encoding.UTF8.GetBytes("# Features\n\n## FEATURE-001 First feature\n- [ ] Build it\n\n## Notes\nA paragraph\n"), "FEATURES.md");
        var feature = Assert.Single(document.Items, item => item.ExplicitId == "FEATURE-001");
        Assert.Equal("feature", feature.Kind);
        Assert.Equal(feature.ItemId, Assert.Single(document.Items, item => item.Checked is not null).ParentItemId);
        Assert.DoesNotContain(document.Items, item => item.Title == "Notes");
    }

    [Fact]
    public void GenericFilenameRetainsIdentifiedHeadingCandidatesForQueryTimeConventions()
    {
        var document = Parse(Encoding.UTF8.GetBytes("# Roadmap\n\n## FEATURE-001 First feature\n- [ ] Build it\n"), "ROADMAP.md");
        var candidate = Assert.Single(document.Items, item => item.ExplicitId == "FEATURE-001");
        Assert.Equal("entry", candidate.Kind);
        Assert.Equal("document", candidate.DocumentKind);
        Assert.Equal(candidate.ItemId, Assert.Single(document.Items, item => item.Checked is not null).ParentItemId);
        Assert.True(SmartMarkdownParser.IsCollectionKind("features"));
        Assert.Equal("brief", SmartMarkdownParser.EntryKind("briefs"));
    }

    [Fact]
    public void UnsupportedEncodingProducesNoActionableRecords()
    {
        var document = Parse(new byte[] { 0xff, 0xfe, 0x2d, 0x00, 0x20, 0x00 });
        Assert.False(document.SupportedEncoding);
        Assert.Empty(document.Items);
        Assert.Contains(document.Diagnostics, diagnostic => diagnostic.Code == "unsupported-encoding");
    }

    [Fact]
    public void IdentityIsSourceBoundAndStableForExplicitIdsAcrossRename()
    {
        const string content = "---\nid: BRIEF-010\n---\n- [ ] Produce art <!-- work:id=TASK-010 -->\n";
        var bytes = Encoding.UTF8.GetBytes(content);
        var first = Parse(bytes, "BRIEF.md");
        var renamed = Parse(bytes, "renamed.md");
        Assert.Equal(first.DocumentId, renamed.DocumentId);
        Assert.Equal(first.Items[1].ItemId, renamed.Items[1].ItemId);
        var other = new SmartMarkdownParser().Parse(File("BRIEF.md") with { SourceId = "other-source" }, bytes);
        Assert.NotEqual(first.DocumentId, other.DocumentId);
    }

    private static WorkDocument Parse(string content) => Parse(Encoding.UTF8.GetBytes(content));
    private static WorkDocument Parse(byte[] bytes, string path = "TASKS.md") => new SmartMarkdownParser().Parse(File(path), bytes);
    private static IndexedFile File(string path) => new("fixture-file", "fixture-source", path, "normalized-hash", 0, DateTimeOffset.UnixEpoch);
}
