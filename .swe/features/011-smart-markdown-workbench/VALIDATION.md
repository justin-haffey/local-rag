---
artifact_type: validation
id: VALIDATION-FEATURE-011
status: Accepted
owners: [Justin]
schema_version: 4
links:
  - relation: feature
    artifact_id: FEATURE-011
    path: .swe/features/011-smart-markdown-workbench/FEATURE.md
  - relation: design
    artifact_id: DESIGN-011
    path: .swe/features/011-smart-markdown-workbench/DESIGN.md
  - relation: evidence
    artifact_id: EVIDENCE-011
    path: .swe/features/011-smart-markdown-workbench/EVIDENCE.md
---

# Smart Markdown Workbench delivery validation

## Independent decision

Accepted for the solution-local FEATURE-011 delivery. The 2026-10-27 supported-browser observations and saved screenshots close the prior AC-009/010 evidence gap; the independent audit below closes AC-012. The current LocalGhost generation retains the previously audited automated, real-provider and HTTP evidence without executable drift. Justin's direct “Looks great” satisfies human portal acceptance, AC-013; his requested branding does not create another human gate. No unresolved source defect remains. Historical blocked/pending statements retain their original meaning and are superseded only by the specific later proof below. The supplementary schema download was not observed as a saved file; this limitation is disclosed, not represented as a passed download or an explicit feature requirement. No installation, deployment or architecture Current claim is made.

Final validator: `/root/final_delivery_review`, solution-architect, independent of outcome/design authorship, implementation, test execution and material repairs. Earlier source and receipt reviews remain attributable to `/root/workbench_reviewer`, who edited only review metadata and did not design or repair the solution. The final validator inspected existing evidence, current generation fingerprints, new browser receipts and saved screenshots; it executed no tests and changed only this validation record. Justin explicitly authorized available separate tester/reviewer agents because native SWE role routing is unavailable. This is solution-local delivery with LanceDB-only add-on support; all workspace types remain in scope.

## Initial source findings

| ID | Finding | Required resolution and proof |
| --- | --- | --- |
| R1 | Query-time conventions only change the document record's kind. The parser creates collection heading entities only when the original basename/declared kind is recognized as a collection. Therefore a custom `ROADMAP.md -> features` mapping omits identified feature entries, and `FEATURES.md -> briefs` leaves existing entry kinds as feature. | Preserve canonical heading candidates and project them consistently for the configured collection, including parent links and stable identities. Verify generic-to-collection, collection-to-different-collection, and shared-global/different-project conventions. AC-003/006/008. |
| R2 | Unsupported UTF-8 work parsing returns empty Content. FileIndexingService feeds that empty content to retrieval chunking, so previously supported UTF-16/BOM Markdown loses existing retrieval content/chunks. | Keep work diagnostics/non-editability while preserving the existing text retrieval behavior from the same raw byte snapshot. Verify initial UTF-16 ingestion and transition of an existing indexed document. AC-005 and the compatibility boundary. |
| R3 | The initial Work list renders a flat row and generic “Nested item” for every task because the document parent is non-null. It does not show actual heading/parent hierarchy; document and nested-task ancestry are indistinguishable. | Render actual document, heading, and task-parent context with meaningful navigation, including ancestors omitted by filtering or pagination. Verify in the browser with nested fixtures. AC-010. |
| R4 | WorkService's final multi-source consistency pass checks reconciliation generation/visibility but not metadata revision or owning project. Catalog ownership changes do not acquire SourceOperationGate. A source can move to another project after the first check and still be returned as complete for the previous project. The edit path also needs to ensure a formerly local source becoming global does not bypass the request's explicit-selection rule. | Revalidate membership and metadata revision consistently before returning a certified snapshot and before mutation. Add a deterministic metadata-change-during-read/edit test. AC-006/011. |

Findings were sent to the root coordinator for a consolidated author repair. No reviewer source repairs or test execution were performed.

## Initial coverage and residual risk (historical)

| Criterion | Source/test inspection | Independent status |
| --- | --- | --- |
| AC-001 | SmartMarkdownParserTests cover BOM/CRLF offsets, nested tasks, named lists, fenced/indented/quoted/HTML examples and explicit IDs. | Execution receipt pending; real UI hierarchy requires R3. |
| AC-002 | Parser and tests preserve unknown YAML and distinguish lifecycle/verification/approval declarations; malformed metadata disables edits. | Execution receipt pending. |
| AC-003 | Defaults and simple singular filename overrides are exercised. | R1 open; custom collection and global per-project projection coverage required. |
| AC-004 | Git snapshot and reconciliation tests cover nested ignore rules, negation, tracked files, changed rules and removed records. | Execution receipt pending; failures must retain prior state. |
| AC-005 | Backfill, SQLite reopen/cascade, rename, zero-chunk deletion and reset-schema tests exist. | R2 open; execution and real-provider/restart evidence pending. |
| AC-006 | Default project, foreign local, empty selection and queued generation are exercised. | R4 open; explicit globals, multiple local sources, exact config selections and per-project global conventions need proof. |
| AC-007 | Production MCP test enumerates/calls all three work tools; cookie-only endpoint exists. | Actual MCP receipt pending. Unsupported provider test currently checks service rejection only; prove MCP omission and REST gate without claiming Weaviate work functionality. |
| AC-008 | Totals, filters, pagination and separate declarations are implemented. | R1/R4 open; relationships/duplicate IDs across files and exact grouping proof needed. |
| AC-009 | Tabbed portal and compatible routes are implemented. | Actual browser navigation, keyboard, narrow viewport and existing manager regression receipts pending. |
| AC-010 | Text-node rendering, explicit project selection, source diagnostics and detail views exist. | R3 open; browser hostile-content, empty/error/stale state proof pending. |
| AC-011 | Exact byte patch, raw hash check, source gate and cookie/antiforgery checks exist; one-byte and external-edit tests exist. | R4 open; wrong-Origin, symlink/ancestor, non-task/stale identity and cross-file ambiguity tests plus live toggle round trip required. |
| AC-012 | Dedicated tester is executing attributable batches. | Immutable current receipts and final independent review pending; reported pass counts are not yet accepted evidence here. |
| AC-013 | User explicitly requires review of the running consolidated portal. | Direct Justin review pending; agent screenshots do not satisfy this criterion. |

The real-provider harness uses isolated development data and three workspace examples. Even after successful harness verification, it cannot establish installed-product/distribution acceptance. No such acceptance is required or claimed for this feature.

## Initial inspected generation

The following SHA-256 values were captured after source inspection while the findings were still present. They anchor this initial review only; author repairs require new test receipts and refreshed review. Other changed files and runtime artifacts must be bound by the tester's complete generation manifest.

| File | SHA-256 |
| --- | --- |
| src/LocalRag.Host/Application/WorkService.cs | B0B34637FB1F2258A41E27649D58434C6B33463142EA718F35F8CAB31DD44668 |
| src/LocalRag.Host/Infrastructure/Processing/SmartMarkdownParser.cs | AC3667E5A4F33D0F08DF52DCFA070F63B995595BEA28739E7E97E5D574827749 |
| src/LocalRag.Host/Infrastructure/Indexing/FileIndexingService.cs | 2596270B64A295B24397F7EB53A05643D5103DD7391B83538B5C6DFAED071626 |
| src/LocalRag.Host/wwwroot/workbench.js | 54EE8072E687A1229C042D19C5650B0EF454099221A3705B6998975CC7BA5DB0 |
| src/tests/LocalRag.Host.Tests/WorkIndexTests.cs | F2F417D3574DC68F1BBCDA50DA6F90DFFCD171B2ED6E4B2B9EBA97357A5AAD91 |
| src/tests/LocalRag.Host.Tests/WorkHostIntegrationTests.cs | 767D2FCB57B3EE64D482A28A4BBC5A6057BC095177508F0443F23EAFAEA638E0 |

