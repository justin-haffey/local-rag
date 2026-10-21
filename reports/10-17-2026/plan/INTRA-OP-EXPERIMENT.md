# Bounded corrective investigation: ONNX intra-op threading

Status: test-only investigation authorized by the coordinator after the user's request for continued development. Candidate3 is immutable. No production thread setting, profile, batching, concurrency or release state is authorized to change before independent review and a separate coordinator decision. This is the explicit small corrective investigation allowed by `.codex/AGENTS.md` implementation rule6; it does not reopen product scope.

The remaining measured gap is the predefined 24-file, 216,576-byte synthetic text corpus: guarded dynamic-padding initial ingestion remains about2.51/2.69files/s (LanceDB/Weaviate), below the unchanged lower engineering target of10files/s. Its144chunks have218–458tokens (median458). The much smaller judged corpus already improved to14.95/21.48files/s. Prior default inference used roughly13CPU-seconds per wall-second. Investigate threading overhead without assuming that fewer threads will improve performance or preserve numerical behavior.

## Fixed inputs and matrix

Use the exact candidate3 model/vocabulary/runtime identity and guarded dynamic tensor/mask/mean-pooling/L2-normalization contract. Reproduce every file of the unchanged judged corpus (24files,9,758bytes,122chunks) and the exact existing synthetic generator (24files of9,024bytes,144chunks). Preserve every input byte/hash and all chunks. Include all32 original query strings plus24 synthetic queries using the existing line template at paragraph07, one per file. Include both query/passage forms of the prior empty, whitespace, Unicode, unknown-token and boundary cases (total tokens31/32/33,63/64/65,127/128/129,255/256/257,511/512/513/514). Total370input cases:366accepted expected and4hard-limit rejections. No truncation or after-outcome input selection.

Compare only existing ORT default intra-op configuration with explicit intra-op thread counts1,2,4. Inter-op threads, execution mode, graph optimization and every other option remain at their existing defaults; record actual SessionOptions getters. Default vectors must come from the actual candidate3-compatible production service with eligibility=true, and the unchanged experimental tensor kernel must independently match it. Candidate sessions alter only IntraOpNumThreads. No provider, Docker, batching or concurrent inference is involved.

## Preregistered parity and decision gates

For every accepted candidate input:384finite values, norm error≤1e-6, maximum component difference versus actual default≤2e-5, L2 difference≤1e-4, cosine≥0.999999. All4over-limit cases must preserve identical exception type/message. Do not silently truncate. Guard the existing profile identity; arbitrary model/runtime compatibility is not established by this test.

For each candidate, compare all4 default/candidate query-document combinations with exhaustive cosine ranking and ordinal chunk-ID tie break. Use all32original queries against both the judged122-document pool and the combined266-document pool, plus all24synthetic queries against the combined pool. Require exact ordered top10 IDs, top1, first relevant rank and Recall/MRR delta≤1e-12 for all88query/pool cases (352ranking comparisons per candidate,1056total). No tie exemption or threshold relaxation after results.

A candidate is recommendable only if all parity/rejection gates pass, its synthetic component median elapsed time improves by at least20% versus default, its median process CPU is lower, and judged component median does not regress by more than10%. Among qualifying candidates choose the lowest synthetic median; if alternatives are within5% of the lowest, prefer the fewest threads. This rule is fixed before results. Passing component gates does not establish the10files/s production target; any approved production change requires another unchanged actual ingestion benchmark.

## Measurement and evidence

Collect initialization/parity outside performance. For performance create and dispose only one session at a time. Three warm repetitions use fixed mode orders: [default,1,2,4], [4,2,1,default], [1,default,4,2]. Each session warms the short probe and first judged/synthetic chunk, excluded from timing. Measure all122judged passages then all144synthetic passages separately; include tokenizer validation, tensor construction, actual ONNX and unchanged pooling. Record every wall/CPU sample, checksum, memory, mode/options, startup separately, raw vectors, input/corpus/model/vocabulary/runtime/source hashes and hardware. Do not claim statistical significance from three repeats.

Reserve an idle CPU/build/package lane before execution; Docker stays off. A fresh session per mode/repetition avoids idle default thread pools contaminating candidate runs. Preserve all artifacts beneath this unique Oct17run, including failed gates. Native independently reviews this method before execution; Luna formats test code after freeze. Production edits require coordinator authorization after evidence review. Remaining release/human gates are owned by the coordinator and are not closed by this experiment.

## Executed outcome

The [completed experiment](../evidence/P3-INTRA-OP-THREADING.md) passed all numerical/rejection and strict mixed-retrieval checks, but none of 1/2/4 intra-op threads passed the preregistered performance gates. Synthetic component medians were 4.69/2.63/1.68 times slower than the default; judged work also regressed. The coordinator accepted retaining the default. Production C# sources and candidate3 are unchanged. All raw data and repetitions are retained; no target waiver, production thread change or further benchmark is authorized by this result.
