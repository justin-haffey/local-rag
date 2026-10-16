# Local RAG follow-up plan

Date: October 16, 2026. Status: planned; implementation checkboxes are deliberately open.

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

- [ ] **P0 — Cleanup:** execute [01-CLEANUP.md](01-CLEANUP.md) with `gpt-6-luna` / `medium`; preserve the dirty working tree and finish a disposition for every housekeeping item.
- [ ] **P1 — LanceDB:** execute [02-LANCEDB.md](02-LANCEDB.md); rebuild from current source and close the native, provider, installer, and release evidence gaps.
- [ ] **P2 — Catalog and project configuration:** execute [03-CATALOG-AND-CONFIG.md](03-CATALOG-AND-CONFIG.md); deliver metadata, the documented JSON contract, explicit source selection, and VS Code editing.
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

- [ ] Every HOUSEKEEPING item has an implemented or reasoned retained/deferred disposition, with no unexplained loss of active source, evidence, or fixtures.
- [ ] Fresh embedded installation builds from the recorded source snapshot and works without a database service or Docker. Both existing provider choices retain their documented behavior.
- [ ] A user launches Local RAG and opens its manager without first opening VS Code; multiple clients reuse one writer host.
- [ ] The website selects a folder anywhere the host user can read, or accepts a pasted path, including a folder outside the current editor workspace.
- [ ] Website and editor show the same source identities and lifecycle states. Pause survives restart, resume reconciles changes, and remove leaves source files intact.
- [ ] A knowledge base can be named, described, marked local/global, and edited without re-embedding existing content.
- [ ] A developer can hand-author `.localrag.json`, and VS Code can produce the equivalent file without overwriting unrelated edits.
- [ ] An agent given that file can query the exact selected source IDs through MCP without a discovery handshake. Missing/invalid configuration never causes the new config-aware clients to search the entire catalog.
- [ ] REST/MCP search options match, including source IDs, modes, filters, limits and hybrid weighting. Lexical search no longer requires query embedding.
- [ ] Required tests have executed outcomes, artifact hashes and source provenance; unavailable release gates remain open rather than counted as passes.
- [ ] README, DESIGN, ADR-006, FEATURE-10, PLAN-02, installation and contributor instructions reflect the delivered scope; rejected Docker/security work stays rejected.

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
