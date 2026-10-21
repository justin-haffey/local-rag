# Feature: Embedded LanceDB Vector Store

Status: Windows x64 implementation and same-source local package verified; Candidate 3 implementation/evidence accepted by the project owner 2026-10-17; Candidate 5 is the latest completed installer/VSIX with 10/10 isolated scenarios and 209 verified inputs. Candidate 3/4 remain immutable historical packages with the subsequently found active-write bug. Normal-profile installed launch, R2.10 hosted CI execution and final technical release decision remain open.

Links:  
Plan: [.swe/03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md](../03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md)  
Modules: vector-store contracts and DI, LanceDB Rust native adapter, host configuration/health/management, installer, extension discovery/launch, provider parity tests  
ADRs: [ADR-006: Pluggable Vector Store with Embedded LanceDB](../02-ADR/ADR-006-pluggable-vector-store-with-embedded-lancedb.md), [ADR-003: Local Management and Destructive Reset](../02-ADR/ADR-003-local-management-and-destructive-reset.md)

---

## Implementation plan (step-by-step)

- [x] Generalize configuration, health, installer settings, extension launch, and management descriptions around a selected vector-store provider.
- [ ] Add the pinned Rust LanceDB native project and versioned C ABI with generated header, safe ownership, bounded batches, and platform builds.
- [x] Implement `LanceDbVectorStore` behind the existing `IVectorStore` contract with schema, merge-upsert, delete, vector/BM25/hybrid search, filters, and maintenance.
- [x] Add provider identity, exclusive-path locking, ownership verification, reset/recovery, and fail-closed provider-change detection. Fresh native, process, public HTTP and managed fault tests are linked in P1 evidence.
- [x] Add installer UI/silent parameters for embedded LanceDB or external local Weaviate and migrate settings schema v1 to v2 compatibly.
- [ ] Add provider contract, parity, management, native-fault, packaging, upgrade, and end-to-end tests.
- [ ] Run .NET/Rust/extension/installer/live-provider verification and record evidence before changing feature status.
- [x] Update README, scripts, architecture, troubleshooting, data-retention, native-license, and recovery documentation.

### Implementation evidence — 2026-07-26 (historical)

- Completed provider-neutral host options, validation, DI, health, management reset targeting, legacy Weaviate compatibility, and a persisted SQLite provider fingerprint that fails closed on indexed-state mismatch.
- Completed schema-v2 installer/extension discovery, fresh/unattended provider choice, repair/upgrade preservation, provider-specific launch environment, native-package manifest validation, and Windows x64 installer contract tests.
- Added a versioned native ABI/header and managed `SafeHandle`/manifest/path-lock adapter scaffold. At that time, native operations and the managed Arrow IPC codec returned a bounded not-ready failure.
- Verification passed: `dotnet build .\LocalRag.sln -c Release --no-restore` (0 warnings/errors); `dotnet test .\LocalRag.sln -c Release --no-restore` (150 passed, 4 explicitly gated live tests skipped); `dotnet format .\LocalRag.sln --verify-no-changes --no-restore`; extension `npm test` (27 passed) and `npm run lint`; `Test-InstallerPackaging.Tests.ps1`; and elevated `Test-InstallerScript.Tests.ps1` with Inno Setup 6.7.3.
- Required completion evidence was unavailable at that time. See the current evidence below before using these historical tool/package observations.
- FEATURE-10 must not be marked Complete or released until the remaining native implementation and every mapped POS/NEG/EDGE release gate passes.

### Current implementation and verification evidence — 2026-10-16

The active execution record is [P1 native release evidence](../../reports/10-16-2026/evidence/P1-NATIVE-RELEASE.md).
It distinguishes actual commands/results from pending native, package and human
release gates. The assessment results below remain historical evidence from
earlier that day, rather than the latest test totals.

