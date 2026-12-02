---
artifact_type: enhancement
id: ENH-002
status: Active
owners: [Justin]
schema_version: 4
links:
  - relation: refines
    artifact_id: FEATURE-011
    path: .swe/features/011-smart-markdown-workbench/FEATURE.md
---

# Configurable checklist files and categories

## Outcome and value

Justin requested a dynamic, web-manageable list of files supplying checklists, with workspace configuration when it fits the existing architecture. Current ingestion already parses every eligible `.md` and `.markdown` file; the static filename conventions classify work. Expose both selection and classification through the existing `.localrag-work.json` and Project tab.

## Eligibility and impact

Solution-local refinement of Smart Markdown Workbench. Retain canonical source-level parsing and per-project query-time conventions. No provider, database migration, new parser, remote writer or new ingestion pipeline. Web configuration writes are externally visible and affect derived work visibility, so independent design and delivery review are required. Preserve all pre-existing dirty files. Existing FEATURE-011 design is the architecture baseline; this refinement extends work configuration beyond classification to project work-view selection, without changing source membership or RAG indexing.

## Scope and design

Keep schemaVersion 1 compatible with existing files; add optional `checklistInclude` and `checklistExclude` arrays and `useDefaultFilenameKinds` boolean. Omitted/null includes select all supported Markdown; explicit `[]` selects no work documents; excludes win. Basename globs match at any depth; source-relative globs with `/` support `*` within a segment, `?` for one character and `**` as a complete segment for recursion. Reject absolute/traversal/invalid patterns, bound lists to 100 and patterns to 512 characters. Matching is case-insensitive to align with current source identity policy. No regex input. These rules select entire work documents (including their context, checkboxes, lists, diagnostics and relationships) consistently across overview/items/detail/edit, not just dashboard rows. They cannot include a file excluded by ingestion/Git rules or broaden source selection. Unselected targets produce existing unresolved-reference diagnostics where applicable.

Existing `filenameKinds` order and front-matter precedence remain. Add a web editor for ordered pattern/category rows, workspace label, include/exclude lists and whether built-in categories remain a fallback. Setting fallback false makes unmatched files `document`; explicit front matter stays authoritative. Configuration changes apply on the next query without reembedding; a canonical projection remains shareable across projects.

Bind each work response to its one configuration snapshot using an additive `workConfigurationFingerprint` on overview, list and detail responses. The default absent-file fingerprint is stable. Dashboard accumulation must compare the overview fingerprint with every page as well as existing source generations/file hashes; mismatch rejects the snapshot and requests refresh. Work pagination must reject a page from a different configuration than its overview. Existing MCP callers receive the additive field and docs instruct multi-page consumers to compare it. Before checkbox mutation, re-read current work configuration under the existing source gate and reject a file that is now excluded; when an expected fingerprint is supplied, reject any configuration change. The UI supplies the fingerprint associated with the displayed task. External configuration edits racing after that final check have the same documented filesystem optimistic-concurrency limit.

Add a bounded work-configuration service with read/validate/save endpoints. The selected existing absolute project root is explicit. Save uses a SHA-256 expected revision, cooperating sidecar lock, temporary file and replace, with rechecks for external edits. Reject symlink/reparse traversal of the root, target and lock; reject malformed/unknown/duplicate/oversized configuration instead of silently repairing it. Create only when the caller read an absent file. Existing external-editor race between final revision check and replacement remains an explicitly documented limitation of filesystem optimistic concurrency; no stronger atomic compare-and-swap claim.

Writes require the existing browser cookie, same-origin and antiforgery checks; read-only MCP remains unchanged. UI binds loaded revision to chosen project, preserves dirty drafts on validation/conflict, ignores obsolete async responses, disables save until load, and provides visible empty/default semantics. Saving updates the file only, with next-query effect stated. No installation/deployment or live-share changes.

## Acceptance criteria

