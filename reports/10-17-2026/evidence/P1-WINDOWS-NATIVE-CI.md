# Windows native CI definition and local validation

The new manual Windows workflow implements the missing CI lane for [FEATURE-10 R2.10-supply_chain](../../../.swe/04-FEATURE/FEATURE-10-EMBEDDED-LANCEDB-VECTOR-STORE.md). Local validation passed. **No remote workflow was triggered, and no CI build has passed yet.** The original built-in-CI requirement remains open until an authorized hosted execution succeeds.

## Delivered files

| File | Responsibility |
| --- | --- |
| [.github/workflows/windows-native.yml](../../../.github/workflows/windows-native.yml) | Explicit dispatch, hosted Windows preflight, read-only token, exact action commit pins, independently guarded text-evidence upload. |
| [.github/ci/native-tools.json](../../../.github/ci/native-tools.json) | Exact Rust/target, protoc and cargo-audit release versions and archive SHA-256 values. |
| [.github/ci/README.md](../../../.github/ci/README.md) | Owner execution instructions, resource needs, evidence boundaries and remaining acceptance. |
| [Invoke-WindowsNativeCi.ps1](../../../scripts/Invoke-WindowsNativeCi.ps1) | Fresh private target and dependency directories, exact SDK/Rust tools, verified model, locked native build/test/clippy, existing package/audit/process probes, mandatory real native/ONNX tests and provenance. |
| [NativeCi.Contracts.psm1](../../../scripts/NativeCi.Contracts.psm1) | Requires 28 exact native/HTTP/journal results, refuses missing/skipped/failed results, verifies both model assets and restricts uploads to valid text metadata. |
| [Test-WindowsNativeCiContract.ps1](../../../scripts/Test-WindowsNativeCiContract.ps1) | Bounded local syntax, refusal and command-propagation fixtures; no native build or inference. |

No existing production code or Rust source was changed for this work. Existing installer/candidate snapshots remain immutable. The installer snapshot intentionally inventories compiled source and build scripts; the workflow/configuration identities are separately retained in this CI validation index rather than described as compiled product code.

## Validation

- Pinned upstream actionlint **1.7.12** passed the final workflow, including expressions. Its downloaded Windows archive SHA-256 is `6E7241B51E6817EA6A047693D8E6FED13B31819C9A0DD6C5A726E1592D22F6E9`. The initial lint failure correctly exposed a job-level `runner` context error; it was corrected before the final pass. [Official release](https://github.com/rhysd/actionlint/releases/tag/v1.7.12).
- **33 local contract fixtures passed**: three PowerShell parses; positive and zero/missing/skipped/failed TRX; exact required results; binary/renamed-PE/invalid-UTF8/empty upload refusal; valid/changed/missing/empty model identities; full action pins/trigger/permissions; fixed tool manifests; actual checksum refusal before extraction; unapproved origin refusal before I/O; native nonzero exit propagation; named PowerShell argument binding; and actual local provisioning refusal before any install.
- The final validator also consumed the actual active-write regression TRX: **46 executed/passed, zero skipped**, including all **18 required active-write/journal results**. This verifies real result-name matching separately from synthetic TRX fixtures. It is existing local product-test evidence, not a hosted CI execution.
- Root independently read the workflow, invocation script, tools manifest and README; Luna reviewed the six new files without changing their bytes. Final runtime-method identities were then added and the local checks rerun.

Commands and machine-readable outcomes are retained in [final-validation.json](../../../artifacts/runs/p8-windows-native-ci-20261017/final-validation.json), [contract results](../../../artifacts/runs/p8-windows-native-ci-20261017/contracts-final/contract-results.json), [contract log](../../../artifacts/runs/p8-windows-native-ci-20261017/contract-final.log) and [actionlint log](../../../artifacts/runs/p8-windows-native-ci-20261017/actionlint-final-frozen.log). The [initial lint diagnostic](../../../artifacts/runs/p8-windows-native-ci-20261017/actionlint-initial-diagnostic.json) is transcribed from the original tool response; its stdout was not separately saved. Earlier fixture outcomes remain separate.

## Execution contracts and limits

The workflow provisions only on a disposable GitHub-hosted Windows x64 runner and fails before SDK provisioning on another environment. It uses Rust `1.91.0`, `Cargo.lock`, protoc `35.0`, cargo-audit `0.22.2` and the exact `global.json` SDK. The tools manifest binds official release archives by SHA-256. No credential, authentication, publishing, signing or remote configuration change was made. [Protobuf release](https://github.com/protocolbuffers/protobuf/releases/tag/v35.0), [RustSec release](https://github.com/RustSec/rustsec/releases/tag/cargo-audit/v0.22.2).

Both actual model files must match the repository manifest before tests. The environment explicitly enables the native/ONNX lane, stages the fresh native package, and requires every selected test to execute successfully. Mandatory results include all four embedded active-write races and fourteen durable journal cases. No unavailable gate becomes a pass.

The existing Windows-target RustSec exception checks remain unchanged and visible. The exact audited database revision is recorded. The pinned RustSec source resolves the advisory repository beneath Cargo home, matching the private `CARGO_HOME/advisory-db` path inspected by the script. [Pinned upstream implementation](https://raw.githubusercontent.com/RustSec/rustsec/cargo-audit/v0.22.2/rustsec/src/repository/git/repository.rs). The native helper imports the Visual Studio environment into the current process, so compiler/linker/SDK versions are recorded after publish. Hosted MSVC images and the advisory database can change; this is not a byte-identical build claim. Central NuGet package versions and the resolved dependency graph are recorded; no transitive NuGet lockfile is claimed.

Only validated JSON/log/TRX/text metadata may be uploaded. Native DLLs, CRT binaries, models, host executables, PDBs, package archives and databases remain private job outputs. The separate upload guard rejects PE files even when renamed and fails closed on unsafe evidence. Runtime redistribution entitlement remains **false/unconfirmed**. No artifact was uploaded locally.

Actual runner resources, fresh compile success, network availability and all hosted gates remain unverified until execution. This component lane does not certify the installer, external Weaviate, installed launcher, paired desktop clients, performance, human release acceptance or distribution entitlement. No extra Rust rebuild, performance experiment, installer campaign or remote CI run was performed for this definition.