## Approval Record

| Field | Value |
| --- | --- |
| Mode | Independent delivery review with direct human portal review |
| Author | Implementation authors are identified in EVIDENCE.md |
| Approver | `/root/final_delivery_review` for final independent technical delivery, reusing `/root/workbench_reviewer`'s attributable source/evidence audit; Justin for human portal review |
| Decision | Accepted: required feature evidence complete and direct human portal acceptance recorded |
| Recorded | 2026-10-27 final rendered-browser and generation audit; historical decisions retained below |
| Evidence | Final LocalGhost generation, 2026-10-27 browser receipt and criterion mapping below; Justin's direct “Looks great” approval |

Delivery review history: initial review cycle 0 returned source findings R1-R4 for one consolidated repair. Repair review cycle 1 source/coverage inspection completed on 2026-10-25; delivery repair cycles consumed: 1. This delivery history is separate from the accepted technical design's preserved cycle-1 decision and explicit user provider amendment. Preserve all observations and receipt failures through subsequent repair/review.

## Repair review cycle 1 — source and coverage

The initial findings above remain the historical record. On the repaired source generation below, R1–R4 are resolved by source inspection; this is not final delivery acceptance. No build, tests, browser automation, or implementation repairs were performed by the reviewer.

| Finding | Inspected repair | Remaining execution proof |
| --- | --- | --- |
| R1 | Parser version 2 retains identified heading candidates regardless of basename. WorkService projects collection entry kinds per request, removes candidates for singular documents, reparents affected tasks, and returns projected/resolved document items in detail. | Added generic-to-collection, collection-to-different-collection, singular reparenting, explicit globals and per-project convention tests await current receipts. |
| R2 | Unsupported work encodings retain diagnostics and no editable work items while BOM-aware retrieval decoding uses the same captured byte array. | Added UTF-16 initial ingestion and unchanged-content backfill/chunk-preservation test awaits current receipt. |
| R3 | Work rows group by source document, show heading breadcrumbs and actual parent links, and indent available ancestors. Detail provides the document parent tree with a disclosed 250-item/16-level display bound. Changing scope inputs clears the old view. | Browser verification must demonstrate nested and filtered/off-page parent navigation, scope invalidation and narrow viewport behavior. |
| R4 | Final read checks compare metadata revision, scope and owning project. SourceCatalogService metadata updates acquire the same injected singleton SourceOperationGate. Checkbox writes revalidate project membership under that gate and reject implicit local selection that has become global. | Added deterministic ownership-change-during-read regression awaits receipt. A deterministic checkbox selection-to-mutation ownership change/shared-gate serialization regression remains requested. |

Additional new test coverage was inspected for multiple local sources, global opt-in, empty/malformed/foreign project configurations, cross-file duplicate document IDs, non-task rejection, junction traversal rejection, wrong-Origin cookie writes, and actual Weaviate-host MCP omission plus Work REST rejection. These are inspected assertions, not claimed passing operations. Previous failed receipts remain failures and cannot certify this repaired generation.

| Repaired file | SHA-256 |
| --- | --- |
| src/LocalRag.Host/Application/WorkService.cs | 9A7580E910786F6C2B3A5861954D06462F49FEBA36817A4A3FD146C090DE19AF |
| src/LocalRag.Host/Application/SourceCatalogService.cs | 06BD528DF76F7EE4885D600CA1ED5DA1811A9EC512760689DEA9A962F05065D0 |
| src/LocalRag.Host/Infrastructure/Processing/SmartMarkdownParser.cs | 87B07F7AE515C87E2012187A99993249D4302C95816730D5C269366F3E310AFC |
| src/LocalRag.Host/Infrastructure/Indexing/FileIndexingService.cs | F2386795100641095917148E83C9A82AF58B7F2AD068C68FB289D4DC51523423 |
| src/LocalRag.Host/wwwroot/workbench.js | D7707A5415831997F218CDA2B005331C3D9A35F5AA2EB7A603AD3D70D26165AA |
| src/tests/LocalRag.Host.Tests/WorkIndexTests.cs | A4CFC41284649A19CBC25DD050169EB05CCBD8CBA9C1F6554A2850835BF9F04C |
| src/tests/LocalRag.Host.Tests/WorkHostIntegrationTests.cs | A4D9430C295BFF44014E8436ED6F4B4D872881A8FCE09C0C379E413AD78328DB |

Final acceptance remains pending current attributable test/runtime receipts, browser observations and direct Justin portal review. Screenshots and agent interaction do not satisfy AC-013.

## Subsequent receipt audit — no new repair cycle

On 2026-10-25 the independent reviewer inspected the following receipts, source manifests, logs and TRX results without executing tests. All referenced command-log and TRX SHA-256 values matched the actual artifacts. Both managed-batch manifest hashes and request hashes matched their receipts. All four 229-entry before/after source manifests were unchanged within their respective runs, and both live runtime manifests were unchanged within their runs. This is continuation of cycle-1 evidence review, not a new source repair decision; delivery repair cycles consumed remains 1.

| Receipt | Audited observation | Use and limits |
| --- | --- | --- |
| [core-20261025T061238270Z](../../../artifacts/workbench-verification/core-20261025T061238270Z/receipt.json) | Build passed; focused TRX contains 50 passed and 2 NotExecuted; managed TRX contains 245 passed and 37 NotExecuted, no failures. | Managed baseline for unchanged production source. NotExecuted cases are excluded from pass claims. |
| [targeted-20261025T062126565Z](../../../artifacts/workbench-verification/targeted-20261025T062126565Z/receipt.json) | Clean Release build, zero warnings/errors; all 14 WorkIndexTests passed. | Current production and test source matches its manifest, apart from evolving review documents. Added ownership-transition and shared-gate tests close the remaining R4 execution gap. |
| [live-20261025T061437368Z](../../../artifacts/workbench-verification/live-20261025T061437368Z/receipt.json) | JavaScript syntax checks passed. Live TRX contains 2 passed and 7 failed. The passing tests are ProductionLanceDbIngestionMcpCookieEditAndRestartPreserveWorkBoundaries and ConfirmedEmbeddedHttpRemoveAndResetPreserveSourceFilesAndUnrelatedState. | The aggregate receipt remains failed. Its two individually successful operations can be retained with their exact test identities and unchanged production generation; no whole-batch pass is claimed. |
| [live7-20261025T062201069Z](../../../artifacts/workbench-verification/live7-20261025T062201069Z/receipt.json) | All 7 selected live checks passed, zero skips/failures: four ActiveWritePause embedded scenarios, nested Windows paths, pause/restart/resume, and overflow/restart recovery. | Completes a nine-distinct-operation live evidence union with the two retained successes above. This is not a claim that the original batch passed. |

The current production/configuration source hashes match the managed baseline and both live manifests. The only non-review source differences from the earlier baseline/initial live run are five test files: ActiveWritePauseIntegrationTests, LanceDbReconciliationLiveIntegrationTests, ManagerHostIntegrationTests, WorkHostIntegrationTests and WorkIndexTests. Their current hashes match the targeted/live7 manifests. Fixture changes create independent Git roots; recovery diagnostics preserve failure context, and the added ownership tests exercise the requested race boundaries. Existing fault assertions remain present. The current WorkIndexTests SHA-256 is `7CEA24458A6F9A1EA00DD93AF44E75F789C6A7C9D1B36238135C76FE17D230B6`.

Across the two live runtime manifests, only LocalRag.Host.Tests.dll changed. The production host and recorded native/ONNX/runtime dependencies did not change. The staged native library SHA-256 is `E5FC231F96D06A2C24DC6FC480FC81C94BCA9E8810520F0F998D598B1633A8B8`. The successful recovery rerun explicitly uses repository-local `artifacts/nr`; the original native EnsureReady failure exposed only a generic error. Its exact cause remains unknown: neither a successful shorter-path rerun nor the other Git-fixture repairs establishes that path depth caused that failure.

