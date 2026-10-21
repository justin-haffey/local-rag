# Hosted Windows native CI — publication complete, runner unavailable

The user authorized publication and execution with “Yes, publish branch and run CI.” The approved source tree was published on `codex/native-candidate5-review-20261017`, and [PR #1](https://github.com/justin-haffey/local-rag/pull/1) was opened and attached to this task. The actual [hosted run 39013101526, attempt 1](https://github.com/justin-haffey/local-rag/actions/runs/39013101526) completed with failure before runner allocation. **No build or test step executed, and the native CI requirement remains open.**

GitHub's exact check annotation is: **“The job was not started because your account is locked due to a billing issue.”** The public job/check response is retained in [hosted-run-initial-failure.json](../../../artifacts/runs/p9-ci-feasibility-20261017/hosted-run-initial-failure.json). Job `117339598843` has runner ID `0`, an empty runner name and no steps. It was created for `windows-2022`, started at 07:17:48 UTC and completed at 07:17:50 UTC on October 17, 2026. Its job log returns `BlobNotFound`; the artifact list is empty. There is no native build/test result or CI evidence archive to accept.

## Published identity

| Item | Verified value |
| --- | --- |
| Public branch | `codex/native-candidate5-review-20261017` |
| [Commit](https://github.com/justin-haffey/local-rag/commit/369707ebe3118a7e180a7ea2134a7a3050b13540) | `369707ebe3118a7e180a7ea2134a7a3050b13540` |
| Exact approved Git tree | `7d04c1a0e9bd0bfdf8addaa8219e3c7501db8598` |
| Single parent and unchanged `main` | `057c8d9160b81239c1fad696546ef915e5339731` |
| PR workflow SHA-256 | `F9A1DFFBB299524EDEF0D46E95302BBACA44D49BEBA48409931CECD155E47D2A` |

Publication used a normal non-force Git push with the existing credential manager in noninteractive mode. Fresh GitHub readback verified the exact branch commit, tree, single parent and unchanged default branch before the one PR was opened. [Publication verification](../../../artifacts/runs/p9-ci-feasibility-20261017/published-source-verification.json) and [PR record](../../../artifacts/runs/p9-ci-feasibility-20261017/published-pr.json) identify the result. No credential material was requested or printed. Unexpected curl verbosity retained only redacted authorization headers; [the trace safety observation](../../../artifacts/runs/p9-ci-feasibility-20261017/push-trace-safety-observation.json) records that boundary.

The published allowlist has 213 inputs: the preserved 209 Candidate 5 inputs, three CI metadata files and the separate narrow PR-only workflow. Its 132-path diff comprises 78 additions and 54 updates, with 81 input blobs retained and no deletions. Existing PDF fixtures retain their exact public bytes. Unrelated local reports, data, agent edits and generated packages were excluded. No main merge or package/runtime/model binary upload occurred.

The [sealed local proposal](../../../artifacts/runs/p9-ci-feasibility-20261017/PUBLICATION-PROPOSAL.md) and [213-input manifest](../../../artifacts/runs/p9-ci-feasibility-20261017/final-publication-manifest.json) retain the preceding actionlint/62 local checks and independent checkout proof. All 212 original canonical Git inputs match; 26 text files have disclosed CRLF/LF differences from the raw archive. The original Candidate 5 raw archive and package evidence remain immutable. Local validation is separate from hosted execution; none of the local checks closes the missing hosted build/test requirement.

## Current gate and next action

The owner must resolve the GitHub account billing lock before a hosted worker can start. Then the existing failed job can be rerun against the same approved commit, preserving attempt/run identifiers and checking source/evidence identities. No new source publication, workflow change, main merge or credential change is needed for that next attempt. No retry or billing/account change was performed here.

The plan remains **9 checked / 7 open**. Installed-launcher and paired-client acceptance, live Weaviate races, post-journal performance disposition, runtime entitlement and other original release criteria retain their existing boundaries. This failed runner allocation is not passing native CI evidence and does not approve external release. The earlier [CI definition evidence](P1-WINDOWS-NATIVE-CI.md), [Candidate 5 package evidence](P1-CANDIDATE5.md) and sealed proposal are preserved as historical records.

The terminal [run outcome](../../../artifacts/runs/p9-ci-feasibility-20261017/hosted-run-outcome.json) and separate [publication/execution index](../../../artifacts/runs/p9-ci-feasibility-20261017/publication-execution-index.json) bind this continuation without rewriting the sealed proposal index. Luna (`gpt-6-luna medium`) owns final readability and current-document synchronization.
