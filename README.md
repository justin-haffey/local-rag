# LocalGhost

**Local knowledge and project work for agentic AI.** LocalGhost indexes local folders with a fast local **ONNX embedding model** and stores searchable chunks in either embedded **LanceDB** or an external local **Weaviate** instance. Its LanceDB work add-on turns Markdown lists, tasks and project metadata into a shared Workbench for software, creative and operations workflows.

LocalGhost is the application name formerly displayed as Local RAG. Existing technical identifiers remain compatible: `.localrag.json`, `.localrag-work.json`, `LocalRag.Host`, environment/configuration keys, data directories, VS Code extension/command IDs, installer identity and MCP tool names are unchanged. This source branding update does not rename or reinstall an already installed host; older deployment evidence below retains its original version boundary.

## Introduction

Local-First Agentic RAG for Developers

This project is a local-first Retrieval-Augmented Generation platform designed for developers who want their coding assistants and autonomous agents to understand real repositories without surrendering source code to a cloud service. Developers can register folders directly from Visual Studio Code, where the system continuously discovers, parses, chunks, embeds, and indexes source files, documentation, configuration, and project metadata. The platform is built on C#/.NET, ASP.NET Core, SQLite, a selectable LanceDB or Weaviate vector store, and local embedding models.

The hosted C# Model Context Protocol (MCP) server exposes read-only retrieval tools for search, chunk retrieval, source listing, and source status. REST and MCP share source selection, search modes, language/path filters, limits and hybrid weighting. The VS Code extension and `/manage` website provide catalog metadata, persistent pause/resume, and search. The normal local bearer token does not provide separate authorization grants between clients, and the REST API also includes source-management operations.

The Windows host supports local BGE ONNX embeddings and selects one vector store: embedded LanceDB or external Weaviate. Durable reconciliation, bounded processing, file-policy exclusions, path redaction, and local authentication support workstation use. Search defaults to registered sources when source IDs are omitted; clients do not have independent source grants. See the current status report for implementation and verification boundaries.

## Workbench and Smart Markdown

The [Workbench](docs/workbench/README.md) brings work overview, Markdown tasks, search, knowledge bases, project configuration and system controls into one tabbed portal at `/workbench` (with `/manage` retained). The new work add-on supports embedded LanceDB and software, creative, operations or custom workspace conventions. It adds `work_get_overview`, `work_list_items` and `work_get_item` to read-only MCP; browser task checkboxes use guarded edits to their original Markdown files. See [FEATURE-011](.swe/features/011-smart-markdown-workbench/FEATURE.md) for implementation and acceptance status.

## Installation

### Components

- **Windows Host App -** Hosts the Synchronization engine, MCP Server and ONNX embedding model runtime.
- **VS Code Extension (VSIX) -** `Right-click → LocalGhost` provides folder-scoped index, toggle, refresh, and status actions, while the **LocalGhost Search** Explorer view provides safe in-editor retrieval.
- **Vector store -** Choose embedded LanceDB for an in-process, no-service database or connect to an externally managed local Weaviate endpoint.

### Prerequisites

- .NET SDK 10.0.302
- Node.js 22+ for the VS Code extension
- For source builds: the pinned Rust 1.91/MSVC native toolchain documented in [`src/LocalRag.LanceDb.Native/README.md`](src/LocalRag.LanceDb.Native/README.md)
- Only when selecting Weaviate: a local endpoint such as `http://127.0.0.1:8080`, bound to loopback, with no vectorizer module
- BGE Small English v1.5 ONNX assets in `%LOCALAPPDATA%\LocalRag\models\bge-small-en-v1.5`: `model.onnx` and `vocab.txt`

