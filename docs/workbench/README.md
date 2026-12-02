# LocalGhost Workbench

The Workbench combines project work and local knowledge in one portal. Open `/workbench` (or the compatible `/manage` address) on the running host. Overview, Work, Search, Knowledge bases, Project, and System are keyboard-accessible tabs.

Overview is the project dashboard. Select a project card, then expand a task-list card to see its tasks, nested subtasks and checkbox progress. Click a task title for source context, or toggle its checkbox to update Markdown. Lists retain source/file captions, and equally named lists in different files stay separate. Nested task lists appear beneath their parent task; every checkbox contributes once to progress, including acceptance criteria. Work remains the detailed explorer for filters and pagination.

Dashboard loading is bounded to the first 2,000 indexed work items per project. A visible notice identifies this limit, counts based on loaded items, or excluded sources; use Work filters to reach additional items. Cross-page source generation or document hash changes reject the dashboard snapshot and require refresh. Project cards select local project sources; global references require explicit selection through Source selection.

The work add-on currently supports **embedded LanceDB only**. Existing retrieval remains available with its configured provider. Work refresh runs through the same reconciliation pipeline as retrieval, so unavailable embedding or vector services can delay work updates. The portal reports excluded sources and partial counts instead of presenting an incomplete scan as a finished project.

## Start with a project

Folder fields support both typing/pasting and **Browse folders…**. The folder dialog browses the local host's drives and directories, supports parent navigation and typed network paths, and fills the field that opened it when you choose **Select this folder**. Cancel leaves that field untouched. Choosing a workspace folder updates the selection; use **Open workspace** to load it. Browse controls also appear for source folders, owning project folders and the Project configuration destination.

For this workspace, an empty field starts browsing at `C:\Users\justin\Source\Organizations\Ghostworx\`. A typed or selected path takes precedence; **Drives** always returns to drive selection. If the session expires, the picker offers **Sign in and continue browsing** inside the dialog. Signing in refreshes session protection and retries the current path without reloading the page or clearing the destination fields. Credentials are not saved by the picker.

1. To index only selected child folders, use **Project → Read chosen project → Set up indexed folders**, add folders, then **Preview folder changes → Apply folders and save**. The workspace remains one project. Alternatively, add individual sources in **Knowledge bases**, choose **Local**, and supply the same owning project folder.
2. In **Overview** or **Work**, choose that project folder and select **Open workspace**.
3. Optionally select global references under **Source selection**. They are excluded by default.
4. A saved version-two `.localrag.json` is honored when opening that exact project with default Work scope. For an explicitly loaded draft or version-one source-ID selection, read the same project in **Project**, then enable **Use the configuration loaded in the Project tab**. See [folder configuration and migration](../project-configuration/README.md).

An empty selection stays empty. Invalid source IDs, a foreign local source, or an invalid project configuration never broaden the selection. Separate checkout roots are separate projects. Local/global scope is a usage convention, not a separate authorization boundary.

## Write ordinary Markdown

```markdown
---
id: BRIEF-001
title: Autumn launch
kind: brief
description: Create the artwork and handoff for the autumn campaign.
status: review
parent: CAMPAIGN-001
---

## Artwork
- [ ] Prepare the cover illustration <!-- work:id=TASK-001 -->
  - [x] Collect approved references

Review:
- [ ] Review the final composition

