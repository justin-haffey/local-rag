# Dynamic sequence padding — experiment and bounded proposal

At the initial experiment boundary, production code and candidate2 were unchanged. The isolated Release experiment passed **1/1 test, all 330 preregistered gates**, in 58 seconds. This supports a narrow implementation proposal; it is not a production ingestion target pass or authorization to apply the change.

## Method and exact scope

The [method](../../../artifacts/runs/p4-dynamic-padding-20261016/experiment/method.md) was written before execution, SHA-256 `AA334D606A5DA02D3ABFD07557770946ED63B3E8AF3B8422E5F01939887793E4`. It retained strict thresholds after the outcome, including exact ranking with no tie exemption. [Invocation, hardware and binary hashes](../../../artifacts/runs/p4-dynamic-padding-20261016/experiment/invocation.json), [raw numeric/ranking report](../../../artifacts/runs/p4-dynamic-padding-20261016/experiment/experiment.json), [raw vectors](../../../artifacts/runs/p4-dynamic-padding-20261016/experiment/vectors.json) and [TRX](../../../artifacts/runs/p4-dynamic-padding-20261016/experiment/tests/dynamic-padding.trx) are retained.

Use the complete unchanged 24-file judged corpus, all 122 production structural chunks and all 32 original queries. Add both query/passage forms of empty, whitespace, CJK, composed/decomposed accents, emoji, unknown/mixed Unicode and total-token boundaries 31/32/33, 63/64/65, 127/128/129, 255/256/257, 511/512/513/514. There were 202 input cases: 198 accepted and four over-limit rejections. No selection followed the results.

The baseline calls the actual current `BgeOnnxEmbeddingService` with the production tokenizer, unchanged options/prefixes and fixed 512 tensor. The experiment shares that warmed ONNX session, calls the same tokenizer `Encode(input,512)` first, trims only trailing numeric-zero padding, keeps a minimum sequence length of 3, and copies the current attention mask/mean-pooling/L2 normalization. The vocabulary starts with `[PAD]` at numeric ID 0. Reusing one session isolates sequence shape from model/session differences. No concurrency/provider/Docker operation or production change is involved.

Numerical gates were predeclared for every accepted input: 384 finite values, unit-norm error ≤1e-6, maximum component difference ≤2e-5, Euclidean difference ≤1e-4 and cosine ≥0.999999. Rejection type/message must match. Every query compares exhaustive cosine top-10 ranks with ordinal chunk-ID tie break in all four combinations, including existing-index compatibility: fixed-query/fixed-doc, dynamic-query/fixed-doc, fixed-query/dynamic-doc and dynamic-query/dynamic-doc. Require exact ordered top-10 IDs and first relevant rank, with Recall/MRR delta ≤1e-12. This is an embedding-equivalence experiment, not provider ranking certification.

## Measured parity

All 198 accepted vectors were **component-for-component identical** in this run: maximum component difference of 0, Euclidean difference of 0 and cosine of 1. Maximum unit-norm error was 6.785e-9. All four over-limit cases (513/514 tokens in query/passage roles) retained the exact production `InvalidOperationException` message; inputs were not silently truncated. All 128 retrieval combinations preserved exact ordered top-10 IDs and relevant ranks. Each combination's average Recall@10 was 1.0 and MRR@10 was 0.9453125.

The current profile remains `bge-small-en-v1.5-384`, maximum 512, dimensions 384, production WordPiece tokenizer and empty default query/passage prefixes. These results establish the observed compatibility of the exact tested assets/runtime, not universal padding invariance for arbitrary user models.

## Warm CPU/time

Three serial warm repeats alternated fixed→dynamic, dynamic→fixed, fixed→dynamic over all 198 accepted inputs. Warm-up/parity collection and cold initialization were excluded; every repeat is retained.

