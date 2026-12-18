let completionKeyHandler;
let activeSession = null;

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

export function startPracticeSession(dotNetReference, typingArea, sessionId, words) {
    disposePracticeSession();

    if (!typingArea || !Array.isArray(words) || words.length === 0) return;

    const shell = typingArea.closest(".typing-shell");
    const singleWordEl = typingArea.querySelector('[data-role="single-word"]');
    const modeLabelEl = shell?.querySelector('[data-role="mode-label"]') ?? null;
    const wpmEl = shell?.querySelector('[data-role="wpm-value"]') ?? null;
    const hintEl = shell?.querySelector('[data-role="typing-hint"]') ?? null;

    if (!singleWordEl) return;

    const session = {
        dotNetReference,
        typingArea,
        singleWordEl,
        modeLabelEl,
        wpmEl,
        hintEl,
        sessionId,
        words,
        currentIndex: 0,
        completedCount: 0,
        typedWord: "",
        correctCharacters: 0,
        startedAtMs: null,
        isCompleting: false,
        persistChain: Promise.resolve(),
        letterEls: [],
        extraEls: [],
        shakeTimerId: null,
        animationFrameId: null,
        keyDownHandler: null
    };

    session.keyDownHandler = (event) => handleTypingKeyDown(session, event);
    typingArea.addEventListener("keydown", session.keyDownHandler);
    activeSession = session;

    mountCurrentWord(session);
    updateWpm(session);
}

export function disposePracticeSession() {
    if (!activeSession) return;

    clearTimeout(activeSession.shakeTimerId);
    if (activeSession.animationFrameId !== null) {
        cancelAnimationFrame(activeSession.animationFrameId);
    }
    if (activeSession.typingArea && activeSession.keyDownHandler) {
        activeSession.typingArea.removeEventListener("keydown", activeSession.keyDownHandler);
    }
    activeSession = null;
}

function handleTypingKeyDown(session, event) {
    if (activeSession !== session || session.isCompleting || event.isComposing) return;

    if (event.key === "Tab" || event.key === "Escape") {
        event.preventDefault();
        if (event.repeat) return;
        void session.dotNetReference.invokeMethodAsync("RestartFromClientAsync");
        return;
    }

    if (event.ctrlKey || event.metaKey || event.altKey) return;

    if (event.key === "Backspace") {
        event.preventDefault();
        if (session.typedWord.length > 0) {
            session.typedWord = session.typedWord.slice(0, -1);
            renderTypedState(session, session.typedWord.length - 1);
        }
        return;
    }

    if (session.currentIndex >= session.words.length) return;

    const currentWord = session.words[session.currentIndex].text;

    if (event.key === " ") {
        event.preventDefault();
        if (currentWord.includes(" ") && session.typedWord.length < currentWord.length) {
            if (currentWord[session.typedWord.length] === " ") {
                session.correctCharacters++;
            }
            session.typedWord += " ";
            session.startedAtMs ??= Date.now();
            renderTypedState(session, session.typedWord.length - 1);
            return;
        }

        submitCurrentWord(session);
        return;
    }

    if (event.key === "Enter") {
        event.preventDefault();
        submitCurrentWord(session);
        return;
    }

    if (event.key.length === 1) {
        event.preventDefault();
        const pos = session.typedWord.length;
        if (pos < currentWord.length && event.key === currentWord[pos]) {
            session.correctCharacters++;
        }
        session.typedWord += event.key;
        session.startedAtMs ??= Date.now();
        renderTypedState(session, session.typedWord.length - 1);
    }
}

function mountCurrentWord(session) {
    const word = session.words[session.currentIndex].text;
    const singleWordEl = session.singleWordEl;

    clearTimeout(session.shakeTimerId);
    if (session.animationFrameId !== null) {
        cancelAnimationFrame(session.animationFrameId);
        session.animationFrameId = null;
    }
    singleWordEl.className = "single-word";
    singleWordEl.textContent = "";
    session.extraEls = [];
    session.letterEls = [];

    const fragment = document.createDocumentFragment();
    for (let i = 0; i < word.length; i++) {
        const span = document.createElement("span");
        span.className = i === 0 ? "letter next" : "letter pending";
        span.textContent = word[i];
        fragment.appendChild(span);
        session.letterEls.push(span);
    }
    singleWordEl.appendChild(fragment);

    if (session.modeLabelEl) {
        session.modeLabelEl.textContent = `${session.completedCount} / ${session.words.length}`;
    }

    if (session.hintEl) {
        session.hintEl.innerHTML = word.includes(" ")
            ? "type the phrase, then press <kbd>space</kbd>"
            : "type the word, then press <kbd>space</kbd>";
    }
}

