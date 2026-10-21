# ADR-006: Pluggable Vector Store with Embedded LanceDB

Status: Accepted  
Implementation status: Windows x64 native/provider and same-source local package verification passed; Candidate 3 implementation/evidence accepted by the project owner 2026-10-17; Candidate 5 is the latest completed installer/VSIX with 10/10 isolated scenarios and 209 verified inputs. Candidate 3/4 remain immutable historical packages with the later-discovered active-write bug. Normal-profile installed launch, R2.10 hosted CI execution and final technical release decision remain open.
Date: 2026-07-26  
Related Features: [.swe/04-FEATURE/FEATURE-10-EMBEDDED-LANCEDB-VECTOR-STORE.md](../04-FEATURE/FEATURE-10-EMBEDDED-LANCEDB-VECTOR-STORE.md)  
Supersedes: The externally-managed-Weaviate-only constraint in [PLAN-02](../03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md) and [FEATURE-08](../04-FEATURE/FEATURE-08-CROSS-PLATFORM-HOST-PACKAGING.md); Weaviate remains supported.

---

## Implementation plan (step-by-step)

- [x] Generalize vector-store configuration, health, installer discovery, and reset descriptions without changing `IVectorStore` search/indexing semantics.
- [x] Add a pinned Rust native library using the official LanceDB Rust SDK and expose a narrow, versioned C ABI.
- [x] Implement the managed LanceDB adapter, schema/index lifecycle, ownership verification, exclusive-open behavior, and deterministic cleanup.
- [x] Add installer selection for embedded LanceDB or an external local Weaviate endpoint; preserve existing selections on repair/upgrade.
- [ ] Add provider contract, parity, packaging, corruption, reset, cancellation, and platform tests.
- [ ] Run .NET, Rust, extension, installer, live-provider, format, security, and package-content verification.
- [x] Update architecture, installation, recovery, licensing, and support documentation.

Partial implementation and verification evidence is recorded in
[FEATURE-10](../04-FEATURE/FEATURE-10-EMBEDDED-LANCEDB-VECTOR-STORE.md).
The accepted decision is not release-ready. The historical assessment used an
available hash-validated DLL without rebuilding it. That limitation does not
describe the fresh October 16 locked source build recorded below. Keep the
dated assessment as history, separate from current verification.

The active October 16 follow-up is recorded in [P1 release evidence](../../reports/10-16-2026/evidence/P1-NATIVE-RELEASE.md),
including the fresh source-tied build, patched dependency audit, real judged
provider parity, process corruption/contention/shutdown tests, owned reset,
quiesced SQLite/vector/ownership rollback and ten actual isolated installer
scenarios. Rust tests/fmt/clippy and full .NET format pass. A process-pinned
module is required because SDK workers outlive individual database handles;
database resources and writer locks still close normally. The project owner
accepted candidate3 implementation/evidence on 2026-10-17; see the [decision
record](../../reports/10-16-2026/plan/HUMAN-ACCEPTANCE-2026-10-17.md). The normal installer
in a fresh Windows profile and standalone launch remain untested. Final candidate3 provenance ties all 200 unchanged inputs to the
normal installer/VSIX; ten separate isolated setup scenarios and embedded
Docker-unavailable checks pass. Actual production ingestion measures
2.019–2.813 files/s across providers/corpora, below the hardware-dependent
10 files/s target. App-local signed MSVC runtime imports are verified, but
applicable redistribution entitlement is unconfirmed and external distribution
is not approved; entitlement constrains external distribution, not local
development. The separate exact-payload isolated campaign passes ten cases
and the published embedding runtime's guard is enabled. Historical
toolchain absence and scaffold-only observations do not describe the current code.

