---
artifact_type: design
id: DESIGN-011
status: Accepted
owners: [Justin]
schema_version: 4
links:
  - relation: feature
    artifact_id: FEATURE-011
    path: .swe/features/011-smart-markdown-workbench/FEATURE.md
  - relation: architecture
    artifact_id: legacy-solution-design
    path: .swe/01-DESIGN/DESIGN.md
---

# Workspace work model and Workbench integration

This focused design is separate because persistence, source mutation, and protocol boundaries need independent review. Reuse the Windows ASP.NET Core host, SQLite, one writer and existing source lifecycle. Do not add a service, graph database or execution engine.

User scope amendment: support the new work add-on only with embedded LanceDB for this delivery to avoid a second-provider integration matrix. Existing Weaviate retrieval code remains compatible. Work projection/backfill, WorkService reads/writes and work MCP exposure require LanceDB; unsupported-provider work REST requests return a clear unavailable message and the portal explains that requirement. This is an explicit product support boundary, not a claim that Weaviate work behavior was verified. No workspace-type functionality is removed.

## Parsing and identity

Use a Markdown syntax tree (Markdig) for headings/list structure/task markers and a bounded YAML representation parser (YamlDotNet) for front matter. Retain unknown YAML as data; never instantiate arbitrary tagged types. Bound metadata depth/size, reject duplicate keys and aliases where unsafe, emit diagnostic records for malformed input. Fenced/indented code and blockquotes do not contribute actionable tasks. The immediately preceding plain paragraph ending in a colon labels its following list; otherwise use nearest heading ancestry. Nested lists retain parents and separate repeated names by location. A document with no tasks can still represent a feature, brief, requirement, decision or other recognized kind.

Defaults cover EPIC/FEATURE/PLAN/TASKS/TODO/REQUIREMENTS/ACCEPTANCE/DECISIONS/ADR/RISKS/BLOCKERS/TEST-PLAN/VERIFICATION plus BRIEF/DELIVERABLE/CAMPAIGN/RUNBOOK/CHECKLIST and generic documents. Singular files describe one entity; collection files contain identified headings/items. Explicit front matter kind/title override filename/H1 defaults. Project-level `.localrag-work.json` is an optional, bounded, separately validated conventions file (schemaVersion 1, workspaceType, filenameKinds). It never changes source selection or the existing strict `.localrag.json` schema. Invalid configuration yields visible diagnostics and does not silently apply a different convention set. Exact source/heading/list location is retained for every item.

Document ID is source identity plus explicit document ID when available, otherwise path; item ID adds explicit item ID (optional trailing HTML comment `<!-- work:id=TASK-001 -->`) or structural location/text identity. Duplicate explicit IDs are diagnostics and cannot be mutated ambiguously. Generated IDs are source-bound observations, not guaranteed stable across arbitrary edits/renames. Raw source hash and marker offset guard all mutations. Relationships (parent, depends_on, evidence) remain explicit references, resolved within project scope; unresolved links remain visible, never guessed. Checkbox checked state, lifecycle, verification declaration and approval declaration remain separate fields.

## Ingestion and persistence

Capture Markdown raw bytes once, strictly decode supported UTF-8 while retaining BOM/newline information, and parse that snapshot before retrieval chunking. Produce raw SHA-256, exact marker byte offsets (including BOM and non-ASCII prefix bytes), raw source context, and normalized retrieval text from those same bytes. The normalized retrieval ContentHash remains a separate value. Before manifest publication, reread/hash the source and reject changed input rather than publishing mixed byte generations. Unsupported encoding yields diagnostics and is never editable.

Work data is a derived durable projection, versioned independently from embeddings. Store canonical parsed document/list/item metadata and source spans in additive SQLite tables with source/file foreign keys and transactionally replace a file's work projection with its committed file manifest. Avoid transient work counts from partially published documents. A per-file parser version marker forces backfill of existing unchanged Markdown without unnecessary reembedding; malformed metadata publishes diagnostics rather than stale prior work facts. Completed backfill is represented by the current parser version on every eligible Markdown file plus a clean completed source reconciliation generation. Confirmed reset must recreate the new tables through the same index-store initialization path; no once-only process flag may skip initialization of the replacement database. Deletion must enumerate indexed files, including files with no chunks.

