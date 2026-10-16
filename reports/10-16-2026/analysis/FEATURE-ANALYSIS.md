# Named knowledge bases with workspace or global access

**Ghostworx corporate analysis | October 16, 2026**

## Recommendation and difficulty

Proceed as a **medium-to-high difficulty product change**, primarily because workspace restrictions must be enforced by the backend. Adding a name and description is easy; presenting a checkbox without trusted workspace identity would create a false privacy promise.

For the first version, use **one registered folder as one named knowledge base**, retaining the existing source ID. Do not introduce separate databases, collections, or a second indexing pipeline for each name. An aggregate knowledge base containing several folders can follow later if needed.

Assumption: **global means available across workspaces to authorized agents using the same user's Local RAG instance**. It does not mean public internet access, LAN sharing, access by every OS user, or automatic synchronization between machines. Those require a separate identity/deployment design.

Estimated implementation effort: **13–22 engineering days**, approximately **3–5 working weeks for one experienced developer with review/test support**. This is a planning range, not a delivery commitment. Confidence is medium: the reuse points are clear, but workspace identity, credential provisioning and legacy migration require product decisions. A metadata-only version is roughly 2–4 days and does **not** satisfy the requested access restriction.

## What can be reused

| Existing capability | Evidence | Consequence |
| --- | --- | --- |
| Stable source identity and display name | `SourceRecord`; `SqliteSourceRegistry.RegisterAsync` | Reuse `SourceId` and `DisplayName`; names need not become storage keys |
| Optional display name in registration | `RegisterSourceRequest`, `ManagementIndexRequest`, `rag_index` | Naming already works through backend contracts; editor does not send it |
| Selected-folder action | `extension.indexFolder` → `sourceControls.indexSelectedFolder` → `POST /api/v1/sources` | Add the form before submission, preserving cancellation and already-indexed handling |
| Shared retrieval | `RagSearchService` used by REST and MCP | One policy layer can protect both surfaces |
| Source filtering in vector APIs | `SearchRequest.SourceIds`, `IVectorStore` and both provider adapters | Restrict candidate source IDs before search; no separate vector index required |
| SQLite schema evolution | Existing lifecycle/profile/reconciliation migrations | Add metadata and policy tables without resetting indexed chunks |
| Global local installation | Shared backend endpoint, user data directory, normal bearer token | Storage already spans folders; the missing capability is selective access |

There is no description, visibility flag, workspace catalog or client-to-source grant model in the inspected code. `RagMcpTools.RagListSources` lists registered sources. `RagSearchService` defaults to all eligible sources when source IDs are omitted, and direct chunk lookup has no caller workspace input. The existing normal authentication identity is always `local-extension`.

## Proposed user experience

Right-click **Local RAG → Index Folder** opens a compact form:

| Field | Proposed behavior |
| --- | --- |
| Name | Required; prefilled with the folder name; trimmed, proposed maximum 120 characters |
| Description | Optional plain text; proposed maximum 2,000 characters |
| Checkbox | **Allow authorized agents to use this knowledge base in all workspaces**; unchecked by default |
| Workspace summary | Unchecked: show the workspace receiving access. Checked: explain same-user, same-instance global access |
| Actions | **Index** and **Cancel**; cancellation makes no registration or indexing request |

If the folder is already registered, offer **Edit knowledge base** or **Grant this workspace access** when the administrator has permission. Do not create a duplicate source or silently widen its scope. Names and descriptions can change without re-embedding content.

