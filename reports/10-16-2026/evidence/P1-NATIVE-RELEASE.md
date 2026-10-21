# Embedded LanceDB release evidence — October 16, 2026

Status: authorized local build, test and isolated packaging execution complete;
release acceptance remains pending for the explicit gates below.

Current continuation: candidate3 verifies the subsequently authorized guarded
dynamic-padding improvement. Candidate2 and all original results below remain
retained. The candidate3 follow-up at the end of this record distinguishes its
current source/package results and remaining performance variance.
The owner recorded acceptance of candidate3 implementation/evidence and
authorization to continue development on 2026-10-17; see the
[human acceptance record](../plan/HUMAN-ACCEPTANCE-2026-10-17.md). This does not
close normal-profile installation/launch checks, technical release gates or
distribution authorization.

Run root: `artifacts/runs/p1-20261016-native/`. Retain this run and the earlier
`artifacts/native-test/` package. No existing provider data is used. Source
baseline: `a34c2eb2466ff28b9e0b5002d9e6d2dd65203b27`; P0's recoverable checkpoint
also preserves the dirty working tree. The fresh native package includes a
separate `lancedb-build.provenance.json` with native source hashes, HEAD,
working-tree inventory, tool versions, build arguments and package hashes.
This establishes provenance; byte-identical builds have not been established.

## Toolchain and build

The pinned Rust 1.91.0 toolchain and components were absent from PATH and the old
temporary `bin/` directories were empty. Installed Rust 1.91.0, rustfmt and
clippy into the run's `tools/` directory, without changing the user PATH.
The project pins LanceDB 0.31.0, lance-index 8.0.0, Arrow 58.0.0 and uses its
existing Cargo.lock. MSVC Build Tools are installed at the script's fallback
location. Protoc 35.0 was downloaded from the upstream protobuf release;
archive SHA-256:
`D1CEDE9E308CC3EB072392AF1C02CCAE4BDD3D2F374EC2970DBD8CDFDAA91363`.

Fresh locked release command (the environment's CARGO_HOME/RUSTUP_HOME point
to the isolated `tools/cargo` and `tools/rustup` directories):

```powershell
./scripts/Build-LanceDbNative.ps1 -Configuration Release `
  -OutputDirectory artifacts/runs/p1-20261016-native/package-hardened `
  -TargetDirectory artifacts/runs/p1-20261016-native/target-fresh `
  -CargoPath artifacts/runs/p1-20261016-native/tools/cargo/bin/cargo.exe `
  -ProtocPath artifacts/runs/p1-20261016-native/tools/protoc/bin/protoc.exe
```

The build explicitly targets `x86_64-pc-windows-msvc`, cannot accidentally stage
the previous `src/LocalRag.LanceDb.Native/target/` DLL, and inventories only the
resolved Windows target dependencies. Runtime ABI manifest schema stays stable;
build-specific fields live in the separate provenance document.

## Executed checks

