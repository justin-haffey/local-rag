# Active-write pause failure and durable recovery correction

The independent embedded-provider test found a real stale-vector bug. A successful provider upsert was followed by Pause before its SQLite file manifest committed. After the file was deleted while paused, Resume reached Ready/Clean but lexical search still returned that deleted file's `orphanmarker`. The new journal and file-mutation ordering correct this window. Final embedded validation passed **46/46, zero skips**; the standard managed suite passed **206 with 34 explicit opt-in skips**. The matching four Weaviate cases remain pending after automatic approval review rejected container startup. This is service integration through actual workers and providers, not installed-package acceptance.

## Preserved initial failure

Native independently reviewed and executed `EmbeddedPauseDrainsCommittedUpsertAndResumeRemovesDeletedUnmanifestedVectors` once before any production correction. The pause cancellation, pending Pausing/drain, retained identity/chunks and FIFO paused-wake assertions passed. The stale-vector assertion failed after Resume; cleanup reported no errors. This was a correctness failure, not a provider availability or test-tool failure.

- [Failed TRX](../../../artifacts/runs/p7-active-pause-20261017/tests/embedded-initial.trx), SHA-256 `63AA994855F234D729AF61F72DD6D5C50EBF65B8CA3500042D70EA1DE3779FA8`.
- [Failed outcome](../../../artifacts/runs/p7-active-pause-20261017/73b557f8f20a4458a3390cdb3930dedb/outcome.json), SHA-256 `561E136511C7E2A201BBCBF464149CB306F9D3FBBD4F9F69603DD3B09D09D65D`.
- [Executed test source](../../../artifacts/runs/p7-active-pause-20261017/initial-source/ActiveWritePauseIntegrationTests.cs.txt), SHA-256 `2C478FDB0AA11D4B0E356F917BB6FC4E95617A80AF009BC9367065EADCE8E4C3`.

The first journal correction then passed 40 targeted checks. Its [source identity](../../../artifacts/runs/p7-active-pause-20261017/journal-source-snapshot.json), executed source copies under `journal-first-fixed-source`, logs and `journal-embedded-fixed.trx` remain retained. Review also identified two analogous pre-existing deletion windows: cancellation after obsolete-vector deletion before replacement-manifest publication, and cancellation after removed-file vector deletion before SQLite file removal. Restoring identical old content could then take the unchanged-file shortcut despite missing vectors. These adjacent windows were identified from source review and covered by new corrected-code regressions; no additional pre-fix failed execution is claimed for them.

## Correction and invariants

The parent approved the [bounded corrective plan](../plan/ACTIVE-WRITE-PAUSE.md), including independent native review. Four production files changed: application contracts, SQLite index state, file indexing and reconciliation coordinator. Provider/native schemas, embedding identity, source identity, exclusions and source-file deletion semantics remain unchanged.

`IVectorWriteIntentStore` is a required capability before provider mutation. An unsupported index-state implementation fails explicitly; production has no silent journal opt-out. Five isolated state doubles across four existing test files now use an explicit in-memory adapter, which is not durability evidence.

SQLite initialization adds component schema **`vector-write-intents` version 1** transactionally. `PendingVectorWrites` has a source foreign key with cascade removal and no file foreign key: a fresh file must journal its attempted IDs before a Files row exists. Unsupported component versions fail rather than being silently adopted. Existing catalog/file/chunk rows are retained.

| Mutation | Durable ordering |
| --- | --- |
| New or changed file | Journal new and obsolete IDs; upsert new vectors; publish the file/chunk manifest; delete obsolete vectors; acknowledge obsolete IDs. Publication atomically retires only IDs present in the new committed manifest. |
| Removed or newly excluded file | Journal its IDs; remove the SQLite file manifest; delete provider rows; acknowledge IDs. Restoring the file after interruption therefore cannot skip reconstruction using an obsolete file row. |
| Recovery | Under the existing source lease/epoch, read pending IDs for that source, subtract its committed chunk IDs, delete only the remaining IDs, then acknowledge the snapshot. A failed/partial delete or acknowledgement retains retryable intent and cannot complete reconciliation successfully. |
| Source removal/reset | Existing tombstone and maintenance fences remain authoritative. Source removal deletes provider rows before source removal cascades journal rows; owned SQLite reset recreates the journal on initialization. No source files are deleted. |

The unchanged-content manifest refresh mutates no provider rows. All file-level provider-write/delete branches were reviewed together. Resume remains hidden until consistent worker completion; ordinary Running incremental reindex retains its existing query visibility. This change does not introduce an atomic cross-store search snapshot or hide every ordinary indexing failure from queries.

## Final embedded evidence