- Native tests now explicitly skip unavailable assets in managed-only runs and fail without a manifest when `LOCALRAG_NATIVE_RELEASE=1`; both outcomes were executed and recorded in TRX.
- The pinned toolchain is available in isolated run tools. A current RustSec audit identified ten vulnerabilities in the old lock; compatible h2/quinn-proto/rustls patch updates resolved them without additional suppressions. The Windows graph audit passes with visible `paste` and `unsafe-libyaml` unmaintained warnings.
- ABI review and real execution corrected DLL unloading while SDK process-wide workers remained active, result-buffer release on post-call cancellation, and writer-lock release before shutdown drained. One validated DLL reference per canonical path remains until process teardown; a changed hash requires restart. Native ranking now gives equal raw scores equal ranks with a stable chunk-ID tie-break, and alpha endpoints exclude the zero-weight retrieval channel.
- The fresh locked native release build and PE/export/license checks pass. Nine native correctness/real ONNX/public HTTP tests pass, along with separate contention, concurrent disposal/reopen, corruption/refusal/restore probes and coherent quiesced rollback. All six Rust tests, fmt/clippy and full .NET format pass. The pre-guard complete managed correctness selection passed 198 tests with two explicit opt-in skips; current guard follow-up passes 18 affected and 17 Docker-unavailable checks.
- Both real providers pass the fixed shared 32-judgment relevance/search gates in lexical/vector/hybrid modes; native 1000-row search during incremental ingestion has p95 43.88 ms and peak working set 520 MB, with complete indexed/unindexed tails. Serial reference preparation measures about 2.9 files/s; no claim that the hardware-dependent 10 files/s engineering target is met. Production pipeline measurement and final package sizes are linked in P1 evidence.
- The installer now refuses an unsupported version downgrade. Its actual execution harness uses a separate compile-time test identity/root and isolated VS Code directories, with an explicit distinction from a fresh Windows profile test of the normal installer.
- Final candidate3's same-source installer/VSIX and ten actual isolated fresh/repair/upgrade/refusal/uninstall scenarios pass, with all 200 source inputs unchanged, normal profile state hashes unchanged and its test AppId removed. Published ORT eligibility is verified and embedded public HTTP/native checks pass with Docker unavailable. The project owner accepted candidate3's implementation/evidence on 2026-10-17; see [the decision record](../../reports/10-16-2026/plan/HUMAN-ACCEPTANCE-2026-10-17.md). Normal fresh-profile standalone install/launch remains unexecuted. Earlier candidates remain retained.
- Post-fix regression passes 11 native/public HTTP checks, including nested Windows sources through both providers. Corrected production ingestion warm medians are 2.019–2.813 files/s across providers/corpora, below the hardware-dependent 10 files/s engineering target. The final shipped-runtime native search p95 is 37.93 ms with complete tails; it does not waive the ingestion gap.
- Ten signed app-local MSVC release CRT files and their import closure are staged and hash-validated. Applicable redistribution entitlement is unconfirmed and constrains external distribution only; it does not block local development. The measured engineering-target variance remains unresolved and unwaived.
- A subsequently authorized exact-identity dynamic-padding guard preserves observed vectors, all 128 mixed retrieval rankings and embedding profile identity; unknown runtimes/models retain fixed width. Actual judged-corpus medians improve to 14.954/21.478 files/s, while moderate synthetic medians remain 2.513/2.692 and below the lower 10 target. Candidate3 follow-up is linked in P1 evidence. Deep custom vector paths can fail native readiness; short-path guidance and the retained failure/probe make this support constraint explicit. At the October 16 snapshot, extension build-tool advisories remained for human disposition; see the dated October 17 update below for the current tooling result.

### Current candidate and tooling update — 2026-10-17

Candidate 4 completed the normal installer/VSIX pipeline after the VSCE 4 migration. It passed all 46 extension tests, a full npm audit with zero advisories, and 10/10 exact-payload isolated installer scenarios; an independently verified snapshot preserves all 201 inputs. The published Host/native runtime assets match candidate 3. See the [candidate 4 report](../../reports/10-17-2026/evidence/P1-CANDIDATE4.md) and [build-tool migration evidence](../../reports/10-17-2026/evidence/P1-BUILD-TOOL-ADVISORIES.md). Candidate 3's recorded human acceptance authorizes continued development; packaging this unchanged-runtime tooling correction does not add a repeat development-approval gate. The candidate is unsigned as a local artifact, not because signing is an added acceptance criterion. Normal-profile installed launch and the final technical release decision remain open; a disposable profile or VM is a test-isolation method, not a new clean-OS or multi-machine product requirement. Applicable Microsoft redistribution entitlement constrains external distribution only. No distribution consent has been given.