Work queries omit records from paused/removing/resuming, queued/running/degraded/failed, or profile-transition sources. Only query-visible active sources with clean reconciliation watermarks and complete current-version work records contribute counts. Responses identify every excluded source/reason and set complete=false, including initial indexing/backfill; the UI must label partial totals accordingly. A read spanning a source-generation change retries or returns incomplete, never certified complete. Work refresh uses the existing reconciliation pipeline and therefore depends on its configured vector/embedding services; this delivery does not promise independent ingestion during retrieval-provider outages.

Use one Git eligibility snapshot per reconciliation, backed by Git's tracked and nonignored untracked file listing for repository sources (including roots inside a repository). Preserve current hard exclusions and path/reparse checks. Fail the scan visibly if ignore discovery fails; do not interpret it as deletion. Nonrepository sources retain existing file rules. Watcher ignore changes request reconciliation; scanning removes newly ignored work/chunks and discovers newly included files. No shell interpolation of paths.

## Project scope and queries

A project is the explicitly selected canonical existing root. It may own multiple local source registrations. Default work selection includes only sources whose owning project matches that root. Optional explicit source IDs can add global reference sources; reject foreign local sources and unknown IDs; explicit empty means empty, never all. Each checkout root is distinct. If a chosen `.localrag.json` supplies membership, validate it through the existing service and never broaden invalid/empty membership. Work configuration affects classification only.

Apply filename conventions and workspace type at query time to canonical parsed metadata, using one bounded `.localrag-work.json` snapshot/fingerprint per request. No project-dependent classification is stored in source work rows. Configuration edits outside watched sources therefore take effect on the next request; catalog ownership changes use fresh source selection; shared global sources can have different classifications in different projects. Explicit front-matter kind remains authoritative. Invalid project work configuration returns a validation error/diagnostic and no classified work; it never falls back silently. File/line/byte identities remain independent of convention changes.

Use one WorkService for browser REST and MCP. Add `work_get_overview`, `work_list_items`, `work_get_item` to normal `/mcp`; keep management tool separation unchanged. Avoid the proposed ambiguous query_work name. Overview contains totals/groupings, bounded attention lists, source freshness and diagnostics. List uses exact kind/state/list/path/text filters, stable ordering, bounded page size and offset/continuation. Detail supplies document/list/parent relationships and exact source context. Enumerations and counts must identify excluded/incomplete sources. Do not infer verified/approved status from checked tasks.

## Source edits

Add a browser-only checkbox endpoint under `/api/v1/work` explicitly requiring ManagerEndpoints.CookieScheme authentication; bearer-only normal/management requests are rejected. Independently enforce SameOrigin and ValidateRequestAsync antiforgery in the endpoint so the default middleware's bearer exemption cannot bypass the browser write boundary. Standard MCP remains read-only. Request includes project, item ID, expected raw file SHA-256 and target checked state. Resolve stored source/path only, verify containment and all path components against reparse traversal, require an active eligible source, acquire source operation/maintenance protection and per-file serialization, reopen the actual file with exclusive sharing, compare expected bytes/hash and exact task marker, and change only its single marker byte for UTF-8. Reject unsupported encodings, duplicate/ambiguous identities, metadata errors affecting identity and stale sources. Preserve BOM/newline/unrelated bytes. Release the file before requesting reconciliation. Return pending refresh explicitly; never claim the index already reflects the edit. No document authoring or arbitrary path API.

## Portal

Keep `/manage` and existing ticket/session routes compatible; add `/workbench` (and root landing if free) to the same portal. Use accessible real tabs with hash deep links and keyboard navigation. Tabs: Overview, Work, Search, Knowledge bases, Project, System. Move session and maintenance into logical settings/system panels while preserving controls and confirmation requirements. Work and overview share an explicit project selector; global references are opt-in. Existing search retains selected/project/all choices and shows scope clearly. Work items expose source, list, hierarchy, state, diagnostics and contextual detail; task checkboxes use the guarded endpoint. Show loading/empty/unavailable/stale/conflict states without losing user input. Render all repository content with text nodes, not injected HTML. Keep UI responsive and sufficiently polished for human review.

## Verification and review

Human acceptance and naming amendment, 2026-10-25: Justin said “Looks great” about the reviewed portal and requested the product name LocalGhost. Record that direct UI approval without inferring unobserved keyboard/responsive/error checks. Update visible portal, VS Code, installer/launcher and human diagnostic branding plus assembly product metadata. Preserve technical names and state compatibility: LocalRag.Host assembly/namespaces, data paths, configuration filenames/keys, environment variables, VS Code IDs/commands, MCP names, installer AppId and authentication/data-protection identities. The installer creates LocalGhost Workbench shortcuts and removes only the known prior product shortcut on a future upgrade. No installed product or distribution change is part of this source rebrand; no renewed approval is required solely for the requested display-name change.

