import assert from "node:assert/strict";
import test from "node:test";
import {
    advanceTypingRound,
    createTypingRoundState,
    currentTargetIndex,
    confirmSelectedChoice,
    getDecisionChoiceForKey,
    selectChoice,
    selectOrConfirmChoice,
    showTypingDecision
} from "../../src/TypingNeko.App/wwwroot/js/TypingRoundState.mjs";

test("Not retry is selected by default and Space confirms the current selection", () => {
    const initial = showTypingDecision(createTypingRoundState(2));
    assert.equal(initial.selectedChoice, "not-retry");

    const confirmed = confirmSelectedChoice(initial);
    assert.equal(confirmed.confirmed, true);
    assert.equal(confirmed.state.decisionCommitted, true);
    assert.deepEqual(confirmed.state.retryIndexes, []);
});

test("right arrow confirms the default Not retry selection", () => {
    const initial = showTypingDecision(createTypingRoundState(2));
    const confirmed = selectOrConfirmChoice(initial, "not-retry");

    assert.equal(confirmed.confirmed, true);
    assert.equal(confirmed.state.decisionCommitted, true);
    assert.deepEqual(confirmed.state.retryIndexes, []);
});

test("F and J map to Retry and Not retry regardless of letter case", () => {
    assert.equal(getDecisionChoiceForKey("f"), "retry");
    assert.equal(getDecisionChoiceForKey("F"), "retry");
    assert.equal(getDecisionChoiceForKey("j"), "not-retry");
    assert.equal(getDecisionChoiceForKey("J"), "not-retry");
    assert.equal(getDecisionChoiceForKey("ArrowLeft"), "retry");
    assert.equal(getDecisionChoiceForKey("ArrowRight"), "not-retry");
    assert.equal(getDecisionChoiceForKey("Enter"), null);
});

test("left arrow selects Retry; pressing left again confirms it", () => {
    const initial = showTypingDecision(createTypingRoundState(2));
    const selected = selectOrConfirmChoice(initial, "retry");
    const confirmed = selectOrConfirmChoice(selected.state, "retry");

    assert.equal(selected.confirmed, false);
    assert.equal(selected.state.selectedChoice, "retry");
    assert.equal(confirmed.confirmed, true);
    assert.deepEqual(confirmed.state.retryIndexes, [0]);
});

test("opposite arrow changes selection without confirming", () => {
    const retrySelected = selectChoice(showTypingDecision(createTypingRoundState(1)), "retry");
    const notRetrySelected = selectChoice(retrySelected, "not-retry");

    assert.equal(notRetrySelected.selectedChoice, "not-retry");
    assert.deepEqual(notRetrySelected.retryIndexes, []);
    assert.equal(notRetrySelected.decisionCommitted, false);
});

test("cannot advance before a choice is confirmed", () => {
    const result = advanceTypingRound(createTypingRoundState(2));

    assert.equal(result.complete, false);
    assert.equal(result.targetIndex, 0);
    assert.equal(result.state.currentIndex, 0);
});

test("pointer selection requires explicit confirmation", () => {
    const selected = selectChoice(showTypingDecision(createTypingRoundState(1)), "retry");
    const confirmed = confirmSelectedChoice(selected);

    assert.equal(confirmed.confirmed, true);
    assert.deepEqual(confirmed.state.retryIndexes, [0]);
    assert.equal(confirmSelectedChoice(confirmed.state).confirmed, false);
});

test("switching selection and confirming through another input commits only the final choice", () => {
    let state = selectChoice(showTypingDecision(createTypingRoundState(1)), "retry");
    state = selectChoice(state, "not-retry");

    assert.deepEqual(state.retryIndexes, []);
    assert.equal(state.selectedChoice, "not-retry");

    const confirmed = confirmSelectedChoice(state);
    assert.equal(confirmed.confirmed, true);
    assert.deepEqual(confirmed.state.retryIndexes, []);
    assert.equal(confirmSelectedChoice(confirmed.state).confirmed, false);
});

test("retry indexes are unique and replay once in original order", () => {
    let state = createTypingRoundState(4);

    for (const index of [0, 1, 2, 3]) {
        state = { ...state, currentIndex: index };
        state = showTypingDecision(state);
        state = selectOrConfirmChoice(state, "retry").state;
        state = selectOrConfirmChoice(state, "retry").state;
        const advanced = advanceTypingRound(state);
        state = advanced.state;
    }

    assert.equal(state.round, "retry");
    assert.deepEqual(state.retryIndexes, [0, 1, 2, 3]);
    assert.equal(currentTargetIndex(state), 0);

    const seen = [];
    while (state.round === "retry") {
        seen.push(currentTargetIndex(state));
        state = { ...state, decisionCommitted: true };
        const advanced = advanceTypingRound(state);
        state = advanced.state;
        if (advanced.complete) break;
    }

    assert.deepEqual(seen, [0, 1, 2, 3]);
});

test("empty retry list completes after the initial round", () => {
    let state = showTypingDecision(createTypingRoundState(1));
    state = confirmSelectedChoice(state).state;

    const result = advanceTypingRound(state);
    assert.equal(result.complete, true);
    assert.equal(result.targetIndex, null);
});

test("choices cannot be selected until the context is advanced to the decision overlay", () => {
    const contextState = createTypingRoundState(1);
    const ignored = selectChoice(contextState, "retry");

    assert.equal(ignored.selectedChoice, null);
    assert.equal(ignored.decisionVisible, false);

    const decisionState = showTypingDecision(contextState);
    assert.equal(decisionState.decisionVisible, true);
    assert.equal(decisionState.selectedChoice, "not-retry");
    assert.equal(selectChoice(decisionState, "retry").selectedChoice, "retry");
});