R2.10-supply_chain requires native code to be built in CI. Candidate 4's verified build was executed locally; no CI execution evidence is recorded yet. The locally built package does not close that requirement.

### Current source correction and verification — 2026-10-17

The embedded-provider test exposed a stale-vector window when Pause followed a successful vector mutation but preceded SQLite manifest publication. The current source now journals new and obsolete vector IDs durably before mutation, publishes file manifests and retirement atomically, and recovers unmanifested pending IDs before reconciliation completes. The journal does not discover historical orphan vectors from older hosts; Candidate 3 and Candidate 4 remain immutable historical packages with the known issue. See the [active-write correction and limits](../../reports/10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md) and [independent review](../../reports/10-17-2026/evidence/P1-ACTIVE-WRITE-INDEPENDENT-REVIEW.md).

The final focused embedded validation passed 46/46 with zero skips; the standard managed suite passed 206, failed zero, and explicitly skipped 34 opt-in tests. Windows path-boundary validation passed 3/3. Four corresponding Weaviate journal cases remain unexecuted because automatic review blocked container startup. The Windows native CI definition passed actionlint 1.7.12 and 33 local contract fixtures, but no remote CI run has occurred; R2.10 remains open. Candidate 5's exact-payload isolated installer campaign passed 10/10 and its 209 build inputs were independently verified; see the [Candidate 5 package report](../../reports/10-17-2026/evidence/P1-CANDIDATE5.md). At final verification an unattributed Docker backend was running and the owned Weaviate test container remained exited, so these results do not establish Docker-off installed acceptance. See [path evidence](../../reports/10-17-2026/evidence/P3-WINDOWS-PATH-BOUNDARIES.md) and [CI definition evidence](../../reports/10-17-2026/evidence/P1-WINDOWS-NATIVE-CI.md). Existing Candidate 3 human acceptance authorizes continued development; it does not grant distribution consent or change the unresolved technical release decision.

### Earlier October 16 assessment (historical)

- Current source contains the embedded LanceDB native and managed implementations, including CRUD/search paths, provider selection, management targeting, package scripts, and integration coverage. The native DLL identified by `artifacts/native-test/lancedb-native.manifest.json` loaded successfully in a targeted managed integration run; its manifest SHA-256 is `D9D93E6F0036C2010EE6A7FA88F640C999099A9C93DB69D1245EEDE6FC342A58`.
- The current status assessment recorded `dotnet test LocalRag.sln -c Release --no-restore` at 158 passed, 4 skipped, 0 failed, and extension `npm test` at 27 passed. A separate targeted `LanceDbNativeIntegrationTests` invocation passed 1 test against that manifest-selected DLL.
- The Rust source was not rebuilt for that assessment. The tested binary therefore does not establish equivalence with the current Rust source or a reproducible clean native build. Full native fault/ownership/reset coverage, live provider parity, installer/VSIX interaction, clean restore, Rust/supply-chain gates, performance, and supported-release matrix remain unverified.
- These results establish implemented code and a narrow executed native-DLL path. They do not establish FEATURE-10 completion, reproducible native release readiness, or package acceptance. See [the current status report](../../reports/10-16-2026/analysis/CURRENT-STATUS.md) for evidence limits.

---

## Purpose

Let a developer install and run LocalRAG without Docker or a separate vector database service by selecting embedded LanceDB, while retaining the option to connect to an existing local Weaviate instance.

---

## Stakeholders (who needs this to be clear)

| Role | What they need from this spec |
| ---- | ----------------------------- |
| Product / Owner | A clear installer choice, compatibility behavior, and no-service value |
| Engineering | Exact provider, native ABI, schema, search, lifecycle, and reset seams |
| DevOps / SRE | Reproducible native packages, data paths, health, upgrades, rollback, and support matrix |
| QA | Executable cross-provider contract/parity and installer/recovery scenarios |

---

## Scope

### In scope

- One active provider per host: external local Weaviate or embedded LanceDB.
- A LocalRAG-owned Rust native library using the official LanceDB Rust SDK and a managed C# adapter implementing `IVectorStore` and `IManagementVectorStore`.
- LanceDB schema/table/index creation, merge-upsert, chunk/source deletion, vector search, BM25 search, deterministic hybrid fusion, structured filters, and bounded maintenance.
- Provider-neutral options, validation, dependency injection, health/readiness, diagnostics, ownership, reset, and recovery.
- Windows installer and VS Code discovery/launch schema-v2 selection, plus backward-compatible schema-v1 Weaviate handling.
- Verified native assets, licenses, checksums, ABI versioning, supported-RID packaging, and shared provider contract tests.

