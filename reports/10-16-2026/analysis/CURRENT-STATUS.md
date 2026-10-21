# Local RAG — current status

**Ghostworx corporate analysis | October 16, 2026**

## Assessment

Local RAG is a working Windows-oriented indexing and retrieval application with substantial recovery, document processing, editor integration, and management functionality. It is a sound foundation for a personal knowledge service. It is not yet a workspace-isolated knowledge platform, browser management product, or container-ready backend.

The latest working tree contains a real embedded LanceDB implementation, beyond what some planning documents describe. It compiles with the managed solution, and a targeted test against the available native DLL passed. This does not establish full native release readiness or reproducibility from today's Rust source.

The highest-value next investment is a consistent source catalog and authorization boundary. Both named workspace/global knowledge bases and a management website depend on it. Keep deployment work separate from those product changes.

## Scope and evidence

- Assessed directory: `C:\Users\justin\Source\Organizations\Ghostworx\tooling\local-rag`, branch `main`, baseline HEAD `057c8d9160b81239c1fad696546ef915e5339731`.
- The working directory is authoritative, including modified and untracked source, tests, native code, installer changes, and documentation. HEAD is an anchor, not the assessed version by itself.
- Refreshed `codebase-memory-mcp` with `index_repository(mode="full", persistence=false)`: **4,532 nodes / 10,648 edges**, project `C-Users-justin-Source-Organizations-Ghostworx-tooling-local-rag`. Used architecture, symbol search, snippets, call tracing, and graph-augmented text searches. Build/vendor/output directories were excluded by the indexer; relevant packaging files and artifacts were inspected separately.
- Source findings below are current inspections. Roadmap states are document claims. Effort and architecture recommendations in the companion reports are analyst estimates.
- No application features, installed services, or existing indexes were changed. Verification generated ordinary build/test outputs; the native test used its own temporary database.

## Implemented capabilities

| Area                | Current implementation                                                                                                                                                     | Practical boundary                                                                                                                      |
| ------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| Host                | ASP.NET Core on .NET 10; REST, Streamable HTTP MCP, background indexing and health checks in one process                                                                   | SDK pinned to 10.0.302; publishing and installation target Windows x64                                                                  |
| Source catalog      | SQLite registry with stable source IDs, canonical root, display name, status and lifecycle metadata                                                                        | One filesystem root per source; duplicate and overlapping roots rejected; no description, workspace ownership or visibility field       |
| Ingestion           | Plain text/code/configuration, DOCX extraction, PDF native text, English OCR; file-size and document-expansion limits                                                      | OCR explicitly throws on non-Windows; no general promise of every file format                                                           |
| Structural chunking | Eight adapters: C#, TypeScript/JavaScript, Python, Markdown, JSON, YAML, XML and TOML; generic fallback; token bounds and provenance                                       | C# uses lexical masking, regex declarations and brace pairing; this is structural retrieval, not compiler-grade semantic analysis       |
| Embeddings          | Local BGE ONNX implementation, WordPiece tokenization, 384-dimensional default profile                                                                                     | Model assets must be provisioned; no implemented Ollama/LM Studio/remote embedding adapter was found                                    |
| Vector persistence  | Weaviate adapter and new managed/Rust LanceDB adapter selected through `IVectorStore`                                                                                    | Exactly one provider per host; host configuration defaults to Weaviate; no automatic cross-provider data migration                      |
| Search              | Hybrid, lexical and vector modes; source IDs, language/path filters, bounded results; stable chunk lookup                                                                  | No implemented reranker, neighbor expansion, multi-stage contextual retrieval, or relevance guarantee established by this review        |
| Synchronization     | File watchers, debounce/stability checks, durable reconciliation generations/leases, retry/recovery state and source removal fencing                                       | Real provider recovery tests require explicit external dependencies                                                                     |
| Consistency         | Chunk-profile changes trigger reprocessing; profile-transition sources remain query-invisible until convergence                                                            | A failed transition can legitimately leave a source unavailable to search                                                               |
| VS Code             | Explorer folder actions, source/status tree, search, filters, result navigation, bounded context copy                                                                      | Index Folder currently sends the root without a metadata dialog; opening results is restricted to matching workspace paths              |
| Management          | Separate management token/policy, index/remove/reset MCP tools and REST management operations; confirmation and ownership mechanisms for destructive management operations | Ordinary authenticated REST also exposes source registration/deletion/reindex, so the normal bearer token is not a read-only credential |
| Operations          | Liveness/readiness, authenticated JSON metrics snapshot, recovery status and local logs                                                                                    | No browser dashboard, historical analytics, or complete management diagnostics API                                                      |

The editor's **Turn Indexing On/Off** action currently removes the registered index after confirmation and registers it again when turned on. It is not a persistent pause/resume API. A future website must label this accurately rather than display a misleading pause switch.

## Architecture and interfaces

