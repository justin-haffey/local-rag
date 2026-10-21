# ONNX microbatch feasibility: retain scalar inference

The bounded test-only experiment completed on October 17, 2026: **1/1 test passed, exit 0, 2 minutes 30 seconds**. All numerical, padding, row-order, rejection and strict retrieval gates passed. Both microbatch candidates failed the preregistered performance conditions. **Retain production batch-1 inference; no production batching change is recommended or implemented.** Candidate 3 and the sealed Candidate 4 remain unchanged.

## Authorized scope and fixed method

The parent approved the [preregistered method](../plan/MICROBATCH-EXPERIMENT.md) before execution. Its [immutable run copy](../../../artifacts/runs/p6-microbatch-20261017/experiment/method.md) has SHA-256 `0586AD1F5597C83D3528665428F33CAC20398F7C643625183F6BF7D880B0E796`. Native independently reviewed the method and test source. The initial draft stayed outside build inputs until native sealed Candidate 4. Only then was the new test file added and formatted by Luna. Native requested output-metadata validation and exception/batch-context retention before inference; those narrow fixes changed no kernel arithmetic, inputs or gates. The final Release build passed with zero warnings and errors. No production/UI code changed.

Use the unchanged 370 prior input cases: 122 judged passages, 144 synthetic passages, 32 original queries, 24 synthetic queries and 48 query/passage boundary/empty/Unicode cases. There are 366 accepted inputs and four hard-limit rejections. The production chunkers/tokenizer produced the same complete judged corpus (24 files, 9,758 bytes) and synthetic control (24 files of 9,024 bytes, 216,576 bytes total). All corpus bytes, chunk/input hashes and ordering are retained in the raw report.

The actual production service supplied the scalar reference with guarded dynamic eligibility asserted true. An independent single-row kernel reproduced it before candidates ran. Batch sizes 2 and 4 used the exact validated model/vocabulary/runtime, default ORT options and unchanged per-row numeric-zero masks, mean pooling, L2 normalization, token limits, prefixes and profile. Metadata checks required int64 `[-1,-1]` inputs and a float `[-1,-1,384]` first output. No conversion, quantization, file concurrency, global batch queue or provider was involved.

All parity sessions were disposed before timing. Each timed width/repetition used one fresh active default session, with initialization and warm-up excluded. The fixed orders were `[1,2,4]`, `[4,2,1]`, `[2,1,4]`. Every complete judged/synthetic workload retained file/chunk order and flushed partial batches at each file boundary. All **18 component measurements** were retained. Native packaging/installer work and other build/model workloads were idle; Docker stayed off. This measures tokenizer/inference/pooling components, not actual provider ingestion throughput.

## Compatibility passed before timings

All **3,334 gates** passed:

| Gate | Count |
| --- | ---: |
| Single-row kernel versus actual production, including four exact hard-limit errors | 370 |
| Normal candidate numerical checks | 732 |
| Normal candidate hard-limit errors | 8 |
| Reversed rows versus production | 732 |
| Reversed rows versus original candidate order | 732 |
| Forced-512 masked-padding rows | 48 |
| Strict mixed retrieval rankings | 704 |
| Atomic invalid-batch rejection with zero ONNX calls | 8 |

The first six rows total 2,622 numerical/rejection/padding/order checks: 2,610 accepted-vector comparisons and 12 exact rejection comparisons. Every accepted comparison was component-identical: maximum component and L2 differences were zero, minimum computed cosine was `0.9999999999999998`, and maximum norm error was `1.5339070014164236e-8`. The gates were not relaxed to obtain that result.

Every reversed batch restored the correct input IDs and matched both production and the original candidate results. Eight fixed probes per candidate forced a 512-position width using a long companion; every row, including empty/CJK companions, matched production. All four invalid cases preserved production exception type/message for both candidate widths. The invalid-batch call counter was sampled immediately before and after each call, after prior valid inference, and remained unchanged. No partial output was returned.

The 704 retrieval cases cover all 88 original query/pool combinations with baseline/candidate queries and documents in all four pairings for both widths. Ordered top10 IDs/top1, first relevant rank, Recall and MRR matched exactly. Deterministic ChunkId tie ordering remained unchanged, with no tie exemption.

These observations support compatibility only for these exact assets and tested inputs. They do not certify arbitrary models, runtimes or batch sizes.

## Performance gates failed

Values below are medians of three unchanged warm repetitions. All timings, CPU samples, initialization values, checksums and model-call counts are in the [raw report](../../../artifacts/runs/p6-microbatch-20261017/experiment/microbatch.json) and [18-row timing CSV](../../../artifacts/runs/p6-microbatch-20261017/experiment/timings.csv).

| Batch size | Judged elapsed, ms | Synthetic elapsed, ms | Synthetic CPU, ms | Synthetic elapsed/scalar | Synthetic CPU/scalar | Judged elapsed/scalar |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Scalar (1) | 629.623 | 7,506.378 | 98,156.250 | 1.000 | 1.000 | 1.000 |
| 2 | 568.572 | 8,318.034 | 108,406.250 | 1.108 | 1.104 | 0.903 |
| 4 | 459.221 | 8,536.462 | 111,406.250 | 1.137 | 1.135 | 0.729 |

