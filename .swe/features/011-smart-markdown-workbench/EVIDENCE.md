---
artifact_type: evidence
id: EVIDENCE-011
status: Complete
owners: [Justin]
schema_version: 4
links:
  - relation: feature
    artifact_id: FEATURE-011
    path: .swe/features/011-smart-markdown-workbench/FEATURE.md
  - relation: design
    artifact_id: DESIGN-011
    path: .swe/features/011-smart-markdown-workbench/DESIGN.md
---

# Smart Markdown Workbench implementation evidence

## Delivery status

Implementation and required verification are complete in the current checkout. Justin's direct “Looks great” acceptance is recorded in VALIDATION.md. Supported browser verification on 2026-10-27 now supplies the previously missing rendered AC-009/010 observations; final independent delivery acceptance is recorded separately in VALIDATION.md. Historical pending/failed observations below remain preserved and are superseded only by their identified later evidence.

User amendment: support the new work add-on only with embedded LanceDB for now, to avoid the second-provider verification matrix. All software/creative/operations/custom workspace types remain in scope. Existing legacy Weaviate retrieval is not removed.

## Final rendered verification — 2026-10-27

The user-authorized test-only agent `/root/final_browser_verification` restored the isolated preview after confirming the former listener had stopped. Supported CUA in-app browser access was available this time. [Browser observations](../../../artifacts/workbench-verification/browser-20261027T095431447Z/browser-observations.json) record actual keyboard tab/disclosure/dialog use, project/list/task drilldown, checkbox mutation and reindex, empty results, paused-source partial state and recovery, literal hostile Markdown rendering, search, and 390×844 responsive review. Folder default/subfolder/selection, expired-session inline sign-in with preserved Drives intent, missing-folder error/cancel, conventions accordion and actual clipboard copies also passed. Screenshots and DOM observations are bound by the receipt's artifact hashes.

[Runtime continuity](../../../artifacts/workbench-verification/browser-20261027T095431447Z/runtime-continuity.json) confirms no source changes during the browser batch, HTTP 200, exact schema HTTP/clipboard content, and six served assets matching current source. The known extension/helper supplements remain bound to prior audited checks. The current preview is `http://127.0.0.1:5199/workbench`, isolated root `artifacts/wb-review-20261027T095431447Z`, listener PID 43288 and execution session 4851 at receipt time. The running review harness is not counted as a terminal test pass. No installed product was changed.

Supplementary limitation: a saved schema download was not observed after two supported tool attempts timed out. The link observation is retained; schema display, clipboard and exact HTTP delivery passed. No saved-download success is claimed. Previously audited duplicate/nested-list model fixtures remain their evidence; this browser batch does not pretend to replace them. `/root/final_delivery_review` independently assesses the completed evidence and records the delivery decision in VALIDATION.md.

## Responsibilities and authorized execution exception

| Responsibility | Actual agent |
| --- | --- |
| Feature/design author, portal/UI/docs implementation, integration coordination | `/root` |
| Backend/domain/parser/persistence/index/API and backend test author | `/root/work_backend` with its assigned parser subagent |
| Technical design and subsequent independent delivery review | `/root/workbench_reviewer` |
| Test/build/browser execution only | `/root/workbench_tester` |

The session does not expose native SWE test-runner or solution-validator routes. Justin explicitly authorized separate available agents for testing and review. The installed receipt helper enforces native execution identity, so the tester records transparent immutable run-specific receipts instead of spoofing a native role. Actual agent identity, commands, timestamps, generation hashes, logs and coverage limits must remain attributable. No installed skill/helper was changed.

## Implemented source scope

- Canonical raw-byte Smart Markdown parser with front matter, task/list hierarchy, source IDs/spans and diagnostics; Markdig and YamlDotNet dependencies.
- Additive SQLite WorkDocuments projection published with file/chunk manifests, parser backfill, indexed-file deletion inventory, and Git eligibility snapshot.
- Workspace-neutral WorkService and `work_get_overview`, `work_list_items`, `work_get_item`; strict project scope and explicit global selection.
- Browser-only, cookie/CSRF-protected source checkbox mutation using raw file hashes and exact marker bytes.
- Tabbed Workbench replacing the manager presentation while retaining its controls and session routes; Overview, Work, Search, Knowledge bases, Project, System.
- Three-workspace real-provider review harness, focused parser/service/index tests and usage documentation.