The production/test sources were frozen, formatted by the Luna cleanup agent, built with zero warnings/errors, then reviewed and executed by the independent native agent. [Final source snapshot](../../../artifacts/runs/p7-active-pause-20261017/all-mutations-source-snapshot.json), SHA-256 `810D89186C55166CFDDF935ECEF922C11819695B4D06BB44430B434B4720BF9F`, binds all 11 affected source files and both managed assemblies. The corrected Host assembly SHA-256 is `6526EF1633E920EE8F142B6BB9E6FCA82C2E5EDF8E24AE6BC302E9BB2950FB9E`. The real native DLL remains `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`.

| Executed group | Outcome | Boundary |
| --- | --- | --- |
| Actual-worker embedded races | 4 passed | Pause after successful upsert, followed by deletion or modification; Pause after successful obsolete deletion, followed by original-content revert; Pause after successful removed-file deletion, followed by identical-file restoration. |
| SQLite/coordinator intent contracts | 14 passed | Reopened before/partial/after-upsert states; committed manifest; partial cleanup; delete-before-ack; acknowledged-empty state; manifest rollback; additive migration/version refusal; source/remove/reset scoping; unsupported-store refusal; replacement/removal delete and acknowledgement failures staying Degraded until recovery. |
| Existing affected regressions | 28 passed | Profile transition, Word/PDF indexing and reconciliation recovery with explicit state-double intent behavior. |

The [46-test TRX](../../../artifacts/runs/p7-active-pause-20261017/tests/all-mutations-embedded.trx), [invocation](../../../artifacts/runs/p7-active-pause-20261017/all-mutations-embedded-invocation.json), [completion](../../../artifacts/runs/p7-active-pause-20261017/all-mutations-embedded-completion.json) and [build log](../../../artifacts/runs/p7-active-pause-20261017/all-mutations-build.log) are retained. The four final race outcomes are `7cc8036e0aab46c28c78471b8f0eadae`, `85470823b66d4ef0bf0a50d988aef8f4`, `f675253eb23e49d69c405bd9d802e8c7` and `976583ac6ca1400287feb15f891afc7a` under the same run root; all report passed and empty cleanup failures.

The separate [standard managed suite](../../../artifacts/runs/p7-active-pause-20261017/tests/standard-managed.trx) passed 206 tests, failed none and explicitly skipped 34 opt-in tests (240 total); its [invocation](../../../artifacts/runs/p7-active-pause-20261017/standard-managed-invocation.json) and [completion](../../../artifacts/runs/p7-active-pause-20261017/standard-managed-completion.json) are retained. This normal suite does not substitute for the required real-provider runs and does not repeat the quantitative experiments.

Each race starts the actual IndexWorker and ReconciliationDispatcher with production services, real SQLite, ONNX and LanceDB. A decorator first completes the real provider mutation using the original cancellation token, then holds its completion so Pause must remain Pausing until release. Every nonempty decorated upsert/delete verifies SQLite intents before the provider call. A single actual worker and FIFO probe establish that an injected paused wake produces no further mutations. An unchanged committed sentinel retains its chunk ID and indexing timestamp. All barriers have bounded waits and unconditional release in cleanup.

This proves the successful-provider-commit continuation window. It does not interrupt execution inside the native kernel, simulate a process power loss, prove every default multi-worker interleaving, or execute HTTP/installed desktop flows. The reopened crash-state contracts model persisted states directly; they are not process-kill tests.

Weaviate execution remains pending. A runtime-only Docker recovery restored the engine pipe, but automatic approval review rejected the combined exact retained-container inspection/start/readiness action before execution: **“blocked by policy”**, with no additional reason. No test container was started and no alternate startup retry or bypass was used. The [review rejection](../../../artifacts/runs/p7-active-pause-20261017/weaviate-container-review-rejection.json) and preceding runtime/inspection records are retained. The four new Weaviate wrappers are unexecuted, not passing or failed provider tests. The broad both-provider lifecycle-fault checkbox remains open; earlier successful provider campaigns cannot close these new cases.

## Upgrade, rollback and recovery limits

Candidate 4 is immutable and retains the demonstrated runtime bug; its prior packaging/install evidence is not a release claim for this correction. A newly built package and final regression are required. The additive table does not change the native/provider identity, but older host binaries ignore the new journal and can recreate unsafe unjournaled windows. App rollback must not be described as preserving the new guarantee merely because an older host opens the database. Preserve the journal and use a quiesced, consistently matched SQLite/vector backup for any separately approved data rollback; do not delete the table or combine unrelated store snapshots to force compatibility.

The journal protects newly recorded operations. It cannot discover historical orphan vectors from older hosts. [Troubleshooting](../../../scripts/README.md#stale-results-after-an-interrupted-indexing-write) directs an affected operator to preserve metadata, remove/re-register the folder, wait for Ready and update explicit project memberships for the new source ID. Original source files remain intact. Ordinary reindex is not an automatic repair guarantee, and no blanket reset or historical-vector migration is performed.

The [remaining coverage audit](P3-LIFECYCLE-GAP-AUDIT.md) keeps unperformed path/UI and installed-client subcases explicit. No benchmark or performance claim follows from this correctness campaign.
