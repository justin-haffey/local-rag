# ONNX intra-op thread experiment: retain the default

The bounded test-only experiment completed on October 17, 2026. All numerical, rejection and mixed-retrieval parity checks passed. **None of the tested thread limits passed the preregistered performance gates. Retain the existing ORT default; no production thread change is recommended or implemented.** The coordinator accepted this recommendation. Candidate3 is unchanged.

The hypothesis was that limiting intra-op threads might resolve the remaining long-sequence ingestion gap. On this machine, 1, 2 and 4 threads reduced aggregate CPU use but increased elapsed time for both workloads. High CPU/wall ratios alone do not establish removable threading overhead. This experiment does not establish that the default is optimal for every thread count, model, hardware or workload.

## Fixed method and scope

The [preregistered method](../../../artifacts/runs/p5-intra-op-20261017/experiment/method.md), SHA-256 `08A66F1E505F97E623DB25B8F136787D2E7E394880C4A16A024F54786260CD40`, was independently reviewed by the native agent before execution. The [governed investigation record](../plan/INTRA-OP-EXPERIMENT.md) records the explicit small corrective, test-only authorization. No new production optimization, profile, concurrency, batching, provider or release change was authorized by the experiment.

Inputs remained the complete 24-file judged corpus (9,758 bytes, 122 chunks), the exact existing synthetic generator (24 files of 9,024 bytes, 144 chunks), all 32 original queries, 24 fixed synthetic queries, and both roles of the original empty/Unicode/token-boundary cases. There were 370 input cases per mode: 366 accepted and four over-limit rejections. Corpus bytes, token rules and all thresholds remained fixed after results.

Compare existing default intra-op configuration with explicit counts 1, 2 and 4. Recorded option values were intra-op 0/1/2/4, inter-op 0, `ORT_SEQUENTIAL`, and `ORT_ENABLE_ALL`; only the candidate intra-op property changed. The default baseline called the actual candidate3-compatible production service with dynamic eligibility asserted true. Its experimental kernel independently reproduced the baseline. Every parity session, including the default production service, was disposed before timing. Each timed mode/repetition used one fresh active session; model initialization and three warm-up inputs were excluded from component timings. Fixed repetition orders were [default,1,2,4], [4,2,1,default], and [1,default,4,2]. Each measured all judged passages and then all synthetic passages serially.

Native/npm work finished before lane reservation. No Docker process was running. Root and native held build/package/quantitative workloads idle. Luna formatted only the new test harness and verified solution whitespace/diff checks. The Release build completed with zero warnings/errors.

## All parity gates passed

There were 1,480 numerical/rejection checks (including the independent default-kernel proof) and 1,056 strict mixed-ranking comparisons. All passed. Every accepted vector was component-identical to the default: maximum absolute and L2 differences were zero. Minimum computed cosine was 0.9999999999999998; maximum norm error was 1.534e-8. The four over-limit cases retained exact exception types/messages in every mode, with no truncation.

All 32 original queries were checked against both judged-only and combined judged/synthetic pools. All 24 synthetic queries used the combined pool. Every default/candidate query-document combination preserved exact ordered top10 IDs, top1, first relevant rank and Recall/MRR. There was no post-hoc tie exemption.

These results establish observed profile compatibility for the exact tested model/runtime and cases. They do not certify arbitrary custom assets or authorize a production thread change.

## Performance gates failed

Three warm repetitions were retained for every workload/mode. Values below are medians; [all 24 wall/CPU samples](../../../artifacts/runs/p5-intra-op-20261017/experiment/timings.csv) and the [raw report](../../../artifacts/runs/p5-intra-op-20261017/experiment/threading.json) include every repeat, checksum, initialization and memory observation.

| Intra-op setting | Judged elapsed, ms | Synthetic elapsed, ms | Synthetic CPU, ms | Synthetic elapsed / default | Judged elapsed / default |
| --- | ---: | ---: | ---: | ---: | ---: |
| Existing default (0) | 685.278 | 8,144.664 | 104,078.125 | 1.000 | 1.000 |
| 1 | 1,732.602 | 38,219.446 | 37,484.375 | 4.693 | 2.528 |
| 2 | 1,033.823 | 21,397.135 | 42,078.125 | 2.627 | 1.509 |
| 4 | 938.141 | 13,715.891 | 54,109.375 | 1.684 | 1.369 |