The synthetic elapsed gate required a ratio at most **0.80**, a 20% improvement. Both candidates instead regressed, by 10.8% and 13.7%. The CPU gate allowed at most **1.10**; ratios 1.104 and 1.135 failed it too. Both candidates passed the judged regression allowance and memory gate, but the conditions were conjunctive: neither qualified, and `recommendedBatch` is null. Better short-input results do not resolve the long-sequence gap or justify changing the selection rule.

Synthetic elapsed ranges were 7,412–7,673 ms (scalar), 8,237–8,445 ms (2), and 8,499–8,693 ms (4). Judged ranges were 615–644 ms, 477–691 ms and 452–461 ms respectively. Timed model calls fell from 122 to 64/35 for judged and from 144 to 72/48 for synthetic, yet synthetic CPU and elapsed time increased. This demonstrates that fewer ONNX calls alone did not improve this long-sequence workload. The experiment does not attribute that regression to a specific internal operator or establish that every untested grouping would behave the same.

Timed session initialization was recorded separately: 356–374 ms (scalar), 348–365 ms (2), and 347–370 ms (4), rounded. The conservative process lifetime peak was **538,718,208 bytes**, below the fixed 1 GiB limit; it includes prior parity sessions and is not assigned to any one timed candidate. Separately sampled maximum working sets during synthetic measurements were 356,143,104 bytes (scalar), 404,738,048 bytes (2), and 516,308,992 bytes (4). Each timing records its starting/ending working set, 10 ms sampled peak, and lifetime high-water before/after.

Machine: Intel i9-12900HK, Windows-reported 13 cores/19 logical processors, 68,348,035,072 physical-memory bytes, Windows 10.0.26300, x64, .NET 10.0.10. All sessions recorded intra-op 0, inter-op 0, `ORT_SEQUENTIAL` and `ORT_ENABLE_ALL`. Three repetitions support a bounded engineering decision, not a statistical-significance or general-hardware claim.

## Identity, retention and disposition

The [initial invocation](../../../artifacts/runs/p6-microbatch-20261017/experiment/invocation.json) is retained alongside [final pre-inference inputs](../../../artifacts/runs/p6-microbatch-20261017/experiment/final-inputs.json), which supersede its pre-review source/assembly hashes. [Test log](../../../artifacts/runs/p6-microbatch-20261017/experiment/test.log), [TRX](../../../artifacts/runs/p6-microbatch-20261017/experiment/tests/microbatch.trx), [raw vectors and row proofs](../../../artifacts/runs/p6-microbatch-20261017/experiment/vectors.json), [derived summary](../../../artifacts/runs/p6-microbatch-20261017/experiment/derived-summary.json), and all fixture files remain retained.

| Item | SHA-256 |
| --- | --- |
| Final test source | `D87554118E5B2FA2ACD54747012BF3E9A31A203E19D45B1DEDBB7B9E69627566` |
| Unchanged production Host assembly | `1DBE32C0F0DFB45D0AB0CA3F7A7CA418D9554211CE5D3AF617E45A437F9D59EA` |
| Final test assembly | `E6AD989376C716117CB731FC0C59014D3BF9E9A65EDAF0C519EA91BA7677A044` |
| Raw experiment report | `D5B12819930EDCD67238F51274CBC46C7094E6B454DB240BBD78B068F3A7D757` |
| Raw vector/proof report | `08192ABBE4D3DD7CB18314345C9F0C29E9B3D73E6C0B5BB8DBD68A045A72844D` |
| TRX | `CEF71256D9CF29D451C7DBFF0209DE2FFA3B970383D4C510A71375EC86C070B3` |

The model SHA is `828E1496D7FABB79CFA4DCD84FA38625C0D3D21DA474A00F08DB0F559940CF35`; vocabulary is `07ECED375CEC144D27C900241F3E339478DEC958F92FDDBC551F295C992038A3`. ORT 1.27.1.0 managed/native identities remain `EA768B03B1C7560AE524E65807652763163D92DCC598151BE38C3107658AE6C9` / `79DF49BCBEFB604C019785925DAEF859C0348280616364E28103D73D4152F6D7`.

The test verified all production C# hashes unchanged. The separate [preservation record](../../../artifacts/runs/p6-microbatch-20261017/experiment/preservation.json) confirms unchanged recorded source/assemblies, Candidate 3 manifest/index and sealed Candidate 4 source snapshot, final verification and manifest. Candidate 4 manifest SHA remains `007EB444EF49CABC61D129D6F289A5226D893062998C00A9B7B58331C58B4EDE`; its authoritative source snapshot remains `8DE383D4723A94108B362A1609B6C84165CD34FCD8CDB8914EC6115825A8DDCC`.

Retain scalar inference. No production implementation authorization is requested because the prerequisite performance gates failed. The unchanged lower 10 files/second target and the earlier 9 KB-file production variance remain unresolved and unwaived. No new provider benchmark, optimization matrix, release approval or checkbox closure follows from this result. The parent accepted this recommendation and owns the next development decision and final documentation reconciliation.

## Independent review and its limit

Native independently audited the retained raw candidate vectors, row proofs, rankings, atomic counters, timing/gate calculations and preservation records, passing 13,543 audit checks. The 370 single-row-kernel comparisons have recorded metrics, source and TRX evidence; their separate kernel vectors were not retained. They therefore were not independently recomputed from raw kernel vectors. This distinction limits the audit claim and does not change the test's 3,334 gate count. No rerun or additional experiment was used to fill that evidence gap.
