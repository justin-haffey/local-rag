# Independent review of active-write recovery

The new deterministic embedded test reproduced a real defect in the sealed Candidate4 host: Pause after a successful vector upsert but before SQLite publication left an unmanifested vector searchable after the file was deleted and indexing resumed. The initial failing run remains unchanged. The repaired source passed independent review, **46 focused tests with zero skips**, and the full standard managed suite (**206 passed, zero failed, 34 explicit opt-in skips**). The four matching new Weaviate cases remain pending.

## Reviewed behavior

The review covered every file-level provider/manifest mutation call site in [FileIndexingService](../../../src/LocalRag.Host/Infrastructure/Indexing/FileIndexingService.cs) and [IndexCoordinator](../../../src/LocalRag.Host/Infrastructure/Indexing/IndexCoordinator.cs), plus the new [contract](../../../src/LocalRag.Host/Application/Contracts.cs) and [SQLite journal](../../../src/LocalRag.Host/Infrastructure/Sqlite/SqliteIndexStateStore.cs). Graph discovery was followed by bounded direct inspection because the graph did not resolve interface-call links for these sites.

| Mutation | Durable sequence and recovery |
| --- | --- |
| New or changed file | Stage attempted new and obsolete IDs before upsert; publish the new file/chunk manifest atomically with retirement of published IDs; delete obsolete vectors; acknowledge their remaining intents. |
| Removed or newly ineligible file | Stage its committed IDs; remove its SQLite file/chunk manifest; delete its vectors; acknowledge the intents. Restoring identical bytes therefore requires indexing again. |
| Recovery before a scan | Under the existing source operation/epoch fence, preserve IDs still in the committed source manifest; delete only unmanifested pending IDs; acknowledge only after successful deletion. |
| Same-content metadata refresh | Update the existing manifest without a provider mutation. Reconciliation has already recovered prior pending intents before this shortcut is reached. |

The review identified and closed two adjacent delete-before-manifest windows: a changed file reverting to its old content, and a removed file being restored with identical content before Resume. Both now have deterministic real-provider regressions. Cancellation, partial provider cleanup and lost acknowledgement retain retryable intents rather than reporting Ready.

The schema is additive and component-versioned. Journal rows reference the source with cascade deletion and deliberately have no Files foreign key, allowing the first durable intent before any file manifest exists. File/chunk publication and retirement of only the published IDs share one SQLite transaction. Unsupported state stores fail before provider mutation. Future component versions fail closed. Source-wide tombstone removal and maintenance/reset remain under their existing fences; no new reset mechanism or provider/profile identity was introduced.

## Evidence and boundaries

- Original failure: [embedded-initial.trx](../../../artifacts/runs/p7-active-pause-20261017/tests/embedded-initial.trx), SHA-256 `63AA994855F234D729AF61F72DD6D5C50EBF65B8CA3500042D70EA1DE3779FA8`. The source files, provider events, query results and empty cleanup-failure list are retained in its fixture outcome.
- First journal correction: 40/40 focused tests passed; its source archive, invocation and TRX were preserved before the ordering corrections.
- Final correction: [all-mutations-embedded.trx](../../../artifacts/runs/p7-active-pause-20261017/tests/all-mutations-embedded.trx), SHA-256 `BD42E880B17ADD8417FBC62294897DBCA018293A23F595E67F5A54A03E3E6B10`: four actual LanceDB/ONNX races, fourteen persisted journal contracts and 28 affected existing regressions, **46/46 passed with zero skips**.
- Full normal suite: [standard-managed.trx](../../../artifacts/runs/p7-active-pause-20261017/tests/standard-managed.trx), SHA-256 `D6C5255ECACF4F4F2041B95FCB9B447FBE29272EAC7378B6BB8491449440540C`: **206 passed, zero failed, 34 opt-in skips, 240 total**. Skipped experiments/browser/external/native lanes are explicitly separate from the required focused pass.
- Final source/build identity: [all-mutations-source-snapshot.json](../../../artifacts/runs/p7-active-pause-20261017/all-mutations-source-snapshot.json), SHA-256 `810D89186C55166CFDDF935ECEF922C11819695B4D06BB44430B434B4720BF9F`; Host DLL `6526EF1633E920EE8F142B6BB9E6FCA82C2E5EDF8E24AE6BC302E9BB2950FB9E`.

The tests use actual workers, dispatcher, SQLite, source fences, ONNX and embedded provider. Their barriers hold Task completion after a successful real mutation using the original cancellation token; they do not claim interruption inside a native kernel. Fourteen lower-level cases reopen real persisted SQLite state and model provider/crash/partial-cleanup outcomes; they are not a power-loss campaign. Sentinels and unrelated source IDs remain intact. No user installation or production index was modified.

The supported Docker CLI and signed hidden Desktop launch first failed on a stale runtime-only socket. A separately authorized Luna cleanup preserved only the runtime directory. The following exact-container inspect/start/readiness command was then automatically rejected before execution with **“blocked by policy”**, without an additional reason. It was not retried through another tool or agent, and the test container was never started. Read-only inspection subsequently found no daemon pipe; Luna restored the prior Desktop-off state. [Recorded rejection](../../../artifacts/runs/p7-active-pause-20261017/weaviate-container-review-rejection.json). The four Weaviate cases are **pending, not passed**.

Historical unjournaled vectors from older hosts cannot be discovered from this new journal. Existing source remove/re-register recovery guidance remains necessary for such damage and preserves original source files. Candidate3/Candidate4 archives are retained as historical evidence; these repaired managed sources require a new package and do not retroactively repair those sealed artifacts. Installed launcher, paired-client, release and entitlement gates remain separate. See the [implementation report](P3-ACTIVE-WRITE-RECOVERY.md).
