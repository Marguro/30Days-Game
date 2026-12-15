# Foundation Implementation Plan (Phase A + B)

**Status: historical plan.** Implemented without merging `mini-game`; see [FOUNDATION.md](FOUNDATION.md) and [ARCHITECTURE_DECISIONS.md](ARCHITECTURE_DECISIONS.md) for what was actually built.
Jira: KAN-67 (day cycle), KAN-68 (game over and results), KAN-72 (save/load). KAN-78 (event spike) is documentation only: see [EventDesign/](EventDesign/).

## 1. Inspection results

### Branches
| Branch | Content |
|---|---|
| `day-cycle` (current) | template project, TextMeshPro, documentation. No game code |
| `origin/mini-game` @ `07fa99c` (author PPPairoj, not in `main`/`develop`) | cooking mini-game: about 3,700 lines, data assets, prefabs, scene `MeldingMiniGame`. Covers KAN-59, 60, 75, 76 ("In Review") |

A trial merge of `mini-game` into `day-cycle` reports **no conflicts**.

### Existing systems (on `mini-game`)
| Need | Existing | State lives in | Gap |
|---|---|---|---|
| Money | `Upgrades.Wallet` | ScriptableObject | no reset or restore |
| Energy | `PlayerEnergy.Energy`, `EnergyUI` | ScriptableObject | no reset or restore; `Refill()` ready for a day system |
| Kitchen level | `KitchenProgress`, `KitchenLevels`, `KitchenEnergy`, `UpgradeUI` | ScriptableObject | no reset or restore |
| Inventory (materials and products) | `Items.Inventory`, `Item` | ScriptableObject | no reset or restore; no stable item ID |
| Recipes and experiments | `RecipeList`, `RecipeProgress`, `Recipe` | ScriptableObject | only `ForgetEverything`; no stable recipe ID |
| Cooking | `MeldingPotController`, `PotCooking`, `PotContents` | scene | no phase check; "Leave" is a TODO |

**Not present anywhere:** Managers, day/phase, reputation, shop level, shelf, ink, spells, monsters, affinity, delivery parties, events, save/load, main menu, result screen, Thai font, assembly definitions, tests.

**Project convention:** shared state is a ScriptableObject asset that starts from Inspector values and raises `Changed`. There are no singletons and no Managers. This plan follows it.

### Differences between sources
| Topic | Prototype | Jira / this request / teammate code | Plan |
|---|---|---|---|
| Day limit | ends at day 30 | no limit (KAN-67, request); epic KAN-53 still says 30 days | no limit |
| Energy refill | when preparation starts | every morning, at day change | refill on Night → Delivery |
| Kitchen | 200/450/900, max 16 | teammate: 200/500/1000, max 15 | keep asset data; designer decides |
| Recipes, prices, yield | 15 recipes, yield 2–3 | teammate: different list, score-based yield (KAN-60) | keep teammate's; out of scope |
| Selling | automatic | KAN-55: player picks the item | out of scope; note for KAN-55 |
| Spec file | website | KAN-44 cites `prototype_v2/prototype.html`, not in the repo | please share if it differs |

## 2. Dependency map
```mermaid
flowchart TD
  M[Merge mini-game] --> A[asmdefs + test setup]
  A --> DC[DayCycle asset]
  A --> REP[Reputation, ShopProgress assets]
  DC --> GM[GameManager lifecycle]
  REP --> GM
  GM --> HUD[HUD, phase button, message]
  DC --> HUD
  DC --> EN[Energy + pot phase gate]
  GM --> RES[Game result + best record]
  GM --> SAVE[SaveManager]
  EN --> SAVE
  RES --> SAVE
```

## 3. Design

### 3.1 DayCycle (asset, like `Wallet`)
- Data: `Day`, `Phase` (`Delivery, Preparation, Opening, EndOfDay, Night`), `IsRunActive`.
- Only one way forward: `bool TryCompletePhase(DayPhase expected)`. It fails if `expected` is not the current phase, so a double press cannot skip. `Day` and `Phase` have no public setters.
- Night → Delivery, in this order: day +1, energy max from kitchen level, refill, then events.
- Events: `PhaseExited`, `PhaseEntered`, `DayStarted`, `Changed`.
- Gameplay that must finish before a phase ends (later: handover and battle, customers) registers a blocker that returns a reason.
- Phases without gameplay yet have a button that only advances.

### 3.2 Phase restrictions
`[SerializeField] PhaseRestriction` (allowed phases + Thai message) on any feature. The **logic** calls `TryUse(dayCycle, out message)`; the UI only mirrors it. First user: `PotCooking.StartCooking` (Preparation and Opening).

### 3.3 GameManager (scene component)
States: `MainMenu, Initializing, Loading, Playing, GameOver, Ending`, with a fixed table of legal transitions. It starts a new run, continues a run, ends a run and returns to the menu. It contains no gameplay rules.
- Defeat: listens to `Reputation.Changed`; at 0 it sets `IsRunActive=false` once, then shows the result.
- Victory: `RequestEnding(EndingRequest)` is the only entry, for the future event system. Nothing calls it yet.

