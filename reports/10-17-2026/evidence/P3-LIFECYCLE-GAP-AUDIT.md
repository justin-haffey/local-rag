# P3 lifecycle and path coverage audit

This audit compares the unchecked lifecycle, path and recoverable-failure rows in [04-WEB-MANAGEMENT.md](../../10-16-2026/plan/04-WEB-MANAGEMENT.md) with executed evidence and current test boundaries. It does not close a combined acceptance row merely because one of its subcases passed. Graph discovery returned no nodes for the newer lifecycle/manager test symbols; the current test files supplied the fallback evidence.

## Meaningful gap selected for execution

The existing real-provider HTTP restart/resume tests pause after Ready. `SourceLifecycleTests.PauseFencesAndDrainsActiveWorkWhilePreservingSourceIdentityAndMetadata` exercises a controlled source gate, rather than a successful real provider write whose SQLite manifest has not committed. The independently executable gap was therefore Pause during that production worker continuation window.

The new actual-worker test found a genuine embedded-provider orphan: a new vector committed, Pause canceled the manifest continuation, the file was deleted while paused, and Resume reached Ready while lexical search still returned the deleted file. Native independently reviewed and executed the test; its failed TRX, outcome and executed source are retained under `artifacts/runs/p7-active-pause-20261017`. The [authorized corrective plan](../plan/ACTIVE-WRITE-PAUSE.md) records the durable intent design and its review conditions. Fix validation is recorded separately; this audit does not imply a passing result.

## Remaining boundaries

| Plan row | Existing evidence | Still unproved by that evidence |
| --- | --- | --- |
| Both-provider lifecycle fault campaign | Real production HTTP pause/restart/resume and confirmed remove/reset wrappers for both providers; deterministic lifecycle unit tests; the new active-write race campaign | Exhaustive reindex/remove/reset interleavings, default multiple-worker schedules and interruption inside native I/O are not established by a one-worker post-commit barrier. Keep the combined row open. |
| Drive/path variants | Existing Unicode/space/trailing/lazy-child coverage and external browser traversal, plus the subsequent [three Windows HTTP checks](P3-WINDOWS-PATH-BOUNDARIES.md): case variants, ready-drive listing, absent-drive diagnostics, actual owned ACL denial and junction/ancestor refusal | Actual network-drive disconnection and entire-drive registration were not executed. An absent local drive is not a network-disconnect test. `PreservesRecentlyMissingSourceForTemporarilyDisconnectedDrive` is a policy timestamp fixture, not a real drive-disconnect test. Backend errors do not establish browser-visible denied-root recovery. |
| Recoverable browser failures | Missing model/provider through production HTTP; cookie expiry through the request-protection test application; config revision/unsupported-version preservation; actual canceled metadata form and offline stale-state retention | Live browser expiry, denied-root access and provider-lock contention with a visible recovery flow were not exercised. Signout recovery is not natural session expiry. An offline Refresh result does not establish restart/reconnect recovery. |
| Actual paired clients and shipped origin | Browser assets, protocol/service tests, encoded result URI and UI copy feedback | No verified paired VS Code/browser action inventory, native OS clipboard bytes, desktop editor handoff, installed launcher race or final installed-package browser/session flow. In-process host evidence does not substitute for those gates. |

The parent initially deferred path work during the active-write correction, then explicitly approved the bounded Windows HTTP follow-up documented above before Candidate 5 capture. It preserved source bytes and distinguished unavailable local paths from network disconnection. Its observed missing-drive diagnostic defect received a separately approved existence guard; no sealed candidate mutation or broad benchmark campaign followed.
