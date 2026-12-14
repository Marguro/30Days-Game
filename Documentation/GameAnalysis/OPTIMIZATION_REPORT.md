# Optimization Report

**Basis:** reading the prototype source. **No profiling was performed**, and the Unity project has no game code to measure. The game is small; clean structure matters more than tuning.

## Prototype costs
| Area | Observation | Matters? |
|---|---|---|
| Frame loop | full canvas redraw every frame, also behind full-screen windows | wasted power only |
| HUD | `hud()` runs twice per frame; strings built every frame | minor garbage |
| Action bar, battle bar | strings built every frame | minor |
| Shelf drawing | new item array each frame | minor |
| Customers, effects | arrays re-filtered each frame | minor at ≤15 customers |
| Stroke scoring | O(drawn × template), unbounded stroke length | could hitch after a very long scribble |
| Windows | whole DOM rebuilt per change | focus loss, animation restart |
| Stir overlay | 50 ms interval plus per-move repaint | minor |

## Unity recommendations (each tied to a reason)
| # | Recommendation | Reason | Feature |
|---|---|---|---|
| 1 | Update UI from change events, not every frame | avoids TMP rebuilds and string garbage | F-003, F-004, F-049 |
| 2 | Format cooldown text only when the shown second changes | most frequent text change in battle | F-043 |
| 3 | Separate canvases for static and animated UI | moving elements dirty the whole canvas | all UI |
| 4 | Pool customers and floating numbers (`UnityEngine.Pool`) | repeated spawn and destroy | F-028, F-049 |
| 5 | Resample strokes to a capped point count and compare squared distances | bounded scoring cost | F-020, F-037 |
| 6 | Tick only the active system; no `Update` on idle views | fewer per-frame calls | F-002 |
| 7 | Sprite atlas for item icons and characters | fewer draw calls | F-060 |
| 8 | Cache component references; no `Find` in loops | standard | all |
| 9 | Kill DOTween tweens with their objects | avoids errors and leaks | F-059 |

## Memory and lifecycle
- Content assets: loaded once. State: a few kilobytes.
- Books, stalls, desk: build once, show or hide.
- Events: subscribe in `OnEnable`, unsubscribe in `OnDisable`; this is the main leak risk in the proposed design.

## Not recommended
ECS, job system, custom memory management or addressables: nothing in the observed scope justifies them.

## To measure once built
Frame time and GC allocations per frame in the open and battle phases (Unity Profiler), on the slowest target device.
