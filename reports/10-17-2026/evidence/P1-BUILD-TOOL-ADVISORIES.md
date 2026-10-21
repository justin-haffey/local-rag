# Extension build-tool advisory correction — October 17, 2026

Status: targeted toolchain change implemented and verified. Candidate3 remains
unchanged. This unsigned VSIX is a local toolchain proof, not a new complete
installer/VSIX release or publication.

The user approved candidate3 review and requested continued development. The
coordinator authorized compatible dependency corrections, then explicitly
approved the bounded VSCE 4 migration after the unpatched dependency chain and
its build-runtime compatibility change were documented. This uses the explicit
small-corrective-change exception in `.codex/AGENTS.md`.

## Findings and narrow resolution

The retained candidate3 audit reported 12 affected dependency entries: ten high
and two moderate. Several entries represented the same transitive vulnerability
chain, rather than twelve independent root flaws. All were development-tool
dependencies; the VSIX shipped no `node_modules`. Exploit preconditions differ:
hostile glob patterns, configuration, Markdown or HTTP data can trigger the
advisories. No claim is made that this repository exercised every vulnerable
code path or that runtime exclusion removes build-worker risk.

Current official npm registry metadata and the exact old dependency graph were
retained under `artifacts/runs/p1-20261017-npm-advisories/`. Six initial fixes fit
every existing parent semver range: brace-expansion 5.0.7→5.0.12, js-yaml
4.3.0→4.3.2, markdown-it 14.3.0→14.3.1, qs 6.15.3→6.16.0, undici
7.28.0→7.29.1 and fast-uri 3.1.3→3.1.8. Intermediate package/lock/audit records
show the result: six remaining high entries, zero moderate.

The remaining chain was VSCE 3.9.2 → secretlint CLI 10.2.2 → globby 14 →
fast-glob 3 → micromatch 4 → braces 3.0.3. The registry has no newer VSCE 3
release and no patched braces release; the [upstream advisory](https://github.com/advisories/GHSA-vfj7-8cjw-p6xm)
identifies the unpatched stack-exhaustion issue. A compatible leaf override
cannot fix this chain. The approved [official VSCE 4 release](https://github.com/microsoft/vscode-vsce/releases/tag/v4.0.0)
replaces the secretlint CLI/walker integration with its core API and changes
file enumeration to tinyglobby. It also raises its build Node minimum to 22.
The relevant upstream migration is explicit, not an arbitrary major upgrade.

| Original audit entry | Final disposition |
| --- | --- |
| @vscode/vsce | Exact 4.0.0, approved direct build-tool migration |
| brace-expansion | Compatible 5.0.12 |
| qs | Compatible 6.16.0 |
| braces, fast-glob, globby, micromatch, secretlint | Vulnerable CLI/walker dependency chain removed |
| fast-uri, js-yaml, markdown-it, undici | Their former tool dependency paths removed |

The final lock removes 177 package paths, adds 23 and updates 19, including the
root record. Final manifests need no overrides, aliases, audit suppressions or
patched `node_modules`. The intermediate compatible patches remain retained as
evidence; unused temporary overrides were removed before the final migration.
The final graph uses the official registry tarballs/integrities.

## Changed contract and security behavior

Owned source changes are limited to `src/vscode-extension/package.json`, its
lock, and `scripts/Package-VsCodeExtension.ps1`. The direct packaging tool is
pinned to 4.0.0; its allowed install hook changes to `@vscode/vsce-sign@2.1.0`
and obsolete keytar approval is removed. The script now requires Node 22 or
later before packaging. Actual verification used Node 24.18.0. No Node engine
constraint was added to the extension manifest: the build-tool requirement
does not change the existing VS Code extension-host compatibility.

The wrapper still invokes `vsce ls` and `vsce package --out`, which VSCE 4
supports. It passes no option disabling secret or `.env` checks. The upstream
[secret scanning implementation](https://raw.githubusercontent.com/microsoft/vscode-vsce/v4.0.0/src/secretLint.ts)
retains the recommended rules and `.env` rule while calling the core API.
Local synthetic controls accept clean text, reject a nonfunctional private-key
fixture, and reject a dummy `.env`. An actual default package invocation also
refuses a fixture explicitly including `.env`, exits 1, and creates no VSIX.
The refusal log confirms the `.env` rule caused the failure. No real secret,
credential-store, publication, signing or editor-install operation was used.

## Executed validation

The existing packaging wrapper performed clean `npm ci`, compilation, lint,
all 46 extension tests (46 passed, zero failed), file listing and actual VSIX
packaging. Its `-SkipInstall` option preserved the user's installed extension.
The clean restore reports zero vulnerabilities. A separate audit of the restored
tree also returns zero and `npm ls --all --json` validates the dependency graph.
The original/intermediate failures are retained without suppression.
Packaging still reports the pre-existing missing repository-field and packaged
LICENSE-file warnings; neither was hidden with a bypass flag or resolved by
this dependency correction.

The actual VSIX is 23,506 bytes, SHA-256
`34249E296E7E3426F0C14659B6EE9A141F7C842F70C8F8FFDD91C8059FBFDF8A`.
Comparison against immutable candidate3 confirms the same ten entry names and
raw byte-for-byte equality for all nine non-package-JSON entries, including
both generated XML manifests, all six runtime JavaScript files and the schema.
The packaged JSON differs only in `devDependencies` and `allowScripts`.
Commands, activation, contributions, settings, scripts, version, publisher and
VS Code engine remain unchanged. No runtime dependency was added.

Evidence includes `packaging.log`, `packaging-invocation.json`,
`six-patches-audit.json`, `vsce4-audit.json`, `clean-restored-audit.json`,
`clean-restored-tree.json`, `dependency-delta.json`, `vsix-comparison.json`,
`secret-scan-controls.json`, `secret-package-refusal.log` and registry snapshots.
The run's `manifest.json` and `evidence-sha256.json` identify input/output hashes.

```powershell
./scripts/Package-VsCodeExtension.ps1 `
  -OutputPath artifacts/runs/p1-20261017-npm-advisories/local-rag-vsce4.vsix `
  -SkipInstall
# In src/vscode-extension, after the clean restore:
npm audit --json
npm ls --all --json
```

This closes the twelve retained build-tool findings against the observed
registry/advisory state. It does not claim absence of undisclosed defects,
approve a new installer, or replace the coordinator's remaining delivery gates.
