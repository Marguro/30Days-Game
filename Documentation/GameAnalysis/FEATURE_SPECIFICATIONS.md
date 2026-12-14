# Feature Specifications

Primary source: https://marguro.github.io/30Daysprototype/ (snapshot analysed 2026-12-14, `index.html`, SHA-256 `31f6a9751fe789327694019c1e227562fc38cda91923608d1fe464f8d7e4603e`).
`src:L123` means line 123 of that snapshot. Status and method codes are defined in [FEATURE_INVENTORY.md](FEATURE_INVENTORY.md). Bugs `B-xx` are listed in [PROTOTYPE_ANALYSIS.md](PROTOTYPE_ANALYSIS.md).

**Reading rule:** every statement under *Behavior* is what the prototype does. Suggestions appear only under *Proposal*.

Evidence files are in [`evidence/`](evidence/).

---

## A. Core, state and UI

### F-001 Title screen and start
- **Status:** VERIFIED (UI) · evidence `01-title`
- **Purpose/behavior:** Canvas title art plus a non-closable panel showing the best day reached (`-` if none) and a Start button.
- **Flow:** click Start → `newGame()` → shop scene, Day 1, morning preparation.
- **Preconditions/failure:** shown only on page load. There is no "continue" and no way back to the title.
- **Tech:** `scene='title'`; reads F-058. Key input is ignored on this screen. `src:L1512, L1545`
- **Performance:** title redraws 40 stars each frame; negligible.

### F-002 Day and phase state machine
- **Status:** VERIFIED (UI + SCRIPT)
- **Purpose:** drives the whole loop. Full description in [DAY_PHASE_SYSTEM.md](DAY_PHASE_SYSTEM.md).
- **Behavior:** `S.phase` ∈ `morning, open, evening, night, deliver, battle`; `scene` ∈ `title, shop, town, battle`. The day counter increases when the player sleeps (start of delivery), not when the new preparation phase starts.
- **State changes:** see the reset table in DAY_PHASE_SYSTEM.
- **Edge cases:** phases cannot be skipped. Day 1 has no delivery or battle.
- **Tech:** two independent variables (`scene`, `S.phase`) plus `modalName`; transitions are written inline in several functions. `src:L375, L808-836, L859-880, L1316`
- **Performance:** none.

### F-003 HUD
- **Status:** VERIFIED (UI) · evidence `02-day1-morning`
- **Behavior:** gold; reputation bar (red below 25%) and number; four-step phase indicator with label (morning, open, evening, night; delivery and battle use their own labels); day number; shelf used/capacity; energy pips; Bag and Book buttons.
- **Availability:** every non-title scene. Hidden behind full-screen windows.
- **Tech:** DOM string rebuilt every frame and applied only when changed (`hudCache`). Reads gold, rep, phase, day, shelf, energy. `src:L410-422`
- **Performance:** `hud()` is called twice per frame and builds the string both times (`src:L1534-1535`).

### F-004 Contextual action bar
- **Status:** VERIFIED (UI)
- **Behavior:** buttons depend on phase. Morning: Map (M), Pot, Shelf, Upgrade, **Open shop** (highlighted). Open: Pot, Shelf, **Restock all**. Night: **Go upstairs**. Delivery (leader arrived): **Hand over scrolls**. Evening: none.
- **Preconditions:** hidden while any window is open.
- **Tech:** `renderActions()`, cached string. `src:L1262-1272`
- **Performance:** string built every frame.

### F-005 Goal tip banner
- **Status:** VERIFIED (UI)
- **Behavior:** one-line instruction per phase. In the open phase it shows remaining customers, stock count and energy.
- **Tech:** `curTip` set in `drawShop()` and read by `hud()`. `src:L1449-1455`
- **Note:** this is the only onboarding in the game (see F-067).

### F-006 Toast notifications
- **Status:** VERIFIED (UI)
- **Behavior:** single message slot, visible 2.4 s; a new message replaces the old one.
- **Edge cases:** simultaneous messages are lost; unlocking Rare and Epic ink together showed only Epic (B-08).
- **Tech:** `toast(msg)` called from most systems. `src:L401-402`

### F-007 Modal window system and pause
- **Status:** VERIFIED (UI + SCRIPT)
- **Behavior:** one window at a time (`modalName`). While any window is open, shop customers, leader movement and battle are frozen. Confirmed for pot, shelf and bag (battle).
- **Closing:** Esc or a close button for map, bag, shelf, upgrade, book, pot, desk. Dialogue, sleep-confirm, study and result windows must be answered. Esc in a stall returns to the map.
- **Tech:** `modal(html, closable, name)`, `closeModal()`, delegated click handler on `button[data-act]` with an action table (`ACT`). `src:L393-400, L1285-1345`
- **Performance:** whole window HTML is rebuilt on every change (stall purchase, desk option change), which also resets input focus.

