"use strict";
(function (root) {
    const normalizeRoot = value => value.trim().replaceAll("/", "\\").replace(/\\+$/, "").toLowerCase();
    function createEditor(send) {
        let generation = 0, target = null, revision = null;
        return {
            invalidate() { generation++; target = null; revision = null; },
            canSave(projectRoot) { return target !== null && normalizeRoot(target) === normalizeRoot(projectRoot); },
            async load(projectRoot) {
                const current = ++generation; target = null; revision = null;
                const snapshot = await send("read", { projectRoot });
                if (current !== generation) return null;
                target = projectRoot; revision = snapshot.revision;
                return snapshot;
            },
            async save(projectRoot, content) {
                if (target === null || normalizeRoot(target) !== normalizeRoot(projectRoot)) throw Error("Load checklist settings for this project before saving.");
                const current = ++generation;
                const snapshot = await send("save", { projectRoot: target, content, expectedRevision: revision });
                if (current !== generation) return null;
                revision = snapshot.revision;
                return snapshot;
            }
        };
    }
    function configurationFromFields(fields) {
        const filenameKinds = Object.create(null);
        for (const [pattern, kind] of fields.rows) {
            if (!pattern.trim() || !kind.trim()) throw Error("Each category row needs a filename pattern and category. Remove unused rows.");
            if (Object.hasOwn(filenameKinds, pattern.trim())) throw Error("Filename patterns must be unique.");
            filenameKinds[pattern.trim()] = kind.trim();
        }
        const lines = value => value.split(/\r?\n/).map(line => line.trim()).filter(Boolean);
        return {
            schemaVersion: 1, workspaceType: fields.workspaceType.trim(), filenameKinds,
            useDefaultFilenameKinds: fields.useDefaults,
            checklistInclude: fields.includeMode === "all" ? null : lines(fields.includes),
            checklistExclude: lines(fields.excludes)
        };
    }
    const model = { createEditor, configurationFromFields };
    if (typeof module !== "undefined" && module.exports) module.exports = model;
    else root.LocalGhostWorkConfiguration = model;
})(globalThis);
