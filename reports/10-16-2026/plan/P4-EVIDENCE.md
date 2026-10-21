# Integrated verification evidence

This records executed checks, not completion of the remaining native release or final installer gates. Tests use isolated data under `artifacts/runs/`; the user's existing installation is retained.

## Real-provider lifecycle

Executed Release `dotnet test --no-build --no-restore` for `ManagerHostIntegrationTests.RealProviderPauseRestartResumeReconcilesEditsAndDeletesBeforeSearchVisibility` with `LOCALRAG_P3_WEAVIATE_TESTS=1`. Result: 1 passed, 0 failed, 0 skipped, approximately 24 seconds. This uses the production host composition, actual ONNX model and isolated Weaviate collection on loopback port 18080. It verifies paused state across restart, edits/deletions during pause, hidden search/chunks, rejected paused reindex, reconciliation before visibility, and source-file preservation on removal.

TRX: `artifacts/runs/p4-20261016-manager/tests/p4-live-lifecycle.trx`; SHA-256 `81A39CF6EDDF18DDA3CAC4CB4EE2408074643A138E2AB14E40A57D0E926CFA20`. Later lifecycle edge fixes require their own rerun.

## First interactive browser pass

Executed `ManagerHostIntegrationTests.ProductionHostBrowserHarness` with both `LOCALRAG_P3_BROWSER_HARNESS=1` and `LOCALRAG_P3_WEAVIATE_TESTS=1`. The bounded test hosts the production application in-process and exits on its stop file. Test passed after 4m02s; this confirms harness cleanup, not every UI acceptance item. A prior detached host launch was rejected by automatic approval review before execution and is not counted as evidence.

The in-app browser connected in background after a visible-tab attach timeout. Using synthetic test-only session credentials, the coordinator:

- Registered `external source 日本語` as `Browser verification`, with description, local scope and a separate explicitly chosen project folder.
- Observed Indexing followed by Ready and a real successful-run timestamp.
- Generated exact membership JSON. Save before reading the target was refused with actionable revision guidance; reading the absent target then generating/saving succeeded.
- Searched lexical `parrotfish` and observed the exact fixture content and `notes #1.md:1–2` provenance. The VS Code URI encoded spaces, Unicode and `#` correctly; actual editor opening was not exercised.
- Paused the source and observed `Paused; not searched`, Resume, and disabled Reindex.

Found two items for follow-up: selected paused-source search produced generic HTTP 500 instead of actionable conflict guidance; Copy context produced no visible confirmation and browser clipboard read was empty (clipboard bridge versus app failure not yet distinguished). P3 owns fixes/retest. This pass did not certify final packaged launcher, both-client parity, folder picker, destructive reset, clipboard, responsive accessibility or all failure states.

Artifacts:

| Artifact | SHA-256 |
| --- | --- |
| `artifacts/runs/p4-20261016-manager/tests/p4-browser-harness.trx` | `264F3862DFDAB6D328A23B7E758AE311B47DA9B7EC1F5253948EA67B485ADD73` |
| `artifacts/runs/p4-20261016-manager/manager-search.png` | `2827DDD2F8178878A513E4C27F46F393C7C042A3BA262D7E852F1825E030C713` |
| `artifacts/runs/p3-web/255ef99cd9844ea58b01958992d82efe/chosen project/.localrag.json` | `131B2A76E2057B06DF107006D07E50146D06354D5F899ACC41648E0729D84A2F` |

The harness run directory retains source fixtures and its manifest. Managed Release binaries were built before the browser pass; final combined source and package provenance will be recorded after all agents' changes stabilize.

## Second browser pass after fixes

The same bounded test ran against a fresh isolated collection and fixture root `artifacts/runs/p3-web/f4d4e20b50264a8abacd723a3df0054a`. The harness passed and exited after the explicit stop file. This pass verified:

- One-use launch ticket established the session and disappeared from the URL.
- Host folder picker displayed ready drives, opened the pasted Unicode path and selected it. This fixture is outside the chosen project but still inside this checkout; it does **not** prove the outside-all-editor-workspaces acceptance item.
- Explicit global registration rendered `External <reference>` literally, reached Ready and returned the real lexical fixture result.
- Copy Context reported successful clipboard completion. The browser bridge's separate clipboard read was not used as proof of operating-system clipboard bytes.
- Pause disabled reindex and displayed `Paused; not searched`. Searching it now displayed actionable resume/Ready guidance and removed old result cards.
- Resume displayed `Resuming; not searched`, then Ready after reconciliation. Metadata changed to `Reviewed reference` with the same source ID `588253f3a8c943b88ad246004022b162`; indexed-file metrics stayed at one, while the prior resume accounted for the second completed reconciliation.
- Unsupported schema-version 99 was refused by the membership-generation action without rewriting the supplied JSON.
- Search after sign-out displayed session-recovery guidance, preserved form inputs and cleared previous results.

`p4-browser-second.trx` SHA-256: `58430D16905A19FF6F7E2D65381DF7CB56823AD3886DF5F14B0463D95211126C`.
`manager-second-search.png` SHA-256: `833A72BB9D959734EF8E17BD75BDABA09F86CE93C8879215EC91BF70C3986BE2`.
Both are under `artifacts/runs/p4-20261016-manager/` (TRX under `tests/`).

Actual desktop VS Code test launch was separately rejected by automatic approval review with generic `blocked by policy`. The team did not retry that action through a different executable. Editor-adapter tests and schema roundtrips remain valid but do not establish live desktop parity. Final packaged launcher, real external-to-checkout source, installed two-client parity and reset UI remain separate gates. Human acceptance of candidate3 evidence is recorded; it does not authorize release.

## Independent integration review

A bounded read-only review found a Windows first-launch token race: the extension could receive a sharing violation while the standalone launcher held the newly created token with `FileShare.None`. The catalog owner added bounded create/read retries without replacing an existing unreadable token. Verification includes injected sharing failures, permanent-denial guidance, malformed tokens, and an actual Windows exclusive-handle test that releases the file within the retry budget. No host or desktop editor was launched by that test.

The final extension run passed 46 tests, no failures/skips. `artifacts/runs/p2-final/manifest.json` now has SHA-256 `2F18AEDCE8A41D43BFDEFFE80A52A48D827497F4CB18BB9AE73965E476017822`; it supersedes the earlier P2 manifest, retained as `manifest-before-token-fix.json`. Extension test log SHA-256: `3E4203F97717A87705CB833B64E3DA167B98F0F706B3FABE2E99FD2D414B0252`. Final package builds must use this corrected helper.

## Fresh native package identity

The hardened locked-graph release build completed in 23m49s. The coordinator independently recomputed the emitted DLL SHA-256 and matched it to the manifest; runtime acceptance is separate and owned by P1.

Package directory: `artifacts/runs/p1-20261016-native/package-hardened`.

| File | SHA-256 |
| --- | --- |
| `localrag_lancedb.dll` | `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455` |
| `lancedb-native.manifest.json` | `BB3353423A50E1A42910F19877163FD7D18B535EF2D73C015E61D4CE4D806A19` |
| `lancedb-build.provenance.json` | `98E355C7F607A45ABDCDC34652BC931F151C558746A735B581063BA82A1E1A93` |

The manifest records `win-x64`, ABI1 and the required export/license inventory. This hash check does not establish byte-identical rebuilds or replace P1's PE, native/runtime, performance and installer checks.

## Recoverable candidate inputs

Candidate1 captured 195 compiled-source/build-script inputs, including untracked additions. The coordinator independently recomputed all 195 hashes with zero mismatches, then copied every file with its relative path into `artifacts/runs/p4-20261016-manager/source-candidate-1/`. Each copied hash was checked against the candidate manifest. The directory also contains `build-source-snapshot.json`.

Source-set SHA-256: `27769D2113C105829789802AA7CA28F70816C99FF04761F0F15BD2CE0235E01E`. Baseline HEAD: `a34c2eb2466ff28b9e0b5002d9e6d2dd65203b27`. This preserves actual dirty/untracked build inputs as well as their identity. A later candidate with changed inputs requires a separate snapshot; this capture is not an assertion that candidate1 has passed every release gate.

Candidate1 was subsequently rejected after clean VSIX packaging exposed an original dependency-scope typo: VSCE imported `@vscode/vsce-sign`, while the lock tree installed the same package bytes under misspelled `@vsswe` names. The catalog owner corrected package names/URLs without changing versions or integrity values, verified official registry hashes, and passed clean install, compilation, lint, all 46 extension tests, `vsce ls` and actual VSIX creation. P1 also corrected diagnostic names in packaging scripts. These source changes require candidate2; the candidate1 snapshot is retained as failed-build evidence.

