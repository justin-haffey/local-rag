# Local RAG follow-up plan

Date: October 16, 2026; acceptance update: October 17, 2026. Status: implementation and local candidate verification delivered; human acceptance of candidate3 implementation/evidence recorded, while release authorization remains open. Checkboxes close against executed evidence. See [the acceptance record](HUMAN-ACCEPTANCE-2026-10-17.md) and [EXECUTION.md](EXECUTION.md) for decision, ownership and integration status.

Deliver a dependable Windows Local RAG installation with embedded LanceDB, a small management website, and an explicit project file listing the knowledge bases agents should query. Complete the bounded housekeeping work first using **`gpt-6-luna`, reasoning effort `medium`**.

This is the implementation handoff requested by the owner. Writing this plan does not mean cleanup, native release verification, or feature implementation has happened.

## Decisions governing the work

| Area | Decision |
| --- | --- |
| Deployment | Keep the native Windows ASP.NET Core host. Serve the website inside that application/process. There is no existing Windows host container established by the analysis, and no host Docker migration is included. |
| Vector storage | Finish embedded LanceDB for Windows x64; retain external local Weaviate compatibility. Existing Weaviate Docker usage may remain. No automatic provider conversion. |
| Knowledge base | One registered folder is one named knowledge base, retaining its existing source ID. Add description and local/global intent without adding another vector database. |
| Solution/project | A `.localrag.json` file names/describes the solution and lists its selected knowledge bases. No separate persisted solution service is needed. |
| Global/local | Catalog organization and intended reuse: global is reusable across projects on this installation; local is associated with a project/workspace. These labels are not access controls. |
| Agent usage | Agents are instructed to read the explicitly identified project file and send its source IDs. No automatic agent discovery or workspace security system. |
| Index controls | Implement actual persistent pause/resume, shared by website and VS Code. Keep removal separate and explicit. The existing destructive Off action is not a pause implementation. |
| Scope restraint | No workspace credentials, grant tables, tenancy, federation, container port, automatic config search, or multi-folder knowledge-base entity. Preserve existing local authentication and destructive-operation checks. |

The owner's configuration-file direction supersedes the workspace authorization/discovery proposal in the analysis. FEATURE-04's security proposal and FEATURE-08's host/container migration remain rejected; record the simpler catalog/configuration work separately during implementation. Ordinary browser session and request protections are part of operating a local management UI, not a replacement workspace authorization project.

## Read order and execution checklist

- [x] **P0 — Cleanup:** execute [01-CLEANUP.md](01-CLEANUP.md) with `gpt-6-luna` / `medium`; preserve the dirty working tree and finish a disposition for every housekeeping item. Evidence: [P0-JOURNAL.md](P0-JOURNAL.md).
- [ ] **P1 — LanceDB:** execute [02-LANCEDB.md](02-LANCEDB.md); rebuild from current source and close the native, provider, installer, and release evidence gaps.
- [x] **P2 — Catalog and project configuration:** execute [03-CATALOG-AND-CONFIG.md](03-CATALOG-AND-CONFIG.md); deliver metadata, the documented JSON contract, explicit source selection, and VS Code editing.
- [ ] **P3 — Shared lifecycle and website:** execute [04-WEB-MANAGEMENT.md](04-WEB-MANAGEMENT.md); implement pause/resume once, then expose catalog, folder selection, status, search, and management in the native host.
- [ ] **P4 — Integrated delivery:** complete the final checklist below and synchronize the roadmap with actual evidence.

P0 precedes edits that depend on retained artifacts. P2 and P3 use the provider-neutral services and do not require reworking LanceDB internals. Complete the P1 native release gate before distributing a package that advertises LanceDB completion. Do not hold simple metadata work hostage to an unrelated native-toolchain failure; record that release blocker and continue independent work.

## Estimated effort and ownership

These are new planning estimates, not measured execution times or model-runtime promises. They replace the earlier estimates that included workspace authorization. Use one owner per shared component; parallel agents are not required by this plan.

