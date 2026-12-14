# Prototype Analysis

## Form
One HTML file with inline CSS and JavaScript (about 1,550 lines), a 960×540 canvas with HTML overlays, and five PNG images. No framework, no audio.

## Screens and states
| Screen | How reached | Evidence |
|---|---|---|
| Title | page load | `01-title` |
| Shop (preparation / open / evening / night / delivery) | main screen | `02`, `15`, `23` |
| Town map | M or button, morning | `03` |
| Vendor stalls ×4 (+ tome tab) | map | `04`–`07` |
| Cooking pot, stir, result, recipe book | pot | `08`–`11` |
| Shelf, upgrade windows | buttons | `12`–`14` |
| Dialogues (job, handover) | leader | `16`, `24` |
| Writing desk, monster book, spell book | stairs, night | `17`–`22` |
| Study prompt | sleeping with an unread tome | `27` |
| Battle, result | after handover | `25`, `26` |
| Ending, game over | day 30 / reputation 0 | `28`, `29` |
| Bag, monster book (HUD) | I / B | `30`, `31` |

## How it was tested
1. Played day 1 through day 2 with real clicks and keys.
2. Read the full source (downloaded once to a temporary folder, with your permission; it was not added to the project).
3. Drove the game's own functions from the page console: gesture strokes, all recipe combinations, all 12 spells, job sampling for days 2–30.
4. Set gold, reputation and day by script to reach upgrades, tomes, bosses, ending and game over.

**Limits:** no continuous 30-day playthrough, so balance and difficulty are unjudged. No touch device, no other browsers, one window size. No performance profiling. Screenshots taken after state injection show values normal play may not produce.

Your browser's best-day record (`scrollshop_best`) was 2 before testing and was restored to 2.

## Major findings
- The full day loop works end to end.
- The prototype's "delivery" is **handing scrolls to the party**, followed by a battle. There is no delivery of goods to the shop.
- Selling is passive: no pricing, no customer interaction.
- The player character does not move.
- A hard 30-day ending exists.
- Nothing persists across a reload except the best day.

## Bugs and limitations
| ID | Finding | Confirmed by | Severity | Feature |
|---|---|---|---|---|
| B-01 | Upgrade button opens the kitchen page with no tab selected, because the click data is passed as the tab name | play | Medium | F-025 |
| B-02 | Gale Roc boss is never chosen; monster book cannot reach 12/12 | sampling + code | Medium | F-032 |
| B-03 | Tracing only the outer shape scores 67% and passes; the element glyph is optional | script | Design | F-037 |
| B-04 | Shield element bonus tests the same condition twice; a second intended case may be missing | code | Low | F-046 |
| B-05 | Desk `B` key tab-toggle code is unreachable | code | Low | F-008 |
| B-06 | Shelf window can be opened from the canvas at night and in other phases | script | Low | F-024 |
| B-07 | Per-unit price rounding hides discounts on cheap goods | play | Low | F-014 |
| B-08 | Single toast slot drops simultaneous messages | play | Low | F-006 |
| B-09 | Energy is not refilled during the delivery morning | play | Possibly intended | F-023 |
| B-10 | Debuff description mentions effects no debuff spell has | code | Low | F-045 |
| B-11 | A sealed spell cannot be removed or replaced | code | Design | F-036 |
| B-12 | An exception in the game loop freezes the game (seen only after I injected an invalid state) | script | Robustness | F-002 |
| B-13 | Book page position survives restart | script | Trivial | F-010 |
| B-16 | Possible softlock: empty shelf, not enough ingredients or gold | code only | High if reproduced | F-027 |

## Unused code in the prototype
`player.x`, `CFG.walkSpeed`, `bestSpell`, `keys{}` (for movement), `draft.tab`, `booktab`/`tab`/`talkleader` actions. These suggest removed or planned features (walking in town). Do not treat them as requirements.

## Older artifacts in the workspace (not authoritative)
- Root-level `Game.Core.csproj`, `Game.DayCycle*.csproj`, `Game.Presentation.csproj`, etc. reference scripts that no longer exist in `Assets/Scripts`. They are leftovers of an earlier implementation. They were not used and not deleted.
- `Docs/` exists and is empty.
