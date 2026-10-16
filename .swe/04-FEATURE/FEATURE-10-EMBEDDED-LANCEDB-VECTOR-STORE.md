# Feature: Embedded LanceDB Vector Store

Status: Implementation in progress; blocked on native LanceDB completion and release verification

Links:  
Plan: [.swe/03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md](../03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md)  
Modules: vector-store contracts and DI, LanceDB Rust native adapter, host configuration/health/management, installer, extension discovery/launch, provider parity tests  
ADRs: [ADR-006: Pluggable Vector Store with Embedded LanceDB](../02-ADR/ADR-006-pluggable-vector-store-with-embedded-lancedb.md), [ADR-003: Local Management and Destructive Reset](../02-ADR/ADR-003-local-management-and-destructive-reset.md)

---

## Implementation plan (step-by-step)

- [x] Generalize configuration, health, installer settings, extension launch, and management descriptions around a selected vector-store provider.
- [ ] Add the pinned Rust LanceDB native project and versioned C ABI with generated header, safe ownership, bounded batches, and platform builds.
- [ ] Implement `LanceDbVectorStore` behind the existing `IVectorStore` contract with schema, merge-upsert, delete, vector/BM25/hybrid search, filters, and maintenance.
- [ ] Add provider identity, exclusive-path locking, ownership verification, reset/recovery, and fail-closed provider-change detection. Provider identity, managed locking, and mismatch detection are implemented; native ownership/reset/recovery remains incomplete.
- [x] Add installer UI/silent parameters for embedded LanceDB or external local Weaviate and migrate settings schema v1 to v2 compatibly.
- [ ] Add provider contract, parity, management, native-fault, packaging, upgrade, and end-to-end tests.
- [ ] Run .NET/Rust/extension/installer/live-provider verification and record evidence before changing feature status.
- [ ] Update README, scripts, architecture, troubleshooting, data-retention, native-license, and recovery documentation.

### Implementation evidence — 2026-07-26

- Completed provider-neutral host options, validation, DI, health, management reset targeting, legacy Weaviate compatibility, and a persisted SQLite provider fingerprint that fails closed on indexed-state mismatch.
- Completed schema-v2 installer/extension discovery, fresh/unattended provider choice, repair/upgrade preservation, provider-specific launch environment, native-package manifest validation, and Windows x64 installer contract tests.
- Added a versioned native ABI/header and managed `SafeHandle`/manifest/path-lock adapter scaffold. The native database operations and managed Arrow IPC codec intentionally return a bounded not-ready failure; they do not yet implement LanceDB CRUD/search/reset.
- Verification passed: `dotnet build .\LocalRag.sln -c Release --no-restore` (0 warnings/errors); `dotnet test .\LocalRag.sln -c Release --no-restore` (150 passed, 4 explicitly gated live tests skipped); `dotnet format .\LocalRag.sln --verify-no-changes --no-restore`; extension `npm test` (27 passed) and `npm run lint`; `Test-InstallerPackaging.Tests.ps1`; and elevated `Test-InstallerScript.Tests.ps1` with Inno Setup 6.7.3.
- Required completion evidence is unavailable/failed: no Rust/Cargo or MSVC toolchain is installed; no `Cargo.lock`, native DLL/PDB, real Arrow IPC implementation, LanceDB CRUD/search/reset tests, live LanceDB/Weaviate parity, performance, package hash/license inventory, clean-machine install, or full installer build exists.
- FEATURE-10 must not be marked Complete or released until the remaining native implementation and every mapped POS/NEG/EDGE release gate passes.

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
- R2.10-supply_chain: native code is pinned, built in CI, checksummed, licensed, audited, content-validated, and packaged per supported RID; runtime native downloads are forbidden.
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
- A human reviewer accepts the recorded implementation and release evidence before status changes to Complete.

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
