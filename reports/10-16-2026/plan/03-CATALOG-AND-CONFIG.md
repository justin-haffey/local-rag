# P2 — Named knowledge bases and explicit project configuration

Use a small source catalog extension plus one project JSON file. This implements the owner's proposed declarative usage convention and removes workspace security and discovery from the feature. Agents are directed to read the file; the host does not need to identify their workspace or discover the file for them.

## Vocabulary and ownership

| Object | Meaning | Authority |
| --- | --- | --- |
| Knowledge base/source | One indexed filesystem root with stable source ID, name, description and scope intent | Existing SQLite source registry |
| Solution/project | Human name and description for the workspace using selected sources | `.localrag.json` |
| Local source | Associated with a chosen project/workspace; can still be explicitly referenced by another project | Catalog metadata, not an enforced boundary |
| Global source | Intended for reuse across projects on the same user's Local RAG installation | Catalog metadata; each project still explicitly lists it |
| Project membership | Exact source IDs this solution's agents should query | File's `knowledgeBases` array |
| Runtime state | Ready/paused/indexing/error, chunks, provider identity, source root | Host; never copied into the project file |

The local/global choice belongs to each indexed knowledge base. The solution's name/description belongs to the project file. This covers both uses of “name/describe a solution” without creating a second service or database entity. A project config already groups several knowledge bases; a separate aggregate-KB feature adds little value here.

## Proposed version-one contract

File: `<chosen-project-root>/.localrag.json`, UTF-8 strict JSON. Example IDs below are illustrative; tooling inserts real host/source identities.

```json
{
  "schemaVersion": 1,
  "solution": {
    "name": "Customer Portal",
    "description": "Application source and engineering reference material."
  },
  "instanceId": "5b91d028-3978-4f40-8b78-b15dbecfb41b",
  "knowledgeBases": [
    { "sourceId": "f235d74e-6916-49ea-b99c-4a6ef5153257" },
    { "sourceId": "f6a41252-c685-431b-aed2-a304d1f142f6" }
  ]
}
```

`instanceId` is a public, persistent logical catalog identifier, not a credential or machine-discovery mechanism. Reuse an existing appropriate public identifier if one exists; otherwise add one without exposing ownership secrets. It prevents quietly interpreting a project file against the wrong installation. Endpoint and credentials remain in existing local client/host settings, outside the project file.

Keep names/descriptions/scope for knowledge bases in the catalog. They are deliberately not duplicated in references, so a rename does not require editing every project. The website can copy a source reference; the extension displays its current label. Hand authors can obtain IDs once from the manager, without agent discovery.

- [x] Publish a JSON Schema and matching good/bad examples; require version, nonblank solution name, description string, instance ID and distinct nonblank source IDs. Reuse actual source-ID validation rather than assuming all historical IDs are UUIDs.
- [x] Bound solution/source names to 120 characters and descriptions to 2,000 characters; trim names, keep descriptions plain text and reject empty names. Allow duplicate catalog names but disambiguate by ID and root in management views.
- [x] Treat missing file as “project not configured,” malformed/unknown-version file as a repairable error, and an empty array as “no selected knowledge bases.” None should trigger a broad search in the new clients.
- [x] Validate the complete explicit list against the configured instance before project search. Unknown/deleted IDs or instance mismatch block project search with a correction action; do not resolve automatically by a similar name or root.
- [x] Retain unavailable/paused source references and show their state. Any search over a selected subset must say which sources could not contribute; do not silently replace them with other sources.
- [x] Do not include tokens, shell commands, source absolute paths, provider settings, arbitrary remote endpoints, includes, inheritance or environment interpolation in version one.

## Catalog implementation

- [x] Extend `SourceRecord` and SQLite schema additively with description, scope intent (`local`/`global`), optional owning-project root for local organization, and metadata revision. Retain IDs, canonical roots, chunks and provider fingerprints.
- [x] Default existing descriptions to empty; retain names and data. Classify legacy scope as unclassified until explicitly assigned; do not infer the owner from a folder basename. Existing retrieval remains compatible during this metadata migration.
- [x] Offer a migration list to assign local/global and, for local, an explicit project root. Unclassified rows remain usable by explicit ID and are clearly labeled; new registrations require a scope choice.
- [x] Add a shared metadata update operation with revision conflict handling. Name/description/scope changes must not re-embed content, alter provider identity or rewrite project files.
- [x] Keep one root per source and existing duplicate/overlap rules. Registering an existing root offers editing or adding that source to the selected project config, rather than creating a duplicate.
- [x] Default new registrations to local. Require the user to choose the intended project when no workspace is available; global selection is explicit.
- [x] Keep project root association as advisory catalog metadata. Moving/renaming a project can update that association explicitly without changing source IDs. Do not add workspace credentials, client grants or ACL tables.