| Check | Actual outcome | Evidence |
| --- | --- | --- |
| Managed-only native test selection | 7 passed, 3 explicitly skipped native tests | `test-results/managed-native-lane.trx` |
| Required native lane without manifest (`LOCALRAG_NATIVE_RELEASE=1`) | 3 expected failures, 0 skipped, exit 1; proves missing assets cannot pass release checks | `test-results/missing-manifest-required.trx` |
| Store shutdown/maintenance unit tests | 2 passed; shutdown retains exclusive writer lock until blocked native upsert drains | `test-results/store-shutdown.trx` |
| Fresh hardened native release build | Passed in 23m 49s; Windows PE/export/hash/license validation passed | `build-native-hardened.log`, `package-hardened/lancedb-build.provenance.json` |
| Fresh native correctness, rollback and ONNX/public HTTP lifecycle | 9 passed, zero skips after loader shutdown fix | `tests/native-correctness-v2.trx` |
| Native process safety | Exclusive-open refusal with unchanged tree; four search workers/disposal/reopen; corrupt manifest failed closed and exact restore reopened | `process-safety-v1/process-safety.json` |
| Current complete managed correctness selection | 198 passed, two explicit opt-in skips; quantitative tests and browser harness excluded | `tests/managed-all-live-final.trx` |
| Rust fmt/clippy/tests | All exit 0; clippy `-D warnings`; 6 Rust tests passed including real same-database unrelated-table reset sentinel | `rust-check-exits.json`, `rust-clippy.log`, `rust-tests.log`, `rust-fmt-final.log` |
| Real ONNX + external Weaviate + restart reconciliation | 3 passed; LanceDB recovery explicitly skipped until fresh manifest | `test-results/live-external-onnx.trx` |
| Expanded managed-only native selection | 8 passed, 6 explicit skips (5 native plus real ONNX/native recovery) | `test-results/managed-native-lane-v4.trx` |
| Normal and isolated installer branches | Actual Inno 6.7.3 compiler passes, fixture assets only; no installation claimed | `installer-compiler-v2.log`, `isolated-installer-compiler.log` |
| Windows target supply-chain audit after narrow lock updates | Exit 0; zero vulnerabilities, two pre-existing unmaintained dependency warnings | `supply-chain-hardened-allversions.log` |
| Shared real provider judged corpus | Passed fixed relevance/search gates in all six provider/mode combinations | `tests/provider-parity.trx`, `provider-parity.json` |
| 1000-row native maintenance/load | Passed; indexed/unindexed lexical and vector tails complete; concurrent-write p95 43.88 ms; peak 520,384,512 bytes | `tests/native-performance.trx`, `native-performance.json` |
| Full .NET format verification after Luna whitespace cleanup | Exit 0; original findings retained separately | `dotnet-format-final-result.json`, `dotnet-format-final-passed.log` |
| Diagnostic isolated installer execution | 10/10 scenarios passed; earlier payload, retained separately from final candidate | `installer-debug-1/installer-execution.json` |
| Final candidate2 isolated installer execution | 10/10 scenarios passed; exact final host/native/runtime/VSIX inputs; normal profile state hashes unchanged; test uninstall registration absent | `installer-final-2/installer-execution.json`, `final-verification.json` |
| Embedded operation with Docker unavailable | 10 passed, zero skipped; daemon unavailable, no external provider restarted | `tests/embedded-no-docker.trx`, `no-docker-environment.json` |
| Final shipped-runtime native measurement | 1 passed; p95 37.93 ms, peak 519,815,168 bytes, indexed/unindexed tails complete | `tests/native-performance-shipped-crt.trx`, `native-performance-shipped-crt.json` |
| Post-Windows-path-fix native/public HTTP regression | 11 passed, zero skipped, including nested paths through both providers | `tests/native-post-path-fix.trx` |
| Final runtime process probes | All passed, including observed app-local VCRUNTIME140 load path | `process-safety-final/process-safety.json` |
| Native package/runtime hash-tamper fixtures | Passed; tampered CRT fails package validation | `native-package-fixtures-final.log` |

The first two native-lane counts precede the additional alpha/tie test. Final
test counts and hashes are recorded after staging the fresh DLL.

Fresh DLL SHA-256: `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`.
Initial hardened runtime manifest SHA-256: `BB3353423A50E1A42910F19877163FD7D18B535EF2D73C015E61D4CE4D806A19`.
Final candidate2 manifest, with the additional MSVC license notice, is identified below.
The first native run passed eight tests but then crashed in an unloaded native
module (Windows event evidence: `native-unload-crash-events.json`). Per-database
handle draining cannot stop SDK process-wide workers. The managed loader now
retains one module reference per canonical DLL path until process teardown and
rejects a changed DLL hash at the same path with restart guidance. Database
handles, runtimes, buffers and writer locks still close normally. The nine-test
rerun and separate multi-process shutdown/reopen probes pass. The failed run
is preserved as `tests/native-correctness.trx`; it is not release acceptance.

The initial audit found ten vulnerabilities across h2, quinn-proto and rustls.
Resolved only compatible transitive patches: h2 0.4.16, quinn-proto 0.11.18,
rustls 0.23.46, rustls-webpki 0.103.15, event-listener 5.4.2 and chacha20 0.10.2.
The latter two remove an unsoundness and a yanked-version warning. The pinned
Rust/SDK/Arrow requirements are unchanged. Updated Cargo.lock SHA-256:
`B51EC79F31C0391C4977F2B04FD7B5540C4C59CF84A8C5BBCB2C15CF13F3350D`.
The initial native build was deliberately interrupted before producing a DLL
because that dependency graph failed audit; `build-native-hardened.log` records
the accepted graph's build in the originally fresh target directory.