```mermaid
flowchart LR
    V[VS Code extension] --> H[ASP.NET Core host]
    A[Agent: retrieval MCP] --> H
    M[Management client: separate token] --> H
    H --> R[Registry and retrieval services]
    H --> I[Watchers and reconciliation workers]
    R --> S[(SQLite state and chunks)]
    I --> S
    I --> E[Local ONNX embeddings]
    R --> E
    I --> Q[IVectorStore]
    R --> Q
    Q --> W[(External Weaviate)]
    Q --> L[(Embedded LanceDB: selected alternative)]
```

The diagram shows alternatives, not simultaneous dual writes. The common service interfaces are useful extension seams; splitting the application into microservices is unnecessary for the requested features.

| Surface                            | Actual contract                                                                    |
| ---------------------------------- | ---------------------------------------------------------------------------------- |
| Retrieval MCP `/mcp`             | `rag_search`, `rag_get_chunk`, `rag_list_sources`, `rag_get_source_status` |
| Management MCP `/management/mcp` | `rag_index`, `rag_remove_index`, `rag_reset`                                 |
| REST `/api/v1`                   | Source create/list/get/status/delete/reindex, search, chunk retrieval              |
| REST `/api/v1/management`        | Index, remove-index, reset                                                         |
| Operations                         | `/health/live`, `/health/ready`, `/metrics`                                  |

REST supports more search parameters than `rag_search`, whose current arguments are query, source IDs and limit. The integrations share core retrieval but do not yet expose identical functionality. [Justin: implement parity]

## Material gaps and misleading signals

1. **Workspace authorization is absent.** `LocalTokenAuthenticationHandler` maps every normal-token caller to `local-extension`. The source schema contains no workspace identity or grant records. Source lists return the registry, and omitted search source IDs expand to eligible registered sources. Current visibility checks protect lifecycle/profile consistency, not different clients or workspaces. Root-path hashes redact paths; they are not access controls.
2. **Read-only MCP does not make its credential read-only.** Tool filtering keeps mutation tools off `/mcp`, but the same normal token can call mutating `/api/v1/sources` routes. A genuine agent read-only scope must be enforced independently of transport.
3. **The README mixes implementation with intended capabilities.** Broader claims about source-level client authorization, context expansion, similarity tools, multiple embedding providers and flexible host deployment exceed the inspected implementation. A CLI is an integration possibility through APIs, not an identified standalone CLI product.
4. **Lexical retrieval still invokes embeddings.** `RagSearchService.SearchAsync` calls `EmbedQueryAsync` for every search mode. Lexical search currently cannot be presented as an ONNX-independent fallback.
5. **Local privacy controls are limited.** `FilePolicy` excludes selected directories, reparse points, `.env`, `.pem` and `.key` files. That is not comprehensive secret detection inside otherwise eligible files.
6. **Roadmap and code disagree.** PLAN-02 says FEATURE-06 is not started despite working editor search code/tests. FEATURE-10 still reports a blocked native release gate despite substantial code and a usable local DLL. FEATURE-04 and FEATURE-08 are marked with priority **Rejected** and status **Not started**. The new analysis requests revisit those areas; they do not silently change the roadmap or authorize implementation.

## Verification performed

| Check                                                                                                                         | Result on assessed working tree                                                 | What it proves                                                                                                                                                        |
| ----------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `dotnet test LocalRag.sln -c Release --no-restore`                                                                          | **158 passed, 4 skipped, 0 failed; 162 total**; managed projects compiled | Current managed build and enabled tests pass using existing restored dependencies                                                                                     |
| `npm test` in `src/vscode-extension`                                                                                      | **27 passed, 0 failed**; includes TypeScript compilation                  | Extension helper, contract, settings and navigation tests pass                                                                                                        |
| Targeted `LanceDbNativeIntegrationTests`, manifest explicitly set to `artifacts/native-test/lancedb-native.manifest.json` | **1 passed, 0 skipped, 0 failed**                                         | Current managed code can load that hash-validated native DLL and exercise upsert, filtered search, optimization, ownership, delete and owned reset on disposable data |

The default native `[Fact]` returns early when its manifest variable is absent, so one of the initial 158 passes did not exercise native operations. The explicit second run resolves that narrow gap. The DLL's manifest SHA-256 is `D9D93E6F0036C2010EE6A7FA88F640C999099A9C93DB69D1245EEDE6FC342A58`; Rust was not rebuilt, so its equivalence to the latest Rust source remains unverified.

TRX evidence: `artifacts/analysis-2026-10-16/analysis-2026-10-16.trx` and `native-analysis-2026-10-16.trx`. These are ignored build evidence, not committed report dependencies. The four skipped checks cover real Weaviate, ONNX semantic inference, judged retrieval evaluation and live recovery. Installer/VSIX interaction, clean dependency restore, Rust suite, supply-chain gates, Linux execution, throughput and p95 performance were not rerun. No production-readiness or full release acceptance claim follows from the passing subset.

## Subsequent delivery update — October 17, 2026

This dated overlay does not revise the October 16 analysis above. Candidate 4 completed the normal installer/VSIX pipeline after the VSCE 4 migration, passed 46 extension tests, a full npm audit with zero advisories, and 10/10 exact-payload isolated installer scenarios. All 201 build inputs were independently preserved and verified. See the [candidate 4 report](../../10-17-2026/evidence/P1-CANDIDATE4.md) and [build-tool migration evidence](../../10-17-2026/evidence/P1-BUILD-TOOL-ADVISORIES.md).