- [ ] AC-001: Existing work configuration behavior is preserved; strict bounded validation rejects invalid shapes/patterns and duplicate/unknown keys. Explicit empty selection stays empty.
- [ ] AC-002: Overview, items, detail and task mutation respect the same include/exclude rules; changes and custom categories apply without reembedding or changing source membership; explicit front matter retains precedence. Fingerprints prevent mixed-configuration dashboard/pagination snapshots; guarded mutation rechecks reject newly excluded documents and stale supplied fingerprints.
- [ ] AC-003: Browser read/validate/save round-trips configuration with revision conflict protection and safe path handling; bearer-only/CSRF-invalid writes are rejected; stale and malformed files remain untouched.
- [ ] AC-004: Project UI allows add/remove/reorder category rows and editing file rules, shows defaults/empty behavior, preserves drafts after failures and invalidates loaded state on root/session changes.
- [ ] AC-005: Published schema and workbench docs match runtime semantics. Focused host and UI tests/build plus rendered browser interaction have attributable receipts; independent review assesses coverage.

## Change map

- Application/WorkConfiguration.cs and WorkService.cs: validation, pattern matching and consistent query selection.
- New application work-configuration service, API routes and host registration: guarded config editing.
- Pages/Manage.cshtml and new wwwroot work-configuration controller: Project editor.
- Work schema, docs/workbench/README.md and focused native tests.

## Verification

Source implementation is complete. Checks are executed via swe-test by `/root/checklist_tests`, explicitly dispatched with the shipped `test-runner` instructions, `gpt-6-luna`, medium reasoning. The named native role is absent from this host; TEST-RULES permits explicitly configured subagents as the fallback. This does not install or alter repository agent configuration.

| Check | Observed result | Evidence |
| --- | --- | --- |
| Focused .NET configuration, work-index, parser and HTTP security tests | Passed: 65, zero failed/skipped | `artifacts/runs/enh-002-checklist-20261106/dotnet-test-retry.log`; `src/tests/LocalRag.Host.Tests/TestResults/ENH-002-focused-retry.trx` |
| Existing Weaviate retrieval/work-boundary regression | Passed: 1 | `artifacts/runs/enh-002-checklist-20261106/dotnet-weaviate-test.log` |
| JavaScript configuration model, dashboard and existing folder/session regressions | Passed: 30 | `artifacts/runs/enh-002-checklist-20261106/node-tests.log` |
| Scoped test-project build, including host, without incremental build | Passed: zero warnings/errors | `artifacts/runs/enh-002-checklist-20261106/dotnet-test-project-build.log` |
| Changed JavaScript syntax, JSON schema and document front matter | Passed; final advisory timestamp parsed again | `artifacts/runs/enh-002-checklist-20261106/js-syntax.exit.txt`; `schema-yaml.log`; `analysis-frontmatter-final.log` |
| Rendered Project editor workflow | Blocked; no rendered success claimed | CUA inventory `browsers=[]`; `createBrowserTab("iab", ...)` returned `Browser is not available: iab` |

Preserved initial failures: whole-solution `dotnet build --no-restore` exited 1 without useful diagnostics; the first focused test invocation compiled the affected projects but VSTest failed to connect to its testhost and executed zero tests. The successful local testhost retry used escalated execution permission. These are not assertion failures and do not erase the original logs (`dotnet-build.log`, `dotnet-test.log`).

Native `Invoke-SweChecks.ps1` capture is unavailable because the existing `.codex/config.toml` lacks `[agents.test_runner]` and its profile resolver rejects that case. The tester recorded explicit commands, runtime, logs and post-run/current hashes in `artifacts/runs/enh-002-checklist-20261106/manual-capture.json`, disclosing this limitation rather than claiming native-helper success. No pre-run hashes were captured and none are inferred from post-run hashes. Source was frozen during the successful execution window; independent validation assesses provenance adequacy. Evidence-record updates after execution do not change the tested production/test inputs. No disposable browser host was started; the earlier owned testhost PID was confirmed absent at completion.

