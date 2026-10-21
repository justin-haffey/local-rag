# P1 — Complete embedded LanceDB

Keep the Windows host and in-process Rust/C ABI implementation. The current-status assessment exercised an existing DLL successfully; it did not prove a fresh build matches current Rust source or close the release gates. Reuse implemented work and fix demonstrated gaps. References: [FEATURE-10](../../../.swe/04-FEATURE/FEATURE-10-EMBEDDED-LANCEDB-VECTOR-STORE.md) and [ADR-006](../../../.swe/02-ADR/ADR-006-pluggable-vector-store-with-embedded-lancedb.md).

## Establish reproducible evidence

- [x] Inventory FEATURE-10 business rules and every POS/NEG/EDGE scenario against current code and executed evidence; distinguish implemented, verified, missing and blocked. See [P1 release evidence](../evidence/P1-NATIVE-RELEASE.md).
- [x] Confirm the pinned native toolchain/dependency requirements from the current manifest, lockfile and scripts. The native README currently specifies Rust 1.91.0, LanceDB 0.31.0, Arrow 58.0.0 and `x86_64-pc-windows-msvc`; validate actual availability rather than repeating the stale July toolchain absence claim. Installed/verified in isolated run tools; versions in `environment.json`.
- [x] Restore dependencies and build from a captured current source snapshot, including untracked native code. Use a fresh output/target directory to avoid accepting a stale DLL. Build with the locked dependency graph through `Build-LanceDbNative.ps1`.
- [x] Produce a native manifest, real PE/export validation, dependency/license inventory and hashes tied to that build. Record tool versions and dirty-state snapshot identity. Reproducible provenance is mandatory; byte-identical builds require separate evidence before being claimed.
- [x] Replace the native integration test's silent early return: explicit unavailable/skipped in the managed-only lane, required failure for a missing manifest in the native release lane. Both paths executed; TRX records linked in P1 evidence.
- [x] Execute the native integration test against the newly staged manifest/DLL. Preserve the older manifest and package until their retention disposition is complete.

## Close functional and failure gaps

- [x] Run real create/upsert/replace/delete/source-delete and restart persistence tests; verify stable chunk IDs, metadata and idempotence.
- [x] Exercise lexical, vector and hybrid retrieval with source/language/path filters, empty matches, limits and deterministic ties; verify hybrid alpha behavior rather than assuming raw scores match Weaviate.
- [x] Test FTS/vector unindexed-tail completeness before and after optimization, bounded maintenance and recovery after interruptions.
- [x] Verify provider fingerprint mismatch, exclusive-open contention, malformed payloads, missing/corrupt/wrong-RID DLL and ABI mismatch without state mutation.
- [x] Exercise cancellation/disposal/concurrent shutdown, bounded batches and native handle/buffer ownership; isolate corruption/crash tests in disposable processes.
- [x] Exercise owned reset, wrong ownership, unrelated-table sentinels, partial reset markers and confirmed recovery with existing maintenance fencing.
- [x] Run a shared judged corpus against real LanceDB and real local Weaviate. Preserve contract/filter invariants and apply the documented relevance/performance thresholds; establish any missing threshold before evaluating results.
- [x] Run real ONNX indexing/search, watcher create/edit/rename/delete convergence and restart/recovery on disposable data. Fix actual failures without expanding into a provider redesign.
- [x] Measure the existing Phase 2 performance targets: search p50/p95, ingestion, memory, maintenance and package size. Record corpus, hardware and methodology; a smoke test does not establish throughput.

## Package and install the supported Windows product

- [x] Run managed tests, Rust tests/fmt/clippy, extension tests/lint, native package validation, supply-chain script and ABI/unsafe review with explicit outcomes.
- [x] Recheck the supply-chain script's target-specific advisory exceptions against the actual Windows dependency graph; do not add broad audit suppressions to get a green build. Patched six compatible transitive versions; all-version quick-xml graph guard plus RustSec audit passed, with two visible unmaintained dependency warnings.
- [x] Build a complete installer/VSIX pair from the same source snapshot and native manifest. Validate package content, licenses, native assets and model provisioning using the existing scripts.
- [ ] Test fresh LanceDB install/launch/index/search without Weaviate or Docker running; no runtime native download or Node/Python database sidecar.
- [x] Test the external Weaviate choice, schema-v1 upgrade, schema-v2 repair, silent provider selection, uninstall/data retention and refusal of unsafe provider changes or unsupported downgrade.
- [x] Verify application-coordinated/quiesced rollback capture preserves SQLite state and matching vector/ownership data. Do not substitute copying an active SQLite main file for a coherent checkpoint.
- [x] Keep host defaults and legacy installs compatible with Weaviate. Recommend LanceDB for fresh installs only after its required gates pass; never silently convert an existing index.

## Evidence and completion

- [x] Store isolated runtime output under `artifacts/runs/<run-id>/`; keep a durable release-evidence summary with scenario IDs, actual commands, results, artifact paths/hashes and blockers. Run: `artifacts/runs/p1-20261016-native/`; [durable summary](../evidence/P1-NATIVE-RELEASE.md).
- [x] Map all FEATURE-10 POS-10-001 through POS-10-005, NEG-10-001 through NEG-10-005, and EDGE-10-001 through EDGE-10-005 to executed outcomes. Include the specification's nonfunctional/package gates.
- [x] Update FEATURE-10, ADR-006, PLAN-02, DESIGN and installation/troubleshooting instructions from evidence. Preserve the historical July record as history, with a current status section correcting obsolete scaffold claims. Current overlays retain normal-profile/standalone launch, engineering-target variance and entitlement gates; candidate3 implementation/evidence acceptance is recorded in the [Oct 17 human acceptance record](HUMAN-ACCEPTANCE-2026-10-17.md), without release authorization.
- [ ] Complete the existing release evidence review before marking FEATURE-10 complete. A missing required tool, live provider, clean install check or failed scenario remains an explicit release blocker.

No Linux/native port, Windows container, Docker host prototype, automatic Weaviate-to-LanceDB migration or multiple active vector providers is part of this work.
