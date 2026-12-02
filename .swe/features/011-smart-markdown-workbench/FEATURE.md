---
artifact_type: feature
id: FEATURE-011
status: Accepted
owners: [Justin]
schema_version: 4
links:
  - relation: design
    artifact_id: DESIGN-011
    path: .swe/features/011-smart-markdown-workbench/DESIGN.md
---

# Smart Markdown and workspace Workbench

## Outcome and boundaries

Extend LocalRag into a local workspace tool for software engineering, creative work, operations, and other project types. Markdown remains authoritative; indexed documents, named lists, tasks, requirements, relationships, and declared evidence become exact queryable work state. Consolidate existing catalog/search/project/system functions with work overview and management in one accessible tabbed Workbench. Preserve existing retrieval, source lifecycle, and strict project configuration behavior.

The human request authorizes planning and implementation and requires verified functionality plus human review of the updated portal. This work adopts the current SWE V4 Feature procedure at this work boundary, without migrating or superseding legacy feature records. It is owned by this solution; no portfolio allocation is inferred from its directory location.

Out of scope: autonomous execution/scheduling, cloud synchronization, authenticated approval attestations, replacing the vector backend, and external distribution. Local checkbox editing is included; arbitrary Markdown editing remains in the user's editor. Justin's follow-up narrows the new work add-on to embedded LanceDB for now to save the second-provider validation matrix. Existing Weaviate retrieval remains outside this feature; new work availability must clearly identify the LanceDB requirement. All software/creative/operations/custom workspace functionality remains in scope.

## Acceptance criteria

| ID | Observable result | Required check |
| --- | --- | --- |
| AC-001 | Ordinary Markdown yields document metadata, heading ancestry, named lists, nested task items and checkbox state; code/example blocks do not become actionable work. | Parser fixtures covering headings, label paragraphs, duplicate labels, multiline/nested tasks, fences and quotes. |
| AC-002 | YAML title/name, description, IDs, kind, lifecycle, dates, relationships and approval declarations are parsed with explicit diagnostics for invalid/conflicting input. Checked, verified and approved are distinct. | Valid/invalid YAML and metadata precedence tests; raw unknown metadata retained. |
| AC-003 | Configurable filename conventions classify singular documents and plural collections across software, creative, operations and custom kinds without a mandatory SWE folder layout. | Defaults and project override fixtures; documented editable convention table. |
| AC-004 | Repository ingestion respects nested Git ignore rules, negation and tracked-file semantics. Changing ignore rules reconciles exclusions and newly eligible files. | Real temporary Git repository tests for initial/incremental scans, nested source roots and ignored directories. |
| AC-005 | Work records are durable, versioned and attributable to source/path/lines/hash; update/delete/rename/backfill and restart converge. Failed or incomplete indexing cannot masquerade as current complete work. | SQLite/reconciliation integration tests including unchanged pre-upgrade files, zero-chunk documents and parser failures. |
| AC-006 | Work requires explicit project scope; multiple sources and optional explicitly selected global sources are supported. Foreign projects, empty selections, unavailable sources and separate checkouts never silently merge or broaden scope. | Scope isolation and fail-closed tests plus two distinct checkout roots. |
| AC-007 | With LanceDB, standard MCP exposes workspace-neutral work_get_overview, work_list_items and work_get_item; existing rag_* tools remain compatible and standard MCP stays read-only. The unsupported provider does not expose new work tools and work REST reports the LanceDB requirement. | Actual MCP tools/list and calls, bounded pagination/filter/detail contract tests, provider availability and management separation. |
| AC-008 | Overview groups state by kind, source filename and list, reports blockers/review/verification declarations and diagnostics with freshness; queries provide exact filters, stable references and deterministic pagination. | Multi-document/category aggregation and detail tests with no completion/approval inference. |
| AC-009 | One Workbench portal has logical tabs for Overview, Work, Search, Knowledge bases, Project and System, preserving existing launcher/session/manager routes and controls. | Browser navigation and existing manager regression tests; keyboard and narrow viewport review. |
| AC-010 | Overview provides project → list → tasks drilldown with progress, distinct source-bound lists and expandable task hierarchy; Work retains filters/source evidence and meaningful empty/error/stale states; untrusted Markdown is rendered as text. | Browser happy/negative paths, duplicate-name and nested-list fixtures, hostile content fixture and actual screenshots; renewed human review of dashboard correction. |
| AC-011 | A user can toggle a task in the portal through an authenticated CSRF-protected minimal source edit. Concurrent changes, stale identity, paths outside the source and non-task records are rejected; newline/BOM and unrelated bytes are preserved. | Byte-level edits and conflict/auth/path tests plus live toggle and reindex round trip. |
| AC-012 | Required build, tests and relevant browser/runtime checks pass with attributable receipts; an independent reviewer assesses coverage and residual risks. | EVIDENCE.md and independent VALIDATION.md. |
| AC-013 | Justin reviews the running updated portal and records acceptance or corrections; corrections are implemented and reverified. | Direct human review recorded in VALIDATION.md; agent screenshots alone do not satisfy this criterion. |

