# Implementation Roadmap

Recommended order only. **You choose each Feature ID**; nothing starts without approval. Answer Q1–Q3 in [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md) before milestone 0.

| Milestone | Features | Done when | Tests |
|---|---|---|---|
| M0 Foundation | F-010, F-002, F-007, F-006, content data types | phases can be stepped through with placeholders | EditMode: legal transitions, daily reset table |
| M0b Spike | Thai text in TMP; a stroke-capture prototype | Thai renders correctly; stroke captured | visual check |
| M1 Kitchen | F-018, F-023, F-021, F-019, F-020, F-024, F-003, F-004 | cook and stock the shelf | all 156 combinations match the spec table; Esc keeps ingredients; capacity |
| M2 Selling | F-027, F-028, F-029, F-030, F-031, F-057, F-005 | a day can be sold through | seeded sales; reputation thresholds; empty-shelf guard |
| M3 Town | F-011, F-012, F-015, F-013, F-014 | ingredients bought, discounts work | price rounding; insufficient gold; talk once per day |
| M4 Night | F-051, F-032, F-033, F-035, F-037, F-036, F-038, F-040 | job → scrolls → handover | scorer against reference strokes (100%, outer-only, scribble); healer rule; 3-spell cap |
| M5 Battle | F-046, F-045, F-041, F-042, F-044, F-043, F-047, F-048, F-049, F-050 | **full loop playable** | damage and reward numbers from the specs; win, loss, stall cases |
| M6 Progression | F-016, F-017, F-039, F-025, F-026, F-022, F-052, F-053, F-034, F-054, F-055, F-056, F-058 | run arc complete | unlock thresholds; boss days; grade boundaries |
| M7 Additions (new scope) | F-062, F-061, F-063, F-067, F-066, end-of-day summary | per your decisions | save/load round trip; long-run scaling |

## First feature suggestion
**F-010 + F-002** (state and phase machine): every other feature depends on them and they are testable without art.

## Parallel work
F-021, F-037, F-032 and battle math are pure logic and can be built and tested independently after M0.

## Fix-or-copy decisions
Before each feature, check the related bug in [PROTOTYPE_ANALYSIS.md](PROTOTYPE_ANALYSIS.md). Default proposal: fix B-01, B-02, B-05, B-16; decide B-03, B-09, B-11 with you.

## Per-feature testing
Expected behavior, edge cases from the spec, integration with dependencies, regression of earlier milestones, and a profiler check for anything that runs per frame.

## Progress
- **M0 Foundation: done** (state, five phases, game over and result, save/load). See [FOUNDATION.md](../FOUNDATION.md).
- Next candidates: connect the cooking branch to `GameSession` (M1), or KAN-55/56 selling (M2), which gives reputation a real source.