The project owner's October 17 acceptance authorizes continued development. Candidate 4 repackages the unchanged published Host/native runtime after a build-tool correction, so no separate development-approval gate is added for this tooling update. Normal-profile installed launch and paired desktop behavior remain unverified; a disposable profile or VM is a test-isolation method, not a new clean-OS or multi-machine product requirement. The owner later removed the requirement to build native code in CI; CI is no longer an acceptance gate and no local-CI workaround is required. The failed hosted attempt remains historical in the [execution record](../plan/EXECUTION.md#current-owner-disposition). Applicable Microsoft redistribution entitlement constrains external distribution only. The final technical release decision and distribution consent remain open.

### Later delivery update — October 17, 2026

Candidate 5 completed the normal installer/VSIX build and a separately compiled, exact-payload isolated installer campaign passed 10/10 scenarios. The parent independently rehashed all 209 build inputs with zero mismatches; see the [Candidate 5 report](../../10-17-2026/evidence/P1-CANDIDATE5.md) and [verification record](../../../artifacts/runs/p4-20261017-manager/candidate-5-final-evidence-verification.json). Candidate 5 packages the durable vector-write journal and missing-directory diagnostic correction. Candidate 3/4 remain immutable historical packages with the discovered active-write defect; their old vectors are not retroactively repaired.

Current-source validation remains 46/46 focused embedded tests, zero skips; 206 standard managed tests passed, zero failed, with 34 explicit opt-in skips; and Windows path checks passed 3/3. The Oct 17 browser failure-recovery checks now cover visible missing-dependency state, actual lock/ACL recovery, natural session expiry and stale/disconnected UI state; that missing-dependency pass did not restore Weaviate or model files. Four corresponding Weaviate journal cases remain unexecuted after automatic review blocked container startup. The local native-CI definition passed actionlint 1.7.12 and 33 contract fixtures. The authorized hosted run 39013101526 failed before runner allocation because GitHub reported an account billing lock; runner ID was 0, with no steps or artifacts. The owner removed the requirement to build native code in CI; CI is no longer an acceptance gate and no local-CI workaround is required. This failed attempt remains historical; see the [owner disposition](../plan/EXECUTION.md#current-owner-disposition) and [hosted-CI report](../../10-17-2026/evidence/P1-HOSTED-NATIVE-CI.md). At Candidate 5 final verification, read-only inspection observed an unattributed Docker backend while the owned Weaviate test container remained exited; this is not Docker-off installation evidence. Existing ingestion measurements predate the journal and are not Candidate 5 performance results. The Candidate 3 acceptance still authorizes continued development; no repeat approval or signing gate is added, and distribution consent remains absent.

## Recommended order

1. Align roadmap and README with the working tree; make native test omissions explicit.
2. Deliver named-source metadata and the shared workspace/client policy described in [FEATURE-ANALYSIS.md](FEATURE-ANALYSIS.md).
3. Add the local management website described in [WEBINTERFACE.md](WEBINTERFACE.md), reusing those contracts.
4. Retain local host plus optional containerized Weaviate now; pursue a Linux backend only if its deployment benefits justify [DOCKER-FEASIBILITY.md](DOCKER-FEASIBILITY.md).
5. Apply the separately delegated [HOUSEKEEPING.md](HOUSEKEEPING.md) checklist after preserving active work.

## Primary code evidence

- [Host composition and routes](../../../src/LocalRag.Host/Program.cs), [domain records](../../../src/LocalRag.Host/Domain/Models.cs), [API contracts](../../../src/LocalRag.Host/Api/ApiContracts.cs).
- [Registry schema and overlap rules](../../../src/LocalRag.Host/Infrastructure/Sqlite/SqliteSourceRegistry.cs), [retrieval](../../../src/LocalRag.Host/Application/RagSearchService.cs), [normal-token identity](../../../src/LocalRag.Host/Authentication/LocalTokenAuthenticationHandler.cs).
- [Retrieval tools](../../../src/LocalRag.Host/Api/RagMcpTools.cs), [management tools](../../../src/LocalRag.Host/Api/RagManagementMcpTools.cs), [management service](../../../src/LocalRag.Host/Infrastructure/Management/LocalRagManagementService.cs).
- [Extension](../../../src/vscode-extension/src/extension.ts), [folder controls](../../../src/vscode-extension/src/sourceControls.ts), [file policy](../../../src/LocalRag.Host/Infrastructure/Processing/FilePolicy.cs), [structural chunkers](../../../src/LocalRag.Host/Infrastructure/Processing/StructuralChunkers.cs).
- [LanceDB adapter](../../../src/LocalRag.Host/Infrastructure/LanceDb/LanceDbVectorStore.cs), [native test](../../../src/tests/LocalRag.Host.Tests/LanceDbNativeIntegrationTests.cs), [Phase 2 status table](../../../.swe/03-PLAN/PLAN-02-PHASE2-RETRIEVAL-QUALITY-OPERATIONAL-HARDENING.md).