Provision the model explicitly; the bootstrap downloads the pinned official assets and verifies their SHA-256 hashes before installation:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\Install-LocalRagEmbeddingModel.ps1
```

### Configuration

Fresh installations and direct host launches default to embedded LanceDB. Upgrades retain the saved provider. Host settings are in [`src/LocalRag.Host/appsettings.json`](src/LocalRag.Host/appsettings.json). Set `LocalRag__VectorStore__Provider` to exactly `LanceDb` or `Weaviate`. LanceDB uses `LocalRag__VectorStore__LanceDb__Path`; Weaviate uses `LocalRag__VectorStore__Weaviate__Endpoint`. Legacy `LocalRag__Weaviate__*` settings remain compatible when no schema-v2 Weaviate section is supplied. Exactly one provider is active and there is no automatic fallback or cross-provider migration.

Structural chunking is enabled by default for C#, TypeScript/JavaScript, Python, Markdown, JSON, YAML, TOML, and the XML family (`.xml`, `.csproj`, `.props`, and `.targets`). Unsupported or malformed files use the mandatory generic line-preserving fallback. Every chunk records its kind, symbol/qualified symbol when available, structural locator, chunker ID/version, profile fingerprint, and exact line range. Both structural and generic chunks use the configured BERT WordPiece tokenizer as the final model-limit check.

Changing adapter enablement, token settings, embedding/tokenizer identity, or a chunker version changes the canonical chunk-profile fingerprint. The next reconciliation performs a forced full-source reindex and keeps that source out of search and chunk retrieval until all new chunks and stale-vector deletions succeed. Restart and retry resume the durable transition; failure leaves the source degraded and query-invisible. To roll back to generic chunking, set `LocalRag__Chunking__EnabledAdapters` to an empty array in local configuration, restart the host, and reindex the source. Restore the approved adapter list to roll forward again.

The backend requires `LocalRag__Authentication__Token`. The shared Windows launcher and extension use `LOCALRAG_MCP_TOKEN` when supplied, otherwise a per-user `client-token` file under the selected LocalGhost data directory. Keep that file private. The launcher establishes a short-lived browser session using a one-use ticket; it never puts the long-lived bearer token in the URL. Manual host startup still requires an explicit token.

### Manager and explicit project configuration

The Windows launcher `Start-LocalRag.ps1` starts or reuses the installed host and opens `/manage`; VS Code also contributes **LocalGhost: Open Workbench**. Closing an editor window leaves the shared host running. Use Task Manager to stop `LocalRag.Host` when needed. The project owner accepted candidate 3's implementation and evidence on 2026-10-17 and authorized continued development; this did not grant distribution consent. Candidate 5 is the latest completed local installer/VSIX package. Its exact-payload isolated installer campaign passed 10/10 scenarios and all 209 build inputs were independently verified; see the [Candidate 5 report](reports/10-17-2026/evidence/P1-CANDIDATE5.md). Candidate 3/4 remain immutable historical packages with the subsequently discovered active-write defect; Candidate 5 contains the corrected journal and path diagnostics. At the Candidate 5 verification boundary an unattributed Docker backend was running while the owned Weaviate test container remained exited, so this does not establish Docker-off acceptance. The existing acceptance authorizes continued development; no repeat approval or signing gate is added. Normal-profile installed-launcher and paired desktop checks, R2.10 hosted CI execution, the four blocked Weaviate journal cases, and the final technical release decision remain open. A disposable profile or VM is a test-isolation method, not a new clean-OS or multi-machine product requirement. Microsoft redistribution entitlement remains unconfirmed for external distribution; it does not block local development.

One registered folder is one knowledge base. Give it a name, description and local/global intent. Local scope associates it with an explicitly chosen project; neither scope is an access-control boundary. Metadata edits retain the source ID and do not re-embed content. Pause preserves the index but excludes it from search across restarts. Resume reconciles changes before restoring search visibility. Removal is a separate confirmed operation and preserves original files.

Use the manager or editor to author one explicitly chosen `.localrag.json`. Version one stores the solution name/description, catalog instance ID and exact selected source IDs. Version two adds project-relative indexedFolders, with explicit Preview/Apply controls in the Project tab and optional global source references. A project can therefore index only docs and .swe while remaining one dashboard project. The source folder may be outside that project. Invalid, missing, empty, wrong-instance or stale-source configurations never broaden config-aware searches. Legacy API calls that omit source IDs retain broad search; explicit empty IDs do not. Lexical queries do not require query embeddings, although indexing and vector/hybrid queries still require the model. See the [schema, examples and agent instructions](docs/project-configuration/README.md).

### Automatic reconciliation and recovery

Filesystem events are treated as hints. Each registered source also has durable, generation-based reconciliation state in SQLite, so watcher overflow, missed events, dependency failures, and host restarts can converge without discarding the existing index. Work is single-flight per source and bounded globally; a hint received during an active scan becomes at most one follow-up generation. Content already committed with the same hash is not re-embedded.

The following `LocalRag:Indexing` settings are validated when the host starts:

| Setting | Default | Valid range | Purpose |
| --- | ---: | ---: | --- |
| `ReconciliationIntervalMinutes` | 30 | 1-1440 | Periodic safety scan interval |
| `ReconciliationLeaseDurationSeconds` | 120 | 30-3600 | Expiry window for durable in-flight work |
| `ReconciliationLeaseRenewalSeconds` | 30 | 5-1200 and less than the lease duration | Renewal cadence for a running scan |
| `MaxConcurrentReconciliations` | 2 | 1-32 | Maximum sources reconciled at once |
| `ReconciliationDispatchPollSeconds` | 5 | 1-60 | Maximum idle delay before durable due work is checked |
| `ReconciliationHistoryLimit` | 20 | 1-100 | Successful/cancelled generations retained per source after a later checkpoint |

Environment-variable overrides use the normal double-underscore form, for example `LocalRag__Indexing__MaxConcurrentReconciliations=2`. Increase concurrency only when local ONNX, disk, and selected vector-store capacity can sustain it. Keep the renewal interval comfortably below the lease duration; startup validation rejects unsafe combinations.

Authenticated REST source responses and the `rag_list_sources` / `rag_get_source_status` MCP tools include an additive `recovery` object. `Clean` means the completed generation has caught up, `Queued` means durable work is waiting or backing off, `Running` is displayed as **Recovering** by the VS Code extension, and `Degraded` means automatic recovery needs attention. Status includes bounded causes, generation watermarks, safe failure codes/summaries, timestamps, and changed/deleted/unchanged counts. It does not expose source roots, relative paths, file content, lease identifiers, stack traces, or raw exception messages.

For a degraded source, first verify that its registered folder, selected vector store, and local model assets are available. For LanceDB, check that the configured path is writable, the packaged native manifest/DLL are intact, and another host does not own the path. Then select the LocalGhost status item in VS Code and choose **Queue recovery**, or call `POST /api/v1/sources/{sourceId}/reindex`. Do not edit SQLite recovery tables or delete vector data manually.

Current host sources durably journal vector IDs before provider mutations and recover interrupted file writes before reconciliation completes. This does not discover orphan vectors left by older, unjournaled host versions. For that historical case, preserve metadata, remove and re-register the folder, wait for Ready, and update explicit project memberships for the new source ID; original source files remain intact. See the [active-write recovery limits](reports/10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md).

The authenticated `/metrics` endpoint reports bounded request causes, watcher overflows, runs/outcomes/retries, recovered leases, durations, result counts, and current dirty/degraded gauges without source-, path-, content-, error-, or lease-labelled dimensions.

The `local-rag-skills` Codex plugin bundles the backend's Streamable HTTP MCP endpoint as `local_rag`. To let Codex and the extension share its bearer token without committing a secret, generate a high-entropy user environment variable once, then restart VS Code:

```powershell
$tokenBytes = [byte[]]::new(32)
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $random.GetBytes($tokenBytes)
} finally {
    $random.Dispose()
}
$token = [Convert]::ToBase64String($tokenBytes)
[Environment]::SetEnvironmentVariable('LOCALRAG_MCP_TOKEN', $token, 'User')
```

When `LOCALRAG_MCP_TOKEN` is available, the extension uses it to launch the backend and the plugin-provided MCP client uses it for bearer authentication. Otherwise, the extension uses the shared per-user token file; configure the MCP client explicitly with the matching credential. Do not put credentials in `.localrag.json` or commit them.

The separate `local-rag-mgmt` plugin provides explicitly invoked `rag-index`, `rag-remove-index`, and `rag-reset` skills through `/management/mcp`. Management is disabled by default. To enable it, configure `LocalRag__Management__Enabled=true` and set a high-entropy `LocalRag__Management__Token` that is different from the standard token; expose the same value to the plugin as `LOCALRAG_MANAGEMENT_TOKEN`.

Removal and reset use a two-call confirmation flow. Reset irreversibly recreates only the configured LocalGhost SQLite database and the selected ownership-verified vector target: the LocalGhost LanceDB table or the loopback Weaviate collection. Source folders, models, configuration, unrelated LanceDB tables, and unrelated Weaviate collections are preserved. If reset fails after destructive work begins, `/health/ready` remains unhealthy and `reset-state.json` remains in the configured data directory.

### Build and Run

```powershell
dotnet restore LocalRag.sln
dotnet test LocalRag.sln
pwsh ./scripts/Publish-Backend.ps1
Set-Location src/vscode-extension
npm install
npm run compile
```

### Package and Install the VS Code Extension

From the repository root, run:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Package-VsCodeExtension.ps1
```