Verification:
- [ ] Check the export dimensions
```

Headings supply list context; a plain paragraph ending in a colon immediately before a list gives it a specific name. Nested items retain their parent. Fenced/indented code and blockquotes are examples or quoted material, not actionable tasks.

Front matter accepts document identity, `title` (or `name`), `kind`, description, status, dates and relationship/evidence declarations. Unknown metadata remains available in the detail view. Explicit IDs support relationships; optional task IDs use `<!-- work:id=... -->`. Generated IDs describe the indexed observation and can change when the task is moved or rewritten. Duplicate IDs and malformed metadata are reported rather than silently repaired.

**Checked, verified, and approved are distinct.** A checked task records the checkbox in the source. It does not prove tests passed or a human approved a feature or deliverable. Approval and verification metadata are displayed as declarations.

## Filename conventions

Defaults recognize common work across different workspace types:

| Files | Meaning |
| --- | --- |
| `EPIC.md`, `FEATURE.md`, `PLAN.md` and their numbered forms | Project outcomes and plans |
| `TASKS.md`, `TODO.md`, `CHECKLIST.md` | Task collections |
| `REQUIREMENTS.md`, `ACCEPTANCE.md`, `VERIFICATION.md`, `TEST-PLAN.md` | Requirements, criteria and verification work |
| `DECISIONS.md`, `ADR-*.md`, `RISKS.md`, `BLOCKERS.md` | Decisions and impediments |
| `BRIEF.md`, `DELIVERABLE.md`, `CAMPAIGN.md`, `RUNBOOK.md` | Creative and operational work |
| Other Markdown | Documents and their named lists |

Use **Project → Load checklist settings** for the chosen destination project. Edit file-selection patterns, add/remove/reorder category rules, choose whether built-in categories remain a fallback, then **Save checklist settings**. Reloading prompts before discarding an unsaved draft. Save conflicts preserve your draft; reload the current file and review before retrying. The editor writes optional `.localrag-work.json` at the project root:

```json
{
  "schemaVersion": 1,
  "workspaceType": "creative",
  "checklistInclude": ["TODO.md", "plans/**/*.md", "SHOT-*.md"],
  "checklistExclude": ["archive/**", "DRAFT-*.md"],
  "useDefaultFilenameKinds": true,
  "filenameKinds": {
    "SHOT-*.md": "shot",
    "ASSET-*.md": "asset",
    "HANDOFF.md": "handoff"
  }
}
```

Category patterns in `filenameKinds` match basenames and apply in configured order. Explicit front-matter `kind` takes precedence. Set `useDefaultFilenameKinds` to false to replace the built-in filename classification: unmatched files become `document` and retain their checkboxes. Existing files that omit the new fields keep their previous behavior.

`checklistInclude` and `checklistExclude` select whole work documents, including their lists, tasks and context, consistently in the dashboard, Work explorer, detail and checkbox editing. Omitted/null includes mean all eligible Markdown; **an empty include array means no work documents**. Excludes win; omitted/null/empty excludes exclude nothing. Each list allows up to 100 distinct patterns of at most 512 characters, matched without regard to case. Basenames such as `TODO.md` match at any depth. Paths such as `plans/*.md` are relative to each source root and match one directory level; `plans/**/*.md` includes that folder and deeper descendants. `*` matches within a segment, `?` one character, and a complete `**` segment matches recursively. Use `/`, not `\`; absolute paths, traversal and regex syntax are rejected. Different selected sources use their own root for the same rule.

Conventions apply on each query, so a shared global reference can be selected and categorized differently by each project. No reembedding or scan is needed after changing rules. Eligible `.md` and `.markdown` files continue to have canonical parsed projections; these settings control their participation in project work, not the underlying ingestion or RAG search. They cannot override Git exclusions, supported file types or source selection in `.localrag.json`. Links to excluded work may become unresolved and are reported as such. Invalid conventions make work queries unavailable until the file is corrected; the web editor never silently repairs malformed configuration. Older hosts do not understand the new properties.

Configuration reads are bounded to 64 KiB. Browser saves require a cookie session, same-origin/antiforgery protection, an explicit project root and its loaded file revision. Symlink/reparse paths are rejected. A cooperating lock and revision recheck detect stale writers; an unrelated external editor racing in the interval between the final check and atomic replacement is not protected by a filesystem compare-and-swap guarantee.

## Query through MCP

The standard `/mcp` endpoint adds three read-only tools when LanceDB is selected:

| Tool | Inputs and result |
| --- | --- |
| `work_get_overview` | Required `projectRoot`; optional `sourceIds` or complete `projectConfiguration` text. Returns exact totals, groups, attention items, freshness and diagnostics. |
| `work_list_items` | Same scope plus optional `kind`, `state`, `listName`, `pathPrefix`, `text`, `offset` and `limit` (1–100). Returns deterministic pages and total matching items. |
| `work_get_item` | Same scope and required `itemId`. Returns the item, original Markdown, document metadata and related items. |

Overview, item-list and detail responses include `workConfigurationFingerprint`. Consumers combining pages must require the same fingerprint as well as source-generation/document-hash consistency. The Workbench rejects mixed-configuration snapshots and asks for refresh. Browser checkbox writes carry the displayed fingerprint and recheck selection under the source guard; excluded items or stale configurations are rejected. These additions do not add MCP writes.

Omitted source IDs select project-owned local sources. Explicit `[]` selects none. Explicit global IDs opt those references in. `sourceIds` and `projectConfiguration` are mutually exclusive. Existing `rag_*` retrieval tools and the separate management endpoint retain their roles; there is no MCP source-edit tool.

## Edit a checkbox

The Work tab can change a current task checkbox in the original UTF-8 Markdown file. It uses the browser session, same-origin protection, antiforgery token, indexed raw file hash and exact marker position. It changes only the marker byte while preserving the BOM, line endings and unrelated text.

If the file changed in another editor, the source is paused/recovering, the item is ambiguous, or the file is no longer eligible, the edit is rejected. Refresh and review the current contents before trying again. After a successful edit, the portal reports that indexing is pending; it does not claim the projection has already caught up. Open the source in your editor for other changes.

## Ignore rules and source health

For Git repositories, a reconciliation obtains Git's tracked files plus nonignored untracked files. This handles nested `.gitignore` rules and negation, including source folders below a repository root. Tracked files remain eligible under Git's normal semantics, subject to LocalGhost's hard exclusions. Nonrepository folders use the existing file policy. Git discovery failures stop the scan instead of treating an unreadable listing as deleted files.

Paused, rebuilding, failed, or incomplete sources are excluded from current work counts and identified in source coverage. Source edits, ignore changes, and reconciliation update the derived work index. The index is local metadata; the Markdown files remain authoritative.

Implementation and acceptance evidence: [FEATURE-011](../../.swe/features/011-smart-markdown-workbench/FEATURE.md).
