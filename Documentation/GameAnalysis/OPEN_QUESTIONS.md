# Open Questions

## Decisions for you
| ID | Question | Recommendation |
|---|---|---|
| Q1 | Does "Delivery" mean the prototype's scroll handover, or goods delivered to the shop (not in the prototype)? | scroll handover, as observed |
| Q2 | Endless days, or the prototype's 30-day ending? If endless: how do bosses, the main-party story and scaling continue? | endless with a repeating 10-day boss cycle; cap scaling |
| Q3 | Where does battle sit in your five-phase loop? | inside Delivery |
| Q4 | Should the element glyph be required to pass (B-03)? | require a minimum on the inner glyph |
| Q5 | Should sealed spells be removable (B-11)? | yes, without refunding ink |
| Q6 | Fix the Roc boss (B-02), and where should it appear? | include it in the day-10/20 pool |
| Q7 | Save system: needed, and when may the player save? | autosave at each preparation start |
| Q8 | uGUI or UI Toolkit? | uGUI |
| Q9 | Where do final art and icons come from? Can you provide the prototype PNG sources? | provide originals |
| Q10 | Target platform and input (PC, web, mobile)? Affects touch and resolution. | decide before UI work |
| Q11 | Thai only, or localization from the start? | keep strings in data so it can be added |
| Q12 | May I remove the stale root `.csproj` files? Unity regenerates the current ones. | your call; nothing depends on them in this analysis |
| Q13 | Are the prototype numbers final? Its own code comment calls spell cooldown and power placeholders. | treat all balance values as editable data |

## Unverified or partly verified behavior
- Touch and mobile (F-068), other browsers and window sizes.
- Softlock B-16 (derived from code, not reproduced).
- Legendary ink unlock and a successful ink purchase (F-016).
- "Use recipe" and repeat buttons (F-022); mastery-table shortcut (F-053).
- Filling a scroll to 3 spells (F-036); keys 3 and 4.
- Boss area attack, enrage, resistance and shield-element bonus (F-046, F-047).
- Boss warning toasts and most main-party lines (F-055, F-034).
- Higher vendor greeting tiers (F-012).
- Balance and pacing over a full 30-day run.

## Technical uncertainties
- Thai rendering and line breaking in TextMeshPro.
- Whether unused code (walking in town) reflects a planned feature.
- Whether the website will keep changing; if so, agree which snapshot is the baseline.