The subsequent guarded dynamic-padding follow-up preserves the tested embedding
profile and mixed existing/new vectors. It raises judged-corpus ingestion above
the lower target, but moderate synthetic ingestion remains 2.513–2.692 files/s;
no blanket performance pass is claimed. Candidate3 evidence also records native
failure at deep custom data paths and retained extension build-tool advisories
at the October 16 snapshot. Short local storage paths and explicit disposition
of the data-path limit remain part of the supported-release review; acceptance
of candidate3 evidence does not waive them or authorize distribution.

The October 17 candidate 4 build completed with VSCE 4, a zero-advisory npm
audit, 46 passing extension tests and 10/10 exact-payload isolated installer
scenarios; all 201 inputs were independently preserved and verified. See the
[candidate 4 report](../../reports/10-17-2026/evidence/P1-CANDIDATE4.md) and
[build-tool migration evidence](../../reports/10-17-2026/evidence/P1-BUILD-TOOL-ADVISORIES.md).
Candidate 3's human acceptance authorizes continued development; repackaging
the unchanged Host/native runtime does not create a separate development
approval gate. Normal-profile installed launch remains open; a disposable
profile or VM is a test-isolation method, not a new clean-OS or multi-machine
product requirement. R2.10-supply_chain requires a CI build, but the current
candidate build was local and no CI execution evidence is recorded. The final
technical release decision remains open; redistribution entitlement constrains
external distribution only, and no distribution consent has been given.

The subsequent active-write regression found that sealed Candidate 3/4 host
binaries could leave stale vectors after a provider mutation completed but
SQLite manifest publication was interrupted. Current sources durably journal
new and obsolete IDs before provider mutation and recover unmanifested intents
before reconciliation completes; historical unjournaled orphans are outside
this mechanism. Final embedded validation passed 46/46 with zero skips, the
standard managed suite passed 206 with 34 explicit opt-in skips, and Windows
path checks passed 3/3. Four corresponding Weaviate cases remain blocked and
unexecuted after automatic review rejected container startup. The native CI
definition passed actionlint and 33 local contract fixtures, but no remote
workflow has run. Candidate 5 completed the normal installer/VSIX build and
10/10 exact-payload isolated installer campaign; all 209 inputs were verified.
At final verification an unattributed Docker backend was running while the
owned Weaviate container remained exited, so Docker-off installed acceptance is
not established. See the
[active-write correction](../../reports/10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md),
[path results](../../reports/10-17-2026/evidence/P3-WINDOWS-PATH-BOUNDARIES.md),
and [CI definition results](../../reports/10-17-2026/evidence/P1-WINDOWS-NATIVE-CI.md).
The Candidate 3 human acceptance authorizes continued development; it does not
change the technical release decision or authorize distribution.

---

## Context

LocalRAG currently has a useful provider boundary: indexing, search, removal, and health depend on `IVectorStore`, while `Program.cs` selects the concrete `WeaviateVectorStore`. The current installer and extension discovery contract are not provider-neutral, however. They collect a Weaviate endpoint, persist `weaviateEndpoint` in schema-v1 `install-settings.json`, and pass it to the host. The management reset contract is also partly Weaviate-specific in its target, warning, ownership proof, and collection terminology.

The product must support two installation choices:

1. Connect to an operator-managed local Weaviate instance.
2. Use LanceDB OSS as an embedded vector store requiring no database service.

LanceDB OSS runs in-process and stores data at a local path. Its officially supported SDKs are Python, TypeScript, and Rust; there is no officially supported .NET SDK. The TypeScript package ships native libraries for Windows, macOS, and Linux, but using it would require a Node sidecar and would no longer be an in-process database inside `LocalRag.Host`. The LanceDB organization also publishes a C API, but it is not listed among the officially supported SDKs and adds a second compatibility surface.

Goals:

- Keep `IVectorStore` as the application integration seam.
- Add a true in-process LanceDB provider to the C# host.
- Preserve external local Weaviate behavior and existing installations.
- Keep SQLite as operational truth and provider data as rebuildable searchable state.
- Preserve FEATURE-09 confirmation, fencing, ownership, recovery, and fail-closed reset behavior.
- Package every native dependency reproducibly for each supported runtime identifier.

