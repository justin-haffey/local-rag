"use strict";
(() => {
    let preview = null, generation = 0;
    const state = () => JSON.stringify([$("projectRoot").value, $("config").value, revision, readTarget]);
    function invalidate() {
        generation++; preview = null; $("applyFolders").disabled = true;
        $("folderPlan").replaceChildren(); $("folderPlanStatus").textContent = "Preview the current folder selection before applying.";
    }
    function config() {
        const value = JSON.parse($("config").value);
        if (value.schemaVersion !== 2) throw Error("Choose Set up indexed folders first. Version one remains available in Configuration JSON.");
        value.indexedFolders = LocalGhostProjectFolders.normalize(value.indexedFolders);
        return value;
    }
    function write(value) {
        $("config").value = JSON.stringify(value, null, 2) + "\n";
        $("config").dispatchEvent(new Event("input", { bubbles: true }));
    }
    function draw() {
        $("indexedFolderList").replaceChildren();
        let value; try { value = config(); } catch { $("indexedFolderHint").textContent = "Set up indexed folders to create a version-two draft, or edit Configuration JSON below."; return; }
        $("indexedFolderHint").textContent = value.indexedFolders.length ? "Only these project folders will be indexed after Apply. Explicit global references are retained." : "No project folders selected. Applying will pause all local sources owned by this project.";
        for (const folder of value.indexedFolders) {
            const row = document.createElement("li"), label = document.createElement("span"); label.textContent = folder;
            const remove = button("Remove", () => { const next = config(); next.indexedFolders = next.indexedFolders.filter(path => path !== folder); write(next); });
            remove.setAttribute("aria-label", `Remove indexed folder ${folder}`); row.append(label, remove); $("indexedFolderList").append(row);
        }
    }
    function requireRead() {
        if (!readTarget || readTarget !== $("projectRoot").value) throw Error("Read the chosen project before editing or applying its indexed folders.");
    }
    $("setupFolders").onclick = () => run(async () => {
        requireRead();
        if ($("config").value.trim() && JSON.parse($("config").value).schemaVersion === 1)
            await api("/api/v1/project-config/validate", { content: $("config").value, projectRoot: $("projectRoot").value });
        write(LocalGhostProjectFolders.upgrade($("config").value, instanceId, $("projectRoot").value, catalog));
        notice("Version-two draft ready. Add child folders and preview; nothing has been applied or saved.");
    });
    $("addIndexedFolder").onclick = () => run(() => {
        requireRead(); const value = config();
        value.indexedFolders = LocalGhostProjectFolders.normalize([...value.indexedFolders, LocalGhostProjectFolders.relative($("projectRoot").value, $("indexedFolderInput").value)]);
        write(value); $("indexedFolderInput").value = "";
    });
    $("browseIndexedFolder").addEventListener("click", event => {
        try { requireRead(); $("indexedFolderInput").value = LocalGhostProjectFolders.browsePath($("projectRoot").value, $("indexedFolderInput").value); }
        catch (error) { event.stopImmediatePropagation(); notice(error.message); }
    }, true);
    $("projectRoot").addEventListener("input", invalidate);
    $("config").addEventListener("input", () => { invalidate(); draw(); });
    document.addEventListener("localrag:project-loaded", () => { invalidate(); draw(); });
    $("previewFolders").onclick = () => run(async () => {
        requireRead(); config(); invalidate(); const current = generation, snapshot = state();
        const request = { projectRoot: $("projectRoot").value, content: $("config").value, expectedRevision: revision };
        $("folderPlanStatus").textContent = "Checking folders and current source ownership…";
        try {
            const result = await api("/api/v1/project-config/folders/preview", request);
            if (current !== generation || snapshot !== state()) return;
            for (const action of result.actions) { const row = document.createElement("li"); row.textContent = `${action.action}: ${action.path}`; $("folderPlan").append(row); }
            $("folderPlanStatus").textContent = result.actions.length ? "Review these changes. Apply will also save .localrag.json; paused indexes are retained and original files stay intact." : "No source changes needed. Apply will save the reviewed configuration.";
            preview = { request, fingerprint: result.fingerprint, snapshot }; $("applyFolders").disabled = false;
        } catch (error) { if (current === generation) $("folderPlanStatus").textContent = error.message; throw error; }
    }, $("previewFolders"));
    $("applyFolders").onclick = () => run(async () => {
        if (!preview || preview.snapshot !== state()) { invalidate(); throw Error("Preview the current draft again before applying."); }
        const prepared = preview;
        const controls = [...$("project").querySelectorAll("input, textarea, button")].map(element => [element, element.disabled]);
        controls.forEach(([element]) => { element.disabled = true; });
        try {
            const result = await api("/api/v1/project-config/folders/apply", { ...prepared.request, previewFingerprint: prepared.fingerprint });
            revision = result.configuration.revision; $("config").value = result.configuration.content; invalidate(); draw();
            await refresh();
            notice("Indexed folders applied and .localrag.json saved. New or resumed sources appear after reconciliation finishes.");
        } catch (error) { invalidate(); $("folderPlanStatus").textContent = error.message; throw error; }
        finally { controls.forEach(([element, disabled]) => { element.disabled = disabled; }); $("applyFolders").disabled = true; }
    });
    draw();
})();