## Execution receipts

| Batch | Observation | Acceptance use |
| --- | --- | --- |
| [Initial restore/build](../../../artifacts/workbench-verification/initial-20261025T055915420Z/receipt.json) | Restore passed; build failed six CA1859 analyzer diagnostics. Parser tests did not execute. Author repairs requested and made subsequently. | Failed and source changed during capture; not acceptance evidence. Retain immutable log. |
| [Core build](../../../artifacts/workbench-verification/core-20261025T060438604Z/receipt.json) | Production host compiled; test compilation failed eight xUnit2031 assertion-overload diagnostics. No tests executed. | Failed; test author repairs required. |
| [Core functional batch](../../../artifacts/workbench-verification/core-20261025T060607628Z/receipt.json) | Build passed with zero warnings/errors; focused parser/index tests 29/29 passed; managed suite 229 passed, 9 failed, 37 explicit opt-in skips. Inputs stayed unchanged. | Aggregate failed. Nine write-intent recovery tests require fixture Git-boundary correction; reviewer source findings also require repairs before reuse as final evidence. |
| [Repaired managed batch](../../../artifacts/workbench-verification/core-20261025T061238270Z/receipt.json) | Build clean; focused tests 50 passed with 2 live/harness skips; standard managed suite 245 passed, 0 failed, 37 opt-in skips. | Passing unchanged-generation managed observations; later added ownership-race proof tests still require execution. |
| [Initial live batch](../../../artifacts/workbench-verification/live-20261025T061437368Z/receipt.json) | Both JavaScript syntax checks passed. Real LanceDB/ONNX: new production work round trip and embedded reset passed; 7 existing live checks failed. | Aggregate failed. Six fixtures need independent Git roots under ignored artifacts; native recovery failure reason is not established by its generic captured exception. Preserve receipt and diagnose before rerun. |
| [Ownership and fixture repair checks](../../../artifacts/workbench-verification/targeted-20261025T062126565Z/receipt.json) | Release build clean; all 14 WorkIndexTests passed, including deterministic ownership mutation and shared gate proofs. Production source/configuration hashes match the successful full-managed baseline. | Passing focused proof for added cases; prior unchanged production regression coverage retained. |
| [Repaired live checks](../../../artifacts/workbench-verification/live7-20261025T062201069Z/receipt.json) | All 7 previously failing live checks passed, zero skips, with real LanceDB/ONNX and unchanged production/runtime generation. | Together with the two successful operations in the retained initial live batch, covers the selected nine-operation live union. Native recovery now uses the explicit short repository-local artifacts/nr directory; the previous generic failure's exact cause remains unproven. |

Later passing receipts must be appended with their actual unchanged generation and coverage. Do not relabel the failed receipt or count unexecuted tests as passed.

## Initial independent delivery findings

The reviewer identified custom collection query-time projection gaps, unsupported UTF-16 work parsing erasing legacy retrieval content, insufficient visible UI hierarchy, and missing final source-membership revision checks. Authors are repairing these and adding targeted regression coverage. The nine existing fault-injection failures arose from their scratch root inheriting the repository's artifacts ignore rule; its tiny source fixture is being given its own Git root without removing fault windows or weakening assertions. These diagnoses require passing reruns and independent review before closure.

Cycle-1 source review found R1–R4 implementations repaired. A deterministic checkbox ownership-transition test and shared metadata/edit lock proof remain to be executed; browser hierarchy and human acceptance remain separate gates. Managed regression has passed after the first fixture repair. Additional live fixture failures are being corrected without relaxing their assertions. Native recovery failed at EnsureReady with only a generic native error; path depth is a hypothesis, not an established cause. The author is preserving the failed run root and bounded diagnostics for the next observation.

## Runtime and review boundary