Non-goals:

- Automatic migration or copying of an existing Weaviate index into LanceDB.
- Remote LanceDB Enterprise, object-storage-backed LanceDB, or a LocalRAG vector-store server.
- Running LanceDB in the VS Code extension process.
- Supporting two active vector stores in one LocalRAG host.
- Changing REST or MCP retrieval contracts.

---

## Stakeholders (who needs this to be clear)

| Role | What they need to know | Questions this ADR must answer |
| ---- | ---------------------- | ------------------------------ |
| Product / Owner | Installer choices and compatibility | Is Weaviate retained, and what is the no-service option? |
| Engineering | Provider, native ABI, schema, and lifecycle seams | How does C# safely host LanceDB without a .NET SDK? |
| DevOps / SRE | Packaging, storage, health, recovery, rollback | What files are installed, owned, retained, and observed? |
| QA | Cross-provider parity and failure matrix | What proves LanceDB behaves like the current provider? |

---

## Decision

LocalRAG will keep `IVectorStore` as the provider-neutral application contract and add embedded LanceDB through a LocalRAG-owned Rust `cdylib` built against a pinned official LanceDB Rust SDK, exposed to .NET through a narrow versioned C ABI and managed `SafeHandle` adapter.

Key points:

- `LocalRag:VectorStore:Provider` selects exactly one provider: `Weaviate` or `LanceDb`.
- Existing installations and schema-v1 installer settings resolve to `Weaviate`. Fresh interactive installs recommend `LanceDb`; repair and upgrade preserve the prior valid selection. Unattended installs must supply or preserve an explicit provider value.
- Weaviate remains an `HttpClient`-based external provider and retains its endpoint, API-key, collection, schema, and ownership behavior.
- LanceDB runs inside `LocalRag.Host`; no Node, Python, container, background database service, or network listener is introduced.
- The native library owns one Rust async runtime and LanceDB connection per managed adapter. The C ABI uses opaque handles, explicit ABI/version negotiation, bounded Arrow-compatible batches, deterministic error ownership, and no callbacks into managed code.
- LanceDB data defaults to `%LOCALAPPDATA%\LocalRag\vectors\lancedb` and uses a versioned `rag_chunks_v1` table with a fixed 384-element `float32` vector column, cosine distance, BM25 full-text indexing on `content`, and scalar/filter support for source, language, and relative path.
- The adapter constructs filters from validated structured fields. It never accepts caller-provided SQL or filter expressions.
- `SearchMode.Vector`, `Lexical`, and `Hybrid` retain their public semantics. Hybrid retrieval runs vector and BM25 candidates and applies a deterministic, tested fusion that honors the existing `alpha` contract instead of exposing provider-native scoring differences.
- `chunkId` is the merge key. Batched upserts use match-update plus not-matched-insert behavior; deletes remain idempotent.
- Index maintenance is bounded and observable. Queries remain complete across unindexed fragments; optimization/index rebuild is scheduled outside the interactive path according to measured row/change thresholds.
- Only one LocalRAG host may open a LanceDB path. A provider lock and native open failure make readiness unhealthy rather than risking concurrent ownership.
- Installer settings advance to schema v2 and store a provider discriminator plus only the selected provider's non-secret settings. Workspace settings may override an external Weaviate endpoint but may not silently change the installed provider or LanceDB path.
- A configured provider change is rejected when indexed state exists. Provider migration is a separate future workflow; users may explicitly reset and rebuild through the management boundary.
- `IManagementVectorStore` becomes provider-neutral by exposing a stable reset target/description while retaining ownership verification, reset, and recovery operations.
- LanceDB ownership is recorded in a dedicated metadata table and bound to `installation-owner.id`. Reset drops and recreates only the owned `rag_chunks_v1` table; it preserves source folders, models, configuration, unrelated directories, and unrelated tables.
- Native artifacts, licenses, Cargo lockfile, checksums, supported RIDs, and ABI compatibility are release-gated. Runtime download of native code is prohibited.