Cargo-audit 0.22.2 source installation hit an upstream aws-lc/MSVC compilation
error, preserved in `cargo-audit-install.log`. The official RustSec Windows
binary was then downloaded and verified against the upstream release's SHA-256
digest `0A7316540862C13D954F648917CEACCA593747BAED6EEC180FAFA590BE2710AB`.
Audit database revision: `64f92cdc64401fab47baa10e2e11fe382aa57155`.
No advisory suppression was added. Existing quick-xml exceptions are guarded
against **every** vulnerable quick-xml version in the actual Windows graph,
not only the earlier 0.26.0 lockfile entry. `paste` and `unsafe-libyaml`
unmaintained warnings are retained and visible as SDK transitive dependencies;
they are not passed off as vulnerabilities fixed by the patch updates.

`environment.json` records Rust/Cargo/protoc/audit versions and hardware:
Intel Core i9-12900HK, 19 reported logical processors, 68,348,035,072 bytes RAM.
The real external provider was the isolated loopback `127.0.0.1:18080`
container `localrag-plan-20261016-weaviate-test`, image
`semitechnologies/weaviate:1.39.0-dev-d46e501.amd64`, digest
`sha256:ff79712224b0e21916fc885fb8f0e23c0a525a41f4b61dc06f4f02b008ab811e`.
Tests used unique collections and removed only their own collections. All
pre-existing containers remained stopped. After the production measurement,
the Luna cleanup owner stopped only the exact task container and Docker
Desktop; the subsequent embedded checks ran with its daemon unavailable.

## Business-rule inventory

| Rule | Implementation and verification boundary |
| --- | --- |
| R2.10-provider_choice | Provider enum, validator, DI and actual isolated installer checks pass for exactly the two providers. |
| R2.10-embedded | Rust cdylib loaded in-process; Docker-unavailable native/public HTTP checks and isolated setup pass. Normal-profile standalone launcher acceptance remains open. |
| R2.10-contract | Managed codec/adapter, native CRUD/filter, real shared judged corpus, cancellation and shutdown ownership checks pass. |
| R2.10-compatibility | Host defaults remain Weaviate; schema-v1/v2 and actual isolated install/repair preservation pass. |
| R2.10-provider_identity | SQLite persisted provider fingerprint and fail-closed mismatch tests; preserve operational state. |
| R2.10-schema | Fixed 384-vector table, schema/ownership metadata, merge key, cosine and FTS paths pass fresh real-native tests. |
| R2.10-filter_safety | Structured fields across ABI; native SQL escaping/identifier bounds; malformed payload and exact filters exercised by new tests. |
| R2.10-ranking | Rank fusion alpha is explicit; equal raw scores now receive equal ranks and stable chunk-ID ordering; real endpoint/tie tests added. Candidate collection remains bounded to 200 per mode. |
| R2.10-exclusive_open | Shutdown drains active operations before releasing writer lock; actual second-process contention refusal preserves vector-tree hashes. |
| R2.10-owned_reset | Native ownership verification/drop-owned-table only, sentinel test in Rust; managed marker/fencing/recovery suites. |
| R2.10-supply_chain | Locked Windows build, PE/export/import-closure, licenses, hashes, audit/ABI review and complete package validation pass. Applicable redistribution entitlement remains unconfirmed. |
| R2.10-no_migration | Existing indexed-state mismatch refuses startup/provider conversion; no automatic migration added. |

## Scenario mapping

