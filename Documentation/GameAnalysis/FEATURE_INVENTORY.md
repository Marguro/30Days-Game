# Feature Inventory

Details: [FEATURE_SPECIFICATIONS.md](FEATURE_SPECIFICATIONS.md).

**Status:** V = VERIFIED · P = PARTIALLY VERIFIED · U = UNVERIFIED · N = NOT PRESENT
**Method:** UI = real clicks/keys in the browser · SCRIPT = driven from the page console through the game's own functions, buttons or synthetic pointer strokes · STATE = values set by script to reach late content · CODE = read in source only

| Count | Value |
|---|---|
| Entries | 68 |
| Verified | 47 |
| Partially verified | 13 |
| Unverified | 1 |
| Not present | 7 |

**Note:** the Status column describes the prototype, not the Unity project. In Unity, `day-cycle` implements none of these; `origin/mini-game` implements versions of F-019–F-023 and F-026 (not yet reviewed against these specs, not merged).

| ID | Feature | Category | Status | Method |
|---|---|---|---|---|
| F-001 | Title screen and start | Core / UI | V | UI |
| F-002 | Day and phase state machine | Day management | V | UI, SCRIPT |
| F-003 | HUD | UI | V | UI |
| F-004 | Contextual action bar | UI | V | UI |
| F-005 | Goal tip banner | UI | V | UI |
| F-006 | Toast notifications | UI | V | UI |
| F-007 | Modal windows and pause | UI / State | V | UI, SCRIPT |
| F-008 | Keyboard and pointer input | UI | P | UI, SCRIPT |
| F-009 | Responsive scaling | UI | P | UI |
| F-010 | Game state, new game, restart | State | V | SCRIPT |
| F-011 | Town map | Town | V | UI |
| F-012 | Vendor stall screen | Town / NPC | P | UI |
| F-013 | Vendor small talk | NPC | V | UI |
| F-014 | Affinity and discount | NPC / Economy | V | UI, STATE |
| F-015 | Ingredient purchasing | Economy | V | UI |
| F-016 | Ink purchasing and unlock | Economy / Progression | P | UI, STATE |
| F-017 | Spell tome purchasing | Progression | V | STATE |
| F-018 | Inventory and bag | Inventory | V | UI |
| F-019 | Pot ingredient selection | Preparation | V | UI |
| F-020 | Stirring gesture mini-game | Preparation | V | SCRIPT |
| F-021 | Recipe resolution and yield | Preparation | V | SCRIPT |
| F-022 | Recipe book and repeat | Preparation | P | UI, SCRIPT |
| F-023 | Kitchen energy | Time / Resource | V | UI, STATE |
| F-024 | Shelf stocking | Inventory | V | UI, SCRIPT |
| F-025 | Shop expansion | Progression | V | STATE |
| F-026 | Kitchen upgrade | Progression | V | STATE |
| F-027 | Opening the shop | Shop operation | V | UI |
| F-028 | Customers | Customer system | V | UI |
| F-029 | Sales and income | Economy | V | UI |
| F-030 | Reputation | Progression | V | UI, STATE |
| F-031 | Closing and daily summary | End of day | V | UI |
| F-032 | Party job generation | Jobs | V | SCRIPT |
| F-033 | Leader visit and briefing | NPC | V | UI |
| F-034 | Main party storyline | NPC / Narrative | P | STATE, CODE |
| F-035 | Night phase and desk access | Night | V | UI |
| F-036 | Scroll writing desk | Night | P | UI, SCRIPT |
| F-037 | Glyph accuracy scoring | Night | V | SCRIPT |
| F-038 | Sleep and empty-scroll warning | Night | V | SCRIPT |
| F-039 | Night study | Night / Progression | V | STATE |
| F-040 | Morning scroll delivery | Delivery | V | UI |
| F-041 | Battle setup and scaling | Battle | V | UI, STATE |
| F-042 | Automatic casting | Battle | V | SCRIPT |
| F-043 | Active spells | Battle | V | UI, SCRIPT |
| F-044 | Targeting | Battle | V | SCRIPT |
| F-045 | Spell catalogue and effects | Battle | V | SCRIPT |
| F-046 | Elements and weaknesses | Battle | P | SCRIPT, CODE |
| F-047 | Enemy behaviour | Battle | P | SCRIPT, CODE |
| F-048 | Basic attack | Battle | V | SCRIPT |
| F-049 | Battle speed and feedback | Battle / UX | V | SCRIPT |
| F-050 | Result and rewards | Battle / Economy | V | UI, STATE |
| F-051 | Monster and boss catalogue | Content | V | SCRIPT, CODE |
| F-052 | Monster book | Knowledge | V | UI |
| F-053 | Spell book and mastery matrix | Knowledge | P | UI |
| F-054 | Difficulty progression | Progression | P | STATE, CODE |
| F-055 | Boss schedule and warnings | Events | P | SCRIPT, CODE |
| F-056 | Ending and grade | Progression | V | STATE |
| F-057 | Game over | State | V | STATE |
| F-058 | Best-day record | Save / Load | V | UI |
| F-059 | Visual feedback and animation | Feedback | P | UI |
| F-060 | Art and rendering | Presentation | V | UI, CODE |
| F-061 | Audio | Audio | N | SCRIPT, CODE |
| F-062 | Save/load of a run | Save / Load | N | UI, CODE |
| F-063 | Settings / pause menu | UI | N | CODE |
| F-064 | Player movement | Core | N | SCRIPT, CODE |
| F-065 | Event system | Events | N | CODE |
| F-066 | Endless day progression | Day management | N | STATE, CODE |
| F-067 | Tutorial | UX | N | CODE |
| F-068 | Touch / mobile support | Platform | U | CODE |

**Inaccessible content:** one item. The Gale Roc boss (in F-051) can never be selected.

## Implementation on `day-cycle` (2026-12-14)
| ID | State in Unity |
|---|---|
| F-002 | implemented and tested: five phases, Delivery first, no day limit |
| F-010 | implemented and tested |
| F-003 | partial: day, phase, energy, money, reputation; no shelf, bag or book |
| F-004, F-006, F-007 | partial: phase button, messages, menu and result screens; no modal or pause system |
| F-023 | partial: energy, refill, activity cost; kitchen upgrade logic only |
| F-030 | partial: value, peak, defeat at 0; no gameplay changes it |
| F-056 | replaced: result screen and grade; victory only through `RequestEnding`; no day-30 end |
| F-057, F-058 | implemented and tested |
| F-062 | implemented and tested for existing data |
| all others | not implemented |