### Out of scope

- Automatic migration/copy of an existing Weaviate index into LanceDB.
- Switching providers while indexed state exists without an explicit future migration/reset workflow.
- LanceDB Enterprise, object storage, remote LanceDB, or exposing LanceDB directly over REST/MCP.
- Running LanceDB in the extension process or a Node/Python sidecar.
- Multiple active providers, replication, backup/export/import, or cross-provider failover.
- Changing public REST/MCP search contracts or SQLite's operational-truth role.

---

## Business Rules

- R2.10-provider_choice: installer and host support exactly `Weaviate` and `LanceDb`; there is no automatic runtime fallback.
- R2.10-embedded: `LanceDb` runs in-process in `LocalRag.Host` without Node, Python, Docker, a child database service, or a network listener.
- R2.10-contract: both providers implement the same `IVectorStore` readiness, idempotent upsert/delete, source-delete, filters, cancellation, and lexical/vector/hybrid result contract.
- R2.10-compatibility: schema-v1 settings and existing upgrades remain Weaviate; fresh interactive installs recommend LanceDB; repair preserves the selected provider.
- R2.10-provider_identity: operational state records the provider/schema fingerprint; a configured mismatch with indexed data fails closed and does not mix stores.
- R2.10-schema: LanceDB uses versioned tables, a fixed embedding dimension, cosine distance, BM25 content index, deterministic `chunkId` merge key, and provider-independent chunk metadata.
- R2.10-filter_safety: source, language, and path filters are built from structured validated values; no caller SQL/filter expression crosses the ABI.
- R2.10-ranking: lexical, vector, and hybrid modes remain observable and deterministic; provider score differences cannot alter authorization, filtering, limits, or stable tie-breaking.
- R2.10-exclusive_open: one host owns a LanceDB path; contention/corruption/ABI mismatch fails readiness with repair guidance.
- R2.10-owned_reset: confirmed reset affects only selected-provider data proven to belong to this installation; unrelated LanceDB tables/paths and Weaviate collections are preserved.
- R2.10-no_migration: installer refuses an in-place provider change when indexed state exists and explains the explicit reset/rebuild requirement.

---

## User Flows

### Primary flows

1. Fresh install with embedded LanceDB
   - Actor: Developer
   - Trigger: Run LocalRAG setup.
   - Steps: Select **Embedded LanceDB (recommended)**; installer writes schema-v2 provider settings and verified native files; extension launches the host; host opens the owned LanceDB path, creates/validates schema and indexes, and becomes ready.
   - Result: Indexing and search work without Weaviate, Docker, Node, Python, or a database service.
2. Fresh install with local Weaviate
   - Actor: Developer
   - Trigger: Select **Connect to local Weaviate**.
   - Steps: Enter/validate endpoint; installer writes schema-v2 Weaviate settings; extension launches host with selected provider; existing Weaviate adapter validates the collection.
   - Result: Current external-provider behavior remains available.
3. Upgrade or repair
   - Actor: Developer/installer
   - Trigger: Install a newer or repaired LocalRAG package.
   - Steps: Read existing settings; preserve provider and non-secret settings; replace complete host/native version; validate discovery and ABI; retain mutable vector and SQLite data.
   - Result: No provider switch, mixed binaries, or silent index loss.
4. Confirmed reset with LanceDB selected
   - Actor: Authorized local management principal
   - Trigger: Complete the existing two-call `rag_reset` confirmation flow.
   - Steps: Fence/drain work; verify installation/table ownership; reset SQLite and only the owned LanceDB chunk table; recreate schema; verify empty state; clear recovery marker.
   - Result: LocalRAG index state is empty and ready while source files and unrelated data are preserved.

### Edge cases