### 3.4 Game result and best record
- Shown: days played, win/lose, shop level, grade.
- Grade (prototype formula, in a config asset): `reputation + 3×battleWins + min(money/100, 50)`; S ≥170, A ≥130, B ≥90, else C. Battle wins are 0 until battles exist.
- Best record ranking, **proposed**: win over loss, then score, then days. Stored in `records.json`, separate from the run.

### 3.5 Save / Load
- `SaveService` (plain C#): JSON with `version`; write to temp file, then replace; keep one `.bak`; validate; unreadable → try backup → otherwise offer New Game. Never throws to gameplay.
- `SaveManager`: gathers **sections** from their owners, so no gameplay class touches files. A new system adds its own section; missing sections and fields get defaults.
- Stable string IDs on `Item` and `Recipe`, resolved through a content database asset.
- Load order: kitchen level → energy max → current energy. Loading never refills.
- Autosave at each phase change, on pause and on quit. A finished run's save is deleted.

| Required data | Now | Later, added by |
|---|---|---|
| Money, reputation, peak | yes | |
| Day, phase | yes | |
| Materials, products | yes | |
| Recipe book, experiments | yes | |
| Shop level, kitchen level, energy | yes | |
| Shelf | | KAN-56 |
| Ink | | KAN-62 |
| Tomes, study, learned spells | | KAN-70, 71 |
| Custom spell names | | KAN-73 |
| Monster book | | KAN-74 |
| Affinity, purchase counts | | KAN-58 |
| Pending party and scrolls | | KAN-63 |

Acceptance items "all listed data is saved" and "load while writing a spellbook" **cannot be met yet**, because those systems do not exist. When KAN-61 is built, sealed spells are saved; a half-drawn stroke is not (as in the prototype).

## 4. Files

**New** (under `Assets/Scripts/Game/`, data in `Assets/Data/Game/`)
| Script | Responsibility |
|---|---|
| `DayCycle/DayCycle.cs`, `DayPhase.cs`, `PhaseRestriction.cs` | day, phase, rules |
| `State/Reputation.cs`, `ShopProgress.cs` | reputation and peak; shop level |
| `Flow/GameManager.cs` | lifecycle |
| `Result/GameResult.cs`, `ResultConfig.cs` | grade and ranking |
| `Save/SaveManager.cs`, `SaveService.cs`, `SaveData.cs`, `ContentDatabase.cs` | persistence |
| `UI/HudView.cs`, `PhaseActionView.cs`, `MessageView.cs`, `MainMenuView.cs`, `GameResultView.cs` | presentation only |
| `Assets/Tests/` | EditMode and PlayMode tests |
| `Assets/Scenes/Main.unity` | menu, HUD, result panels and the pot prefabs |

**Modified (teammate's code, additive only)**
| Script | Change |
|---|---|
| `Wallet`, `Energy`, `Inventory`, `RecipeProgress`, `KitchenProgress` | `ResetToStart()` and `Restore(...)` |
| `Item`, `Recipe` | stable ID |
| `PotCooking` | phase check |
| `ResultUI` | implement "Leave" (close the pot) |

Plus one runtime `.asmdef` over `Assets/Scripts` and an editor one for `Recipes/Editor`, so tests can reference the code. `SampleScene` and `MeldingMiniGame` stay as they are.

## 5. Risks
| Risk | Mitigation |
|---|---|
| A build keeps ScriptableObject state between runs; New Game would keep old money and items | explicit `ResetToStart()` |
| Unity can unload an unreferenced asset on scene change and lose its state | one gameplay scene; `GameManager` references all state assets |
| Editing files the teammate is still working on | tell PPPairoj first; small additive changes |
| Play mode writes live values into `.asset` files, causing merge conflicts | do not commit play-state changes |
| No Thai font: "วันที่ 1" would render as boxes | add a font before HUD work |
| Game over has no natural trigger yet (nothing changes reputation) | test by script; real triggers come with KAN-55 and KAN-66 |
| The Unity editor is open on this project | tests run inside the editor or with it closed |

## 6. Order and test checklist
| Step | Tests |
|---|---|
| 1. Merge, asmdefs | project compiles; mini-game still plays |
| 2. DayCycle, state assets | every legal transition; wrong `expected` rejected; double press; day +1 exactly once; five days; day 31+ |
| 3. GameManager, HUD, phase button | state table; HUD text "วันที่ N"; button label per phase |
| 4. Energy and pot gate | spend; insufficient; refill at day change, no carry-over; kitchen upgrade; cooking blocked outside its phases with message |
| 5. Result and records | reputation 0 once; both buttons; first-time player; ranking |
| 6. Save / load | round trip; load at Night; no refill on load; missing, corrupted, truncated, newer-version file; New Game clears run, keeps records |

## 7. Approval needed
1. Merge `origin/mini-game` into `day-cycle` first. Without it, energy, money and inventory would be built twice.
2. The architecture above (ADR-001 to 004 in [ARCHITECTURE_DECISIONS.md](ARCHITECTURE_DECISIONS.md)), including the changes to teammate code.
3. New game starts at **Day 1, Delivery** with nothing to hand over (keeps the five-phase rule; the prototype starts at Preparation).
4. Thai font: download Noto Sans Thai (open licence) from Google Fonts, or you supply one.
5. Best-record ranking: win, then score, then days.
