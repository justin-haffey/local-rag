---
artifact_type: software_architecture_analysis
analysis_status: Complete
scope_kind: workflow
scope_name: Network share disconnection and recovery
scope_path: src/LocalRag.Host/Infrastructure/Indexing
strategies:
  - swa-first-principles
generated_at: 2026-11-06T23:32:40Z
---

# Architecture Analysis: Network share disconnection and recovery

## Executive Architectural Review

Recommend a hybrid: filesystem notifications for low latency, durable scheduled availability checks during outages, and a complete incremental reconciliation after reconnect. Retain registration and indexed data until the user explicitly removes them. Reuse the existing SQLite scheduler, source fences, hashes and vector-write journal; do not build another indexing engine or copy the share locally.

The most consequential current assumption is that prolonged inaccessibility means abandonment. It does not. The same observation can mean Mac sleep, a lost network connection, an unavailable drive mapping, revoked permissions, a renamed directory, or deletion. Time cannot disambiguate these cases. The current cleanup path can remove source identity and derived data, making `.localrag.json` references stale and requiring avoidable reembedding when the share returns.

This is a recommendation and implementation plan, not a claim of tested SMB support. Justin requested determining the best method. Existing ADR-002 explicitly excludes network-filesystem guarantees beyond the platform; the operational extension needs its own reviewed implementation criteria before delivery acceptance.

## Scope and Existing Evidence