Installed host PID 37060 on 127.0.0.1:5198 was observed during tester preflight and is outside the new review instance. Real local ONNX assets are available. The tester identified multiple native package generations and must deliberately stage and hash-verify the selected installed 0.2.0 package for real-provider tests. Existing test output must not be reused blindly.

The feature review harness runs the production host with isolated data/vector storage and synthetic software, creative and operations project folders, on a separate port. It writes review-connection.json and remains alive until an explicit stop marker. This is a development-build review, not installed-product or distribution acceptance.

## Current review instance and browser limitation

The isolated review host is running at http://127.0.0.1:5199/workbench, with software, creative and operations fixtures. Its connection record is `artifacts/wb-review-20261025T062257317Z/review-connection.json`; the tester reported listener PID 23792 and owning execution session 69479. It remains alive until explicit shutdown and has no terminal test-pass result while running.

The dedicated tester could not perform rendered browser checks: the in-app browser was unavailable, and Windows Firefox computer use stopped because URL policy enforcement was unsupported. No browser screenshots, keyboard/responsive checks, hostile-content rendering proof, or UI acceptance are claimed. Backend integration and JavaScript syntax checks do not replace these observations.

Ownership-race and shared-gate proof tests have now passed in the targeted receipt; all seven previously failing live checks passed in the retained rerun. The independent reviewer audited the log/TRX hashes, 229-file generation manifests and runtime equality: current production/configuration source matches the passing baselines, with later test-only changes covered by the targeted/live reruns. The audit confirms 245 managed passes, 14 targeted passes and nine distinct successful live operations. No new source finding or repair cycle was introduced. Historical pending statements above describe their original review point, not the current execution state.

## Remaining obligations

Justin directly approved the reviewed portal (“Looks great”) and requested the name **LocalGhost**. The independent reviewer recorded that human acceptance in VALIDATION; it does not establish unobserved keyboard/responsive/error-path checks. Current author changes apply the brand to portal/title/footer, product metadata, VS Code display/menus/messages, setup and launcher labels/messages, human diagnostics, current documentation and schema titles. Technical identifiers, paths, files and protocol/authentication identities remain compatible. Future installer source cleans up only the known old product shortcut and creates the LocalGhost Workbench shortcut; no installer was run and no installed host was changed. Branding verification and final review are pending.

The [branding batch](../../../artifacts/workbench-verification/branding-20261025T082600120Z/receipt.json) passed clean Release, 247 managed tests (37 explicit opt-in skips), 20 UI-logic tests, five script syntax checks and 46 extension tests. Its nested `extension-final-20261025T082724442Z/receipt.json` covers the final LocalGhost Search Explorer label with 46 passing tests. `extension-identity-final.json` confirms unchanged extension ID, commands, configuration keys and Explorer IDs. PowerShell parsing and existing installer source-contract checks passed; no available Inno compiler was found, so installer compilation/upgrade execution are not claimed.

The install-helper supplement `installer-helper-final-20261025T082909350Z/normalized-diff-receipt.json` accounts for exactly four final human-message replacements and unchanged machine identifiers. Its initial false comparison from inconsistent line-ending normalization is preserved beside the corrected observation; the helper parses without errors.

[LocalGhost HTTP delivery](../../../artifacts/workbench-verification/browser-20261025T082740980Z/branding-http-receipt.json) confirms title/header/accessibility label/footer/schema branding and exact current assets. Current preview: `artifacts/wb-review-20261025T082740980Z`, port 5199, PID 24540, tester session 38260. The installed product remains untouched. Supported browser inventory remains empty, so recorded human approval and HTTP/logic checks are not relabeled as keyboard, responsive, or other unobserved rendered interaction proof.

Latest Project-tab refinement: Justin requested a `.localrag-work.json` schema and example beneath the existing Work conventions description. The accordion now contains a copyable example, property reference, nested schema display, copy/download controls and editor-association/runtime caveats. A single static `schemas/localrag-work.schema.json` supplies both the Razor-escaped display and download. Independent source review confirmed alignment with WorkConfiguration without changing the parser or backend.

