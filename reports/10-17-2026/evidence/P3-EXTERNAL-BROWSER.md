# External-folder browser verification — October 17

The live browser pass succeeded against the production Razor/API assets served by the bounded in-process `ProductionHostBrowserHarness`, using real embedded LanceDB and ONNX. Docker stayed off. This verifies an actual source outside both workspace roots; it does not establish installed-product, packaged-launcher or editor-launch acceptance. The parent performed the browser interactions and captured the screenshots and DOM evidence below.

The narrowly authorized [test-only plan](../plan/EXTERNAL-BROWSER-HARNESS.md) added two opt-in harness flags, `LOCALRAG_P3_BROWSER_EXTERNAL_FIXTURE=1` and `LOCALRAG_P3_BROWSER_EMBEDDED=1`. Luna formatted the changed test file; its Release build passed with zero warnings and errors. No production or UI code changed. The parent signaled browser readiness before the host started. The operator stop file ended the test after 2 minutes 21 seconds, within its twenty-minute limit: **1/1 passed, process exit 0**. The managed assembly hold was then released to the native packaging agent.

## Observed behavior

- The fresh one-use launch ticket authenticated the session and disappeared from the URL.
- The parent pasted the external Unicode source path, traversed its parent and child with the folder picker, and selected **Use current folder**. A missing child path produced an actionable error; correcting it recovered successfully.
- Global registration retained literal `<proof>` metadata. Source `6d41f420419941699ec854abf770993b` reached **Ready** with real LanceDB and ONNX. Hybrid search and keyboard-operated lexical search for `coral reef` returned `notes #1.md`, lines 1–2.
- At a 390 × 844 viewport, the measured document width was 375 pixels, without body horizontal overflow; the table had its own horizontal scrolling. The **Mode** control showed an orange focus-visible outline. The tab sequence and Enter-to-search worked.
- After an unsaved metadata change, Escape closed Details. Reopening it showed the original metadata at revision 0, confirming cancellation.
- The separate Maintenance target text was visible.
- Copy location was exercised with keyboard Tab after Search and reported success in the UI, but the browser clipboard bridge returned empty text. This does not prove native OS clipboard contents.
- After the host stopped, Refresh showed `Failed to fetch` and `Stale; disconnected. Last successful refresh: 10/17/2026, 1:19:02 AM`. The existing catalog and query remained visible instead of becoming an empty state. No restart recovery was tested. The parent then closed the tab and reset the viewport.

These are bounded browser and basic keyboard/narrow-layout observations. They are not a comprehensive accessibility audit, native clipboard check, editor handoff check, or packaged installation smoke test. Native inventory reported no running VSCode, but this in-process host bypassed the installed launcher, so broader launcher acceptance remains open.

## Fixture and retained evidence

The synthetic source is retained at `%TEMP%/localrag-plan-20261017-7128a7e9467348cb8e5d32eecc529d9c/external source 日本語`, outside the checkout and both workspace roots. It contains one 57-byte UTF-8 file, `notes #1.md`. Its initial and final SHA-256 hashes match: `CA9075507CF4F2ED116578EADBD288D626C83E4AA8EB28F5DB95BF99851A730B`. The source files and disposable host data were preserved.

The [run directory](../../../artifacts/runs/p3-browser-external-20261017/) retains the [preparation and input hashes](../../../artifacts/runs/p3-browser-external-20261017/prepared.json), [host test log](../../../artifacts/runs/p3-browser-external-20261017/host-test.log), [TRX result](../../../artifacts/runs/p3-browser-external-20261017/tests/external-browser.trx), and [completion record](../../../artifacts/runs/p3-browser-external-20261017/completion.json). TRX SHA-256: `A5CAA872ED1EA1A57A2C5EEB531CB7253BC13FB24E8EEA0846A286F96826964D`.

The [case directory](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/) contains the initial/final fixture manifests, connection/stop information, disposable databases, and parent-captured evidence:

- [Ready source and result](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/external-ready-search.png), with `external-ready-search-dom.txt`.
- [Narrow keyboard focus](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/narrow-keyboard-focus.png) and [narrow search result](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/narrow-search-result.png).
- `missing-folder-dom.txt`, `recovered-picker-dom.txt`, `external-details-dom.txt` and `cancelled-edit-dom.txt`.
- [Maintenance separation](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/maintenance-separated.png).
- [Disconnected state](../../../artifacts/runs/p3-browser-external-20261017/7128a7e9467348cb8e5d32eecc529d9c/offline.png), with `offline-dom.txt`.

The final [retention manifest](../../../artifacts/runs/p3-browser-external-20261017/retention-manifest.json) hashes all retained run files after the parent's offline captures, plus the external fixture. Its SHA-256 is `9ED96BEF86D48DF4259726ABABA4F1E9939E842471CEE421C256B4D98F3E23D4`.

The production Host assembly stayed at SHA-256 `1DBE32C0F0DFB45D0AB0CA3F7A7CA418D9554211CE5D3AF617E45A437F9D59EA`; the validated native DLL identity was `5DD8296C4516DED51CA581847598D5A42E924532F69D1F396D84ED42A18CA455`. Candidate3 remained immutable: its manifest hash is `FEF0BF8F38E178B1FE2A2928846436B778317C8278DCDE5D64ABE4B51085088E`, and its evidence-index hash is `5F7CB1A228563486B71D714049441FB43F4D31DDB7A60173AE950CA6E9EB3997` before and after this run.

No release or broader checklist acceptance is inferred here. The parent and Luna own the precise checklist reconciliation supported by these observations.
