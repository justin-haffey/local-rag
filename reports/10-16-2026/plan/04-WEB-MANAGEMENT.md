# P3 — Basic Windows-hosted management website

Serve a small Razor Pages interface and modest JavaScript from the existing `LocalRag.Host` process, proposed route `/manage`. SQLite, indexing workers and the selected vector adapter remain in that process. No separate web server, Node production runtime or Windows/Linux host container is planned. Razor Pages fits this page-oriented host extension; see [Microsoft's architecture documentation](https://learn.microsoft.com/en-us/aspnet/core/razor-pages/?view=aspnetcore-10.0).

## Shared application contracts first

- [ ] Extract only source/catalog/lifecycle route logic that must be reused into shared application services. REST, MCP where applicable, Razor handlers and VS Code call those services; pages never mutate vector tables directly.
- [ ] Add source metadata/editing from P2 and an ID-addressed management facade for removal, preserving existing prepare/confirm, ownership and maintenance checks.
- [ ] Return real source status, generation/recovery information, bounded errors and timestamps. Add fields only when their backing data exists; unknown progress is not 0% or 100%.
- [ ] Inventory every currently contributed extension command and map it to the parity table below before implementation closes. Include changes discovered after this planning snapshot.

## Parity checklist

| Existing extension surface | Website equivalent | Completion |
| --- | --- | --- |
| Toggle RAG Source / Index Folder | Add folder with metadata; explicit remove action for unregistering | [ ] |
| Turn Indexing On/Off | Pause / Resume with durable, non-destructive semantics, updated in both clients | [ ] |
| Refresh Index / Reindex Source | Queue reindex, show accepted/running/result state | [ ] |
| View Status / Show Source Status | Catalog row plus details and recovery/error state | [ ] |
| Source/status tree | Searchable index table with name, description, local/global, status and latest successful run | [ ] |
| Search and filters | Query, source selection, mode, language/path filters and limits | [ ] |
| Open Search Result | File/line provenance, preview, explicit VS Code handoff or copy location | [ ] |
| Copy Search Context | Bounded content copy with source/file/line provenance | [ ] |
| Remove Source | Exact source confirmation and asynchronous completion tracking | [ ] |
| New P2 project membership actions | Export/copy config and explicit save to chosen host project | [ ] |

Editor navigation cannot be reproduced inside a browser. An explicit VS Code handoff plus copyable location supplies the equivalent outcome; never claim a browser opened a local file when it only showed a preview. Reset-all is an existing management capability beyond current editor command parity; expose it in a separate maintenance area with its existing stronger confirmation flow.

## Implement real start/stop indexing

The current Off operation removes the registered source. Replace that behavior in both clients rather than relabeling it as pause.

- [ ] Persist desired indexing state independently from transient run state. Define `Running`, `Pausing`, `Paused`, and `Resuming` transitions using existing domain states where compatible; expose both desired state and current work.
- [ ] Pause fences new work for that source, stops scheduling/watch processing and cancels or drains its current batch safely. Report Pausing until there can be no further indexing commits for that source.
- [ ] Keep source ID, metadata and existing chunks while paused. Exclude paused sources from search in version one, preserving current visibility intent and avoiding stale-content promises. Show “Paused; not searched” explicitly.
- [ ] Persist pause across host restart, including startup reconciliation. Global maintenance/reset fencing takes precedence over per-source transitions.
- [ ] Resume schedules a full reconciliation of changes accumulated during pause and only restores query visibility after consistent completion. Failed resume remains visible as an error with retry guidance.
- [ ] Make repeated pause/resume requests idempotent. Specify conflicts with removal, reset and reindex; disable/reject reindex on paused sources with a Resume action instead of an implicit state change.
- [ ] Remove remains a separate destructive index operation with confirmation; it never deletes original files. Removing a source referenced in configs produces stale references, not silent edits to other repositories.
- [ ] Test pause during indexing, host restart while pausing/paused, edits/deletes during pause, repeated transitions, and concurrency with reindex/remove/reset on both provider contracts.

“Start/stop indexes” means these source controls. A stopped host cannot serve its own restart button. Host startup is provided by the independent launcher below, with no new supervisor/service required for this MVP.

## Folder selection and project-file save

Use a host-side directory picker UI backed by authenticated same-origin directory listing, plus a persistent paste-path field. A browser's `showDirectoryPicker()` returns a directory handle and has browser restrictions; it is not the host's durable absolute-path registration contract. See [MDN's API documentation](https://developer.mozilla.org/en-US/docs/Web/API/Window/showDirectoryPicker). Choosing the host-side picker is an architectural inference from that boundary.

- [ ] List accessible Windows drives and direct child directories lazily; support parent navigation and selecting the current directory. Do not recursively crawl the disk to draw a picker.
- [ ] Accept any accessible absolute host folder, including outside the active workspace; allow direct UNC-path entry when supported by the host's existing filesystem/watcher behavior. Report unavailable network roots explicitly rather than promising unsupported freshness.
- [ ] Do not restrict selection to preconfigured project roots or container mounts. Actual Windows account permissions, path validity and existing source overlap/file policy still apply.
- [ ] Validate existence/readability, canonicalization, duplicate/overlap and reparse-point behavior on the host. Show errors for denied, missing, disconnected and conflicting roots. A pasted source path never executes a command.
- [ ] Keep source-root selection separate from project-config target selection; local scope can point to a project while indexing an external reference folder.
- [ ] Save config only to the explicitly chosen project's `.localrag.json`; preserve existing content and check revision before replacement. Provide copy/download when the file is read-only or save conflicts.
- [ ] Test drive roots, spaces, Unicode, trailing separators, case variants, inaccessible paths, disconnected drives and existing index roots. Selection does not bypass ingestion exclusions.

## Screens and browser behavior

- [ ] Build an index table with Add folder, name/description, scope, lifecycle status, last success, refresh timestamp and per-source actions; distinguish host offline from an empty catalog.
- [ ] Add a details view for editable metadata, root summary for the local manager, recovery generation, bounded latest error and pause/resume/reindex/remove actions.
- [ ] Add search/preview and bounded context copy, rendering content and labels as text. Provide all-catalog management search as an explicit mode separate from a chosen project's configured sources.
- [ ] Add a compact system view for readiness, selected provider, embedding availability and existing metrics snapshots; omit fabricated storage totals, historical charts and unmeasured ETAs.
- [ ] Poll active work at a bounded interval (initial target 2–5 seconds), back off on idle/error and suspend background-tab polling. Show stale/disconnected state and last successful refresh.
- [ ] Use existing local credentials to establish a short-lived browser session; preserve loopback policy and destructive confirmations. Apply HttpOnly/SameSite cookies, CSRF/origin checks and output encoding; never embed long-lived tokens in URLs or browser storage. This does not add workspace grants or identity management.
- [ ] Support keyboard operation, visible focus, labeled controls, text status and narrow windows. Keep reset in a separate maintenance view with a clear target summary.

## Launch and packaging

- [ ] Add a Windows Start Menu/shortcut launcher that probes for the installed host, starts it if needed, waits for readiness and opens `/manage`. Show actionable startup errors.
- [ ] Make repeated launcher use and extension auto-start coordinate through one host-start mechanism. Existing provider locks remain the last line against two writers; startup races should result in connecting to the winner.
- [ ] Keep the standalone host alive when an editor window closes. Offer VS Code “Open Local RAG Manager” and connect-to-running-host behavior using the installed endpoint.
- [ ] Package pages/static assets with the existing Windows host and installer. Confirm ordinary repair/upgrade preserves metadata, config references, pause state and provider choice.
- [ ] Document host shutdown via the existing process/launcher lifecycle. Do not expose a misleading browser Restart button without an out-of-process mechanism capable of restarting it.

## Acceptance checklist

- [ ] With VS Code closed, launch the manager, select a folder outside all workspaces, add metadata, index it and observe actual Ready status.
- [ ] Pause, edit and delete source files, restart the host, verify it stays paused, resume and verify reconciliation before search becomes available.
- [ ] Use every parity-table action in both clients against the same source; changes in one appear in the other without duplicate registration or loss of source identity.
- [ ] Search, preview/copy and editor handoff behave correctly for both workspace-local and external/global roots; failed handoff leaves a usable copy-location fallback.
- [ ] Remove one index and run a disposable confirmed reset test; source files and unrelated data remain intact.
- [ ] Test missing model, unavailable provider, lock contention, inaccessible root, expired session, changed config, cancelled form and lost connection with visible recoverable outcomes.
- [ ] Verify basic browser session/request protections, content encoding and accessibility on the shipped local origin. No workspace authorization claims are made.
- [ ] Install the final package and repeat the launcher/index/search/pause/resume smoke flow with the packaged assets, not only a development server.