The [conventions batch](../../../artifacts/workbench-verification/conventions-20261025T075231397Z/receipt.json) records unchanged inputs, a clean Release build and five focused Razor/session checks. Alongside it, `schema-validation.json` records 20 passing positive/negative cases using PowerShell Test-Json, and `syntax-receipt.json` records the script check. [HTTP delivery](../../../artifacts/workbench-verification/browser-20261025T075344907Z/conventions-http-receipt.json) verifies exact schema JSON, safe escaped display, valid example, copy/download markup and source-equal assets. These are content/delivery checks, not executed browser copy/download interactions.

Current review instance: `artifacts/wb-review-20261025T075344907Z`, port 5199, PID 46928, tester session 14915. Earlier review roots are retained and their hosts were stopped deliberately. Rendered interactions and final human acceptance remain pending.

Latest screenshot correction: Justin reported nonfunctional folder controls and supplied an image showing an expired/not-signed-in message. This proves the modal opened and encountered a 401, not that Cancel or navigation clicks succeeded. The source now provides inline sign-in/retry, fresh antiforgery tokens before/after authentication, preserved input state without reload, no underlying-tab redirect during modal recovery, and a close/reopen generation guard. Empty browse fields default to the explicitly requested Ghostworx directory; typed paths and Drives retain their meanings. New controller tests cover these boundaries. Verification and renewed human review are pending; the earlier portal is not accepted.

Intermediate recovery observations are retained in `recovery-20261025T074032650Z/receipt.json` and `browser-20261025T074102327Z/auth-recovery-http-receipt.json`: 15 Node tests, syntax, clean build and six focused checks passed; the real HTTP sequence returned anonymous folders 401, missing/wrong antiforgery 403, valid login 200 and the requested Ghostworx listing 200. Independent source review then found late sign-in credential/form races and loss of explicit drive-root retry intent. These intermediate checks do not certify those repaired paths.

The author added a shared serialized session helper that captures credentials synchronously, fences stale attempts before POST and form reset, refreshes protection after identity changes, and never persists credentials. Folder retries now retain the last intended path, including empty drive roots. Four deferred-promise tests and a drive-root retry fixture cover the identified defects; final execution and reviewer closure remain pending.

Independent source review resolved both recovery defects. The [final session batch](../../../artifacts/workbench-verification/session-final-20261025T074302547Z/receipt.json) passed 20 Node fixtures, four syntax checks, a clean Release build and six focused managed checks. Its broad manifest records an EVIDENCE.md edit during capture; the original receipt remains intact, and `executable-input-continuity.json` confirms zero production/test/build input changes. This documentation-only difference is disclosed rather than relabeling the receipt.

The [final HTTP recovery receipt](../../../artifacts/workbench-verification/browser-20261025T074331679Z/auth-recovery-http-receipt.json) confirms anonymous directory access 401, missing/invalid antiforgery 403, valid session creation 200, renewed antiforgery identity and authenticated listing 200 for the exact requested Ghostworx root (six child directories). It also verifies default-path/inline-login markup, the session script and five source-identical assets. Current preview root is `artifacts/wb-review-20261025T074331679Z`, port 5199, PID 46424, tester session 41008; earlier roots remain preserved and their hosts were deliberately stopped. Actual rendered sign-in/cancel/navigation/focus and direct human acceptance remain pending because the IAB tool still reports unavailable.

Latest human corrections: add a directory chooser alongside path text fields and replace the W brand mark with a simple friendly ghost. The authored change reuses the authenticated folder endpoint across five target fields, adds cancellation/navigation generation guards and target-specific input/change dispatch, and keeps manual input. A small inline decorative ghost SVG retains the brand link's accessible label. Four controller fixtures cover target isolation, cancel/typed-path invalidation, asynchronous navigation/close/reopen races and failure recovery. Fresh checks and rebuilt preview are pending; these corrections do not constitute human acceptance.