The initial manual-capture provenance gap was subsequently addressed by a bounded no-build replay with real pre/post hashes: `artifacts/runs/enh-002-checklist-20261106/provenance-replay/provenance-receipt-v2.json`. The union passed 66 .NET tests and the same 30 JavaScript tests; syntax/schema/frontmatter checks passed. All 409 successfully captured pre-run hashes match the post-run hashes, including compiled outputs/dependencies. Two unrelated PDF fixture entries had no pre-run hash due bracketed-path capture; they are explicitly UnknownBefore, not falsely called changed. Selected test classes do not consume those fixtures. The original replay receipt is retained; v2 corrects its command-list metadata and unknown-before classification without rewriting observations. This remains transparent manual capture, not a native-helper receipt. Later edits only updated this evidence record and the advisory network report body.

Initial delivery finding V1 was repaired: dashboard snapshots retain their configuration fingerprint, dashboard and Work checkbox listeners capture that rendered fingerprint, and `toggleItem` no longer defaults to mutable overview state. The schema/runtime whitespace mismatch was also aligned. Source changes were complete before the successful checks. No live deployment or share test is part of this checklist refinement. Closure remains gated on required rendered evidence and independent acceptance.

## Design review

### Initial review, cycle 0

- Reviewer: `/root/checklist_design_review` (`solution-architect`), independent of design author and implementation.
- Procedure: `swe-design -review`; read-only source/design assessment, no execution checks.
- Recorded: 2026-11-06T23:34:08Z.
- Decision: **ChangesRequired**. Fast-path eligibility and the single-host/query-time architecture are sound; resolve D1 and D2 before implementation.
- Reviewed input SHA-256: `3456581DC9827E7AE94803B09DCB82F9AA859CA2C2DE21ECE0ED4619B56C1464` (complete pre-review artifact bytes, rechecked immediately before recording).
- Cycle history: initial review at this section; zero author-repair cycles consumed. Justin retains scope and human acceptance; this is a technical design decision only.

| Finding | Required design clarification | Evidence and acceptance implication |
| --- | --- | --- |
| D1 | Add a work-configuration fingerprint to overview/items/detail responses and bind multi-page dashboard accumulation to the overview fingerprint. Reject/restart accumulation if any page uses different rules, even when totals, source generations and file hashes happen to match. Bind ordinary work/detail refresh behavior to this same rule identity as needed. Include a same-total, different-selection concurrency case. | `WorkService.ReadAsync` currently discards the returned configuration fingerprint; `WorkModels` exposes none. `workbench-dashboard.js::loadSnapshot` compares source states, total and document hashes only. Live include/exclude edits can otherwise mix mutually inconsistent pages under unchanged source generations. Required for AC-002/004/005. |
| D2 | Re-read and validate current file-selection rules under the source-operation guard before mutating a checkbox, and reject an item excluded since its initial lookup. State the consistency boundary: local cooperating writes should serialize where needed; external-editor races do not become an atomic configuration-plus-document transaction. Add a test that excludes a task between initial selection and guarded mutation. | `WorkService.SetCheckedAsync` performs `GetItemAsync` before acquiring the source lease, then rechecks source membership and raw file hash but not work configuration. Query-time filtering alone therefore does not establish the promised mutation behavior. Required for AC-002/003. |

Other implementation constraints are adequately stated: preserve existing v1 defaults; strictly bound globs; retain front-matter precedence; keep browser-only writes and antiforgery; refuse stale/malformed configuration; disclose external filesystem concurrency and older-host incompatibility. No additional provider, persistence or agentic architecture is needed.

### Repair review, cycle 1

