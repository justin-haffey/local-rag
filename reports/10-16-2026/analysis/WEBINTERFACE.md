# Local RAG web interface

**Ghostworx corporate analysis | October 16, 2026**

## Recommendation

Build a **local browser management interface hosted by the existing ASP.NET Core application**. It should display registered knowledge bases, index health and recovery, support search, and provide deliberate management actions. This is a valuable addition for users who work across several editors or agent clients.

The backend already supplies much of a read-only interface. A complete management experience needs catalog metadata, browser authentication, consistent mutation permissions, diagnostics contracts and some lifecycle work. Estimated effort is **4–7 engineering days for a read-only pilot**, or **10–17 days for a tested local management MVP after the shared catalog/authorization foundation** in [FEATURE-ANALYSIS.md](FEATURE-ANALYSIS.md). The pilot is a subset, not an additional estimate. Confidence is medium.

A browser interface does not require Docker or a separate database. A shared company portal is a larger product with identity, tenant isolation and deployment requirements beyond this local proposal.

The smaller read-only pilot is a local administrator's view of the catalog. Workspace-restricted agent access remains dependent on the shared authorization foundation; the pilot must not advertise that restriction before it is enforced.

## Current state

There is no implemented website in the inspected application: no Razor/static-site serving or browser application registration was found in host composition. The existing user interface is the VS Code extension. `/metrics` returns an authenticated JSON snapshot; it is not a dashboard. FEATURE-07 describes future diagnostics work and remains unimplemented as a dashboard.

Use existing APIs/services where their semantics match the screen:

| Screen/action | Existing support | Missing work |
| --- | --- | --- |
| Knowledge-base catalog | `GET /api/v1/sources`: ID, display name, opaque root hash, status, timestamps and recovery | Description, scope, workspace grants, sorting/pagination and admin metadata editing |
| Source details | Source/status routes; generation progress, causes, outcomes, error summaries and file-change counts | Persistent document/chunk/storage totals, bounded diagnostic history and documented refresh semantics |
| Search and preview | `POST /api/v1/search`; source/mode/language/path filters; `GET /chunks/{id}` | Browser rendering, navigation, copy interaction, session policy and graceful failures |
| Register folder | Normal registration and privileged management index operation | Safe server-side folder selection, metadata form, duplicate handling and consistent admin permission |
| Refresh | Reindex route returns accepted status | Busy/queued feedback, permission checks and polling; no fabricated percentage |
| Remove index | Source DELETE; management removal with prepare/confirm | One consistent confirmation path and preferably an ID-addressed admin operation |
| Reset all Local RAG state | Privileged management reset and one-use challenge | Separate danger screen, clear target summary, recovery feedback and admin session |
| Pause/resume | Domain has a Paused state, but no exposed persistent pause/resume API | Actual lifecycle/service contract; editor toggle currently removes and recreates the index |
| Health/metrics | Live/ready endpoints and authenticated metrics snapshot | Browser-safe aggregation and diagnosis; no historical charts can be inferred from snapshots alone |

## Proposed MVP screens

1. **Knowledge bases.** Searchable table with name, short description, workspace/global badge, status, last successful index and actions. Distinguish queued, indexing/recovering, ready, missing root and degraded. Show empty state and a clear Add folder action.
2. **Knowledge-base details.** Editable metadata, assigned workspaces, latest recovery state, recent bounded errors and refresh/remove controls. Display physical provider details as secondary diagnostics, not as the user's primary object.
3. **Search.** Query, source selection, search mode and filters; results with file-relative path, language, symbol, line range and content preview. Copy a bounded excerpt with provenance. Render retrieved content as text, including HTML/script-looking source and malicious Markdown links.
4. **System status.** Host readiness, selected provider, embedding availability, queue/recovery summary and last refresh. Start with snapshots and short polling; add historical storage only for a demonstrated use case.
5. **Administration.** Credential/workspace grants and guarded maintenance. Keep reset separate from ordinary per-source removal. A removed index must leave source files intact.

Do not imply each catalog row is a separate vector database. Current storage partitions chunks by source ID in a selected shared vector store. A UI should manage logical knowledge bases rather than invite users to manipulate underlying tables.

## Architecture

```mermaid
flowchart LR
    B[Browser: same-origin pages] --> P[Browser session and permission checks]
    P --> C[Catalog and management services]
    P --> R[Shared retrieval service]
    V[VS Code and MCP adapters] --> C
    V --> R
    C --> S[(Existing SQLite state)]
    C --> I[Indexing and recovery]
    R --> Q[Selected vector provider]
    I --> Q
```

Recommend Razor Pages with modest client-side JavaScript for forms, polling and search. It fits the existing C# host and avoids an additional production Node service. Razor Pages is ASP.NET Core's page-oriented UI model. [Microsoft documentation](https://learn.microsoft.com/en-us/aspnet/core/razor-pages/?view=aspnetcore-10.0). A separately compiled static frontend remains possible if later interaction complexity warrants it; that would still call the same application services and policies.

Add proposed `Web/` or `Pages/` and `wwwroot/` areas, browser-session configuration, and a catalog/diagnostics application service. Extract source-route business logic from `Program.cs` where it must be shared. Do not let page handlers query or mutate LanceDB/Weaviate directly, and do not duplicate reconciliation logic.