| Scenario | Evidence owner and status |
| --- | --- |
| POS-10-001 fresh embedded install/index/search | Partial: actual isolated fresh setup passed; native/ONNX/public HTTP index/search/lifecycle passed with Docker unavailable. Normal installer in a clean Windows profile and standalone launch acceptance remain unexecuted. |
| POS-10-002 external Weaviate install | Real ONNX/Weaviate and both production HTTP lifecycle/reset checks passed on isolated loopback port 18080; actual isolated installer fresh/existing external choices passed. |
| POS-10-003 CRUD/filter contract | Fresh native merge/replace/idempotence/source-delete/restart/all modes/source-language-path filters passed in `native-correctness-v2.trx`. |
| POS-10-004 owned reset | Fresh managed/native reset and real public HTTP reset passed, including separate native-store sentinel preservation. Rust real same-database unrelated-table sentinel passed. |
| POS-10-005 upgrade/repair | Actual isolated schema-v1 upgrade preserves Weaviate, schema-v2 repairs preserve both providers, newer schema and downgrade refuse before overwrite; all passed. |
| NEG-10-001 native package faults | Required missing-manifest failure plus fresh missing/corrupt/wrong-RID/wrong-ABI package faults passed before any store opens. |
| NEG-10-002 unowned reset | Fresh wrong-owner native refusal, managed ownership-before-SQLite-reset and Rust same-database sentinel tests passed. |
| NEG-10-003 provider changed | `MismatchWithIndexedStateRefusesAndPreservesPriorIdentity`, legacy Weaviate compatibility and actual isolated installer provider-change refusal passed without settings mutation. |
| NEG-10-004 malformed payload | Fresh bounded malformed IPC, oversized IPC, invalid vector length/mode/limit/alpha and SQL-looking structured filter literals passed. No arbitrary-pointer or sustained fuzz campaign claimed. |
| NEG-10-005 corrupt store/unavailable provider | Isolated native process refused damaged Lance manifest without replacing it, exact quiesced restoration reopened; production degraded-provider HTTP behavior passed. |
| EDGE-10-001 contention | Lock-retention unit regression and actual two-process refusal with vector tree hashes unchanged passed. |
| EDGE-10-002 cancellation/disposal | Post-call buffer cleanup and shutdown draining implemented; precancelled call, API-before-handle disposal, four-worker native search/dispose and reopen passed. SDK worker/module unloading crash fixed and rerun passed. |
| EDGE-10-003 unindexed tail | Fresh lexical/vector tails before/after optimization pass in Rust and 1000-row native load checks, including the final shipped-runtime measurement. |
| EDGE-10-004 partial reset/recovery | `PartialResetStaysUnreadyUntilExplicitConfirmedRetrySucceeds`, ownership fencing and real confirmed public HTTP reset passed; fault phases use deterministic managed injection. |
| EDGE-10-005 equal scores | Fresh equal vector scores have equal fusion ranks and stable ID ordering before/after optimize; alpha 0/1 exclude zero-weight channel. Real shared corpus passes six provider/mode combinations. |

## ABI and unsafe review

Reviewed the v1 C header and matching C# sequential structs/Cdecl delegates,
Rust opaque handle allocation/release, pointer-length guards, IPC/schema bounds,
panic boundary, structured filters, cancellation registration lifetime and
SafeHandle references. Database operations serialize within each native handle;
the managed provider drains operations before releasing the file lock. Errors
use fixed bounded messages rather than query text, source content or native
exception paths. Malformed/oversized IPC and invalid request fields are tested
using valid allocated pointers. The ABI remains a trusted in-process boundary:
it cannot validate an arbitrary dangling/non-null caller pointer or recover
from arbitrary memory corruption. A bounded malformed-input corpus is executed;
no sustained coverage-guided fuzz campaign or formal leak proof is claimed.

The observed SDK worker crash demonstrates why the DLL is process-pinned even
after database disposal. Repeated stores reuse the cached module reference;
database handles and exclusive file locks remain independently disposable.

## Judged parity and performance methodology

`ProviderParityLiveIntegrationTests` uses the 32 checked-in StructuralEvaluation
judgments and the complete checked-in source corpus including distractors,
the production structural chunkers, identical documents in both providers,
real pinned BGE ONNX vectors, and each of lexical/vector/hybrid modes.
Thresholds are fixed before execution: Recall@10 >= 0.85, MRR@10 >= 0.75 and
warm search p95 < 300 ms. Warm-up is excluded; query embedding is included for
vector/hybrid and omitted for lexical. Source/language/path filters, empty
matches, limits and repeated ordering are asserted independently of raw scores.
Reports record corpus and native-manifest hashes, p50/p95, upsert time and
process peak working set. This is a bounded reference corpus evaluation, not a
large-repository throughput claim or native fuzzing campaign. The complete
corpus was selected before its first execution; no threshold was changed from
an observed outcome.

Actual reference results (24 files, 122 production chunks):

| Provider/mode | Recall@10 | MRR@10 | Search p95 ms |
| --- | ---: | ---: | ---: |
| LanceDB hybrid | 1.0000 | 0.9271 | 82.39 |
| LanceDB lexical | 1.0000 | 0.8698 | 8.41 |
| LanceDB vector | 1.0000 | 0.9453 | 108.65 |
| Weaviate hybrid | 1.0000 | 0.9193 | 86.31 |
| Weaviate lexical | 0.9688 | 0.8776 | 8.63 |
| Weaviate vector | 1.0000 | 0.9453 | 75.73 |

