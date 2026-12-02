---
artifact_type: enhancement
id: ENH-001
status: Active
owners: [Justin]
schema_version: 4
links:
  - relation: feature
    artifact_id: FEATURE-011
    path: .swe/features/011-smart-markdown-workbench/FEATURE.md
---

# Project-owned indexed folders

## Outcome and value

Keep a workspace as one project in LocalGhost while indexing only explicitly declared child folders. A project can contain large code/assets trees without registering or scanning the entire workspace. Justin requested this refinement and explicitly authorized definition and implementation on 2026-10-29.

## Eligibility and impact

Existing capability: project configuration, project-owned source catalog, pause/resume, and Workbench project grouping. Fast-path eligible: yes, a solution-local refinement composed from these existing boundaries. No new provider, external integration, cross-solution contract or architecture is required. The host and bundled VS Code client consume a versioned additive local configuration contract together. Version-one behavior remains intact. Risk: Major because applying configuration changes source lifecycle and writes a project file. Independent validation is mandatory. No escalation currently required; revisit if implementation requires weakening source containment or overlapping-root invariants.

## Scope and design

Use `.localrag.json` schema version 2 with the existing solution, instanceId and knowledgeBases fields plus required `indexedFolders: ["docs", ".swe"]`. Paths are relative child directories of the chosen project root; accept slash or backslash, normalize to forward slashes. Reject blank/root/absolute/traversal/wildcard/invalid Windows segments, duplicates, overlapping declarations, missing directories and reparse points. Bound the declaration to 64 folders and 512 characters per path. `[]` explicitly means index no project folders. `.localrag-work.json` remains category conventions only.

For v2, knowledgeBases contains explicitly selected global reference IDs; local sources are resolved from indexedFolders and the explicit project root. Reading/searching never registers or resumes anything. Missing/unapplied declarations fail closed with an Apply instruction. Host APIs and the bundled editor pass the chosen project root for v2 validation/search. V1 remains the exact-ID reference contract and is never upgraded automatically.

The Project tab provides Indexed folders with typed paths and Browse/Add/Remove controls, schema/example guidance, and Preview changes followed by Apply and save. Preview lists create/reuse/resume/pause actions and blocks ownership/overlap conflicts before mutation. Apply binds exact draft content, project root, on-disk revision and relevant catalog/lifecycle state to the preview fingerprint, revalidates, registers or resumes declared local sources, pauses omitted project-owned local sources, and atomically saves the v2 file with its revision check. All paused data and original files remain; globals, unclassified and other projects are never adopted or paused. Operations are serialized and existing pause/drain semantics retained. Failure after a completed action is reported honestly as partial, with reload/preview/retry guidance; it never claims atomic catalog-plus-filesystem rollback.

Existing source roots may not overlap even when paused. A previously registered whole-project source therefore blocks applying child sources; preview explains that it must first be removed through the existing explicit source-removal workflow (which preserves original files). This enhancement does not silently delete indexes or weaken that invariant. Default Work scope reads a saved v2 file in the exact chosen root and resolves only its declared folders and optional globals, avoiding partial warnings for deliberately omitted paused sources. Valid v1 files preserve the prior default local-source scope; malformed saved configuration fails closed. Explicit source/config requests retain their explicit meaning. A v2 file with no folders remains a logical project that can be opened by its root even without a catalog source.

Out of scope: arbitrary glob include/exclude rules, sources outside the project via indexedFolders, automatic config watching/applying, destructive removal, provider changes, install/deploy/publication. Git ignore rules remain applicable to eligible files inside selected roots.

## Acceptance criteria

- [ ] AC-001: V1 remains compatible; strict v2 path/shape validation is consistent in host, editor and published schemas, including explicit empty folders and unknown/duplicate property rejection.
- [ ] AC-002: Preview resolves only child folders, reports concrete create/reuse/resume/pause actions, and rejects missing/reparse/overlap/foreign ownership inputs without mutations.
- [ ] AC-003: Explicit Apply requires the current preview and file revision, uses existing lifecycle semantics, preserves IDs on repeat apply, pauses omitted project-owned sources, and never changes original files or global/foreign sources. Concurrent changes and partial failures are explicit.
- [ ] AC-004: Config-aware work/search resolves exactly declared project folders and optional global references, rejects unapplied/missing/stale scope and never broadens selection. One project groups multiple folder sources; explicit empty declarations remain empty.
- [ ] AC-005: Project UI supports editing, folder browsing, removal, Preview and Apply/save with visible effects, stale-preview invalidation and recoverable errors. V1 editing remains available. Schema/example and instructions explain saving versus applying and overlap migration.
- [ ] AC-006: Focused host/editor/UI tests, appropriate existing regressions, clean build and actual rendered folder-configuration workflow pass on attributable current inputs; separate independent review accepts coverage.