Target: the Windows host reading folders shared from the Mac Studio, including mapped `S:\` and UNC paths. Preserve the single writer host, local database/vector storage, explicit source selection, pause/removal fences, and current work-query freshness contract.

Inspected governing inputs: `.swe/01-DESIGN/DESIGN.md` (current scope), `.swe/02-ADR/ADR-002-durable-reconciliation-state-and-watcher-recovery.md`, `.swe/04-FEATURE/FEATURE-02-RECONCILIATION-AND-WATCHER-RECOVERY.md`, and `.swe/features/011-smart-markdown-workbench/DESIGN.md`.

Inspected implementation: `MissingSourcePolicy`, `StartupInitializationService`, `ReconciliationService`, `SourceWatcherRegistry`, `IndexCoordinator`, `ReconciliationScheduler`, `ReconciliationDispatcher`, `SqliteReconciliationStore`, `ReconciliationFailure`, `WorkService`, and `RagSearchService`. The checkout contains substantial pre-existing uncommitted work; these observations concern those current bytes, not the installed host.

## Current Architectural Reading

- `MissingSourcePolicy.ShouldCleanup` uses degraded status, an exact error string, and `UpdatedUtc` plus a default 60-minute grace period. Startup and periodic services can invoke source removal after `Directory.Exists` returns false. `SqliteReconciliationStore.FailAsync` also updates `UpdatedUtc` and uses a different safe error summary, so the actual cleanup timing is not a dependable outage timer. Neither mechanism establishes deletion.
- `ReconciliationFailure.IsTransient` excludes `SourceMissing`; that failure becomes terminal for the generation. Periodic reconciliation, normally every 30 minutes, can request another generation.
- `SourceWatcherRegistry.NotifyErrorAsync` requests recovery but retains the watcher. `Track` returns early when an entry exists. A failed watcher therefore has no explicit replacement path. Watcher activation itself occurs inside indexing and can prevent a useful scan if activation fails.
- `IndexCoordinator` enumerates with `IgnoreInaccessible=false`, processes content incrementally, then removes absent manifest entries. An exception during enumeration prevents reaching that removal loop. This is a useful safety property, but a successful enumeration is not an atomic snapshot; disconnects during finalization, changing roots, and a remapped drive need explicit treatment.
- `WorkService` excludes non-ready or dirty generations rather than showing stale tasks as current. A configuration whose project root is itself offline can fail earlier while resolving that root. An availability view must not require reading an offline `.localrag-work.json` first.
- `RagSearchService.SearchAsync` has different visibility rules: it excludes paused sources and checks indexing/profile visibility, but does not require `SourceStatus.Ready` or a clean reconciliation generation. Retained cached retrieval can therefore remain available for degraded sources today. Do not describe Work's stricter freshness contract as the existing behavior of every retrieval API.

## Strategy Findings

### First principles

Fundamental outcomes: preserve user-selected identity; never infer deletion from failed observation; converge to the reachable source's actual eligible contents; keep local work usable; report freshness honestly; bound background cost; honor pause/removal and credentials.

Contingent choices: drive letters as identity, watcher events as evidence, a 60-minute deletion timer, one retry cadence for all failures, and blocking source I/O on startup/periodic control paths. None is required by these outcomes.

Minimum responsibilities are an identity-aware source adapter, durable availability state, a bounded retry schedule, and the existing reconciliation worker. Availability is orthogonal to pause/removal and to scan completion: a reachable root can still be recovering, and a paused root must remain paused after reconnect.

Microsoft documents that [Directory.Exists returns false on errors as well as absence](https://learn.microsoft.com/en-us/dotnet/api/system.io.directory.exists?view=net-10.0). Use an actual metadata/open/enumeration operation with classified exceptions for availability, without claiming every SMB error can identify its root cause. [FileSystemWatcher supports network paths but can report monitoring failures and has a 64-KiB network buffer limit](https://learn.microsoft.com/en-us/dotnet/api/system.io.filesystemwatcher?view=net-10.0). Treat it as an optional hint channel. [Drive mappings belong to logon sessions](https://learn.microsoft.com/en-us/windows/win32/services/services-and-redirected-drives); prefer a resolved UNC locator while keeping the display path familiar.

### Options and second-order effects

| Approach | Benefit | Cost or secondary failure | Decision |
| --- | --- | --- | --- |
| Watcher only | Low idle I/O and low change latency | Missed events, failed subscriptions and silent stalls can leave stale data indefinitely | Reject as correctness mechanism |
| Frequent full polling | Simple convergence model | Wakes a sleeping Mac, repeats SMB enumeration, competes with local indexing and causes reconnect bursts | Keep only a slower safety reconciliation |
| Copy/synchronize the share locally | Decouples later reads from SMB | Doubles storage, introduces credential/deletion/conflict policy and a second source of truth | Out of scope |
| Mac-side agent/event journal | Potentially precise remote change feed | Deployment, upgrades, authentication and cross-machine protocol ownership | Unnecessary for this refinement |
| Watcher + durable backoff + reconnect reconciliation | Low idle cost with recoverability and restart continuity | Requires explicit availability state and bounded I/O execution | Recommended |

Retaining an index consumes disk while offline but avoids expensive rebuilds and broken source references. Address abandoned registrations through an explicit removal action and an offline-sources view, not an elapsed-time guess. Cached results can also retain previously read content after a remote permission revocation. Preserve Work's existing exclusion behavior. For RAG, recommend excluding offline sources from automatic retrieval by default and offering visibly opt-in, read-only cached results with last-success time and availability provenance. That changes current degraded-source retrieval behavior and therefore needs an explicit API/client compatibility decision and rollout; it must not be smuggled into the retention fix. Until that decision ships, disclose that retained offline data may still be returned by current RAG APIs. A revocation on the share is not a revocation of an already stored local copy.

Metadata-only reconnect checks are cheaper than content scans but cannot prove content unchanged: timestamps and lengths can be preserved. Use existing content hashes during recovery. Do not reembed unchanged content. Conversely, do not promise zero SMB reads for unchanged files.

## Detailed Recommendations

| Priority | Recommendation | Architectural rationale | Affected authority/artifacts | Expected effect | Trade-offs and validation |
| --- | --- | --- | --- | --- | --- |
| P0 | Stop automatic removal on inaccessibility for all source kinds; keep removal explicit | A disconnected mapped drive may no longer be identifiable as a network drive | MissingSourcePolicy, startup/periodic services, configuration docs | Preserves IDs, work records and vectors across outages | Existing cleanup setting must be explicitly deprecated/no-op, with migration notes; test long outages and restart |
| P1 | Persist availability separately from lifecycle: Unknown, Available, Unavailable, AccessDenied, IdentityMismatch; record first-unavailable time, last probe, next probe, failure streak and safe reason | Retry policy and UI must survive restart without using general UpdatedUtc | Additive SQLite state and status DTOs; owning host remains authority | Honest status and restart-safe recovery | Keep exact paths/errors out of general metrics; migrate existing rows as Unknown |
| P1 | Use the durable scheduler for due probes; no scan while unavailable | One scheduling authority avoids conflicting queues | Reconciliation store/dispatcher and source adapter | Bounded failed-network cost and automatic reconnect | Merge watcher/periodic hints without resetting a future backoff; Manual Retry bypasses once |
| P1 | Start with 15, 30, 60, 120, then 300-second probe intervals, bounded jitter; make bounds configurable | Short initial recovery followed by inexpensive prolonged outage behavior | Host options and retry tests | At most roughly five minutes to notice a recovered share at the steady-state cap, plus I/O and scan time | Proposed defaults require measurement; permission errors use slower retry and explicit guidance, never credential prompts from a worker |
| P1 | Dispose/replace failed watcher generations; allow scan/poll mode when subscription fails | A failed hint channel must not disable correctness | SourceWatcherRegistry and coordinator | Reliable reattachment and useful polling fallback | Token/generation check prevents an old callback disposing a new watcher; bounded debounce cancellation and lifecycle tests |
| P1 | Stage a complete eligible path manifest before absent-file cleanup; abort on any traversal/root identity failure; recheck identity/availability before publication and cleanup | Partial observation must never become authoritative absence | Coordinator, filesystem adapter, journal/fencing | Prevents mass removal due to failed scans | A filesystem walk is still not an atomic snapshot; retain dirty generation on failures and validate reconnect/empty-directory cases |
| P1 | Keep network operations off startup and periodic scheduler control loops; bound network work independently from local work | One hanging SMB operation must not starve every source or host readiness | Worker/adaptor scheduling boundary | Responsive local sources during outages | Task timeout does not cancel synchronous SMB I/O. Use bounded workers with no repeated spawning over stuck calls; if native cancellation cannot meet the observed latency bound, a disposable helper process is the justified escalation |
| P1 | Make Work and RAG freshness policies explicit; retain Work exclusions and review an offline-default exclusion plus opt-in cached RAG reads | Retention increases the lifetime of cached facts, and current RAG does not use Work's clean-generation gate | RagSearchService, REST/MCP DTOs and their clients, retrieval contract | Prevents stale knowledge from being mistaken for live share contents | This is a compatibility change; test old clients, explicit/global source selection, partial results and revoked share access |
| P2 | Resolve mapped paths to UNC when available, retain source ID, and store expected locator identity | `S:` can change targets across sessions | Registration/migration and Windows adapter | Avoids silently indexing a different share under an existing identity | No auto-rewrite of existing registrations; review alias collisions and overlapping roots. UNC is a locator, not cryptographic server identity |
| P2 | Show Offline/Access denied/Recovering, last success, next check and Retry now; keep paused status dominant | Users need actionable state without false zero-task totals | Manager, status API/MCP/extension, Work project resolution | Preserves trustworthy current results | Cache catalog status locally; report an offline project even when its configuration file cannot be opened |

## Sequencing and Decision Handoffs

- [ ] Create a local operational enhancement/Feature that references this analysis and ADR-002; record Justin's explicit-retention and freshness policy choice as part of the implementation approach.
- [ ] Implement retention first, with tests proving long outage/restart cannot tombstone a source. Preserve explicit remove/reset behavior.
- [ ] Add durable availability and backoff, coalescing, pause/manual retry behavior, and watcher replacement. Keep SQLite and vectors on the Windows workstation.
- [ ] Add safe scan finalization and a bounded network I/O adapter; independently review cancellation/starvation behavior before claiming responsiveness.
- [ ] Add status UI and API fields with compatible defaults. Existing project references remain valid because source IDs remain stable.
- [ ] Verify against a disposable folder on the actual Mac share: Mac sleep/wake, network loss, reconnect, denied/restored access, server restart, process restart during outage, missed watcher events, and rapid flapping. Do not change network settings or Mac sleep state without specific authorization for that test.
- [ ] Verify partial traversal causes no absent-file cleanup; same-size/same-time content changes are detected; genuinely deleted files are removed after a complete recovery; no unchanged embeddings are regenerated; pause and explicit removal dominate late callbacks.
- [ ] Measure probe count, longest blocked operation, local-source latency during outage, recovery duration and embedding count. Test a drive remap to another share and a case-sensitive share containing names differing only by case; current OrdinalIgnoreCase identities make the latter a required compatibility boundary.

## Risks, Assumptions, and Open Questions

The recommended scope extends the existing recovery protocol, not SMB consistency guarantees. Exact Mac SMB behavior, watcher support, native I/O cancellation and current `S:` mapping remain untested. A successful empty enumeration can be legitimate; indiscriminately suppressing empty scans would leave genuinely deleted files forever. Root identity checks and explicit completeness evidence are preferable to arbitrary deletion-percentage heuristics.

Probe caps trade freshness against Mac sleep and network load. Multiple sources on one share should have jitter and a per-share concurrency cap; do not introduce a shared failure circuit until source-specific permission failures can be distinguished from host-wide failures. Reconnect must not automatically resume a user-paused source. Retrying forever is safe only with bounded attempts per time period, coalesced obligations, bounded logs, and no growing task/thread population.

Reserve processing capacity for local sources separately from network workers. A global concurrency limit alone still permits blocked network operations to consume every slot. The independent checklist design reviewer also reviewed this recommendation on 2026-11-06 and identified that reservation as an important implementation condition; this advisory check is not network runtime validation.

Explicit retention is the recommended default, but changes a legacy operational policy. Independently review that behavior and its upgrade note. A new explicit cached-read mode and changed RAG defaults are separate reviewed work because current retrieval already permits some degraded-source cached reads. Neither the share's permissions nor cached data retention should be presented as a per-client authorization system.

## Evidence and Coverage

Codebase Memory project `local-rag` returned the MissingSourcePolicy/ReconciliationService definitions and older FilePolicy/status structure; bounded queries reported no pagination. It did not cover current WorkConfiguration/WorkService and other uncommitted additions, and indexed descriptions lag current code. Direct reads of the named current files and governing Markdown resolved those gaps. No live share, package deployment, performance test or destructive operation was performed. Recommendations are inferred from source behavior and the cited platform contracts, not runtime acceptance.

## Write Record

This analysis created this advisory report only. It did not modify the analyzed network-recovery code or its authoritative artifacts. The separately requested checklist refinement is tracked independently.