Packaging repair manifest: `artifacts/runs/p2-packaging-repair/manifest.json`, SHA-256 `35DD4D6499C9E0EA9EE35879465270CA9F18B3E8580EF927AC3D1838E30F1BC2`. Its proof VSIX is not the final installer/VSIX pair.

## Final formatting and isolated installer execution

The requested cleanup executor (`gpt-6-luna`, medium) applied whitespace-only formatting to eight specifically identified C# files, including the new production ingestion benchmark. Solution-wide whitespace verification and `git diff --check` passed. No behavior edits or Docker shutdown were included in that formatting operation.

The native owner reports ten passed isolated installer scenarios, with normal installation/settings/token hashes unchanged and the test AppId removed after uninstall. Evidence is retained at `artifacts/runs/p1-20261016-native/installer-debug-1/installer-execution.json`. This diagnostic campaign used the earlier published host/native assets and corrected proof VSIX; the final candidate requires explicit asset comparison or rerun. It does not establish the shipping installer in a fresh Windows profile, installed launcher execution, or actual desktop editor parity.

## Production indexing correction found during measurement

The actual ingestion benchmark exposed a Windows nested-path defect: the filesystem scan recorded backslashes while chunk paths used slashes, so reconciliation classified freshly indexed nested rows as removed. The lifecycle owner normalized only the comparison paths and translated removed chunk paths back to native separators for the SQLite deletion lookup. Source/file/chunk IDs and case handling remain unchanged. The native owner independently reviewed this narrow correction.

A production HTTP regression passed against both actual providers (2/2), covering searchable initial and unchanged nested indexing, Unicode provenance, edit/delete convergence and stale SQLite-row removal. Failed diagnostic benchmark runs remain retained and are not accepted throughput evidence. The predefined corpora and performance target are unchanged for the corrected rerun. Final candidate inputs must include this correction.

Actual production ingestion completed all predefined rounds after the correction: LanceDB medians 2.564/2.019 files/s and Weaviate 2.813/2.225 files/s (judged/synthetic). All are below the unchanged 10 files/s lower engineering target. Measurement/data-integrity completion is not a performance pass or waiver. See [method, full results and recovery](../evidence/P3-PRODUCTION-INGESTION.md).

The coordinator independently hashed the raw report (`C8F769C543B0474F3D53DED7CB00E21A03F8A8F19CCE5BBCBDAB929D4DB9D799`) and passed measurement TRX (`813C801F03514EE8EF5E935CC1DDE94B990BA0073E0023AE0038F327DD121907`), under `artifacts/runs/p4-production-ingestion-20261016/corrected-baseline/`. The release review must explicitly disposition this performance gap; the old Feature-01 exception is not applied here.

## Candidate 2 source capture

The coordinator independently verified all 197 final candidate inputs with zero mismatches, copied the actual bytes into `artifacts/runs/p4-20261016-manager/source-candidate-2/`, and checked every copied hash. Source-set SHA-256: `82FEF4581273BCF1788AD5B46747C7FE4D7000DCC13BA6AAA80E7B0D36E3259E`. Manifest SHA-256: `7DA380AAE9BFF9EE32E4658B9722D6FBADA933F598E4BF55CF1A3941C31133DF`. This separate recoverable snapshot includes the nested-path correction, final whitespace changes, corrected VSCE package names and app-local MSVC runtime staging/validation scripts. It supersedes candidate1 for packaging input identity, without deleting that failed candidate's evidence.

P1's post-fix selection passed 11/11 native/lifecycle/nested tests with no skips. Disposable-process checks passed contention/no mutation, concurrent disposal/reopen, corrupt-store refusal/exact restore, and actual app-local runtime loading. Static/signature/hash checks and local candidate creation do not establish redistribution entitlement; that remains an explicit human distribution-review item. Final package and installed-product outcomes are recorded separately.

## Final local candidate artifacts

Candidate2 packaging completed successfully and its source inputs remained unchanged. The coordinator independently rehashed both output files and matched `release-manifest.json`:

