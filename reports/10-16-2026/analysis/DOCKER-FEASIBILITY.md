# Local RAG — Docker Desktop feasibility

**Ghostworx corporate analysis | October 16, 2026**

## Decision

**Part of the solution already has a Docker deployment definition: Weaviate.** Keeping the Windows host, ONNX inference and filesystem watchers local while running Weaviate in Docker Desktop is the lowest-risk container arrangement today.

**The entire backend can reasonably become containerized, but it cannot be packaged unchanged and retain current behavior.** Linux container support needs deliberate networking, filesystem, authentication and native-runtime changes. The editor extension remains in VS Code and agents/browser clients remain outside the backend container. “Entire solution in one container” is therefore not a useful delivery target.

For a single Windows developer, finish and verify the embedded LanceDB installation path before making Docker a requirement. It removes the separate vector service without imposing Docker Desktop on the user. Containerization becomes more valuable for reproducible managed installations, CI fixtures or a future shared service; the latter also requires the authorization work in [FEATURE-ANALYSIS.md](FEATURE-ANALYSIS.md).

## What exists now

`src/weaviate/docker-compose.yml` defines one Weaviate container, a named data volume and host binding `127.0.0.1:8080:8080`. It disables external vectorizer modules and enables anonymous access, relying on the loopback deployment boundary. It references a development-tagged, amd64-specific image: `semitechnologies/weaviate:1.39.0-dev-d46e501.amd64`.

There is no host Dockerfile or full-backend Compose definition in the inspected tree. Publishing is hardcoded to self-contained `win-x64`, with an Inno Setup installer. The extension discovers a local executable and launches it when the backend is unavailable. These are desktop installation mechanisms, not container startup mechanisms.

This assessment did not start, rebuild or deploy containers and did not verify that an existing container is running. A Compose file establishes configuration availability, not deployment status. The source and verification baseline is documented in [CURRENT-STATUS.md](CURRENT-STATUS.md).

## Options

| Arrangement                                           | Feasibility from current tree                                       | Architectural value                                                                           | Recommendation                                                                 |
| ----------------------------------------------------- | ------------------------------------------------------------------- | --------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------ |
| Windows host + Docker Weaviate [Support]              | Existing Compose and HTTP adapter                                   | Isolates the external DB while preserving native file watching/OCR                            | **Use now when Weaviate is selected**                                    |
| Windows host + embedded LanceDB [Support]             | Implemented working-tree option; targeted native test passed        | No external database service; simplest potential desktop footprint                            | **Preferred desktop direction after release verification**               |
| Linux host container + separate Weaviate container    | Feasible with moderate-to-high implementation work                  | Repeatable backend deployment; avoids initial LanceDB Linux port                              | **Best first container prototype**                                       |
| Linux host container + embedded LanceDB               | Requires native Linux build/package/manifest support plus host work | Single backend service with durable mounted storage                                           | **Later option after a measured prototype**                              |
| Windows host container                                | Possible in principle; not proven by this repository                | May reuse Windows binaries but still needs runtime/OS compatibility and container policy work | **Do not select solely to avoid portability work**                       |
| Host watcher agent + remote/container indexing worker | Requires a new ingestion protocol and split ownership               | Can preserve host change detection while centralizing compute                                 | **Defer; distributed state is disproportionate for the current product** |

These options do not require separate containers per knowledge base. A logical catalog and source-ID filtering are sufficient for the named-KB feature.

## Concrete blockers to a Linux host container

### 1. The service rejects the ordinary container network model

`LocalHostingPolicy.ValidateConfiguredBindings` only accepts loopback listen addresses. `IsLoopbackRequest` requires both a loopback Host header and a loopback remote IP. A normal container listener must be reachable on its container interface, while a published connection traverses Docker's networking. Setting `ASPNETCORE_URLS=http://0.0.0.0:5198` alone is rejected; publishing the port alone is insufficient.

