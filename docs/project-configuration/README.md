# Project configuration and indexed folders

Choose one project root and create `.localrag.json` as UTF-8 strict JSON. The [schema](localrag.schema.json) and [examples](examples/) define both supported versions. Version one selects registered sources by ID. Version two declares which child folders belong in the project index. VS Code supplies schema completion for this filename. The manager exports the same contract; its explicit Save to project operation accepts one host project root and an expected file revision.

```json
{
  "schemaVersion": 1,
  "solution": { "name": "Customer Portal", "description": "Source and engineering references." },
  "instanceId": "5b91d028-3978-4f40-8b78-b15dbecfb41b",
  "knowledgeBases": [ { "sourceId": "replace-with-an-actual-catalog-source-id" } ]
}
```

Copy the real installation identity and source IDs from the manager or authenticated `GET /api/v1/catalog`. The illustrated IDs do not bind another installation. Source IDs are opaque nonblank strings: historical IDs need not be UUIDs. The public catalog identifier lives in the host data directory as `catalog-instance.id`; it is separate from installation ownership proof and authentication secrets. Keep it when backing up or moving an installation. An instance mismatch requires explicit rebinding of references, never a similar-name/root match.

## Index selected folders within one project

Version two keeps the workspace as the project identity and declares only the folders to index:

```json
{
  "schemaVersion": 2,
  "solution": { "name": "Customer Portal", "description": "Project plans and documentation" },
  "instanceId": "5b91d028-3978-4f40-8b78-b15dbecfb41b",
  "knowledgeBases": [],
  "indexedFolders": ["docs", ".swe"]
}
```

Use the installation's real instanceId. For a project at C:\Projects\Portal, this registers C:\Projects\Portal\docs and C:\Projects\Portal\.swe as separate local sources owned by C:\Projects\Portal. The rest of that workspace is not registered by this operation. Git ignore rules still apply within each source. The dashboard groups both sources under the same project.

In **Project**, choose and **Read chosen project**, select **Set up indexed folders**, then type a relative path or use **Browse folders…** and **Add folder**. Remove unwanted entries from the list, choose **Preview folder changes**, inspect the create/reuse/resume/pause actions, then choose **Apply folders and save**. The preview is bound to the draft, root, file revision and relevant catalog state; changes require a new preview.

- Paths are child directories relative to the project: no root '.', absolute paths, '..', globs, empty segments, device names or reparse points. Both slash styles are accepted; the UI writes forward slashes. Up to 64 folders, 512 characters each; duplicate/case-equivalent and nested overlapping declarations are rejected. Directories must exist.
- Version-two knowledgeBases entries are optional **global references** expressed as existing source IDs. Keep the required array empty when none are needed. Local folders are resolved by path and owning project; they are not duplicated in this array.
- Apply creates missing local sources, reuses existing source IDs, resumes selected paused/failed sources, and pauses omitted sources owned by this project. Pausing preserves their index and original files. Foreign/global/unclassified sources are not adopted or paused.
- Empty indexedFolders is deliberate: Apply pauses all local sources owned by the project. There is no fallback to indexing the workspace root. The project can still be opened by its root; no parent/root discovery is performed.
- Existing overlapping source registrations remain conflicts, even if paused. If the entire workspace is already indexed, remove that broad index explicitly in **Knowledge bases** before applying child folders. Removal preserves original files but deletes that source's index and leaves old v1 ID references needing repair.
- Saving or reading JSON alone does **not** apply changes. Manually edited folder declarations must be applied before missing sources can resolve. Repeated Apply preserves source IDs. Changes to declared paths do not silently rewrite version-one files.
- Catalog changes and the project-file write are separate operations. If Apply fails after completing actions, it reports completed actions; an interrupted action may have begun. Reload, inspect the catalog and preview again. No cross-store atomic rollback is promised.

Opening a project's work dashboard with default source scope honors a saved v2 file in that exact root. Explicit source/configuration requests retain their explicit meaning. Malformed saved project files fail closed. Version-one files retain the existing project-owned-local default Work scope unless explicitly selected. Work conventions remain in .localrag-work.json.

The bundled VS Code client understands v2 and asks the host to resolve sources using the chosen config directory. Its reference commands edit global references only for v2; manage local folder declarations through the Workbench (or edit the JSON and then apply there). Existing v1 commands remain supported. Older clients do not understand v2; they reject it rather than silently broadening selection.