## Change map

- Host project configuration and new folder planning/application service: v2 validation, resolution, preview and apply.
- Catalog/lifecycle integration: reuse existing ownership and drain boundaries with guarded mutations.
- Project endpoints, Work service and bundled editor: explicit root-aware v2 calls without implicit applying.
- Workbench Project markup/scripts: folder editor, preview/apply, schema/example.
- Published schemas, project/workbench docs and focused tests: matching contract and verification.

## Verification

Implementation authored in the current checkout; author repair batch frozen at 2026-10-29T05:48:49Z. Verification and independent acceptance remain pending. Separate available test-only (`/root/enhancement_test`) and independent review (`/root/enhancement_review`) agents use the user's existing explicit routing exception; no native-role impersonation. Tester owns execution and immutable receipts; root owns source/tests. No installed application is modified. Required checks include path and ownership adversarial cases, stale preview/revision, idempotence, partial failures, actual file/index behavior and browser application of two sibling folders to one project.

| Batch | Actual observation | Acceptance boundary |
| --- | --- | --- |
| [Initial](../../../../artifacts/enhancement-001/initial-20261029T054140046Z/receipt.json) | Host compiled; test build failed CA1861 on a constant-array assertion; no tests ran. | Failed; original receipt preserved. Author replaced assertion with Assert.Collection. |
| [Repaired initial checks](../../../../artifacts/enhancement-001/repaired-20261029T054255080Z/receipt.json) | Clean Release build; 45 focused managed passes, 7 opt-in skips; 23 Node helper passes, 3 script syntax checks, 47 extension passes. Inputs unchanged. | Passing intermediate generation; subsequent source-review fixes require current checks. |
| [Initial full managed](../../../../artifacts/enhancement-001/managed-20261029T054331329Z/receipt.json) | 268 passes, 1 failure, 38 opt-in skips. Existing ownership test expected the phrase "explicit selection"; revised message had inserted "project". | Failed aggregate preserved. Author restored the expected phrase without weakening the test. Native/browser checks had not started. |
| [Current repair checks](../../../../artifacts/enhancement-001/review-repair-20261029T054905261Z/receipt.json) | Clean Release build, 271 managed passes and 38 opt-in skips, 25 Node helper passes, 5 JavaScript syntax checks, 47 extension passes. | Unchanged executable generation. Reviewer verified logs, TRX and 250-entry manifests; skips are not passes. |
| [Production folder indexing](../../../../artifacts/enhancement-001/native-20261029T054936724Z/receipt.json) | Named real LanceDB/ONNX test passed 1/1: actual child-source creation/indexing, cookie/CSRF enforcement, default and explicit v2 work scope, narrowing/pause and preservation of omitted/original files. | Actual provider execution, no installed deployment. Reviewer verified current generation and receipt. |
| [Schema and junction](../../../../artifacts/enhancement-001/browser-20261029T055202341Z/receipt.json) | 22 schema cases passed; three schema copies match. Actual Windows junction rejected with HTTP 400, unchanged catalog/target file and no created config. Current preview HTTP 200, PID 7832/session 81925. | Schema and real filesystem/API evidence only. Browser disabled in Work settings; no rendered check or screenshot claimed. |

Author response to initial R1–R3: optional-global scope now validates the saved configuration and retains its declared v2 folders, with asynchronous selection fencing; Browse expands relative input against the read project root; Apply recomputes the desired action plan before and after saving and refuses success on remaining create/resume/pause obligations. A saved config is included in completed-action disclosure if the final check fails. Deterministic tests interrupt a multi-action Apply after its starting preview to introduce ownership/paused-state drift; helper tests cover R1/R2. These changes are authored responses pending independent rereview and execution, not self-acceptance.

Current rendered-check limitation: supported CUA rejected creating the isolated in-app browser tab with "Local browser use is disabled in Work settings". No alternate automation bypass was attempted. Root asked Justin to enable local browser use or perform direct UI review; no answer or waiver is inferred. Required rendered ENH-001 workflow observations remain pending. The isolated current-binary harness is retained for those observations; schema/junction checks completed successfully as recorded above.