`quantitative-environment.json` records no relevant task compiler or package
process at measurement start. Each quantitative class ran in a separate,
sequential test process after Rust, npm and installer work stopped. Shared
ONNX/corpus peak process working set was 684,969,984 bytes. Native-only load
measured 2,148.7 rows/s including threshold maintenance, 12.96 ms initial
explicit optimization, 71.06 ms tail optimization, 28.07/43.88 ms search p50/p95
while 30 incremental rows were written, 1.78 ms mean real ownership ABI round
trip and 0.724 ms mean 100-row IPC encoding. The ABI round trip includes native
schema work; it is not an isolated empty-call overhead measurement. DLL size:
148,135,424 bytes; disposable provider data: 5,267,992 bytes.

Serial shared chunking/embedding took 8,053.81 ms, yielding only 2.91/2.94
normalized files/s with LanceDB/Weaviate upsert included. This does **not** pass
the historical 10 files/s target. It is serial reference preparation rather
than actual production pipeline throughput; the separate production ingestion
measurement below also records the shortfall without an acceptance claim.
DESIGN describes the ingestion rate as a hardware/model-dependent engineering
target; it is not silently waived or converted into a universal guarantee.
The first actual pipeline benchmark found a separate Windows correctness bug:
observed backslash relative paths compared unequal to normalized slash paths,
causing fresh nested chunks to be deleted during reconciliation. The baseline
run is retained; the lifecycle lane implemented a narrow separator fix and
nested regression before final native lifecycle/package verification.
Pre-fix benchmark counts are not accepted as successful ingestion evidence.
The corrected coordinator and nested production HTTP tests now pass for both
providers, followed by 11/11 post-fix native/lifecycle checks. The completed
[production ingestion benchmark](P3-PRODUCTION-INGESTION.md) measured warm
medians of 2.564/2.019 files/s for LanceDB judged/moderate synthetic corpora and
2.813/2.225 files/s for Weaviate. All repetitions and default settings were
retained, with correct persisted/searchable data and no spurious deletions.
The 10 files/s engineering target remains unmet; no optimization, threshold
change or Feature-01 waiver is claimed.

## MSVC dependency closure and distribution boundary

PE imports revealed a missing packaged prerequisite masked by the developer
machine: native LanceDB needs `VCRUNTIME140.dll`; ONNX/OCR additionally need
`VCRUNTIME140_1.dll`, `MSVCP140.dll` and `MSVCP140_1.dll`. The build now stages
the complete unmodified signed x64 release CRT set from Visual Studio Build
Tools' `VC/Redist/MSVC/14.44.35112/x64/Microsoft.VC143.CRT`, binary version
14.44.35211.0. It copies no debug/onecore/system DLLs. The separate
`msvc-runtime.manifest.json` records every file/hash/version/signature/source;
`msvc-runtime-imports.json` records all packaged DLL imports excluding the x86
subtree and verifies MSVC140 imports resolve to the staged release set.
Windows/UCRT/API-set imports remain operating-system dependencies. The original
Rust DLL SHA-256 is unchanged. Adding its Microsoft notice changes the runtime
ABI manifest SHA-256 to `B4EB131AEE4E04F6200E39DF5000EB593B26EF969ED09D26DD701A70A81589C6`.