API: POST /api/v1/project-config/folders/preview accepts projectRoot, content and expectedRevision. POST /api/v1/project-config/folders/apply accepts those same values plus previewFingerprint, with a same-origin authenticated browser cookie and antiforgery token. No read-only MCP tool applies lifecycle changes. Existing validate/search calls accept projectRoot for v2. Validation resolves the exact child roots and global IDs, and refuses missing/unowned/unapplied declarations.

Names are trimmed and contain 1–120 characters; descriptions are plain text of at most 2,000 characters. Source metadata labels, scope and owning project root stay in the catalog. Version one contains no source paths. Version two adds relative child-folder paths only. Neither version accepts provider options, tokens, commands, endpoints, inheritance or environment interpolation. Unknown properties and duplicate JSON properties are repairable errors; tooling keeps those files read-only. Do not put a `$schema` property in the v1 file; the editor associates the external schema by filename.

A missing file means project not configured. In version one, an empty knowledgeBases array means no selected sources. In version two, an empty indexedFolders array means no project folders; only explicitly listed global references can contribute. Search stops when the resolved selection is empty. Malformed JSON, unsupported versions, wrong installation IDs and deleted/unknown IDs block searches with a repair action. Paused/unavailable references remain in the file and are shown with current status; unavailable selections cannot silently expand to other sources. Global scope never implicitly adds a source to a project. Local scope is advisory organization: another project may deliberately reference that source by ID.

VS Code commands: **Index Folder**, **Use Knowledge Base in This Project**, **Remove from Project Configuration**, **Edit Knowledge Base**, **Open Project Configuration**. Index prompts collect folder metadata and the selected config before registration. A repeated registration uses the existing stable ID. A successful index remains registered if saving its reference fails; the error offers a reference copy or retry. Reference removal leaves indexed data intact. Metadata edits retain the ID/profile/chunks and queue no indexing work. Legacy rows are labeled `unclassified`; use Edit Knowledge Base or the manager migration list to explicitly assign local/global and an owning project root for local scope.

A single-folder workspace defaults to that root. Multi-root windows choose exactly one root, and empty windows explicitly choose a project directory. A saved `.code-workspace` can set `localRag.projectConfigurationPath` to an absolute `.localrag.json` path. No parent walking, workspace-root union or automatic project discovery occurs. Moving a project changes only the selected file location; explicitly edit the source's advisory owning project root if needed.

Editor edits replace only the membership array and preserve surrounding text and existing unsaved changes. Open buffers receive a proposed change and version/external-revision check; the user saves the buffer. Closed files use host-side SHA-256 revision checks, a cooperating-writer sidecar lock and an atomic temporary-file replacement. A stale revision or invalid existing file stops the write. Re-read before retrying after an external edit. The host and editor do not scan or rewrite other projects.

Agent instruction snippet (copy into an explicitly chosen prompt; tooling does not edit AGENTS.md):

> Read the explicitly specified `.localrag.json`. Require a supported schemaVersion, a valid solution and catalog instanceId, and distinct nonblank source IDs. For version two, pass the explicit projectRoot to the host project-config validation/search endpoints to resolve indexedFolders; the knowledgeBases IDs alone are not the complete selection. Validate the complete list against the configured Local RAG installation before searching. Stop for missing/invalid files, instance mismatch, stale IDs, or an empty selection. Call `rag_search` with exactly the declared `sourceIds`; preserve the requested mode, limit, alpha and language/path filters. Report selected sources that cannot contribute. Follow chunk IDs returned from that scoped search. Do not discover alternate projects or substitute sources automatically.

`rag_search(query, sourceIds?, limit?, mode?, alpha?, language?, pathPrefix?)` and REST `/api/v1/search` share the service contract. Omitted source IDs retain legacy broad retrieval. Explicit `[]` means no sources and never all sources (release behavior clarification). Lexical mode skips query embedding; the native ABI receives a fixed zero vector that lexical retrieval ignores. Vector/hybrid and all indexing still depend on the configured embedding model. Alpha is vector weight in hybrid mode; lexical/vector modes fix it to 0/1. Limits are 1–50, language up to 64 characters and source-relative path prefix up to 512 characters.

This file is a cooperative usage convention. A caller ignoring it may still invoke the legacy broad API, list/status/chunk APIs use existing local authentication, and local/global metadata provides no access control, grants or revocation. Context display and chunk copy in config-aware clients follow their selected search results.
