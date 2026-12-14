# Technical Architecture

## 1. Existing Unity project (inspected, unchanged)
| Item | Found |
|---|---|
| Unity | 6000.6.11f1 |
| Template / rendering | 2D, URP 17.6, 2D renderer |
| Input | Input System 1.20.1 only (`activeInputHandler: 1`); default actions asset |
| UI packages | uGUI 2.6; TextMeshPro essentials imported |
| Third party | DOTween (`Plugins/Demigiant`), Gaskellgames FolderSystem/GgCore, Casual Game Sounds pack |
| Other packages | 2D animation/aseprite/psd/tilemap, Timeline, Visual Scripting, Test Framework, AI Assistant/Inference, Learn |
| Scene | `SampleScene`: camera, global 2D light, header objects ENVIRONMENT / MANAGERS / GAMEPLAY / UI |
| Editor script | `CustomEditor/Hierarchy/HierarchyOrganizer.cs` |
| Game code | **none**: `Assets/Scripts`, `Sprites`, `Prefabs`, `Audio` are empty |
| Resolution settings | desktop 1920×1080, web 960×600 |

The table above describes the `day-cycle` branch. **Correction:** game code does exist on `origin/mini-game` (cooking, energy, inventory, recipes, kitchen upgrades), which the first analysis did not check. See [IMPLEMENTATION_PLAN_FOUNDATION.md](../IMPLEMENTATION_PLAN_FOUNDATION.md) for that inventory. The Manager table in section 3 is superseded by the proposals in [ARCHITECTURE_DECISIONS.md](../ARCHITECTURE_DECISIONS.md) once approved. Stale `.csproj` files at the root are ignored.

## 2. Prototype architecture (reference only, do not port as is)
- One script, global mutable state (`S`, `scene`, `pot`, `shop`, `battle`, `draft`).
- One `requestAnimationFrame` loop: `update` then full redraw.
- UI built as HTML strings, one delegated click handler with an action table.
- Rules mixed with presentation (e.g. customer logic, phase changes, toasts in one function).

| Risk in prototype | Effect | Avoid in Unity by |
|---|---|---|
| Two-variable phase state plus window name | hard-to-see invalid combinations | one phase enum, explicit transitions |
| Direct calls everywhere | tight coupling | C# events from systems to views |
| Stringly-typed IDs (`"dmg_1"`, `"shield.barrier"`) | silent typos | enums or asset references |
| Spell behavior as `if` chain | grows with each spell | effect types on data assets |
| No error isolation | one exception freezes the game (B-12) | small components; validate transitions |
| Duplicate logic (two book UIs; shield condition) | drift | shared view and single rule |

## 3. Proposed architecture (needs approval per feature)
Governed by [DEVELOPMENT_PRINCIPLES.md](../DEVELOPMENT_PRINCIPLES.md). Keep it small: one scene, Managers as coordination points, plain C# rules, ScriptableObject content, thin views.

```mermaid
flowchart LR
  SO[ScriptableObject content] --> MGR[Managers: one system each]
  MGR --> RULES[Plain C# rules and state]
  VIEWS[Views] -- commands --> MGR
  MGR -- events --> VIEWS
```

### Managers
None exist yet. Each one is created only when the first feature that needs it is approved.

| Manager | Single responsibility | Owns (only writer) | Features |
|---|---|---|---|
| `GameManager` | run lifetime: new game, restart, end. Stays thin | run result | F-010, F-056, F-057 |
| `PhaseManager` | day number, phase transitions, daily resets | day, phase | F-002 |
| `InventoryManager` | ingredients, goods, shelf, inks | stock | F-018, F-024 |
| `EconomyManager` | gold and reputation transactions | gold, reputation, peak | F-030 |
| `KitchenManager` | pot, recipes, energy | energy, known recipes, log | F-019–F-023, F-026 |
| `ShopManager` | open phase, customers, sales | shop session, shop level | F-025, F-027–F-029, F-031 |
| `VendorManager` | stalls, affinity, purchases | affinity | F-011–F-017 |
| `JobManager` | party jobs, briefing, scroll handover | current job | F-032–F-034, F-040 |
| `ScrollManager` | writing desk, study | tomes, learned, study, best accuracy | F-036–F-039 |
| `BattleManager` | battle session and result | battle, seen monsters | F-041–F-051 |
| `UIManager` | windows, pause, toasts | open window | F-003–F-007 |
| `SaveManager` | later, if approved | persistence | F-058, F-062 |

- Customers stay inside `ShopManager` until their behavior justifies a `CustomerManager`.
- No separate `DayManager` or `DeliveryManager` yet: day advance is a phase transition, and handover is small. Revisit after Q1 and Q2 in [OPEN_QUESTIONS.md](OPEN_QUESTIONS.md).
- No global `EventManager`/event bus: each Manager publishes its own C# events.

### Communication rules
1. Only the owner writes a piece of data; others call its methods (for example `EconomyManager.TrySpend`).
2. Calls go toward lower-level services (Inventory, Economy); notifications come back as events. No cycles.
3. References are wired explicitly in one setup point in the scene and checked at startup. No singletons by default.
4. Subscribe in `OnEnable`, unsubscribe in `OnDisable`.
5. Views never modify state directly.

### Folders and assemblies
Organized by feature so developers work in separate folders.
```
Assets/Scripts/Core/              shared types, events, state (no UI)
Assets/Scripts/Features/<Name>/   Kitchen, Shop, Vendors, Scrolls, Battle ...
    Rules/  Data/  Views/  <Name>Manager.cs
Assets/Data/<Name>/               content assets
Assets/Tests/EditMode/
```
Start with a few assembly definitions (Core, Game, Tests). Add more only when needed.

### Plain C# rule classes (used by Managers)
`CookingRules`, `ShopSimulation`, `JobGenerator` (seeded), `StrokeScorer` (shared by stir and glyph), `BattleSimulation` (fixed step). Run data is one serializable `GameState`, split into sections that match the owners above.

### System documentation template
For every implemented system record: location, scripts, Managers it talks to, data read and modified, events published and listened to, dependents, and scene setup.

### Data assets
`IngredientDef`, `RecipeDef` (ingredient requirements and order), `InkDef`, `SpellDef` (type, tier, mode, cooldown, effect), `MonsterDef`, `VendorDef` (stock, lines), `BalanceConfig` (the prototype's `CFG`).

### UI technology
Recommendation: **uGUI with TextMeshPro**, since both are present and DOTween works directly with them. UI Toolkit is the alternative. Please confirm (Q8).

## 4. Technical risks for the port
| Risk | Detail | Mitigation |
|---|---|---|
| **Thai text** | the default TMP font has no Thai glyphs; Thai has stacked marks and no spaces between words | choose a Thai font early, test mark placement and line breaking before building screens |
| Emoji as art | items and vendors are emoji; they will not carry over | need icon sprites (Q9) |
| Missing art | prototype PNGs are not in the project | obtain source files |
| Drawing feel | stroke capture and scoring must be resolution independent | normalize to a 300×300 reference space |
| Frame-rate dependence | battle timers tied to frames | fixed-step simulation |
| Randomness | untestable if unseeded | inject a seeded random source |
| Third-party editor packs | Gaskellgames adds editor code | keep game assemblies independent of it |

## 5. As built (2026-12-14)
The foundation on `day-cycle` is described in [FOUNDATION.md](../FOUNDATION.md) and decided in [ARCHITECTURE_DECISIONS.md](../ARCHITECTURE_DECISIONS.md). It replaces the Manager table in section 3: only `GameManager` and `SaveManager` exist; other Managers are added when their features need them.