### Current criterion evidence mapping

| Criterion | Audited evidence and current conclusion |
| --- | --- |
| AC-001 | Managed parser tests and targeted WorkIndex tests support AST exclusions, task/list structure, raw offsets and identity. Backend evidence sufficient; visible hierarchy is tracked separately under AC-010. |
| AC-002 | Passing parser tests support YAML validation, unknown metadata and separation of completion/verification/approval declarations. Backend evidence sufficient. |
| AC-003 | Passing query-time collection/reparenting and per-project configuration cases support the repaired conventions. Backend evidence sufficient. |
| AC-004 | Passing actual-Git nested/negation/tracked tests and reconciliation tests support ignore semantics and retirement; live recovery tests support continuing consistency. Backend evidence sufficient. |
| AC-005 | Passing backfill, UTF-16 retrieval preservation, zero-chunk/rename/cascade/reset tests plus production restart and live recovery support durable projection behavior. Backend evidence sufficient within the recorded fixture/native runtime. |
| AC-006 | Passing exact scope, explicit empty/foreign/malformed configurations, multiple locals, optional globals, per-project conventions and read/write ownership race tests support project isolation. Backend evidence sufficient. |
| AC-007 | Production work round trip enumerates/calls the three work MCP tools; managed Weaviate-host test verifies their omission and Work REST rejection while retaining legacy tool access. Backend/API evidence sufficient; no second-provider work functionality is claimed. |
| AC-008 | Passing exact totals/filter/page tests, duplicate-ID diagnostics, collection projection and production detail operations support backend queries. Visual source/detail usability remains under AC-010. |
| AC-009 | Managed HTTP/session/route regressions and JavaScript syntax checks passed. Actual tab navigation, keyboard behavior, narrow viewport and retained manager interactions remain unverified in a browser. |
| AC-010 | Source review supports text-node rendering, hierarchy, parent context and scope invalidation. Actual browser proof for hierarchy, off-page parents, hostile content, empty/error/stale states and all three workspace examples remains missing. |
| AC-011 | Targeted byte-preserving/stale/non-task/junction/ownership tests and actual production cookie/CSRF/wrong-Origin/MCP-bearer rejection plus edit-refresh round trip passed. Backend/API evidence sufficient; interactive browser behavior remains unverified. |
| AC-012 | Current attributable build, managed, focused and selected live receipts are audited. Required browser verification and final independent delivery decision remain pending. |
| AC-013 | Direct Justin review of the running portal remains pending. Agent observations or screenshots cannot substitute for it. |

The tester's [browser blocker record](../../../artifacts/workbench-verification/browser-20261025T062257317Z/browser-blocker-20261025T062613769Z.json) was inspected: the in-app browser was unavailable, and Windows Firefox automation stopped because URL policy enforcement was unsupported. No policy bypass was attempted. No browser screenshots, interaction success, responsive-layout success or human approval is claimed. The remaining delivery gates are actual browser evidence and Justin's review; this document remains Draft/Pending until those are resolved.

## Human review correction — dashboard and project drilldown

Justin reviewed the running portal and provided this direct feedback on 2026-10-25:

> I like whats there, but was hoping for a dashboard of some kind, or perhaps some type of heirarchical drilldown of project->list->tasks?

This records a real human review with corrections, not final acceptance. AC-013 now has an initial human observation; implementing, reverifying and obtaining review of the requested refinement remain pending. Earlier statements that no human review had occurred describe the earlier evidence checkpoint.

The coordinator proposes a UI-only refinement using the existing API: registered project cards on Overview; explicit project selection; source/document/list cards with checkbox progress and expandable task hierarchy; existing detail and guarded checkbox actions; Work retained as the full filtered explorer. This is a feasible extension of the accepted UI scope and backend contracts. No new backend capability, implicit global inclusion or cross-project task query is required. The reviewer has not implemented or tested this refinement, and this approach assessment does not approve its eventual delivery.

Implementation review boundaries:

- Build project cards from local catalog ownership, deduplicated by canonical project root; retain a manual explicit project path for projects represented only through selected global/configured references. A card click establishes the selected scope. Do not query all projects' tasks automatically or turn a missing project binding into an all-source query.
- Make project-to-list-to-task navigation visible. Document/source provenance should distinguish lists without requiring several extra navigation steps before tasks. Key groups by source ID, document identity/path and list ID, not by list label: repeated “Tasks” lists are separate source lists.
- Compute task progress only from checkbox-bearing items, including criteria; document/heading records are not tasks. Label it checked/total, never verified or approved. Nested tasks count once each; do not add parent subtotals again into project totals.
- Existing work/items pages carry per-response source generations and completeness, not a durable multi-page snapshot. Compare source generation/visibility signatures across pages and discard/restart a mixed scan. Bound requests/items and disclose limits; loaded-page progress must be labeled partial if capped, sources are excluded, or the page set is incomplete. Show exact backend project totals separately if retained, with their own freshness; do not imply they certify a partial list tree.
- Reconstruct task parentage using ParentItemId and list nesting/context. A parent missing from a capped or filtered page is unknown context, not proof that the task is a root. Preserve a detail/context route and disclose omitted nodes. Avoid cycles and excessive recursive depth in rendering.
- Bind every load, expansion and checkbox response to the captured project/source-selection generation. Project changes, global/config changes and refreshed source membership must invalidate in-flight work and old cards. A checkbox action refreshes affected progress after the server's pending reconciliation rather than certifying an optimistic total as current.
- Continue text-node rendering for Markdown-derived titles/labels. Use native keyboard-operable disclosure controls and explicit loading/empty/error/partial states; verify nested cards on a narrow viewport.

Verification remains proportional to this UI-only correction: preserve audited backend receipts while their source generation stays unchanged; obtain fresh syntax/appropriate portal checks and actual browser or explicit human observations covering project selection, duplicate list labels with provenance, nested tasks, partial/capped data, scope changes during loading, checkbox refresh, keyboard and narrow layout. AC-009/010 remain open, AC-012 final review remains open, and AC-013 requires follow-up on the correction. Prior backend failures and review history remain unchanged. This user-requested refinement is recorded separately from the original R1–R4 repair cycle; it does not consume another independent defect repair cycle by itself.

### Dashboard correction source review

The independent reviewer inspected the dashboard model, portal integration, Razor markup, styles and eight authored JavaScript fixture cases. The existing API/backend source is unchanged. Source inspection supports bounded all-item pagination (100 items/page, default 2,000-item cap), source-state/total/hash/identity consistency checks, distinct source/document/root-list grouping, inclusion of criterion checkboxes, bounded task traversal, text-node rendering, native disclosure controls, preserved detail links and captured-scope checkbox requests. Test execution and actual UI behavior are not inferred from these observations. The later `card.isConnected` expansion-state correction is present.

One source finding was returned for repair:

| ID | Concrete defect | Required resolution/proof |
| --- | --- | --- |
| UI-1 | Each successful catalog poll triggers refreshWork(true), normally every ten seconds. updateCatalogContext/drawProjectCards replace the project buttons, and refreshWork/drawDashboard clear and replace the list/task controls. A focused list summary, task checkbox or title is removed during ordinary keyboard use, even with an unchanged source snapshot. Remembering expanded lists does not preserve the focused element. | Avoid unnecessary automatic redraw or restore the same stable control's focus without crossing project scope; avoid disrupting an active checkbox mutation. Verify keyboard focus survives the normal poll while a list is expanded and while operating a checkbox. AC-009/010. |

This is the initial independent source review of the user-requested dashboard correction; no repair of UI-1 or final delivery decision is claimed. Historical backend acceptance evidence remains applicable within its source boundaries.