- Schema-v1 installer settings -> resolve to Weaviate and upgrade to schema v2 without changing provider.
- Missing/corrupt/wrong-RID native library or ABI mismatch -> host fails before database mutation and reports repair guidance.
- LanceDB path locked by another host -> readiness fails; no second writer starts.
- Corrupt LanceDB table/index -> readiness identifies provider/schema failure; no automatic destructive repair.
- Provider changed with indexed state -> startup/installer refuses and preserves both configured data and prior index.
- FTS/vector index has an unindexed tail -> results remain complete through bounded fallback; maintenance is queued outside the interactive request.
- Native call cancellation or host shutdown -> no managed commit after cancellation, use-after-free, orphaned handle, or callback.
- Reset marker remains after a partial failure -> readiness stays unhealthy and only a fresh confirmed recovery may continue.

---

## System Behaviour

- Entry points: installer provider page/silent parameters, extension discovery/launch, host options/DI/startup, `IVectorStore`, health/readiness, and management reset.
- Reads from: schema-v2 install settings, host configuration, SQLite provider/index state, native manifest, LanceDB local tables, or selected Weaviate endpoint.
- Writes to: versioned LanceDB tables/indexes and ownership metadata when selected; existing Weaviate collection when selected; SQLite provider fingerprint and operational state; installation/discovery settings.
- Side effects / emitted events: loads a verified native library in-process, acquires an exclusive provider lock, creates/optimizes provider indexes, and records provider-safe logs/metrics.
- Idempotency: `chunkId` merge-upsert, distinct deletes, schema validation, and owned reset/recovery are retry-safe within existing coordinator/maintenance fencing.
- Error handling: provider-specific internal errors map to stable LocalRAG health/error categories; raw native memory, SQL, absolute paths, content, credentials, and dependency responses are not exposed.
- Security / permissions: per-user data path, least-privilege files, loopback-only Weaviate requirement for local management reset, structured filter construction, native asset hash/ABI validation, and fail-closed ownership.
- Feature flags / toggles: `LocalRag:VectorStore:Provider`; default host value `Weaviate` for compatibility; installer recommends LanceDB only for fresh interactive installs.
- Performance / SLAs: preserve Phase 2 search p95 target on the reference corpus; bound FFI batches/memory, serialize schema/maintenance operations, and keep optimization off the request path.
- Observability: provider/ABI/schema/index state, open/lock failures, operation latency/failure, unindexed rows, maintenance duration/outcome, and reset phases with bounded labels.

### Proposed implementation touchpoints

| Layer | Files / modules | Change |
| ----- | --------------- | ------ |
| Application | `src/LocalRag.Host/Application/Contracts.cs` | Keep `IVectorStore` stable; add contract tests rather than provider branching in callers. |
| Management | `Application/ManagementContracts.cs`, `Infrastructure/Management/LocalRagManagementService.cs`, `ManagementStateStores.cs` | Generalize target/warning/ownership terminology and retain confirmation/fencing/recovery. |
| Configuration | `Configuration/LocalRagOptions.cs`, `LocalRagOptionsValidator.cs`, `appsettings.json` | Add provider discriminator and LanceDB path/table/maintenance settings; validate incompatible combinations. |
| Composition | `src/LocalRag.Host/Program.cs`, host project, `LocalRag.sln` | Select one provider, register generic health, load native dependency only for LanceDB. |
| Managed provider | new `Infrastructure/LanceDb/` | SafeHandle/PInvoke ABI, locking, schema/index lifecycle, Arrow conversion, CRUD/search/fusion, diagnostics. |
| Native provider | new `src/LocalRag.LanceDb.Native/` | Pinned Rust SDK, Cargo lockfile, narrow C ABI, runtime/connection ownership, tests, generated header. |
| Existing provider | `Infrastructure/Weaviate/WeaviateVectorStore.cs` | Conform to provider descriptor/contract tests; preserve HTTP behavior. |
| Health | replace `Health/WeaviateHealthCheck.cs` with provider-neutral vector-store health | Report selected provider without leaking internals. |
| Installer/build | `scripts/Build-Installer.ps1`, new native manifest/build script, `src/installer/LocalRag.iss`, `scripts/README.md` | Stage/validate native assets and provider UI/settings v2; preserve upgrades/uninstall data. |
| Extension | `src/vscode-extension/src/installerSettings.ts`, `extension.ts`, `package.json`, tests | Parse settings v1/v2, pass provider-specific environment only, show provider-aware repair guidance. |
| Tests | new LanceDB/provider-contract tests; existing management, search, reconciliation, Weaviate, installer, and extension suites | Prove provider parity, faults, reset safety, packaging, and compatibility. |

