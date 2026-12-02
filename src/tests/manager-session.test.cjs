"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { createSession } = require("../LocalRag.Host/wwwroot/manager-session.js");
const deferred = () => { let resolve; const promise = new Promise(done => { resolve = done; }); return { promise, resolve }; };
test("credentials are captured before protection refresh and success occurs after identity refresh", async () => {
    const gate = deferred(), entered = deferred(), events = [], sent = [];
    const session = createSession({ refreshProtection: async () => { events.push("csrf"); entered.resolve(); await gate.promise; }, authenticate: async value => { sent.push(value); events.push("login"); } });
    const form = { token: "original" }, pending = session.signIn(form, () => true, () => events.push("reset"));
    await entered.promise; form.token = "new-form"; gate.resolve(); await pending;
    assert.deepEqual(sent, [{ token: "original" }]); assert.deepEqual(events, ["csrf", "login", "csrf", "reset"]);
});
test("cancelling while protection loads prevents credential submission and reset", async () => {
    const gate = deferred(), entered = deferred(); let current = true, submits = 0, resets = 0;
    const session = createSession({ refreshProtection: async () => { entered.resolve(); await gate.promise; }, authenticate: async () => submits++ });
    const pending = session.signIn({ token: "old" }, () => current, () => resets++);
    await entered.promise; current = false; gate.resolve();
    assert.equal(await pending, false); assert.equal(submits, 0); assert.equal(resets, 0);
});
test("cancelled in-flight login cannot reset reopened fields and the new login waits for the old identity", async () => {
    const gate = deferred(), entered = deferred(), events = []; let oldCurrent = true;
    const session = createSession({ refreshProtection: async () => events.push("csrf"), authenticate: async payload => { events.push(payload.token); if (payload.token === "old") { entered.resolve(); await gate.promise; } } });
    const old = session.signIn({ token: "old" }, () => oldCurrent, () => events.push("old-reset"));
    await entered.promise; oldCurrent = false;
    const fresh = session.signIn({ token: "fresh" }, () => true, () => events.push("fresh-reset"));
    gate.resolve(); assert.equal(await old, false); assert.equal(await fresh, true);
    assert.deepEqual(events, ["csrf", "old", "csrf", "csrf", "fresh", "csrf", "fresh-reset"]);
});
test("failed sign-in does not prevent a later attempt", async () => {
    let attempts = 0;
    const session = createSession({ refreshProtection: async () => {}, authenticate: async () => { if (++attempts === 1) throw Error("Invalid token"); } });
    await assert.rejects(session.signIn({}, () => true, () => {}), /Invalid token/);
    assert.equal(await session.signIn({}, () => true, () => {}), true);
});