| Dashboard source reviewed | SHA-256 |
| --- | --- |
| src/LocalRag.Host/wwwroot/workbench-dashboard.js | EF2341C1A2A5B158B1402FD76B5EC97CABC34B490B12B9201ED135D8DD241640 |
| src/LocalRag.Host/wwwroot/workbench.js | 75788B083AB67315728297EFC53084421FBED0A22ED528782EDB8A2485B27C75 |
| src/LocalRag.Host/Pages/Manage.cshtml | 7BD56869D69F7247613B175397C296BCAA5DC03D5A107C6694A33219E0C00571 |
| src/LocalRag.Host/wwwroot/manager.css | 879CCAF81BA33ACC1B6A79DD29AAAAFA494AF272AA57DF82C7CD336291C3B7FA |
| src/tests/workbench-dashboard.test.cjs | 98505DD2843A857134CA86962E3DFABCABBE6CA60F6EE709C972820E29303EA2 |

### Dashboard UI-1 repair source review

UI-1 is resolved by source inspection at workbench.js SHA-256 `D43CEFB116D680C81786C94622AB718C7011A0EB9F1FB6B74252376AAF4624D0`. Stable project-card and dashboard signatures retain unchanged DOM nodes; background list loading no longer clears mounted lists. When a changed snapshot requires replacement, stable project/list/task/checkbox/parent keys restore the corresponding focused control if it remains present. Scope invalidation clears old lists and signatures, so restoration does not cross into a different project's stale cards. Native details retain expanded state. Catalog-driven refresh is suppressed while a checkbox mutation is in flight, and additional checkbox actions are rejected locally until that mutation completes.

The reviewer performed no execution or implementation. This is the first repair review of the human-requested dashboard correction, separate from the preserved original backend cycle-1 history. No further blocking source defect was found in this bounded repair. Fresh checks must cover the repaired JavaScript generation; actual keyboard focus, changed snapshots, checkbox refresh and responsive interaction still require browser/human observation. Justin's follow-up acceptance remains pending.

### Final dashboard correction receipt audit

The reviewer audited the following receipts and their retained logs on 2026-10-25. No new code review finding or additional repair cycle arose from this audit.

| Receipt | Verified observation | Applicability |
| --- | --- | --- |
| [Dashboard batch](../../../artifacts/workbench-verification/dashboard-20261025T063612080Z/receipt.json) | All five command-log hashes and the route/session TRX hash match. Build passed with zero warnings/errors; five route/session tests and eight dashboard model fixtures passed. | The aggregate remains acceptance-ineligible because workbench.js changed during capture (DD106E… to 75788B…). Current non-review inputs match its after-manifest except the subsequently repaired workbench.js. Build/route/model observations retain that exact scope; this is not an unchanged whole-batch pass. |
| [Expansion-fix syntax supplement](../../../artifacts/workbench-verification/dashboard-20261025T063612080Z/final-ui-syntax-receipt.json) | Records successful syntax validation at unchanged 75788B… generation. | Historical intermediate static check; superseded for current workbench.js by the final focus receipt. |
| [Final focus repair](../../../artifacts/workbench-verification/focus-20261025T063918584Z/receipt.json) | Syntax and fixture log hashes match. Before/after manifests are identical for workbench.js, workbench-dashboard.js and their fixture file. Current D43CEF… workbench.js passed syntax; all eight model fixtures passed, zero failures/skips. Receipt records HTTP 200 and served-text equality with that source hash. | Current static/model proof for the repaired generation. The fixtures test projection/loading, not DOM focus restoration. |
| [Fresh host HTTP delivery](../../../artifacts/workbench-verification/browser-20261025T063714056Z/http-delivery.json) | Records page HTTP 200, all six expected dashboard/login IDs present, and HTTP 200/source-text equality for the dashboard script, workbench script and stylesheet. | Asset/markup delivery only. The later focus receipt covers final workbench.js delivery; neither receipt proves rendered behavior. |

The final focus receipt uses the on-disk timestamp `063918584Z`. Its current workbench.js SHA-256 is `D43CEFB116D680C81786C94622AB718C7011A0EB9F1FB6B74252376AAF4624D0`, independently rechecked unchanged. Razor/CSS/backend remain at their tested dashboard-batch generation; prior audited backend evidence is not invalidated by this static JavaScript repair.

Fresh automated checks and HTTP delivery are now accounted for. AC-009/010 still require actual rendered keyboard/focus, responsive, hierarchy and state observations; AC-012 final independent delivery acceptance and AC-013 Justin's follow-up acceptance remain pending. The existing browser-tool limitation is unchanged. No screenshot, interaction success or final human acceptance is inferred from these receipts. Validation remains Draft/Pending.

## Human review correction — directory selection

Justin provided a further direct correction: “def need a file open box”. The requested outcome is a filesystem directory picker alongside pasteable path fields. This feedback is not final acceptance of either prior correction or overall delivery.

The coordinator proposes reusing the existing authenticated `/api/v1/folders` in-app directory dialog, with drives, folders, parent navigation and typed/network paths. Targets are Overview project, source root, source owning project, Project destination and metadata owning project. Typed path entry remains available. This is a compatible UI-only extension; no backend/authentication change or native Windows dialog behavior is claimed.

Independent review is pending the completed wiring. Review boundaries are: selection applies only to the target that opened the dialog; opening/canceling preserves existing values; successful selection dispatches input/change so project-scope invalidation remains effective; navigation/close/reopen generations discard obsolete responses and prevent stale selection; errors retain a usable path/navigation state; returning from the picker preserves appropriate focus and the existing metadata dialog context. The reviewer has not implemented or tested this correction. Its source and interaction evidence, plus Justin's follow-up review, remain required. This direct user correction is separate from the preserved defect-review history and does not itself consume another repair cycle.

### Directory picker and ghost source review

The coordinator relayed an additional direct user request to replace the W mark with an adorable simple ghost. The current Razor markup uses an inline decorative SVG ghost under an aria-hidden wrapper; the brand link retains its accessible “Workbench overview” label and the SVG is not focusable. This records the requested change and its source implementation, not a visual quality judgment or human acceptance.

Independent source review of the directory correction found no blocking defect. The pure picker controller binds a destination field per open, invalidates navigation responses by generation, clears selection before each navigation, and permits commit only after a successful current listing. Cancel/close clears the target without changing its input. The integration exposes all five intended target buttons while preserving typed paths; commits dispatch input and change events. Parent/drives/manual-path navigation remain available, and failed loads disable selection. Folder labels/errors use text rendering. Closing the dialog invalidates pending operations and restores focus to its opener; the underlying metadata dialog is left open. The existing authenticated API helper remains the only filesystem-listing route; no new backend/authentication or native Windows dialog capability is introduced.

Four authored controller fixtures cover destination isolation, cancellation/typed-path invalidation, out-of-order navigation and close/reopen responses, and error recovery. These assertions were inspected, not executed by the reviewer. The current code is ready for bounded verification and follow-up human review. Actual dialog focus/keyboard behavior, nested metadata interaction, narrow layout and ghost appearance remain unverified by this source review.

| Reviewed source | SHA-256 |
| --- | --- |
| src/LocalRag.Host/wwwroot/manager-folders.js | F164D8098749402FAF445D22EFF564F462423785347DE60CFDEE7EFC48E60AAA |
| src/LocalRag.Host/wwwroot/manager.js | 1C2F559B7DB54D663D2362E08AF1E54CB8A6EB99A1A0640BBF37CA19E1244A89 |
| src/LocalRag.Host/Pages/Manage.cshtml | B88291F3610AA672AE81746199CADB4863B0609CEF2DF5167985CA4C8DBB93C7 |
| src/LocalRag.Host/wwwroot/manager.css | 410002FFE4DC84B98F9B7FD7A11D397A1887D472FFA653981C20ED7CCD61C3C9 |
| src/tests/manager-folders.test.cjs | 3D14699C0564C8E849AFBB1D7174D3E2F3739693833695BABA7E784420E86AD3 |