## VS Code and website file authoring

- [x] Add compact Index Folder prompts for name, description, local/global and target project file. Preserve cancellation before host mutation. Standard input/choice prompts are sufficient for the basic release.
- [x] Add “Use knowledge base in this project,” “Remove from project configuration,” “Edit knowledge base,” and “Open project configuration.” Removing a reference never removes the index.
- [x] On registration success, add the returned stable ID once to the chosen file. If the file write fails, report “indexed; project configuration not saved” and allow retry/export without registering again.
- [x] Use one deliberately selected config file per operation. Single-folder default is its root; multi-root workspaces require choosing a target root or an explicitly configured file. Never union all open roots or walk parent directories automatically.
- [x] In an empty window, choose the project root explicitly. A saved `.code-workspace` can remember a config path in extension settings; the JSON contract remains the same. Do not require a workspace registry.
- [x] Preserve unrelated fields/formatting during editor edits where possible. Use VS Code document edits for open buffers and conflict-checked atomic writes for closed files; detect unsaved edits, external modification and concurrent windows before replacing content.
- [x] Treat invalid or unsupported-version config as read-only to tooling until repaired. Display the proposed reference change; never regenerate the entire file silently.
- [x] Allow the website to export/copy the same JSON. Add an explicit “Save to project” action for a user-selected host project root, using revision checks and atomic writes. No background scanning or rewriting of other projects.
- [x] Provide a brief agent instruction snippet: read the specified file, validate version/instance/source IDs, send those IDs on searches, and stop for configuration errors. Do not automatically edit AGENTS.md or agent prompts.

## Retrieval behavior and parity

- [x] Make REST and MCP expose the same search mode, source IDs, language/path filters, result limits and alpha semantics through the existing shared search service. Append optional MCP parameters without breaking old query/sourceIds/limit calls.
- [x] Implement source-array semantics explicitly: omitted IDs preserve the existing legacy broad-search contract; an explicitly supplied empty array means no sources. Update tests and release notes for clients that previously relied on empty meaning all.
- [x] Config-aware editor/website flows always supply a nonempty validated list or make no search request. Document that a caller ignoring the file can still use the broad legacy API: the file is a usage convention, not backend enforcement.
- [x] Preserve lifecycle/profile visibility filtering in all retrieval paths. Do not make paused, rebuilding or inconsistent data visible just because its ID appears in a config.
- [x] Remove unconditional query embedding from lexical-only search. Verify lexical retrieval with embeddings unavailable, while vector/hybrid continue reporting model dependencies correctly; indexing still requires embeddings.
- [x] Keep list/status/chunk APIs available through the existing authentication model. Config-aware clients scope their displayed results and follow chunk IDs returned by their selected-source search; no new per-workspace chunk authorization is promised.

## Second-order effects and bounded decisions

| Consequence | Version-one decision | Not worth adding now |
| --- | --- | --- |
| Global source added later could broaden every project unexpectedly | Global is selectable everywhere but never implicitly appended to existing project lists | Dynamic `includeAllGlobal` or wildcard expansion |
| Local/global cannot prevent a broad-token client reading another source | State the cooperative-use contract clearly; agents follow the file | Trusted workspace identity, credential issuance, grants and revocation |
| Git clone on another machine has different source/catalog IDs | Detect instance mismatch; explicitly rebind/export references after local registration | Cross-machine ID federation or hidden name matching |
| Source removed/recreated leaves stale references | Show missing IDs and provide explicit replacement; keep pause/resume IDs stable | Crawling repositories and rewriting all configs |
| Metadata copied into every file drifts after rename | Keep source metadata in the catalog; file holds IDs | Bidirectional catalog/config metadata synchronization |
| Index registration and file write are separate transactions | Preserve successful index, surface write failure, support idempotent retry | Distributed transaction or automatic deletion rollback |
| Multi-root and nested repos could leak context by union | Select one file explicitly; no inherited membership | Automatic nearest-file search, merge rules and precedence stacks |
| Tracked file exposes source IDs and solution description | Keep secrets/absolute source paths out; user may track or locally ignore the file | A mandatory override-file and template system before portability is needed |
| Scope changes do not revoke existing references | Update labels/intended reuse; user edits project membership explicitly | Claiming revocation from a metadata flag |
| Current source-root overlap rejection limits a monorepo with nested KBs | Keep one canonical registration and use path filters where appropriate | Nested duplicate indexes or new physical collections |