| Repeat | Fixed 512 elapsed, ms | Dynamic elapsed, ms | Fixed CPU, ms | Dynamic CPU, ms |
| --- | ---: | ---: | ---: | ---: |
| 1 | 13,010.445 | 1,558.142 | 166,250.000 | 20,046.875 |
| 2 | 12,698.811 | 1,487.344 | 163,406.250 | 19,187.500 |
| 3 | 12,498.819 | 1,520.221 | 160,437.500 | 19,640.625 |
| Median | 12,698.811 | 1,520.221 | 163,406.250 | 19,640.625 |

Median elapsed speedup is **8.353×** with **87.98% less process CPU**. The cold initialization/readiness probe took 1,149.3 ms. Peak process memory was 327,450,624 B (312.3 MiB). Root/native confirmed no competing build/package/quantitative workloads. Machine: Intel i9-12900HK, Windows-reported 13 cores/19 logical processors, 68,348,035,072 physical-memory bytes, Windows 10.0.26300, x64, .NET 10.0.10.

Do not multiply the earlier ingestion rate by 8.35: this experiment includes a different mix of shapes and excludes vector writes, SQLite, filesystem/extraction, scheduling and stability. The prior measured default ingestion gap remains open until an approved production implementation is benchmarked against the exact same predefined corpora/repetitions/defaults. No threshold waiver is inferred.

## Exact identities

The report includes every production C# source hash and all input strings/hashes. Key identities:

| Input | SHA-256 or exact identity |
| --- | --- |
| Host assembly (unchanged from corrected baseline/candidate inputs) | `6D82EB68AD6F05EFC2E3D0AF798D4D06AC8FEF8C7BDCE46E735F6FCCF5CEC77B` |
| Experiment source | `138F35E0C7428D85FD20A24E1689C2BDE542C64816B01386E73A62F80A9C67EF` |
| Production Bge service | `9FD8AA796E6A696B18A323C678BA41BD8C4B8A60EA838E43C6A9271D4E38EFB8` |
| Production tokenizer | `ABA588686A2BFB95E6A401B0812E76509102F3E9D170A1B3137153EE73D8ED92` |
| Corpus including judgments | `A802576345A82CA3017277A6F3811412179F5EBF70CB4D6260A57BEBA58F5719` |
| ONNX model | `828E1496D7FABB79CFA4DCD84FA38625C0D3D21DA474A00F08DB0F559940CF35` |
| Vocabulary | `07ECED375CEC144D27C900241F3E339478DEC958F92FDDBC551F295C992038A3` |
| ORT managed assembly/version | `EA768B03B1C7560AE524E65807652763163D92DCC598151BE38C3107658AE6C9` / 1.27.1.0 |
| ORT native CPU runtime | `79DF49BCBEFB604C019785925DAEF859C0348280616364E28103D73D4152F6D7` |
| Raw experiment JSON | `BAD14BC8D00F4D04C3E9DE0B413724FB15E2D89016F1FCDA762EC75BC511EF23` |
| Raw vector JSON | `26FA8FDFF0C591A185B9226341083C99F647E76626B8E31E51510D5A42E8D3AC` |

All three required model inputs are int64 rank-2 with dimensions `[-1,-1]`. Output `last_hidden_state` is `[-1,-1,384]`. Model shape metadata alone is insufficient to authorize arbitrary-model optimization.

## Narrow implementation proposal — pending root review

Change only inference sequence selection in `BgeOnnxEmbeddingService` plus focused tests. Retain the existing tokenizer, hard-limit rejection before trimming, prefixes, numeric-zero attention mask, mean pooling, L2 normalization, dimensions/profile ID and all lifecycle/cancellation behavior. Do not add file concurrency or change index/chunk identities.