No new defect repair cycle was needed for this correction source review. Validation remains Draft/Pending pending current execution evidence and the outstanding rendered/human review gates.

### Directory correction initial receipt and fixture repair

The [folders-20261025T073058960Z receipt](../../../artifacts/workbench-verification/folders-20261025T073058960Z/receipt.json) remains aggregate failed. The reviewer verified all five command-log hashes and the TRX hash: twelve Node fixtures passed, both script syntax checks passed, Release build passed, and the managed subset contains five passes and one failure. Its source manifest was unchanged during execution. The failure is HostFolderPickerSupportsAbsoluteUnicodeSpacesTrailingSeparatorAndLazyDirectChildren: Assert.Single observed two child directories instead of one.

The shared ManagerHostIntegrationTests.NewRoot helper now initializes Git, adding a `.git` child. The author changed only the folder test's fixture to browse a dedicated `folders` child beneath that shared scratch root. Independent diff review confirms that current-directory/trailing-separator, Unicode/spaces, exactly one direct child, exclusion of nested descendants, relative/missing-path rejection and drive-root assertions remain intact. Production picker code is unchanged. The repaired SourceLifecycleTests SHA-256 is `CD1C3BE68DE1E995A35C86A25746C5A250E0CAE700C47802CE938CF17EE3D9DF`. This is fixture isolation, not a relaxation of folder behavior. A passing focused rerun is still required; the original failure is preserved and not relabeled.

### Directory correction final bounded evidence audit

The reviewer audited [folders-retest-20261025T073229270Z](../../../artifacts/workbench-verification/folders-retest-20261025T073229270Z/receipt.json). Both command-log hashes, the TRX hash and before/after manifest hashes match their receipt. Release build passed with zero warnings/errors. All six selected tests passed: the repaired HostFolderPicker fixture, the production Razor/session/assets test and four ManagerRequestProtection cases. The receipt's copied scope label mentions WorkIndexTests, but its actual command filter and six TRX identities establish the narrower folder/route/request-protection execution; no WorkIndex execution is inferred from that label.

The only non-review manifest difference from the initial folders batch is SourceLifecycleTests.cs at the repaired hash above. Current non-review files match the rerun manifest, so the initial batch's twelve passing Node fixtures and two passing syntax checks remain applicable to unchanged production scripts. The initial aggregate remains failed; this focused rerun supplies the missing folder-fixture proof without rewriting that history.

The [folder HTTP delivery receipt](../../../artifacts/workbench-verification/browser-20261025T073250058Z/folder-http-live-receipt.json) records HTTP 200, all five target buttons and matching inputs, inclusion of manager-folders.js, exact ghost SVG equality with source, and source-equal HTTP 200 delivery of manager-folders.js, manager.js and manager.css at the independently reviewed hashes. Its current isolated harness is recorded as PID 44136, execution session 49607, port 5199, review root `artifacts/wb-review-20261025T073250058Z`. These are receipt-time observations; the harness has no terminal test-pass result while it runs.

Current evidence now supports the directory controller logic, existing folder behavior, Razor/asset delivery and authentication/request protection for this correction. No backend change was needed. Rendered picker target selection/cancel, nested-dialog focus, keyboard and narrow viewport behavior, dashboard interaction and ghost appearance still require actual browser/human observation. Justin's review corrections are recorded, but follow-up acceptance has not been supplied. AC-009/010, final AC-012 decision and AC-013 follow-up remain open; Validation remains Draft/Pending. This receipt audit adds no defect repair cycle.

## Human review correction — expired session in the folder picker

Justin reported that the folder buttons appeared nonfunctional. The coordinator reports that the supplied screenshot shows a 401 expired-session response while the modal is open. This is a direct human usability correction, not acceptance; prior HTTP/controller checks did not exercise the complete expired-session modal recovery interaction.