---

## Diagram

```mermaid
flowchart LR
    A[Installer provider choice] --> B[install-settings schema v2]
    B --> C[LocalRag Host]
    C --> D[IVectorStore]
    D --> E[Weaviate adapter]
    D --> F[LanceDB managed adapter]
    E --> G[External local Weaviate]
    F --> H[Versioned C ABI]
    H --> I[Rust LanceDB SDK]
    I --> J[Owned local LanceDB path]
    C --> K[SQLite operational truth]
```

---

## Alternatives considered

### Official TypeScript SDK in a Node sidecar

- Pros: Officially supported SDK; prebuilt native packages cover Windows, macOS, and Linux.
- Cons: Adds a runtime and child-service protocol, duplicates lifecycle/health/authentication concerns, and is not in-process in `LocalRag.Host`.
- Rejected because: It does not meet the embedded integration goal and weakens the existing single-host architecture.

### LanceDB C API consumed directly by .NET

- Pros: C ABI is naturally callable through P/Invoke and exposes core database operations.
- Cons: The C API is not listed as an officially supported LanceDB SDK; its independent ABI and release maturity become an external support dependency.
- Rejected because: A small LocalRAG-owned ABI over the official Rust SDK gives the project control over compatibility, error handling, and the exact feature surface.

### Replace Weaviate with LanceDB

- Pros: Simplest provider configuration and no external prerequisite.
- Cons: Breaks existing installations, live-test workflows, reset behavior, and operators who prefer Weaviate.
- Rejected because: The product requirement explicitly preserves local Weaviate as an option.

### Implement vector search directly in managed code

- Pros: No Rust/native boundary.
- Cons: Reimplements storage, ANN, BM25, indexing, versioning, and filtering instead of using an established embedded database.
- Rejected because: It creates a much larger correctness and maintenance burden.

---

## Consequences

### Positive

- Fresh installs can run without Docker or a separate vector database service.
- Existing application services and public REST/MCP contracts remain stable.
- Weaviate compatibility is retained.
- The provider boundary becomes explicit and testable rather than being implied only by `IVectorStore`.
- LanceDB data remains local, rebuildable, and covered by the existing reset safety model.

### Negative / risks

- The repository gains a Rust toolchain, native ABI, RID matrix, supply-chain surface, and unsafe-code review burden.
  - Mitigation: Keep the ABI minimal, pin dependencies, use `Cargo.lock`, generate headers, use managed `SafeHandle`, audit every unsafe block, and validate packaged hashes/licenses.
- LanceDB and Weaviate ranking scores are not numerically equivalent.
  - Mitigation: Define provider-independent result ordering and deterministic fusion tests against a shared judged corpus; do not promise raw-score equality.
- LanceDB FTS/vector indexes require maintenance after ongoing writes.
  - Mitigation: Track modification thresholds, expose unindexed-row/index state, run bounded optimization outside interactive requests, and test flat-scan completeness.
- Native crashes can terminate the host.
  - Mitigation: Validate all inputs before FFI, fuzz the ABI, bound memory/batches, test corrupted stores in isolated processes, and fail startup on ABI mismatch.
- Provider switching is intentionally not automatic.
  - Mitigation: Preserve upgrades, reject unsafe changes with clear guidance, and require an explicit reset/rebuild until a separate migration feature exists.

---

## Impact

### Code