| Artifact under `artifacts/runs/p1-20261016-native/release-candidate-2/` | Bytes | SHA-256 |
| --- | ---: | --- |
| `LocalRag-Setup-0.1.0.exe` | 163,038,072 | `A9E608C2D96225F57F7A6703B02ABDABD98D1D1084F7F92A49543690214FBAE6` |
| `local-rag-0.1.0.vsix` | 23,522 | `E0E57403DB10694E93AF4E849D3912F02BFFA624483889AB4D6BC7CA37AED9A7` |

The manifest records `approvedForDistribution: false`. Native/runtime manifests and provenance changed to include validated app-local redistribution assets; the original native DLL hash remains `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`. Consult the final release manifest for the current manifest hashes rather than substituting the earlier standalone native manifest. Exact-payload isolated installer execution is a separate final check.

Final exact-payload isolated installer execution passed 10/10 scenarios, with `profileStateUnchanged: true`. The coordinator independently verified the result and report SHA-256 `3AAAAAAB1CD70D41F4F6A0A6DF4DF8AF4C6987D924A9F2E62C370599486E3F88` at `artifacts/runs/p1-20261016-native/installer-final-2/installer-execution.json`. Docker remained stopped; external-provider selection in this final run permits an offline warning, while the earlier live endpoint campaign remains separately identified. All 197 current input hashes still match candidate2, with zero mismatches.

Embedded native/ONNX/public HTTP tests passed 10/10 with Docker unavailable. The quiet benchmark using the packaged CRT passed with native p50 23.50 ms, p95 37.93 ms during incremental writes, and complete vector/lexical tails. These results do not replace normal-profile installed-launcher execution, actual desktop/browser parity or manual accessibility/clipboard/handoff acceptance. Human acceptance of candidate3 evidence is recorded, but ingestion-target disposition, redistribution entitlement and release authorization remain open. The concrete remaining procedure is [P3-PACKAGED-ACCEPTANCE.md](P3-PACKAGED-ACCEPTANCE.md).

## Guarded embedding optimization continuation

The first local candidate remains preserved. A later controlled experiment compared fixed 512 padding with shorter inputs using exact model/vocabulary/runtime identities, an independent fixed kernel, boundary inputs and all 32 judged queries. All 330 preregistered numerical/ranking/rejection checks passed; independent review recomputed component-identical vectors and all 128 mixed old/new retrieval orderings. The authorized production guard preserves the existing profile, token rules, pooling and identities; unknown assets/runtime retain fixed execution. See [the experiment and implementation evidence](../evidence/P3-DYNAMIC-PADDING.md).

The unchanged production benchmark confirms eligibility=true and improves the small judged corpus to 14.954 files/s (LanceDB) and 21.478 files/s (Weaviate). The predefined 9 KB text corpus remains at 2.513/2.692 files/s, below the unchanged 10 files/s lower engineering target. This is a partial measured improvement, not a blanket performance pass. Candidate3 is required to bind the updated managed source to final packages and regressions; candidate2 is not silently relabeled.

Candidate3 source snapshot is at `artifacts/runs/p1-20261016-native-candidate3/release-candidate-3/build-source-snapshot.json`. The coordinator independently checked and copied all 200 inputs with zero mismatches into `artifacts/runs/p4-20261016-manager/source-candidate-3/`, then rehashed every copy. Source-set SHA-256: `CF339F96D15031F4C3A49B27C98AD1DCEF3DF0BE47CF33F63A5E0C733FDBEFE2`; manifest SHA-256: `C332FA2187CF7ACA72E9DC33327AB201EC6E896AD1E2DA3926D90B1199A1CEBE`.

Affected provider/native/guard tests passed 18/18 using the declared bounded test root; real-provider judged retrieval parity passed with the unchanged corpus/thresholds. The preceding direct-native failures are retained: a separate bounded probe confirmed the existing native store works with the shorter tested database path but fails at the deeper tested path. This is a custom storage-path limitation, not proof arbitrary data directories are supported. Operator guidance records short local data paths and coordinated recovery; no broad path redesign or automatic relocation was introduced.

Candidate3 normal installer/VSIX packaging passed. The coordinator independently matched both hashes to `artifacts/runs/p1-20261016-native-candidate3/release-candidate-3/release-manifest.json`:

