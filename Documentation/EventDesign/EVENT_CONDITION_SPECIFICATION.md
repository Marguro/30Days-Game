# Event Condition Specification

## Condition types
| Type | Parameters | Source | Available |
|---|---|---|---|
| Money | comparison, amount | `Wallet` | after merge |
| Reputation (current) | comparison, value | `Reputation` | foundation |
| Highest reputation | comparison, value | `Reputation` | foundation |
| Shop level | comparison, level | `ShopProgress` | foundation |
| Days played | comparison, day | `DayCycle` | foundation |
| Battles won | comparison, count | battle record | with KAN-66 |
| Kitchen level | comparison, level | `KitchenProgress` | after merge |
| Known recipes | comparison, count | `RecipeProgress` | after merge |
| Monsters seen | comparison, count | monster book | KAN-74 |
| Main-party wins | comparison, count | battle record | KAN-66 |
| Vendor affinity | vendor, value | affinity | KAN-58 |
| Spell learned | spell ID | study | KAN-71 |
| Flag set / event fired | ID | event history | E3 |

Comparisons: `≥ ≤ = > <`.

## Combining conditions
A tree of groups. Each group is **ALL** (AND), **ANY** (OR) or **NOT**, and may contain conditions or other groups. Empty ALL is true, empty ANY is false; the editor should warn on both.

```mermaid
flowchart TD
  R[ALL] --> A[day >= X]
  R --> B[ANY]
  B --> C[money >= M]
  B --> D[reputation >= V]
```
Reads as: day ≥ X **and** (money ≥ M **or** reputation ≥ V).

## Evaluation timing (chosen per event)
| Timing | Use for |
|---|---|
| Day start | story beats tied to elapsed time |
| Phase entry / exit | most events; predictable |
| After a battle | battle counts and results |
| On value change | thresholds that must react at once, such as money reached |

No per-frame polling. Value-change checks are marked when the value changes and evaluated at the next safe point, so an event never interrupts drawing, cooking or battle. Defeat is **not** an event and is not delayed.

## Firing rules
- **Priority:** higher first; equal priority by ID, so results are repeatable.
- **Repeat:** once (default), or repeatable with a cooldown in days.
- **Missable:** optional expiry (day or condition). Without one the event waits.
- **Exclusivity:** only one countdown event and one ending event may act at a time.
