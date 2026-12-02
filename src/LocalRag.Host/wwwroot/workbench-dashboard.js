"use strict";
// Pure projection shared by the dashboard and its bounded fixture checks.
(function (root) {
    function groupTasks(items) {
        const groups = new Map(), seen = new Set();
        const byId = new Map(items.map(item => [item.itemId, item]));
        for (const item of items) {
            if (typeof item.checked !== "boolean" || seen.has(item.itemId)) continue;
            seen.add(item.itemId);
            let ancestor = item;
            const ancestry = new Set([item.itemId]);
            while (byId.has(ancestor.parentItemId)) {
                const parent = byId.get(ancestor.parentItemId);
                if (typeof parent.checked !== "boolean" || parent.sourceId !== item.sourceId || parent.documentId !== item.documentId || ancestry.has(parent.itemId)) break;
                ancestry.add(parent.itemId); ancestor = parent;
            }
            const key = JSON.stringify([item.sourceId, item.documentId, ancestor.listId || null]);
            if (!groups.has(key)) groups.set(key, { key, name: ancestor.listName || "Tasks", sourceId: item.sourceId, relativePath: item.relativePath, headingPath: ancestor.headingPath, tasks: [], checked: 0 });
            const group = groups.get(key); group.tasks.push(item); if (item.checked) group.checked++;
        }
        return [...groups.values()].sort((a, b) => a.relativePath.localeCompare(b.relativePath) || a.name.localeCompare(b.name) || a.key.localeCompare(b.key));
    }
    function taskTree(tasks) {
        const byId = new Map(tasks.map(item => [item.itemId, item])), children = new Map(), roots = [];
        for (const item of tasks) {
            if (item.parentItemId !== item.itemId && byId.has(item.parentItemId)) {
                if (!children.has(item.parentItemId)) children.set(item.parentItemId, []);
                children.get(item.parentItemId).push(item);
            } else roots.push(item);
        }
        // Every task stays visible, including malformed cycles and missing ancestors.
        const result = [], visited = new Set();
        function visit(item, depth) {
            if (visited.has(item.itemId)) return;
            visited.add(item.itemId); result.push({ item, depth: Math.min(depth, 8) });
            if (depth < 64) for (const child of children.get(item.itemId) || []) visit(child, depth + 1);
        }
        roots.forEach(item => visit(item, 0)); tasks.forEach(item => visit(item, 0));
        return result;
    }
    function sourceSignature(sources) {
        return JSON.stringify([...(sources || [])].sort((a, b) => a.sourceId.localeCompare(b.sourceId)));
    }
    async function loadSnapshot(fetchPage, isCurrent, expectedSources, maxItems = 2000, expectedConfigurationFingerprint) {
        const items = [], ids = new Set(), hashes = new Map();
        const signature = sourceSignature(expectedSources);
        let total = null, complete = true, hasMore = false;
        do {
            const page = await fetchPage(items.length);
            if (!isCurrent()) return null;
            if (page.workConfigurationFingerprint !== expectedConfigurationFingerprint || sourceSignature(page.sources) !== signature || (total !== null && total !== page.total)) throw Error("The workspace changed while loading its lists, including its checklist rules. Refresh to load a consistent view.");
            total = page.total; complete = complete && page.complete; hasMore = page.hasMore;
            for (const item of page.items || []) {
                const key = JSON.stringify([item.sourceId, item.documentId]);
                if (ids.has(item.itemId) || (hashes.has(key) && hashes.get(key) !== item.fileHash)) throw Error("Work changed or contains ambiguous identities. Refresh and check source diagnostics.");
                ids.add(item.itemId); hashes.set(key, item.fileHash); items.push(item);
            }
            if (hasMore && !page.items?.length) throw Error("The host returned an empty work page. Refresh to try again.");
        } while (hasMore && items.length < maxItems);
        return { items, total, complete, limited: hasMore, workConfigurationFingerprint: expectedConfigurationFingerprint };
    }
    const model = { groupTasks, taskTree, loadSnapshot };
    if (typeof module !== "undefined" && module.exports) module.exports = model;
    else root.LocalRagDashboard = model;
})(globalThis);
