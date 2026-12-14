# 30 Days Game: Prototype Analysis

Reverse-engineering of https://marguro.github.io/30Daysprototype/ ("ร้านเสบียง & คัมภีร์เวท", supplies and spell-scroll shop). This folder is the reference for future feature-by-feature implementation in this Unity project.

## Scope
- The website is the source of truth for behavior. No earlier design documents were used (`Docs/` is empty).
- Documentation only. No code, scene, asset or setting in the Unity project was changed.
- Analysed 2026-12-14, source snapshot SHA-256 `31f6a9751fe789327694019c1e227562fc38cda91923608d1fe464f8d7e4603e`. If the site changes, re-check before implementing.

## Documents
| File | Content |
|---|---|
| [GAME_OVERVIEW.md](GAME_OVERVIEW.md) | What the game is |
| [PROTOTYPE_ANALYSIS.md](PROTOTYPE_ANALYSIS.md) | Screens, findings, bugs, how it was tested |
| [FEATURE_INVENTORY.md](FEATURE_INVENTORY.md) | All Feature IDs and status |
| [FEATURE_SPECIFICATIONS.md](FEATURE_SPECIFICATIONS.md) | Detailed specs, numbers, content tables |
| [GAMEPLAY_FLOW.md](GAMEPLAY_FLOW.md) | Player journey and state transitions |
| [DAY_PHASE_SYSTEM.md](DAY_PHASE_SYSTEM.md) | Phases, persistence, gap to the intended loop |
| [SYSTEM_DEPENDENCIES.md](SYSTEM_DEPENDENCIES.md) | Dependency matrix and diagrams |
| [TECHNICAL_ARCHITECTURE.md](TECHNICAL_ARCHITECTURE.md) | Unity project, prototype code, proposed structure |
| [OPTIMIZATION_REPORT.md](OPTIMIZATION_REPORT.md) | Performance analysis |
| [IMPLEMENTATION_ROADMAP.md](IMPLEMENTATION_ROADMAP.md) | Order, dependencies, tests |
| [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md) | Decisions needed from you |
| [`evidence/`](evidence/) | Screenshots |

## Status
- Analysis: complete for everything reachable. 68 entries: 47 verified, 13 partial, 1 unverified, 7 not present.
- Implementation on `day-cycle`: **foundation done** ([FOUNDATION.md](../FOUNDATION.md)). A separate cooking mini-game exists on `origin/mini-game` (relates to F-019–F-023, F-026; its recipes and numbers differ from the prototype).
- Events: conditions and runner built ([SCRIPT_GUIDE.md](../SCRIPT_GUIDE.md#story-events-events)); boss countdown and popup are [design only](../EventDesign/EVENT_SYSTEM_DESIGN.md).

## Working protocol for each feature
Permanent rules and the pre-flight checklist: [DEVELOPMENT_PRINCIPLES.md](../DEVELOPMENT_PRINCIPLES.md) (loaded by the root `CLAUDE.md`).

1. Read the spec and its dependencies.
2. Inspect the actual Unity code, scenes and assets.
3. Present a design: what is created or modified, data, communication, tests.
4. Analyse cost: CPU, memory, GC, update loops, lifecycle, maintainability.
5. **Wait for approval.**
6. Implement only the approved feature and dependencies.
7. Test function, edge cases, integration, regressions.
8. Update these documents. Mark implemented and tested only after verification.

## Implementation log
| Feature ID | State | Date | Notes |
|---|---|---|---|
| F-002, F-010, F-023, F-030, F-056, F-057, F-058, F-062 | implemented (partial, see inventory) | 2026-12-14 | 34 automated tests |