Expired-session correction, 2026-10-25: Justin's screenshot shows a 401 message inside the picker with no direct sign-in recovery. Keep authenticated filesystem access; show an inline token sign-in form only for 401, refresh identity-bound antiforgery tokens before/after session creation, retry the current folder and preserve the page's input state without reload. Guard picker close/reopen against late login responses; do not redirect the underlying tab while the picker is open. Never persist credentials. As explicitly requested, blank browse fields default to `C:\Users\justin\Source\Organizations\Ghostworx\`; explicit paths and the Drives action retain precedence. Verify controller error classification/default precedence, real HTTP login/CSRF/folder flow, and request renewed rendered review.

Further human-review corrections, 2026-10-25: add Browse folders controls alongside all filesystem-directory fields while preserving direct typing/paste. Reuse the authenticated existing `/api/v1/folders` browser dialog with drives/children/parent navigation and typed network paths. A target-aware controller isolates each field, cancels obsolete navigation responses and clears selectable state when a typed path has not been opened. Selection dispatches input/change so the workspace selection invalidates normally; cancel preserves the target. This is an in-app folder dialog, not a new native OS window or upload mechanism. Replace the header W with a simple decorative inline ghost SVG, keeping the brand link's accessible name. These are presentation corrections without backend/auth changes.

Human-review correction, 2026-10-25: Justin likes the existing portal but requested a dashboard and project → list → tasks drilldown. Overview gains catalog-derived project cards (selection remains explicit), then scoped task-list cards with checkbox progress, source provenance and expandable task hierarchy. Work retains the existing filtered explorer. Reuse existing scope/read/detail/check contracts; no backend or authentication changes. List identity includes source/document/list ID so duplicate names never merge. Load indexed work items in bounded batches (100 per page, maximum 2,000 items), retaining every checkbox kind including acceptance criteria and disclose limits/partial sources. Compare source generations and document hashes across pages; reject inconsistent accumulation instead of presenting it as a coherent snapshot. Cancel obsolete UI results on scope/session changes. Project cards do not query other projects or include global sources automatically. Preserve expanded lists on refresh, safe text rendering and keyboard-native details controls. Verify grouping, bounded hierarchy and stale-response behavior, then request renewed human review. Earlier acceptance remains historical; this correction is not yet delivery acceptance.

Acceptance criteria and checks are canonical in FEATURE.md. Include software/creative/operations fixtures; real Git nested-ignore tests; SQLite restart/backfill/deletion; source pause/remove and edit conflict tests; actual MCP route discovery/calls; existing catalog/search/session regressions; browser screenshots and interactive task toggle with observed file bytes and refreshed state. Existing runtime providers remain unchanged but actual end-to-end ingestion must be shown using a real configured provider. Review new deps against published package metadata; pin versions. Independent testing does not repair files; independent reviewer judges evidence; Justin reviews the running portal.

## Approval Record

| Field | Value |
| --- | --- |
| Mode | Explicit user run authorization plus independent technical review |
| Author | Root coordinator |
| Approver | `/root/workbench_reviewer` (solution-architect), independent of author/implementation; Justin owns scope and final human review |
| Decision | Accepted for implementation, including the user-requested LanceDB-only add-on support amendment; delivery and human portal acceptance remain pending |
| Recorded | 2026-10-25T05:58:46Z |
| Evidence | Provider-scope amendment: DESIGN SHA-256 `06AD9F47F40188B57198DCBDCAFF255DB0BA18C47FAECA57D6597850E3DC9BDD`; FEATURE SHA-256 `FEF47E3FA9D91859431769DECDE368620FAB39E1793585E7AF9403B82F11F277`. Fingerprints rechecked immediately before decision. Earlier review history retained below. |

Review history: initial review (cycle 0), ChangesRequired; repair cycles consumed: 0. No tests/build/browser checks executed. Reviewer edits are limited to status and this approval/review record.

### Initial technical review findings

| ID | Required clarification before code | Current-state evidence and acceptance implication |
| --- | --- | --- |
| D1 | Define the authority and invalidation strategy for project-specific classification. Either apply conventions to canonical parsed records at query time, or persist a projection keyed by project and convention fingerprint with explicit invalidation. State what happens when `.localrag-work.json` changes outside a registered source, when source ownership changes, and when one global source is selected by projects with different conventions. Invalid configuration must have a precise observable unavailable/diagnostic outcome. | Current metadata edits deliberately avoid indexing, `.localrag.json` is strict, and a global source has no owning project. One source-level parsed/classified record cannot represent multiple project convention sets. Required for AC-003/005/006. |
| D2 | Define a single raw-byte snapshot for Markdown indexing that produces raw SHA-256, decoded/normalized text and a verified mapping back to the original UTF-8 task marker byte (or reparsing of the locked raw bytes before mutation). Preserve the normalized content hash separately. Specify rejection if the input changes between raw capture and manifest publication. | `ContentExtractionService.ExtractAsync` normalizes CRLF/CR to LF; `PlainTextContentExtractor` reads text and strips encoding preamble. Existing hashes and parser character offsets cannot be used directly as raw file hashes/byte offsets, especially with BOM, CRLF or non-ASCII prefixes. Required for AC-005/011. |
| D3 | Select the source-generation visibility rule for work queries. State whether incomplete/queued/running/degraded scans return no live work or a labeled incomplete snapshot, and prevent totals from being presented as a complete current project. Include a durable work parser/config version watermark after backfill and confirmed-reset schema initialization. Explicitly disclose that this delivery's work refresh depends on the existing vector/embedding indexing pipeline. | `ProcessCoreAsync` mutates/publishes files one at a time, requires vector readiness before enumeration, and current source gates do not by themselves establish one completed work generation. Required for AC-005/008/010. |
| D4 | Make the browser-only write endpoint's authentication scheme and antiforgery enforcement explicit. Require the browser cookie scheme and reject ordinary/management bearer-only requests, or revise the advertised write contract deliberately. Do not rely solely on the default authenticated `/api/v1` group. | `UseManagerSecurity` intentionally bypasses CSRF for bearer identities. Default API authorization therefore does not implement the stated browser-only mutation boundary. Required for AC-007/011. |

The architecture otherwise fits the accepted single-process host, additive derived SQLite state, existing lifecycle/reconciliation, and read-only MCP boundary. `.docs/patterns/agentic/` is absent in this checkout; no new orchestration/memory pattern or speculative execution engine is needed for these deterministic tools. This missing optional library does not block the proposed integration.

### Repair review cycle 1

Accepted on 2026-10-25T05:52:50Z by `/root/workbench_reviewer`; one repair cycle consumed. Initial cycle-0 reviewed fingerprints remain DESIGN `63DEC643A7C9F9161967A515019B0C14A1ABE0FF862DB83E839D2B65E14EAFE2` and FEATURE `518DDA393D00D9F5BB088454E3434530087BB33D44B8A391E91A53D5976C4DB5`.

- D1 resolved: canonical source records plus per-request project convention snapshot/fingerprint, fresh ownership selection, and explicit invalid-configuration failure.
- D2 resolved: one strict UTF-8 raw snapshot, separate raw and normalized hashes, exact byte mapping and source-change rejection before publication.
- D3 resolved: live work restricted to clean, query-visible, current-parser sources; excluded-source completeness reporting, generation-race handling, reset initialization and provider dependency are explicit.
- D4 resolved: cookie scheme and independent same-origin/antiforgery checks are explicit, preserving read-only MCP and rejecting bearer-only mutation.

The author owns implementation and tests. This decision approves the technical approach only; it does not establish that these invariants are implemented or verified. No tests/build/browser checks were executed in either review cycle.

### User-requested provider scope amendment

Accepted on 2026-10-25T05:58:46Z by `/root/workbench_reviewer`. Justin's explicit LanceDB-only request narrows add-on support, not workspace behavior. The design now consistently gates work projection/backfill, WorkService reads/writes and MCP exposure to LanceDB; unsupported-provider REST/UI communicates unavailability while legacy retrieval remains compatible. Required verification includes the unsupported-provider gate but not a second-provider functional work matrix. All original workspace and human-review criteria remain required.

This amendment adds no repair cycle to the resolved D1-D4 decision; the cumulative repair count remains one. Cycle-1 accepted-input fingerprints were DESIGN `9CDB820729E1C0F67772354A944EF615E0F1C2ADD750ACA53FF409B78B61C33F` and FEATURE `B588AC04044A53E644D3D6C53E550D4F41CCC595E856461AB84E74D471FED34C`. Review was limited to this provider decision; evolving source was not reviewed for delivery acceptance and no checks were executed.
