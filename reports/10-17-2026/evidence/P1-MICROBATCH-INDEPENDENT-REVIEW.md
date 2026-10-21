# Independent microbatch review — retain scalar inference

The independent audit supports the experiment's decision: retain production batch-1 inference. Batches 2 and 4 passed the recorded compatibility gates but failed the unchanged performance conditions. No production change, additional inference, provider run, package rebuild or release approval resulted from this review.

The review recomputed results directly from [raw vectors](../../../artifacts/runs/p6-microbatch-20261017/experiment/vectors.json), [raw measurements](../../../artifacts/runs/p6-microbatch-20261017/experiment/microbatch.json), and the [preregistered method](../plan/MICROBATCH-EXPERIMENT.md). The [independent machine-readable audit](../../../artifacts/runs/p6-microbatch-20261017/native-review/audit-result.json) passed 13,543 consistency checks with zero failures. Its SHA-256 is `0C4F14F10CAE7B6C0710774F49F2FB72CC5010F5C0858040ECEA6264F4381151`. These audit checks are separate from the experiment's 3,334 reported gates. The earlier audit JSON is retained alongside it; only the lifecycle report identity metadata changed after that report explicitly clarified the independent-kernel vector limitation.

## Compatibility and retrieval

Every available normal/reversed/forced-padding raw vector comparison was recomputed: 2,244 accepted-vector comparisons, plus eight exact candidate rejection results. JSON components were reconstructed as IEEE float32 before independent double-precision norms, cosine, L2 distance and retrieval calculations. Maximum component and L2 differences were zero, minimum cosine was `0.9999999999999998`, and maximum norm error was `1.5339070014164236e-8`; all fixed numerical gates passed. All 780 retained reverse/padding output rows mapped to their declared input IDs. Eight atomic invalid-batch records preserved the scalar error result and unchanged before/after ONNX call counters.

All 704 mixed query/document retrieval cases were independently ranked from vectors and chunk metadata, using cosine and ordinal ChunkId ordering. Ordered top10 IDs, first relevant ranks, Recall and MRR matched the scalar reference and saved report. The independently calculated saved-score difference was zero. No tie exemption was used.

The experiment records 2,622 comparison checks: 2,610 accepted-vector comparisons and 12 rejection comparisons, plus 704 rankings and eight atomic cases, totaling 3,334 gates. **The independent single-row kernel's 366 vectors were not retained separately.** Its 370 checks, including four rejected inputs, were reviewed through recorded metrics, the previously reviewed source, and the passing TRX; they were not independently recomputed from raw kernel vectors. This limitation does not affect recomputation of the candidate vectors, rankings or performance decision.

All 370 input hashes/order and both complete corpora matched the preceding fixed threading experiment. Actual corpus files were rehashed: 24 judged files, 9,758 bytes, and 24 synthetic files, 216,576 bytes. The exact model, vocabulary and current managed/native runtime hashes match the recorded identities.

## Performance decision

All 18 timings, fixed width orders, three repetitions per workload/width, output checksums and model-call counts were checked. Counts independently confirm partial batches flush at file boundaries: judged calls are 122/64/35 and synthetic calls 144/72/48 for widths 1/2/4. Initialization and warm-up remain outside the recorded timed workload. Session options remain default; no inference was rerun during this audit.

| Batch | Judged median wall, ms | Synthetic median wall, ms | Synthetic median CPU, ms | Synthetic wall/scalar | Synthetic CPU/scalar |
| --- | ---: | ---: | ---: | ---: | ---: |
| 1 | 629.6234 | 7,506.3783 | 98,156.25 | 1.000000 | 1.000000 |
| 2 | 568.5716 | 8,318.0337 | 108,406.25 | 1.108129 | 1.104425 |
| 4 | 459.2212 | 8,536.4616 | 111,406.25 | 1.137228 | 1.134989 |

Both candidates fail the required synthetic wall ratio of at most 0.80 and CPU ratio of at most 1.10. Both pass the judged regression allowance and memory condition. The conditions are conjunctive, so neither qualifies and `recommendedBatch=null` is correct. Improved short-input timings do not justify changing the selection rule or establish better production ingestion throughput.

The lifetime process peak, 538,718,208 bytes, is below 1 GiB and includes earlier parity sessions. Synthetic per-measurement sampled maxima are separately retained: 356,143,104 / 404,738,048 / 516,308,992 bytes for widths 1/2/4. The lifetime high-water was not incorrectly assigned to an individual width. Three repeats on this machine support this bounded decision, without statistical-significance or universal-performance claims.

## Provenance and preservation

The [final pre-inference inputs](../../../artifacts/runs/p6-microbatch-20261017/experiment/final-inputs.json) supersede the retained initial invocation's pre-review source/assembly hashes. All nine finalized input hashes match; the actual TRX records one executed, passed test with zero failures. The final source remains `D87554118E5B2FA2ACD54747012BF3E9A31A203E19D45B1DEDBB7B9E69627566`, and the method remains `0586AD1F5597C83D3528665428F33CAC20398F7C643625183F6BF7D880B0E796`.

The raw report SHA-256 is `D5B12819930EDCD67238F51274CBC46C7094E6B454DB240BBD78B068F3A7D757`; raw vectors are `08192ABBE4D3DD7CB18314345C9F0C29E9B3D73E6C0B5BB8DBD68A045A72844D`. These match the [experiment report](P3-MICROBATCH-EMBEDDING.md), which the independent audit read after its formatting freeze.

All 75 production C# files and their exact inventory remain unchanged. All 201 sealed Candidate4 source hashes still match both the working files and the parent's preserved byte archive; all 44 Candidate4 evidence-index entries match. The only added build input since Candidate4 is the authorized microbatch test. Candidate3 and Candidate4 installer/VSIX pair hashes match their manifests, and the recorded candidate manifests/snapshots remain unchanged. The existing production Host assembly identity remains `1DBE32C0F0DFB45D0AB0CA3F7A7CA418D9554211CE5D3AF617E45A437F9D59EA`.

The unchanged production synthetic throughput variance remains unresolved. Candidate4's human review and the existing clean-profile, paired-client, path and redistribution boundaries remain separate from this negative feasibility decision. No implementation or checkbox closure follows from this audit.