A VS Code webview can provide the exact combined text fields and checkbox. Its standard panel is an editor surface, not an OS modal popup. A sequence of native input/selection prompts is a smaller alternative but changes the requested single-form interaction. Recommend a small webview form, with focus/keyboard support, a restrictive content policy and validated messages. [VS Code webview documentation](https://code.visualstudio.com/api/extension-guides/webview).

For a single folder, bind access to its registered workspace identity. For a saved multi-root workspace, use one stable workspace identity with explicit root membership. For an unsaved multi-root workspace, require selection of the intended root or saving the workspace before granting workspace-wide access. An empty editor window should not silently create a global source.

## Proposed model and enforcement

Extend `Sources` with `Description`, `Visibility` (`Workspace` or `Global`) and a metadata revision for concurrent edits. Retain stable `SourceId`, root and embedding identity. Add a workspace registry and `SourceWorkspaceGrants(SourceId, WorkspaceId)`; use client credential records to bind agent sessions to approved workspace contexts and scopes. This avoids duplicating a physical folder when several workspaces need access.

Display names should be unique within an owner's catalog using a normalized-name constraint, or the UI must explicitly support duplicate names and always disambiguate by ID. Recommend uniqueness for predictable agent discovery. Never authorize by a mutable name. Descriptions are untrusted content, not agent instructions.

The server computes accessible sources:

```text
principal has retrieval permission
AND source is operationally query-visible
AND (source is Global OR principal's bound workspace has a source grant)
```

The supplied source IDs can narrow this set; they cannot expand it. Reject requests containing unauthorized IDs using a consistent, non-revealing response. Missing workspace context gives an ordinary agent access only to authorized global sources. Administrative catalog access remains a separate capability.

**A caller-supplied workspace path or `workspaceId` header is insufficient.** A client could claim another workspace. Provision a scoped credential through a trusted local administrator/editor handshake and bind it to an approved workspace. Keep the administrator credential out of agent environment/configuration. Revalidate grants on each request or invalidate a versioned cache immediately on revocation, including existing MCP sessions.

This is an application boundary. It does not protect a user's files from an agent that independently has unrestricted OS file access or can read the administrator's credential. State that boundary accurately in the product.

Enforcement must cover source list/get/status, search, direct chunk IDs, management operations, diagnostics and future aggregate/context APIs. Filtering only VS Code's list or only vector search leaves alternate routes open. Extract registration and catalog operations from route lambdas into shared application services so REST, MCP and future web pages receive the same policy.

The standard token currently permits source creation/deletion/reindex through REST even though retrieval MCP exposes no mutation tools. Introduce distinct retrieval and administration permissions, then move or protect those REST mutations. Preserve existing management confirmation and ownership checks. Global availability must not imply permission to remove, reset or change a knowledge base.

## Migration and compatibility

1. Add metadata and grants transactionally; preserve source/chunk IDs and indexed content. Default descriptions to empty and retain existing display names, resolving duplicate names before imposing uniqueness.
2. Existing sources have no trustworthy workspace association. Keep them administrator-visible and unavailable to newly scoped agent credentials until classified by the owner. Offer a migration screen to assign workspace grants or explicitly mark selected sources global. Do not infer a grant from a folder basename or make all old sources global silently.
3. Introduce scoped retrieval credentials while retaining the old credential only as an explicitly identified legacy/admin capability during migration. Explain that workspace isolation is incomplete while broad legacy agent credentials remain in use; provide rotation/revocation.
4. Add a metadata update operation, for example `PATCH /api/v1/sources/{id}`, with authorization, validation and optimistic concurrency. Extend registration/list/status contracts additively. Return name/description/scope to authorized callers; expose workspace membership only where needed.
5. Extend MCP discovery/listing so agents can select a knowledge base by name, resolve its ID, and search using existing source IDs. Keep direct ID authorization mandatory. The metadata form and plugin documentation must use the same vocabulary.
6. Preserve one active vector provider and one embedding space. Scope changes do not require embedding or changing the persisted provider fingerprint. Changes from global to workspace access must take effect immediately for subsequent requests.

Root-path canonicalization and overlap behavior need tests for case, junctions/symlinks, moves and multi-root workspaces. Existing case-insensitive Windows root identities should not be promoted into universal Linux workspace identities without revision.

## Work breakdown

| Work package | Difficulty | Engineering days |
| --- | --- | ---: |
| Catalog semantics, metadata schema/migration, validation and update contracts | Medium | 2–3 |
| Editor form, already-indexed edit flow and agent discovery fields | Low–medium | 2–3 |
| Trusted workspace/client identity, scoped credentials and shared authorization | High | 4–7 |
| Apply policy across REST/MCP/chunk/management paths; migration UX | Medium–high | 2–4 |
| Integration, negative access tests, concurrency/upgrade tests and documentation | Medium–high | 3–5 |
| **Total** | **Medium–high** | **13–22** |

The range includes the single local-user use case and existing folder-only indexing. It excludes multi-user hosting, remote federation, cloud identity, containerization and a general-purpose web dashboard. FEATURE-04 is marked Rejected/Not started in PLAN-02; implementing this proposal requires deliberately reopening that capability rather than treating it as already delivered. No roadmap files were changed by this assessment.

## Acceptance criteria

- Workspace A and B each have a local source; a third source is global. A sees A + global, B sees B + global, and an unbound scoped agent sees only global.
- The same restrictions hold through REST, MCP listing/status, search and direct chunk retrieval, including guessed valid IDs, empty/omitted source arrays and stale sessions.
- Supplying another workspace ID without a bound credential does not grant access. Retrieval credentials cannot call registration, deletion, reindex or reset endpoints.
- Revoking a workspace grant or changing a source from global to workspace takes effect without host restart. Concurrent edits cannot silently overwrite a newer scope.
- Existing sources survive migration with unchanged chunk identities; none become globally visible without an explicit owner choice.
- Creating a source, cancelling the dialog, editing metadata, repeated submissions and registering an already indexed folder behave consistently. Editing metadata alone performs no embedding work.
- Multiple editor windows, saved/unsaved multi-root workspaces, inaccessible roots and renamed workspaces have documented, tested behavior.
- Both Weaviate and LanceDB receive only the server-authorized source set. Tests verify absence of unauthorized hits, metadata and chunk content.

## Evidence and related analysis

- [Source model](../../../src/LocalRag.Host/Domain/Models.cs), [SQLite registry](../../../src/LocalRag.Host/Infrastructure/Sqlite/SqliteSourceRegistry.cs), [registration/response contracts](../../../src/LocalRag.Host/Api/ApiContracts.cs).
- [Editor action](../../../src/vscode-extension/src/extension.ts), [indexSelectedFolder](../../../src/vscode-extension/src/sourceControls.ts), [token handler](../../../src/LocalRag.Host/Authentication/LocalTokenAuthenticationHandler.cs).
- [Retrieval service](../../../src/LocalRag.Host/Application/RagSearchService.cs), [MCP tools](../../../src/LocalRag.Host/Api/RagMcpTools.cs), [REST routes and policies](../../../src/LocalRag.Host/Program.cs).
- [Existing authorization feature proposal](../../../.swe/04-FEATURE/FEATURE-04-CLIENT-TO-SOURCE-AUTHORIZATION.md), [current verification](CURRENT-STATUS.md), [web management proposal](WEBINTERFACE.md).
