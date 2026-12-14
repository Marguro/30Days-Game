# Architecture Decisions

Status values: **Proposed**, **Accepted**, **Replaced**.

## ADR-001 Reuse `mini-game` ScriptableObject state
- **Status:** Replaced by ADR-005 (the owner chose not to merge that branch).

## ADR-002 Two Managers only: GameManager and SaveManager
- **Status:** Accepted
- **Decision:** `GameManager` coordinates the lifecycle; `SaveManager` coordinates persistence (a plain class, owned by `GameManager`). Gameplay rules live in small classes inside `GameSession`.
- **Consequences:** no giant coordinator; a further Manager only when a system needs per-frame coordination.

## ADR-003 DayCycle is the only writer of day and phase
- **Status:** Accepted
- **Decision:** forward-only `TryCompletePhase(expected)`; phase-limited activities are data, checked in `GameSession`.
- **Consequences:** phases cannot be skipped. A short press cooldown in `GameManager` stops double presses.

## ADR-004 Versioned, sectioned JSON save
- **Status:** Accepted
- **Decision:** one run file (`RunState` with a section per system) and a separate records file. No PlayerPrefs.
- **Consequences:** new data is a new field; field names are part of the format.

## ADR-005 Run data is one plain C# object, not assets
- **Status:** Accepted (2026-12-14, work in `day-cycle` only)
- **Context:** no merge of `mini-game`; assets would keep values between runs in a build.
- **Decision:** `RunState` holds the run; New Game creates a new one. `GameConfig` holds only settings.
- **Consequences:** reset and load are simple and testable. `mini-game` duplicates energy, money, kitchen and inventory and must be adapted when merged.

## ADR-006 Game code in its own assemblies
- **Status:** Accepted
- **Decision:** `ThirtyDays.Game`, `.Editor`, `.Tests.EditMode`, `.Tests.PlayMode`, scoped to the new folders.
- **Consequences:** testable; code in these assemblies cannot reference scripts that have no assembly definition.

## ADR-007 Day 1 starts at Delivery
- **Status:** Accepted
- **Decision:** every day has the same five phases; the prototype starts day 1 at preparation. Change `GameConfig.startPhase` to switch.

## ADR-008 Best record ranking
- **Status:** Accepted
- **Decision:** win over loss, then score (grade formula), then days.
