"use strict";
(() => {
    const editor = LocalGhostWorkConfiguration.createEditor((action, body) => api(`/api/v1/work/configuration/${action}`, body));
    const form = $("checklistSettings"), status = $("checklistSettingsStatus"), rows = $("checklistCategoryRows");
    let busy = false, dirty = false, generation = 0;
    function update() {
        $("saveChecklistSettings").disabled = busy || !editor.canSave($("projectRoot").value);
        $("loadChecklistSettings").disabled = busy;
        $("checklistSettingsFields").disabled = busy || !editor.canSave($("projectRoot").value);
        $("checklistIncludes").disabled = $("checklistIncludeMode").value === "all";
        $("checklistIncludeHint").textContent = $("checklistIncludeMode").value === "all"
            ? "All eligible Markdown in the selected sources can supply work. Exclusions still apply."
            : $("checklistIncludes").value.trim() ? "Only matching files supply work. Exclusions take precedence." : "This empty list selects no work documents or checklist tasks.";
    }
    function changed() { dirty = true; status.textContent = "Unsaved checklist settings."; update(); }
    function addRow(pattern = "", kind = "") {
        const row = document.createElement("div"); row.className = "checklist-category-row";
        const patternLabel = document.createElement("label"); patternLabel.textContent = "Filename pattern";
        const patternInput = document.createElement("input"); patternInput.value = pattern; patternInput.maxLength = 120; patternInput.placeholder = "SHOT-*.md"; patternInput.dataset.pattern = ""; patternLabel.append(patternInput);
        const kindLabel = document.createElement("label"); kindLabel.textContent = "Category";
        const kindInput = document.createElement("input"); kindInput.value = kind; kindInput.maxLength = 80; kindInput.placeholder = "shot"; kindInput.dataset.kind = ""; kindLabel.append(kindInput);
        const actions = document.createElement("div"); actions.className = "action-row";
        actions.append(button("Move up", () => { if (row.previousElementSibling) { rows.insertBefore(row, row.previousElementSibling); changed(); } }),
            button("Move down", () => { if (row.nextElementSibling) { rows.insertBefore(row.nextElementSibling, row); changed(); } }),
            button("Remove rule", () => { row.remove(); changed(); }));
        row.append(patternLabel, kindLabel, actions); rows.append(row);
    }
    function render(snapshot) {
        const value = snapshot.configuration;
        $("checklistWorkspaceType").value = value.workspaceType;
        $("checklistUseDefaults").checked = value.useDefaultFilenameKinds !== false;
        $("checklistIncludeMode").value = value.checklistInclude == null ? "all" : "selected";
        $("checklistIncludes").value = (value.checklistInclude || []).join("\n");
        $("checklistExcludes").value = (value.checklistExclude || []).join("\n");
        rows.replaceChildren(); Object.entries(value.filenameKinds || {}).forEach(([pattern, kind]) => addRow(pattern, kind));
        dirty = false; update();
    }
    function invalidate(message) { generation++; editor.invalidate(); status.textContent = message; update(); }
    $("projectRoot").addEventListener("input", () => invalidate("Project changed. Load its checklist settings before saving; your draft remains visible."));
    $("projectRoot").addEventListener("change", () => { if (!editor.canSave($("projectRoot").value)) invalidate("Load checklist settings for the chosen project."); });
    document.addEventListener("localrag:signed-out", () => invalidate("Signed out. Sign in and reload checklist settings; your draft is preserved."));
    form.addEventListener("input", changed);
    $("checklistIncludeMode").addEventListener("change", changed);
    $("addChecklistCategory").addEventListener("click", () => { if (rows.children.length >= 100) { status.textContent = "At most 100 category rules are supported."; return; } addRow(); changed(); });
    $("loadChecklistSettings").addEventListener("click", async () => {
        if (busy || (dirty && !confirm("Discard the current checklist settings draft and load the chosen project?"))) return;
        const projectRoot = $("projectRoot").value.trim();
        if (!projectRoot) { status.textContent = "Choose a destination project folder first."; return; }
        const current = ++generation; busy = true; update(); status.textContent = "Loading checklist settings…";
        try {
            const snapshot = await editor.load(projectRoot);
            if (!snapshot || current !== generation) return;
            render(snapshot); status.textContent = snapshot.revision ? "Loaded .localrag-work.json. Changes apply after saving and refreshing work." : "No work configuration exists. Defaults loaded; Save creates .localrag-work.json.";
        } catch (error) { if (current === generation) status.textContent = error.message; }
        finally { busy = false; update(); }
    });
    form.addEventListener("submit", async event => {
        event.preventDefault(); if (busy) return;
        const current = ++generation, projectRoot = $("projectRoot").value.trim(); busy = true; update();
        try {
            const content = JSON.stringify(LocalGhostWorkConfiguration.configurationFromFields({
                workspaceType: $("checklistWorkspaceType").value, useDefaults: $("checklistUseDefaults").checked,
                includeMode: $("checklistIncludeMode").value, includes: $("checklistIncludes").value, excludes: $("checklistExcludes").value,
                rows: [...rows.children].map(row => [row.querySelector("[data-pattern]").value, row.querySelector("[data-kind]").value])
            }), null, 2) + "\n";
            status.textContent = "Saving checklist settings…";
            const snapshot = await editor.save(projectRoot, content);
            if (!snapshot || current !== generation) return;
            render(snapshot); status.textContent = "Saved .localrag-work.json. Open or refresh the workspace to use these rules. No reindex is needed.";
            document.dispatchEvent(new CustomEvent("localrag:work-configuration-saved", { detail: { projectRoot } }));
        } catch (error) { if (current === generation) status.textContent = `${error.message} Your draft is preserved.`; }
        finally { busy = false; update(); }
    });
    update();
})();
