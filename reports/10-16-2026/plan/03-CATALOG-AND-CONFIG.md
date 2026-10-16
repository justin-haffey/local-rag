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

- [ ] Publish a JSON Schema and matching good/bad examples; require version, nonblank solution name, description string, instance ID and distinct nonblank source IDs. Reuse actual source-ID validation rather than assuming all historical IDs are UUIDs.
- [ ] Bound solution/source names to 120 characters and descriptions to 2,000 characters; trim names, keep descriptions plain text and reject empty names. Allow duplicate catalog names but disambiguate by ID and root in management views.
- [ ] Treat missing file as “project not configured,” malformed/unknown-version file as a repairable error, and an empty array as “no selected knowledge bases.” None should trigger a broad search in the new clients.
- [ ] Validate the complete explicit list against the configured instance before project search. Unknown/deleted IDs or instance mismatch block project search with a correction action; do not resolve automatically by a similar name or root.
- [ ] Retain unavailable/paused source references and show their state. Any search over a selected subset must say which sources could not contribute; do not silently replace them with other sources.
- [ ] Do not include tokens, shell commands, source absolute paths, provider settings, arbitrary remote endpoints, includes, inheritance or environment interpolation in version one.

## Catalog implementation

- [ ] Extend `SourceRecord` and SQLite schema additively with description, scope intent (`local`/`global`), optional owning-project root for local organization, and metadata revision. Retain IDs, canonical roots, chunks and provider fingerprints.
- [ ] Default existing descriptions to empty; retain names and data. Classify legacy scope as unclassified until explicitly assigned; do not infer the owner from a folder basename. Existing retrieval remains compatible during this metadata migration.
- [ ] Offer a migration list to assign local/global and, for local, an explicit project root. Unclassified rows remain usable by explicit ID and are clearly labeled; new registrations require a scope choice.
- [ ] Add a shared metadata update operation with revision conflict handling. Name/description/scope changes must not re-embed content, alter provider identity or rewrite project files.
- [ ] Keep one root per source and existing duplicate/overlap rules. Registering an existing root offers editing or adding that source to the selected project config, rather than creating a duplicate.
- [ ] Default new registrations to local. Require the user to choose the intended project when no workspace is available; global selection is explicit.
- [ ] Keep project root association as advisory catalog metadata. Moving/renaming a project can update that association explicitly without changing source IDs. Do not add workspace credentials, client grants or ACL tables.

## VS Code and website file authoring

- [ ] Add compact Index Folder prompts for name, description, local/global and target project file. Preserve cancellation before host mutation. Standard input/choice prompts are sufficient for the basic release.
- [ ] Add “Use knowledge base in this project,” “Remove from project configuration,” “Edit knowledge base,” and “Open project configuration.” Removing a reference never removes the index.
- [ ] On registration success, add the returned stable ID once to the chosen file. If the file write fails, report “indexed; project configuration not saved” and allow retry/export without registering again.
- [ ] Use one deliberately selected config file per operation. Single-folder default is its root; multi-root workspaces require choosing a target root or an explicitly configured file. Never union all open roots or walk parent directories automatically.
- [ ] In an empty window, choose the project root explicitly. A saved `.code-workspace` can remember a config path in extension settings; the JSON contract remains the same. Do not require a workspace registry.
- [ ] Preserve unrelated fields/formatting during editor edits where possible. Use VS Code document edits for open buffers and conflict-checked atomic writes for closed files; detect unsaved edits, external modification and concurrent windows before replacing content.
- [ ] Treat invalid or unsupported-version config as read-only to tooling until repaired. Display the proposed reference change; never regenerate the entire file silently.
- [ ] Allow the website to export/copy the same JSON. Add an explicit “Save to project” action for a user-selected host project root, using revision checks and atomic writes. No background scanning or rewriting of other projects.
- [ ] Provide a brief agent instruction snippet: read the specified file, validate version/instance/source IDs, send those IDs on searches, and stop for configuration errors. Do not automatically edit AGENTS.md or agent prompts.

## Retrieval behavior and parity

- [ ] Make REST and MCP expose the same search mode, source IDs, language/path filters, result limits and alpha semantics through the existing shared search service. Append optional MCP parameters without breaking old query/sourceIds/limit calls.
- [ ] Implement source-array semantics explicitly: omitted IDs preserve the existing legacy broad-search contract; an explicitly supplied empty array means no sources. Update tests and release notes for clients that previously relied on empty meaning all.
- [ ] Config-aware editor/website flows always supply a nonempty validated list or make no search request. Document that a caller ignoring the file can still use the broad legacy API: the file is a usage convention, not backend enforcement.
- [ ] Preserve lifecycle/profile visibility filtering in all retrieval paths. Do not make paused, rebuilding or inconsistent data visible just because its ID appears in a config.
- [ ] Remove unconditional query embedding from lexical-only search. Verify lexical retrieval with embeddings unavailable, while vector/hybrid continue reporting model dependencies correctly; indexing still requires embeddings.
- [ ] Keep list/status/chunk APIs available through the existing authentication model. Config-aware clients scope their displayed results and follow chunk IDs returned by their selected-source search; no new per-workspace chunk authorization is promised.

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

- [ ] Two projects select distinct local sources and deliberately share one global source. Their config-aware searches use exactly their declared IDs; selecting a local source from another project remains possible by explicit choice.
- [ ] Hand-authored and extension-authored configs behave identically; website export/save round-trips through the same schema fixtures.
- [ ] Missing, empty, malformed, unknown-version, wrong-instance and stale-ID cases never fall back to all sources in config-aware clients.
- [ ] Rename/description/scope edits retain IDs and perform zero re-embedding. Existing data survives schema migration.
- [ ] Multi-root selection, project moves, unsaved buffers, concurrent edits, cancelled registration and index-success/file-failure produce recoverable, tested results.
- [ ] MCP/REST parity and lexical-without-query-embedding tests pass against shared service contracts, with real provider release evidence supplied by P1.