- Reviewer: `/root/checklist_design_review` (`solution-architect`), unchanged independence; no design authorship, implementation or execution checks.
- Recorded: 2026-11-06T23:34:57Z.
- Decision: **Accepted for implementation** within the user-authorized checklist refinement. Delivery validation, rendered interaction evidence and human acceptance remain pending.
- Reviewed input SHA-256: `87AD824CCB10C71136555A1FD52B67E3D769D3BB4DA78388F5B84D6F9066629B` (complete repaired pre-decision artifact bytes, rechecked immediately before recording).
- D1 resolved: additive per-snapshot fingerprint on overview/list/detail, overview-to-page comparison for dashboard and Work pagination, and documented MCP consumer comparison.
- D2 resolved: guarded re-read rejects newly excluded files; supplied expected fingerprint rejects any observed rule change; browser mutations supply the displayed fingerprint. This is optimistic snapshot checking, not an atomic configuration-plus-Markdown transaction.
- Required verification retains cycle-0 cases: same-total/different-selection between pages and exclusion between initial item lookup and guarded mutation. Existing source-generation and file-hash checks remain necessary alongside the new configuration fingerprint.
- Cycle history: initial review above retained; one author-repair/review cycle consumed, one remaining. No new architecture, provider or database migration is required.

## Validation and closure

Independent validation required: yes (browser file mutation and work visibility). Human visual acceptance remains distinct from automated checks.

### Initial delivery review, cycle 0

- Validator: `/root/checklist_validation`, independent of author, design reviewer, implementation and test runner.
- Recorded: 2026-11-06T23:44:29Z.
- Decision: **Rejected pending repair and required evidence**. This is not delivery acceptance or closure. Focused tests and rendered browser checks are still in progress through `/root/checklist_tests`.
- Reviewed vulnerable input SHA-256: `wwwroot/workbench.js` = `1CA8C34035896FF9C1994C937F66AC828D27A299B4374B87746856B5A921F128`; `wwwroot/workbench-dashboard.js` = `61EC44E11FB9770C81C9120024AB8D33F94199D3ED0F033B2945F6D5C7362795` (paths relative to `src/LocalRag.Host`). Hashes read after source inspection; this is source review evidence, not an execution receipt.
- V1, required for AC-002/004: checkbox listeners obtain the fingerprint from mutable `workOverview` when clicked. `refreshWork` updates that variable before awaiting new dashboard pages, while old dashboard controls remain clickable. A task rendered under old rules can therefore send a newer fingerprint. Capture the corresponding list/snapshot fingerprint in each rendered checkbox listener, and retain it in dashboard snapshots. Verify a stale rendered task cannot adopt a later overview fingerprint.
- Security/selection reading: bounded parsing, source-relative globs, exclusion precedence, guarded re-read before mutation, cookie/same-origin/antiforgery writes, create-new sidecar lock, revision recheck and reparse rejection otherwise fit the accepted design. The documented external-editor race remains a limitation, not a claimed atomic transaction.
- Advisory consistency note: the published file-pattern schema rejects a space immediately before `/`, while runtime pattern validation currently accepts it. Align the boundary or document it explicitly. The private regex cache also changes synthesized record equality, although no current equality consumer was found; this is not a delivery blocker.
- Evidence gates: passing applicable host/build/JavaScript checks and actual rendered add/remove/reorder/save/reload behavior are required. Pure projection tests and returned HTML do not establish rendered interaction acceptance. Native-helper unavailability, if encountered, must remain explicit in provenance.
- Cycle history: this section is the initial cycle-0 locator; zero delivery repair/review cycles consumed. Closure owner/time remain pending.

### Delivery repair review, cycle 1

