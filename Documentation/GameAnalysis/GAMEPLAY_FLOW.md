# Gameplay Flow

## Whole run
```mermaid
flowchart TD
  T[Title F-001] --> P1[Day 1 preparation]
  P1 --> O[Shop open F-027..F-029]
  O --> E[Evening: job F-031..F-033]
  E --> N[Night: scrolls F-035..F-037]
  N --> S{Unread tome?}
  S -- yes --> ST[Pick study F-039]
  S -- no --> D
  ST --> D[Delivery, day +1 F-040]
  D --> B[Battle F-041..F-049]
  B --> R[Result F-050]
  R -- reputation 0 --> GO[Game over F-057]
  R -- final battle --> END[Ending F-056]
  R -- otherwise --> P[Preparation]
  P --> O
  O -- reputation 0 --> GO
  GO --> P1
  END --> P1
```

## Preparation loop
```mermaid
flowchart LR
  M[Town map] --> V[Vendor: talk, buy]
  V --> M
  M --> H[Shop]
  H --> K[Pot: choose 2-3] --> G[Stir 2-3 gestures] --> I[Goods in storage]
  I --> SH[Stock shelf] --> OPEN[Open shop]
  H --> U[Upgrades]
```

## Night loop
```mermaid
flowchart LR
  H[Hint from leader] --> BK[Monster book] --> C[Choose member, type, element, tier, ink]
  C --> DR[Trace glyph] --> SE{Accuracy >= 45%?}
  SE -- yes --> ADD[Spell added]
  SE -- no --> LOST[Ink lost]
  ADD --> C
  LOST --> C
  ADD --> SL[Sleep]
```

## State transitions
```mermaid
stateDiagram-v2
  [*] --> title
  title --> morning : Start
  morning --> open : Open shop (shelf not empty)
  open --> evening : all customers gone
  evening --> night : leader speaks
  night --> deliver : sleep
  deliver --> battle : hand over, leader leaves
  battle --> morning : result, next day
  battle --> gameover : reputation 0
  open --> gameover : reputation 0
  battle --> ending : day 30
  gameover --> morning : restart
  ending --> morning : restart
```

## A typical day for the player (from day 2)
1. Hand over last night's scrolls, watch and assist the battle, collect the reward.
2. Read the warning toast if tonight is a boss job.
3. Visit vendors: talk (free affinity), buy ingredients and ink.
4. Cook until energy or ingredients run out; fill the shelf.
5. Open; restock or cook more while customers come.
6. Hear the party's description of tonight's target.
7. Upstairs: identify the monster, write up to 3 spells per member.
8. Sleep; optionally start studying a tome.

## Interaction with later phases
| Player action | Later effect |
|---|---|
| Cooking choice and stock | sales and reputation today; leftovers carry over |
| Ink and tome purchases | scroll power from the next writing |
| Drawing accuracy, element, targets | battle outcome, reward, reputation |
| Reputation | tomorrow's customer count, unlocks, grade |
| Talking and buying | cheaper prices; Legendary ink |

## Randomness
Random: customer count bonus, wanted category and quantity, which product is bought, party size and names (non-main), monsters and hint line, stir gestures, enemy damage and target, dialogue lines.
Fixed: boss days and bosses, main-party days and lines, all prices and recipes.