function renderTypedState(session, animateIndex) {
    const word = session.words[session.currentIndex].text;
    const typed = session.typedWord;
    const typedLen = typed.length;

    session.singleWordEl.classList.toggle("complete", typed === word);

    for (let i = 0; i < word.length; i++) {
        const el = session.letterEls[i];
        const expectedChar = word[i];
        const displayChar = i < typedLen ? typed[i] : expectedChar;
        if (el.textContent !== displayChar) {
            el.textContent = displayChar;
        }

        const state = i < typedLen
            ? (typed[i] === expectedChar ? "correct" : "wrong")
            : (i === typedLen ? "next" : "pending");

        if (i === animateIndex) {
            el.className = `letter ${state}`;
            scheduleTypedAnimation(session, el);
        } else {
            el.className = `letter ${state}`;
        }
    }

    const extraCount = Math.max(0, typedLen - word.length);
    while (session.extraEls.length > extraCount) {
        const removed = session.extraEls.pop();
        removed.remove();
    }

    for (let k = 0; k < extraCount; k++) {
        const ch = typed[word.length + k];
        if (k < session.extraEls.length) {
            if (session.extraEls[k].textContent !== ch) {
                session.extraEls[k].textContent = ch;
            }
        } else {
            const extraSpan = document.createElement("span");
            extraSpan.className = "letter wrong extra";
            extraSpan.textContent = ch;
            session.singleWordEl.appendChild(extraSpan);
            session.extraEls.push(extraSpan);
        }
    }

    updateWpm(session);
}

function scheduleTypedAnimation(session, element) {
    if (session.animationFrameId !== null) {
        cancelAnimationFrame(session.animationFrameId);
    }

    session.animationFrameId = requestAnimationFrame(() => {
        session.animationFrameId = null;
        if (activeSession === session && element.isConnected) {
            element.classList.add("just-typed");
        }
    });
}

function submitCurrentWord(session) {
    const wordObj = session.words[session.currentIndex];
    if (session.typedWord !== wordObj.text) {
        triggerShake(session);
        return;
    }

    const submittedSessionId = session.sessionId;
    const submittedText = session.typedWord;

    session.typedWord = "";
    session.completedCount++;
    session.currentIndex++;
    updateWpm(session);

    session.persistChain = session.persistChain
        .then(() => session.dotNetReference.invokeMethodAsync(
            "RecordAttemptFromClientAsync",
            submittedSessionId,
            wordObj.id,
            submittedText))
        .catch(() => {});

    if (session.currentIndex < session.words.length) {
        mountCurrentWord(session);
        return;
    }

    session.isCompleting = true;
    if (session.modeLabelEl) {
        session.modeLabelEl.textContent = `${session.completedCount} / ${session.words.length}`;
    }

    const finalWpm = computeWpm(session);
    void session.persistChain.then(() =>
        session.dotNetReference.invokeMethodAsync(
            "CompleteSessionFromClientAsync",
            submittedSessionId,
            finalWpm));
}

function triggerShake(session) {
    const el = session.singleWordEl;
    el.classList.remove("shake");
    void el.offsetWidth;
    el.classList.add("shake");
    clearTimeout(session.shakeTimerId);
    session.shakeTimerId = setTimeout(() => {
        el.classList.remove("shake");
    }, 430);
}

function computeWpm(session) {
    if (session.startedAtMs === null) return 0;
    const elapsedMinutes = Math.max((Date.now() - session.startedAtMs) / 60000, 1 / 60);
    return Math.max(0, Math.round(session.correctCharacters / 5 / elapsedMinutes));
}

function updateWpm(session) {
    if (!session.wpmEl) return;
    session.wpmEl.textContent = String(computeWpm(session));
}
