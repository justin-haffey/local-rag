(function (root, factory) {
    const api = factory();
    if (typeof module === "object" && module.exports) module.exports = api;
    else root.LocalGhostProjectFolders = api;
})(typeof globalThis !== "undefined" ? globalThis : this, () => {
    "use strict";
    function normalize(folders) {
        if (!Array.isArray(folders) || folders.length > 64) throw Error("Choose at most 64 indexed folders.");
        const result = [];
        for (const value of folders) {
            if (typeof value !== "string" || !value.trim() || value.length > 512) throw Error("Folder paths must contain 1–512 characters.");
            const folder = value.replaceAll("\\", "/");
            if (folder.split("/").some(segment => !segment.trim() || segment === "." || segment === ".." || /[. ]$/.test(segment) || /[\x00-\x1f<>:"|?*]/.test(segment) || /^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(?:\.|$)/i.test(segment)))
                throw Error("Choose child folders inside this project; absolute roots, traversal and wildcards are not allowed.");
            const lower = folder.toLowerCase();
            if (result.some(other => other.toLowerCase() === lower || other.toLowerCase().startsWith(lower + "/") || lower.startsWith(other.toLowerCase() + "/")))
                throw Error("Indexed folders must be distinct and must not overlap.");
            result.push(folder);
        }
        return result;
    }
    function relative(root, input) {
        const project = root.replaceAll("\\", "/").replace(/\/+$/, ""), path = input.replaceAll("\\", "/");
        const value = path.toLowerCase().startsWith(project.toLowerCase() + "/") ? path.slice(project.length + 1) : path;
        return normalize([value])[0];
    }
    function upgrade(text, instanceId, projectRoot, catalog) {
        const config = text.trim() ? JSON.parse(text) : { solution: { name: projectRoot.replace(/[\\/]+$/, "").split(/[\\/]/).pop() || "My project", description: "" }, instanceId, knowledgeBases: [] };
        if (config.schemaVersion === 2) { normalize(config.indexedFolders); return config; }
        if (config.schemaVersion !== undefined && config.schemaVersion !== 1) throw Error("Unsupported configuration version.");
        const references = config.knowledgeBases || [];
        if (references.some(reference => !catalog.some(source => source.sourceId === reference.sourceId))) throw Error("Repair unknown source references before enabling indexed folders.");
        return { ...config, schemaVersion: 2, knowledgeBases: references.filter(reference => catalog.find(source => source.sourceId === reference.sourceId).scope === "global"), indexedFolders: [] };
    }
    function browsePath(root, input) {
        const project = root.replaceAll("\\", "/").replace(/\/+$/, "");
        if (!project || !(/^[a-z]:\//i.test(project) || project.startsWith("/"))) throw Error("Choose and read an absolute project folder first.");
        if (!input.trim() || input.replaceAll("\\", "/").replace(/\/+$/, "").toLowerCase() === project.toLowerCase()) return project;
        return project + "/" + relative(project, input);
    }
    async function scopeWithGlobals(projectRoot, globalIds, sources, readProject, validateProject) {
        const saved = await readProject(projectRoot);
        if (saved.content) await validateProject(saved.content, projectRoot);
        const config = saved.content ? JSON.parse(saved.content) : null;
        if (config?.schemaVersion === 2) {
            normalize(config.indexedFolders);
            config.knowledgeBases = [...new Set([...config.knowledgeBases.map(reference => reference.sourceId), ...globalIds])].map(sourceId => ({ sourceId }));
            return { projectRoot, projectConfiguration: JSON.stringify(config) };
        }
        const canonical = value => value.replaceAll("\\", "/").replace(/\/+$/, "").toLowerCase();
        return { projectRoot, sourceIds: [...sources.filter(source => source.scope === "local" && canonical(source.owningProjectRoot || "") === canonical(projectRoot)).map(source => source.sourceId), ...globalIds] };
    }
    return { normalize, relative, upgrade, browsePath, scopeWithGlobals };
});
