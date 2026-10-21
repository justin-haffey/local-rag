# Production ingestion benchmark — predefined method

This method was fixed before measuring the production pipeline. The initial method used unchanged production source; a correctness-driven rerun is documented below. Benchmark completion alone does not mean the throughput target passed.

The original DESIGN section 12 calls for **10–30 text files/second for moderate files**, dependent on workstation and embedding model, and labels these engineering targets rather than contractual guarantees. ADR-001/FEATURE-01 records roughly 3.3 files/second on a sequential 24-file ONNX/Weaviate evaluation and a Feature-01-only exception. That exception explicitly does not waive PLAN-02 release performance. The current parity preprocessing measurement (8.05 seconds for chunking/embedding 24 files into 122 chunks) excludes filesystem policy/extraction, durable scheduling and SQLite; it cannot establish production ingestion throughput.

The fixed corpora are:

1. Every checked-in `Fixtures/StructuralEvaluation/sources` file, including distractors: 24 files, 9,758 bytes total, 238–880 bytes per file. These are small structural fixtures; report chunks/second alongside files/second and do not silently call them moderate files.
2. A deterministic moderate text control: 24 UTF-8 files, each 64 lines. Each line is generated as `Reference {file:D2} paragraph {line:D2}: deterministic indexing explains source identities, durable recovery, vector search and lifecycle reconciliation.` followed by the host newline. File/line indices vary; nothing is selected or removed after observing performance. Exact byte counts and SHA-256 values are recorded by the benchmark.

Use the current Release production `HostApplication`, HTTP catalog registration, durable scheduler/worker, actual filesystem policy/extraction, production chunker/tokenizer, provisioned ONNX model, selected provider adapter and SQLite completion. Preserve shipped indexing/chunking/embedding defaults, including `MaxConcurrentFiles=4` and the 1,500 ms stability interval. Record effective defaults; fixtures are pre-existing fresh sources, so their initial reads legitimately have no previous-file stability wait.

Run providers serially in the fixed order LanceDB then Weaviate, each with isolated fresh state/vector targets. Record host construction/startup separately. The first judged-source registration includes cold model/provider initialization; exclude it from warm summaries. Then register three fresh copies of the judged corpus and three fresh copies of the synthetic corpus, all with unchanged bytes. Include every repetition. Time registration-to-Ready with a stopwatch and separately use durable reconciliation StartedUtc→LastSucceededUtc processing time; polling is 50 ms and its observation delay is disclosed. Cold means this host's model/provider instance, not a flushed OS filesystem cache.

After each corpus's third warm run, execute one unchanged reconciliation as a distinct control, checking changed=0, unchanged=24 and identical chunk IDs/index timestamps. Do not substitute that fast control for initial ingestion throughput. Collect process CPU and memory, file/chunk counts, exact source/model/vocabulary/native hashes and the machine/runtime description. An isolated warm replay of the actual judged chunks through the production embedding service is diagnostic component evidence, not an instrumented pipeline span.

Run only after compilation, installer compression and competing test workers are idle. Weaviate uses its existing test endpoint with a uniquely named collection, which is removed after the run. No detached host, desktop VS Code launch or user source directory is involved. The xUnit test asserts successful/complete measurements and data correctness; the report independently compares warm medians to the unchanged lower engineering target of 10 files/second. A below-target report remains a performance gap requiring explicit disposition or a measured fix.