Introduce an explicit container hosting mode. It should allow the intended internal listener while requiring authentication, controlled Host/origin rules and host-side publication limited to `127.0.0.1`. Keep local desktop mode strict. Do not disable the existing policy globally or trust arbitrary forwarded headers. Docker documents published ports and its Desktop forwarding path; the need to adapt this host is an inference from those mechanics and the inspected checks. [Docker Desktop networking](https://docs.docker.com/desktop/features/networking/networking-how-tos/).

Weaviate's destructive ownership/reset methods also require a literal loopback IP endpoint. In a Compose network, `http://weaviate:8080` is not loopback, so management reset/recovery needs an explicitly trusted dedicated-service policy with existing ownership checks preserved. Ordinary connectivity and safe reset are separate problems. `host.docker.internal` is a host-service address, not a bypass for either policy.

### 2. Host paths and container paths differ

The extension currently submits Windows paths such as `C:\Projects\Example`; a Linux container sees something like `/sources/example`. Model/data defaults use `%LOCALAPPDATA%` and Windows separators. The source registry's root comparison and extension root hashes assume case-insensitive Windows paths.

Use explicit container data/model paths and a host-to-container source mapping. Keep the stable logical source ID independent of the physical mount path; retain a separate trusted host identity for editor navigation. Register only configured mount roots. A popup cannot automatically grant an existing container visibility into any newly chosen host folder: either pre-mount approved parent roots or provide an explicit mount-configuration/restart workflow.

Mount source roots read-only; keep SQLite and vector state writable on dedicated volumes. Mount model assets read-only after provisioning. Do not mount the Docker socket to let the application manage arbitrary mounts. Docker supports read-only bind mounts, but bind paths remain tied to the host configuration. [Docker bind mounts](https://docs.docker.com/engine/storage/bind-mounts/).

### 3. Windows-host file watching needs a different expectation

Docker's WSL guidance recommends Linux-filesystem sources for performance and states that Linux containers receive inotify events when the original files are in the Linux filesystem. Therefore, do not assume the existing watcher freshness behavior survives a bind mount from a Windows `C:` checkout. [Docker WSL best practices](https://docs.docker.com/desktop/features/wsl/best-practices/).

The existing durable reconciliation is useful, but its default **30-minute** interval may be unacceptable when watcher events are missed. Test create/edit/rename/delete, editor atomic saves, bulk branch switches and Docker sleep/resume on the intended host path. If necessary, add configurable polling with measured scan cost and an explicit freshness target. A host watcher bridge is a later alternative, not a free configuration change.

### 4. Native dependencies are genuinely platform-bound

- `TesseractPdfOcrService` explicitly throws on non-Windows. Disabling OCR can enable a smaller prototype but loses scanned-PDF support; mark that as a feature reduction. Full parity needs a Linux OCR/rendering implementation and packaged native dependencies.
- `LanceDbNativeManifest` accepts `win-x64` and `localrag_lancedb.dll`; Rust/tooling documentation targets `x86_64-pc-windows-msvc`. A Linux `.so`, RID-aware loading, build tooling, hashes, exports, dependency inventory and tests are required. A Windows DLL in a Linux image will not meet this contract.
- ONNX Runtime, SQLite and PDF processing dependencies must be tested in the selected Linux base image. Their .NET references alone do not prove all runtime assets work there.
- Current native LanceDB validation used an existing hash-validated Windows DLL. It does not prove a clean native rebuild or Linux compatibility.

### 5. Lifecycle, persistence and upgrades must be explicit

Add extension **external backend** mode so a stopped container produces connection/start guidance rather than launching a competing native host. Define credential provisioning for the container and clients without embedding tokens in images or committed Compose files.

Persist SQLite state, ownership/reset markers and the selected vector data coherently. Persist model assets separately. Retain the one-writer design: LanceDB takes an exclusive path lock, and scaling host replicas against shared embedded files is not supported by the current architecture. Docker restart policy is not a replacement for application recovery.

Use quiesced or application-coordinated backups so registry/chunks and vector content are recoverable together. Do not assume copying an active SQLite main file captures its WAL or that backing up only the vector volume is sufficient. If paths/provider fingerprints change during migration, use an explicit reindex/export strategy rather than expecting a Windows data directory to open unchanged inside Linux.

## Recommended target for a prototype

```mermaid
flowchart LR
    C[VS Code / agents / browser] --> P[Host loopback port 5198]
    P --> H[Linux Local RAG host: explicit container mode]
    R[Approved read-only source mounts] --> H
    M[Read-only model assets] --> H
    H --> S[(Persistent SQLite and ownership state)]
    H --> W[Weaviate service: internal Compose network]
    W --> D[(Persistent vector volume)]
```

Publish only the host's required loopback port. Keep Weaviate internal in the full-container option; use explicit credentials if other consumers share its network. Pin a validated image version/digest instead of promoting the current development tag automatically. Keep raw source content out of image layers and build context with a `.dockerignore`.

Start with code, plain text, DOCX and native-text PDF, with OCR explicitly disabled until ported. Run real ONNX inference. Only proceed to embedded LanceDB after the Linux native boundary is independently verified. Do not build a distributable container that advertises full parity while these exclusions remain.

## Effort and value

All estimates are engineering effort for one experienced developer with review support; ranges exclude the named-KB/web work and are not additive where one is a subset of another.

| Scope                                                                                                |                     Planning range | Confidence                                 |
| ---------------------------------------------------------------------------------------------------- | ---------------------------------: | ------------------------------------------ |
| Verify/document and harden existing Weaviate-only Compose deployment                                 |                          1–2 days | High; no host port                         |
| Bounded Linux host + Weaviate feasibility spike                                                      |                          2–5 days | Medium; reduced features, disposable data  |
| Supported local Linux-container backend with Weaviate, path mapping and tested polling; OCR excluded | 10–18 days total, including spike | Medium–low                                |
| Add Linux LanceDB and full OCR parity                                                                |              Additional 7–15 days | Low until native build/runtime spikes pass |

The native-only desktop approach has fewer moving parts for this Windows-focused workflow. Docker provides repeatability and an explicit service lifecycle, but adds VM/runtime overhead, mount administration, watcher uncertainty and a second packaging matrix. No performance/cost benchmark was run, so there is no quantified speed or memory-saving claim.

FEATURE-08 is marked Rejected/Not started in PLAN-02. Treat container host support as a new scoped product decision, not an already accepted portability requirement. Existing Weaviate container use does not require reopening the entire cross-platform roadmap.

## Go/no-go checks

- A clean image builds reproducibly and starts with non-root permissions, persistent data, provisioned model assets and no baked-in credentials.
- Intended loopback clients can authenticate; unintended listeners, Host headers and origins remain rejected. Retrieval credentials cannot use admin operations.
- Both indexing and source navigation correctly map Windows/WSL roots to mounted roots. Out-of-mount and traversal requests fail safely.
- File edits/deletes/renames converge within a measured freshness target on both supported filesystem locations; restart and sleep/resume recover correctly.
- Source/index state survives container recreation; backups restore a coherent catalog/vector pair; a second writer is refused.
- Weaviate outages, missing models, full disk, bad mounts and interrupted resets produce bounded errors without deleting source files or unrelated data.
- Benchmark indexing throughput, search p95, memory and reconciliation cost against the native host on the same corpus. Choose deployment from those results and operational benefits.
- If full parity is claimed, OCR and native LanceDB pass on the shipped Linux RID, alongside their package/ABI and end-to-end tests.

## Primary repository evidence

- [Existing Compose](../../../src/weaviate/docker-compose.yml), [Windows publisher](../../../scripts/Publish-Backend.ps1), [extension startup](../../../src/vscode-extension/src/extension.ts).
- [Binding/request policy](../../../src/LocalRag.Host/Authentication/LocalHostingPolicy.cs), [Weaviate ownership/reset policy](../../../src/LocalRag.Host/Infrastructure/Weaviate/WeaviateVectorStore.cs).
- [Host defaults](../../../src/LocalRag.Host/appsettings.json), [SQLite registry](../../../src/LocalRag.Host/Infrastructure/Sqlite/SqliteSourceRegistry.cs), [root identity](../../../src/vscode-extension/src/sourceState.ts).
- [OCR platform gate](../../../src/LocalRag.Host/Infrastructure/Processing/TesseractPdfOcrService.cs), [LanceDB manifest validation](../../../src/LocalRag.Host/Infrastructure/LanceDb/LanceDbNativeManifest.cs), [native build contract](../../../src/LocalRag.LanceDb.Native/README.md).
- [Provider identity](../../../src/LocalRag.Host/Infrastructure/Sqlite/SqliteVectorStoreIdentityStore.cs), [LanceDB single-writer lock](../../../src/LocalRag.Host/Infrastructure/LanceDb/LanceDbVectorStore.cs), [cross-platform proposal](../../../.swe/04-FEATURE/FEATURE-08-CROSS-PLATFORM-HOST-PACKAGING.md).
