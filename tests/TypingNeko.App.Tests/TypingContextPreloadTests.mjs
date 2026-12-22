import assert from "node:assert/strict";
import test from "node:test";
import { isPracticeInputEnabled, preloadReusableContexts } from "../../src/TypingNeko.App/wwwroot/js/TypingContextPreload.mjs";

test("preload keeps readiness closed until saved context has been applied", async () => {
    const cache = new Map();
    let resolveLoad;
    let ready = false;
    let readyNotified = false;
    const preload = preloadReusableContexts({
        load: () => new Promise(resolve => { resolveLoad = resolve; }),
        cache,
        isCurrent: () => true,
        beforeReady: () => { ready = true; },
        markReady: async () => { readyNotified = true; }
    });

    assert.equal(ready, false);
    assert.equal(readyNotified, false);
    assert.equal(isPracticeInputEnabled({ contextsReady: false }), false);
    resolveLoad([{
        vocabularyEntryId: "entry-1",
        result: { status: "available", contexts: [{ sentence: "A saved context." }] }
    }]);
    await preload;

    assert.equal(cache.get("entry-1").contexts[0].sentence, "A saved context.");
    assert.equal(ready, true);
    assert.equal(readyNotified, true);
    assert.equal(isPracticeInputEnabled({ contextsReady: true }), true);
});

test("preload failure still releases readiness for the normal reveal-time fallback", async () => {
    let ready = false;
    let readyNotified = false;
    const completed = await preloadReusableContexts({
        load: async () => { throw new Error("transient database circuit error"); },
        cache: new Map(),
        isCurrent: () => true,
        beforeReady: () => { ready = true; },
        markReady: async () => { readyNotified = true; }
    });

    assert.equal(completed, true);
    assert.equal(ready, true);
    assert.equal(readyNotified, true);
    assert.equal(isPracticeInputEnabled({ contextsReady: true }), true);
});

test("stale sessions do not publish preload results or mark themselves ready", async () => {
    const cache = new Map();
    let ready = false;
    let readyNotified = false;
    const completed = await preloadReusableContexts({
        load: async () => [{ vocabularyEntryId: "entry-stale", result: { contexts: [] } }],
        cache,
        isCurrent: () => false,
        beforeReady: () => { ready = true; },
        markReady: async () => { readyNotified = true; }
    });

    assert.equal(completed, false);
    assert.equal(cache.size, 0);
    assert.equal(ready, false);
    assert.equal(readyNotified, false);
});
