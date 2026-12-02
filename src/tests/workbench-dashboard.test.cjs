"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { groupTasks, taskTree, loadSnapshot } = require("../LocalRag.Host/wwwroot/workbench-dashboard.js");
const task = (id, values = {}) => ({ itemId: id, sourceId: "s1", documentId: "doc1", relativePath: "TASKS.md", listId: "list1", listName: "Launch", title: id, fileHash: "hash1", checked: false, parentItemId: "doc1", ...values });
const sources = [{ sourceId: "s1", queryVisible: true, completedGeneration: 7 }];
const page = (items, values = {}) => ({ items, total: items.length, complete: true, hasMore: false, sources, ...values });

test("same-name lists remain distinct across list IDs, files, and sources", () => {
    const groups = groupTasks([task("a"), task("b", { listId: "list2" }), task("c", { documentId: "doc2" }), task("d", { sourceId: "s2" })]);
    assert.equal(groups.length, 4);
    assert.equal(new Set(groups.map(group => group.key)).size, 4);
});
test("nested tasks stay with the parent list, criteria count, documents do not", () => {
    const items = [task("child", { parentItemId: "parent", listId: "nested", checked: true, kind: "criterion" }), task("parent"), task("document", { checked: null })];
    const groups = groupTasks(items);
    assert.equal(groups.length, 1);
    assert.equal(groups[0].checked, 1);
    assert.equal(groups[0].tasks.length, 2);
    assert.deepEqual(taskTree(groups[0].tasks).map(({ item, depth }) => [item.itemId, depth]), [["parent", 0], ["child", 1]]);
});
test("missing ancestors and cycles retain every task once without recursion failure", () => {
    const items = [task("a", { parentItemId: "b" }), task("b", { parentItemId: "a" }), task("orphan", { parentItemId: "missing" })];
    assert.equal(taskTree(items).length, 3);
    const chain = Array.from({ length: 100 }, (_, index) => task(String(index), { parentItemId: String(index - 1) }));
    assert.equal(taskTree(chain).length, 100);
    assert.ok(taskTree(chain).every(row => row.depth <= 8));
});
test("literal hostile titles remain data in the projection", () => {
    const title = '<img src=x onerror="globalThis.injected=true">';
    assert.equal(groupTasks([task("a", { title })])[0].tasks[0].title, title);
    assert.equal(globalThis.injected, undefined);
});
test("snapshot combines stable pages and preserves partial coverage", async () => {
    const offsets = [];
    const result = await loadSnapshot(async offset => { offsets.push(offset); return offset === 0 ? page([task("a")], { total: 2, hasMore: true, complete: false }) : page([task("b")], { total: 2 }); }, () => true, sources);
    assert.deepEqual(offsets, [0, 1]);
    assert.equal(result.items.length, 2); assert.equal(result.complete, false); assert.equal(result.limited, false);
});
test("obsolete scope stops accumulation without returning old project data", async () => {
    const result = await loadSnapshot(async () => page([task("a")]), () => false, sources);
    assert.equal(result, null);
});
test("source generation change, document hash change and duplicates fail closed", async () => {
    await assert.rejects(loadSnapshot(async () => page([task("a")], { sources: [{ ...sources[0], completedGeneration: 8 }] }), () => true, sources), /workspace changed/);
    await assert.rejects(loadSnapshot(async offset => offset ? page([task("b", { fileHash: "changed" })], { total: 2 }) : page([task("a")], { total: 2, hasMore: true }), () => true, sources), /ambiguous identities/);
    await assert.rejects(loadSnapshot(async offset => page([task("a")], { total: 2, hasMore: !offset }), () => true, sources), /ambiguous identities/);
});
test("bound is explicit and a broken empty page cannot loop indefinitely", async () => {
    const result = await loadSnapshot(async () => page([task("a"), task("b")], { total: 3, hasMore: true }), () => true, sources, 2);
    assert.equal(result.limited, true); assert.equal(result.total, 3);
    await assert.rejects(loadSnapshot(async () => page([], { total: 2, hasMore: true }), () => true, sources), /empty work page/);
});

test("configuration changes between overview and pages or between pages reject the snapshot", async () => {
    await assert.rejects(loadSnapshot(async () => page([task("a")], { workConfigurationFingerprint: "new" }), () => true, sources, 2000, "old"), /checklist rules/);
    await assert.rejects(loadSnapshot(async offset => page([task(offset ? "b" : "a")], { total: 2, hasMore: !offset, workConfigurationFingerprint: offset ? "new" : "old" }), () => true, sources, 2000, "old"), /checklist rules/);
    const snapshot = await loadSnapshot(async () => page([task("a")], { workConfigurationFingerprint: "same" }), () => true, sources, 2000, "same");
    assert.equal(snapshot.items.length, 1);
    assert.equal(snapshot.workConfigurationFingerprint, "same");
});
