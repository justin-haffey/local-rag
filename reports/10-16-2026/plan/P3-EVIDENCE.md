# P3 implementation and evidence

Implementation owner: lifecycle/web agent. Date: October 16, 2026. Final packaged installation and browser acceptance remain owned by the integrated delivery owner; implementation is not a claim that those gates passed.

## Delivered boundaries

- `HostApplication.Create(args)` is the production application factory used by the executable and in-process HTTP integration tests. The native host serves compiled Razor `/manage`, `manager.js`, `manager-links.js` and `manager.css`.
- `SourceCatalogService` owns registration and metadata; the legacy REST registration delegates its compatibility entry point. Project-file operations use the same P2 service as the editor. Website registration defaults to local with a separately selected owning project, while legacy unclassified sources require explicit scope selection before metadata save.
- `SourceLifecycleService` persists desired state in `source_indexing_state` independently of transient status. Pause writes `Pausing`, fences dispatch/scheduling/search, cancels the active source operation, drains its complete mutation gate, untracks its watcher again, then writes `Paused`. It returns Paused only after that drain. Source identity, metadata and existing chunks are retained.
- Scheduler, dispatcher, periodic reconciliation, startup and worker leasing consult desired state. Startup preserves interrupted Pausing/Paused even when the source root disappears. Resume persists Resuming and schedules full reconciliation; query visibility remains false through retries/successors, becoming true only after successful consistent completion with no successor. Startup repairs the crash window between persisting Resuming and replacing transient Paused status. Removal deletes the independent state; confirmed reset recreates the table lazily.
- Website folder listing is authenticated, lists ready drives/direct children only (bounded to 500), accepts absolute pasted/UNC paths, validates readability and rejects reparse-point roots/ancestors. Registration applies the same root validation. Existing overlap/file exclusions remain in effect.
- Browser sessions expire after 30 minutes and use HttpOnly/SameSite Strict cookies. Normal and management credentials remain distinct; management cookies require the separately verified management token. DataProtection keys are stored under the configured data directory and protected with current-user DPAPI on Windows. The launcher uses a one-use, 60-second opaque fragment ticket, erased before exchange. Long-lived tokens never enter browser storage or URLs. Cookie mutations require authenticated-identity-based CSRF checks plus exact same Origin, including when an invalid Bearer header accompanies a valid cookie.
- Missing model assets are deferred until actual chunking/inference so the manager and lexical retrieval can report degraded readiness. The system panel uses actual health and metrics snapshots.
- `Start-LocalRag.ps1` and packaged `LocalRag.Launcher.psm1` explicitly preserve legacy schema-v1 `weaviateEndpoint` and schema-v2 provider settings, reject malformed/contradictory settings, and clear inherited provider environment from a different root. The launcher uses a named endpoint mutex, shared per-user `client-token`/`management-token`, detached hidden host startup, liveness wait, authenticated winner connection and browser ticket handoff. The extension invokes that same launcher and leaves the host alive when the editor closes. The installer adds a Start Menu shortcut and permits manager-only installation when VS Code is absent. Provider locks remain the final writer guard.
- Publish and installer builds call `Test-ManagerPackage.ps1`, requiring launcher/static assets, compiled `Pages_Manage` assembly marker, launcher coordination contracts and PowerShell syntax. This is package-content validation, distinct from executing an installed launcher.

## Complete contributed-command inventory

Read from the current extension manifest after P2 additions. Labels do not imply browser editor navigation.

| Command | Website outcome |
| --- | --- |
| `localRag.markAsSource`, `localRag.indexFolder` | Add folder with metadata, or open existing details on duplicate registration |
| `localRag.toggleIndexing` | Durable Pause/Resume buttons; the old helper's destructive toggle was replaced and regression-tested |
| `localRag.refreshFolderIndex`, `localRag.reindexSource` | Reindex accepted state, poll actual source/recovery state; paused sources reject reindex |
| `localRag.showFolderStatus`, `localRag.showSourceStatus` | Table, details, bounded errors, timestamps and generation/recovery data |
| `localRag.search` | Explicit selected sources, explicit project config, or separately chosen all-catalog mode; mode, language/path, limit and vector weight |
| `localRag.openSearchResult` | Encoded VS Code URI handoff plus copyable absolute location and text preview |
| `localRag.copySearchContext` | Bounded text copy with source/file/line provenance |
| `localRag.removeSource` | ID-addressed management facade, exact source/root warning, existing prepare/confirm checks, drain/result and removal state polling |
| `localRag.openProjectConfiguration` | Read chosen project's config, validate, explicitly save with revision, copy/download |
| `localRag.useKnowledgeBase`, `localRag.removeProjectReference` | Selected source membership and editable explicit JSON; existing config validated before programmatic membership changes |
| `localRag.editKnowledgeBase` | Details metadata editor with revision conflict handling |
| `localRag.openManager` | Current `/manage` interface; extension and installed launcher can establish a browser session via one-use ticket |

Reset remains a separate maintenance section with management authentication, existing ownership verification and two explicit human confirmations. No browser restart button is presented. Shutdown is documented as ending `LocalRag.Host` in Windows Task Manager, then restarting through the shortcut.

## Executed evidence

