# Day and Phase System

## Intended loop versus prototype
Intended: **Delivery → Shop Preparation → Shop Opening → End of Day → Night → Next Day**, endless.

| Intended phase | Prototype | Verdict |
|---|---|---|
| Delivery | Morning scroll handover, then battle; absent on day 1 | Exists, but may not mean what you mean (Q1) |
| Shop Preparation | Morning: town, cooking, shelf, upgrades | Exists |
| Shop Opening | Passive selling | Exists |
| End of Day | Job offer and a summary toast | **Partial**: no summary screen |
| Night | Scroll writing, tome study | Exists |
| Next Day | Instant transition on sleep | **Partial**: no transition screen, ends at day 30 |
| (not listed) Battle | Semi-auto fight | Exists; needs a place in the loop (Q3) |

**Needs design or implementation:** end-of-day summary, endless progression (with boss and story cycle, scaling caps), save/load, goods delivery if that is what "Delivery" means.

## Phase details

### 1. Delivery (`deliver`, from day 2)
- **Entry:** sleep. Day +1, `talked` cleared, study ticks down, shop data cleared.
- **Actions:** hand over scrolls (leader click or button); bag and book.
- **Events:** study-complete toast.
- **Exit:** leader leaves the screen → `battle`.
- **Passes on:** `job.members[].spells`, `job.foes`.

### 1b. Battle (`battle`)
- **Entry:** automatic. **Actions:** target, active skills, speed.
- **Exit:** all enemies or all allies down → result window → preparation, ending or game over.
- **State changes:** gold, reputation, wins/losses, seen monsters, best day.
- **On "next day" button:** `job=null`, energy refilled, new shop record.

### 2. Preparation (`morning`)
- **Entry:** new game or battle result.
- **Objects:** pot, shelf, map, upgrade window.
- **Actions:** talk, buy, cook, stock, upgrade, open.
- **Exit:** Open shop with ≥1 item. No time limit, cannot be skipped.
- **Passes on:** shelf and storage.

### 3. Opening (`open`)
- **Entry:** open button. **Actions:** cook, stock, restock all (no town).
- **Events:** customers arrive every 1.7 s.
- **Exit:** queue and floor empty → `evening`. Reputation 0 → game over.
- **Passes on:** gold, reputation, leftovers.

### 4. End of day (`evening`)
- **Entry:** closing. Job generated for day+1. Summary toast.
- **Actions:** none needed; leader walks in and talks.
- **Exit:** acknowledging the dialogue → `night`.
- **Passes on:** `job` (target, hint, members).

### 5. Night (`night`)
- **Entry:** job accepted. **Actions:** desk, books, shelf hotspot.
- **State changes:** ink consumed, spells stored on the job, best-accuracy table.
- **Exit:** sleep (warning if a scroll is empty; study choice) → delivery.

### Next day
Not a phase of its own; it is the delivery entry step.

## Data lifetime
| Lifetime | Data |
|---|---|
| Whole run | day, gold, reputation, peak reputation, ingredients, storage, shelf, known recipes, cooking log, last pot, shop and kitchen level, inks, tomes, learned, study, affinity, purchase counts, seen monsters, best accuracy, wins/losses, unlock notices |
| Reset daily | vendor `talked` (at sleep), energy (after battle), shop counters |
| Per job | party, foes, hint, scroll spells |
| Per screen | pot slots, desk draft, battle object |
| Across reloads | best day only |

## Variation across days
Every day uses the same phases. Differences: day 1 has no delivery or battle; fight days 3, 6, … bring the main party; 10, 20, 30 bring bosses (10 and 20 with a random party); 30 ends the run; stats and party size scale with day.