- Validator: `/root/checklist_validation`; independence unchanged. No source/test repairs or execution checks were performed by this validator.
- Recorded: 2026-11-06T23:55:08Z.
- Decision: **Blocked** on required rendered browser evidence for AC-004/005. The source repair is satisfactory and the bounded automated checks pass; this is not `Validated`, `Closed`, deployment approval or human visual acceptance.
- V1 resolved in source: `loadSnapshot` returns its expected configuration fingerprint; dashboard and Work checkbox listeners capture `snapshot.workConfigurationFingerprint` and `data.workConfigurationFingerprint`, respectively; `toggleItem` has no mutable-overview default. The snapshot test verifies fingerprint preservation. A stale displayed checkbox therefore retains its rendered identity instead of adopting a later overview identity. The runtime/schema whitespace boundary is aligned. Actual stale-render interaction remains part of the pending browser evidence.
- Reviewed current SHA-256 (relative to `src/LocalRag.Host`): `wwwroot/workbench.js` = `11C2A247EF4F0A669CB84AFB36BCF19DD88506F837A27BEA60762D821DB6AE35`; `wwwroot/workbench-dashboard.js` = `02807071FA8A8425FE5716A9BE696880A874C930233AC6E0367B15016A618098`; `wwwroot/schemas/localrag-work.schema.json` = `6237F78967EA371A9CFF362866C6E79F3D566573DB8521243A3A14DE6D0E43B1`.
- Evidence: `artifacts/runs/enh-002-checklist-20261106/provenance-replay/provenance-receipt-v2.json`, SHA-256 `CA3402169ED960859DCC3F7365217AE2243E4A0D7895DA0C91778BB8C0A466B7`; its exact focused command/log and `src/tests/LocalRag.Host.Tests/TestResults/ENH-002-provenance.trx` show **66 passed, 0 failed/skipped**. The five-file Node union shows **30 passed, 0 failed/skipped**. Scoped project rebuild has **0 warnings/errors** in `artifacts/runs/enh-002-checklist-20261106/dotnet-test-project-build.log`. Syntax and JSON/YAML parsing exits are zero; parsing is not an independent proof of every schema/runtime semantic.
- Provenance assessment: independently compared the replay manifests: 411 paths, 409 successfully captured pre-hashes matching their post-hashes, zero detected changes, and two `UnknownBefore` PDF paths. The unknown paths are the source/output copies of `Final Decree [615749].pdf`; bounded inspection of the selected test classes found no PDF references, and their work fixtures generate Markdown. These unrelated copied fixtures are outside this no-build union's necessary data closure and do not require replay. The 122 DLL entries, Host/Tests DLLs, dependency/runtime configuration and relevant source/test/config entries are stable. Referenced log digests match. The earlier post-run-only capture is retained as historical evidence and is not represented as a pre/post capture.
- Capture limitation: the native helper rejected the absent `test_runner` registration. The same explicitly dispatched `test-runner` role (`/root/checklist_tests`, `gpt-6-luna`, medium) collected manual command/log/hash evidence instead; no native-helper success or undisclosed host-session identifier is claimed. The supplemental receipt corrects command enumeration and unknown-before interpretation. This evidence is adequate for the bounded managed/model assertions reviewed here, not a general reusable release receipt or browser acceptance.
- Coverage: AC-001/002/003 have appropriate managed/service/HTTP assertions for bounded configuration, defaults/empty selection, globs, all work views, no reembedding, source guard/fingerprint conflicts, stale/malformed saves, reparse paths and cookie/same-origin/antiforgery writes. Node tests cover configuration-model root/session invalidation, revisions, draft-conflict behavior and multi-page snapshot consistency. AC-004's rendered add/remove/reorder/save/reload/conflict behavior and AC-005's actual browser checks remain unobserved.
- Browser blocker: tester observed `cua.getState` with `browsers=[]`; `cua.createBrowserTab("iab", "about:blank", { visible: true })` failed with `Browser is not available: iab`. No disposable browser host was started and no rendered success is claimed. Complete those interactions against this generation or a freshly checked successor before acceptance.
- Cycle history: cycle 0 above is retained; **one delivery author-repair/review cycle consumed, one remaining**. Architecture analysis edits are separate advisory work and do not reset this history. Closure owner/time remain pending; no waiver applied.

## Residual risk

Rules filter derived work views, not physical Markdown parsing or RAG ingestion. Older hosts reject the new optional properties; configuration should be used with the updated host. No claim of end-to-end delivery until required checks complete.
