# Implementation Plan: Typing Word Trace

**Branch**: `dev` | **Date**: 2026-12-19 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from [spec.md](spec.md)

## Summary

Add an ordered, accessible word-trace menu for every active typing session with at least one word. It identifies upcoming, current, submitted, and completed words, including during the existing context pause and on the completion result. Render trace rows from the session's ordered words in Blazor and synchronize transient progress from the existing JavaScript-owned keyboard session; provide smooth auto-scroll with a visually hidden but operable scrollbar. Keep the typing target viewport-centered and reduce it responsively so the complete target remains on one line for long words and narrow viewports. Submission and retry matching compare normalized lowercase text, so uppercase or lowercase keyboard input can complete a target while preserving the original spelling in the display. Allow click/tap/Enter/Space on native retry buttons for every submitted/completed row during active normal practice. Retry uses a separate temporary target while preserving the normal cursor/count/order, discards partial input for the suspended current word, then resumes it with empty input and preserves all other completed progress. Record retries through the existing attempt persistence path. Tab from the typing surface focuses the trace for keyboard review, Tab continues normal focus order from the trace, and Escape restarts. Do not add new persistence schema or APIs.

## Technical Context

**Language/Version**: C# / .NET 10; JavaScript ES modules; HTML/CSS

**Primary Dependencies**: ASP.NET Core Blazor Interactive Server, existing JavaScript interop, xUnit, bUnit

**Storage**: No changes; existing app uses SQLite locally and configurable PostgreSQL in deployments. Trace state is transient.

**Testing**: `dotnet test TypingNeko.slnx`; focused bUnit component tests plus browser validation for JavaScript progression

**Target Platform**: Responsive web application in modern desktop and mobile browsers; ASP.NET Core server

**Project Type**: Full-stack web application (Blazor Interactive Server + browser JavaScript)

**Performance Goals**: Trace state changes appear in the same client-side transition as the typing progress; no per-keystroke server roundtrip.

**Constraints**: Preserve existing typing/context flow; include trace for sessions with one or more words and keep up to 100 words reviewable; maintain visible focus indication and keyboard scrolling despite hiding the scrollbar; honor reduced-motion preferences; keep the prompt viewport-centered; use a smaller responsive target font and keep the complete target on one line without wrapping or horizontal overflow; compare typed text case-insensitively while preserving displayed target case; allow every submitted/completed row to start a retry with deterministic resume behavior, discard suspended partial input immediately, and reuse attempt persistence; no new API, storage schema, or test framework. Change existing Tab-to-restart behavior to Tab-to-trace and retain Escape-to-restart.

**Constitution re-check**: PASS. The design adds no schema or endpoint, reuses existing attempt persistence and JavaScript progression, uses the current test stack, and documents accessible responsive behavior, shortcut migration, hidden-scrollbar keyboard operation, reduced-motion handling, centered prompt, responsive no-wrap target sizing, case-insensitive exact matching, retry/resume semantics, and browser validation.