### F-008 Input: keyboard and pointer
- **Status:** PARTIALLY VERIFIED (M, B, I, Esc, Tab, 1, 2 confirmed; 3, 4, Enter in the name box and touch not exercised)
- **Behavior:** pointer for everything; keys M map (morning only), B book (book inside pot/desk), I bag, Esc close, Tab next ally in battle, 1–4 use that ally's first ready active spell.
- **Canvas hotspots:** pot, any shelf, stairs (bottom-right, night), party leader.
- **Edge cases:** a second `KeyB` handler for the desk is unreachable (B-05). Shelf hotspot works in every shop-scene phase, including night (B-06).
- **Tech:** `keys{}` is recorded but nothing reads it for movement. `src:L1273-1282, L1339-1369`

### F-009 Responsive scaling
- **Status:** PARTIALLY VERIFIED (one window size)
- **Behavior:** fixed 960×540 stage scaled uniformly to fit the window, letterboxed. Pointer coordinates are converted back.
- **Tech:** `fit()` on resize. `src:L1543-1544`

### F-010 Game state, new game and restart
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** all run data lives in one object `S`. Start values: 150 gold, 30 reputation (max 100), shop and kitchen level 0, energy 6, ink Common×4, ingredients meat 2, veg 2, grain 2, fruit 1, water 3, red root 2, cool leaf 1, detox grass 1.
- **Flow:** restart from game over or ending creates a fresh `S`.
- **Edge cases:** book page indices survive a restart (B-13).
- **Tech:** `newGame()`, `src:L377-387`.

---

## B. Town and purchasing (preparation phase)

### F-011 Town map
- **Status:** VERIFIED (UI) · evidence `03-town-map`
- **Behavior:** window with four vendor buttons showing affinity x/10, over a painted town backdrop.
- **Availability:** morning preparation only; otherwise a toast explains why.
- **Flow:** action button or M → pick vendor → F-012. Close with Esc.
- **Tech:** `openMap()`, `SPOTS`. `src:L493-550`. A 2200 px scrolling town is drawn behind it, but the player cannot walk in it.
- **Performance:** town backdrop (parallax houses) is redrawn every frame behind the window.

### F-012 Vendor stall screen
- **Status:** PARTIALLY VERIFIED (greeting tier 1 and purchase reactions seen; higher greeting tiers not seen) · `04-vendor-food`, `06-ink-stall`
- **Behavior:** full-screen stall: awning, typewriter speech bubble (26 ms per character), bobbing portrait emoji, mood emoji, 10 affinity hearts, discount %, gold pill, item rows. Purchase shows floating cost; failed purchase shakes the row.
- **Vendors:** ยายมะลิ (herbs), ลุงเบิ้ม (meat, veg, grain), น้องธารา (water, fruit), จอมเวทโอม (ink and spell tomes).
- **Dialogue sets:** greeting per affinity tier (0–2, 3–6, 7+), 3 small-talk lines, 2 thank-you lines, 1 not-enough-money line, 2 affinity-up lines. `src:L501-532`
- **Tech:** `openStall(id, opt)` re-renders the whole screen after every action.
- **Performance:** full DOM rebuild and animation restart per purchase; `setInterval` typewriter cleared before each line.

### F-013 Vendor small talk
- **Status:** VERIFIED (UI) · `05-vendor-talk-discount`
- **Behavior:** +1 affinity, once per vendor per day; button then disabled.
- **State:** `S.talked[vendor]` (cleared at sleep), `S.affinity[vendor]` (cap 10).

### F-014 Affinity and discount
- **Status:** VERIFIED (UI + STATE)
- **Behavior:** +1 per talk; +1 each time the lifetime units bought from that vendor cross a multiple of 5. Discount 3% per point (max 30%). Unit price = `max(1, round(base × (1 − affinity × 0.03)))`, then multiplied by quantity.
- **Edge cases:** rounding per unit means cheap goods can show no discount (vegetables stayed 6 at 6%) (B-07). Each ink or ×1 purchase counts as one unit. Tomes do not count.
- **Also affects:** Legendary ink needs ink affinity 10.
- **Tech:** `price()`, `addBought()`. `src:L551, L591-595`

### F-015 Ingredient purchasing
- **Status:** VERIFIED (UI)
- **Actions:** buy 1 or buy 5.
- **Preconditions:** enough gold for the whole quantity; otherwise refusal line, no change.
- **State:** gold −, ingredient +, affinity counter +. No stock limit.

