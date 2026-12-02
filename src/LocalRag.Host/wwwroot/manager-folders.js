"use strict";
(function (root) {
    function createPicker({ load, show, commit, defaultPath = "" }) {
        let target = null, current = null, generation = 0, intendedPath = "";
        function invalidate(path) { generation++; current = null; if (typeof path === "string") intendedPath = path; }
        async function navigate(path) {
            if (!target) return;
            invalidate(path); const request = generation;
            show({ loading: true });
            try {
                const listing = await load(path);
                if (!target || request !== generation) return;
                current = listing.current;
                show({ listing });
            } catch (error) {
                if (target && request === generation) { current = null; show({ error: error.message || "Unable to open this folder.", requiresSignIn: error.status === 401 }); }
            }
        }
        function close() { invalidate(); target = null; }
        return {
            open(field, path) { close(); target = field; return navigate(path?.trim() || defaultPath); },
            navigate,
            retry() { return navigate(intendedPath); },
            close,
            invalidate,
            select() {
                if (!target || !current) return false;
                const field = target, path = current; close(); commit(field, path); return true;
            }
        };
    }
    if (typeof module !== "undefined" && module.exports) module.exports = { createPicker };
    else root.LocalRagFolders = { createPicker };
})(globalThis);
