# Explicit project configuration

Choose one project root and create `.localrag.json` as UTF-8 strict JSON. The [schema](localrag.schema.json) and [examples](examples/) define version one. VS Code supplies schema completion for this filename. The manager exports the same contract; its explicit Save to project operation accepts one host project root and an expected file revision.

```json
{
  "schemaVersion": 1,
  "solution": { "name": "Customer Portal", "description": "Source and engineering references." },
  "instanceId": "5b91d028-3978-4f40-8b78-b15dbecfb41b",
  "knowledgeBases": [ { "sourceId": "replace-with-an-actual-catalog-source-id" } ]
}
```

Copy the real installation identity and source IDs from the manager or authenticated `GET /api/v1/catalog`. The illustrated IDs do not bind another installation. Source IDs are opaque nonblank strings: historical IDs need not be UUIDs. The public catalog identifier lives in the host data directory as `catalog-instance.id`; it is separate from installation ownership proof and authentication secrets. Keep it when backing up or moving an installation. An instance mismatch requires explicit rebinding of references, never a similar-name/root match.

Names are trimmed and contain 1–120 characters; descriptions are plain text of at most 2,000 characters. Metadata labels, scope and owning project root stay in the catalog. The project file contains no source paths, provider options, tokens, commands, endpoints, includes, inheritance or environment interpolation. Unknown properties and duplicate JSON properties are repairable errors; tooling keeps those files read-only. Do not put a `$schema` property in the v1 file; the editor associates the external schema by filename.

A missing file means project not configured. An empty array is a valid file with no selected knowledge bases, so project search stops. Malformed JSON, unsupported versions, wrong installation IDs and deleted/unknown IDs block searches with a repair action. Paused/unavailable references remain in the file and are shown with current status; unavailable selections cannot silently expand to other sources. Global scope never implicitly adds a source to a project. Local scope is advisory organization: another project may deliberately reference that source by ID.

VS Code commands: **Index Folder**, **Use Knowledge Base in This Project**, **Remove from Project Configuration**, **Edit Knowledge Base**, **Open Project Configuration**. Index prompts collect folder metadata and the selected config before registration. A repeated registration uses the existing stable ID. A successful index remains registered if saving its reference fails; the error offers a reference copy or retry. Reference removal leaves indexed data intact. Metadata edits retain the ID/profile/chunks and queue no indexing work. Legacy rows are labeled `unclassified`; use Edit Knowledge Base or the manager migration list to explicitly assign local/global and an owning project root for local scope.

A single-folder workspace defaults to that root. Multi-root windows choose exactly one root, and empty windows explicitly choose a project directory. A saved `.code-workspace` can set `localRag.projectConfigurationPath` to an absolute `.localrag.json` path. No parent walking, workspace-root union or automatic project discovery occurs. Moving a project changes only the selected file location; explicitly edit the source's advisory owning project root if needed.

Editor edits replace only the membership array and preserve surrounding text and existing unsaved changes. Open buffers receive a proposed change and version/external-revision check; the user saves the buffer. Closed files use host-side SHA-256 revision checks, a cooperating-writer sidecar lock and an atomic temporary-file replacement. A stale revision or invalid existing file stops the write. Re-read before retrying after an external edit. The host and editor do not scan or rewrite other projects.

Agent instruction snippet (copy into an explicitly chosen prompt; tooling does not edit AGENTS.md):

> Read the explicitly specified `.localrag.json`. Require schemaVersion 1, a valid solution and catalog instanceId, and distinct nonblank source IDs. Validate the complete list against the configured Local RAG installation before searching. Stop for missing/invalid files, instance mismatch, stale IDs, or an empty selection. Call `rag_search` with exactly the declared `sourceIds`; preserve the requested mode, limit, alpha and language/path filters. Report selected sources that cannot contribute. Follow chunk IDs returned from that scoped search. Do not discover alternate projects or substitute sources automatically.

`rag_search(query, sourceIds?, limit?, mode?, alpha?, language?, pathPrefix?)` and REST `/api/v1/search` share the service contract. Omitted source IDs retain legacy broad retrieval. Explicit `[]` means no sources and never all sources (release behavior clarification). Lexical mode skips query embedding; the native ABI receives a fixed zero vector that lexical retrieval ignores. Vector/hybrid and all indexing still depend on the configured embedding model. Alpha is vector weight in hybrid mode; lexical/vector modes fix it to 0/1. Limits are 1–50, language up to 64 characters and source-relative path prefix up to 512 characters.

This file is a cooperative usage convention. A caller ignoring it may still invoke the legacy broad API, list/status/chunk APIs use existing local authentication, and local/global metadata provides no access control, grants or revocation. Context display and chunk copy in config-aware clients follow their selected search results.