| Artifact | Bytes | SHA-256 |
| --- | ---: | --- |
| `LocalRag-Setup-0.1.0.exe` | 163,042,266 | `9F7616754CC8D23ABD997FA9DF0FEC2759E28077D41ADBE15AB6D1CC74842100` |
| `local-rag-0.1.0.vsix` | 23,522 | `2AA6B89CEA3F308CDF3E4649930A509918C63B38882E11EED96DAF23C2808330` |

The release manifest retains `approvedForDistribution: false`. A console probe using the exact published host and app-local ONNX/CRT assets confirms guarded eligibility=true and finite normalized 384-dimensional output with the unchanged profile. This probe starts no host/editor/database and writes no user configuration; it does not close normal installed-launcher or desktop acceptance. Final native checks with Docker unavailable passed 17/17. The exact-payload isolated installer run is tracked separately.

Final candidate3 isolated installer execution passed 10/10, with normal profile state unchanged. The coordinator independently verified report SHA-256 `093681A2BE32F63873FDFB19CB9D58A47C93CAB21288CB3A1EF2DC3B7028E2C9` at `artifacts/runs/p1-20261016-native-candidate3/installer-final/installer-execution.json`, and rechecked all 200 current source inputs with zero mismatches. The final quiet native search p95 was 37.01 ms. The normal installer/VSIX hashes above remain unchanged. These results complete the local candidate verification, not the eight open README acceptance items at that point; see [the current requirement-by-requirement audit](FINAL-ACCEPTANCE-AUDIT.md).

## Human acceptance and continuation authorization — 2026-10-17

The project owner accepted candidate3's implementation and evidence and authorized continued development. The exact decision and its boundaries are recorded in [HUMAN-ACCEPTANCE-2026-10-17.md](HUMAN-ACCEPTANCE-2026-10-17.md). It does not close unexecuted installed/manual checks, establish MSVC redistribution entitlement, waive the ingestion target, disposition remaining constraints, or authorize distribution.

## External-folder browser verification — 2026-10-17

The [external-folder browser report](../../10-17-2026/evidence/P3-EXTERNAL-BROWSER.md) records the parent's live pass against production Razor/API assets through the bounded in-process harness with embedded LanceDB and ONNX. A real Unicode fixture outside both workspace roots was registered by folder-picker traversal and pasted-path entry, reached Ready, and returned hybrid and keyboard-operated lexical results. The missing-child case recovered after correction; cancelling metadata edits preserved revision 0. At 390 × 844, the page had no body overflow, its table scrolled independently, and keyboard focus was visible. The host assembly and immutable candidate3 manifest/evidence-index hashes were unchanged.

This satisfies the external-folder checklist item and the bounded basic keyboard/focus/narrow-window check. It does not establish packaged or installed-launcher acceptance, paired editor/browser parity, native OS clipboard contents, a comprehensive accessibility audit, or restart recovery. Seven README items remain open; release authorization, redistribution entitlement and the measured ingestion-target disposition remain unresolved.

## Candidate 4 local review package — October 17, 2026

The [candidate 4 evidence report](../../10-17-2026/evidence/P1-CANDIDATE4.md) records a completed normal installer/VSIX build, 46/46 extension tests, full npm audit with zero advisories, and 10/10 exact-payload isolated installer scenarios with the normal profile unchanged and the test AppId absent afterward. The coordinator independently preserved and verified all 201 build inputs; the [final evidence verification](../../../artifacts/runs/p4-20261017-manager/candidate-4-final-evidence-verification.json) records that check. Candidate 3's acceptance authorizes continued development; repackaging the unchanged published Host/native runtime does not add a separate development-approval gate. Candidate 4 is unsigned as a local artifact, not because signing is an added acceptance criterion. The clean in-process external-browser result does not establish installed launcher or paired desktop-client behavior.