The preregistered synthetic elapsed gate required a ratio at most 0.80 (at least 20% improvement). Every candidate instead regressed by 68%–369%. The judged gate allowed a ratio at most 1.10; every candidate regressed by 37%–153%. Median synthetic CPU was lower for all candidates, satisfying only the CPU condition. Since all performance conditions were conjunctive, **no candidate qualified** and the fixed selection rule returned no thread recommendation. No threshold was relaxed.

Synthetic elapsed ranges across all three repetitions were 7,982–8,311 ms (default), 38,009–40,161 ms (1), 20,217–23,570 ms (2), and 12,712–15,604 ms (4). Mean CPU/wall ratios were about 12.77, 0.98, 1.97 and 3.94 respectively. Those observations show a resource/latency tradeoff, not a throughput improvement.

Session initialization ranged 412–637 ms (default), 340–365 ms (1), 321–379 ms (2), and 404–514 ms (4), recorded separately. The complete matrix test took 6 minutes 21 seconds and peaked at 390,565,888 bytes (372.5 MiB). Three repetitions do not establish statistical significance, and this serial ONNX component test is not an actual provider ingestion benchmark.

## Exact identity and retention

Machine: Intel i9-12900HK, Windows-reported 13 cores/19 logical processors, 68,348,035,072 physical-memory bytes, Windows 10.0.26300, x64, .NET 10.0.10. The [invocation record](../../../artifacts/runs/p5-intra-op-20261017/experiment/invocation.json) records hardware, empty Docker process inventory, command, method/source/assembly hashes and candidate3 hashes. [TRX](../../../artifacts/runs/p5-intra-op-20261017/experiment/tests/intra-op.trx) and [raw vectors](../../../artifacts/runs/p5-intra-op-20261017/experiment/vectors.json) are retained.

| Item | SHA-256 / identity |
| --- | --- |
| Unchanged production host assembly | `1DBE32C0F0DFB45D0AB0CA3F7A7CA418D9554211CE5D3AF617E45A437F9D59EA` |
| Experiment source | `1CFD8DC183A78A5889FB50750A4524CB044CF2BBBF8798920A30D897C2ABA3CE` |
| ONNX model | `828E1496D7FABB79CFA4DCD84FA38625C0D3D21DA474A00F08DB0F559940CF35` |
| Vocabulary | `07ECED375CEC144D27C900241F3E339478DEC958F92FDDBC551F295C992038A3` |
| ORT managed assembly / version | `EA768B03B1C7560AE524E65807652763163D92DCC598151BE38C3107658AE6C9` / 1.27.1.0 |
| Loaded ORT native library | `79DF49BCBEFB604C019785925DAEF859C0348280616364E28103D73D4152F6D7` |
| Raw threading report | `1530F324730C30D07D25874BD7ECF01D5B3ACC1AF721D75C798052707E8CEDA5` |
| Raw vector report | `788B71CB19AE321D3204818819130E01FE22DE22165D46C01CA11F73EB2FB7DD` |

The test verified all production C# source hashes were unchanged before/after. [Candidate3 preservation verification](../../../artifacts/runs/p5-intra-op-20261017/experiment/candidate3-preservation.json) confirms its manifest and evidence index hashes are unchanged. The complete run, raw data, fixture copies and derived CSV remain retained under the unique Oct17 run root; no cleanup or package promotion is implied.

## Disposition

Retain the existing production thread configuration. No production implementation authorization is requested because the prerequisite performance evidence failed. The earlier long-sequence initial-ingestion variance remains unresolved and unwaived; the existing lower 10 files/s engineering target is unchanged. Any different optimization would need a separate bounded investigation and review. No additional benchmark or optimization is part of this turn, and release/human-acceptance checkbox status is unchanged.

## Independent read-only review

The native agent independently recomputed all 1,110 candidate numerical/rejection cases from the retained vectors (maximum component/L2 difference zero), and all 1,056 ordered ranking/relevance/Recall/MRR cases. It verified every timing/order and independently recomputed the failed performance ratios and retain-default decision. The 370 default-kernel comparisons were inspected through the source/report, rather than counted as an additional independent raw candidate recomputation. It also verified unchanged hashes for all 75 production C# files and 84 candidate3 Host source inputs. No source/artifact mutation was part of that audit.