## Approach and change scope

See DESIGN.md. Keep domain/parser, indexing persistence, query/API, and UI ownership explicit. Add focused fixtures/tests and usage documentation. Use the actual checkout and serialize builds against shared output directories.

## Risk and prerequisites

Major: additive persisted state, new public read contracts, source-file checkbox mutation, and concurrency/lifecycle boundaries. Justin's explicit brief authorizes this scope; independent technical design review precedes implementation, and human UI acceptance remains mandatory. Existing accepted native host, source identity/lifecycle, SQLite and read-only retrieval decisions remain applicable.

The session lacks the SWE native test-runner/solution-validator routes. Justin explicitly authorized separate available test-only and independent review subagents in this conversation. Record actual agent identities and results; do not label them native role executions. This is a run-specific routing exception, not a change to installed skills.

## Checks and reversal

Run parser, scope, persistence, ignore, API/MCP and byte-level mutation checks, existing managed regressions, then actual portal/runtime checks. Use real local runtime dependencies for end-to-end proof; do not replace unavailable integration with a mocked acceptance claim. New tables are additive and derived; rollback code must not delete Markdown. Keep fixtures and receipts under this feature/testing paths. Do not upgrade the user's installed host until the reviewable local build is verified.

## Approval Record

| Field | Value |
| --- | --- |
| Mode | Explicit human implementation brief with independent technical review |
| Author | Root coordinator |
| Approver | Justin for scope; `/root/workbench_reviewer` (solution-architect) for independent technical review |
| Decision | Accepted for implementation, including the user-requested LanceDB-only add-on support amendment; delivery and human portal acceptance remain pending |
| Recorded | 2026-10-25T05:58:46Z |
| Evidence | Provider-scope amendment: FEATURE SHA-256 `FEF47E3FA9D91859431769DECDE368620FAB39E1793585E7AF9403B82F11F277`; DESIGN SHA-256 `06AD9F47F40188B57198DCBDCAFF255DB0BA18C47FAECA57D6597850E3DC9BDD`. Fingerprints rechecked immediately before decision. Earlier review history retained below. |

Review history: initial review (cycle 0), ChangesRequired; repair cycles consumed: 0. Reviewer authored no outcome/design/source/tests and executed no checks. Review scope is technical readiness only; direct human portal acceptance remains pending. Preserve this history through author repair and rereview.

Repair review cycle 1, 2026-10-25T05:52:50Z: Accepted by `/root/workbench_reviewer`. One repair cycle consumed; initial Feature/Design fingerprints were `518DDA393D00D9F5BB088454E3434530087BB33D44B8A391E91A53D5976C4DB5` / `63DEC643A7C9F9161967A515019B0C14A1ABE0FF862DB83E839D2B65E14EAFE2`. The author repaired the design; the reviewer changed only status/decision metadata. No implementation or delivery checks were executed or accepted by this design decision.

User-requested scope amendment, 2026-10-25T05:58:46Z: Accepted by `/root/workbench_reviewer`. Justin requested “Support only lancedb with the addon (for now)” and clarified “If that will save time.” This narrows only provider support and the second-provider work verification matrix. All workspace types, UI consolidation, source-edit safeguards, and human review remain required. The unsupported-provider availability gate still requires verification; existing Weaviate retrieval compatibility remains required. No implementation checks were executed in this amendment review. This is an explicit new human scope decision, not a retry of an unresolved finding; prior repair count remains one. Cycle-1 accepted-input fingerprints were FEATURE `B588AC04044A53E644D3D6C53E550D4F41CCC595E856461AB84E74D471FED34C` and DESIGN `9CDB820729E1C0F67772354A944EF615E0F1C2ADD750ACA53FF409B78B61C33F`.
