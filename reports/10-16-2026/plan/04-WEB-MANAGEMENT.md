# P3 — Basic Windows-hosted management website

Serve a small Razor Pages interface and modest JavaScript from the existing `LocalRag.Host` process, proposed route `/manage`. SQLite, indexing workers and the selected vector adapter remain in that process. No separate web server, Node production runtime or Windows/Linux host container is planned. Razor Pages fits this page-oriented host extension; see [Microsoft's architecture documentation](https://learn.microsoft.com/en-us/aspnet/core/razor-pages/?view=aspnetcore-10.0).

## Shared application contracts first

- [x] Extract only source/catalog/lifecycle route logic that must be reused into shared application services. REST, MCP where applicable, Razor handlers and VS Code call those services; pages never mutate vector tables directly.
- [x] Add source metadata/editing from P2 and an ID-addressed management facade for removal, preserving existing prepare/confirm, ownership and maintenance checks.
- [x] Return real source status, generation/recovery information, bounded errors and timestamps. Add fields only when their backing data exists; unknown progress is not 0% or 100%.
- [x] Inventory every currently contributed extension command and map it to the parity table below before implementation closes. Include changes discovered after this planning snapshot.

## Parity checklist

| Existing extension surface | Website equivalent | Completion |
| --- | --- | --- |
| Toggle RAG Source / Index Folder | Add folder with metadata; explicit remove action for unregistering | [x] |
| Turn Indexing On/Off | Pause / Resume with durable, non-destructive semantics, updated in both clients | [x] |
| Refresh Index / Reindex Source | Queue reindex, show accepted/running/result state | [x] |
| View Status / Show Source Status | Catalog row plus details and recovery/error state | [x] |
| Source/status tree | Searchable index table with name, description, local/global, status and latest successful run | [x] |
| Search and filters | Query, source selection, mode, language/path filters and limits | [x] |
| Open Search Result | File/line provenance, preview, explicit VS Code handoff or copy location | [x] |
| Copy Search Context | Bounded content copy with source/file/line provenance | [x] |
| Remove Source | Exact source confirmation and asynchronous completion tracking | [x] |
| New P2 project membership actions | Export/copy config and explicit save to chosen host project | [x] |

Editor navigation cannot be reproduced inside a browser. An explicit VS Code handoff plus copyable location supplies the equivalent outcome; never claim a browser opened a local file when it only showed a preview. Reset-all is an existing management capability beyond current editor command parity; expose it in a separate maintenance area with its existing stronger confirmation flow.

These parity marks record implemented shared contracts and client surfaces, supported by lifecycle and production HTTP evidence; they do not mean the actual paired desktop/browser acceptance below has passed.

## Implement real start/stop indexing

The current Off operation removes the registered source. Replace that behavior in both clients rather than relabeling it as pause.

- [x] Persist desired indexing state independently from transient run state. Define `Running`, `Pausing`, `Paused`, and `Resuming` transitions using existing domain states where compatible; expose both desired state and current work.
- [x] Pause fences new work for that source, stops scheduling/watch processing and cancels or drains its current batch safely. Report Pausing until there can be no further indexing commits for that source.
- [x] Keep source ID, metadata and existing chunks while paused. Exclude paused sources from search in version one, preserving current visibility intent and avoiding stale-content promises. Show “Paused; not searched” explicitly.
- [x] Persist pause across host restart, including startup reconciliation. Global maintenance/reset fencing takes precedence over per-source transitions.
- [x] Resume schedules a full reconciliation of changes accumulated during pause and only restores query visibility after consistent completion. Failed resume remains visible as an error with retry guidance.
- [x] Make repeated pause/resume requests idempotent. Specify conflicts with removal, reset and reindex; disable/reject reindex on paused sources with a Resume action instead of an implicit state change.
- [x] Remove remains a separate destructive index operation with confirmation; it never deletes original files. Removing a source referenced in configs produces stale references, not silent edits to other repositories.
- [ ] Test pause during indexing, host restart while pausing/paused, edits/deletes during pause, repeated transitions, and concurrency with reindex/remove/reset on both provider contracts.

“Start/stop indexes” means these source controls. A stopped host cannot serve its own restart button. Host startup is provided by the independent launcher below, with no new supervisor/service required for this MVP.

## Folder selection and project-file save

Use a host-side directory picker UI backed by authenticated same-origin directory listing, plus a persistent paste-path field. A browser's `showDirectoryPicker()` returns a directory handle and has browser restrictions; it is not the host's durable absolute-path registration contract. See [MDN's API documentation](https://developer.mozilla.org/en-US/docs/Web/API/Window/showDirectoryPicker). Choosing the host-side picker is an architectural inference from that boundary.

- [x] List accessible Windows drives and direct child directories lazily; support parent navigation and selecting the current directory. Do not recursively crawl the disk to draw a picker.
- [x] Accept any accessible absolute host folder, including outside the active workspace; allow direct UNC-path entry when supported by the host's existing filesystem/watcher behavior. Report unavailable network roots explicitly rather than promising unsupported freshness.
- [x] Do not restrict selection to preconfigured project roots or container mounts. Actual Windows account permissions, path validity and existing source overlap/file policy still apply.
- [x] Validate existence/readability, canonicalization, duplicate/overlap and reparse-point behavior on the host. Show errors for denied, missing, disconnected and conflicting roots. A pasted source path never executes a command.
- [x] Keep source-root selection separate from project-config target selection; local scope can point to a project while indexing an external reference folder.
- [x] Save config only to the explicitly chosen project's `.localrag.json`; preserve existing content and check revision before replacement. Provide copy/download when the file is read-only or save conflicts.
- [ ] Test drive roots, spaces, Unicode, trailing separators, case variants, inaccessible paths, disconnected drives and existing index roots. Selection does not bypass ingestion exclusions.

## Screens and browser behavior

- [x] Build an index table with Add folder, name/description, scope, lifecycle status, last success, refresh timestamp and per-source actions; distinguish host offline from an empty catalog.
- [x] Add a details view for editable metadata, root summary for the local manager, recovery generation, bounded latest error and pause/resume/reindex/remove actions.
- [x] Add search/preview and bounded context copy, rendering content and labels as text. Provide all-catalog management search as an explicit mode separate from a chosen project's configured sources.
- [x] Add a compact system view for readiness, selected provider, embedding availability and existing metrics snapshots; omit fabricated storage totals, historical charts and unmeasured ETAs.
- [x] Poll active work at a bounded interval (initial target 2–5 seconds), back off on idle/error and suspend background-tab polling. Show stale/disconnected state and last successful refresh.
- [x] Use existing local credentials to establish a short-lived browser session; preserve loopback policy and destructive confirmations. Apply HttpOnly/SameSite cookies, CSRF/origin checks and output encoding; never embed long-lived tokens in URLs or browser storage. This does not add workspace grants or identity management.
- [x] Support keyboard operation, visible focus, labeled controls, text status and narrow windows. Keep reset in a separate maintenance view with a clear target summary. The Oct 17 browser pass verified tab/Enter operation, visible focus and a 390 × 844 layout with a locally scrolling table; this is basic browser evidence, not a comprehensive accessibility audit. See [external-browser evidence](../../10-17-2026/evidence/P3-EXTERNAL-BROWSER.md).

## Launch and packaging

- [ ] Add a Windows Start Menu/shortcut launcher that probes for the installed host, starts it if needed, waits for readiness and opens `/manage`. Show actionable startup errors.
- [ ] Make repeated launcher use and extension auto-start coordinate through one host-start mechanism. Existing provider locks remain the last line against two writers; startup races should result in connecting to the winner.
- [ ] Keep the standalone host alive when an editor window closes. Offer VS Code “Open Local RAG Manager” and connect-to-running-host behavior using the installed endpoint.
- [ ] Package pages/static assets with the existing Windows host and installer. Confirm ordinary repair/upgrade preserves metadata, config references, pause state and provider choice.
- [x] Document host shutdown via the existing process/launcher lifecycle. Do not expose a misleading browser Restart button without an out-of-process mechanism capable of restarting it.

## Acceptance checklist

- [ ] With VS Code closed, launch the manager, select a folder outside all workspaces, add metadata, index it and observe actual Ready status.
- [x] Pause, edit and delete source files, restart the host, verify it stays paused, resume and verify reconciliation before search becomes available.
- [ ] Use every parity-table action in both clients against the same source; changes in one appear in the other without duplicate registration or loss of source identity.
- [ ] Search, preview/copy and editor handoff behave correctly for both workspace-local and external/global roots; failed handoff leaves a usable copy-location fallback.
- [x] Remove one index and run a disposable confirmed reset test; source files and unrelated data remain intact.
- [x] Test missing model, unavailable provider, lock contention, inaccessible root, expired session, changed config, cancelled form and lost connection with visible recoverable outcomes.
- [ ] Verify basic browser session/request protections, content encoding and accessibility on the shipped local origin. No workspace authorization claims are made.
- [ ] Install the final package and repeat the launcher/index/search/pause/resume smoke flow with the packaged assets, not only a development server.

## Implementation evidence and open release gates

Checked implementation boxes are supported by [P3-EVIDENCE.md](P3-EVIDENCE.md), the current-command inventory there, production HTTP tests, `p3-full-managed.trx` (37 passed, 5 opt-in gates skipped), and the parent's real Weaviate/ONNX lifecycle test in `artifacts/runs/p4-20261016-manager/tests/p4-live-lifecycle.trx` (1 passed). The parent also exercised browser absolute Unicode-folder registration, Ready status, lexical results/provenance, project revision/save protection, and paused status with reindex disabled.

The four new Weaviate journal cases, complete parity in both actual clients, the remaining browser clipboard/handoff/accessibility cases, standalone installed-launcher races, and final installer/repair/upgrade smoke remain open. Package-content validation and an in-process development host do not close installed-package acceptance. Unchecked items are not implied passes.

### October 17 current lifecycle evidence

The journal correction now covers the successful provider-write/Pause continuation window and adjacent replacement/removal ordering cases. Final embedded validation passed 46/46 with zero skips; the standard managed suite passed 206, failed zero, and explicitly skipped 34 opt-in tests. Windows path-boundary checks passed 3/3, including exact absent-drive diagnostics, junction/ancestor refusal and actual ACL restoration. See [active-write evidence](../../10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md) and [path evidence](../../10-17-2026/evidence/P3-WINDOWS-PATH-BOUNDARIES.md). Four corresponding new Weaviate journal cases remain unexecuted because automatic review blocked container startup. Candidate 5 packages these source corrections and passed its isolated installer campaign, but this does not close the combined both-provider lifecycle row or any installed-client gate. See the [Candidate 5 report](../../10-17-2026/evidence/P1-CANDIDATE5.md).

### Scope clarification for the retained gap audit

The sealed [P3 lifecycle gap audit](../../10-17-2026/evidence/P3-LIFECYCLE-GAP-AUDIT.md) remains unchanged. Its phrases about exhaustive interleavings, default multi-worker schedules, and interruption inside native I/O describe broader assurance limits, not additional requirements in this plan. The plan asks for representative concurrency coverage with reindex/remove/reset on both provider contracts; the combined row remains open while the four corresponding Weaviate journal cases are unexecuted. Likewise, “test drive roots” means exercising authenticated drive-root listing, not registering or indexing an entire drive. The Oct 17 path checks exercised ready-drive listing and an absent local drive; they do not establish an actual disconnected-drive event, so the compound path checkbox remains open.

Parent second live browser pass: one-use ticket erased from URL, authenticated session, ready-drive listing and Unicode pasted-folder selection, literal angle-bracket metadata rendering, Ready lexical results and encoded editor URI, copy feedback, paused-search actionable409 with prior cards cleared, Resume hidden→Ready, metadata identity preservation, unsupported-version membership edit preserving original bytes, and signout search recovery preserving form input. Screenshot: `artifacts/runs/p4-20261016-manager/manager-second-search.png`. These support the implemented website parity rows; complete actual editor/browser parity and native clipboard/OS handoff verification remain separate open acceptance.

Latest production HTTP confirmation verification: `artifacts/runs/p3-web/tests/p3-live-lifecycle-reset.trx` passed 2/2 against real Weaviate and ONNX after the provider-neutral test refactor. Prepare alone and an invalid removal token preserve registration; confirmed removal preserves original file bytes; a second paused registration is confirmed-reset, clearing catalog/lifecycle while source bytes, a sibling file, an unrelated file inside the data directory and an unrelated provider sentinel object remain intact.

Subsequent P1 execution passed the same production HTTP lifecycle/reset wrappers against the freshly built native DLL as part of its nine-test native correctness run. See [P1 release evidence](../evidence/P1-NATIVE-RELEASE.md). This closes the provider-neutral service test dependency; actual installed-launcher and paired desktop/browser checks above remain open.

## October 17 external-folder browser pass

The parent exercised the production Razor/API assets through the bounded in-process harness with real embedded LanceDB and ONNX while Docker remained off. A real synthetic Unicode source outside both workspace roots was registered through picker traversal and pasted-path entry, reached Ready, and returned a hybrid and keyboard-operated lexical result. The missing-child error recovered after correction; metadata cancellation preserved revision 0. At 390 × 844, the page had no body-width overflow, the table scrolled independently, and the Mode control showed visible keyboard focus. The one-use ticket disappeared after authentication. Full details and retained evidence are in [P3-EXTERNAL-BROWSER.md](../../10-17-2026/evidence/P3-EXTERNAL-BROWSER.md).

This closes only the external-folder requirement and the plan's basic keyboard/visible-focus/narrow-window browser check. Copy location was exercised with keyboard Tab after Search and reported success in the UI, but the browser clipboard bridge returned empty text; native OS clipboard bytes remain unverified. The pass does not establish comprehensive accessibility, editor handoff, paired-client parity, packaged assets or installed-launcher acceptance. The production host assembly hash remained unchanged during the browser pass.

The separate Oct 17 [browser fault-recovery report](../../10-17-2026/evidence/P3-BROWSER-FAULT-RECOVERY.md) records one real-provider lock-recovery case, one owned-folder permission-recovery case, and a natural session expiry after more than 31 minutes. On expiry, the stale-page sign-in required the displayed Refresh step; reauthentication then required reselecting the source and reentering the query. The [missing-dependency observation](../../10-17-2026/evidence/P3-BROWSER-MISSING-DEPENDENCIES.md) shows visible unavailable-provider/model guidance and retry state; those dependencies were not restored in that failure-only pass. The [second browser pass](P4-EVIDENCE.md#second-browser-pass-after-fixes) records changed-config refusal; the [external-browser report](../../10-17-2026/evidence/P3-EXTERNAL-BROWSER.md) records cancelled metadata editing and the stale/disconnected screen preserving catalog and query. Together these results satisfy the bounded failure-state row above. They do not close installed-package acceptance or paired-client coverage.