The script restores extension dependencies, compiles and tests the extension, packages the VSIX, and installs `ghostworx-llc.local-rag` with the VS Code CLI. Build the standalone Windows host and installer with `scripts/Build-Installer.ps1`. Use `-SkipInstall` to create the VSIX without installing it.

To require real local inference during test execution, set `LOCALRAG_ONNX_TESTS=1`. To run live Weaviate integration tests, set `WEAVIATE_TEST_ENDPOINT=http://127.0.0.1:8080`. FEATURE-01's paired 32-query retrieval evaluation additionally uses `LOCALRAG_STRUCTURAL_EVAL=1` and can write its machine-readable evidence to `LOCALRAG_EVALUATION_REPORT`.

The extension manages only the packaged backend process. It does not manage Weaviate. If the selected vector store, native LanceDB asset, or model assets are unavailable, `/health/ready` becomes unhealthy and the extension provides provider-aware repair guidance.

## Key Features

### Developer Experience

* **VS Code Integration.** `Right-click → LocalGhost` provides **Index Folder**, **Toggle Indexing**, **Refresh Index**, and **Source Status** for the selected folder. Toggle removal requires confirmation and never targets another folder.
* **In-Editor Search.** Open **LocalGhost Search** in the Explorer, run **LocalGhost: Search**, choose sources plus Hybrid/Lexical/Vector mode and optional language/path filters, then open a result at its line or copy bounded context with provenance. Navigation stays within the matching real workspace path.
* **Client Surfaces.** Use the VS Code extension, REST API, or MCP retrieval endpoint. The repository does not include a standalone CLI product.
* **Shared Retrieval Services.** REST and MCP expose matching source IDs, modes, language/path filters, limits and hybrid weighting through shared application services.

