# Event System Design (KAN-78, documentation only)

**Status:** stories E1 (conditions), E2 (runner), E7 (win effect) and the history part of E3 are built (2026-12-14, see [SCRIPT_GUIDE.md](../SCRIPT_GUIDE.md#story-events-events)). E4, E5, E6, E8 are not. Differences from this draft: conditions are two levels of All/Any with a per-condition NOT, not a free tree; phase-exit and after-battle timings are not built. Companions: [EVENT_CONDITION_SPECIFICATION.md](EVENT_CONDITION_SPECIFICATION.md), [BOSS_COUNTDOWN_DESIGN.md](BOSS_COUNTDOWN_DESIGN.md), [ENDING_AND_KAN68_INTEGRATION.md](ENDING_AND_KAN68_INTEGRATION.md).

## Sources and limits
- The prototype has **no event system**. The nearest behavior: boss days 10/20/30, the main party every third day, warning toasts.
- "ใบ Event" in KAN-67/68 is read as the event ticket, KAN-78. No separate event-card content was found in Jira or the repository; this site has no Confluence. If in-game event cards exist elsewhere, please share them.
- All narrative is **PENDING DESIGNER INPUT**.

## Parts
| Part | Responsibility |
|---|---|
| `EventDefinition` (data asset) | ID, conditions, timing, priority, repeat rules, effects, content references |
| Event runner | evaluate at its timing, queue, present one at a time |
| Event history (saved) | fired IDs, day, count; story flags |
| Effects | start countdown, set flag, request ending, grant designer-defined changes |

It reads game state and changes it only through the owners' methods. New events are new assets.

## Flow
```mermaid
flowchart TD
  T[Trigger point reached] --> E[Evaluate events with this timing]
  E --> F{Conditions met and allowed to fire?}
  F -- no --> X[Skip]
  F -- yes --> Q[Queue by priority, then ID]
  Q --> S{Safe point: no drawing, cooking or battle in progress}
  S --> D{Run still active?}
  D -- no --> X
  D -- yes --> P[Present event]
  P --> A[Apply effects] --> H[Record in history] --> Q
```

## Example event (placeholder)
| Field | Value |
|---|---|
| Event ID | `EVT_001` |
| Title, narrative, dialogue, art | **PENDING DESIGNER INPUT** |
| Trigger conditions | **PENDING**; illustration only: ALL(day ≥ X, reputation ≥ Y) |
| Parameters | X, Y: **PENDING** |
| Evaluation timing | on entering Preparation |
| Priority | 100 |
| Repeatable | no |
| Can be missed | no: stays eligible until it fires |
| State changes | **PENDING**; proposed: set flag `evt001_seen`, start boss countdown |
| Ending connection | indirect, through the countdown boss |
| Rewards | **PENDING DESIGNER INPUT** |

Needed from the designer (เจ): the story beat, speaker, lines, exact thresholds, rewards or penalties, and whether it starts the countdown.

## Implementable stories
Estimates are rough developer-days.

| Story | Content | Days | Needs |
|---|---|---|---|
| E1 | Condition data and evaluator, with tests | 1.5 | Foundation |
| E2 | Runner: timings, queue, priority, safe points | 2 | E1 |
| E3 | History, flags, save section | 1 | E2, KAN-72 |
| E4 | Event presentation UI | 1.5 | E2, Thai font |
| E5 | Boss countdown and HUD | 1.5 | E3 |
| E6 | Countdown boss job and battle result | 1 | E5, KAN-63, KAN-66 |
| E7 | Ending effect into result screen | 0.5 | E2, KAN-68 |
| E8 | Inspector validation and debug commands | 1 | E1, KAN-77 |
| | **Total** | **10** | |