This approach is worthwhile for one developer's local workflow: most new work is metadata, validation and file editing. Its main cost is machine-specific references and cooperative adherence. If seamless team portability becomes necessary, reconsider a portable alias plus machine-local mapping then; do not build it speculatively now.

## Acceptance checklist

- [x] Two projects select distinct local sources and deliberately share one global source. Their config-aware searches use exactly their declared IDs; selecting a local source from another project remains possible by explicit choice.
- [x] Hand-authored and extension-authored configs behave identically; website export/save round-trips through the same schema fixtures.
- [x] Missing, empty, malformed, unknown-version, wrong-instance and stale-ID cases never fall back to all sources in config-aware clients.
- [x] Rename/description/scope edits retain IDs and perform zero re-embedding. Existing data survives schema migration.
- [x] Multi-root selection, project moves, unsaved buffers, concurrent edits, cancelled registration and index-success/file-failure produce recoverable, tested results.
- [x] MCP/REST parity and lexical-without-query-embedding tests pass against shared service contracts, with real provider release evidence supplied by P1. Real native and Weaviate retrieval/alpha/filter outcomes now supplement the P2 transport checks; see [P1 evidence](../evidence/P1-NATIVE-RELEASE.md). This closes the P2 provider-contract dependency, not P1 installation/distribution acceptance.


## P2 implementation evidence — October 16, 2026

The catalog/configuration implementation and editor integration are implemented in the current dirty checkout. P0 checkpoint preceded edits. Open boxes below remain dependent on P3 browser round-trip and P1 provider release evidence; they are not counted as passes from unit checks.

- `SourceRecord` has additive description/scope/advisory project/revision fields. `SqliteSourceRegistry` migrates existing rows as unclassified without changing IDs/profile/content and uses compare-and-swap metadata revisions. `SourceCatalogService` owns shared registration/update behavior; new clients require explicit local/global, while the old two-field registration is deliberately retained as an unclassified compatibility path. New metadata clients default to local and select the owning project explicitly.
- `ProjectConfigurationService` supplies strict v1 parsing, full instance/list validation, explicit selected-source search, persistent public `catalog-instance.id`, revision-checked atomic file saves and no discovery. Schema and shared good/bad examples are in `docs/project-configuration/`; the extension ships the same schema. The contract README includes the copyable agent snippet and cooperative-use/legacy broad API boundary.
- Editor commands gather metadata and choose exactly one config. Reference edits preserve text outside membership, retain unsaved buffer changes, check document/external revisions, and retry/copy a reference after file failure without registering again. Search sends the validated nonempty explicit list. Lifecycle controls now call pause/resume, and Open Manager requests a one-use browser ticket through bearer authentication; long-lived credentials are never placed in the URL. The extension invokes the shared detached Windows launcher and reuses `client-token` rather than killing the host on disposal.
- REST and MCP share mode, source IDs, language/path, limit and vector-weight semantics. Explicit empty IDs were already fail-closed in the shared service and remain covered. Lexical mode no longer calls query embedding; its zero vector satisfies the fixed native ABI. P3 owns deferred tokenizer construction and actual missing-model host verification. SourceStatus/SearchMode string JSON serialization fixes the concrete editor/API wire-format mismatch.

Executed scoped checks: **21 managed tests passed, 0 failed/skipped** and **38 extension tests passed, 0 failed/skipped**, including TypeScript compilation. Coverage includes pre-metadata SQLite migration, duplicate/overlapping roots, stale metadata revisions, explicit project moves, two distinct local project configs sharing a global source, explicit cross-project local reference, invalid/version/empty/mismatch/stale configurations, unchanged file bytes/conflicts, MCP parameter parity, lexical with an unavailable embedding implementation, dirty buffers, cancellation, multi-root/empty-window target selection and membership-only retry after save failure. These are automated contract/editor-adapter checks; they do not claim a live VS Code desktop session or native provider release certification.

Retained run: `artifacts/runs/p2-contracts/manifest.json`, with P2 source hashes, TRX/log hashes, exact commands, HEAD and dirty-shared-checkout qualification. Manifest SHA-256 at capture: `12E0DE0CF52710BCB6B81B666C0381F2B8F5B48F330714F3A59C4978A7F18D73`. Final combined source/package provenance remains P4's responsibility. Later source changes require fresh evidence rather than reusing this manifest as a final release certificate.

## P2 final integration evidence — October 16, 2026

