# UI Contract: Post-Round Word Retry

This feature adds an internal browser interaction contract only; it exposes no HTTP endpoint or public application API.

## Decision controls

- After a successful initial-round word, show its source context first. The learner presses Space to open the decision overlay; do not show the options during the initial context review.
- The decision overlay is centered in the viewport and dims/blurs the entire practice screen behind it. The two option cards remain visually separate rather than sharing an enclosing card/panel.
- The two options are **Retry** (left arrow) and **Not retry** (right arrow).
- **Not retry** is selected by default when the overlay opens.
- An arrow matching the current selection confirms it; an arrow for the other option only changes selection. Thus, Right Arrow confirms the default Not retry choice, while Retry requires Left Arrow once to select and a second Left Arrow to confirm. Space also confirms the current selection. Pointer/touch users can select either card and activate one centered confirmation control.
- Selected option state is perceivable through accessible pressed/selected semantics, with keyboard focus following arrow-key selection.
- Practice cannot advance until the selected decision is explicitly confirmed.
- Once a decision is committed, further events for that word are ignored until the next round item is ready.

## Context and keyboard ownership

- Existing source context remains visible and is not replaced by the decision UI.
- During the initial context review, Space opens the decision overlay. Once open, ArrowLeft/ArrowRight select or confirm according to whether the arrow matches the current selection; Space confirms the selected choice. Enter may activate the focused on-screen control but does not bypass the decision.
- During typing and the follow-up retry round, existing typing, context continuation, Escape restart, Tab trace navigation, and trace retry behaviors remain available as before, except no follow-up retry decision is presented.
- Pointer/touch users can select an option and then activate its confirmation control; controls do not require keyboard use.

## Round and completion behavior

- Confirmed retry words are replayed once in original session order after all initial-round words have been decided.
- No retry round is shown if no words were selected.
- A follow-up retry word cannot enqueue another retry round.
- The original practice session and, where applicable, the original Daily Practice assignment remain active until all required rounds finish; the existing completion summary is then shown.
- The word trace remains in the original session order; during the follow-up pass, it identifies the active retry target and the progress label makes the retry-round progress clear.

## Visual and accessibility requirements

- Use TypingNeko's current dark neutral surfaces, subdued text, amber focus/accent, and existing green completion cues as the visual baseline; do not copy the standalone reference palette literally.
- Controls must remain readable and operable at desktop, tablet, and mobile viewport sizes without shifting the centered typing prompt or covering context.
- Provide clear selected and confirmation states, visible keyboard hints, focus indication, and accessible names/state for each option.
- Keep keyboard focus within the modal overlay while it is open and expose it as a modal dialog to assistive technology.
- Respect the application's reduced-motion behavior; selection must not depend on animation or color alone.
