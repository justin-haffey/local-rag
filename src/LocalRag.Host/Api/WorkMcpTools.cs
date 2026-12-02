using System.ComponentModel;
using LocalRag.Application;
using LocalRag.Domain;
using ModelContextProtocol.Server;

namespace LocalRag.Api;

[McpServerToolType]
public sealed class WorkMcpTools(WorkService work)
{
    [McpServerTool(Name = "work_get_overview"), Description("Get exact work totals grouped by kind, file and named list for an explicit project, including source freshness and excluded-source diagnostics. Read-only.")]
    public Task<WorkOverview> GetOverview(
        [Description("Existing absolute project root; separate checkouts have separate scope.")] string projectRoot,
        [Description("Optional explicit source IDs; omitted selects only project-owned local sources, [] selects none, global sources require explicit selection.")] string[]? sourceIds = null,
        [Description("Optional complete .localrag.json content; cannot be combined with sourceIds.")] string? projectConfiguration = null,
        CancellationToken cancellationToken = default) => work.GetOverviewAsync(new(projectRoot, sourceIds, projectConfiguration), cancellationToken);

    [McpServerTool(Name = "work_list_items"), Description("List exact project work items with deterministic pagination and kind/state/list/path/text filters. Checked tasks do not imply verified or approved features. Read-only.")]
    public Task<WorkItemsResponse> ListItems(string projectRoot, string[]? sourceIds = null, string? projectConfiguration = null,
        string? kind = null, string? state = null, string? listName = null, string? pathPrefix = null, string? text = null,
        int offset = 0, int limit = 50, CancellationToken cancellationToken = default) =>
        work.ListItemsAsync(new(projectRoot, sourceIds, projectConfiguration, kind, state, listName, pathPrefix, text, offset, limit), cancellationToken);

    [McpServerTool(Name = "work_get_item"), Description("Get a current project work item by its source-bound ID with exact Markdown, document metadata, relationships and evidence declarations. Read-only.")]
    public Task<WorkItemResponse?> GetItem(string projectRoot, string itemId, string[]? sourceIds = null,
        string? projectConfiguration = null, CancellationToken cancellationToken = default) =>
        work.GetItemAsync(new(projectRoot, itemId, sourceIds, projectConfiguration), cancellationToken);
}
