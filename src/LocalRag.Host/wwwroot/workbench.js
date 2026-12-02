"use strict";
(() => {
    const tabs = Array.from(document.querySelectorAll('[role="tab"][data-panel]'));
    let activePanel = "overview", activeScope = null, workOverview = null, offset = 0;
    let requestGeneration = 0, busy = false, detailGeneration = 0;
    const pageSize = 30;
    const globalSelection = new Set();
    document.querySelector("[data-copy-work-example]")?.addEventListener("click", () => run(() => copyText($("workConventionsExample").textContent, "Work conventions example")));
    document.querySelector("[data-copy-work-schema]")?.addEventListener("click", () => run(() => copyText($("workConventionsSchema").textContent, "Work conventions schema")));
    const expandedLists = new Set();
    let projectCardsSignature = null, dashboardSignature = null, mutationInFlight = false;
    const projectName = root => root.replace(/[\\/]+$/, "").split(/[\\/]/).pop() || root;
    function restoreDashboardFocus(container, key) {
        if (key) [...container.querySelectorAll("[data-dashboard-focus]")].find(node => node.dataset.dashboardFocus === key)?.focus({ preventScroll: true });
    }
    const normalRoot = value => value.trim().replaceAll("/", "\\").replace(/[\\]+$/, "").toLowerCase();
    const el = (tag, text, className) => { const node = document.createElement(tag); if (text !== undefined && text !== null) node.textContent = String(text); if (className) node.className = className; return node; };
    const friendly = value => String(value || "unknown").replaceAll("_", " ").replaceAll("-", " ");
    function setTab(panel, focus = false, updateHash = true) {
        if (!tabs.some(tab => tab.dataset.panel === panel)) panel = "overview";
        activePanel = panel;
        for (const tab of tabs) {
            const selected = tab.dataset.panel === panel;
            tab.setAttribute("aria-selected", String(selected)); tab.tabIndex = selected ? 0 : -1;
            $(tab.dataset.panel).hidden = !selected;
            if (selected && focus) tab.focus();
        }
        $("workspaceContext").hidden = !["overview", "work"].includes(panel);
        if (updateHash && !location.hash.startsWith("#ticket=")) history.replaceState(null, "", `${location.pathname}${location.search}#${panel}`);
        if (panel === "work" && activeScope && !busy) run(() => refreshWork(false));
    }
    for (const tab of tabs) {
        tab.addEventListener("click", () => setTab(tab.dataset.panel));
        tab.addEventListener("keydown", event => {
            let index = tabs.indexOf(tab);
            if (event.key === "ArrowRight") index = (index + 1) % tabs.length;
            else if (event.key === "ArrowLeft") index = (index + tabs.length - 1) % tabs.length;
            else if (event.key === "Home") index = 0;
            else if (event.key === "End") index = tabs.length - 1;
            else return;
            event.preventDefault(); setTab(tabs[index].dataset.panel, true);
        });
    }
    document.querySelectorAll("[data-tab-target]").forEach(control => control.addEventListener("click", () => setTab(control.dataset.tabTarget, true)));
    window.addEventListener("hashchange", () => { if (!location.hash.startsWith("#ticket=")) setTab(location.hash.slice(1), false, false); });
    document.addEventListener("localrag:session-required", () => {
        if (!activeScope && !$("picker").open) setTab("system", false);
        $("freshness").textContent = "Sign in to connect to your local workspace.";
    });
    document.addEventListener("localrag:signed-out", () => {
        requestGeneration++; activeScope = null; workOverview = null; expandedLists.clear(); projectCardsSignature = null; $("dashboardProjects").replaceChildren(); clearWork("Sign in and choose a project to load work."); setTab("system");
    });
    function updateCatalogContext() {
        const roots = [...new Set(catalog.filter(source => source.scope === "local" && source.owningProjectRoot).map(source => source.owningProjectRoot))].sort();
        $("workProjects").replaceChildren(...roots.map(root => { const option = el("option"); option.value = root; return option; }));
        drawProjectCards(roots);
        const globalSources = catalog.filter(source => source.scope === "global");
        const existing = new Set(globalSources.map(source => source.sourceId));
        for (const id of globalSelection) if (!existing.has(id)) globalSelection.delete(id);
        $("workGlobals").replaceChildren(el("legend", "Optional global references"));
        if (!globalSources.length) $("workGlobals").append(el("p", "No global references are registered.", "muted"));
        for (const source of globalSources) {
            const label = el("label", null, "inline-label"), check = el("input"); check.type = "checkbox"; check.checked = globalSelection.has(source.sourceId); check.disabled = $("workUseConfig").checked;
            check.addEventListener("change", () => { check.checked ? globalSelection.add(source.sourceId) : globalSelection.delete(source.sourceId); invalidateScope("Source selection changed. Open workspace to apply it."); });
            label.append(check, el("span", source.displayName)); $("workGlobals").append(label);
        }
        updateSearchSelection();
    }
    function drawProjectCards(roots) {
        const signature = JSON.stringify([roots, activeScope?.projectRoot, catalog.filter(source => source.scope === "local").map(source => [source.sourceId, source.owningProjectRoot])]);
        if (signature === projectCardsSignature) return;
        projectCardsSignature = signature;
        const focusKey = $("dashboardProjects").contains(document.activeElement) ? document.activeElement.dataset.dashboardFocus : null;
        $("dashboardProjects").replaceChildren();
        for (const root of roots) {
            const selected = activeScope && normalRoot(activeScope.projectRoot) === normalRoot(root);
            const sources = catalog.filter(source => source.scope === "local" && normalRoot(source.owningProjectRoot || "") === normalRoot(root));
            const card = button("", async () => {
                invalidateScope("Loading project lists…"); expandedLists.clear(); globalSelection.clear();
                $("workProject").value = root; $("workUseConfig").checked = false; activeScope = { projectRoot: root };
                updateCatalogContext(); await refreshWork(true);
            });
            card.className = `project-card${selected ? " selected" : ""}`; card.setAttribute("aria-pressed", String(Boolean(selected)));
            card.dataset.dashboardFocus = `project:${root}`;
            card.append(el("span", selected ? "Selected project" : "Open project →", "eyebrow"), el("strong", projectName(root)), el("small", root, "project-path"), el("span", `${sources.length} local knowledge base${sources.length === 1 ? "" : "s"}`, "muted"));
            $("dashboardProjects").append(card);
        }
        restoreDashboardFocus($("dashboardProjects"), focusKey);
    }
    function updateSearchSelection() {
        const selected = catalog.filter(source => chosen.has(source.sourceId));
        $("searchSelection").textContent = selected.length ? `Selected knowledge bases: ${selected.map(source => source.displayName).join(", ")}.` : "No knowledge bases selected. Choose sources in Knowledge bases, or select another search scope.";
    }
    document.addEventListener("localrag:catalog", event => {
        updateCatalogContext();
        if (event.detail?.system?.provider && event.detail.system.provider !== "LanceDb") {
            clearWork("Work views currently require LanceDB. Search and knowledge-base management remain available in their tabs.");
            $("overviewEmpty").hidden = true;
            $("workspaceType").textContent = "LanceDB required";
            return;
        }
        if (activeScope && !busy && !mutationInFlight && ["overview", "work"].includes(activePanel) && !$("workDetail").open) run(() => refreshWork(true));
    });
    document.addEventListener("localrag:selection", updateSearchSelection);
    document.addEventListener("localrag:work-configuration-saved", event => {
        if (activeScope && normalRoot(event.detail.projectRoot) === normalRoot(activeScope.projectRoot))
            invalidateScope("Checklist rules saved. Open workspace to load the new selection.");
    });
    $("workUseConfig").addEventListener("change", () => { updateCatalogContext(); invalidateScope("Source selection changed. Open workspace to apply it."); });
    $("workProject").addEventListener("input", () => { if (activeScope && normalRoot($("workProject").value) !== normalRoot(activeScope.projectRoot)) invalidateScope("Project selection changed. Open workspace to load it."); });
    function invalidateScope(message) {
        requestGeneration++; activeScope = null; workOverview = null; busy = false; offset = 0;
        expandedLists.clear();
        $("workRefresh").disabled = false; $("workDetail").close(); clearWork(message); notice(message);
    }
    async function readScope() {
        const projectRoot = $("workProject").value.trim();
        if (!projectRoot) throw Error("Choose a project folder first.");
        const scope = { projectRoot };
        if ($("workUseConfig").checked) {
            if (!$("config").value.trim() || !readTarget || normalRoot(readTarget) !== normalRoot(projectRoot)) throw Error("Read this same project in the Project tab before using its configuration for work.");
            scope.projectConfiguration = $("config").value;
        } else if (globalSelection.size) {
            return LocalGhostProjectFolders.scopeWithGlobals(projectRoot, [...globalSelection], catalog,
                root => api("/api/v1/project-config/read", { projectRoot: root }),
                (content, root) => api("/api/v1/project-config/validate", { content, projectRoot: root }));
        }
        return scope;
    }
    function clearWork(message) {
        dashboardSignature = null; projectCardsSignature = null;
        $("dashboardDrilldown").hidden = true; $("dashboardLists").replaceChildren(); $("dashboardStatus").textContent = message;
        $("dashboardProjects").querySelectorAll("button").forEach(card => { card.classList.remove("selected"); card.setAttribute("aria-pressed", "false"); });
        $("overviewMetrics").replaceChildren(); $("overviewBody").hidden = true; $("overviewEmpty").hidden = false;
        $("workItems").replaceChildren(el("p", message, "empty-state")); $("workSummary").textContent = message; $("workFreshness").textContent = message;
        $("workPrevious").disabled = true; $("workNext").disabled = true; $("workPage").textContent = ""; $("workspaceType").textContent = "No project selected";
    }
    $("workScopeForm").addEventListener("submit", event => { event.preventDefault(); run(async () => {
        const generation = ++requestGeneration;
        const signature = JSON.stringify([$("workProject").value, $("workUseConfig").checked, $("config").value, [...globalSelection]]);
        const scope = await readScope();
        if (generation !== requestGeneration || signature !== JSON.stringify([$("workProject").value, $("workUseConfig").checked, $("config").value, [...globalSelection]])) return;
        activeScope = scope; offset = 0; workOverview = null;
        expandedLists.clear(); updateCatalogContext();
        clearWork("Loading the selected workspace…"); $("workDetail").close();
        await refreshWork(true);
    }, event.submitter); });
    function filterRequest() {
        const form = Object.fromEntries(new FormData($("workFilters")));
        return { ...activeScope, ...Object.fromEntries(Object.entries(form).filter(([, value]) => value.trim()).map(([key, value]) => [key, value.trim()])), offset, limit: pageSize };
    }
    async function refreshWork(includeOverview = true) {
        if (!activeScope) throw Error("Choose a project and open its workspace first.");
        const generation = ++requestGeneration, scope = { ...activeScope };
        busy = true; $("workRefresh").disabled = true;
        $("dashboardLists").setAttribute("aria-busy", "true");
        try {
            const [overview, items] = await Promise.all([includeOverview || !workOverview ? api("/api/v1/work/overview", scope) : Promise.resolve(workOverview), api("/api/v1/work/items", filterRequest())]);
            if (generation !== requestGeneration) return;
            if (overview.workConfigurationFingerprint !== items.workConfigurationFingerprint) throw Error("Checklist rules changed while loading. Refresh to load a consistent view.");
            workOverview = overview; drawOverview(overview); drawWork(items);
            if (includeOverview || !$("dashboardLists").childElementCount) {
                $("dashboardDrilldown").hidden = false; $("dashboardStatus").textContent = "Loading project → lists → tasks…";
                const snapshot = await LocalRagDashboard.loadSnapshot(pageOffset => api("/api/v1/work/items", { ...scope, offset: pageOffset, limit: 100 }), () => generation === requestGeneration, overview.sources, 2000, overview.workConfigurationFingerprint);
                if (!snapshot || generation !== requestGeneration) return;
                drawDashboard(snapshot);
            }
        } catch (error) {
            if (generation === requestGeneration) {
                $("workFreshness").textContent = `Work unavailable. ${error.message}`;
                $("workSummary").textContent = `Work unavailable. ${error.message}`;
                $("workItems").replaceChildren(el("p", "No current work is shown. Resolve the issue and refresh.", "empty-state"));
                $("overviewMetrics").replaceChildren(); $("overviewBody").hidden = true; $("overviewEmpty").hidden = true;
                $("workPrevious").disabled = true; $("workNext").disabled = true;
                dashboardSignature = null; $("dashboardLists").replaceChildren(); $("dashboardStatus").textContent = `Lists unavailable. ${error.message}`;
            }
            throw error;
        } finally { if (generation === requestGeneration) { busy = false; $("workRefresh").disabled = false; $("dashboardLists").setAttribute("aria-busy", "false"); } }
    }
    function drawDashboard(snapshot) {
        const groups = LocalRagDashboard.groupTasks(snapshot.items), byId = new Map(snapshot.items.map(item => [item.itemId, item]));
        $("dashboardTitle").textContent = `${projectName(activeScope.projectRoot)} · Task lists`;
        $("dashboardBreadcrumb").textContent = `${projectName(activeScope.projectRoot)} → Lists → Tasks`;
        $("dashboardStatus").textContent = `${groups.length} list${groups.length === 1 ? "" : "s"} with checkbox items. Expand a list to work through its tasks. ${snapshot.limited ? `Showing lists from the first ${snapshot.items.length} of ${snapshot.total} indexed items; list totals below cover loaded tasks only. Use Work filters for the rest. ` : ""}${!snapshot.complete ? "Partial index: unavailable sources are excluded. " : ""}Checked records completion in Markdown, not verification or approval.`;
        const signature = JSON.stringify([activeScope, snapshot]);
        if (signature === dashboardSignature) return;
        dashboardSignature = signature;
        const focusKey = $("dashboardLists").contains(document.activeElement) ? document.activeElement.dataset.dashboardFocus : null;
        $("dashboardLists").replaceChildren();
        if (!groups.length) $("dashboardLists").append(el("p", snapshot.limited ? "No checkbox tasks in this loaded portion. Use Work filters to find other items." : "No task lists yet. Add Markdown checkboxes to a project source, or explore its documents in Work.", "empty-state"));
        for (const group of groups) {
            const card = el("details", null, "task-list-card"), summary = el("summary"), heading = el("div", null, "list-card-heading");
            summary.dataset.dashboardFocus = `list:${group.key}`;
            card.open = expandedLists.has(group.key);
            card.addEventListener("toggle", () => { if (card.isConnected) card.open ? expandedLists.add(group.key) : expandedLists.delete(group.key); });
            heading.append(el("strong", group.name), el("span", `${group.tasks.length - group.checked} open · ${group.checked}/${group.tasks.length} checked${snapshot.limited ? " (loaded)" : ""}`, "list-progress-label"));
            const source = catalog.find(source => source.sourceId === group.sourceId);
            const progress = el("progress"); progress.max = group.tasks.length; progress.value = group.checked; progress.setAttribute("aria-label", `${group.name}: ${group.checked} of ${group.tasks.length} loaded tasks checked`);
            summary.append(heading, el("small", `${source?.displayName || group.sourceId} · ${group.relativePath}${group.headingPath ? " · " + group.headingPath : ""}`, "list-source"), progress);
            card.append(summary);
            const tasks = el("ul", null, "dashboard-tasks");
            for (const { item, depth } of LocalRagDashboard.taskTree(group.tasks)) {
                const row = el("li", null, `dashboard-task${item.checked ? " is-checked" : ""}`); row.style.setProperty("--task-depth", Math.min(depth, 3));
                const check = el("input"); check.type = "checkbox"; check.checked = item.checked; check.disabled = !item.canToggle;
                check.dataset.dashboardFocus = `check:${item.itemId}`;
                check.setAttribute("aria-label", `${item.checked ? "Reopen" : "Complete"} ${item.title}`);
                check.addEventListener("change", () => run(() => toggleItem(item, check, snapshot.workConfigurationFingerprint)));
                const body = el("div"), title = button(item.title, () => openDetail(item.itemId)); title.className = "work-title";
                title.dataset.dashboardFocus = `task:${item.itemId}`;
                body.append(title, el("small", `${item.listName && item.listName !== group.name ? item.listName + " · " : ""}${friendly(item.kind)} · line ${item.startLine}`, "list-source"));
                if (item.parentItemId && item.parentItemId !== item.documentId && !group.tasks.some(task => task.itemId === item.parentItemId)) {
                    const parent = byId.get(item.parentItemId), link = button(parent ? `Within: ${parent.title}` : "View parent context", () => openDetail(item.parentItemId)); link.className = "parent-context"; link.dataset.dashboardFocus = `parent:${item.itemId}`; body.append(link);
                }
                row.append(check, body); tasks.append(row);
            }
            card.append(tasks); $("dashboardLists").append(card);
        }
        restoreDashboardFocus($("dashboardLists"), focusKey);
        updateCatalogContext();
    }
    function drawOverview(data) {
        const totals = data.totals || {};
        $("workspaceType").textContent = friendly(data.workspaceType || "workspace");
        $("workFreshness").textContent = `${data.complete ? "Current indexed workspace" : "Partial workspace — unavailable sources are excluded from these counts"}. ${data.generatedUtc ? "Refreshed " + new Date(data.generatedUtc).toLocaleTimeString() + "." : ""}`;
        $("overviewEmpty").hidden = (totals.documents || 0) > 0 || (data.sources || []).length > 0;
        $("overviewBody").hidden = false;
        $("overviewMetrics").replaceChildren();
        for (const [label, value, description, accent] of [["Open tasks", totals.unchecked, "Unchecked task items", true], ["Checked tasks", totals.checked, "Completion declared in Markdown", false], ["Documents", totals.documents, "Indexed project context", false], ["Named lists", totals.lists, "Work grouped by its source", false]]) {
            const card = el("div", null, `metric${accent ? " accent" : ""}`); card.append(el("span", label, "metric-label"), el("strong", value ?? 0, "metric-value"), el("span", description, "metric-description")); $("overviewMetrics").append(card);
        }
        drawAttention("attentionBlocked", data.attention?.blocked || [], "No explicitly blocked work in the current index.");
        drawAttention("attentionReview", data.attention?.review || [], "No work currently marked for review.");
        drawAttention("attentionVerification", data.attention?.verification || [], "No verification work listed in the current index.");
        drawGroups("overviewKinds", data.byKind || []); drawGroups("overviewLists", data.byList || []);
        $("workKinds").replaceChildren(...(data.byKind || []).map(group => { const option = el("option"); option.value = group.name; return option; }));
        $("workSources").replaceChildren();
        for (const source of data.sources || []) {
            const card = el("article"); card.append(el("strong", source.displayName || source.sourceId), el("p", `${source.queryVisible ? "Included" : "Excluded"} · ${source.status}${source.reason ? " · " + source.reason : ""}`), el("small", source.lastSuccessfulIndexUtc ? `Last indexed ${new Date(source.lastSuccessfulIndexUtc).toLocaleString()}` : "No successful index yet")); $("workSources").append(card);
        }
        if (!(data.sources || []).length) $("workSources").append(el("p", "This project has no selected local knowledge bases. Associate a source with this project in Knowledge bases.", "muted"));
        if ((data.byFile || []).length) { const files = el("details"); files.append(el("summary", "Work by source file")); for (const group of data.byFile) files.append(groupRow(group)); $("workSources").append(files); }
        $("workDiagnostics").replaceChildren();
        for (const diagnostic of data.diagnostics || []) $("workDiagnostics").append(el("p", `${diagnostic.relativePath ? diagnostic.relativePath + (diagnostic.line ? ":" + diagnostic.line : "") + " · " : ""}${diagnostic.message} (${diagnostic.code})`, "diagnostic"));
    }
    function drawAttention(id, items, empty) {
        $(id).replaceChildren();
        if (!items.length) { $(id).append(el("p", empty, "attention-empty")); return; }
        for (const item of items) {
            const control = button(item.title, () => openDetail(item.itemId)); control.className = "attention-link"; control.append(el("small", `${item.relativePath}${item.listName ? " / " + item.listName : ""}`)); $(id).append(control);
        }
    }
    function groupRow(group) { const row = el("div", null, "group-row"), label = el("span", friendly(group.name)); label.append(el("small", `${group.unchecked || 0} open · ${group.checked || 0} checked`, "group-detail")); row.append(label, el("strong", group.count || 0)); return row; }
    function drawGroups(id, groups) { $(id).replaceChildren(); if (!groups.length) $(id).append(el("p", "Nothing indexed here yet.", "muted")); for (const group of groups) $(id).append(groupRow(group)); }
    function drawWork(data) {
        const items = data.items || [], total = data.total || 0;
        const pageItems = new Map(items.map(item => [item.itemId, item]));
        let previousFile = null;
        $("workItems").replaceChildren();
        $("workSummary").textContent = `${total} matching item${total === 1 ? "" : "s"}${data.complete ? "" : " · Partial index; some sources are unavailable"}`;
        if (!items.length) $("workItems").append(el("p", data.complete ? "No work matches these filters. Try another kind, list, or search phrase." : "No matching work is currently available. Check source coverage in Overview.", "empty-state"));
        for (const item of items) {
            const fileKey = `${item.sourceId}/${item.relativePath}`;
            if (fileKey !== previousFile) {
                const source = catalog.find(source => source.sourceId === item.sourceId), heading = el("div", null, "work-file-heading");
                heading.append(el("strong", item.relativePath), el("span", source?.displayName || item.sourceId));
                $("workItems").append(heading); previousFile = fileKey;
            }
            const row = el("div", null, `work-row${item.checked === true ? " is-checked" : ""}`);
            let parent = pageItems.get(item.parentItemId), depth = 0;
            const ancestors = new Set([item.itemId]);
            while (parent && parent.itemId !== item.documentId && !ancestors.has(parent.itemId)) { depth++; ancestors.add(parent.itemId); parent = pageItems.get(parent.parentItemId); }
            if (depth) row.classList.add(`depth-${Math.min(depth, 3)}`);
            if (typeof item.checked === "boolean") {
                const check = el("input", null, "work-check"); check.type = "checkbox"; check.checked = item.checked; check.disabled = !item.canToggle; check.setAttribute("aria-label", `${item.checked ? "Reopen" : "Complete"} ${item.title}`); check.title = item.canToggle ? "Update this checkbox in the source file" : "This item cannot be edited from its current indexed state";
                check.addEventListener("change", () => run(() => toggleItem(item, check, data.workConfigurationFingerprint))); row.append(check);
            } else row.append(el("span", "▤", "document-mark"));
            const body = el("div"), title = button(item.title, () => openDetail(item.itemId)); title.className = "work-title";
            const context = el("div", null, "work-context"); context.append(el("span", `${item.relativePath}:${item.startLine}`), el("span", friendly(item.kind)));
            if (item.headingPath) context.append(el("span", item.headingPath, "heading-breadcrumb"));
            if (item.listName && !item.headingPath?.endsWith(item.listName)) context.append(el("span", item.listName));
            if (item.parentItemId && item.parentItemId !== item.documentId) {
                const immediateParent = pageItems.get(item.parentItemId), parentLink = button(immediateParent ? `Within: ${immediateParent.title}` : "View parent context", () => openDetail(item.parentItemId));
                parentLink.className = "parent-context"; context.append(parentLink);
            }
            body.append(title, context); const state = el("span", friendly(item.state), "work-state"); state.dataset.state = item.state || "unknown"; row.append(body, state); $("workItems").append(row);
        }
        $("workPrevious").disabled = offset === 0; $("workNext").disabled = !data.hasMore;
        $("workPage").textContent = total ? `${offset + 1}–${offset + items.length} of ${total}` : "0 items";
    }
    async function toggleItem(item, check, configurationFingerprint) {
        if (mutationInFlight) { check.checked = item.checked; return; }
        mutationInFlight = true;
        const target = check.checked, scope = { ...activeScope }, generation = requestGeneration; check.disabled = true;
        try {
            await api("/api/v1/work/check", { ...scope, itemId: item.itemId, expectedFileHash: item.fileHash, checked: target, expectedWorkConfigurationFingerprint: configurationFingerprint });
            if (generation !== requestGeneration) return;
            notice("Markdown checkbox updated. Waiting for the index to refresh…"); await refreshWork(true);
        } catch (error) { if (generation === requestGeneration) { check.checked = item.checked; check.disabled = !item.canToggle; throw error; } }
        finally { mutationInFlight = false; }
    }
    async function openDetail(itemId) {
        if (!activeScope) return;
        const generation = ++detailGeneration, scopeGeneration = requestGeneration;
        $("workDetailTitle").textContent = "Loading work context…"; $("workDetailMeta").replaceChildren(); $("workDetailRelationships").replaceChildren(); $("workDetailContent").textContent = ""; $("workDetailActions").replaceChildren(); $("workDetailDocument").textContent = "";
        if (!$("workDetail").open) $("workDetail").showModal();
        try {
            const data = await api("/api/v1/work/item", { ...activeScope, itemId });
            if (generation !== detailGeneration || scopeGeneration !== requestGeneration) return;
            const item = data.item; if (!item) throw Error("This item is no longer available. Refresh the work list.");
            $("workDetailTitle").textContent = item.title;
            for (const label of [friendly(item.kind), friendly(item.state), item.listName, item.explicitId].filter(Boolean)) $("workDetailMeta").append(el("span", label, "badge"));
            const declared = [item.lifecycle ? `Lifecycle: ${item.lifecycle}` : null, item.verification ? `Verification declaration: ${typeof item.verification === "object" ? JSON.stringify(item.verification) : item.verification}` : null, item.approval ? `Approval declaration: ${typeof item.approval === "object" ? JSON.stringify(item.approval) : item.approval}` : null].filter(Boolean);
            declared.forEach(text => $("workDetailRelationships").append(el("p", text)));
            for (const relation of item.relationships || []) {
                const paragraph = el("p", `${friendly(relation.type)}: ${relation.target}${relation.resolvedItemId ? "" : " (unresolved reference)"}`);
                if (relation.resolvedItemId) paragraph.append(button("Open related item", () => openDetail(relation.resolvedItemId)));
                $("workDetailRelationships").append(paragraph);
            }
            if ((data.relatedItems || []).length) { const list = el("details"); list.append(el("summary", "Related work")); for (const related of data.relatedItems) list.append(button(related.title, () => openDetail(related.itemId))); $("workDetailRelationships").append(list); }
            drawDocumentOutline(data.document, item.itemId);
            $("workDetailContent").textContent = data.content || "No source passage available.";
            $("workDetailDocument").textContent = JSON.stringify(data.document, null, 2);
            const source = catalog.find(source => source.sourceId === item.sourceId), location = `${source?.canonicalRootPath || item.sourceId}\\${item.relativePath}:${item.startLine}`;
            $("workDetailActions").append(button("Copy location", () => copyText(location, "Work location")), button("Copy context", () => copyText(`${location}\n\n${data.content || ""}`, "Work context")));
            if (source) { const link = el("a", "Open in editor"); link.href = LocalRagManagerLinks.editorFileUri(source.canonicalRootPath, item.relativePath, item.startLine); $("workDetailActions").append(link); }
        } catch (error) { if (generation === detailGeneration) $("workDetailTitle").textContent = error.message; }
    }
    function drawDocumentOutline(document, selectedId) {
        const items = document?.items || [];
        if (!items.length) return;
        const outline = el("details", null, "document-outline"); outline.open = true; outline.append(el("summary", "Document outline"));
        const byId = new Map(items.map(item => [item.itemId, item]));
        const children = new Map();
        for (const item of items) {
            const parent = item.parentItemId && item.parentItemId !== item.itemId && byId.has(item.parentItemId) ? item.parentItemId : null;
            if (!children.has(parent)) children.set(parent, []);
            children.get(parent).push(item);
        }
        const visited = new Set(); let rendered = 0;
        function branch(parent, depth) {
            const list = el("ul");
            for (const item of children.get(parent) || []) {
                if (visited.has(item.itemId) || rendered >= 250) continue;
                visited.add(item.itemId); rendered++;
                const entry = el("li"), control = button(`${typeof item.checked === "boolean" ? (item.checked ? "☑ " : "☐ ") : ""}${item.title}`, () => openDetail(item.itemId));
                if (item.itemId === selectedId) control.setAttribute("aria-current", "true");
                entry.append(control);
                if (children.has(item.itemId) && depth < 16) entry.append(branch(item.itemId, depth + 1));
                list.append(entry);
            }
            return list;
        }
        outline.append(branch(null, 0));
        if (rendered < items.length) outline.append(el("p", `Showing ${rendered} of ${items.length} outline items. Open the source for the complete document.`, "muted"));
        $("workDetailRelationships").append(outline);
    }
    $("workDetailClose").addEventListener("click", () => { detailGeneration++; $("workDetail").close(); });
    $("workDetail").addEventListener("close", () => { detailGeneration++; });
    $("workFilters").addEventListener("submit", event => { event.preventDefault(); offset = 0; run(() => refreshWork(false), event.submitter); });
    $("workClearFilters").addEventListener("click", () => { $("workFilters").reset(); offset = 0; if (activeScope) run(() => refreshWork(false)); });
    $("workRefresh").addEventListener("click", () => run(() => refreshWork(true)));
    $("workPrevious").addEventListener("click", () => { offset = Math.max(0, offset - pageSize); run(() => refreshWork(false)); });
    $("workNext").addEventListener("click", () => { offset += pageSize; run(() => refreshWork(false)); });
    setTab(location.hash.startsWith("#ticket=") ? "overview" : location.hash.slice(1), false, false);
    updateCatalogContext();
})();