Current preview: `http://127.0.0.1:5199/workbench#project`. Fresh unregistered fixture project: `artifacts/enhancement-001/browser-20261029T055202341Z/fixture/projects/Selective folders`, with docs, .swe and assets task files. Intended rendered sequence: read root, set up indexed folders, add docs/.swe (including relative Browse), preview/apply, observe one project/two tasks and assets excluded, narrow to docs, then apply an empty list; verify preview invalidation/error recovery and optional globals preserve narrowed locals. Synthetic review credentials remain `workbench-fixture-local-token` and optional management token `workbench-fixture-management-token`. Fixture runtime is isolated from the installed host; its live harness is not counted as a terminal passed test.

## Validation and closure

Independent validation required: yes. Implemented: pending. Validator/decision/evidence/closure: pending. Initial review cycle 0; no author-repair/review cycles consumed. Preserve decisions and failed receipts in this record.

Initial independent eligibility review, 2026-10-29, `/root/enhancement_review`: the proposed refinement is eligible for the local enhancement path while it preserves v1 behavior, explicit scope, source ownership, and the existing no-overlap/lifecycle boundaries. No design blocker was found. Delivery remains Pending. Required implementation review points are immediate ownership/revision protection across metadata/lifecycle/removal races (not merely serializing Apply calls), explicit project-root v2 resolution, browser request protection, and honest partial-action results when catalog and file writes cannot complete together. The reviewer authored no design/source/tests and executed no checks; no repair cycle is consumed by these preimplementation checks.

### Initial implementation review (cycle 0)

Independent source inspection by `/root/enhancement_review`, 2026-10-29, found the following changes required. The reviewer executed no tests and made no implementation repairs; passing execution reports do not close these source findings.

| ID | Finding | Required resolution |
| --- | --- | --- |
| R1 | `workbench.js` builds explicit sourceIds from every project-owned local source when any optional global is selected. This bypasses saved-v2 folder resolution; omitted paused sources return as Partial, and an independently resumed omitted source can contribute. | Resolve the declared v2 locals before appending the explicitly selected globals. Verify narrowing plus optional-global selection never broadens local membership. |
| R2 | The indexed-folder Browse handler substitutes the project root only for an empty input. Typing a supported relative value such as `docs` and then choosing Browse passes a relative path to the absolute folder endpoint and fails. | Resolve a valid relative value against the chosen project root before opening the picker, retaining containment checks and typed-path support. |
| R3 | Apply serializes only other Apply calls. Its one-time plan can be invalidated while awaiting an action by a new undeclared project source or a lifecycle change to a Reuse source. Final Save validates declared membership but not the completed action plan, so it can report success despite an unpreviewed source still indexing or a reused source now paused. | Revalidate relevant membership/lifecycle before successful completion, or serialize the corresponding mutations. Return an explicit partial/conflict result on drift. Cover a deterministic intervening catalog/transition operation during multi-action Apply. |

The guarded Pause/Resume ownership check, explicit v2 root resolution, request protection, retained overlap invariant and partial-exception disclosure are otherwise directionally consistent with the contract. Delivery remains Pending/ChangesRequired; one author repair followed by independent rereview is required. Initial review is cycle zero, with zero repair cycles consumed at this checkpoint.

### Repair review 1

Independent source rereview by `/root/enhancement_review`, 2026-10-29: R1–R3 are resolved in the reviewed source. `scopeWithGlobals` reads and host-validates the chosen project's saved configuration; for v2 it retains indexedFolders and unions explicit global references without substituting every local catalog ID. The async form submission checks its selection signature and request generation before adopting the result. `browsePath` resolves a typed relative child against the chosen root and rejects outside-root values before the generic picker opens. `EnsureAppliedAsync` replans before saving and again afterward, requiring all remaining actions to be Reuse; intervening project membership/lifecycle changes produce a partial/conflict result. A save completed before a later conflict is explicitly included in completed actions.

The author added helper fixtures for relative browsing and v2 optional-global scope, plus deterministic deferred-queue tests that intervene with a source ownership change or pause while multi-action Apply is in progress. Their expected result is a partial exception without a successful config save. The reviewer inspected these fixtures without executing them. No further blocking source defect was found in this bounded rereview. Required current execution/browser receipts remain pending; source review alone is not delivery acceptance. One repair cycle is consumed, with the initial findings retained above.