At the candidate 4 checkpoint, its verified build was local and no CI execution evidence was recorded. The owner later removed the requirement to build native code in CI; CI is no longer an acceptance gate and no replacement local-CI workaround is required. The historical failed hosted attempt is not a current blocker. See the [current owner disposition](EXECUTION.md#current-owner-disposition). Normal-profile installed acceptance can be run in a disposable profile or VM as a test-isolation method; this does not add a clean-OS or multi-machine product requirement. Applicable Microsoft redistribution entitlement constrains external distribution only; it does not block local development. No distribution consent or final technical release decision has been recorded.

The test-only [microbatch experiment](../../10-17-2026/evidence/P3-MICROBATCH-EMBEDDING.md) passed all 3,334 compatibility gates, but batch sizes 2 and 4 failed the performance gates with synthetic elapsed-time ratios of 1.108 and 1.137 versus scalar inference. The explicit recommendation is to retain scalar inference; production batching remains unchanged. The 10 files/second target and measured production ingestion gap remain unresolved and unwaived. This result does not alter candidate 4 or its release status.
## October 17 active-write, path and CI status

The later embedded pause test found that Candidate 3/4 host binaries could leave an unmanifested vector searchable after a provider upsert completed but SQLite file-manifest publication was canceled. The current source durably journals new and obsolete vector IDs before provider mutation, atomically publishes the file manifest and retirement state, and recovers unmanifested pending IDs before reconciliation completes. It does not discover historical orphan vectors produced by older unjournaled hosts; Candidate 3 and Candidate 4 remain immutable and are not retroactively repaired. See the [full correction report](../../10-17-2026/evidence/P3-ACTIVE-WRITE-RECOVERY.md) and [independent review](../../10-17-2026/evidence/P1-ACTIVE-WRITE-INDEPENDENT-REVIEW.md).

Final embedded validation passed **46/46 with zero skips**; the standard managed suite passed **206, failed zero, and explicitly skipped 34 opt-in tests**. Windows path-boundary validation passed **3/3**, including absent-drive diagnostics, junction/ancestor refusal and actual ACL restoration; cleanup retained the fixture targets and confirmed all saved ACLs and sentinels. The four corresponding new Weaviate journal cases remain blocked/unexecuted because automatic review rejected container startup. The [path report](../../10-17-2026/evidence/P3-WINDOWS-PATH-BOUNDARIES.md) records all attempts and cleanup evidence.

The Windows native CI workflow definition passed pinned actionlint 1.7.12 and **33 local contract fixtures**, including matching the actual active-write test results. Hosted run 39013101526 failed before runner allocation because GitHub reported an account billing lock; runner ID was 0, with no workflow steps or artifacts. The owner later removed the requirement to build native code in CI; CI is no longer an acceptance gate and no replacement local-CI workaround is required. The attempt remains historical, not a current blocker. See the [current owner disposition](EXECUTION.md#current-owner-disposition), [hosted-CI execution evidence](../../10-17-2026/evidence/P1-HOSTED-NATIVE-CI.md) and [CI definition evidence](../../10-17-2026/evidence/P1-WINDOWS-NATIVE-CI.md). Candidate 5 completed the normal installer/VSIX build and its exact-payload isolated installer campaign passed 10/10; all 209 build inputs were independently verified with zero mismatches. See the [Candidate 5 report](../../10-17-2026/evidence/P1-CANDIDATE5.md). At Candidate 5 final verification, read-only inspection observed an unattributed Docker backend while the owned Weaviate container remained exited; no Docker-off installation claim follows. These results do not close broad product or installed-client rows, change the existing 9/7 checklist state, add a repeat development-approval or signing gate, or grant distribution consent. The existing Candidate 3 human acceptance authorizes continued development; external distribution consent remains absent. Existing ingestion benchmarks predate the durable journal and are not Candidate 5 throughput results.

The bounded [Oct 17 browser fault-recovery report](../../10-17-2026/evidence/P3-BROWSER-FAULT-RECOVERY.md) records lock and folder-permission recovery plus natural session expiry after more than 31 minutes. Recovery from the expiry notice required Refresh, then a normal sign-in, source reselection and query reentry; fields did not persist across reload. Independent retention verification confirmed the exact saved ACL, unchanged fixture-file hashes and contents, and release of the exclusive lock. The separate [missing-dependency observation](../../10-17-2026/evidence/P3-BROWSER-MISSING-DEPENDENCIES.md) shows visible unavailable-provider/model guidance and retry state, but no dependency restoration. Together with the documented version-99 configuration refusal, cancelled metadata edit, and stale/disconnected screen preserving catalog/query, these outcomes complete the bounded failure-state row; no installed-package or paired-client acceptance follows.