| Evidence | Outcome |
| --- | --- |
| `artifacts/runs/p3-web/tests/p3-full-managed.trx` | 37 passed, 5 opt-in gates skipped: updated lifecycle/security/full-host/reconciliation/search suite, including queued-resume failure recovery, deterministic expired launch ticket/cookie and actual REST paused-search HTTP 409 regression |
| `artifacts/runs/p3-web/tests/p3-live-lifecycle-reset.trx` | 2 passed against real Weaviate/ONNX: current-source pause/restart/resume plus production HTTP exact-ID prepare/invalid-token/confirmed removal and confirmed reset, preserving source/sibling/data-directory files and an unrelated Weaviate sentinel object |
| `scripts/Test-LauncherSettings.Tests.ps1` | Passed legacy v1 + v2 selection, wrong inherited provider/path cleanup, six malformed/conflicting settings cases; this is module testing and does not claim installed launcher execution |
| `artifacts/runs/p3-web/tests/p3-existing.trx` | 34 passed: existing catalog, retrieval and reconciliation tests |
| `artifacts/runs/p3-web/tests/p3-lifecycle-security.trx` | 11 passed: durable pause/drain/retry/removal/maintenance/reset state; one-use tickets; folder traversal; actual in-process HTTP cookie/origin/CSRF checks including cookie plus invalid bearer regression |
| `artifacts/runs/p3-web/tests/p3-host-http.trx` | 2 passed, live provider gate skipped in this run: production Razor/static/session flow with missing provider/models; actual startup recovery of interrupted Pausing with missing source root |
| `artifacts/runs/p4-20261016-manager/tests/p4-live-lifecycle.trx` | Parent independently ran real Weaviate/ONNX disposable-source index → Ready → pause → edit/delete → stop/new host → still Paused → resume → hidden until consistent completion → lexical search → removal preserving source files. 1 passed, approximately 24 seconds |
| Extension TypeScript compilation and `test/sourceControls.test.js` | Passed compilation and 11 helper tests, including non-destructive pause/resume toggle |
| `test/managerWeb.test.js` | Passed editor handoff encoding for external roots, spaces, Unicode, `#`, `?`, `%` and UNC location |
| Latest Debug `dotnet publish` to `artifacts/runs/p3-web/publish-latest` + `Test-ManagerPackage.ps1` | Passed required assets, compiled Razor marker, launcher contracts and syntax; not an installed-package execution gate |

New full-host integration fixture directories are under `artifacts/runs/p3-web/<guid>` and retained with file-size/SHA-256 manifests. TRX files carry actual pass/fail outcomes; a manifest's presence alone does not prove success. The browser harness is opt-in `LOCALRAG_P3_BROWSER_HARNESS=1`, writes its disposable connection instructions to `artifacts/runs/p3-web/browser-connection.json`, and remains in the test process until the coordinator writes its stop file or the twenty-minute timeout expires.

## Parent browser verification

The second production in-process browser pass verified ticket removal/session establishment, drive/paste Unicode folder selection, text encoding of angle-bracket metadata, Ready lexical results with source/line provenance and encoded VS Code URI, copy success feedback, pause label/reindex rejection, HTTP409 search guidance with old cards cleared, resume hidden until Ready, metadata identity preservation, version99 project-edit byte preservation, and signout recovery preserving form input. Screenshot `artifacts/runs/p4-20261016-manager/manager-second-search.png`; parent harness exited Passed. Browser clipboard feedback does not itself prove an external/native clipboard bridge or an actual OS/editor handoff.

## Remaining acceptance boundaries

The source fixtures moved into repository artifacts/runs under the P0 containment rule. A directory label such as outside-workspace is not evidence of an actual path outside every editor workspace; that specific final acceptance still needs an external guarded fixture.

The integrated owner must attach executed browser evidence, both provider lifecycle results, current-source release provenance, final installer/repair preservation and the installed launcher/index/search/pause/resume flow. Native rebuild and installed package gates cannot be replaced with the development publish or fake-provider tests. An automatic review blocked the parent's earlier detached development-host shell launch; in-process production-host tests were selected as a narrower test method and do not count as installed launcher acceptance.

Native wrappers `EmbeddedProviderPauseRestartResumeReconcilesEditsAndDeletesBeforeSearchVisibility` and `ConfirmedEmbeddedHttpRemoveAndResetPreserveSourceFilesAndUnrelatedState` compile with the same production HTTP core, actual public host DI and fresh-manifest identity assertions. The native reset wrapper seeds and queries a real independent LanceDB store as its unrelated sentinel. These are pending execution until the hardened package is staged into the test output directory. Manual packaged steps are concrete in [P3-PACKAGED-ACCEPTANCE.md](P3-PACKAGED-ACCEPTANCE.md).

## Production ingestion investigation and nested-path correctness follow-up

The predefined actual production benchmark exposed a Windows separator mismatch that deleted just-indexed nested-file vectors. The coordinator now compares normalized chunk paths and deletes absent files using their native persisted identity. Real production HTTP regression passes both providers, including initial/unchanged search and edit/delete convergence. Historical affected catalogs need the documented remove/re-register recovery; ordinary unchanged reindex cannot be promised to repair absent vectors.

Actual warm initial-ingestion medians remain 2.564/2.019 files/s for LanceDB judged/synthetic and 2.813/2.225 for Weaviate. The unchanged lower engineering target of 10 files/s is not met and no optimization/waiver was introduced. Full fixed method, all repetitions, hashes, failure retention and diagnostic limits are in [production ingestion evidence](../evidence/P3-PRODUCTION-INGESTION.md). Native owns final post-fix provider regressions and package provenance.

The later reviewed guarded dynamic-padding implementation passed 330 strict production-parity gates and 10 focused/embedded HTTP checks. An unchanged full ingestion rerun now measures 14.954/21.478 files/s (LanceDB/Weaviate) for the judged corpus, while the predefined 9 KB-per-file synthetic control remains at 2.513/2.692 files/s, below the unchanged 10 files/s engineering target. This is a partial improvement with no waiver. The validated identity guard and remaining disposition are in [dynamic-padding evidence](../evidence/P3-DYNAMIC-PADDING.md). Candidate2 is preserved; native owns final regression/candidate3.