Reviewed hashes: `ProjectFolderService.cs` SHA-256 `629256B5EF25DFF480BDA6267EC4BA36440FBC75434046EA07146179CD67AD66`; `project-folders.js` `1C84F98CBCB53135460674682BD72340E8911F9F46CC364709B3E6CFDB3E35C0`; `manager-project-folders.js` `EAB3A9D2C1FF40A63693460E6F65877E898AAD8D34F2FCBB83F0306627F861B4`; `workbench.js` `8E8D8A36D51D8DE455B2CB80806E6DF2BA6E395DDB8E5D19268EFDE6F5B7D195`; `ProjectFolderTests.cs` `D9166161F9F2CE4B887B763AE3F46287A467BDC45103813E6B22ECC0FEE81DF1`; `project-folders.test.cjs` `23B82291E973119D5D1EA2144998809731FF55F41C5ADD54391E377A2DD0D458`.

### Current automated and native evidence audit

The reviewer independently checked [repair batch](../../../../artifacts/enhancement-001/review-repair-20261029T054905261Z/receipt.json) and [real-provider batch](../../../../artifacts/enhancement-001/native-20261029T054936724Z/receipt.json): all ten command-log hashes and both TRX hashes match. Each 250-entry source manifest is unchanged before/after execution and matches the checkout at audit time. The actual managed TRX records 271 Passed and 38 NotExecuted; skipped opt-in cases are not passes. Build output confirms zero warnings/errors; saved logs corroborate 25 Node fixture passes, five successful JavaScript syntax checks and 47 extension passes. The native TRX records one pass for `ProductionProjectFoldersApplyIndexesOnlyDeclaredChildrenAndPreservesProjectScope`, using the real LanceDB/ONNX dependency path. The reviewer previously inspected that fixture's actual registration, request-protection, indexing, narrowing and preserved-file assertions. Browser/schema/reparse-point supplements remain pending at this checkpoint; this evidence audit adds no source repair or review cycle.

### Current independent decision: Blocked on rendered evidence

Decision by `/root/enhancement_review`, 2026-10-29: implementation and source repair review are complete; delivery acceptance is **Blocked**, solely because the required rendered workflow observations for AC-005 and AC-006 are unavailable. This is an evidence blocker, not rejection of the reviewed source. The enhancement remains Active and is not closed. One author repair/review cycle has been consumed; this receipt audit consumes no further repair cycle. Earlier pending checkpoints above are historical and superseded by this decision.

The reviewer audited the [schema receipt](../../../../artifacts/enhancement-001/browser-20261029T055202341Z/schema-receipt.json), [Windows junction receipt](../../../../artifacts/enhancement-001/browser-20261029T055202341Z/junction-receipt.json), and [browser attempt receipt](../../../../artifacts/enhancement-001/browser-20261029T055202341Z/receipt.json). All 22 schema cases have matching expected/actual outcomes; the three published schema hashes match current files. The 250-entry executable-input manifest still matches the checkout. Junction evidence records HTTP 400, identical before/after catalog snapshots, unchanged target source and no config creation; read-only inspection confirms an actual Windows Junction and absence of the config file. These are schema/filesystem/API observations, not rendered UI evidence.

| Criterion | Independent disposition |
| --- | --- |
| AC-001 | Supported by strict host/editor fixtures, 22 schema cases, matching published schemas and source inspection. |
| AC-002 | Supported by planner/path/ownership tests and actual Windows junction rejection without mutation. |
| AC-003 | Supported by guarded lifecycle source review, deterministic intervening-state tests, idempotence/stale/partial fixtures and real-provider Apply/narrowing observations. |
| AC-004 | Supported by explicit scope fixtures, repaired optional-global helper coverage, saved-v2 default scope review and real-provider child-only indexing/narrowing. |
| AC-005 | Source/helper coverage present; required rendered editing, Browse, Preview/Apply, invalidation and recovery observations remain pending. |
| AC-006 | Current clean build, managed, Node, editor and native evidence accepted within their recorded scope; rendered workflow requirement remains pending, so overall independent acceptance is withheld. |

Supported computer use returned exactly `Local browser use is disabled in Work settings`. No screenshots or rendered passes exist, and HTTP 200 does not substitute for them. Resume with supported local browser use enabled, or attributable direct user observations covering the required workflow: two sibling folders under one project, typed-relative Browse, Preview invalidation, Apply/save and dashboard effects, narrowing, explicit empty selection, optional-global scope, recoverable errors, keyboard use and narrow viewport. Existing automated/native receipts need not be repeated unless their inputs change. No browser-policy bypass, implementation repair, deployment or test execution was performed by this reviewer.

## Residual risk

Catalog lifecycle and config filesystem writes are separate operations; an interruption can leave completed actions awaiting retry. The UI must report this and require a fresh preview. Existing broad registrations require explicit user removal before replacing them with narrower roots.
