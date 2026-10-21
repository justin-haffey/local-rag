# Browser with unavailable dependencies

The parent exercised the unchanged production Razor/JavaScript assets through the existing in-process browser harness. Both dependencies were deliberately unavailable: the fixture's model directory was absent and its Weaviate endpoint was `127.0.0.1:1`. Docker and an installed application launch were not used.

Observed in the actual browser:

- System displayed unavailable Weaviate and missing ONNX assets, including model-provisioning guidance.
- Source `355b07f5b1bd4348b0be668cae48faa5` remained registered with its name/description and selection. Details displayed recovery `DependencyUnavailable`, previous outcome `RetryScheduled`, and no successful run; the captured source was retrying rather than Ready.
- Search returned a visible HTTP 500 error directing the user to System. The `coral reef retained query`, selection and catalog remained available. The UI did not present the dependency failure as an empty catalog or successful search.

The bounded test exited **passed 1/1, zero skips**, code 0, after the parent's stop file, in 3m42s. The [TRX](../../../artifacts/runs/p9-browser-failures-20261017/tests/missing-deps-browser.trx), [host log](../../../artifacts/runs/p9-browser-failures-20261017/missing-deps-browser.log), [System DOM](../../../artifacts/runs/p9-browser-failures-20261017/missing-deps-system-dom.txt), [details DOM](../../../artifacts/runs/p9-browser-failures-20261017/missing-deps-details-dom.txt), [search-error DOM](../../../artifacts/runs/p9-browser-failures-20261017/missing-deps-search-error-dom.txt), and System/details screenshots are retained. The fixture and manifest are under `artifacts/runs/p3-web/9e276ea455114d84bb7d15ee01908301`; its source file remained unchanged. Production Host assembly SHA-256 remained `B0D60C9467544B8BC49EE1A3E8825FAAABC910272C29238CB0B4EF602E8EEAA9`.

This adds browser-visible dependency-failure evidence beyond backend tests. The dependencies were not restored during this pass, so successful model/provider recovery is not claimed. It also does not establish session expiry, denied-root/lock recovery, installed-package behavior or actual paired-client parity. Those are separate checks; no sealed historical report or acceptance checkbox was changed.