| Ingredient | ID | Base price | Vendor |
|---|---|---|---|
| Meat เนื้อสัตว์ | meat | 12 | food |
| Vegetable ผัก | veg | 6 | food |
| Grain ธัญพืช | grain | 5 | food |
| Fruit ผลไม้ | fruit | 7 | water |
| Clean water น้ำสะอาด | water | 3 | water |
| Red root รากเลือด | herbR | 10 | herb |
| Cool leaf ใบเย็น | herbB | 9 | herb |
| Detox grass หญ้าแก้พิษ | herbG | 9 | herb |

### F-016 Ink purchasing and unlocking
- **Status:** PARTIALLY VERIFIED (Common offered, insufficient-gold refusal, Rare/Epic buttons after unlock; a successful ink purchase and the Legendary unlock not exercised)
- **Behavior:** one bottle per click.

| Ink | Power × | Price | Unlock |
|---|---|---|---|
| Common | 1.0 | 8 | always |
| Rare | 1.35 | 22 | peak reputation ≥ 40 |
| Epic | 1.75 | 48 | peak reputation ≥ 60 |
| Legendary | 2.4 | 100 | peak reputation ≥ 80 **and** ink-vendor affinity 10 |

- **State:** `S.inks[4]`, `S.peak` (highest reputation ever, so unlocks never revert), `S.inkSeen` (unlock toast shown).
- **Performance:** unlock conditions are checked every frame (`src:L1523`).

### F-017 Spell tome purchasing
- **Status:** VERIFIED (STATE) · `07-spell-tomes`
- **Behavior:** ink stall tab. 8 tomes (tier 2 and tier 3 of each of 4 spell types). Tier 2: peak reputation ≥ 20, 120 gold, 1 night of study. Tier 3: peak reputation ≥ 50, 300 gold, 2 nights. Ink-vendor discount applies.
- **States per tome:** locked → sale → owned → studying → learned.
- **Edge cases:** start reputation is 30, so tier 2 is on sale from Day 1.
- **State:** `S.tomes[type_tier]`; see F-039.

---

## C. Kitchen and stock

### F-018 Inventory and bag
- **Status:** VERIFIED (UI) · `30-bag`
- **Behavior:** three stores: ingredients `S.ing`, finished goods in storage `S.store`, finished goods on shelf `S.shelf`; plus inks `S.inks`. Bag window (🎒 or I) lists them all.
- **Edge cases:** no spoilage, no storage limit; only the shelf is limited. Everything persists across days.
- **Performance:** none (≤8 ingredient and 17 goods keys).

### F-019 Cooking pot: ingredient selection
- **Status:** VERIFIED (UI) · `08-cooking-pot`
- **Availability:** morning and open phases (action button or pot hotspot). Shop time is paused while open.
- **Flow:** click ingredient tiles to fill up to 3 slots; click a slot to remove; liquid colour reflects contents; "Start stirring" needs ≥2 ingredients and energy ≥1.
- **Failure:** tile disabled when none left or 3 slots full.
- **State:** `pot.slots` only. Nothing is consumed yet.
- **Tech:** `openPot`, `renderPotPick`, `tile`, `liquidColor`. `src:L626-698`

### F-020 Stirring gesture mini-game
- **Status:** VERIFIED (SCRIPT, synthetic pointer strokes) · `09-stir-gesture`
- **Behavior:** 2 or 3 distinct gestures in random order from: left→right line, circle, W shape. Drag along the dotted guide and release to check.
- **Pass rule:** ≥80% of guide points within 34 px of the drawing **and** ≥70% of drawn points within 48 px of the guide. The line also requires ending more than 120 px to the right of the start (a right-to-left stroke was rejected). Circle direction is not checked.
- **Failure:** unlimited retries, no cost, no quality score.
- **Edge cases:** Esc during stirring aborts with ingredients and energy unchanged (confirmed). The energy pip dims before the energy is actually spent.
- **State:** `potUI {phase, gs, gi, strokes, busy}`.
- **Performance:** 50 ms interval repaints the overlay, plus repaint on every pointer move; check is O(n×m) on release.
- **Proposal:** in Unity, resample the stroke to a fixed point count so the check has bounded cost.