### Search

* **Semantic, Lexical, and Hybrid Search.** Combine vector similarity with BM25 keyword matching to locate concepts, symbols, configuration values, error codes, and implementation details.
* **Code-Aware Chunking.** Language-aware parsers preserve classes, methods, functions, interfaces, documentation sections, configuration blocks, symbols, and line ranges as meaningful retrieval units.
* **Bounded Context Copy.** The VS Code extension can copy bounded context around a result. A general MCP context-expansion tool is not currently exposed.

### Agents

* **Codex Plugins.** The separately installed `local-rag-skills` plugin connects to the retrieval endpoint; management is provided by a separate plugin. These plugins are not vendored in this repository.
* **Agent-Ready MCP Server.** The retrieval endpoint exposes search, chunk retrieval, source listing, and source status. Management MCP is a separate authenticated surface.
* **Structured Results.** Agents receive source-scoped results with file paths, symbols, line ranges, relevance scores, content hashes, and indexing metadata.
* **Retrieval Surface.** The retrieval MCP endpoint exposes read-only tools. The normal bearer token can also access mutating REST source routes, so it is not an independent read-only credential.

### Indexing

* **Continuous Incremental Indexing.** File-system monitoring, content hashing, debounce controls, and reconciliation scans keep the index synchronized as files are created, modified, renamed, or deleted.
* **Microsoft Word Indexing.** Modern `.docx` files are extracted locally from bounded Open XML parts, including body text, tables, headers, footers, notes, and comments, without executing macros or following external relationships.
* **PDF Indexing.** Native `.pdf` text is extracted locally in page reading order, while scanned pages use bundled English Tesseract OCR. Page, extracted-text, OCR-page, DPI, and rendered-pixel limits bound processing.
* **Efficient Reprocessing.** Unchanged files and chunks are not re-embedded unnecessarily, reducing indexing time and compute usage.
* **Bounded Processing.** Bounded queues, retries, and recoverable reconciliation support incremental indexing; no multi-gigabyte scale claim has been verified.
* **Language Aware Structural Chunking.** Structural adapters currently cover C#, TypeScript/JavaScript, Python, Markdown, JSON, YAML, XML, and TOML, with a generic fallback.

