"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { createEditor, configurationFromFields } = require("../LocalRag.Host/wwwroot/work-configuration.js");
const fields = values => ({ workspaceType: "creative", useDefaults: true, includeMode: "all", includes: "", excludes: "", rows: [], ...values });
test("all, empty selection, exclusions and custom order remain explicit", () => {
    assert.equal(configurationFromFields(fields()).checklistInclude, null);
    assert.deepEqual(configurationFromFields(fields({ includeMode: "selected" })).checklistInclude, []);
    const config = configurationFromFields(fields({ includeMode: "selected", includes: "TODO.md\nplans/**/*.md\n", excludes: "drafts/**", useDefaults: false, rows: [["SHOT-*.md", "shot"], ["*.md", "document"]] }));
    assert.deepEqual(config.checklistInclude, ["TODO.md", "plans/**/*.md"]);
    assert.deepEqual(config.checklistExclude, ["drafts/**"]);
    assert.deepEqual(Object.keys(config.filenameKinds), ["SHOT-*.md", "*.md"]);
    assert.equal(config.useDefaultFilenameKinds, false);
    assert.throws(() => configurationFromFields(fields({ rows: [["", "task"]] })), /Each category/);
    assert.throws(() => configurationFromFields(fields({ rows: [["*.md", "a"], ["*.md", "b"]] })), /unique/);
});
test("saving requires a loaded exact project and uses the last acknowledged revision", async () => {
    const calls = [];
    const editor = createEditor(async (action, body) => { calls.push([action, body]); return { revision: action === "read" ? "r1" : "r2" }; });
    await assert.rejects(editor.save("C:/one", "{}"), /Load/);
    await editor.load("C:/one");
    await assert.rejects(editor.save("C:/two", "{}"), /Load/);
    await editor.save("c:\\one", "first"); await editor.save("C:/one", "second");
    assert.equal(calls[1][1].expectedRevision, "r1"); assert.equal(calls[2][1].expectedRevision, "r2");
    assert.equal(calls[1][1].projectRoot, "C:/one");
});
test("late load or save completion cannot revive an invalidated project/session", async () => {
    let finish;
    const editor = createEditor(() => new Promise(resolve => { finish = resolve; }));
    const loading = editor.load("C:/one"); editor.invalidate(); finish({ revision: "old" });
    assert.equal(await loading, null); assert.equal(editor.canSave("C:/one"), false);
    const loaded = editor.load("C:/one"); finish({ revision: "r1" }); await loaded;
    const saving = editor.save("C:/one", "draft"); editor.invalidate(); finish({ revision: "r2" });
    assert.equal(await saving, null); assert.equal(editor.canSave("C:/one"), false);
});
test("conflict leaves the loaded revision intact rather than silently accepting a newer file", async () => {
    const revisions = [];
    const editor = createEditor(async (action, body) => {
        if (action === "read") return { revision: "r1" };
        revisions.push(body.expectedRevision); throw Error("conflict");
    });
    await editor.load("C:/one");
    await assert.rejects(editor.save("C:/one", "draft"), /conflict/);
    await assert.rejects(editor.save("C:/one", "draft"), /conflict/);
    assert.deepEqual(revisions, ["r1", "r1"]);
});
