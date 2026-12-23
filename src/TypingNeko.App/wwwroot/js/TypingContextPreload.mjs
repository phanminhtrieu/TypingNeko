export function isPracticeInputEnabled(session) {
    return session.contextsReady === true;
}

export async function preloadReusableContexts({ load, cache, isCurrent, beforeReady, markReady }) {
    try {
        const cachedContexts = await load();
        if (isCurrent() && Array.isArray(cachedContexts)) {
            for (const cached of cachedContexts) {
                if (cached?.vocabularyEntryId && cached?.result) {
                    cache.set(cached.vocabularyEntryId, cached.result);
                }
            }
        }
    } catch {
        // A preload failure must not prevent practice; misses use the normal resolve flow.
    }

    if (!isCurrent()) return false;
    beforeReady();
    try {
        await markReady();
    } catch {
        // The active session remains usable if the readiness notification is interrupted.
    }
    return isCurrent();
}
