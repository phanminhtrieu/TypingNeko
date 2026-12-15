let completionKeyHandler;

export function registerCompletionShortcut(dotNetReference) {
    unregisterCompletionShortcut();

    completionKeyHandler = (event) => {
        if (event.key !== "Tab" || !document.querySelector(".typing-result") || event.repeat) return;

        event.preventDefault();
        void dotNetReference.invokeMethodAsync("RestartAfterCompletionAsync");
    };

    document.addEventListener("keydown", completionKeyHandler, true);
}

export function unregisterCompletionShortcut() {
    if (!completionKeyHandler) return;

    document.removeEventListener("keydown", completionKeyHandler, true);
    completionKeyHandler = undefined;
}