Poll active work with a bounded interval and stop/reduce polling when hidden or idle. Current source counts and generations support progress descriptions such as “recovering” and “37 changed files,” not a reliable overall percentage or completion time. Server-sent events can be added later if polling becomes a measured limitation.

## Browser and filesystem boundaries

**Authentication:** the current bearer-token model has no browser login/session flow. Add a local pairing/login process that exchanges an authorized credential for a short-lived server session. A privileged session should be provisioned separately from agent retrieval credentials. Use HttpOnly cookies, appropriate SameSite settings, CSRF protection for mutations, an explicit origin policy and CSP; use Secure cookies when HTTPS is configured. Do not put long-lived management tokens in URLs, bundled JavaScript, browser local storage or query logs. Define logout, expiry and privilege elevation behavior.

**Permissions:** the website must call the shared policy described in FEATURE-ANALYSIS. Normal bearer access currently permits source mutation through REST; merely hiding web buttons would not establish an admin boundary. Apply equivalent checks to all adapters and direct requests. Keep the default service local-only; remote hosting requires a separate deployment/security mode.

**Folder selection:** an ordinary browser's file selection is not a durable host path registration mechanism. For this local backend, accept a validated server path or offer a tightly constrained server-side directory picker limited to approved roots. Avoid an unrestricted filesystem browsing endpoint. A VS Code “Open manager for this source” command can pass an opaque source ID. In a container, the path must resolve inside an explicitly mounted root; a Windows path typed into a Linux-hosted page does not do that automatically.

**Source opening:** show relative paths and provenance by default. Offer copy and an explicit editor handoff when a trusted local mapping exists. A browser cannot assume a returned path exists on the user's machine. The current extension matches an opaque root hash to the workspace, so globally searchable sources outside the open workspace need deliberate navigation behavior; search visibility and filesystem navigation are different capabilities.

**Destructive actions:** reuse management preparation, one-use confirmation, maintenance fencing and ownership verification. The existing management removal accepts an exact path while the public source response intentionally hides that path. Add an authorized ID-based facade with a safe target summary rather than exposing every absolute root just to make the button work. Reindex acceptance is asynchronous; keep tracking status after submission and represent partial failures honestly.

**Availability:** a browser needs the host to be running without relying on an open VS Code window. Add a documented independent launcher or per-user startup mode and an extension “connect to existing host” mode. Do not create a second writer process to the same SQLite/LanceDB directory.

## Delivery and effort

| Package | Engineering days | Deliverable |
| --- | ---: | --- |
| UI shell, browser session/pairing and permission integration | 2–3 | Authenticated same-origin interface |
| Catalog/details/search and status polling | 2–3 | Useful read and search flows |
| Registration/edit/reindex/remove/reset flows and diagnostics gaps | 3–6 | Consistent application-backed management |
| Browser tests, accessibility, error handling, packaging and launch workflow | 3–5 | Usable local MVP |
| **Total after shared catalog/policy foundation** | **10–17** | **Local management MVP** |

No authorization effort is counted twice: the 13–22 day named-KB estimate owns workspace/client identity, grants and shared enforcement; this estimate owns browser session integration and UI behavior. Together, a sequential planning range is **23–39 engineering days**, excluding containerization and release work already outstanding for native packages. Reuse can reduce this; unresolved migration or authentication choices can increase it. Multi-user SSO, uploads, remote workers, historical analytics and persistent pause/resume are outside this MVP estimate.

## Acceptance checks

- Workspace/global visibility matches REST and MCP, including direct URL requests, expired sessions and revoked grants.
- Source and chunk content cannot execute browser script; labels and error strings are encoded and bounded.
- Registration validates roots on the server, handles duplicates and permission errors, and never interprets arbitrary client file handles as server paths.
- Reindex displays queued/running/degraded states; refresh, reconnect and restart preserve correct status.
- Remove targets one source, reset requires the stronger confirmation path, and neither deletes original source files.
- CSRF, cross-origin calls, credential leakage, missing authentication and normal-token mutation attempts are tested.
- Keyboard navigation, focus restoration, screen-reader labels and narrow windows work. No essential status relies solely on color.
- Host-down, missing model, locked native store and unavailable Weaviate have actionable bounded messages.

## Evidence

- [Host routes](../../../src/LocalRag.Host/Program.cs), [response fields](../../../src/LocalRag.Host/Api/ApiContracts.cs), [management application contracts](../../../src/LocalRag.Host/Application/ManagementContracts.cs).
- [Management service](../../../src/LocalRag.Host/Infrastructure/Management/LocalRagManagementService.cs), [metrics](../../../src/LocalRag.Host/Infrastructure/Diagnostics/OperationalMetrics.cs), [editor toggle semantics](../../../src/vscode-extension/src/sourceControls.ts).
- [Dashboard roadmap](../../../.swe/04-FEATURE/FEATURE-07-METRICS-AND-DIAGNOSTICS-DASHBOARD.md), [current status and test limits](CURRENT-STATUS.md), [Docker path/network constraints](DOCKER-FEASIBILITY.md).