| Package | Owner/responsibility | Engineering days | Confidence |
| --- | --- | ---: | --- |
| P0 | Cleanup executor: `gpt-6-luna`, `medium`; bounded configuration/docs/artifact work | 0.5–1.5 | Medium |
| P1 | Native/provider and packaging implementation owner | 4–8 | Low–medium; clean rebuild and fault tests may uncover defects |
| P2 | Host catalog/config contracts and extension integration owner | 3–5 | Medium |
| P3 | Shared lifecycle, website, browser session and independent launcher owner | 5–8 | Medium; includes real pause/resume |
| P4 | Integration/release verification owner | 1–2 | Medium |
| Total | Sequential planning range | 13.5–24.5 | Re-estimate after P1 rebuild |

P1 owns native and installer-specific verification; P4 owns the final combined-product smoke checks, avoiding duplicate full test campaigns. Larger native defects warrant a revised estimate, not weakened acceptance. Cleanup timeboxes limit investigation; unresolved risky candidates receive a documented retain decision rather than speculative deletion.

## Final acceptance checklist

- [x] Every HOUSEKEEPING item has an implemented or reasoned retained/deferred disposition, with no unexplained loss of active source, evidence, or fixtures. See [P0-JOURNAL.md](P0-JOURNAL.md).
- [ ] Fresh embedded installation builds from the recorded source snapshot and works without a database service or Docker. Both existing provider choices retain their documented behavior.
- [ ] A user launches Local RAG and opens its manager without first opening VS Code; multiple clients reuse one writer host.
- [x] The website selects a folder anywhere the host user can read, or accepts a pasted path, including a folder outside the current editor workspace. The Oct 17 production-asset browser pass selected a real Unicode fixture outside both workspace roots using both picker traversal and pasted path; installed-product acceptance remains open. See [external-folder browser evidence](../../10-17-2026/evidence/P3-EXTERNAL-BROWSER.md).
- [ ] Website and editor show the same source identities and lifecycle states. Pause survives restart, resume reconciles changes, and remove leaves source files intact.
- [x] A knowledge base can be named, described, marked local/global, and edited without re-embedding existing content. Evidence: [P2 contract tests](03-CATALOG-AND-CONFIG.md#p2-implementation-evidence-october-16-2026) and [live browser registration](P4-EVIDENCE.md).
- [x] A developer can hand-author `.localrag.json`, and VS Code can produce the equivalent file without overwriting unrelated edits. Evidence: shared schema/browser fixture and production editor-adapter round-trip, dirty-buffer and conflict tests in [P2 evidence](03-CATALOG-AND-CONFIG.md). Actual desktop paired-client execution remains open under P3.
- [x] An agent given that file can query the exact selected source IDs through MCP without a discovery handshake. Missing/invalid configuration never causes the new config-aware clients to search the entire catalog. Evidence: P2 production Streamable HTTP MCP test against isolated real Weaviate, `artifacts/runs/p2-final/p2-transport-contracts.trx` (22 passed, no skips).
- [x] REST/MCP search options match, including source IDs, modes, filters, limits and hybrid weighting. Lexical search no longer requires query embedding. Evidence: P2 shared-contract and actual MCP transport tests; P1 real-provider retrieval/alpha and lexical checks, recorded in [P1 evidence](../evidence/P1-NATIVE-RELEASE.md).
- [ ] Required tests have executed outcomes, artifact hashes and source provenance; unavailable release gates remain open rather than counted as passes.
- [x] README, DESIGN, ADR-006, FEATURE-10, PLAN-02, installation and contributor instructions reflect the delivered scope; rejected Docker/security work stays rejected. Current evidence and remaining release gates are explicitly distinguished.

## Evidence and coverage

Read first: [CURRENT-STATUS.md](../analysis/CURRENT-STATUS.md). Also read in full: [FEATURE-ANALYSIS.md](../analysis/FEATURE-ANALYSIS.md), [WEBINTERFACE.md](../analysis/WEBINTERFACE.md), [DOCKER-FEASIBILITY.md](../analysis/DOCKER-FEASIBILITY.md), and [HOUSEKEEPING.md](../analysis/HOUSEKEEPING.md).

Planning also inspected FEATURE-10, ADR-006, the native README, packaging instructions, current Git status, the extension's contributed command inventory, and existing graph symbols for indexing/search. The graph project for this exact checkout already exists. These were targeted planning checks, not a fresh code audit or test run. The analysis's managed/native test counts remain historical evidence from that assessment; this plan does not re-certify them.

| Analysis recommendation | Follow-up disposition |
| --- | --- |
| Correct capability/roadmap drift | P0 factual cleanup; P4 delivered-state reconciliation |
| Finish native reproducibility and release gates | P1 |
| Named sources plus workspace identity/grants | P2 metadata/configuration; identity/grants superseded by owner direction |
| Browser manager, folder handling and independent host lifecycle | P3 |
| Container prototype/portability | Rejected for this follow-up; no spike scheduled |
| Housekeeping checklist | P0; native test-result correction owned by P1 |
| REST/MCP parity annotation and lexical embedding dependency | P2 shared retrieval contract work |

## Current handoff

P0 and P2 are complete. Candidate 3 installer/VSIX assets and all 200 source inputs are hashed and preserved; its isolated installer execution passed 10/10 with the normal user profile unchanged. Candidate 4 is a preserved historical package whose Host/native payload predates the active-write correction. Candidate 5 is the latest completed normal installer/VSIX pair; its separate exact-payload installer passed 10/10 and all 209 build inputs were independently verified with zero mismatches. See the [Candidate 5 report](../../10-17-2026/evidence/P1-CANDIDATE5.md) and [P4 evidence](P4-EVIDENCE.md). Candidate 2 remains preserved. The package is unsigned as a local artifact; this is not an added signing criterion.

The stop criterion is **not met**: seven README items remain open. The [final acceptance audit](FINAL-ACCEPTANCE-AUDIT.md) maps each to existing evidence and the missing proof. Guarded dynamic padding passed all 330 predefined parity checks and raised judged-code ingestion to 15.0–21.5 files/s, but the predefined 9 KB text corpus remains 2.5–2.7 files/s against the unchanged lower 10 files/s engineering target. See [measured comparison](../evidence/P3-DYNAMIC-PADDING.md); no blanket performance waiver is recorded.

The project owner's candidate 3 acceptance record remains the human acceptance for the implementation work and authorizes continued development. Candidate 4 only repackages the unchanged published Host/native runtime after the build-tool correction; no repeat development-approval gate is added. The final technical release decision, isolated normal-profile installed-launcher testing, actual paired desktop/browser behavior and remaining manual UI checks remain open. The owner removed the requirement to build native code in CI; CI is no longer an acceptance gate and no replacement local-CI workaround is required. The failed hosted attempt remains historical, as recorded in the [current owner disposition](EXECUTION.md#current-owner-disposition). A disposable profile or VM is a test-isolation method, not a new clean-OS or multi-machine product requirement. Current extension tooling audit is clean following the Oct 17 migration; candidate 3's historical advisory report remains immutable. Microsoft redistribution entitlement is unconfirmed for external distribution only and does not block local development. Use [the concrete packaged acceptance procedure](P3-PACKAGED-ACCEPTANCE.md) for any separately authorized acceptance work. No distribution consent has been given.

Candidate 4 historical tooling record: it completed the normal installer/VSIX pipeline after the VSCE 4 migration, passed all 46 extension tests, a full npm audit with zero advisories, and 10/10 isolated installer scenarios; its independent snapshot preserved and verified all 201 inputs. See the [candidate 4 report](../../10-17-2026/evidence/P1-CANDIDATE4.md) and [build-tool migration evidence](../../10-17-2026/evidence/P1-BUILD-TOOL-ADVISORIES.md). Candidate 3 and its historical advisory record remain immutable. This tooling history does not describe Candidate 5's changed Host payload.

Current source and package status: Candidate 3 and Candidate 4 are immutable historical packages; the later active-write regression showed that those host binaries can leave stale vectors after interruption. Candidate 5 packages the correction and passed 10/10 exact-payload installer scenarios with 209 build inputs independently verified and zero mismatches. The durable journal protects newly recorded writes but does not repair historical unjournaled orphans. Current validation passed 46/46 focused embedded tests with zero skips, 206 standard managed tests with zero failures and 34 explicit opt-in skips, and 3/3 Windows path checks. The browser failure-recovery pass exercised visible missing-dependency, real lock and ACL recovery, natural session expiry, and stale/disconnected UI behavior; missing Weaviate/model dependencies were not restored in that failure-only pass. Four matching Weaviate journal cases remain blocked/unexecuted after automatic review rejected container startup. The local native-CI definition passed actionlint 1.7.12 and 33 contract fixtures; hosted run 39013101526 failed before runner allocation because GitHub reported an account billing lock, with runner ID 0, no steps and no artifacts. The owner later removed the requirement to build native code in CI; CI is no longer an acceptance gate and no local-CI workaround is required. The failed attempt remains historical. See the [owner disposition](EXECUTION.md#current-owner-disposition), [hosted-CI execution evidence](../../10-17-2026/evidence/P1-HOSTED-NATIVE-CI.md), [browser fault-recovery evidence](../../10-17-2026/evidence/P3-BROWSER-FAULT-RECOVERY.md), [missing-dependency observation](../../10-17-2026/evidence/P3-BROWSER-MISSING-DEPENDENCIES.md), the [Candidate 5 report](../../10-17-2026/evidence/P1-CANDIDATE5.md), [active-write evidence](../../10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md), and [path evidence](../../10-17-2026/evidence/P3-WINDOWS-PATH-BOUNDARIES.md). At Candidate 5 final verification, an unattributed Docker backend was observed running while the owned Weaviate container remained stopped; this is not Docker-off installation evidence. Existing ingestion measurements predate the journal and are not Candidate 5 performance results. The existing 9/7 README checklist state is unchanged; remaining broad product, installed-client and release rows remain open. Existing Candidate 3 human acceptance authorizes continued development; no distribution consent is recorded.

The hosted native-CI attempt (run 39013101526) failed before runner allocation on a GitHub account billing lock; runner ID was 0, with no workflow steps or artifacts, and no native build ran. This is a historical result, not a current acceptance blocker: the owner removed the requirement to build native code in CI, and no local-CI workaround is required. See the [hosted-CI report](../../10-17-2026/evidence/P1-HOSTED-NATIVE-CI.md) and [current owner disposition](EXECUTION.md#current-owner-disposition).

## October 17 bounded development investigation

The [ONNX intra-op threading investigation](../../10-17-2026/evidence/P3-INTRA-OP-THREADING.md) preserved numerical and mixed-retrieval parity, but all tested limits (1/2/4 threads) failed the preregistered performance gates. The coordinator accepted retaining the current default. Production and candidate3 remain unchanged; the long-sequence throughput variance remains open without a target waiver. See the [test-only scope and method](../../10-17-2026/plan/INTRA-OP-EXPERIMENT.md) for the bounded continuation.

The [ONNX microbatch experiment](../../10-17-2026/evidence/P3-MICROBATCH-EMBEDDING.md) passed all 3,334 compatibility gates, but batch sizes 2 and 4 failed the performance gates: synthetic elapsed-time ratios were 1.108 and 1.137 versus scalar inference. The recommendation is to retain scalar inference; no production batching change was made. The unchanged 10 files/second engineering target and production throughput gap remain unresolved, with no waiver.