The [initial folder correction batch](../../../artifacts/workbench-verification/folders-20261025T073058960Z/receipt.json) passed all 12 Node fixtures, script syntax, clean Release build and five manager route/session cases. The existing folder-listing test failed its single-child assertion because the shared scratch-root helper now creates `.git`. The author isolated the browsed fixture under a child directory, preserving all assertions and the shared root/manifest; independent tester inspection confirmed the fixture cause. This failed aggregate is retained. Focused rerun and current preview receipts will supersede only the relevant pending checks, not erase the failure.

The [folder correction rerun](../../../artifacts/workbench-verification/folders-retest-20261025T073229270Z/receipt.json) passed a clean Release build and all six focused manager/auth/folder checks with unchanged inputs. Production code matches the earlier passing Node/syntax batch; only the fixture was repaired. Independent source review found no blocking picker/ghost defect and confirmed assertion preservation. [Current HTTP delivery](../../../artifacts/workbench-verification/browser-20261025T073250058Z/folder-http-live-receipt.json) confirms all five picker target bindings/inputs, the new script, exact ghost SVG and source-identical assets.

Current preview supersedes earlier review instances: `artifacts/wb-review-20261025T073250058Z`, port 5199, listener PID 44136, tester execution session 49607. Earlier review roots are preserved and their hosts were stopped deliberately. The current harness remains running with no terminal pass claim. Browser inventory is still empty; rendered picker interaction, visual ghost review and final human acceptance remain pending.

All FEATURE-011 criteria AC-001 through AC-013 require final evidence mapping. Build and automated functional checks have passed; rendered browser checks, final independent validation and direct human review remain outstanding. No production deployment, distribution, or final goal completion is claimed.

## Human-review dashboard correction — 2026-10-25

Justin reviewed the running portal positively but requested a dashboard and project → list → tasks drilldown. This is correction feedback, not final acceptance. Overview now presents project cards, then distinct source-bound task-list cards with progress and native expandable task hierarchy. Nested tasks remain with their ancestor task's list, and their specific list names remain visible. Checkbox criteria count once alongside tasks; progress remains a source declaration. Work retains the full filtered explorer.

The correction changes only portal presentation and a pure dashboard projection/loader module; backend contracts, indexer, authentication and source editing remain unchanged. The loader reads up to 2,000 indexed items in 100-item pages, labels partial/limited coverage, and rejects changed source generations, document hashes or ambiguous duplicate identities. Scope changes discard obsolete responses. New Node fixture checks cover distinct list identities, nested criteria, missing/cyclic ancestry, literal markup, pagination consistency, partial/limited coverage and obsolete scope cancellation. Actual execution receipts and renewed human review remain pending.

Correction verification: [dashboard batch](../../../artifacts/workbench-verification/dashboard-20261025T063612080Z/receipt.json) records eight Node fixture passes, script syntax passes, clean Release build and five manager route/session passes. A final expansion-state edit occurred during that batch, so its source-change boundary is retained; the supplemental `final-ui-syntax-receipt.json` captures that correction. Independent review then identified UI-1: unchanged polling replaced focused controls. The author added stable render signatures, stable focus restoration on actual changes, retained list nodes during loading and mutation-aware polling. The reviewer resolved UI-1 by source inspection.

The [final focus-fix receipt](../../../artifacts/workbench-verification/focus-20261025T063918584Z/receipt.json) records eight fixture passes, current script syntax pass, unchanged inputs and HTTP 200 served-text equality. Current `workbench.js` SHA-256: `D43CEFB116D680C81786C94622AB718C7011A0EB9F1FB6B74252376AAF4624D0`. These checks do not prove rendered focus behavior.

The original review host was deliberately stopped via its harness marker; its data is preserved. The rebuilt review host remains on port 5199, with root `artifacts/wb-review-20261025T063714056Z`, listener PID 40100 and tester execution session 75837. [HTTP delivery evidence](../../../artifacts/workbench-verification/browser-20261025T063714056Z/http-delivery.json) confirms new dashboard markup, script inclusion and current assets. This turn's supported-browser inventory remains empty. Actual rendered interactions/screenshots and Justin's review of the revised dashboard remain outstanding.