Enable dynamic padding only for the exact validated model+vocabulary and recorded CPU ORT identity, current 512/384/default tokenizer/profile/prefix contract, and compatible dynamic metadata. Cache compatibility/metadata resolution once per service; avoid per-chunk hashing. Unknown/custom assets or unvalidated runtime identities keep the existing fixed-width execution, even if their axes are dynamic. A known fixed sequence compatible with configuredMaximumTokens also uses the old full-width execution. Required inputs must support int64 rank-2, batch-1 tensors; incompatible fixed lengths/types/ranks should produce precise readiness guidance. Do not catch arbitrary ONNX errors and silently retry. Preserve post-run output shape checks against the selected length and 384 dimensions.

Before release: add focused shape/identity-policy tests (validated dynamic, unknown dynamic→fixed, static-512→fixed, mismatched static/type/rank refusal), hard-limit/empty/cancellation tests and actual production mixed-vector parity. Then rerun the existing full judged/provider retrieval and actual production ingestion benchmark with unchanged corpora, repetitions and the 10 files/s lower target; rerun pause/drain/resume fencing tests. Profile identity can remain unchanged only within this validated, semantically identical guard. A new unvalidated embedding semantic contract requires versioning/rebuild, not a broad optimization claim. Candidate2 remains preserved until a new implementation/package snapshot is explicitly built and reviewed.

## Authorized guarded implementation

After the original experiment and native's independent raw-vector/ranking/hash audit, root explicitly authorized the exact reviewed implementation. Native approved the compatibility/load-binding design before source edits. Candidate2 remains unchanged. Production uses a once-cached identity/metadata policy; model and vocabulary SHA/load are bound under Windows FileShare.Read locks through session initialization/full tokenizer enumeration. Runtime verification uses the actual loaded native module and managed assembly; unverifiable identities retain fixed width. No concurrency, pooling, tokenizer limits, prefixes or embedding profile semantics changed.

Focused policy/shape/options/token/cancellation tests passed 7/7. Real validated assets exercised eligibility=true; changed injected vocabulary and custom prefixes exercised fixed fallback. The production parity rerun retains the original fixed-512 kernel explicitly as an independent baseline; it does not compare the optimized production service against itself. Actual production vectors drive every mixed ranking combination. [Production parity](../../../artifacts/runs/p4-dynamic-padding-20261016/implementation-parity/experiment.json) passed 330/330 unchanged numerical/ranking/rejection gates with production eligibility=true. [Focused and embedded HTTP regression](../../../artifacts/runs/p4-dynamic-padding-20261016/implementation-tests/guard-and-embedded-http.trx) passed 10/10, including pause/restart/resume, nested file convergence and confirmed source-preserving reset. Actual ingestion evidence will be appended after root restores and settles the existing preserved Weaviate container.

Native's final source review confirmed that the retained fixed-512 kernel is independent of actual optimized production and that all 128 rankings consume actual production vectors. It found no compatibility blocker. A subsequent narrow runtime-inspection edge now treats an empty managed/native module path as unverifiable→fixed before opening the file; this only affects unknown/single-file runtime inspection, not the tested eligible inference path. The post-fix Release build passed with 0 warnings/errors, and [policy rerun](../../../artifacts/runs/p4-dynamic-padding-20261016/implementation-tests/embedding-policy-runtime-paths.trx) passed 7/7. The final ingestion report will record the current source hash and require actual eligibility=true; no new blanket-equivalence claim follows from this fallback adjustment.

## Actual production ingestion after the guarded change

The unchanged full production benchmark completed in 73 seconds (1/1 measurement test), with **actual dynamic eligibility=true for both providers**. Every original cold/warm source and all 3 warm repeats were retained. [Raw report](../../../artifacts/runs/p4-production-ingestion-20261016/guarded-dynamic/production-ingestion.json), [method](../../../artifacts/runs/p4-production-ingestion-20261016/guarded-dynamic/method.md), [invocation/hashes](../../../artifacts/runs/p4-production-ingestion-20261016/guarded-dynamic/invocation.json) and [TRX](../../../artifacts/runs/p4-production-ingestion-20261016/guarded-dynamic/tests/production-ingestion.trx) are preserved beside the original corrected fixed-512 baseline. Root restored only the exact preserved task container; readiness 200 and 0.19% container CPU were recorded, followed by a 5-second settle. Root/native quantitative lanes were idle. No corpus, chunking/indexing default, repeat count or lower 10 files/s target changed.