- Stable integration seam: `src/LocalRag.Host/Application/Contracts.cs` (`IVectorStore` remains provider-neutral).
- Provider configuration/selection: `Configuration/LocalRagOptions.cs`, `Configuration/LocalRagOptionsValidator.cs`, `Program.cs`, and `appsettings.json`.
- New managed adapter: `Infrastructure/LanceDb/LanceDbVectorStore.cs`, native interop/SafeHandle types, provider lock, schema/index maintenance, and provider diagnostics.
- New native project: `src/LocalRag.LanceDb.Native/` with a pinned Cargo manifest/lockfile, versioned C ABI, generated header, Arrow conversion, and Rust tests.
- Generic health: replace `Health/WeaviateHealthCheck.cs` with a provider-neutral vector-store health check.
- Provider-neutral management: `Application/ManagementContracts.cs`, `Infrastructure/Management/LocalRagManagementService.cs`, ownership/reset state, and management tests.
- Installer/extension: `scripts/Build-Installer.ps1`, `src/installer/LocalRag.iss`, native-asset manifest, `scripts/README.md`, `src/vscode-extension/src/installerSettings.ts`, `extension.ts`, configuration contributions, and tests.

Feature toggles:

- `LocalRag:VectorStore:Provider` defaults to `Weaviate` in host configuration for backward compatibility.
- No hidden fallback between providers. A selected provider failing readiness stays failed/degraded with provider-specific guidance.

### Data / configuration

- Add provider-neutral `VectorStoreOptions` with `Provider`, `Weaviate`, and `LanceDb` child settings.
- Advance `install-settings.json` to schema v2; schema v1 migrates in memory to external Weaviate.
- Add a provider identity/fingerprint to operational state so a mismatched existing index fails closed.
- LanceDB owns `rag_chunks_v1` plus a metadata/ownership table under its dedicated data path.
- No automatic Weaviate-to-LanceDB copy or schema conversion.

### Documentation

- Update FEATURE-10, PLAN-02, DESIGN Sections 4, 5.9, 10, 13, 14, 16, 17, and 19.
- Update README and `scripts/README.md` during implementation.
- Document provider selection, data locations, backup/retention, repair, reset, unsupported switching, native licenses, and troubleshooting.
- `AGENTS.md` needs no new planning rule; implementation guidance must call out native/unsafe review and provider-parity verification.

---

## Verification

### Objectives

- Prove `IVectorStore` behavior and REST/MCP results remain provider-independent.
- Prove local LanceDB works in-process on every advertised RID without Node, Python, Docker, or a network listener.
- Prove installer upgrades preserve Weaviate while fresh installs can select either provider.
- Prove reset cannot delete an unowned or unrelated LanceDB table/path.
- Prove ABI mismatch, corrupt native assets, lock contention, corrupt data, and cancellation fail safely.

### Test environment

- Windows x64 is mandatory for the current installer; every later advertised RID needs a matching native runner.
- Use disposable SQLite, LanceDB, source, model, and installer roots. Use a dedicated live Weaviate collection for parity.
- Real pinned LanceDB native artifacts and real local Weaviate are required for release parity; fakes are allowed only for unit fault injection.

### Test commands

- build: `dotnet build .\LocalRag.sln -c Release`; locked Rust release build command added by the native project; `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-Installer.ps1 -Configuration Release -SkipModelDownload -SkipDependencyRestore`
- test: `dotnet test .\LocalRag.sln -c Release`; `cargo test --locked`; from `src/vscode-extension`, `npm test`
- format: `dotnet format .\LocalRag.sln --verify-no-changes --no-restore`; `cargo fmt --check`; from `src/vscode-extension`, `npm run lint`
- coverage: collect managed and Rust adapter coverage with the repository-approved tools selected during implementation; skipped live-provider tests are not release evidence

### New or changed tests