Microsoft lists the release redist folder as distributable subject to the
applicable license and entitlement, and documents app-local placement with
application servicing responsibility. See the [official redist list](https://learn.microsoft.com/en-us/visualstudio/releases/2022/redistribution),
[deployment guidance](https://learn.microsoft.com/en-us/cpp/windows/choosing-a-deployment-method?view=msvc-170),
and [Build Tools terms](https://visualstudio.microsoft.com/license-terms/vs2022-ga-diagnosticbuildtools/).
The terms and their source DOCX are retained under this run. Installed Build
Tools does not prove the distributor's account entitlement. Consequently the
manifest records `redistributionEntitlementConfirmed=false`; entitlement and
external distribution remain part of required human review. No candidate is
published or approved. A disposable process verified the actual loaded
`VCRUNTIME140.dll` path was its staged application directory. This is runtime
evidence, not a clean-Windows-profile certification.

## Final source capture

Candidate2 compiled/build inputs contain 197 current tracked and untracked
files. Source-set SHA-256:
`82FEF4581273BCF1788AD5B46747C7FE4D7000DCC13BA6AAA80E7B0D36E3259E`;
snapshot-file SHA-256:
`7DA380AAE9BFF9EE32E4658B9722D6FBADA933F598E4BF55CF1A3941C31133DF`.
The coordinator independently verified all hashes, copied the actual bytes
with relative paths to `artifacts/runs/p4-20261016-manager/source-candidate-2/`,
and reverified those copies. Candidate1's earlier snapshot remains retained
and unaccepted. Candidate2 build completed successfully, including its final
unchanged-input comparison. Its release manifest is
`artifacts/runs/p1-20261016-native/release-candidate-2/release-manifest.json`.
The installer is 163,038,072 bytes, SHA-256
`A9E608C2D96225F57F7A6703B02ABDABD98D1D1084F7F92A49543690214FBAE6`;
the VSIX is 23,522 bytes, SHA-256
`E0E57403DB10694E93AF4E849D3912F02BFFA624483889AB4D6BC7CA37AED9A7`.
The runtime manifest SHA-256 is
`B6D308048A9307D78B7BBD2FA9450A7ACBBBC624789FB11C1EA483C93FA9ECB4`.
`approvedForDistribution=false` and runtime entitlement remains unconfirmed.
The earlier diagnostic install used different host/runtime/VSIX artifacts;
final isolated setup verification passed from candidate2's exact payload.
The post-execution comparison rehashed all 197 source inputs with zero
mismatches and matched the installer, VSIX and native-manifest hashes to the
release manifest (`final-verification.json`). The isolated execution report
SHA-256 is `3AAAAAAB1CD70D41F4F6A0A6DF4DF8AF4C6987D924A9F2E62C370599486E3F88`.

With Docker Desktop stopped and its daemon unavailable, the embedded-only
selection passed 10/10 with zero skips (`tests/embedded-no-docker.trx` and
`no-docker-environment.json`). No database was restarted. After compression
ended, the shipped-CRT native benchmark passed separately: search p50/p95
23.50/37.93 ms during incremental writes, peak 519,815,168 bytes, 2,203.48
rows/s including maintenance, complete indexed/unindexed tails. Its invocation
binds the final source/native/runtime manifest hashes and quiescent workload
(`native-performance-shipped-crt-invocation.json`). These bounded native results
do not turn the measured production ingestion target shortfall into a pass.

The installer contains a compile-time `LocalRagTestRoot` branch with a distinct
AppId, data/application roots, Start Menu group and VS Code user/extension
directories. `Test-InstallerExecution.ps1` rejects roots outside this checkout's
`artifacts/runs/`, existing run roots and reparse-point ancestors, and snapshots
the normal user's installation/settings/token file hashes. This permits actual
setup/repair/uninstall execution without overwriting the existing installation.
It does not prove the normal installer in a fresh Windows user or VM. Such an
environment is unavailable in this session and remains an explicit gate.

The diagnostic isolated execution passed ten scenarios using candidate1's successfully
published host/native assets plus the repaired VSIX. The normal candidate1
packaging attempt itself is **unaccepted**: VSCE failed after clean npm/lint/46
tests because the original lock tree misspelled the official `@vscode` scope
as `@vsswe`. Package names/URLs were corrected while retaining all versions and
integrity hashes; clean restore, `vsce ls` and targeted VSIX packaging then
passed. Final candidate2 captured those corrected inputs and its separate
isolated execution used its exact final host/runtime/VSIX payload. No old
candidate is silently promoted. The diagnostic setup compiler took 289.7 seconds; silent
fresh/repair/upgrade/uninstall/refusal cases all passed, real profile state
hashes stayed unchanged, and the test AppId registration is absent after final
uninstall. No normal installation, host launch or clean-profile acceptance is
claimed by this helper.

The final isolated setup compiler completed in 262.8 seconds. All ten final
scenarios passed: fresh missing-provider refusal, fresh LanceDB selection,
unsafe-provider-change refusal, schema-v2 repair, newer-settings-schema
refusal, unsupported downgrade refusal, uninstall/data retention, schema-v1
Weaviate upgrade, Weaviate schema-v2 repair, and fresh external Weaviate
selection. All setup successes returned 0; expected refusals returned 7.
Normal profile file hashes stayed unchanged and final test AppId registration
was absent. Docker remained stopped: the final external-provider cases prove
selection/persistence and offline warning behavior; the earlier diagnostic
campaign separately exercised the live endpoint. Original source files and
retained isolated data were preserved. This result does not certify standalone
launch or default-path installation under a fresh Windows account.
Its executable is `installer-final-2/build/LocalRag-Setup-0.1.0.exe`, SHA-256
`4CFF8B043B107976218787F747A1172419F0F37A55C13989BC3C7DF26AE75E33`.
That compile-time identity/root variant intentionally differs from the normal
candidate2 installer hash while using the same shipping payload inputs.

## Review handoff and remaining acceptance

The run's `manifest.json` and `evidence-sha256.json` identify retained results
and their hashes. The final normal installer/VSIX are local review candidates,
not published releases. Source, logs, the original failed loader/benchmark runs,
diagnostic packages and coherent rollback bundles remain retained.

Required acceptance still includes the normal installer in a clean Windows
profile or VM with standalone launcher/index/search and paired desktop-client
behavior; a decision on the measured production ingestion engineering-target
shortfall; and confirmation of the applicable Microsoft redistribution
entitlement before external distribution. The owner has accepted candidate3
implementation/evidence for continued development, as recorded above; that
does not constitute release authorization.
The candidate3 continuation additionally retains the observed deep custom
storage-path constraint and known extension build-tool advisories for review.
No missing manual acceptance is inferred from an isolated test identity,
in-process HTTP fixture, static dependency inspection or compiled package.

Final command (PowerShell; model files read from the existing local cache):

```powershell
./scripts/Test-InstallerExecution.ps1 `
  -HostPublishDirectory artifacts/runs/p1-20261016-native/release-candidate-2/host `
  -VsixPath artifacts/runs/p1-20261016-native/release-candidate-2/local-rag-0.1.0.vsix `
  -ModelDirectory "$env:LOCALAPPDATA/LocalRag/models/bge-small-en-v1.5" `
  -TestRoot artifacts/runs/p1-20261016-native/installer-final-2
```

## Candidate3 — guarded embedding continuation

The [independent experiment and production follow-up](P3-DYNAMIC-PADDING.md)
retain the preregistered numerical/ranking gates. Independent recomputation
confirmed exact component equality for 198 accepted vectors and all 128 mixed
query/document retrieval cases; four over-limit inputs reject identically.
The authorized production policy uses dynamic padding only for the exact
validated Windows x64 model/vocabulary/managed/native ORT identities and
512-token/384-dimension/default-profile/tokenizer/prefix contract. Unknown
identities and compatible fixed input shapes retain the original width;
incompatible metadata fails with guidance. Read locks bind hashes to the model
and vocabulary actually loaded, and the guard hashes the actual loaded native
runtime. Pooling, normalization, hard limits and profile identity are unchanged.

The unchanged actual production ingestion rerun measured judged-corpus warm
medians of 14.954 files/s (LanceDB) and 21.478 (Weaviate). Moderate synthetic
medians remain 2.513/2.692 files/s and **do not meet** the lower 10 files/s
engineering target. Longer synthetic chunks have much less removable padding.
This is a bounded improvement; no blanket throughput pass or waiver is claimed.

Current output is isolated under
`artifacts/runs/p1-20261016-native-candidate3/`. Affected native/guard checks pass
18/18; real shared provider parity passes the same six relevance/search gates
with identical Recall/MRR. LanceDB hybrid/vector p95 are 17.97/17.02 ms, with
Weaviate hybrid/vector 34.16/15.10 ms. After the Luna cleanup owner stopped the
exact preserved task container and Docker Desktop, embedded/guard checks pass
17/17 with zero skips and the daemon unavailable. No database was restarted.

The first affected run omitted `LOCALRAG_NATIVE_RUN_DIRECTORY`: its deep default
test-binary roots produced six native failures (12 passed). These failed TRX
and logs are retained; they are not a passing run. The identical selection with
an explicit bounded run root passes 18/18 without a source change. A separate
same-binary native-only probe confirms an actual path-depth limitation: a
128-character vector path succeeds; 238 characters fails `EnsureReady` with the
generic native-operation error. Lance's internal paths add further depth. No
universal maximum or arbitrary deep-path support is claimed; operator guidance
now requires short local paths and coherent checkpoints before relocation.
`path-depth-probe.json` and both process logs retain the evidence. This remains
a storage-path support constraint, not an irrelevant test-fixture failure.

Candidate3's captured 200 inputs have source-set SHA-256
`CF339F96D15031F4C3A49B27C98AD1DCEF3DF0BE47CF33F63A5E0C733FDBEFE2`;
snapshot-file SHA-256
`C332FA2187CF7ACA72E9DC33327AB201EC6E896AD1E2DA3926D90B1199A1CEBE`.
The coordinator independently copied and rehashed every input under
`artifacts/runs/p4-20261016-manager/source-candidate-3/`. Native Rust input and
DLL hashes remain unchanged; cached locked Cargo validation takes 0.73 seconds,
and does not constitute a new clean native compilation.

The clean extension-tool restore reports 12 known build-tool dependency
advisories: ten high and two moderate. `npm-audit.json` and its invocation retain
the complete report; there is no automatic fix or suppression. The separately
scoped `--omit=dev` audit reports zero, and the actual ten-entry VSIX inventory
contains no `node_modules` (`extension-runtime-scope.json`). This narrows runtime
exposure; human release review must still disposition the known build-tool
risk. The passing Windows Rust audit does not certify the entire toolchain.

The normal candidate3 installer compiled in 276.812 seconds: 163,042,266 bytes,
SHA-256 `9F7616754CC8D23ABD997FA9DF0FEC2759E28077D41ADBE15AB6D1CC74842100`.
VSIX: 23,522 bytes, SHA-256
`2AA6B89CEA3F308CDF3E4649930A509918C63B38882E11EED96DAF23C2808330`.
The release manifest retains `approvedForDistribution=false`. Its runtime ABI
and MSVC manifests match candidate2; the updated native provenance records
the cached build/current dirty inputs without claiming a second clean build.

A console-only packaged embedding probe references the exact published host
assembly and uses the exact published managed/native ORT and CRT files. It
confirms `eligible=true`, unchanged profile, finite 384-vector/unit magnitude
and actual app-local native ORT load. It starts no web host, editor, database or
launcher. Result/source/build are retained under `packaged-embedding-probe/`.
Published host SHA-256:
`23D66FAFA1DD8327F56F9E4259C28949D178B4F3560F1F6C14038116D15529DD`.

After compression/helper compilation ended and before the isolated installer
compiler began, the native 1,000-row measurement passed separately with Docker
unavailable: search p50/p95 25.34/37.01 ms, peak 518,393,856 bytes, 2,004.51
rows/s including maintenance, and complete lexical/vector tails. Maintenance
took 22.09 ms and tail optimization 71.06 ms. The 1.607 ms mean ownership ABI
round trip includes native schema work and is not pure empty-call overhead.
This supplied-vector microbenchmark excludes ONNX and file ingestion; it does
not waive the synthetic production target gap.

The exact candidate3 payload's separate isolated installer campaign compiled in
268.890 seconds and passed all ten scenarios with the normal profile unchanged.
It validates installed native/CRT assets and model hashes, preserves selections
through repairs/upgrades, refuses unsafe/newer/downgrade cases, and verifies
uninstall/data retention. The test AppId registration is absent afterwards.
Docker remained unavailable; external-provider choices exercise offline
selection/persistence, not a newly live endpoint. No standalone host/desktop
launch or normal-profile certification is claimed.

Final isolated report: `installer-final/installer-execution.json`, SHA-256
`093681A2BE32F63873FDFB19CB9D58A47C93CAB21288CB3A1EF2DC3B7028E2C9`.
Its compile-time isolated identity/root executable SHA-256 is
`7F088537F8609329F87E80D5D596F9115176A93E52509A6B7931E8A512FC8723`;
it intentionally differs from the normal installer. Final verification rehashed
all 200 source inputs with zero mismatches and matched normal installer/VSIX,
native ABI/provenance, MSVC and model manifest hashes. The coordinator repeated
the source/report verification independently. See `final-verification.json`,
`manifest.json` and `evidence-sha256.json` in the candidate3 run root. Candidate2
and its prior hash index remain retained and are not rewritten or promoted.

The remaining acceptance gates are unchanged: a normal clean-profile/standalone
and paired desktop installation flow, human release evidence review, explicit
disposition of the larger-corpus engineering-target variance and deep-path
constraint, applicable Microsoft redistribution entitlement, and the retained
known build-tool dependency risks. No external publication is authorized.

Release review must also cover ingestion throughput, native overhead,
maintenance duration, complete installer/VSIX size, quiesced SQLite/vector
rollback, actual fresh/repair/uninstall/provider choice and required human
acceptance. Candidate3 implementation/evidence acceptance is recorded; remaining
technical and distribution gates stay open.