| Provider | Corpus | Fixed 512 median files/s | Guarded median files/s (range) | Speedup | Guarded median processing / request→Ready, s | Lower 10 files/s met? |
| --- | --- | ---: | ---: | ---: | ---: | --- |
| LanceDB | 24 judged / 122 chunks / 9,758 B | 2.564 | 14.954 (13.374–15.083) | 5.833× | 1.605 /1.633 | Yes |
| Weaviate | 24 judged / 122 chunks / 9,758 B | 2.813 | 21.478 (16.158–23.565) | 7.634× | 1.117 /1.181 | Yes |
| LanceDB | 24 synthetic / 144 chunks / 216,576 B | 2.019 | 2.513 (2.507–2.527) | 1.245× | 9.549 /9.581 | **No** |
| Weaviate | 24 synthetic / 144 chunks / 216,576 B | 2.225 | 2.692 (2.677–2.742) | 1.210× | 8.915 /8.978 | **No** |

Each provider indexed 168 files, with zero failed/retried jobs and zero spurious deletions. Unchanged controls again preserved IDs/index timestamps and reported 0 changed/24 unchanged. Peak process memory was 762,957,824 B (727.6 MiB). Host construction/startup remained separate: LanceDB 212.6/241.3 ms, Weaviate 57.8/160.3 ms. Cold judged processing/request→Ready was 2.791/2.944 s for LanceDB and 1.706/1.835 s for Weaviate; those cold passes are excluded from warm medians.

This is a measured **partial improvement**. Small judged-file throughput now meets the unchanged lower target; the predefined 9,024 B-per-file text control does not. No blanket ingestion target pass or waiver is recorded. Root explicitly limited this cycle to the reviewed guarded optimization; remaining long-sequence variance requires release review or a separately measured follow-up. Do not replace the synthetic corpus or silently substitute unchanged reconciliation speed.

### Remaining variance: observed shape, not a new benchmark

The existing SQLite rows from the completed run show judged chunk token counts of min 3/median 22/mean 21.336/max 39; synthetic chunks have min 218/median 458/mean 418/max 458. The current production tokenizer includes special tokens in these counts, and the eligible dynamic path uses those lengths (minimum 3). Most synthetic inputs are therefore already close to the 512 ceiling, explaining why removing padding provides a much smaller benefit. This distribution was extracted after measurement; no new timing run or altered corpus was introduced.

The already-collected judged-component replay took 710.1 ms versus the prior 7,899.7 ms; the idempotent per-file LanceDB write replay took 1,077.4 ms versus the prior 1,054.5 ms. These diagnostic replays are not exact pipeline spans. There is no synthetic component replay in this run, so no precise synthetic ONNX/SQLite/write attribution is claimed. No concurrency/thread tuning or additional optimization was implemented.

Final measured host assembly SHA-256: `1DBE32C0F0DFB45D0AB0CA3F7A7CA418D9554211CE5D3AF617E45A437F9D59EA`. Final Bge source: `1BCD142B9CFA383D9BD01325179389CDEFE43E6C2ED89D886448AE656AE22DF9`; sequence policy: `4DB967CF1AC803447DA171B25B9ED26B9A37927E425030D871E98971CDB433CB`; tokenizer: `6D4E5DE187EBCB771A29D5F36ED9A51FEF7E11E56F9E67934E6B6A1A8C29F491`. Full source/model/vocabulary/native hashes are in the report. The hardened LanceDB DLL remains `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`. Native owns final regression and a new candidate3 snapshot; candidate2 is preserved.