The first attempt (`artifacts/runs/p4-production-ingestion-20261016/baseline`) stopped on a data-integrity assertion, before producing complete summaries. It exposed a Windows nested-path bug: the removal pass compared native `\` file paths against `/` chunk provenance paths, deleting freshly indexed vectors and reporting 24 spurious deletions. SQLite file deletion also missed the native path, leaving stale chunk rows. These broken-data timings are retained only as diagnostic failures and are excluded from accepted throughput evidence. The coordinator now normalizes the observed comparison and maps the removed chunk path back to the native file identity for SQLite deletion; case comparison and persisted identities remain unchanged. A separate production HTTP regression covers initial search, unchanged reconciliation, nested edits and deletion against both providers.

Watcher hints may complete an unchanged successor before the 50 ms poll observes Clean. The corrected benchmark therefore measures initial processing from immutable completed generation-one `IndexJobs.StartedUtc`/`CompletedUtc`, verifies 24 actual indexed files using the operational-counter delta, and requires no spurious deletion. Request-to-Ready still includes any successor and observation delay. Corpus bytes/order, repetitions, production defaults and thresholds are unchanged. The diagnostic replay also records idempotent per-file vector writes after all timed rounds, and reads the warmed model's sequence metadata.

## Executed result — target remains unmet

The corrected run completed 2026-10-17 01:03:04 UTC (2026-10-16 local evening): 1/1 measurement test, 155 seconds. See [raw report](../../../artifacts/runs/p4-production-ingestion-20261016/corrected-baseline/production-ingestion.json), [invocation/binary identity](../../../artifacts/runs/p4-production-ingestion-20261016/corrected-baseline/invocation.json), and [TRX](../../../artifacts/runs/p4-production-ingestion-20261016/corrected-baseline/tests/production-ingestion.trx). Both providers processed seven new 24-file sources, 168 indexed files each, with zero failed/retried jobs and zero spurious deletions. All predefined repetitions are retained.

| Provider | Corpus | Chunks/source | Warm processing median (range), seconds | Median files/s | Median chunks/s | Median request→Ready, seconds |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| LanceDB | Complete judged, 9,758 B | 122 | 9.361 (9.353–9.529) | 2.564 | 13.033 | 9.427 |
| Weaviate | Complete judged, 9,758 B | 122 | 8.531 (8.298–8.820) | 2.813 | 14.301 | 8.593 |
| LanceDB | Fixed synthetic, 216,576 B | 144 | 11.888 (11.570–11.995) | 2.019 | 12.113 | 11.918 |
| Weaviate | Fixed synthetic, 216,576 B | 144 | 10.786 (10.537–10.786) | 2.225 | 13.351 | 10.814 |

Synthetic files are exactly 9,024 bytes each. Judged files remain 238–880 bytes. This is actual default production ingestion evidence, not a replay-normalized estimate. All four medians are below the original 10 files/s lower engineering target. That variance remains open; neither this measurement test's completion nor the earlier Feature-01 exception waives it. No throughput optimization or threshold change was made.

| Provider | Host construction, ms | Host startup, ms | Cold first judged processing, s | Cold request→Ready, s |
| --- | ---: | ---: | ---: | ---: |
| LanceDB | 201.7 | 209.2 | 10.716 | 10.901 |
| Weaviate | 37.7 | 117.3 | 9.107 | 9.233 |

The separate unchanged controls completed in 248/169 ms (LanceDB judged/synthetic) and 57/57 ms (Weaviate). Each confirmed zero changed files, 24 unchanged files, and unchanged chunk IDs/index timestamps. These controls are not initial-ingestion throughput. Defaults include one active reconciliation, four configured concurrent files (the coordinator's current file loop is serial), 1,500 ms stability interval, maximum embedding sequence length 512, 384 dimensions and provider batch size 100. Existing fresh files do not trigger the prior-file stability delay. Watcher successors were retained; no scheduling defaults were disabled.

The process peaked at 775,036,928 bytes (739 MiB) over both providers and all rounds. Machine: Intel i9-12900HK, Windows-reported 13 cores/19 logical processors, 68,348,035,072 physical-memory bytes, Windows 10.0.26300, x64, .NET 10.0.10. This bounded corpus run is not a multi-gigabyte memory-scale certification.

### Diagnostic hotspot and bounded follow-up

After all timed LanceDB rounds, replaying the actual 122 judged chunks through the production embedding service took 7,899.7 ms; idempotent production vector upserts in the original 24 per-file groups took 1,054.5 ms. These independent replays are diagnostic components, not instrumented spans that can be summed/subtracted as exact pipeline attribution. They nevertheless identify ONNX computation as the dominant measured component relative to the 9,361 ms median initial pass. Process CPU for warm judged passes was about 120 CPU-seconds over 9.4 wall-seconds, so adding concurrent file tasks is not automatically a safe speedup.

The judged inputs average 21.3 tokens (range 3–39 before tokenizer special tokens), while production always runs a 512-position tensor. The installed model declares dynamic batch/sequence input dimensions `[-1,-1]` and output `[-1,-1,384]`. A narrow future experiment would compare bounded dynamic sequence lengths against the current fixed-padding implementation with numerical/retrieval parity and cancellation/profile-identity checks before any production change. Dynamic shape metadata alone does not establish equivalence or justify changing the embedding profile. Do not combine that experiment with file-concurrency changes. No such optimization was implemented in this scope.

### Exact inputs and correctness/recovery evidence

The report records every production C# file, appsettings, test source, corpus file, ONNX model and vocabulary SHA-256. Source base HEAD was `a34c2eb2466ff28b9e0b5002d9e6d2dd65203b27` with the recorded working-tree hashes; HEAD alone does not identify this dirty implementation. Key identities:

- Production host assembly: `6D82EB68AD6F05EFC2E3D0AF798D4D06AC8FEF8C7BDCE46E735F6FCCF5CEC77B`.
- Corrected IndexCoordinator source: `141D3BAE8919BC2735B654531639929B48339517F0EE799CE73A899F545CB945`.
- Benchmark source: `567D2B3CBB79D86F68E494060DF5CEBAA5CC59EFC02F758EBDC9A2451BB96EED`.
- ONNX model: `828E1496D7FABB79CFA4DCD84FA38625C0D3D21DA474A00F08DB0F559940CF35`.
- Native DLL: `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`.

Both-provider [nested HTTP regression](../../../artifacts/runs/p4-production-ingestion-20261016/correctness-tests/nested-paths-fixed-fixture.trx) passed 2/2. It proves Unicode nested paths remain searchable after initial and unchanged reconciliation, unchanged chunk identity/timestamps survive, then an edit replaces old search text and a deletion removes its vectors plus SQLite file/chunks. Original source bytes remain intact. The first regression fixture request omitted the required description field and returned 400; its failed TRX is retained alongside the corrected request run, with no production change for that fixture error.

Historical catalogs already affected by the separator bug may retain SQLite rows for missing vectors. Ordinary unchanged reindex can skip those rows. The [operator recovery instructions](../../../scripts/README.md#missing-results-from-previously-indexed-nested-folders-on-windows) explain remove/re-register without deleting source files, and updating project memberships because the replacement receives a new source ID. No automatic destructive repair or migration was added.

The raw report's original methodology sentence still names the earlier mutable StartedUtc→LastSucceededUtc design; its actual `processingMilliseconds` values come from the corrected test's immutable generation-one IndexJobs query described above. The source hash and this correction make that label limitation explicit; raw measured artifacts were preserved unedited.

## Subsequent guarded dynamic-padding run

The separately reviewed [dynamic-padding experiment and implementation](P3-DYNAMIC-PADDING.md) preserved exact observed vector/ranking compatibility and enabled a bounded production optimization only for validated model/vocabulary/runtime identities. The unchanged production rerun improved judged medians to 14.954 files/s (LanceDB) and 21.478 files/s (Weaviate), meeting the lower 10 files/s target for that small corpus. The unchanged synthetic control remained 2.513/2.692 files/s and **does not meet** the lower 10 files/s target. This is a partial improvement, with no target waiver. All original fixed-512 results above remain retained; latest production source hashes, raw reports, eligibility=true, cold/startup separation and remaining long-sequence variance are recorded in the linked evidence. No further optimization was authorized this cycle.