### F-021 Recipe resolution and yield
- **Status:** VERIFIED (all 156 combinations of 2–3 ingredients evaluated through the game's own function; 2 cooked in play) · `10-recipe-discovered`
- **Rules:** herbs mixed with meat/veg/grain/fruit → junk food "อาหารเละ". Water counts as neither. Herb-containing mixes only match potion recipes. First matching recipe in table order wins. No match → junk (`sludge` for herb mixes, `mush` otherwise).
- **Yield:** 2; 3 if the pot holds three *different* ingredients; junk always 1.
- **Cost:** 1 energy and the ingredients, deducted when stirring finishes.

| # | Recipe | ID | Condition | Sell |
|---|---|---|---|---|
| 1 | Meat-veg stew สตูว์เนื้อผัก | stew | meat+veg+water | 34 |
| 2 | Meat porridge ข้าวต้มเนื้อ | porridge | meat+grain+water | 30 |
| 3 | Fruit pie พายผลไม้ | pie | fruit≥2 + grain | 26 |
| 4 | Roast meat เนื้อย่าง | roast | meat≥2, no water | 24 |
| 5 | Vegetable soup ซุปผักรวม | soup | veg≥2 + water | 22 |
| 6 | Dried rations เสบียงแห้ง | jerky | meat+grain, no water | 20 |
| 7 | Fruit juice น้ำผลไม้ | juice | fruit+water | 16 |
| 8 | Bread ขนมปังก้อน | bread | grain≥2 | 14 |
| 9 | Boiled water น้ำต้มสะอาด | plain | water only | 7 |
| 10 | Strong blood potion ยาเลือดเข้มข้น | heal2 | red root≥2 + water | 44 |
| 11 | Antidote ยาแก้พิษ | antidote | detox grass + cool leaf | 38 |
| 12 | Stamina tonic ยาชูกำลัง | stamina | red root + cool leaf + water | 36 |
| 13 | Calming potion ยาสงบใจ | calm | cool leaf≥2 | 30 |
| 14 | Plain blood potion ยาเลือดธรรมดา | heal1 | red root + water | 22 |
| 15 | Tonic ยาบำรุง | tonic | detox grass≥2 | 20 |
| — | Junk food อาหารเละ | mush | no match | 5 |
| — | Junk brew น้ำยาเละ | sludge | no match (herbs) | 6 |

- **Economy note:** stew costs 21 gold in ingredients and returns 3×34 = 102.
- **Tech:** `cookResult(ids)` is a pure function; `cookPot(ids)` applies it. `src:L300-337`

### F-022 Recipe book, discovery log and repeat
- **Status:** PARTIALLY VERIFIED (discovery, pages, failure page seen; "use this recipe" and repeat buttons not clicked) · `11-recipe-book`
- **Behavior:** 15 entries, silhouettes until first successful cook ("new recipe" badge). Known entries show the first combination used, times made, price. Last page lists failed combinations. "Use" refills the pot from a log entry; 🔁 repeats the last pot.
- **Preconditions:** repeat/use need the ingredients (and energy for repeat).
- **State:** `S.known{}`, `S.log[{key, ids, res, n}]`, `S.last[]`.

### F-023 Kitchen energy
- **Status:** VERIFIED (UI + STATE)
- **Behavior:** one pot = 1 energy. Maximum 6/9/12/16 by kitchen level. Refilled after the battle result, when preparation begins (not during the delivery morning) (B-09).
- **State:** `S.energy`, `S.kitchenLv`.

### F-024 Shelf stocking
- **Status:** VERIFIED (UI + SCRIPT) · `12-shelf-window`
- **Behavior:** +1, +5, −1 per product, and "fill all". Capacity 10/16/24 by shop level. Shelf art shows item icons spread across shelf units (max 12 icons per unit).
- **Availability:** action button in preparation and open; shelf hotspot in any shop phase.
- **Failure:** toast "out of stock" or "shelf full". "Fill all" loads products in recipe-table order, not by value.
- **Edge cases:** unsold shelf stock stays overnight (confirmed).
- **Performance:** `drawShelves()` rebuilds an array of up to 24 icons every frame.

### F-025 Shop expansion
- **Status:** VERIFIED (STATE) · `14-shelf-upgrade-tab`
- **Behavior:** level 1→2 costs 250 (3 shelf units, capacity 16); 2→3 costs 600 (5 units, capacity 24). Preparation phase only. Button disabled if unaffordable.
- **State:** `S.shopLv`.
- **Bug:** the toolbar Upgrade button opens the window on the kitchen page with no tab highlighted (B-01, `13-upgrade-button-bug`).

### F-026 Kitchen upgrade
- **Status:** VERIFIED (STATE)
- **Behavior:** 200 / 450 / 900 gold → max energy 9 / 12 / 16. The added amount is also given immediately.

---

## D. Shop operation (open phase)

### F-027 Opening the shop
- **Status:** VERIFIED (UI) · `15-shop-open-customers`
- **Preconditions:** at least one item on the shelf; otherwise a toast and no change.
- **Behavior:** phase becomes `open`; customer count = `3 + floor(reputation/10) + random(0..2)`.
- **Edge cases:** no time limit on preparation. There is no close-early button.
- **Possible softlock (code analysis only):** with no stock, fewer than 2 ingredients and too little gold to buy more, the shop cannot open and nothing else advances the day (B-16).

### F-028 Customers
- **Status:** VERIFIED (UI)
- **Behavior:** one spawns every 1.7 s, walks (130 px/s) to a random shelf unit, shows wanted category and quantity (food with 2/3 probability, potion 1/3; quantity 1–2), looks, then leaves (150 px/s). No player interaction with customers.
- **States:** `in → look → out`.
- **Tech:** `shop {queue, customers[], spawn, sold, missed, income, rep, total}`.
- **Performance:** array is re-filtered every frame; ≤ about 15 customers per day. Pool them in Unity.

### F-029 Sales and income
- **Status:** VERIFIED (UI; 3 sales, income 107 matched prices)
- **Behavior:** 0.6 s after arriving, if any product of the wanted category is on the shelf, one is chosen **at random** and `min(wanted, stock)` units sell at list price. No price setting, no haggling. If nothing appears by 2.2 s the customer leaves with "out of stock".
- **State:** shelf −, gold +, `shop.income`, `shop.sold`.
- **Edge cases:** restocking during the 2.2 s window still makes the sale. A partial sale counts as a full sale.

### F-030 Reputation
- **Status:** VERIFIED (UI + STATE)
- **Sources:** +1 every 3rd successful customer; −1 per missed customer; battle win +6 (boss +12); battle loss −12 (boss −18). Range 0–100, start 30.
- **Effects:** customer count, ink and tome unlocks (via peak), ending grade. Reaching 0 during selling or after a loss → F-057.

### F-031 Closing and daily summary
- **Status:** VERIFIED (UI; phase change and counters)
- **Behavior:** when queue and floor are empty, phase becomes `evening`, a job is generated (F-032) and a toast reports sold, missed, income and reputation change. There is no summary screen.
- **Proposal:** a real end-of-day summary panel would fill the intended "End of Day" phase.

---

## E. Jobs and night

### F-032 Party job generation
- **Status:** VERIFIED (sampled 200 jobs for each fight day 2–30)
- **Rules:** fight day = day + 1. Final if fight day ≥ 30; boss if final or fight day divisible by 10; main party if final or fight day divisible by 3.
  - Members: main party = 3 fixed; boss = 3–4; normal = 2–3 before fight day 4, then 2–4. Random names from a pool.
  - Main monster: random of 8 normals; boss day 10 kraken, day 20 titan, day 30 dragon.
  - Extra foes: boss +1; otherwise 0–1 (before day 4) or 0–2. Each has 70% chance to share the main monster's element.
  - One of the main monster's "looks" lines becomes the hint.
- **State:** `S.job {fightDay, boss, final, isMain, mon, foes[], hint, members[{name,color,spells[]}], accepted, x, talked, leaving}`.
- **Edge case:** the Roc boss is never chosen (B-02).

### F-033 Party leader visit and briefing
- **Status:** VERIFIED (UI) · `16-party-job-offer`
- **Behavior:** leader walks to the counter and speaks automatically: party size and names, a description of the monster's appearance (no name, no element), and a request to assign spells. The only choice is "OK"; jobs cannot be declined. Phase becomes `night`.
- **Design note:** the player identifies the monster from the description using the monster book, which only shows monsters already fought.

### F-034 Main party storyline
- **Status:** PARTIALLY VERIFIED (day-30 line seen; line index per day checked; others read in code)
- **Behavior:** บอร์ก, ลูน่า, ธอร์น visit every third fight day (3, 6, … 27, 30) with a fixed line per visit (10 lines) and a random win/lose line after battle. `src:L357-359`

### F-035 Night phase and desk access
- **Status:** VERIFIED (UI)
- **Behavior:** darkened shop; stairs button or bottom-right hotspot opens the desk. The desk can be closed and reopened; sealed spells are kept. No other night activity besides study (F-039).

### F-036 Scroll writing desk
- **Status:** PARTIALLY VERIFIED (selection, naming, healer rule, sealing confirmed; 3-spell cap not filled) · `17-writing-desk`, `21-spell-sealed`, `22-healer-scroll`
- **Controls:** party member tabs; type (damage, shield, heal, debuff); element (fire, water, wind, earth); spell tier (locked tiers disabled); ink; optional custom name (16 chars); clear; seal; sleep. Shows the leader's hint and both books.
- **Rules:** up to 3 spells per member. A scroll with a heal spell accepts only heals, and vice versa. Sealed spells **cannot be removed or edited** (B-11).
- **Failure:** seal disabled when the scroll is full or the selected ink is empty; "nothing drawn" toast; low accuracy destroys the ink (F-037).
- **State:** `draft {member,type,elem,ink,sk,name,strokes}`, `members[i].spells[{type,elem,ink,acc,sk,name}]`.
- **Performance:** whole desk DOM is rebuilt on every selection.

### F-037 Glyph drawing and accuracy scoring
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** 300×300 canvas shows a faint template: outer shape = type (damage triangle, shield crest, heal circle, debuff diamond), inner shape = element (fire triangle, water drop, wind spiral, earth square). Any number of strokes.
- **Score:** `F1(cover, precision) × over`, where cover = average of outer and inner template points within 11 px of the drawing; precision = drawn points within 11 px of the template; `over = min(1, 1.5 × templateLength / drawnLength)`.
- **Result:** < 45% fails (ink lost); ≤ 65% "OK"; ≤ 85% "good"; above "perfect". Ink is consumed either way.
- **Measured:** exact trace 100%; outer shape only **66.7% (passes)**; full-area scribble 9.8%; a wrong triangle 20% (B-03).
- **Performance:** O(drawn × template) once per seal; unbounded stroke length.

### F-038 Sleep and empty-scroll warning
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** if any member has no spell, confirm "sleep anyway?". Then F-039 if applicable, then morning delivery.

### F-039 Night study
- **Status:** VERIFIED (STATE) · `27-study-prompt`
- **Behavior:** if the player owns an unlearned tome and is not already studying, pick one or skip. A 1-night tome is learned the next morning; a 2-night tome after two sleeps. One at a time; studying costs nothing else.
- **State:** `S.study {key,left}`, `S.learned{}`.
- **Edge case:** the spell becomes writable from the *next* night, because it completes after tonight's scrolls are sealed.

### F-040 Morning scroll delivery
- **Status:** VERIFIED (UI) · `23-morning-delivery`, `24-handover-dialog`
- **Behavior:** day +1; leader walks in; click leader or button; dialog lists each member's spells and comments on empty scrolls; "Hand over" → leader leaves → battle starts automatically.
- **Edge cases:** cannot be skipped or refused; energy still shows yesterday's remainder.

---

## F. Battle

### F-041 Battle setup and scaling
- **Status:** VERIFIED (UI + STATE; HP values matched formulas)
- **Let** `d = day − 2`, `n` = party size.
- Ally HP `100 + 3d`.
- Total enemy HP `100 × n × (1 + 0.18d) × (1.5 if final)`, split by weight: main foe 1.2 (boss 2.4), extras 0.8, divided by `norm` = 1.6 for bosses, else `Σw / (1 + 0.25 × (foes − 1))`.
- Enemy attack `14 × (1 + 0.11d)`; boss ×1.5; non-boss groups ×0.75.
- **State:** `battle {allies, enemies, sel, fx, log, speed, over, win, elapsed}`. Encountered monsters are recorded in `S.seen` at battle start.

### F-042 Automatic casting and cooldowns
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** each living ally casts the first ready `auto` spell that has a valid target, then waits a 0.6 s global cooldown (0.15 s retry if nothing). First auto cast after `0.4 + 0.4i` s; active spells start at 40% of their cooldown.

### F-043 Active spells
- **Status:** VERIFIED (UI keys + SCRIPT)
- **Behavior:** `active` spells wait for the player: button under the ally or key 1–4. Button shows remaining seconds or "ready!". Using one does not trigger the global cooldown.
- **Failure:** disabled while cooling down or with no valid target.

### F-044 Targeting
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** select an ally (button, click, Tab); click an enemy to set that ally's target, or, for a healer, click an ally to set the heal target. Healers cannot target enemies (toast). Targets move on when they die; heal falls back to the most injured. While a healer is selected, clicking an ally sets the heal target instead of selecting that ally (use the bar button or Tab to switch).
- **UI:** ring and arrow on the selected target; coloured dots under enemies show who aims at them.

### F-045 Spell catalogue and effects
- **Status:** VERIFIED (all 12 cast through the game's functions; numbers matched)
- **Power** `p = inkMultiplier × (0.35 + 0.85 × accuracy)`.

| Type | Tier | Spell | Mode | CD s | Effect |
|---|---|---|---|---|---|
| Damage | 1 | Fire Bolt / Water Lance / Gust Bolt / Stone Shard | auto | 3 | `17p` to one foe |
| Damage | 2 | Fireball / Tidal Wave / Cyclone / Earthquake | active | 10 | `17p×0.8` to all foes |
| Damage | 3 | Meteor / Maelstrom / Tempest / Landslide | active | 20 | `17p×1.6` to all foes |
| Shield | 1 | Barrier | auto | 2.5 | `18p` shield to all, 1 s |
| Shield | 2 | Provoke | active | 12 | caster draws single-target attacks 4 s; self shield `18p×2.5` |
| Shield | 3 | Ward | auto | 6 | `18p×3` to most injured, 2 s |
| Heal | 1 | Cure Wounds | auto | 3 | `20p` to heal target |
| Heal | 2 | Mass Cure | auto | 5 | `20p×0.35` to all injured |
| Heal | 3 | Revivify | active | 30 | revive one at `clamp(0.2+0.3p, 0.2, 0.8)` of max HP |
| Debuff | 1 | Slow | auto | 6 | enemy attack timer slowed `clamp(0.25+0.15p, 0.25, 0.6)` for 5 s |
| Debuff | 2 | Sunder | auto | 14 | removes element resistance 8 s |
| Debuff | 3 | Poison | auto | 8 | `17×0.25×p×element` per second, 6 s |

- **Edge cases:** shields stack up to 70% of max HP and expire together on the longest timer. Debuffs recast only when ≤1 s remains. The in-game description of Debuff mentions weaker enemy hits and extra damage taken; no spell implements either.
- **Proposal:** make each spell a data asset with an effect type and parameters.

### F-046 Elements and weaknesses
- **Status:** PARTIALLY VERIFIED (weakness bonus observed; resistance and shield bonus read in code and in poison value)
- **Cycle:** water beats fire, fire beats wind, wind beats earth, earth beats water.
- **Damage:** ×1.8 on weakness, ×0.5 against the same element (×1 while sundered).
- **Shields:** block 1.7× as much if the shield element beats the attacker's element. The code tests this same condition twice (B-04).

### F-047 Enemy behaviour
- **Status:** PARTIALLY VERIFIED (attacks and damage observed; boss area attack and enrage read in code)
- **Behavior:** first attack after `2 + 0.8i` s, then every 3.0 s; random living target unless provoked; damage ±15%. Bosses hit everyone at 80% on every third attack. After 60 s the attack rate grows by +100% per 30 s.

### F-048 Basic attack
- **Status:** VERIFIED (SCRIPT)
- **Behavior:** an ally with **no spells** deals 3 damage every 2.2 s. Allies with only healing or shields deal no damage.

### F-049 Battle speed and feedback
- **Status:** VERIFIED (SCRIPT) · `25-battle`
- **Behavior:** ×1/×2/×3 toggle; HP, shield, skill-ready and enemy-attack bars; beams, floating numbers, "weakness"/"resisted" tags; status icons; one-line battle log.
- **Edge cases:** no retreat, no manual pause (opening bag or book pauses).
- **Performance:** `fx` objects allocated per hit and filtered each frame; battle bar text rebuilt each frame. Pool floating text.

### F-050 Result and rewards
- **Status:** VERIFIED (UI + STATE) · `26-battle-victory`
- **Win:** `base = round((40 + 25n) × (1 + 0.06d) × (2.2 if boss))`; `bonus = round(base × avgAccuracy × 0.5 + aliveFraction × 20)`; reputation +6 (boss +12). Day-2 sample: 90 + 65.
- **Loss:** gold −min(gold, 50; boss 100); reputation −12 (boss −18).
- **State:** `wins, losses, mainW, mainL, finalWin`; best day saved. Ink is not refunded; spells are discarded with the job.

### F-051 Monster and boss catalogue
- **Status:** VERIFIED (code + sampling) 

| Monster | ID | Element | Weak to |
|---|---|---|---|
| สไลม์ Slime | slime | water | earth |
| ปูเกราะ Armor crab | crab | water | earth |
| อิมป์ถ่านแดง Ember imp | imp | fire | water |
| กิ้งก่าลาวา Lava lizard | lizard | fire | water |
| ฮาร์ปีหน้าผา Cliff harpy | harpy | wind | fire |
| ภูตพายุ Storm wisp | wisp | wind | fire |
| โกเลมหิน Stone golem | golem | earth | wind |
| เห็ดรากลึก Deeproot shroom | shroom | earth | wind |
| Boss มังกรเพลิง Fire dragon (day 30) | dragon | fire | water |
| Boss คราเคนน้ำลึก Kraken (day 10) | kraken | water | earth |
| Boss ไททันผา Cliff titan (day 20) | titan | earth | wind |
| Boss นกยักษ์วายุ Gale roc (**never appears**) | roc | wind | fire |

---

## G. Knowledge, progression and meta

### F-052 Monster book
- **Status:** VERIFIED (UI) · `18-monster-book-empty`, `31-monster-book-entry`
- **Behavior:** 12 entries; unknown until fought, then drawing, element, weakness and one description. Opened from HUD, B or desk; at the desk each known entry has a "use weakness element" button. The counter can never reach 12/12 (B-02).

### F-053 Spell book and mastery matrix
- **Status:** PARTIALLY VERIFIED (pages seen; click-to-select shortcut not clicked) · `19-spell-book`, `20-element-mastery-page`
- **Behavior:** spell list with mode and cooldown, locked entries hidden; element cycle and inner-glyph icons; 4×4 table of best accuracy per type×element (colour-graded). At the desk, a cell selects that combination.
- **State:** `S.best{type_elem: accuracy}`. Display only; no gameplay bonus.

### F-054 Difficulty progression
- **Status:** PARTIALLY VERIFIED (formulas confirmed at sampled days; no full 30-day playthrough)
- **Behavior:** scales with day only: enemy HP and attack (F-041), party size and foe count after day 4 (F-032), rewards (F-050). Shop side scales with reputation (F-027). Recipe prices and vendor prices are fixed.

### F-055 Boss schedule and warnings
- **Status:** PARTIALLY VERIFIED (boss days confirmed; warning messages read in code)
- **Behavior:** bosses on fight days 10, 20, 30. On the preparation morning before such a night, a toast warns the player.

### F-056 Ending and grade
- **Status:** VERIFIED (STATE; good ending, grade C) · `28-ending-day30`
- **Behavior:** after the day-30 battle the run ends, win or lose. Score = `reputation + 3×wins + min(gold/100, 50)`: S ≥170, A ≥130, B ≥90, else C. Summary table and "play again".
- **Conflict:** contradicts the intended endless structure (F-066).

### F-057 Game over
- **Status:** VERIFIED (STATE) · `29-game-over`
- **Behavior:** reputation 0 → "shop closed" panel with days survived, wins, best day, restart.

### F-058 Best-day record
- **Status:** VERIFIED (UI)
- **Behavior:** `localStorage["scrollshop_best"]` holds the highest day reached; written after battles, game over and ending. It is the only data that survives a reload.

---

## H. Presentation and platform

### F-059 Visual feedback and animation
- **Status:** PARTIALLY VERIFIED (main effects seen; not every transition)
- **Behavior:** toasts, speech typewriter, hearts, floating cost/heart/damage numbers, shaking rows, pop-in cards, book page animation, pot fire/steam/swirl, ingredient fly-in, bobbing markers, phase tints (orange evening, blue night).
- **Performance:** CSS animations (several infinite) plus a continuous canvas redraw.

### F-060 Art and rendering
- **Status:** VERIFIED (network resource list)
- **Behavior:** five PNGs (`store`, `shelf`, `player`, `counter`, `customer`) authored on a 1920×1080 reference and drawn at half size; monsters, party members, town and effects are drawn with canvas primitives; items and vendors are emoji. The single customer sprite is also used for the party leader.
- **Note:** none of these PNGs are in the Unity project.

### F-068 Touch and mobile support
- **Status:** UNVERIFIED
- **Observed in code only:** pointer events and `touch-action:none` on drawing canvases. Keyboard-only shortcuts all have button equivalents except Tab.

---

## I. Features not present

Each was checked in the running build and by searching the source.

| ID | Feature | Status | Evidence | Note |
|---|---|---|---|---|
| F-061 | Audio (music, sound) | NOT PRESENT | no audio element, no `Audio` use | the Unity project already contains a casual sound pack |
| F-062 | Save/load of a run | NOT PRESENT | only `scrollshop_best`; reload resets | |
| F-063 | Settings / pause menu | NOT PRESENT | no such screen | |
| F-064 | Player movement | NOT PRESENT | arrow keys do nothing; `player`, `walkSpeed` unused | character is a static sprite |
| F-065 | Event / random-event system | NOT PRESENT | randomness limited to customers, jobs, gestures, damage, dialogue | |
| F-066 | Endless day progression | NOT PRESENT | run ends after day 30 | required by intended design |
| F-067 | Tutorial / onboarding | NOT PRESENT | only the goal tip (F-005) | |

---

## Common technical requirements (apply to all features)

- **Data:** content tables (`CFG`, `ELEMENTS`, `TYPES`, `INKS`, `SPELLS`, `ING`, `RECIPES`, `MONSTERS`, `BOSSES`, dialogue) are constants at the top of the script.
- **Events:** there is no event system; features call each other directly and UI is redrawn each frame or rebuilt by string.
- **Object lifecycle:** plain objects; `shop` per day, `job` per night-to-battle, `battle` per fight.
- **Memory:** very small; no leak observed (no profiling was run). Restart reuses the same DOM.

---

## Implementation notes (Unity, `day-cycle`)
Where the build differs from the prototype specs above (details in [FOUNDATION.md](../FOUNDATION.md)):
- **F-002:** phase order is Delivery, Preparation, Opening, EndOfDay, Night. Day 1 starts at Delivery. Battle is not a phase.
- **F-023:** energy refills at Night → Delivery, not after the battle.
- **F-056:** no 30-day ending. Result shows days, win/lose, shop level and grade (prototype score formula).
- **F-058:** the best record is the best result (win, score, days), not the highest day.
- **F-062:** new feature: versioned JSON save with backup.
