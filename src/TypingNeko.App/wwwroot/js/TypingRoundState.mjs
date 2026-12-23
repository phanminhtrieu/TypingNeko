export function createTypingRoundState(wordCount) {
    if (!Number.isInteger(wordCount) || wordCount < 1) {
        throw new RangeError("A typing round requires at least one word.");
    }

    return {
        round: "initial",
        currentIndex: 0,
        retryIndexes: [],
        retryCursor: 0,
        selectedChoice: null,
        decisionVisible: false,
        decisionCommitted: false,
        wordCount
    };
}

export function selectChoice(state, choice) {
    if (state.round !== "initial" || !state.decisionVisible || state.decisionCommitted || !isChoice(choice)) {
        return state;
    }

    return { ...state, selectedChoice: choice };
}

export function selectOrConfirmChoice(state, choice) {
    if (state.round !== "initial" || !state.decisionVisible || state.decisionCommitted || !isChoice(choice)) {
        return { state, confirmed: false };
    }

    if (state.selectedChoice !== choice) {
        return { state: { ...state, selectedChoice: choice }, confirmed: false };
    }

    const retryIndexes = choice === "retry" && !state.retryIndexes.includes(state.currentIndex)
        ? [...state.retryIndexes, state.currentIndex].sort((a, b) => a - b)
        : state.retryIndexes;

    return {
        state: { ...state, retryIndexes, decisionCommitted: true },
        confirmed: true
    };
}

export function showTypingDecision(state) {
    if (state.round !== "initial" || state.decisionCommitted) return state;
    return { ...state, selectedChoice: "not-retry", decisionVisible: true };
}

export function confirmSelectedChoice(state) {
    if (state.round !== "initial" || !state.decisionVisible || state.decisionCommitted || !isChoice(state.selectedChoice)) {
        return { state, confirmed: false };
    }

    const retryIndexes = state.selectedChoice === "retry" && !state.retryIndexes.includes(state.currentIndex)
        ? [...state.retryIndexes, state.currentIndex].sort((a, b) => a - b)
        : state.retryIndexes;

    return {
        state: { ...state, retryIndexes, decisionCommitted: true },
        confirmed: true
    };
}

export function advanceTypingRound(state) {
    if (!state.decisionCommitted) return { state, targetIndex: currentTargetIndex(state), complete: false };

    if (state.round === "initial") {
        const nextIndex = state.currentIndex + 1;
        if (nextIndex < state.wordCount) {
            const nextState = resetDecision({ ...state, currentIndex: nextIndex });
            return { state: nextState, targetIndex: nextIndex, complete: false };
        }

        if (state.retryIndexes.length > 0) {
            const nextState = resetDecision({ ...state, round: "retry", retryCursor: 0 });
            return { state: nextState, targetIndex: state.retryIndexes[0], complete: false };
        }

        return { state, targetIndex: null, complete: true };
    }

    if (state.round === "retry") {
        const nextCursor = state.retryCursor + 1;
        if (nextCursor < state.retryIndexes.length) {
            const nextState = resetDecision({ ...state, retryCursor: nextCursor });
            return { state: nextState, targetIndex: state.retryIndexes[nextCursor], complete: false };
        }

        return { state, targetIndex: null, complete: true };
    }

    return { state, targetIndex: null, complete: true };
}

export function currentTargetIndex(state) {
    return state.round === "retry"
        ? state.retryIndexes[state.retryCursor] ?? null
        : state.currentIndex;
}

export function getDecisionChoiceForKey(key) {
    if (key === "ArrowLeft" || key?.toLowerCase() === "f") return "retry";
    if (key === "ArrowRight" || key?.toLowerCase() === "j") return "not-retry";
    return null;
}

function resetDecision(state) {
    return { ...state, selectedChoice: null, decisionVisible: false, decisionCommitted: false };
}

function isChoice(choice) {
    return choice === "retry" || choice === "not-retry";
}