The proposed UI-only correction retains authentication: reveal an inline sign-in form inside the picker only for HTTP 401, fetch a fresh antiforgery token from GET `/workbench` before session POST and again after the identity changes, then retry the current folder listing. Main-page sign-in uses the same helper. Preserve existing form values, picker destination and typed path without a page reload; do not persist tokens or relax backend authorization. Empty pickers start at the explicitly requested `C:\Users\justin\Source\Organizations\Ghostworx\` via a default-path attribute; existing typed/selected paths take precedence, and Drives remains an explicit root-navigation action.

This approach fits the existing session and folders endpoints. Frozen-source review remains pending. Specific review boundaries are: distinguish 401 from permission/validation errors; obtain antiforgery tokens from trusted same-origin markup and handle missing tokens/fetch failures explicitly; rebind the token after authentication changes; preserve ordinary versus management session behavior; submit credentials only through the explicit sign-in action and clear them appropriately; discard stale authentication/navigation responses after close/reopen/target changes; retry the latest intended folder rather than an obsolete one; keep cancel and main-page inputs usable. No reviewer implementation or execution has occurred. Browser availability remains constrained despite an ambient tab; no unsupported browser bypass is authorized or claimed. This correction adds no repair cycle merely by being requested.

### Expired-session correction initial source review

The frozen source correctly distinguishes folder 401 responses, refreshes same-origin antiforgery markup before/after sign-in, retains backend authentication, and applies the requested default only when opening an empty field. The screenshot's 401 establishes an expired/missing-session failure; no successful browser click or recovery has been observed by the reviewer. Seven controller fixtures were inspected but not executed here.

Two concrete correction defects were returned to the author:

| ID | Finding | Required resolution |
| --- | --- | --- |
| AUTH-UI-1 | signIn(form) awaits refreshCsrf before constructing FormData, then unconditionally resets that shared form after the session POST. Cancel/reopen can clear or replace the form contents during either await. The old submission can therefore read credentials entered for the new picker session or erase the new entries when its old response arrives. The pickerSessionGeneration guard runs only after signIn has already performed these side effects. | Capture the submitted payload before any await and guard later continuation/form mutations against the originating picker session. Verify with deferred responses and close/reopen while sign-in is pending; new-session inputs must not be submitted or cleared by the old operation. |
| AUTH-UI-2 | After an explicit Drives navigation with an expired session, the login retry uses pickerPath or the default rather than the attempted empty path. The action resumes the previous directory instead of drive roots. | Preserve the latest intended navigation value, including the meaningful empty roots request, and retry that exact intent after sign-in. Include expired-session Drives coverage. |

These are initial source findings for this human-requested recovery correction. The reviewer made no source repairs and no test execution. Follow-up source review, current execution evidence and actual human/browser recovery remain pending; prior evidence and correction history are preserved.

Initial reviewed recovery generation: manager.js SHA-256 `AED7555F307EFC08FEA42ED0D525B7838C585C4BFA5202EB00164A0F921DA227`; manager-folders.js SHA-256 `AF9B42BFA42A4B847CC9BD6D039B518C4C25F011C72DEA29D21F817B0E181940`.

### Expired-session correction repair review 1

AUTH-UI-1 and AUTH-UI-2 are resolved by independent source inspection. The new manager-session helper copies the submitted credentials synchronously, serializes authentication attempts, checks originating-session currency before POST and before success/form reset, and suppresses stale errors. It still refreshes identity-bound protection after a completed authentication even if the originating picker closed. manager.js supplies the picker-open/session-generation predicate and retries only after a current successful result. The picker controller retains intendedPath separately from the displayed listing, including an explicit empty Drives request; retry uses that value, and typed input updates it while invalidating selection. The session helper loads before manager.js.

Four authored deferred session tests cover credential snapshotting, cancellation before POST, close/reopen during authentication with serialized identity refresh, and retry after failure. An additional picker case covers expired-session Drives retry. These are source-inspected fixtures, not reviewer-executed tests. No further blocking source defect was found in this bounded repair. This is repair review 1 of the user-requested expired-session correction; earlier backend/dashboard histories remain distinct and unchanged.

| Repaired source | SHA-256 |
| --- | --- |
| src/LocalRag.Host/wwwroot/manager-session.js | 01BC02972BEA4A2C763584A45213C072EF89182E07AEBFA222A9ADF3BFEDAF32 |
| src/LocalRag.Host/wwwroot/manager.js | 49F0B99DCB4C904D7E15563794282FCDC4797252F354DBD4FEE96618B7544CF7 |
| src/LocalRag.Host/wwwroot/manager-folders.js | ADCB6B10ACB8F10AB89A861F3A75FD60AC9E9ECE73A812F035F6E141350E9FA5 |
| src/LocalRag.Host/Pages/Manage.cshtml | 366A7493E841DFA1F6141F92BEA49E1F65F36F3FCB33C1675F519DFA39D58EE5 |
| src/tests/manager-session.test.cjs | CA5A7F33C85F86C8AE6CAFF1B5EF1D77D23F9610FCF3A3C0E3E254AB954BC9B6 |
| src/tests/manager-folders.test.cjs | 4C4C664DDF0254C2B48CAC2BDE5A363F77B5B07CD3BDE983F166D9E75A6AA7CA |

Current tester receipts and actual rendered/human recovery remain pending. The reported 401 screenshot explains the original failure and does not demonstrate successful sign-in, folder navigation or selection. Validation remains Draft/Pending.

### Expired-session correction final evidence audit

The reviewer audited [session-final-20261025T074302547Z](../../../artifacts/workbench-verification/session-final-20261025T074302547Z/receipt.json): all seven command-log hashes, the TRX hash and both manifest hashes match the saved artifacts. Twenty Node fixtures passed with zero failures/skips, four JavaScript syntax checks passed, Release build passed with zero warnings/errors, and all six selected folder/route/request-protection tests passed. Current non-review inputs match the after-manifest.

The broad receipt remains unchanged with changedDuringRun=true and acceptanceEligible=false. Independent manifest comparison confirms its only change is EVIDENCE.md, exactly as recorded in [executable-input-continuity.json](../../../artifacts/workbench-verification/session-final-20261025T074302547Z/executable-input-continuity.json). No production, test or build input changed. The reviewer therefore accepts these bounded execution observations as current-code evidence without relabeling the original broad receipt or treating them as whole-delivery acceptance.

The [auth recovery HTTP receipt](../../../artifacts/workbench-verification/browser-20261025T074331679Z/auth-recovery-http-receipt.json) records actual anonymous folders 401, missing/wrong antiforgery 403, valid session login 200, renewed identity-bound antiforgery token, and authenticated folders 200 at the requested Ghostworx root with six child directories. Default-path, inline-login and session-script markup are present, and five served assets match source. The current workbench script also suppresses automatic navigation to System when the picker is open; its recorded/current hash is `E042D78CBA3FEB291EE627BF34A7087673006BB449879DE288DFB4A5E4931D3D`. The receipt records isolated host PID 46424, session 41008, port 5199 and review root `artifacts/wb-review-20261025T074331679Z`; these are receipt-time runtime observations, not a completed harness test or installed-product validation.

Current automated/controller and real HTTP authentication recovery evidence is now accounted for. No source review blocker remains in AUTH-UI-1/2. Actual modal sign-in, cancellation/reopening, focus, navigation/selection and responsive presentation still need rendered/human observation. The screenshot established the earlier 401 failure only; HTTP success does not prove button-click recovery. Justin's follow-up acceptance remains absent. AC-009/010, final AC-012 decision and AC-013 follow-up remain pending; Validation remains Draft/Pending. This audit adds no repair cycle.

## Human-requested Work conventions schema and example

Justin requested schema/example help inside the Project tab's Work conventions accordion. This is an additional requested refinement, not final acceptance. The reviewer compared the published JSON Schema and explanatory/example markup with Application/WorkConfiguration.cs; no blocking mismatch was found. Only schemaVersion is required and must be 1; workspaceType defaults to general and is otherwise a nonblank string bounded to 80; filenameKinds is optional object/null with at most 100 entries, nonblank basename patterns bounded to 120 without slash/backslash/colon, and nonblank kind strings bounded to 80. Unknown instance properties are rejected, so the help correctly directs editor association rather than placing `$schema` in the configuration instance.

The example follows this contract. The text correctly states first matching case-insensitive basename pattern, explicit front-matter kind precedence and fallback to built-in classification. Runtime-only duplicate-key, file-size, Unicode and filesystem limits remain explicitly authoritative; the editor schema is not represented as a substitute for runtime parsing. Schema display and download share one file, Razor encodes the displayed text, and copy actions reuse the existing text clipboard/fallback helper. HostEnvironment injection resolves the web-root schema file. Parser/backend behavior is unchanged.

| Reviewed refinement source | SHA-256 |
| --- | --- |
| src/LocalRag.Host/wwwroot/schemas/localrag-work.schema.json | B2AFE2CEEEC1DD9C06964D70810BE8E2235C2255DA675955AAA67DF5361BE2B1 |
| src/LocalRag.Host/Pages/Manage.cshtml | E2369F1B97B42D7561043001323E0B6C6C2681F19F4DA6F85D793E30A8D3D8CA |
| src/LocalRag.Host/wwwroot/workbench.js | 49E3368C1F3ABEB1FD7F35220A8A77DF852E1983A0C879F80FAFD617B72FDE1C |
| src/LocalRag.Host/wwwroot/manager.css | 35BE896BFB0146638706CB4D1109BDFF26B49199E1CE04D4B7D9C4918400D526 |

This bounded source review performed no implementation or execution. Current build/schema/HTTP receipts remain pending, and source review does not demonstrate rendered accordion/copy/download interaction. No defect repair cycle was introduced. Existing browser and follow-up human acceptance gates remain open; Validation stays Draft/Pending.

### Work conventions final bounded evidence audit

The reviewer audited [conventions-20261025T075231397Z](../../../artifacts/workbench-verification/conventions-20261025T075231397Z/receipt.json). Build/focused log hashes, TRX hash and before/after manifest hashes match; source inputs remained unchanged and current non-review inputs match the manifest. Release build passed with zero warnings/errors and five route/session/request-protection tests passed. The receipt's copied scope text mentions WorkIndexTests, but actual filter/TRX scope is the five portal/request-protection cases; no WorkIndex rerun is inferred. The [syntax receipt](../../../artifacts/workbench-verification/conventions-20261025T075231397Z/syntax-receipt.json) matches the current script/log hashes and records a successful workbench.js syntax check.

The [schema-validation record](../../../artifacts/workbench-verification/conventions-20261025T075231397Z/schema-validation.json) identifies PowerShell 7.6.5 Test-Json -SchemaFile and the reviewed schema hash. All twenty positive/negative cases have expected results: the published example, minimal/default/null-map forms, required/version/type/unknown-property rules, blank values, length boundaries, forbidden pattern separators and map-size boundary. This verifies the published editor schema for those cases; duplicate JSON keys, runtime byte limits, links and .NET Unicode semantics remain outside that schema check, as documented.

The [conventions HTTP receipt](../../../artifacts/workbench-verification/browser-20261025T075344907Z/conventions-http-receipt.json) records page/schema HTTP 200, exact schema-source equality, safely escaped embedded schema whose decoded text matches, a valid displayed example, copy/download control markup, runtime caveats, and matching workbench.js/manager.css assets. It records preview PID 46928, execution session 14915, port 5199 and review root `artifacts/wb-review-20261025T075344907Z`; these remain receipt-time observations of a running harness, not a terminal test success.

Current automated and HTTP evidence for this help-content refinement is accounted for. No new source defect or repair cycle was introduced. Actual accordion, clipboard/download, picker/dashboard behavior and responsive presentation still require rendered/human review. Follow-up human acceptance and the final independent delivery decision remain pending; Validation stays Draft/Pending.

## Direct human acceptance and requested LocalGhost branding

Justin explicitly approved the current reviewed portal: “Looks great”. This records acceptance of the pre-rename portal following the dashboard, picker, session-recovery, ghost and conventions-help refinements. It satisfies the direct human-review acceptance requirement of AC-013 for that reviewed UI. The comment does not establish that Justin exercised keyboard navigation, narrow viewport, every error state, hostile-content rendering or clipboard/download behavior; those observations are not invented. Earlier pending-human statements are historical checkpoints, superseded by this explicit acceptance.

Justin also requested the application name LocalGhost, reflecting localhost and agentic AI management. The proposed mechanical scope covers Workbench/title/footer/schema help, VS Code display/category/menu/status/messages, installer product/UI/Start-menu labels, launcher messages, assembly Product/Description and human-readable errors. No installed host or deployment change is included. The requested text rename itself requires no additional human approval.

The compatibility boundary is appropriate: retain LocalRag assembly names/namespaces, executable/storage/install paths, environment/configuration filenames, extension identity and localRag command/settings keys, MCP tool names, cookie/data-protection identity and installer AppId. Product/Description/display labels can change independently of those identities. Installer shortcuts may receive LocalGhost labels without changing their launch targets; review upgrade/cleanup strings for accidental duplicate shortcuts or old/new uninstall identity mismatch. Error text changes must preserve structured error codes, route names and machine-parsed protocol fields. Schema title may change while its existing URL and configuration instance contract remain stable.

Remaining final audit: inspect the scoped rename diff for technical-identity drift; obtain current checks appropriate to the changed .NET, extension, launcher/installer and portal artifacts; bind those receipts to the final generation; reconcile any remaining explicitly required rendered evidence without claiming it from static/HTTP tests or broad human approval. Existing audited backend evidence remains reusable where executable behavior/identity is unchanged. No deployment/installed-product result is required or claimed. This user-requested branding extension does not itself consume a defect repair cycle. Validation remains Draft/Pending final technical audit; no renewed approval is requested solely for the authorized brand text.

## Final LocalGhost source and evidence audit — 2026-10-25

The independent scoped diff review found no technical-identity regression. Host assembly/namespaces and executable paths, LocalRag configuration/environment/storage names, extension publisher/name and localRag command/settings/view IDs, MCP contracts, cookie/data-protection names and installer AppIds remain stable. Human-facing Product/Description, portal, schema titles, extension, launcher and installer labels now use LocalGhost. The initially missed Explorer display label was corrected to LocalGhost Search without changing localRag.main. The installer retains executable/data/output paths; UsePreviousGroup=no selects the new display group, and InstallDelete targets only the known old Local RAG Manager.lnk in the appropriate normal or isolated legacy group. This is source review, not proof of an installed upgrade. No reviewer implementation or test execution occurred.

The reviewer independently verified all nine command-log hashes, TRX hash and both manifest hashes in [branding-20261025T082600120Z](../../../artifacts/workbench-verification/branding-20261025T082600120Z/receipt.json). The immutable batch records unchanged inputs, Release build with zero warnings/errors, 247 managed passes and 37 NotExecuted opt-in cases, 20 Node controller/model passes, five successful JavaScript syntax checks and extension tests. Actual managed TRX outcomes govern; the receipt's copied scope description understates the full managed-suite command. The 37 NotExecuted cases are not claimed as passes. Previously audited explicit native/live operations remain separately attributable evidence; their original failed aggregate and unknown initial native failure cause are preserved.

Current non-review inputs differ from that batch in exactly three files: the extension display label, its test expectation, and four installer-helper human error messages. [The final extension rerun](../../../artifacts/workbench-verification/branding-20261025T082600120Z/extension-final-20261025T082724442Z/receipt.json) binds both extension files to unchanged before/after hashes; its log hash matches and all 46 tests passed with no skips/failures. [The helper supplement](../../../artifacts/workbench-verification/branding-20261025T082600120Z/installer-helper-final-20261025T082909350Z/normalized-diff-receipt.json) matches the current script hash and records zero PowerShell parse errors. Independent diff inspection confirms four human strings only. Its initial false comparison remains preserved; the correction explicitly accounts for inconsistent CRLF/LF normalization rather than silently rewriting the earlier result. No backend or portal input changed after the primary batch.

The final extension identity receipt confirms unchanged ghostworx-llc.local-rag identity, command keys, configuration keys and Explorer IDs. Launcher/module PowerShell parse receipts report zero errors. Schema JSON parses and static installer contract checks passed. ISCC was unavailable in the tested locations; no compiler/preprocessor, installer creation, installation or upgrade result is claimed. Installation/deployment is outside this feature's accepted delivery scope, so this is a distribution limitation rather than an invented feature acceptance requirement.

The [branding HTTP receipt](../../../artifacts/workbench-verification/browser-20261025T082740980Z/branding-http-receipt.json) records HTTP 200, LocalGhost title/header/accessibility/footer/schema labels, preserved technical host name, exact schema delivery and six source-equal assets. The reviewer confirmed those asset hashes still match current source. Preview PID 24540, session 38260 and port 5199 are receipt-time harness observations; they do not establish terminal success or an installed deployment. The browser-availability receipt still has no enabled browser surface and no unsupported bypass attempt. There is no rendered-branding screenshot or browser interaction claim.

Reviewed final generation is the primary unchanged-input manifest plus the two bounded supplements above. Feature SHA-256: `5903568060D2E5DA345AE1FE772A3483008372615B9C9C801072993822C98C92`; Design: `1813DD91EAD50CE14B767B0B30720AC05C6A514427E240749718F5511729CD3F`. Final extension package: `E28AF1824C98464CFDE7E1E8210CC54B8AE1D96EBD4407301CF053B7BA14B949`; menu test: `2EDC75EC28D575E8E8AC76D6F8F0DE35B90F6622596AC323B10154B238E23013`; installer helper: `7D6276E8FEDA91A8F3AEE24CB51CE6A1F458D6853833FD3643783B68984056B3`. Subsequent edits to review/evidence metadata do not certify changed executable inputs.

### Current criterion findings

| Criterion | Current evidence and finding |
| --- | --- |
| AC-001/002 | Satisfied by reviewed parser/YAML fixtures and audited passing managed execution; declarations remain distinct from actual verification/approval. |
| AC-003 | Satisfied by repaired query-time conventions, custom collection/global-per-project fixtures and current passing managed evidence. |
| AC-004 | Satisfied by real temporary-Git ignore/reconciliation fixtures and audited execution. |
| AC-005 | Satisfied by durable projection/backfill/reset/zero-chunk/restart tests and separately audited successful native ingestion/restart operations. UTF-16 retrieval compatibility repair remains covered. |
| AC-006 | Satisfied by explicit scope/global/config/checkouts coverage and deterministic metadata-ownership read/write gate regressions in audited targeted/current managed receipts. |
| AC-007/008 | Satisfied by actual MCP listing/calls, unsupported-provider omission/REST gating and reviewed bounded filter/detail/aggregation tests; no Weaviate work support is claimed. |
| AC-009 | Implementation and automated manager/session regression checks pass. Required keyboard and narrow-viewport browser review remains unverified. |
| AC-010 | Dashboard hierarchy/provenance/duplicate/nested-list models pass, source text rendering and generation guards were reviewed, and Justin accepted the portal. Required browser happy/negative/hostile-content paths and actual screenshots remain missing. |
| AC-011 | Satisfied by exact-byte/conflict/auth/path/ownership tests plus previously audited actual toggle/reindex round trip. Separate expired-session controller and real HTTP protection/recovery checks pass; these do not assert rendered modal operation. |
| AC-012 | Blocked because required AC-009/010 browser evidence is missing. Automated/runtime receipts and independent source review are otherwise accounted for. |
| AC-013 | Satisfied by Justin's direct “Looks great” acceptance of the reviewed portal; requested branding does not create a new human gate. |

**Final independent decision: Blocked on evidence, not a source rejection.** The installed swe-validate contract states, “Missing/failed/stale required checks cannot pass.” FEATURE-011 explicitly calls for the browser observations above, so the reviewer cannot silently replace them with HTTP/controller tests or a broad human approval. Completing those bounded observations on a supported browser, or an explicit owner change to the required evidence contract with its limitations recorded, is the remaining path to a final acceptance decision. No new permission question or repeated branding approval is requested here. Preserve all failed/stale receipts and review cycles. This audit adds no defect repair cycle; no installation, deployment, or architecture Current claim is made.

## Final supported-browser delivery audit — 2026-10-27

The earlier evidence blocker is now resolved by actual supported browser operations, not by a waiver or reinterpretation of the criteria. Tester `/root/final_browser_verification` restored the isolated production-host harness and used the supported ChatGPT in-app browser in a hidden subagent tab. No native Windows policy bypass was used. [Browser observations](../../../artifacts/workbench-verification/browser-20261027T095431447Z/browser-observations.json) record each action, actual result and tool limitation. [Runtime continuity](../../../artifacts/workbench-verification/browser-20261027T095431447Z/runtime-continuity.json) binds the served assets, native/runtime binaries and live preview to the source generation. The preview observation identifies port 5199, listener PID 43288, tester session 4851 and isolated root `artifacts/wb-review-20261027T095431447Z`; a running harness is not claimed as a terminal test pass or an installed deployment.

The independent final validator verified all 37 entries in [artifact-hashes.json](../../../artifacts/workbench-verification/browser-20261027T095431447Z/artifact-hashes.json) against the saved files. All hashes matched. The 236-entry before/after source-continuity manifests had no changes during the browser batch and matched the checkout at audit time. Relative to the primary branding baseline, only review metadata and the same three already-audited extension/helper supplement files differed. Their current hashes match the preceding final audit; no new executable drift was found. The six served CSS/JavaScript assets equal source, and the schema delivered over HTTP and copied from the rendered UI equal source. Browser receipt SHA-256: `B46FFA88DCF36E71E688A441752247628F034539535D2CA8BABA5129C2B2E5BF`; artifact hash-list SHA-256: `86958C49A711ABB1501504CA1266CA40C9DA28C8DFEA393E87CDD2B7DBCA488D`. Later evidence/validation metadata updates do not change the certified executable generation.

The validator visually inspected the saved desktop dashboard, checkbox update, paused-source, hostile-content, conventions-help, final software dashboard and narrow overview/task/picker screenshots. They agree with the receipt's observations: source-bound project/list/task presentation, updated checked counts, clearly labeled partial exclusion, literal markup in task/source context, visible schema help and a single-column narrow layout with scrollable dialogs. Keyboard observations come from the tester's actual supported browser actions, not from screenshots alone. The receipt preserves an initial locator timeout caused by targeting text instead of its summary, and a post-toggle locator wait timeout after the accessible name changed; the successful resulting actions were observed separately and no duplicate checkbox click was made.

### Final criterion disposition

| Criterion | Final evidence and independent disposition |
| --- | --- |
| AC-001/002 | Satisfied. Reuse the preceding audited parser/YAML fixtures and current passing managed generation; no parser input changed. |
| AC-003 | Satisfied. Audited query-time conventions/custom collection fixtures remain current. The requested schema, property reference and example additionally rendered, expanded and copied successfully in the browser. |
| AC-004 | Satisfied. Audited real-Git ignore/reconciliation fixtures remain current. |
| AC-005 | Satisfied. Audited persistence/backfill/reset/restart/zero-chunk tests and separately attributable real-provider operations remain current. No skipped opt-in case is relabeled as passed. |
| AC-006 | Satisfied. Audited project/global/config/checkouts and ownership race tests remain current. Browser switching displayed distinct software, creative and operations project types and lists. |
| AC-007/008 | Satisfied. Audited actual MCP listing/calls, unsupported-provider gates and bounded exact aggregation/filter/detail tests remain current. No Weaviate work support is claimed. |
| AC-009 | Satisfied. Actual ArrowRight traversed all six tabs; Home/End selected the expected tabs at the narrow viewport. Enter expanded a list and Escape dismissed details. At 390×844, overview/catalog document width equaled client width (375px), task dialog fit within it, and overview/task/picker/catalog screenshots showed usable responsive presentation. Existing manager/route regression evidence remains applicable. |
| AC-010 | Satisfied. Actual project → list → task drilldown and source detail, empty filtered results, paused-source partial exclusion and resume, and hostile-content literal rendering were observed and captured. The tester found zero injected hostile image/script DOM nodes. Existing duplicate-name/nested-list and stale-generation model fixtures remain the proof for their deterministic cases; this browser batch does not claim new duplicate/nested fixtures or every possible race. Justin's direct dashboard/portal acceptance remains recorded. |
| AC-011 | Satisfied. Prior exact-byte/conflict/auth/path/ownership and live round-trip evidence remains current. The browser additionally toggled the isolated creative task, observed reindexed progress change from 1/3 to 2/3 and saw `[x]` in search source text. Folder recovery also exercised the earlier 401 correction through actual inline sign-in, preserving Drives intent and the Project tab. |
| AC-012 | Satisfied. The attributable current automated/runtime receipts, new required rendered observations/screenshots and this independent adequacy/generation audit now cover the explicit feature checks. |
| AC-013 | Satisfied. Justin's direct “Looks great” acceptance remains authoritative; neither tester nor reviewer substitutes their own judgment for it. Requested LocalGhost display naming introduces no renewed human gate. |

The browser also confirmed the requested Ghostworx default, subfolder opening/selection with focus return, typed-path navigation, a meaningful invalid-folder error with unavailable selection and working Cancel, and Escape preserving the destination after inline recovery. Work conventions and its JSON-schema accordion opened; actual example/schema clipboard contents were retrieved. These observations close the prior refinement evidence gaps without altering implementation.

### Residual limits and final decision

The supplementary **Download schema** action did not yield an observable saved download: both click-plus-download wait and supported `downloadMedia` timed out after 10 seconds. [The retained observation](../../../artifacts/workbench-verification/browser-20261027T095431447Z/download-observation.json) records the exact `/schemas/localrag-work.schema.json` href and `localrag-work.schema.json` download attribute. The page stayed on Project, the schema was delivered exactly over HTTP, and its browser clipboard copy succeeded. No saved-file success is claimed, and the available evidence does not establish whether the timeout is browser tooling or download behavior. The user requested schema/example help and the explicit FEATURE checks require rendered browser interaction coverage; they do not require a saved schema-download artifact. This supplementary observation therefore remains a disclosed limitation, not an invented passing check or an unmet explicit acceptance criterion.

Inno compiler/installation/upgrade verification remains outside this accepted feature delivery scope, as previously documented. This decision covers source implementation and its isolated reviewed runtime; it does not authorize or claim installation, deployment, external distribution, Git publication or Current operational architecture. Historical failed receipts and repair histories remain intact. No source repair occurred in this final evidence audit, so no repair cycle is added.

**Final independent decision: Accepted**, by `/root/final_delivery_review`, on 2026-10-27. All explicit FEATURE-011 acceptance criteria are satisfied by the combined attributable evidence and direct human acceptance. This supersedes the 2026-10-25 evidence-only Blocked decision solely because the missing supported-browser observations now exist.