| ID | Scenario | Level | Expected result | Notes / Data |
| -- | -------- | ----- | --------------- | ------------ |
| ADR-06-001 | LanceDB create/upsert/search/delete | Native/Integration | Stable schema and complete vector, lexical, and hybrid behavior | Real native library |
| ADR-06-002 | Same corpus through Weaviate and LanceDB | Integration/Evaluation | Contract/filter/order invariants pass within approved relevance tolerances | Shared judged corpus |
| ADR-06-003 | Fresh install selects either provider | Installer/E2E | Schema-v2 settings and launch use only selected provider | Windows x64 |
| ADR-06-004 | Upgrade schema-v1 install | Installer/E2E | Existing Weaviate selection and data are preserved | Upgrade fixture |
| ADR-06-005 | ABI mismatch, missing/corrupt DLL, or path lock | Native/Host | Startup/readiness fails safely with actionable diagnostics | Isolated process |
| ADR-06-006 | Unowned LanceDB reset target | Management/Integration | Reset is refused before SQLite or LanceDB deletion | Marker/table fixtures |
| ADR-06-007 | Confirmed owned LanceDB reset and recovery | Management/Integration | Only owned LocalRAG table/state is recreated; unrelated data remains | Fault phases |
| ADR-06-008 | Provider change with indexed state | Host/Installer | Change is refused; no mixed state or implicit migration | Existing-source fixture |
| ADR-06-009 | Cancellation/disposal during search or write | Native/Concurrency | No use-after-free, deadlock, stale callback, or partial managed commit | Stress/fault test |

### Regression and analysis

- Keep all host, extension, management, reconciliation, structural evaluation, Weaviate live, and installer suites green.
- Add `cargo clippy --locked -- -D warnings`, dependency/license audit, unsafe-code review, ABI/header compatibility check, native-symbol allowlist, package checksum/content validation, and `git diff --check`.
- Record provider, ABI version, schema version, index state, operation latency, and safe error category; never log chunk content, source roots, credentials, or raw native memory.

---

## Rollout and migration

1. Land provider-neutral configuration, health, management wording, and schema-v2 parsing while Weaviate remains the only selectable runtime.
2. Add the pinned native library and managed LanceDB adapter behind explicit `LanceDb` selection.
3. Add shared provider contract/parity tests and owned-reset recovery tests.
4. Add verified native assets and installer selection for Windows x64.
5. Recommend LanceDB for fresh interactive installs only after the full release gate passes; upgrades retain Weaviate.

Backward compatibility:

- Host defaults and schema-v1 installer settings continue to select Weaviate.
- REST, MCP, source, chunk, search, and management endpoints remain stable.
- Existing Weaviate collections and SQLite state are not migrated or deleted.

Rollback:

- Repairs/upgrades preserve the configured provider.
- A code rollback may continue an existing Weaviate installation.
- A LanceDB installation cannot roll back to a build lacking LanceDB support without an explicit provider reset/rebuild; the installer must block that downgrade and preserve data.

---

## References

- [DESIGN.md](../01-DESIGN/DESIGN.md)
- [PLAN-02](../03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md)
- [ADR-003](ADR-003-local-management-and-destructive-reset.md)
- [FEATURE-08](../04-FEATURE/FEATURE-08-CROSS-PLATFORM-HOST-PACKAGING.md)
- LanceDB quickstart: https://docs.lancedb.com/quickstart
- LanceDB SDK support: https://docs.lancedb.com/api-reference
- LanceDB Rust/Node releases: https://github.com/lancedb/lancedb/releases
- LanceDB hybrid search: https://docs.lancedb.com/search/hybrid-search
- LanceDB FTS maintenance: https://docs.lancedb.com/search/full-text-search
- LanceDB merge insert: https://docs.lancedb.com/tables/update

---

## Filing checklist

- [x] File saved as `.swe/02-ADR/ADR-006-pluggable-vector-store-with-embedded-lancedb.md`.
- [x] Status reflects the accepted decision.
- [x] Links to the related feature, plan, design, tests, and ADR are filled in.
- [x] Diagram section contains a Mermaid diagram.
- [x] `.swe/01-DESIGN/DESIGN.md` is updated for provider boundaries and interactions.