---

## Diagrams

```mermaid
sequenceDiagram
    participant U as User
    participant I as Installer
    participant E as VS Code extension
    participant H as LocalRag Host
    participant V as IVectorStore
    participant L as Embedded LanceDB

    U->>I: Select LanceDB or Weaviate
    I->>I: Write settings schema v2
    E->>I: Read installation settings
    E->>H: Launch selected provider
    H->>V: EnsureReady
    V->>L: Open owned local path
    L-->>V: Schema and index ready
    V-->>H: Ready
```

---

## Verification

### Test environment

- Environment / stack: Windows x64 installer and host, pinned Rust toolchain/native library, .NET host, VS Code extension, disposable local LanceDB path, real loopback Weaviate, real ONNX model for release E2E.
- Data and reset strategy: unique temporary source/SQLite/LanceDB/Weaviate roots and ownership IDs; unrelated table/collection sentinels; upgrade settings fixtures; isolated processes for native crash/corruption/lock tests.
- External dependencies: LanceDB is in-process; live Weaviate is required only for provider parity and Weaviate choice. No Node/Python/Docker dependency is allowed for the LanceDB path.

### Test commands

- build: `dotnet build .\LocalRag.sln -c Release`; locked Rust release build; `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-Installer.ps1 -Configuration Release -SkipModelDownload -SkipDependencyRestore`
- test: `dotnet test .\LocalRag.sln -c Release`; `cargo test --locked`; from `src/vscode-extension`, `npm test`
- format: `dotnet format .\LocalRag.sln --verify-no-changes --no-restore`; `cargo fmt --check`; from `src/vscode-extension`, `npm run lint`
- coverage: managed and Rust adapter coverage command selected during implementation; live LanceDB/Weaviate E2E and judged-corpus parity are mandatory release evidence

### Test flows

**Positive scenarios**

| ID | Description | Level | Expected result | Data / Notes |
| -- | ----------- | ----- | --------------- | ------------ |
| POS-10-001 | Fresh embedded install, index, and search | Installer/E2E | Host ready; lexical/vector/hybrid return bounded source-linked results | No database service |
| POS-10-002 | External Weaviate install remains functional | Installer/E2E | Existing endpoint/collection behavior passes | Loopback Weaviate |
| POS-10-003 | LanceDB CRUD/filter contract | Native/Integration | Idempotent merge/delete and exact source/language/path filtering | Real native library |
| POS-10-004 | Owned LanceDB reset | Management/Integration | Only LocalRAG SQLite and owned chunk table reset/recover | Unrelated sentinel table |
| POS-10-005 | Upgrade/repair preserves provider | Installer/E2E | Provider, data, discovery, and compatible settings retained | v1 and v2 fixtures |

**Negative scenarios**

| ID | Description | Level | Expected result | Data / Notes |
| -- | ----------- | ----- | --------------- | ------------ |
| NEG-10-001 | Missing/corrupt/wrong ABI native asset | Host/Packaging | No database mutation; actionable repair failure | Mutated package |
| NEG-10-002 | Unowned LanceDB reset target | Management/Integration | Refused before SQLite/table deletion | Wrong ownership ID |
| NEG-10-003 | Provider changed with indexed state | Host/Installer | Refused; no mixed state or implicit migration | Existing Weaviate fixture |
| NEG-10-004 | Malformed filter/query/native payload | Unit/Native | Rejected before SQL/FFI execution or bounded error returned | Injection/boundary corpus |
| NEG-10-005 | Corrupt store or unavailable Weaviate | Integration | Selected provider is degraded/unhealthy; no fallback | Provider-specific fault |

**Edge cases**