The website export/save and combined configuration round-trip boxes are now closed using the parent's executed browser run. The actual manager-produced file is retained at `artifacts/runs/p3-web/255ef99cd9844ea58b01958992d82efe/chosen project/.localrag.json`; `docs/project-configuration/examples/valid-browser-export.json` is a byte-exact fixture (SHA-256 `131B2A76E2057B06DF107006D07E50146D06354D5F899ACC41648E0729D84A2F`). The new automated round-trip test parses that file, reconstructs equivalent hand-authored JSON, adds/removes a reference through the production editor membership adapter, verifies identical solution/instance/membership semantics and preserves surrounding bytes. All eight good/bad fixtures independently passed the published draft-2020-12 schema expectations using installed Ajv 8.20.0. A padded overlength name exposed a parser/schema mismatch and was fixed with a shared negative fixture.

Final scoped outcome: **22 managed tests passed, zero failed/skipped** and **42 extension tests passed, zero failed/skipped**, including TypeScript compilation. The additional managed test uses the official MCP SDK over actual Streamable HTTP against the production in-process host and a unique real Weaviate collection. An agent given the explicit project file initializes MCP and directly calls `rag_search`; it does not call `tools/list`, `rag_list_sources`, or a workspace/catalog discovery handshake. The result belongs to exactly the declared source and matches REST for language/path/limit options. Five invalid/empty/mismatched/stale configurations stop before any MCP search, explicit raw empty IDs return no results, and raw unknown IDs produce a tool error. Lexical succeeds with embedding files deliberately missing. This proves transport/config behavior against deterministic seeded real-provider rows; P1 still owns native release and full provider quality/performance certification.

A final lifecycle parity review found that editor trees were only displaying transient status. The editor now merges `/sources` with `/lifecycle`, displays Pausing/Resuming/paused-not-searched, blocks configured unavailable sources with their IDs, and offers Retry resume for a degraded Resuming source. Focused-window polling updates state every five seconds with one request in flight, stops on disposal, and reconnects to the shared host without spawning hosts during polling. The matching helper/state tests pass. The menu test's extra EOF blank line is removed and `git diff --check` on that file passes.

Actual VS Code desktop execution remains **unverified**. Automatic approval review rejected the combined command intended to author and run an isolated extension-host test via hidden `Start-Process code.cmd` with isolated user/extension directories, a multi-root fixture and an invalid backend origin preventing host startup. The tool supplied only `blocked by policy`, without a more specific reason. The entire command was rejected before execution; no desktop harness/editor was created by that call. The parent instructed no retry with split commands or another executable. `artifacts/runs/p2-final/vscode-desktop-unavailable.json` records this boundary; adapter tests and real browser/MCP checks are not represented as desktop evidence.

Final scoped manifest: `artifacts/runs/p2-final/manifest.json`, SHA-256 `A7C2828CFDABAA9BAD223EE71D35B43981DBE32C9C087B23146E04567F54D0A6`. It records current P2 source hashes, actual browser fixture/screenshot and transport outcome hashes, and these execution artifacts:

| Artifact | SHA-256 |
| --- | --- |
| `p2-transport-contracts.trx` | `59E40646A5D4A96EB72F34BFC5934F8F8900F061114388C7E205F1F6354EA71C` |
| `extension-tests.txt` | `5FEDC5DD5C0B28F2452291C557AB2CCF134B9E7B32899FA833B77DC4F87866EA` |
| `schema-validation.json` | `09752CD6843ABF6AEBA50D5BA53409E424F3D0D9C713A563DE762524171AF0F9` |

The one remaining P2 checkbox explicitly depends on P1 native/provider release evidence. Do not close it from the scoped transport pass alone. Final whole-product source/package provenance remains P4's responsibility.

## Subsequent integration corrections

The final token-sharing correction and 46-test extension run supersede the earlier 42-test manifest above; see [P4 integration evidence](P4-EVIDENCE.md#independent-integration-review). The later VSCE package-scope repair has its own manifest and clean packaging proof, recorded in [candidate evidence](P4-EVIDENCE.md#recoverable-candidate-inputs). Neither intermediate manifest is the final paired release artifact. Actual desktop execution and final package gates retain their explicit boundaries.

P2's final provider-contract dependency is now satisfied by executed actual LanceDB and Weaviate retrieval/filter/alpha outcomes, plus the real MCP transport pass. All P2-specific checklist items are checked. The earlier dependency-pending text above is historical; this does not close P1's normal installation/distribution gates or P3's actual paired desktop/browser acceptance.
