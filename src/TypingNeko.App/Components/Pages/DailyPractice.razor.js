export function getTimeZoneId() {
    try {
        return Intl.DateTimeFormat().resolvedOptions().timeZone || "UTC";
    } catch {
        return "UTC";
    }
}

export function replaceUrl(url) {
    window.history.replaceState(window.history.state, "", url);
}