| ID | Description | Level | Expected result | Data / Notes |
| -- | ----------- | ----- | --------------- | ------------ |
| EDGE-10-001 | Concurrent host opens same LanceDB path | Process/Concurrency | One owner; second host fails readiness without mutation | Two processes |
| EDGE-10-002 | Cancellation/disposal during batch/search | Native/Concurrency | No partial managed commit, leak, deadlock, or use-after-free | Stress/fault hooks |
| EDGE-10-003 | FTS/vector unindexed tail | Integration/Load | Complete results; bounded maintenance queued | Threshold boundaries |
| EDGE-10-004 | Partial reset then recovery | Management/Fault | Marker/readiness remain failed until fresh confirmed recovery succeeds | Phase fault injection |
| EDGE-10-005 | Equal/near-equal provider scores | Evaluation | Stable deterministic tie-break and limit across providers | Shared judged corpus |

### Test mapping

- Integration tests: shared `IVectorStore` contract suite, LanceDB schema/CRUD/search/filter/index/ownership, provider identity, management reset, reconciliation, and live Weaviate parity.
- API tests: unchanged REST/MCP contracts and provider-neutral health/readiness/error behavior.
- UI / E2E tests: installer provider choices, v1/v2 upgrade, extension launch/repair, package install/index/search/reset/uninstall.
- Unit tests: options validation, settings parsing, safe filter construction, score/fusion normalization, ABI marshalling, provider fingerprint, and path ownership.
- Static analysis: .NET format/analyzers, TypeScript lint, Rust fmt/clippy/audit, unsafe/ABI review, native exports, dependency/license inventory, package hashes/content, and `git diff --check`.

### Non-functional checks

- Performance / load: compare both providers on the Phase 2 corpus; record p50/p95 search, ingest throughput, memory, native-call overhead, index/optimization duration, and package size.
- Security / privacy: fuzz ABI inputs, inspect unsafe blocks and logs, verify no raw SQL/caller filters, validate per-user permissions, and prove unrelated-path/table preservation.
- Observability: assert provider, ABI/schema/index state, lock contention, latency/failure, maintenance, and reset metrics/logs without full paths/content/secrets.

---

## Definition of Done

- All R2.10 rules and flows are implemented and linked to automated tests.
- Both installer choices pass install/launch/health/index/search/repair/upgrade/uninstall E2E on every advertised RID.
- Shared provider contract and judged-corpus parity tests pass for lexical, vector, hybrid, filters, ordering, limits, cancellation, and deletes.
- Owned reset/recovery and all negative/edge safety cases pass without unrelated data loss.
- Native ABI/version, hashes, licenses, dependency audits, unsafe review, package content, and rollback/downgrade gates pass.
- .NET, Rust, extension, format/lint, live-provider, performance, and installer verification pass with no skipped required evidence.
- DESIGN, ADR-006, PLAN-02, FEATURE-08 compatibility notes, README, scripts, installation, troubleshooting, data-retention, and recovery documentation are synchronized.
- A human reviewer accepts the recorded implementation and release evidence before status changes to Complete. **Satisfied for candidate3 evidence by the project-owner decision dated 2026-10-17** (see [acceptance record](../../reports/10-16-2026/plan/HUMAN-ACCEPTANCE-2026-10-17.md)); the candidate4 packaging correction does not require a separate development approval. Remaining technical release gates, including the R2.10 CI execution evidence, still prevent Complete status. Distribution consent and applicable redistribution entitlement also remain unresolved.

---

## References

- Plan: [.swe/03-PLAN/PLAN-02](../03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md)
- Architecture: [.swe/01-DESIGN/DESIGN.md](../01-DESIGN/DESIGN.md)
- Decisions: [ADR-006](../02-ADR/ADR-006-pluggable-vector-store-with-embedded-lancedb.md), [ADR-003](../02-ADR/ADR-003-local-management-and-destructive-reset.md)
- Related packaging: [FEATURE-08](FEATURE-08-CROSS-PLATFORM-HOST-PACKAGING.md)
- Code seams: `src/LocalRag.Host/Application/Contracts.cs`, `Application/ManagementContracts.cs`, `Program.cs`, `Infrastructure/Weaviate/`, `Infrastructure/Management/`, `Health/`, `src/installer/`, `scripts/`, `src/vscode-extension/`
- LanceDB quickstart: https://docs.lancedb.com/quickstart
- LanceDB SDK support: https://docs.lancedb.com/api-reference
- LanceDB hybrid search: https://docs.lancedb.com/search/hybrid-search
- LanceDB full-text search: https://docs.lancedb.com/search/full-text-search
- LanceDB merge insert: https://docs.lancedb.com/tables/update
