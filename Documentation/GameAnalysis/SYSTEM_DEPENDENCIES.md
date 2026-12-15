# System Dependencies

## System map
```mermaid
flowchart TD
  DATA[Content data] --> STATE[Game state F-010]
  STATE --> PHASE[Phase machine F-002]
  PHASE --> UI[HUD, windows, toasts F-003..F-007]
  TOWN[Vendors F-011..F-017] --> INV[Inventory F-018]
  INV --> COOK[Cooking F-019..F-022]
  ENERGY[Energy F-023] --> COOK
  COOK --> SHELF[Shelf F-024]
  SHELF --> SELL[Selling F-027..F-029]
  SELL --> ECO[(Gold, reputation)]
  SELL --> EVE[Closing F-031]
  EVE --> JOB[Job F-032..F-034]
  JOB --> DESK[Desk F-036]
  GLYPH[Glyph score F-037] --> DESK
  BOOKS[Books F-052, F-053] --> DESK
  TOWN --> DESK
  STUDY[Study F-039] --> DESK
  DESK --> DEL[Delivery F-040]
  DEL --> BAT[Battle F-041..F-049]
  BAT --> RES[Result F-050]
  RES --> ECO
  RES --> END[Ending / game over F-056, F-057]
  ECO --> TOWN
  ECO --> SELL
  BAT --> BOOKS
```

## Matrix
Priority: P0 foundation, P1 core loop, P2 progression, P3 polish or new scope.

| Feature | Depends on | Affects | Priority |
|---|---|---|---|
| F-010 State | content data | all | P0 |
| F-002 Phases | F-010 | all gameplay | P0 |
| F-007 Windows/pause | F-002 | all screens | P0 |
| F-006 Toasts | — | most | P0 |
| F-003/04/05 HUD, actions, tip | F-002, F-010 | — | P0–P1 |
| F-018 Inventory | F-010 | cooking, shelf, desk | P0 |
| F-021 Recipes | content, F-018 | F-022, F-024 | P1 |
| F-019 Pot | F-018, F-023 | F-021 | P1 |
| F-020 Stir | F-019 | F-021 | P1 |
| F-023 Energy | F-002 | F-019 | P1 |
| F-024 Shelf | F-018 | F-027, F-029 | P1 |
| F-027/28/29 Selling | F-024, F-002 | gold, reputation | P1 |
| F-030 Reputation | F-010 | F-027, F-016, F-017, F-057 | P1 |
| F-031 Closing | F-028 | F-032 | P1 |
| F-011/12/15 Town and buying | F-010, F-018 | ingredients | P1 |
| F-032 Job generation | F-002, F-051 | F-033, F-041 | P1 |
| F-033 Briefing | F-032 | F-035 | P1 |
| F-037 Glyph score | content only | F-036, F-045 power | P1 |
| F-036 Desk | F-032, F-037, inks | F-040, F-041 | P1 |
| F-040 Delivery | F-036 | F-041 | P1 |
| F-041–F-048 Battle | F-040, F-045, F-046, F-051 | F-050 | P1 |
| F-050 Result | battle | gold, reputation, record | P1 |
| F-013/14 Talk, affinity | F-012 | prices, F-016 | P2 |
| F-016/17/39 Ink, tomes, study | F-030, F-014 | F-036 | P2 |
| F-022, F-052, F-053 Books | F-021, F-041, F-037 | player knowledge | P2 |
| F-025/26 Upgrades | gold | F-024, F-023 | P2 |
| F-034, F-055, F-056 Story, bosses, ending | F-032 | run arc | P2 |
| F-062 Save | stable F-010 | all | P2 (new) |
| F-061 Audio, F-063, F-067 | events from systems | — | P3 (new) |
| F-066 Endless | F-032, F-041, F-056 decisions | progression | decide before P2 |

## Relationships to watch
| Shared data | Writers | Conflict risk |
|---|---|---|
| Gold | vendors, upgrades, sales, battle | validate spending in one place |
| Reputation | sales, battle | two game-over paths |
| Shelf | player, customers | restock while a sale resolves |
| Energy | cooking, upgrade, day reset | reset timing (B-09) |
| Pause | every window | a per-system flag will drift; use one gate |
| Day number | sleep | scaling, job and study all read it; off-by-one risk |

## Build order constraints
- **First:** F-010, F-002, F-007, content data.
- **Independent once data exists** (pure logic, parallel work possible): F-021, F-037, F-032, battle math F-045/046.
- **Strict chain:** cooking → shelf → selling → job → desk → delivery → battle → result.
- **Cycle to avoid in code:** economy → unlocks → purchases → economy. Keep it through state, not direct references between systems.

## Implemented foundation (`day-cycle`)
```mermaid
flowchart LR
  UI[Views] --> GM[GameManager]
  GM --> GS[GameSession]
  GM --> SM[SaveManager] --> SS[SaveService]
  GS --> DC[DayCycle] --> EN[EnergySystem]
  GS --> EC[Economy]
  EN --> EC
  DC & EN & EC --> RS[(RunState)]
  CFG[GameConfig] --> GS
  EC -. ReputationDepleted .-> GM
```
No cycles between classes; the dotted line is an event.