### Models

* **Local Embeddings.** Uses the local BGE Small English v1.5 ONNX model. Ollama, LM Studio, Weaviate vectorizers, and remote embedding adapters are not implemented.
* **Versioned Profiles.** The host tracks its embedding and chunking profile so incompatible changes trigger a controlled reindex.

### Security

* **Local-First by Design.** Source code, embeddings, metadata, and search results remain local unless a remote provider or shared deployment is explicitly configured.
* **Current Access Model.** Local authentication and loopback hosting protect the workstation service boundary. There is no per-client source-grant system; file exclusions and path redaction are limited controls, not comprehensive secret scanning.

### Reliability

* **Resilient Synchronization.** File watchers are backed by startup and periodic reconciliation scans to detect missed, duplicated, or overflowed file events.
* **Recoverable Processing.** Deterministic chunk identities, checkpoints, stale-chunk cleanup, retry policies, and dead-letter handling make indexing safe to resume.
* **Operational Visibility.** Health endpoints, structured logs, metrics, source status, and indexing diagnostics expose the state of the system.

### Extensibility

* **Modular Architecture.** Host interfaces support the implemented Weaviate and LanceDB vector stores and structural chunkers; additional providers are future work.
* **One Core, Multiple Adapters.** REST, MCP, and VS Code use the same host services for their supported operations.
* **Windows Deployment.** The host is packaged as a Windows x64 application. The repository has no full-backend container package; only the external Weaviate option has a container definition.

## Repository map

| Path | Responsibility | Checks to consult |
| --- | --- | --- |
| `src/LocalRag.Host/` | ASP.NET Core host, REST/MCP endpoints, application and persistence services | `dotnet test .\LocalRag.sln -c Release` |
| `src/LocalRag.LanceDb.Native/` | Rust LanceDB native library, ABI header, lockfile and native README | `scripts/README.md`; locked Cargo build/tests and package checks |
| `src/vscode-extension/` | VS Code extension source, tests and package metadata | `npm ci`, `npm test`, `npm run lint` from this directory |
| `src/installer/` | Inno Setup installer definition | `scripts/Test-InstallerScript.Tests.ps1` and installer build prerequisites |
| `src/weaviate/` | Optional external Weaviate Compose configuration | Weaviate-specific setup in `scripts/README.md` |
| `src/tests/` | Host and integration tests, including document and structural fixtures | `dotnet test .\LocalRag.sln -c Release` |
| `scripts/` | Build, packaging, native, installer, and model provisioning scripts | Individual prerequisites and commands in [`scripts/README.md`](scripts/README.md) |
| `plugins/` | Repository-local plugin assets, when present | Separately installed `swe-codex` / `local-rag-skills` plugins are external dependencies |
| `.swe/` | Design, architecture decisions, plans, and feature records | Read linked upstream artifacts before implementation |
| `reports/` | Dated analysis and execution evidence | Treat reports as dated evidence with explicit scope and limitations |

`LocalRag.sln` includes the managed host and tests; it does not build/test the Rust library, VS Code extension, installer, or Weaviate container. Follow the component-specific commands above.
