# External-folder browser verification

Parent authorization on October 17 permits a bounded test-only change to `ProductionHostBrowserHarness`: serve the production Razor/API assets in process with real embedded LanceDB and ONNX, and create one synthetic source at `%TEMP%/localrag-plan-20261017-<guid>` outside the checkout and workspace roots. This is additional development-host evidence, not installed-product acceptance. Candidate3 and production code remain unchanged.

The opt-in external fixture and disposable host data are retained. A new `artifacts/runs/p3-browser-external-20261017/<guid>` directory records source hashes, paths, logs, connection details and final outcome. The host starts only after the parent is ready, accepts a fresh one-use browser ticket, and stops when its documented stop file appears or after twenty minutes. Docker remains off. The parent owns live picker/paste/register/search and available keyboard/narrow-screen verification. Luna owns whitespace-only formatting after source freeze.

Verification: compile the test harness, stage the already validated native package, then run only the opt-in harness. Preserve the final test result and fixture hashes; do not claim installed launcher/editor acceptance.
