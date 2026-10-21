# P0 — Finish bounded housekeeping

Execution assignment: **`gpt-6-luna`, reasoning effort `medium`**. This model assignment applies to cleanup execution, not to rewriting native/database architecture. Source checklist: [HOUSEKEEPING.md](../analysis/HOUSEKEEPING.md).

Execution journal: [P0-JOURNAL.md](P0-JOURNAL.md). Completed checkboxes represent static/configuration/documentation/retention work only. Native test behavior and human usability review remain open under their owners.

## Efficient execution contract

- [x] Start with one inventory of Git changes, registrations, broken references and artifact retention needs. Use graph tools for code discovery; use text search for configuration/documentation references.
- [x] Capture a recoverable snapshot of tracked changes and nonignored untracked implementation files, plus explicitly retained ignored evidence. Record hashes and restore location; a new branch alone is insufficient.
- [x] Make small coherent batches: configuration/docs, ignore/retention rules, then proven redundant material. Keep existing component directories.
- [x] Give an ambiguous cleanup candidate a short investigation budget (approximately 20 minutes). If ownership or unique behavior remains uncertain, retain it and record the reason, owner and next review trigger. This counts as a disposition, not as deletion completed.
- [x] Keep a journal under this plan directory during execution listing item, action, preserved location, checks and remaining blocker. Do not create a broad reorganization project.

## Batch A — Configuration and factual documentation

- [x] Review the existing database role and repair `.codex/config.toml`'s absent `agents/database/azure-db-developer.toml` target to the intended registered definition, preserving its external key where compatible.
- [x] Resolve every current `config_file` target and verify its advertised role; do not hard-code the earlier count of twelve if inventory changed.
- [x] Repair `.codex/AGENTS.md` and new-agent authoring references to the canonical role directories selected by config.
- [x] Compare `.codex/agents/swe/` definitions against canonical roles; preserve unique instructions and companion references before retiring duplicates. Preserve current user model edits.
- [x] Review `context-engineer.toml-old` and both `SKILL.md.archive` files; retain unique material or retire with a recoverable record.
- [x] Correct nonexistent `analyze` and template entries in `.codex/skills/README.md`; clearly identify installed-plugin dependencies rather than copying them into the repo.
- [x] Correct FEATURE-06 status and obsolete FEATURE-10/ADR-006 scaffold statements using the current-status evidence. Separate implemented code from executed verification and release readiness.
- [x] Remove unsupported README capability claims; retain FEATURE-04 and FEATURE-08 rejection decisions. Reference this plan for the revised metadata/configuration scope.
- [x] Add a compact contributor map for host, Rust native library, extension, installer, Weaviate, tests, scripts, plugins, governance and reports, including checks outside the .NET solution.

## Batch B — Generated output, evidence and package identity

- [x] Add a scoped ignore rule for `/src/LocalRag.LanceDb.Native/target/`; verify `Cargo.lock`, manifests, header, native source and README remain visible to Git.
- [x] Identify writers and retention requirements for `.tmp-feature10-e2e/`; keep SQLite/WAL/SHM, ownership, native tables and logs together. Retain in place with a documented narrow ignore when moving has no benefit.
- [x] Route new disposable runs to `artifacts/runs/<run-id>/` with a manifest recording provider/configuration, source snapshot, commands, outcomes and retention.
- [x] Prefer a documented narrow Git exception for the two tracked Feature-01 evaluation JSON files, avoiding a path migration unless it has a demonstrated benefit. Check the entire ignore chain so new durable evidence is addable without force-add.
- [x] Preserve all three differently hashed `local-rag-0.1.0.vsix` packages. Establish `artifacts/releases/<version>/<build-id>/` for future candidates and a manifest linking installer, VSIX, native assets, hashes and tests to the same source snapshot.
- [x] Document a dry-run-only cache cleanup inventory that excludes retained evidence/releases, local configuration and linked external paths. Do not use blanket `git clean -fdx`.
- [x] Before an approved move/removal, check exact resolved paths stay inside the intended directory, writer state, collisions and references; record hashes and rollback location. Use native PowerShell file operations end-to-end. No move or removal was performed.

## Batch C — Targeted code/fixture dispositions

- [x] Recheck `WeaviateHealthCheck` references and dynamic registration after provider stabilization. Remove it only if redundant; otherwise record its compatibility reason. Validate readiness for both providers if changed.
- [x] Retain both used PDF fixtures pending a provenance decision. Replace with attributable synthetic fixtures only if needed, preserving scanned and native-text scenarios; update copy/runtime paths together if moved.
- [x] Retain the structural evaluation corpus as test data and preserve its compile exclusions and judgment references.
- [x] Assign the silent native-test early-return fix to P1; link its executed result back to the cleanup journal rather than duplicating ownership. P1 executed both explicit managed-lane skips and required native-lane failures for an absent manifest; see [P0-JOURNAL.md](P0-JOURNAL.md#native-test-handoff-verification).
- [x] Record broad namespace/folder reshuffling as deferred because no concrete build or ownership benefit was established.

## Completion checks

- [x] Registration and changed documentation links resolve; canonical role instructions retain intended behavior.
- [x] Ignore checks prove caches are ignored and reproducible native source/dependencies remain eligible for version control.
- [x] Changed code/fixture boundaries pass their targeted build/tests; configuration-only edits do not trigger unnecessary native or full release runs. No code/fixture files changed in P0.
- [x] Packaging changes receive the relevant package/installer script checks; failures or missing prerequisites are recorded explicitly. No packaging code changed in P0.
- [x] A contributor can locate the current candidate and evidence, fixture location, and native build instructions. An agent can resolve the database role and distinguish `target/` from `Cargo.lock` using the same docs. Independent coordinator walkthrough completed; no human trial is claimed.
- [x] Every original housekeeping item maps to this journal, including retained/deferred candidates. No retained item is mislabeled as removed, and no unreviewed active file disappears.
