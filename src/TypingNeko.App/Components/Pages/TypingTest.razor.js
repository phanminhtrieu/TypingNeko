import { isPracticeInputEnabled, preloadReusableContexts } from "../../js/TypingContextPreload.mjs";
import {
    advanceTypingRound,
    createTypingRoundState,
    currentTargetIndex,
    confirmSelectedChoice,
    getDecisionChoiceForKey,
    selectChoice,
    selectOrConfirmChoice,
    showTypingDecision
} from "../../js/TypingRoundState.mjs";

let completionKeyHandler;
let activeSession = null;

export function registerCompletionShortcut(dotNetReference) {
    unregisterCompletionShortcut();

    completionKeyHandler = (event) => {
        if (event.key !== "Escape" || event.repeat) return;

        const target = event.target instanceof Element ? event.target : null;
        if (!target?.closest(".typing-stage-result")) return;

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

export function scrollTraceToMostRecent() {
    const traceEl = document.querySelector("[data-role='word-trace']");
    const mostRecent = traceEl?.querySelector("[data-most-recent='true']");
    if (!traceEl || !mostRecent) return;

    smoothScrollTraceToRow(traceEl, mostRecent);
}

export async function startPracticeSession(dotNetReference, typingArea, sessionId, words) {
    disposePracticeSession();

    if (!typingArea || !Array.isArray(words) || words.length === 0) return;

    const shell = typingArea.closest(".typing-shell");
    const singleWordEl = typingArea.querySelector('[data-role="single-word"]');
    const modeLabelEl = shell?.querySelector('[data-role="mode-label"]') ?? null;
    const wpmEl = shell?.querySelector('[data-role="wpm-value"]') ?? null;
    const contextHintEl = typingArea.querySelector('[data-role="context-hint"]') ?? null;
    const decisionEl = typingArea.querySelector('[data-role="retry-decision"]') ?? null;
    const traceEl = shell?.querySelector('[data-role="word-trace"]') ?? null;
    const hintEl = contextHintEl;
    const fallbackEl = typingArea.querySelector('[data-role="fallback-context"]') ?? null;

    if (!singleWordEl) return;

    const session = {
        dotNetReference,
        typingArea,
        singleWordEl,
        modeLabelEl,
        wpmEl,
        traceEl,
        hintEl,
        fallbackEl,
        sessionId,
        words,
        roundState: createTypingRoundState(words.length),
        decisionEl,
        currentIndex: 0,
        completedCount: 0,
        lastSubmittedIndex: null,
        submittedIndexes: new Set(),
        resumeIndex: null,
        retryIndex: null,
        retryMode: false,
        contextRequestId: 0,
        typedWord: "",
        correctCharacters: 0,
        startedAtMs: null,
        state: "preloading",
        contextsReady: false,
        contextLoading: false,
        contextCache: new Map(),
        attemptPersisted: false,
        isCompleting: false,
        persistChain: Promise.resolve(),
        letterEls: [],
        extraEls: [],
        commentOverlayEl: null,
        commentLiveEl: null,
        shakeTimerId: null,
        animationFrameId: null,
        keyDownHandler: null,
        resizeHandler: null,
        traceClickHandler: null,
        traceKeyDownHandler: null,
        decisionClickHandler: null,
        decisionKeyDownHandler: null,
        pointerDown: false,
        wheelDelta: 0,
        traceDragMoved: false,
        traceDragStartX: 0,
        traceDragStartScrollX: 0,
        traceDragLastX: 0,
        traceDragLastScrollX: 0,
        traceDragAnimationFrameId: null,
        traceDragTouchId: null,
        traceDragActive: false
    };

    session.keyDownHandler = (event) => handleTypingKeyDown(session, event);
    typingArea.addEventListener("keydown", session.keyDownHandler);
    session.traceClickHandler = (event) => handleTraceClick(session, event);
    traceEl?.addEventListener("click", session.traceClickHandler);
    session.traceKeyDownHandler = (event) => handleTraceKeyDown(session, event);
    traceEl?.addEventListener("keydown", session.traceKeyDownHandler);
    session.decisionClickHandler = (event) => handleDecisionClick(session, event);
    typingArea.addEventListener("click", session.decisionClickHandler);
    session.decisionKeyDownHandler = (event) => handleDecisionTab(session, event);
    document.addEventListener("keydown", session.decisionKeyDownHandler, true);
    session.tracePointerDownHandler = (event) => handleTracePointerDown(session, event);
    session.tracePointerMoveHandler = (event) => handleTracePointerMove(session, event);
    session.tracePointerUpHandler = (event) => handleTracePointerUp(session, event);
    session.traceWheelHandler = (event) => handleTraceWheel(session, event);
    traceEl?.addEventListener("pointerdown", session.tracePointerDownHandler);
    traceEl?.addEventListener("pointermove", session.tracePointerMoveHandler);
    traceEl?.addEventListener("pointerup", session.tracePointerUpHandler);
    traceEl?.addEventListener("pointercancel", session.tracePointerUpHandler);
    traceEl?.addEventListener("wheel", session.traceWheelHandler, { passive: false });
    activeSession = session;
    ensureCommentOverlay(session);

    session.resizeHandler = () => fitTargetToViewport(session);
    window.addEventListener("resize", session.resizeHandler);

    mountCurrentWord(session);
    updateTraceProgress(session);
    updateWpm(session);

    await preloadSavedContexts(session);

    typingArea.addEventListener("pointerdown", (event) => handleTracePointerDown(session, event));
    typingArea.addEventListener("pointermove", (event) => handleTracePointerMove(session, event));
    typingArea.addEventListener("pointerup", (event) => handleTracePointerUp(session, event));
    typingArea.addEventListener("wheel", (event) => handleTraceWheel(session, event));
}

export function disposePracticeSession() {
    if (!activeSession) return;

    activeSession.contextRequestId++;
    clearTimeout(activeSession.shakeTimerId);
    if (activeSession.animationFrameId !== null) {
        cancelAnimationFrame(activeSession.animationFrameId);
    }
    if (activeSession.typingArea && activeSession.keyDownHandler) {
        activeSession.typingArea.removeEventListener("keydown", activeSession.keyDownHandler);
    }
    if (activeSession.typingArea && activeSession.decisionClickHandler) {
        activeSession.typingArea.removeEventListener("click", activeSession.decisionClickHandler);
    }
    if (activeSession.decisionKeyDownHandler) {
        document.removeEventListener("keydown", activeSession.decisionKeyDownHandler, true);
    }
    if (activeSession.resizeHandler) {
        window.removeEventListener("resize", activeSession.resizeHandler);
    }
    if (activeSession.traceEl && activeSession.traceClickHandler) {
        activeSession.traceEl.removeEventListener("click", activeSession.traceClickHandler);
    }
    if (activeSession.traceEl && activeSession.traceKeyDownHandler) {
        activeSession.traceEl.removeEventListener("keydown", activeSession.traceKeyDownHandler);
    }
    if (activeSession.traceEl && activeSession.tracePointerDownHandler) {
        activeSession.traceEl.removeEventListener("pointerdown", activeSession.tracePointerDownHandler);
        activeSession.traceEl.removeEventListener("pointermove", activeSession.tracePointerMoveHandler);
        activeSession.traceEl.removeEventListener("pointerup", activeSession.tracePointerUpHandler);
        activeSession.traceEl.removeEventListener("pointercancel", activeSession.tracePointerUpHandler);
        activeSession.traceEl.removeEventListener("wheel", activeSession.traceWheelHandler);
    }
    clearCommentOverlay(activeSession);
    activeSession.commentOverlayEl?.remove();
    activeSession.commentLiveEl?.remove();
    activeSession = null;
}

function handleTypingKeyDown(session, event) {
    if (activeSession !== session || session.isCompleting || event.isComposing) return;

    if (!isPracticeInputEnabled(session)) {
        event.preventDefault();
        return;
    }

    if (session.state === "context-visible" && session.roundState.round === "initial"
        && !session.retryMode && session.roundState.decisionVisible && event.key === " ") {
        event.preventDefault();
        if (event.repeat) return;
        const result = confirmSelectedChoice(session.roundState);
        session.roundState = result.state;
        renderDecisionControls(session);
        if (result.confirmed) advanceCurrentWord(session);
        return;
    }

    const decisionChoice = getDecisionChoiceForKey(event.key);
    if (session.state === "context-visible" && session.roundState.round === "initial"
        && !session.retryMode && session.roundState.decisionVisible && decisionChoice) {
        event.preventDefault();
        if (event.repeat) return;
        const result = selectOrConfirmChoice(session.roundState, decisionChoice);
        session.roundState = result.state;
        renderDecisionControls(session);
        session.decisionEl?.querySelector(`[data-role="retry-choice"][data-choice="${decisionChoice}"]`)?.focus({ preventScroll: true });
        if (result.confirmed) advanceCurrentWord(session);
        return;
    }

    if (event.key === "Escape") {
        event.preventDefault();
        if (!event.repeat) void session.dotNetReference.invokeMethodAsync("RestartFromClientAsync");
        return;
    }

    const interactiveTarget = event.target instanceof Element
        ? event.target.closest("a, button, input, textarea, select, [role='link']")
        : null;
    if (interactiveTarget) return;

    if (event.key === "Tab") {
        if (session.state === "context-visible" && session.roundState.round === "initial" && !session.retryMode) return;
        event.preventDefault();
        if (!event.repeat) {
            session.traceEl?.focus({ preventScroll: true });
        }
        return;
    }

    if (event.ctrlKey || event.metaKey || event.altKey) return;

    if (event.key === "Backspace") {
        event.preventDefault();
        if (session.state === "context-visible" || session.state === "loading") return;
        if (session.state === "completed") {
            session.state = "typing";
            clearFallback(session);
        }
        if (session.typedWord.length > 0) {
            session.typedWord = session.typedWord.slice(0, -1);
            session.state = "typing";
            renderTypedState(session, session.typedWord.length - 1);
        }
        return;
    }

    const targetIndex = getTargetIndex(session);
    if (targetIndex >= session.words.length) return;

    const currentWord = session.words[targetIndex].text;

    if (session.state === "submitted" && (event.key === " " || event.key === "Enter")) {
        event.preventDefault();
        if (event.repeat) return;
        revealCurrentContext(session);
        return;
    }

    if (session.state === "context-visible" && (event.key === " " || event.key === "Enter")) {
        event.preventDefault();
        if (event.repeat) return;
        if (session.roundState.round === "initial" && !session.retryMode) {
            if (!session.roundState.decisionVisible) {
                session.roundState = showTypingDecision(session.roundState);
                renderDecisionControls(session);
                session.decisionEl?.querySelector('[data-role="retry-choice"][data-choice="not-retry"]')?.focus({ preventScroll: true });
            }
            return;
        }
        advanceCurrentWord(session);
        return;
    }

    if (session.state === "loading") {
        if (event.key === " " || event.key === "Enter") event.preventDefault();
        return;
    }

    if (event.key === " ") {
        event.preventDefault();
        if (currentWord.includes(" ") && session.typedWord.length < currentWord.length) {
            if (normalizeMatchChar(currentWord[session.typedWord.length]) === " ") {
                session.correctCharacters++;
            }
            session.typedWord += " ";
            session.startedAtMs ??= Date.now();
            renderTypedState(session, session.typedWord.length - 1);
            revealCommentOverlayIfComplete(session);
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
        if (pos < currentWord.length && normalizeMatchChar(event.key) === normalizeMatchChar(currentWord[pos])) {
            session.correctCharacters++;
        }
        session.typedWord += event.key;
        session.startedAtMs ??= Date.now();
        renderTypedState(session, session.typedWord.length - 1);
        revealCommentOverlayIfComplete(session);
    }
}

function handleDecisionClick(session, event) {
    if (activeSession !== session || session.state !== "context-visible" || session.isCompleting) return;
    const target = event.target instanceof Element ? event.target : null;
    const choiceButton = target?.closest('[data-role="retry-choice"]');
    const confirmButton = target?.closest('[data-role="retry-confirm"]');

    if (choiceButton) {
        event.preventDefault();
        session.roundState = selectChoice(session.roundState, choiceButton.dataset.choice);
        renderDecisionControls(session);
        return;
    }

    if (confirmButton && !confirmButton.hidden) {
        event.preventDefault();
        const result = confirmSelectedChoice(session.roundState);
        session.roundState = result.state;
        renderDecisionControls(session);
        if (result.confirmed) advanceCurrentWord(session);
    }
}

function handleDecisionTab(session, event) {
    if (activeSession !== session || !session.roundState.decisionVisible || event.key !== "Tab") return;

    const controls = [...session.decisionEl.querySelectorAll("button:not([hidden])")];
    if (controls.length === 0) return;

    event.preventDefault();
    const currentIndex = controls.indexOf(document.activeElement);
    const nextIndex = event.shiftKey
        ? (currentIndex <= 0 ? controls.length - 1 : currentIndex - 1)
        : (currentIndex < 0 || currentIndex === controls.length - 1 ? 0 : currentIndex + 1);
    controls[nextIndex].focus({ preventScroll: true });
}

function renderDecisionControls(session) {
    const visible = session.roundState.round === "initial" && !session.retryMode
        && session.roundState.decisionVisible && session.state === "context-visible";
    if (session.decisionEl) session.decisionEl.hidden = !visible;

    if (!visible) return;

    session.decisionEl.querySelectorAll('[data-role="retry-choice"]').forEach((button) => {
        const selected = button.dataset.choice === session.roundState.selectedChoice;
        button.setAttribute("aria-pressed", String(selected));
        button.classList.toggle("is-selected", selected);
    });
    const confirmButton = session.decisionEl.querySelector('[data-role="retry-confirm"]');
    if (confirmButton) {
        confirmButton.hidden = session.roundState.decisionCommitted;
        confirmButton.textContent = session.roundState.selectedChoice === "retry" ? "Retry word" : "Continue";
    }

    const hint = session.decisionEl.querySelector('[data-role="retry-decision-hint"]');
    if (hint) {
        const confirmKey = session.roundState.selectedChoice === "retry" ? "F" : "J";
        hint.textContent = session.roundState.selectedChoice
            ? `Selected: ${session.roundState.selectedChoice === "retry" ? "Retry" : "Not retry"}. Press ${confirmKey} or the same arrow again, or Space to confirm.`
            : "Use F / ← or J / → to select; press the same key again or Space to confirm.";
    }

}

function handleTraceKeyDown(session, event) {
    if (activeSession !== session || event.isComposing || event.key !== "Escape") return;

    event.preventDefault();
    if (!event.repeat) void session.dotNetReference.invokeMethodAsync("RestartFromClientAsync");
}

function handleTraceClick(session, event) {
    if (session.traceDragMoved) {
        session.traceDragMoved = false;
        event.preventDefault();
        return;
    }

    const button = event.target instanceof Element
        ? event.target.closest('[data-role="trace-retry"]')
        : null;
    if (!button || activeSession !== session) return;

    event.preventEvent?.();
    event.preventDefault();
    const retryRow = button.closest("[data-trace-index]");
    const retryIndex = Number(retryRow?.dataset.traceIndex);
    startRetry(session, retryIndex);
}

function startRetry(session, retryIndex) {
    if (session.retryMode || session.roundState.round !== "initial" || session.isCompleting || session.state !== "typing") return;
    if (!Number.isInteger(retryIndex) || !session.submittedIndexes.has(retryIndex)) return;
    if (session.currentIndex >= session.words.length) return;

    session.resumeIndex = session.currentIndex;
    session.retryIndex = retryIndex;
    session.retryMode = true;
    session.contextRequestId++;
    mountRetryWord(session);
    updateTraceProgress(session);
    session.typingArea.focus({ preventScroll: true });
}

function mountRetryWord(session) {
    if (session.retryIndex === null) return;

    mountCurrentWord(session);
}

function resumeNormalWord(session) {
    if (session.resumeIndex === null) return;

    session.retryMode = false;
    session.retryIndex = null;
    session.currentIndex = session.resumeIndex;
    session.resumeIndex = null;
    mountCurrentWord(session);
    updateTraceProgress(session);
    session.typingArea.focus({ preventScroll: true });
}

function getTargetIndex(session) {
    if (session.retryMode) return session.retryIndex;
    return currentTargetIndex(session.roundState);
}

function normalizeMatchChar(value) {
    return typeof value === "string" ? value.toLowerCase() : "";
}

function normalizeMatchText(value) {
    return typeof value === "string" ? value.toLowerCase() : "";
}

function fitTargetToViewport(session) {
    const element = session.singleWordEl;
    if (!element) return;

    element.style.removeProperty("font-size");
    const availableWidth = Math.max(160, Math.min(element.clientWidth, window.innerWidth * 0.92));
    let low = 16;
    let high = Math.max(low, Math.min(64, parseFloat(getComputedStyle(element).fontSize) || 64));

    element.style.fontSize = `${high}px`;
    if (element.scrollWidth <= availableWidth) {
        return;
    }

    while (low < high) {
        const mid = Math.ceil((low + high) / 2);
        element.style.fontSize = `${mid}px`;
        if (element.scrollWidth <= availableWidth) {
            low = mid;
        } else {
            high = mid - 1;
        }
    }
    element.style.fontSize = `${low}px`;
}

function mountCurrentWord(session) {
    const targetIndex = getTargetIndex(session);
    if (!Number.isInteger(targetIndex) || targetIndex < 0 || targetIndex >= session.words.length) return;
    const word = session.words[targetIndex].text;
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
    session.typedWord = "";
    session.state = session.contextsReady ? "typing" : "preloading";
    session.contextLoading = false;
    session.attemptPersisted = false;
    clearFallback(session);
    clearCommentOverlay(session);
    renderDecisionControls(session);

    const fragment = document.createDocumentFragment();
    for (let i = 0; i < word.length; i++) {
        const span = document.createElement("span");
        span.className = i === 0 ? "letter next" : "letter pending";
        span.textContent = word[i];
        fragment.appendChild(span);
        session.letterEls.push(span);
    }
    singleWordEl.appendChild(fragment);
    requestAnimationFrame(() => fitTargetToViewport(session));

    if (session.modeLabelEl) {
        session.modeLabelEl.textContent = session.roundState.round === "retry"
            ? `retry ${session.roundState.retryCursor + 1} / ${session.roundState.retryIndexes.length}`
            : `${session.completedCount} / ${session.words.length}`;
        session.modeLabelEl.classList.toggle("retry-round-progress", session.roundState.round === "retry");
    }

    if (session.hintEl) {
        session.hintEl.innerHTML = word.includes(" ")
            ? "type the phrase, then press <kbd>space</kbd>"
            : "type the word, then press <kbd>space</kbd>";
    }
}

function submitCurrentWord(session) {
    const targetIndex = getTargetIndex(session);
    const wordObj = session.words[targetIndex];
    if (normalizeMatchText(session.typedWord) !== normalizeMatchText(wordObj.text)) {
        triggerShake(session);
        return;
    }

    if (session.state === "typing") {
        session.state = "submitted";
        session.attemptPersisted = true;
        session.submittedIndexes.add(targetIndex);
        session.lastSubmittedIndex = targetIndex;
        updateTraceProgress(session, true);
        session.persistChain = session.persistChain
            .then(() => session.dotNetReference.invokeMethodAsync(
                "RecordAttemptFromClientAsync",
                session.sessionId,
                wordObj.id,
                session.typedWord))
            .catch(() => {});

        revealCurrentContext(session);
    }
}

function revealCurrentContext(session) {
    if (session.state !== "submitted") return;
    const targetIndex = getTargetIndex(session);
    const wordObj = session.words[targetIndex];
    const cachedResult = session.contextCache.get(wordObj.id);
    if (cachedResult) {
        renderFallbackResult(session, cachedResult);
        session.contextLoading = false;
        session.state = "context-visible";
        renderDecisionControls(session);
        return;
    }

    session.state = "loading";
    session.contextLoading = true;
    const requestId = ++session.contextRequestId;
    renderFallbackLoading(session);

    if (session.hintEl) {
        session.hintEl.innerHTML = "finding context… then press <kbd>space</kbd> to continue";
    }

    void session.persistChain
        .then(() => session.dotNetReference.invokeMethodAsync(
            "ResolveContextFromClientAsync",
            session.sessionId,
            wordObj.id))
        .then((result) => {
            if (activeSession !== session || session.contextRequestId !== requestId || session.state !== "loading") return;
            session.contextCache.set(wordObj.id, result);
            renderFallbackResult(session, result);
            session.contextLoading = false;
            session.state = "context-visible";
            renderDecisionControls(session);
        })
        .catch(() => {
            if (activeSession !== session || session.contextRequestId !== requestId) return;
            renderFallbackUnavailable(session);
            session.contextLoading = false;
            session.state = "context-visible";
            renderDecisionControls(session);
        });
}

async function preloadSavedContexts(session) {
    const entryIds = session.words.map(word => word.id);
    const completed = await preloadReusableContexts({
        load: () => session.dotNetReference.invokeMethodAsync(
            "PreloadSavedContextsFromClientAsync",
            session.sessionId,
            entryIds),
        cache: session.contextCache,
        isCurrent: () => activeSession === session,
        beforeReady: () => {
            session.contextsReady = true;
            if (session.state === "preloading") session.state = "typing";
        },
        markReady: () => session.dotNetReference.invokeMethodAsync(
            "MarkContextsReadyFromClientAsync",
            session.sessionId)
    });
    if (!completed) return;

    if (activeSession === session && session.state === "typing" && session.hintEl) {
        const word = session.words[getTargetIndex(session)].text;
        session.hintEl.innerHTML = word.includes(" ")
            ? "type the phrase, then press <kbd>space</kbd>"
            : "type the word, then press <kbd>space</kbd>";
    }
}

function advanceCurrentWord(session) {
    if (session.retryMode) {
        session.submittedIndexes.add(session.retryIndex);
        session.lastSubmittedIndex = session.retryIndex;
        resumeNormalWord(session);
        return;
    }

    const targetIndex = getTargetIndex(session);
    const submittedSessionId = session.sessionId;

    if (session.roundState.round === "initial") session.completedCount++;
    session.lastSubmittedIndex = targetIndex;
    updateWpm(session);

    const advanceState = session.roundState.round === "retry"
        ? { ...session.roundState, decisionCommitted: true }
        : session.roundState;
    const transition = advanceTypingRound(advanceState);
    session.roundState = transition.state;
    session.currentIndex = Math.min(session.roundState.currentIndex, session.words.length - 1);

    if (!transition.complete) {
        if (session.modeLabelEl && session.roundState.round === "retry") {
            session.modeLabelEl.textContent = `retry ${session.roundState.retryCursor + 1} / ${session.roundState.retryIndexes.length}`;
        }
        mountCurrentWord(session);
        updateTraceProgress(session);
        session.typingArea.focus({ preventScroll: true });
        return;
    }

    session.roundState = { ...session.roundState, decisionVisible: false };
    renderDecisionControls(session);
    updateTraceProgress(session, true, true);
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

function updateTraceProgress(session, markSubmitted = false, isComplete = false) {
    if (!session.traceEl) return;

    const normalCurrentIndex = session.retryMode ? session.resumeIndex : session.currentIndex;
    const targetIndex = isComplete
        ? session.words.length - 1
        : session.retryMode
            ? session.retryIndex
            : currentTargetIndex(session.roundState);
    const mostRecentIndex = isComplete
        ? session.words.length - 1
        : session.lastSubmittedIndex;

    const rows = session.traceEl.querySelectorAll("[data-trace-index]");
    rows.forEach((row, index) => {
        const isCurrent = !isComplete && index === targetIndex;
        const isCompleted = isComplete || (session.roundState.round === "retry"
            ? index < session.words.length
            : session.retryMode
                ? index < normalCurrentIndex
                : index < session.currentIndex);
        const effectiveCompleted = isCompleted && !isCurrent;
        const isRecent = index === mostRecentIndex;
        const status = isCurrent ? "current" : effectiveCompleted ? "completed" : "upcoming";

        row.dataset.status = status;
        row.dataset.mostRecent = String(isRecent);
        row.classList.toggle("current", isCurrent);
        row.classList.toggle("completed", effectiveCompleted);
        row.classList.toggle("upcoming", !isCurrent && !effectiveCompleted);
        row.classList.toggle("most-recent", isRecent);

        if (isCurrent) {
            row.setAttribute("aria-current", "step");
        } else {
            row.removeAttribute("aria-current");
        }

        const canRetry = !isComplete
            && session.submittedIndexes.has(index)
            && !session.retryMode
            && session.roundState.round === "initial"
            && session.state === "typing";
        const existingWord = row.querySelector('[data-role="trace-word"], [data-role="trace-retry"]');

        if (canRetry) {
            if (existingWord?.getAttribute("data-role") !== "trace-retry") {
                const retryWord = document.createElement("button");
                retryWord.type = "button";
                retryWord.className = "word-trace-word word-trace-retry";
                retryWord.dataset.role = "trace-retry";
                retryWord.setAttribute("aria-label", `Retry ${session.words[index].text}`);
                retryWord.textContent = session.words[index].text;
                existingWord?.replaceWith(retryWord);
            }
        } else if (existingWord?.getAttribute("data-role") === "trace-retry") {
            const wordSpan = document.createElement("span");
            wordSpan.className = "word-trace-word";
            wordSpan.dataset.role = "trace-word";
            wordSpan.textContent = session.words[index].text;
            existingWord.replaceWith(wordSpan);
        }
    });

    const targetRow = session.traceEl.querySelector(`[data-trace-index="${targetIndex}"]`);
    if (targetRow) {
        smoothScrollTraceToRow(session.traceEl, targetRow);
    }
}

function clearFallback(session) {
    if (!session.fallbackEl) return;
    session.fallbackEl.replaceChildren();
    session.fallbackEl.className = "fallback-context";
    session.fallbackEl.hidden = true;
}

function renderFallbackLoading(session) {
    if (session.hintEl) {
        session.hintEl.replaceChildren();
        const status = document.createElement("span");
        status.className = "context-loading-status";
        const spinner = document.createElement("span");
        spinner.className = "context-spinner";
        spinner.setAttribute("aria-hidden", "true");
        const text = document.createElement("span");
        text.textContent = "Finding source context…";
        status.append(spinner, text);
        session.hintEl.append(status);
    }

    if (session.fallbackEl) {
        session.fallbackEl.hidden = true;
        session.fallbackEl.replaceChildren();
    }
}

function renderFallbackUnavailable(session) {
    if (session.hintEl) {
        session.hintEl.replaceChildren(
            document.createTextNode("Source context unavailable — press "),
            createKeycap("space"),
            document.createTextNode(" or "),
            createKeycap("Enter"),
            document.createTextNode(" to continue")
        );
    }

    if (session.fallbackEl) {
        session.fallbackEl.hidden = true;
        session.fallbackEl.replaceChildren();
    }
}

function renderFallbackResult(session, result) {
    const contexts = result?.contexts;
    if (!Array.isArray(contexts) || contexts.length === 0) {
        renderFallbackUnavailable(session);
        return;
    }

    if (session.hintEl) {
        session.hintEl.replaceChildren();

        for (const context of contexts) {
            const sourceUri = context.sourceUri
                || (context.annotationId ? `https://hypothes.is/a/${encodeURIComponent(context.annotationId)}` : null);
            const card = sourceUri
                ? document.createElement("a")
                : document.createElement("article");

            card.className = "fallback-card";
            if (sourceUri) {
                card.href = sourceUri;
                card.target = "_blank";
                card.rel = "noopener noreferrer";
                card.title = "Open source context in a new tab";
                card.setAttribute("aria-label", "Open source context in a new tab");
            }

            if (context.isExcerpt) {
                const label = document.createElement("span");
                label.className = "fallback-card-label";
                label.textContent = "Hypothesis quote excerpt — full source context unavailable";
                card.append(label);
            }

            const sentence = String(context.sentence ?? "");
            const start = Math.max(0, Number(context.matchStart) || 0);
            const length = Math.max(0, Number(context.matchLength) || 0);
            card.append(document.createTextNode(sentence.slice(0, start)));

            if (length > 0 && start + length <= sentence.length) {
                const mark = document.createElement("mark");
                mark.textContent = sentence.slice(start, start + length);
                card.append(mark);
                card.append(document.createTextNode(sentence.slice(start + length)));
            } else {
                card.append(document.createTextNode(sentence.slice(start)));
            }

            session.hintEl.append(card);
        }

        const continueHint = document.createElement("span");
        continueHint.className = "context-continue-hint";
        continueHint.append(
            document.createTextNode("press "),
            createKeycap("space"),
            document.createTextNode(" or "),
            createKeycap("Enter"),
            document.createTextNode(" to continue")
        );
        session.hintEl.append(continueHint);
    }

    if (session.fallbackEl) {
        session.fallbackEl.hidden = true;
        session.fallbackEl.replaceChildren();
    }
}

function createKeycap(label) {
    const keycap = document.createElement("kbd");
    keycap.textContent = label;
    return keycap;
}

function renderTypedState(session, animateIndex) {
    const targetIndex = getTargetIndex(session);
    const word = session.words[targetIndex].text;
    const typed = session.typedWord;
    const typedLen = typed.length;

    session.singleWordEl.classList.toggle("complete", normalizeMatchText(typed) === normalizeMatchText(word));

    for (let i = 0; i < word.length; i++) {
        const el = session.letterEls[i];
        const expectedChar = word[i];
        const displayChar = i < typedLen ? typed[i] : expectedChar;
        if (el.textContent !== displayChar) {
            el.textContent = displayChar;
        }

        const state = i < typedLen
            ? (normalizeMatchChar(typed[i]) === normalizeMatchChar(expectedChar) ? "correct" : "wrong")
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

function smoothScrollTraceToRow(traceEl, targetRow) {
    if (!traceEl || !targetRow) return;

    const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const traceRect = traceEl.getBoundingClientRect();
    const targetRect = targetRow.getBoundingClientRect();
    const targetLeft = Math.max(0, Math.min(
        traceEl.scrollWidth - traceEl.clientWidth,
        traceEl.scrollLeft + targetRect.left - traceRect.left - (traceEl.clientWidth - targetRect.width) / 2
   ));

    if (reduceMotion) {
        traceEl.scrollLeft = targetLeft;
        return;
    }

    const startLeft = traceEl.scrollLeft;
    const distance = targetLeft - startLeft;
    if (Math.abs(distance) < 1) return;

    if (traceEl._smoothScrollFrame) cancelAnimationFrame(traceEl._smoothScrollFrame);

    const duration = 320;
    const startedAt = performance.now();

    const step = (now) => {
        const progress = Math.min((now - startedAt) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3);
        traceEl.scrollLeft = startLeft + distance * eased;

        if (progress < 1) {
            traceEl._smoothScrollFrame = requestAnimationFrame(step);
        } else {
            traceEl._smoothScrollFrame = null;
        }
    };

    traceEl._smoothScrollFrame = requestAnimationFrame(step);
}

function handleTracePointerDown(session, event) {
    if (activeSession !== session || event.button !== 0) return;
    if (event.target instanceof Element && event.target.closest("a, button, input, textarea, select, [role='link']")) return;

    session.traceDragActive = true;
    session.traceDragMoved = false;
    session.traceDragStartX = event.clientX;
    session.traceDragStartScrollX = session.traceEl.scrollLeft;
    session.traceEl.classList.add("is-dragging");
    session.traceEl.setPointerCapture?.(event.pointerId);
}

function handleTracePointerMove(session, event) {
    if (!session.traceDragActive || activeSession !== session) return;

    const distance = event.clientX - session.traceDragStartX;
    if (Math.abs(distance) > 4) session.traceDragMoved = true;
    session.traceEl.scrollLeft = session.traceDragStartScrollX - distance;
}

function handleTracePointerUp(session, event) {
    if (!session.traceDragActive) return;

    session.traceDragActive = false;
    session.traceEl.classList.remove("is-dragging");
    session.traceEl.releasePointerCapture?.(event.pointerId);
}

function handleTraceWheel(session, event) {
    if (activeSession !== session) return;

    const delta = Math.abs(event.deltaX) > Math.abs(event.deltaY) ? event.deltaX : event.deltaY;
    if (delta === 0) return;

    event.preventDefault();
    session.traceEl.scrollLeft += delta;
}

function ensureCommentOverlay(session) {
    let overlay = session.typingArea.querySelector('[data-role="annotation-comments"]');
    if (!overlay) {
        overlay = document.createElement("aside");
        overlay.dataset.role = "annotation-comments";
        overlay.className = "annotation-comment-overlay";
        overlay.hidden = true;
        overlay.setAttribute("aria-label", "Annotation comments");
        session.typingArea.appendChild(overlay);
    }

    let live = session.typingArea.querySelector('[data-role="annotation-comments-live"]');
    if (!live) {
        live = document.createElement("div");
        live.dataset.role = "annotation-comments-live";
        live.className = "annotation-comment-live";
        live.setAttribute("aria-live", "polite");
        live.setAttribute("aria-atomic", "true");
        session.typingArea.appendChild(live);
    }

    session.commentOverlayEl = overlay;
    session.commentLiveEl = live;
}

function clearCommentOverlay(session) {
    if (session.commentOverlayEl) {
        session.commentOverlayEl.replaceChildren();
        session.commentOverlayEl.hidden = true;
    }
    if (session.commentLiveEl) session.commentLiveEl.textContent = "";
}

function revealCommentOverlayIfComplete(session) {
    if (session.state !== "typing") return;
    const targetIndex = getTargetIndex(session);
    const wordObj = session.words[targetIndex];
    if (normalizeMatchText(session.typedWord) !== normalizeMatchText(wordObj.text)) return;

    const comments = Array.isArray(wordObj.comments)
        ? wordObj.comments.filter(comment => typeof comment === "string" && comment.trim().length > 0)
        : [];
    if (comments.length === 0) {
        clearCommentOverlay(session);
        return;
    }

    ensureCommentOverlay(session);
    const fragment = document.createDocumentFragment();
    for (const comment of comments) {
        const item = document.createElement("p");
        item.className = "annotation-comment-item";
        item.textContent = comment.trim();
        fragment.appendChild(item);
    }
    session.commentOverlayEl.replaceChildren(fragment);
    session.commentOverlayEl.hidden = false;
    if (session.commentLiveEl) {
        session.commentLiveEl.textContent = `Annotation comments: ${comments.map(comment => comment.trim()).join(". ")}`;
    }
}
