"use strict";
(function (root) {
    function createSession({ refreshProtection, authenticate }) {
        let queue = Promise.resolve();
        return {
            signIn(credentials, isCurrent, onSuccess) {
                // Capture submitted credentials before any asynchronous work. Never read a reopened form.
                const payload = { ...credentials };
                const attempt = queue.catch(() => {}).then(async () => {
                    try {
                        if (!isCurrent()) return false;
                        await refreshProtection();
                        if (!isCurrent()) return false;
                        await authenticate(payload);
                        // Even a cancelled UI may have completed authentication; align protection with that identity.
                        await refreshProtection();
                        if (!isCurrent()) return false;
                        onSuccess(); return true;
                    } catch (error) { if (!isCurrent()) return false; throw error; }
                });
                queue = attempt;
                return attempt;
            }
        };
    }
    if (typeof module !== "undefined" && module.exports) module.exports = { createSession };
    else root.LocalRagSession = { createSession };
})(globalThis);
