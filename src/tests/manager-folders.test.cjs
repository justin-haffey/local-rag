"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { createPicker } = require("../LocalRag.Host/wwwroot/manager-folders.js");
const listing = current => ({ current, parent: null, drives: [], directories: [] });
function fixture(load) {
    const shown = [], committed = [];
    return { shown, committed, picker: createPicker({ load, show: value => shown.push(value), commit: (...value) => committed.push(value) }) };
}
test("selection commits to the field that opened the picker, never a previous field", async () => {
    const { picker, committed } = fixture(async path => listing(path));
    await picker.open("source", "C:\\Source"); picker.close();
    await picker.open("workspace", "C:\\Project");
    assert.equal(picker.select(), true);
    assert.deepEqual(committed, [["workspace", "C:\\Project"]]);
    assert.equal(picker.select(), false);
});
test("cancel and typed-but-unopened paths cannot commit a stale directory", async () => {
    const { picker, committed } = fixture(async path => listing(path));
    await picker.open("field", "C:\\First"); picker.invalidate();
    assert.equal(picker.select(), false);
    await picker.navigate("C:\\Second"); picker.close();
    assert.equal(picker.select(), false); assert.deepEqual(committed, []);
});
test("older navigation and close/reopen responses never replace the active listing", async () => {
    const pending = new Map();
    const { picker, shown, committed } = fixture(path => new Promise(resolve => pending.set(path, resolve)));
    const old = picker.open("source", "old");
    const fresh = picker.open("workspace", "fresh");
    pending.get("fresh")(listing("fresh")); await fresh;
    pending.get("old")(listing("old")); await old;
    assert.equal(shown.at(-1).listing.current, "fresh");
    picker.select(); assert.deepEqual(committed, [["workspace", "fresh"]]);
    const first = picker.open("field", "first"), second = picker.navigate("second");
    pending.get("second")(listing("second")); await second;
    pending.get("first")(listing("first")); await first;
    assert.equal(shown.at(-1).listing.current, "second");
});
test("failed navigation clears selection and permits recovery through drives", async () => {
    const { picker, shown, committed } = fixture(async path => { if (path === "bad") throw Error("Access denied"); return listing(path || null); });
    await picker.open("field", "C:\\First"); await picker.navigate("bad");
    assert.equal(picker.select(), false); assert.equal(shown.at(-1).error, "Access denied");
    await picker.navigate(""); assert.equal(picker.select(), false);
    await picker.navigate("C:\\Recovered"); picker.select();
    assert.deepEqual(committed, [["field", "C:\\Recovered"]]);
});
test("empty fields use the preferred root but typed paths and Drives retain their meaning", async () => {
    const paths = [];
    const picker = createPicker({ defaultPath: "C:\\Users\\justin\\Source\\Organizations\\Ghostworx\\", load: async path => { paths.push(path); return listing(path); }, show() {}, commit() {} });
    await picker.open("field", "  ");
    await picker.open("field", " C:\\Explicit ");
    await picker.navigate("");
    assert.deepEqual(paths, ["C:\\Users\\justin\\Source\\Organizations\\Ghostworx\\", "C:\\Explicit", ""]);
});
test("401 requests inline sign-in and a successful retry retains the original target", async () => {
    let authenticated = false;
    const { picker, shown, committed } = fixture(async path => { if (!authenticated) throw Object.assign(Error("Session expired"), { status: 401 }); return listing(path); });
    await picker.open("project", "C:\\Project");
    assert.equal(shown.at(-1).requiresSignIn, true); assert.equal(picker.select(), false);
    authenticated = true; await picker.navigate("C:\\Project");
    picker.select(); assert.deepEqual(committed, [["project", "C:\\Project"]]);
});
test("ordinary directory failures do not request sign-in", async () => {
    const { picker, shown } = fixture(async () => { throw Object.assign(Error("Folder missing"), { status: 404 }); });
    await picker.open("project", "C:\\Missing");
    assert.equal(shown.at(-1).requiresSignIn, false);
});
test("sign-in retry preserves explicit drive-roots navigation instead of falling back to the default", async () => {
    let authenticated = false;
    const paths = [];
    const picker = createPicker({ defaultPath: "C:\\Preferred", load: async path => { paths.push(path); if (!authenticated) throw Object.assign(Error("Sign in"), { status: 401 }); return listing(path || null); }, show() {}, commit() {} });
    await picker.open("field", ""); await picker.navigate("");
    authenticated = true; await picker.retry();
    assert.deepEqual(paths, ["C:\\Preferred", "", ""]);
    assert.equal(picker.select(), false);
});
